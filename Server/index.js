// CrimeScene 통합 백엔드. 심문 엔진 v2 (Docs/Specs/Interrogation_Engine_v2.md 4장 API).
// - Gemini 호출(generate)·DB 풀(pool)·상태 저장소(store)·난수(random)는 createApp 에 주입할 수 있어 테스트는 가짜로 돌린다.
// - 실제 Gemini·MySQL 을 만들고 listen 하는 main() 은 server.js(pm2·npm start 진입점)가 호출한다.
//   이 파일을 직접 실행할 때(node index.js)도 아래 isMain 가드로 main() 을 호출한다.

import express from "express";
import cors from "cors";
import dotenv from "dotenv";
import mysql from "mysql2/promise";
import path from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

import {
    QUESTIONS_PER_SESSION, SESSIONS_PER_SUSPECT, EVIDENCE_PER_SESSION,
    clampPressure, guardPressure, evidenceDelta, applyTurn, rollLeak, tensionToBpm, bpmForTurn
} from "./lib/tension.js";
import { createStateStore } from "./lib/state.js";
import { RESPONSE_SCHEMA, buildSystemPrompt, buildUserPrompt, playerTurnText, parseModelResponse } from "./lib/prompt.js";
import { SUSPECTS, SUSPECT_IDS, resolveSuspectId, getSuspect, getSecretLadder, getEvidenceTier } from "./data/suspects.js";
import createAuthRouter from "./routes/auth.js";

const __dirname = path.dirname(fileURLToPath(import.meta.url));

export const GEMINI_MODEL = "gemini-3.1-flash-lite";
// 상태 파일 기본 경로. pm2 cwd 와 무관하게 index.js 기준으로 잡는다. 환경변수 INTERROGATION_STATE_FILE 로 덮어쓸 수 있다.
export const DEFAULT_STATE_FILE = path.join(__dirname, "data", "interrogation_state.json");

const DECEPTIVE_EMOTIONS = ["panic", "angry", "nervous"];

// 미획득 증거 제출 시 고정 안내 문구 (Docs/Specs/Evidence_Acquisition.md 3-2). 용의자 대사가 아니다.
export const NOT_ACQUIRED_MESSAGE = "그 증거는 아직 확보하지 못했습니다.";

// 상태 요약 (start/end/reset 응답)
export function summarizeState(state) {
    return {
        suspect_id: state.suspect_id,
        sessions_used: state.sessions_used,
        sessions_left: Math.max(0, SESSIONS_PER_SUSPECT - state.sessions_used),
        session_active: state.session_active,
        questions_left: state.questions_left,
        evidence_left: state.evidence_left,
        tension: state.tension,
        bpm: tensionToBpm(state.tension)
    };
}

// HTTP 에러 (전역 핸들러가 status·code 를 그대로 응답)
class ApiError extends Error {
    constructor(status, code, message, extra = {}) {
        super(message);
        this.status = status;
        this.code = code;
        this.extra = extra;
    }
}

// 요청의 suspect_id 를 표준 ID 로. 미등록이면 400.
function requireSuspectId(raw) {
    const id = resolveSuspectId(raw);
    if (!id) throw new ApiError(400, "UNKNOWN_SUSPECT", `등록되지 않은 suspect_id: ${raw ?? "(없음)"}`);
    return id;
}

// ==========================================
// 실제 Gemini 호출 (429·503 재시도). 테스트에서는 주입한 가짜 generate 를 쓴다.
// generate({ systemInstruction, contents, responseSchema }) -> { text, isRetried }
// ==========================================
export async function createGeminiGenerate({ apiKey, model = GEMINI_MODEL, retries = 3, delayMs = 1500, logger = console } = {}) {
    const { GoogleGenAI } = await import("@google/genai");
    const ai = new GoogleGenAI({ apiKey });
    return async function generate({ systemInstruction, contents, responseSchema }) {
        let isRetried = false;
        let delay = delayMs;
        for (let i = 0; i < retries; i++) {
            try {
                const res = await ai.models.generateContent({
                    model,
                    contents,
                    config: { systemInstruction, responseMimeType: "application/json", responseSchema }
                });
                return { text: res.text || "", isRetried };
            } catch (error) {
                const status = error.status ?? (String(error.message || "").match(/\b(429|503)\b/) || [])[1];
                const retryable = String(status) === "503" || String(status) === "429";
                if (retryable && i < retries - 1) {
                    isRetried = true;
                    logger.warn(`[gemini] ${status} 응답. ${delay}ms 후 재시도 (${i + 1}/${retries})`);
                    await new Promise(resolve => setTimeout(resolve, delay));
                    delay *= 2;
                    continue;
                }
                throw error;
            }
        }
        throw new Error("gemini 재시도 횟수 초과");
    };
}

// ==========================================
// 심문 세션 시작 (POST /api/interrogation/start, 별칭 POST /api/suspects/interrogate)
// ==========================================
// interrogation_log.chat_count 를 sessions_used 와 같은 값으로 맞춘다 (Jiho UI 호환). start·reset 이 함께 쓴다.
// 실패해도 호출한 쪽의 응답은 그대로 진행한다 (경고 로그만).
async function syncChatCount({ pool, logger = console, tag = "start" }, id, sessionsUsed) {
    if (!pool) return;
    try {
        const [result] = await pool.query(
            "UPDATE interrogation_log SET chat_count = ? WHERE suspect_id = ?",
            [sessionsUsed, id]
        );
        if (result.affectedRows === 0) {
            await pool.query(
                "INSERT INTO interrogation_log (suspect_id, chat_count) VALUES (?, ?)",
                [id, sessionsUsed]
            );
        }
    } catch (err) {
        logger.warn(`[${tag}] interrogation_log 갱신 실패 (${id}): ${err.message}`);
    }
}

export function createStartHandler({ store, pool, logger = console }) {
    return async (req, res, next) => {
        try {
            const id = requireSuspectId(req.body?.suspect_id);
            const current = store.get(id);

            // 이미 활성 세션이 있으면 새 세션을 소비하지 않고 이어 간다 (2026-09-11 확정)
            if (current.session_active && current.questions_left > 0) {
                return res.json({ success: true, resumed: true, ...summarizeState(current) });
            }
            if (current.sessions_used >= SESSIONS_PER_SUSPECT) {
                throw new ApiError(409, "NO_SESSIONS_LEFT", "남은 심문 세션이 없습니다.", summarizeState(current));
            }

            const updated = await store.update(id, s => {
                s.sessions_used += 1;
                s.session_active = true;
                s.questions_left = QUESTIONS_PER_SESSION;
                s.evidence_left = EVIDENCE_PER_SESSION;
                s.session_start_tension = s.tension;
            });
            await syncChatCount({ pool, logger, tag: "start" }, id, updated.sessions_used);
            logger.log(`[start] ${id}: 세션 ${updated.sessions_used}/${SESSIONS_PER_SUSPECT} 시작, 긴장도 ${updated.tension}`);
            res.json({ success: true, resumed: false, message: `용의자 [${id}] 심문 세션 시작`, ...summarizeState(updated) });
        } catch (error) {
            next(error);
        }
    };
}

// ==========================================
// 심문 세션 종료 (POST /api/interrogation/end)
// ==========================================
export function createEndHandler({ store, logger = console }) {
    return async (req, res, next) => {
        try {
            const id = requireSuspectId(req.body?.suspect_id);
            const current = store.get(id);
            if (!current.session_active) {
                return res.json({ success: true, ended: false, ...summarizeState(current) });
            }
            const updated = await store.update(id, s => {
                s.session_active = false;
                s.questions_left = 0;
                s.evidence_left = 0;
            });
            logger.log(`[end] ${id}: 세션 종료, 긴장도 ${updated.tension}`);
            res.json({ success: true, ended: true, ...summarizeState(updated) });
        } catch (error) {
            next(error);
        }
    };
}

// ==========================================
// 심문 대화 (POST /api/chat)
// ==========================================
export function createChatHandler({ store, generate, random = Math.random, logger = console }) {
    return async (req, res, next) => {
        try {
            const body = req.body || {};
            const id = requireSuspectId(body.suspect_id);
            const suspect = getSuspect(id);
            const message = typeof body.message === "string" ? body.message.trim() : "";
            const isItem = Boolean(body.is_item) && typeof body.item_id === "string" && body.item_id.trim() !== "";
            const itemId = isItem ? body.item_id.trim() : "";

            if (!message && !isItem) {
                throw new ApiError(400, "EMPTY_REQUEST", "message 또는 item_id 가 필요합니다.");
            }

            const state = store.get(id);
            if (!state.session_active || state.questions_left <= 0) {
                throw new ApiError(409, "NO_QUESTIONS_LEFT", "활성 세션이 없거나 남은 질문이 없습니다.", summarizeState(state));
            }

            const bpmNow = tensionToBpm(state.tension);

            // 증거 거절: Gemini 없이 응답. 질문을 소비하지 않고 상태를 바꾸지 않는다.
            // 우선순위 NOT_ACQUIRED -> ITEM_ALREADY_USED -> NO_EVIDENCE_LEFT (Docs/Specs/Evidence_Acquisition.md 3-2).
            // NOT_ACQUIRED 의 response 는 용의자 대사가 아니라 시스템 안내 문구다 (클라이언트가 안내창에 띄운다).
            if (isItem) {
                const normalizedItem = itemId.toLowerCase();
                const acquired = store.getAcquired().some(a => String(a).toLowerCase() === normalizedItem);
                const reused = state.used_item_ids.some(u => String(u).toLowerCase() === normalizedItem);
                if (!acquired || state.evidence_left <= 0 || reused) {
                    const rejectReason = !acquired ? "NOT_ACQUIRED" : reused ? "ITEM_ALREADY_USED" : "NO_EVIDENCE_LEFT";
                    logger.log(`[chat] ${id}: 증거 거절 (${itemId}) ${rejectReason}`);
                    return res.json({
                        success: true,
                        suspect_id: id,
                        response: rejectReason === "NOT_ACQUIRED" ? NOT_ACQUIRED_MESSAGE : suspect.rejectReply,
                        emotion: "normal",
                        tension: state.tension,
                        tensionDelta: 0,
                        bpm: bpmNow,
                        evidenceValid: false,
                        deceptive: false,
                        caseResolved: false,
                        isRetried: false,
                        questions_left: state.questions_left,
                        evidence_left: state.evidence_left,
                        leaked: false,
                        pressure: 0,
                        evidenceDelta: 0,
                        evidenceRejected: true,
                        rejectReason
                    });
                }
            }

            // 증거 등급과 증감분 (호출 전 긴장도 기준)
            const evidence = isItem
                ? { itemId, tier: getEvidenceTier(id, itemId), delta: 0, silent: !message }
                : null;
            if (evidence) evidence.delta = evidenceDelta(evidence.tier, state.tension);

            // 누설 주사위 (호출 전 긴장도)
            const ladder = getSecretLadder(suspect);
            const nextSecret = ladder.find(s => !state.leaked_secrets.includes(s.index)) || null;
            const remaining = ladder.length - state.leaked_secrets.length;
            const leakAllowed = rollLeak(state.tension, remaining, random);

            const systemInstruction = buildSystemPrompt({ suspect, state, leakAllowed, nextSecret, evidence });
            const contents = buildUserPrompt({ history: state.history, message, evidence });

            // LLM 1회 호출. 여기서 던지면 상태는 바뀌지 않는다.
            const gen = await generate({ systemInstruction, contents, responseSchema: RESPONSE_SCHEMA });
            const parsed = parseModelResponse(gen?.text);

            // 점수: 증거만 제출이면 0, 아니면 클램프 + 조작 방지
            let pressure = 0;
            if (message) {
                pressure = guardPressure(clampPressure(parsed.pressure), message, suspect.pressurePoints);
            }
            const leaked = Boolean(leakAllowed && nextSecret && parsed.leakedSecretIndex === nextSecret.index);
            const turn = applyTurn({
                tension: state.tension,
                sessionStartTension: state.session_start_tension,
                pressure,
                evidenceDelta: evidence ? evidence.delta : 0
            });

            const reply = parsed.reply || "...";
            const emotion = parsed.emotion;
            const playerText = playerTurnText(message, evidence);

            const updated = await store.update(id, s => {
                s.tension = turn.next;
                s.questions_left = Math.max(0, s.questions_left - 1);
                if (evidence) {
                    s.evidence_left = Math.max(0, s.evidence_left - 1);
                    s.used_item_ids.push(itemId);
                }
                if (leaked) s.leaked_secrets.push(nextSecret.index);
                s.history.push({ role: "player", text: playerText, tension_after: state.tension, leaked: false, item_id: itemId || null });
                s.history.push({ role: "suspect", text: reply, tension_after: turn.next, leaked, emotion });
                // 질문 소진 자동 종료. 세션이 끝나는 경로는 종료 핸들러와 이곳 둘이므로 표시값도 같이 0 으로 맞춘다.
                if (s.questions_left === 0) {
                    s.session_active = false;
                    s.evidence_left = 0;
                }
            });

            const bpm = bpmForTurn(updated.tension, leaked);
            logger.log(`[chat] ${suspect.name}: pressure ${pressure}${evidence ? ` + 증거(${evidence.tier}) ${evidence.delta}` : ""} = ${turn.delta} | 긴장도 ${state.tension} -> ${updated.tension} | bpm ${bpm} | 감정 ${emotion}${leaked ? ` | 누설 [${nextSecret.index}]` : ""} | 남은 질문 ${updated.questions_left}`);

            res.json({
                success: true,
                suspect_id: id,
                response: reply,
                emotion,
                tension: updated.tension,
                tensionDelta: turn.applied,
                bpm,
                evidenceValid: Boolean(evidence && evidence.tier !== "irrelevant"),
                deceptive: DECEPTIVE_EMOTIONS.includes(emotion),
                caseResolved: false,
                isRetried: Boolean(gen?.isRetried),
                questions_left: updated.questions_left,
                evidence_left: updated.evidence_left,
                session_active: updated.session_active,
                leaked,
                pressure,
                evidenceDelta: evidence ? evidence.delta : 0,
                evidenceRejected: false
            });
        } catch (error) {
            next(error);
        }
    };
}

// ==========================================
// 상태 조회 (GET /api/interrogation/state/:suspect_id)
// ==========================================
export function createStateHandler({ store }) {
    return (req, res, next) => {
        try {
            const id = requireSuspectId(req.params.suspect_id);
            const state = store.get(id);
            res.json({ success: true, ...summarizeState(state), state });
        } catch (error) {
            next(error);
        }
    };
}

// ==========================================
// 지목 (POST /api/accuse). 모든 용의자의 세션을 다 쓴 뒤 1회.
// ==========================================
export function createAccuseHandler({ store, logger = console }) {
    return async (req, res, next) => {
        try {
            const id = requireSuspectId(req.body?.suspect_id);
            const accusation = store.getAccusation();
            if (accusation.done) {
                throw new ApiError(409, "ALREADY_ACCUSED", "이미 지목했습니다.", {
                    accused_suspect_id: accusation.suspect_id, isKiller: accusation.isKiller,
                    ending: accusation.isKiller ? "true_ending" : "false_ending"
                });
            }
            const all = store.all();
            const remaining = SUSPECT_IDS
                .filter(sid => all[sid].sessions_used < SESSIONS_PER_SUSPECT)
                .map(sid => ({ suspect_id: sid, sessions_used: all[sid].sessions_used, sessions_left: SESSIONS_PER_SUSPECT - all[sid].sessions_used }));
            if (remaining.length > 0) {
                throw new ApiError(409, "INTERROGATIONS_REMAINING", "아직 심문하지 않은 세션이 남아 있습니다.", { remaining });
            }
            const suspect = getSuspect(id);
            const result = await store.setAccusation({
                done: true, suspect_id: id, isKiller: suspect.isKiller, at: new Date().toISOString()
            });
            logger.log(`[accuse] ${id} 지목 -> ${result.isKiller ? "정답" : "오답"}`);
            res.json({ success: true, suspect_id: id, isKiller: result.isKiller, ending: result.isKiller ? "true_ending" : "false_ending" });
        } catch (error) {
            next(error);
        }
    };
}

// ==========================================
// 디버그 초기화 (POST /api/reset-tension). 해당 용의자 상태 전체 초기화. 빈 ID 는 400.
// ==========================================
export function createResetHandler({ store, pool = null, logger = console }) {
    return async (req, res, next) => {
        try {
            const raw = req.body?.suspect_id;
            if (raw === undefined || raw === null || String(raw).trim() === "") {
                throw new ApiError(400, "SUSPECT_ID_REQUIRED", "suspect_id 가 필요합니다.");
            }
            const id = requireSuspectId(raw);
            const state = await store.reset(id);
            // interrogation_log.chat_count 도 sessions_used(0) 와 맞춘다 (명세 3-1). 실패는 경고만, start 와 동일 (S3 F3).
            await syncChatCount({ pool, logger, tag: "reset" }, id, state.sessions_used);
            logger.log(`[reset] ${id}: 상태 초기화 (긴장도 ${state.tension})`);
            res.json({ success: true, message: `용의자 [${id}] 상태를 초기화했습니다.`, ...summarizeState(state) });
        } catch (error) {
            next(error);
        }
    };
}

// ==========================================
// 앱 조립
// ==========================================
export function createApp({ store, generate, pool = null, random = Math.random, logger = console, env = process.env } = {}) {
    if (!store) throw new Error("createApp: store 가 필요합니다.");
    if (!generate) throw new Error("createApp: generate 가 필요합니다.");

    const app = express();
    app.use(express.json());
    app.use(cors());

    // 로그인·회원가입 라우터 (Server/routes/auth.js, PR #75). DB 풀은 createApp 에 주입된 것을 쓴다.
    app.use("/api/auth", createAuthRouter(pool));

    const startHandler = createStartHandler({ store, pool, logger });
    app.post("/api/interrogation/start", startHandler);
    app.post("/api/suspects/interrogate", startHandler);
    app.post("/api/interrogation/end", createEndHandler({ store, logger }));
    app.post("/api/chat", createChatHandler({ store, generate, random, logger }));
    app.get("/api/interrogation/state/:suspect_id", createStateHandler({ store }));
    app.post("/api/accuse", createAccuseHandler({ store, logger }));
    app.post("/api/reset-tension", createResetHandler({ store, pool, logger }));

    // v1 호환: 대화 기록 기반 통계 (대사 원문 포함, 디버그용)
    app.get("/api/interrogation-log/:suspectId", (req, res, next) => {
        try {
            const id = requireSuspectId(req.params.suspectId);
            const state = store.get(id);
            res.json({ success: true, suspect_id: id, total_logs: state.history.length, logs: state.history });
        } catch (error) {
            next(error);
        }
    });

    // DB 조회 API (기존 유지)
    app.get("/api/test-db", async (req, res, next) => {
        try {
            const [rows] = await pool.query("SELECT NOW() AS db_time");
            res.json({ success: true, db_time: rows[0].db_time });
        } catch (error) { next(error); }
    });

    app.get("/api/suspects", async (req, res, next) => {
        try {
            const [rows] = await pool.query("SELECT suspect_id, name, profile, relations, arrest_status FROM suspects ORDER BY suspect_id");
            res.json({ success: true, total_suspects: rows.length, suspects: rows });
        } catch (error) { next(error); }
    });

    app.get("/api/suspects/interrogate-count", async (req, res, next) => {
        try {
            const [rows] = await pool.query("SELECT suspect_id, chat_count FROM interrogation_log");
            res.json({ success: true, total_logs: rows.length, interrogations: rows });
        } catch (error) { next(error); }
    });

    // 증거 목록 + 획득 여부 (Docs/Specs/Evidence_Acquisition.md 3-2). 기존 필드는 그대로, is_acquired(0/1)·acquired_count 추가.
    app.get("/api/inventory", async (req, res, next) => {
        try {
            const [rows] = await pool.query("SELECT item_id, room_id, item_name, desc_after, is_takeable, is_used_in_int FROM items");
            const acquired = new Set(store.getAcquired().map(v => String(v).toLowerCase()));
            const inventory = rows.map(row => ({
                ...row,
                is_acquired: acquired.has(String(row.item_id).toLowerCase()) ? 1 : 0
            }));
            const acquiredCount = inventory.filter(row => row.is_acquired === 1).length;
            res.json({ success: true, total_items: inventory.length, acquired_count: acquiredCount, inventory });
        } catch (error) { next(error); }
    });

    // 증거 획득 (현장에서 줍기). 멱등: 이미 획득했으면 200 + already: true.
    app.post("/api/inventory/acquire", async (req, res, next) => {
        try {
            const raw = req.body?.item_id;
            const itemId = raw === undefined || raw === null ? "" : String(raw).trim();
            if (!itemId) throw new ApiError(400, "ITEM_ID_REQUIRED", "item_id 가 필요합니다.");

            const [rows] = await pool.query("SELECT item_id, is_takeable FROM items WHERE item_id = ?", [itemId]);
            const item = Array.isArray(rows) && rows.length > 0 ? rows[0] : null;
            if (!item) throw new ApiError(404, "ITEM_NOT_FOUND", `등록되지 않은 item_id: ${itemId}`, { item_id: itemId });
            if (!Number(item.is_takeable)) {
                throw new ApiError(409, "NOT_TAKEABLE", `획득할 수 없는 증거입니다: ${itemId}`, { item_id: itemId });
            }

            // DB 가 돌려준 표기(대소문자)를 정본으로 저장한다
            const canonicalId = String(item.item_id);
            const already = store.getAcquired().some(a => String(a).toLowerCase() === canonicalId.toLowerCase());
            const acquiredItemIds = already ? store.getAcquired() : await store.acquire(canonicalId);
            if (!already) logger.log(`[inventory] 획득: ${canonicalId} (${acquiredItemIds.length}개)`);
            res.json({ success: true, item_id: canonicalId, already, acquired_item_ids: acquiredItemIds });
        } catch (error) { next(error); }
    });

    // 획득 목록 초기화 ("다시 하기"). DB is_used_in_int 는 건드리지 않는다 (명세 3-2 ⚠, UNITY-71/N).
    app.post("/api/inventory/reset", async (req, res, next) => {
        try {
            const acquiredItemIds = await store.resetAcquired();
            logger.log("[inventory] 획득 목록 초기화");
            res.json({ success: true, acquired_item_ids: acquiredItemIds });
        } catch (error) { next(error); }
    });

    app.post("/api/inventory/use", async (req, res, next) => {
        const { item_id } = req.body || {};
        if (!item_id) return res.status(400).json({ success: false, code: "ITEM_ID_REQUIRED", message: "item_id 누락" });
        try {
            const [result] = await pool.query("UPDATE items SET is_used_in_int = TRUE WHERE item_id = ?", [item_id]);
            if (result.affectedRows === 0) return res.status(404).json({ success: false, code: "ITEM_NOT_FOUND", message: "아이템 없음" });
            res.json({ success: true, message: `아이템 [${item_id}] 사용 완료` });
        } catch (error) { next(error); }
    });

    app.get("/", (req, res) => {
        res.send("크라임씬 통합 백엔드 서버가 정상 구동 중입니다. (심문 엔진 v2)");
    });

    // 전역 에러 핸들러. ApiError 는 status·code 를 그대로, 그 외는 500. production 에서는 error 원문 생략.
    // eslint-disable-next-line no-unused-vars
    app.use((err, req, res, next) => {
        const isApi = err instanceof ApiError;
        const status = isApi ? err.status : (err.type === "entity.parse.failed" ? 400 : 500);
        if (!isApi) {
            logger.error("======= 서버 내부 에러 발생 =======");
            logger.error(err.stack || err);
        }
        const body = {
            success: false,
            code: isApi ? err.code : (status === 400 ? "BAD_JSON" : "INTERNAL_ERROR"),
            message: isApi ? err.message : "서버 내부 오류",
            ...(isApi ? err.extra : {})
        };
        if (env.NODE_ENV !== "production") body.error = err.message;
        res.status(status).json(body);
    });

    return app;
}

// ==========================================
// 실제 의존성을 만들고 listen. server.js 가 호출하고, 직접 실행(node index.js) 시에도 아래 가드로 호출한다.
// ==========================================
export async function main() {
    dotenv.config();
    const PORT = process.env.PORT || 3000;

    const pool = mysql.createPool({
        host: process.env.DB_HOST,
        user: process.env.DB_USER,
        password: process.env.DB_PASSWORD,
        database: process.env.DB_NAME,
        waitForConnections: true,
        connectionLimit: 10,
        queueLimit: 0
    });

    const stateFile = process.env.INTERROGATION_STATE_FILE || DEFAULT_STATE_FILE;
    const store = createStateStore({ filePath: stateFile, suspects: SUSPECTS });
    await store.load();

    const generate = await createGeminiGenerate({ apiKey: process.env.GEMINI_API_KEY });
    const app = createApp({ store, generate, pool });

    app.listen(PORT, () => {
        console.log("==================================================");
        console.log(`  CRIME SCENE 통합 API 서버 구동 완료 (Port: ${PORT}, 심문 엔진 v2)`);
        console.log(`  상태 파일: ${stateFile}`);
        console.log("==================================================");
    });
}

// pm2 fork 모드에서는 argv[1] 이 pm2 컨테이너라 이 가드가 false 가 된다. 그 경우 server.js 가 main() 을 호출한다 (S3 F1).
const isMain = process.argv[1] && import.meta.url === pathToFileURL(path.resolve(process.argv[1])).href;
if (isMain) {
    main().catch(err => {
        console.error("서버 시작 실패:", err);
        process.exit(1);
    });
}
