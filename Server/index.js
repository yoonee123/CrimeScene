// CrimeScene 통합 백엔드. 심문 엔진 v2 (Docs/Specs/Interrogation_Engine_v2.md 4장 API).
// - Gemini 호출(generate)·DB 풀(pool)·상태 저장소(store)·난수(random)는 createApp 에 주입할 수 있어 테스트는 가짜로 돌린다.
// - 실제 Gemini·MySQL 을 만들고 listen 하는 main() 은 server.js(pm2·npm start 진입점)가 호출한다.
//   이 파일을 직접 실행할 때(node index.js)도 아래 isMain 가드로 main() 을 호출한다.

import express from "express";
import cors from "cors";
import dotenv from "dotenv";
import mysql from "mysql2/promise";
import jwt from "jsonwebtoken";
import path from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

import {
    ROUNDS, resolveQuestionsPerRound, TENSION_MIN, TENSION_MAX, clamp,
    clampPressure, guardPressure, evidenceDelta, applyTurn, rollLeak, tensionToBpm, bpmForTurn
} from "./lib/tension.js";
import { createStateStore, applyForensicsToRoot } from "./lib/state.js";
import { RESPONSE_SCHEMA, buildSystemPrompt, buildUserPrompt, playerTurnText, parseModelResponse } from "./lib/prompt.js";
import { SUSPECTS, SUSPECT_IDS, resolveSuspectId, getSuspect, getSecretLadder, getEvidenceTier } from "./data/suspects.js";
import createAuthRouter from "./routes/auth.js";
import createInterrogationRouter from './routes/interrogation.js';
import createSaveLogsRouter from './routes/savelogs.js';

const __dirname = path.dirname(fileURLToPath(import.meta.url));

export const GEMINI_MODEL = "gemini-3.1-flash-lite";
// 상태 파일 기본 경로. pm2 cwd 와 무관하게 index.js 기준으로 잡는다. 환경변수 INTERROGATION_STATE_FILE 로 덮어쓸 수 있다.
export const DEFAULT_STATE_FILE = path.join(__dirname, "data", "interrogation_state.json");

const DECEPTIVE_EMOTIONS = ["panic", "angry", "nervous"];

// 미획득 증거 제출 시 고정 안내 문구 (Docs/Specs/Evidence_Acquisition.md 3-2). 용의자 대사가 아니다.
export const NOT_ACQUIRED_MESSAGE = "그 증거는 아직 확보하지 못했습니다.";

// 상태 요약 (start/end/state/reset 응답). game 은 store.getGame() — 없으면 라운드 필드를 생략한다.
// sessions_used = 이 용의자를 심문한 라운드 수, sessions_left = ROUNDS - round (Docs/Specs/Interrogation_Rounds.md R8).
export function summarizeState(state, game = null) {
    const summary = {
        suspect_id: state.suspect_id,
        sessions_used: state.sessions_used,
        sessions_left: game ? Math.max(0, ROUNDS - game.round) : Math.max(0, ROUNDS - state.sessions_used),
        session_active: state.session_active,
        questions_left: state.questions_left,
        evidence_left: state.evidence_left,
        tension: state.tension,
        bpm: tensionToBpm(state.tension)
    };
    if (game) {
        summary.round = game.round;
        summary.phase = game.phase;
        summary.locked_suspect_id = game.locked_suspect_id;
    }
    return summary;
}

// 지목 가능 = 2라운드 이상이거나 쉬는 시간 (R7)
export function canAccuse(game) {
    return game.round >= 2 || game.phase === "break";
}

// 라운드 요약 (GET /api/round, POST /api/round/next). 정답 여부(isKiller)는 넣지 않는다.
export function summarizeRound(store) {
    const game = store.getGame();
    const all = store.all();
    const suspects = SUSPECT_IDS.map(sid => ({
        suspect_id: sid,
        questions_left: all[sid].questions_left,
        evidence_left: all[sid].evidence_left
    }));
    const accusation = store.getAccusation();
    return {
        success: true,
        round: game.round,
        rounds: ROUNDS,
        phase: game.phase,
        questions_per_round: store.questionsPerRound,
        round_questions_left: suspects.reduce((sum, s) => sum + s.questions_left, 0),
        can_accuse: canAccuse(game),
        locked_suspect_id: game.locked_suspect_id,
        accusation: { done: Boolean(accusation.done), suspect_id: accusation.done ? accusation.suspect_id : null },
        suspects,
        // 국과수 감정 (Docs/Specs/Forensics_Round2.md F7)
        forensics: store.getForensics()
    };
}

// 감정 대상 item_id 목록 (Forensics_Round2.md F2). 하드코딩하지 않고 DB 의 is_appraisable 을 읽는다. DB 가 없으면(테스트) 빈 목록.
export async function fetchAppraisableIds(pool) {
    if (!pool) return [];
    const [rows] = await pool.query("SELECT item_id FROM items WHERE is_appraisable = 1");
    return Array.isArray(rows) ? rows.map(r => String(r.item_id)) : [];
}

// R2·R10: 그 용의자의 이번 라운드 질문을 0 으로 끝낸다 — session_active=false·evidence_left=0, 그 용의자가 잠겨 있으면 해제.
// draft 를 직접 고친다 (updateGame mutator 안에서). /api/chat(마지막 질문)과 발표 모드 /api/demo/* 가 같이 쓴다.
export function exhaustSuspect(draft, id) {
    const s = draft.suspects[id];
    s.questions_left = 0;
    s.session_active = false;
    s.evidence_left = 0;
    if (draft.locked_suspect_id === id) draft.locked_suspect_id = null;
}

// R3: 다섯 명 모두 0 이면 라운드를 끝낸다 (1라운드 -> break, 2라운드 -> final). draft 를 직접 고친다.
// break 로 바뀔 때만 같은 쓰기 안에서 감정한다 (F1). appraisableIds 는 쓰기 큐 밖에서 미리 읽은 감정 대상 목록이고,
// 못 읽었으면(null) forensicsPending 으로 알려 전환 쓰기 뒤에 따로 감정한다.
export function endRoundIfExhausted(draft, appraisableIds) {
    if (!Object.values(draft.suspects).every(x => x.questions_left === 0)) {
        return { roundEnded: false, forensicsPending: false };
    }
    draft.phase = draft.round >= ROUNDS ? "final" : "break";
    draft.locked_suspect_id = null;
    let forensicsPending = false;
    if (draft.phase === "break") {
        if (appraisableIds) applyForensicsToRoot(draft, appraisableIds);
        else forensicsPending = true;
    }
    return { roundEnded: true, forensicsPending };
}

// 라운드 전환 쓰기 뒤처리: 전환 로그, 미리 읽지 못한 감정의 후속 적용(멱등이라 겹쳐도 안전, 실패는 경고만), 감정 결과 로그.
async function afterRoundTransition({ store, pool, logger }, root, { roundEnded, forensicsPending }) {
    if (roundEnded) logger.log(`[round] ${root.round}라운드 종료 -> ${root.phase}`);
    if (forensicsPending) {
        try {
            await store.applyForensics(await fetchAppraisableIds(pool));
        } catch (err) {
            logger.warn(`[forensics] 감정 후속 적용 실패: ${err.message}`);
        }
    }
    if (roundEnded && root.phase === "break") {
        const f = store.getForensics();
        logger.log(`[forensics] 감정 ${f.new_item_ids.length}건 (${f.new_item_ids.join(", ") || "없음"})`);
    }
}

// 잠긴 다른 용의자가 있으면 409 SUSPECT_LOCKED (R10)
function assertNotLocked(game, id, all) {
    const locked = game.locked_suspect_id;
    if (locked && locked !== id) {
        throw new ApiError(409, "SUSPECT_LOCKED", `${getSuspect(locked).name}의 심문을 먼저 마쳐야 합니다.`, {
            locked_suspect_id: locked,
            questions_left: all[locked]?.questions_left ?? 0,
            round: game.round,
            phase: game.phase
        });
    }
}

// 질문 가능 여부 (R1). 아니면 409 NO_QUESTIONS_LEFT
function assertCanAsk(game, state) {
    if (game.phase !== "interrogating" || state.questions_left <= 0) {
        const message = game.phase === "interrogating"
            ? "이번 라운드에 이 용의자에게 남은 질문이 없습니다."
            : "지금은 심문할 수 없는 단계입니다.";
        throw new ApiError(409, "NO_QUESTIONS_LEFT", message, summarizeState(state, game));
    }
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
// 실제 Gemini 호출 (429·500·503 재시도). 테스트에서는 주입한 가짜 generate 를 쓴다. ai 를 주면 SDK 대신 그것을 쓴다(재시도 테스트용).
// generate({ systemInstruction, contents, responseSchema }) -> { text, isRetried }
// ==========================================
export async function createGeminiGenerate({ apiKey, model = GEMINI_MODEL, retries = 3, delayMs = 1500, logger = console, ai = null } = {}) {
    if (!ai) {
        const { GoogleGenAI } = await import("@google/genai");
        ai = new GoogleGenAI({ apiKey });
    }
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
                const status = error.status ?? (String(error.message || "").match(/\b(429|500|503)\b/) || [])[1];
                const retryable = ["429", "500", "503"].includes(String(status));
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
// interrogation_log.chat_count 를 sessions_used(심문한 라운드 수) 와 같은 값으로 맞춘다 (Jiho UI 호환). chat(라운드 첫 질문)·reset 이 함께 쓴다.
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

// ==========================================
// DB 연동 헬퍼 (interrogation_state 테이블)
// ==========================================

export async function resolveSaveId(req, pool = null) {
    if (req.user?.saveId) {
        return req.user.saveId;
    }
    const explicit = req.body?.save_id ?? req.query?.save_id;
    if (explicit !== undefined && explicit !== null && !isNaN(Number(explicit))) {
        return Number(explicit);
    }
    const authHeader = req.headers?.authorization;
    if (authHeader && typeof authHeader === "string" && authHeader.startsWith("Bearer ")) {
        const token = authHeader.substring(7).trim();
        try {
            const secret = process.env.JWT_SECRET || "your_jwt_secret_key";
            const decoded = jwt.verify(token, secret);
            if (decoded && decoded.saveId) {
                return decoded.saveId;
            }
        } catch {
            // 토큰 검증 실패 무시
        }
    }
    if (pool) {
        try {
            const [rows] = await pool.query("SELECT save_id FROM savelogs ORDER BY updated_at DESC LIMIT 1");
            if (rows && rows.length > 0 && rows[0].save_id) {
                return rows[0].save_id;
            }
        } catch {
            // DB 조회 실패 무시
        }
    }
    return 1;
}

export async function fetchInterrogationStateFromDb(pool, saveId, suspectId) {
    if (!pool || !saveId) return null;
    try {
        const [rows] = await pool.query(
            "SELECT * FROM interrogation_state WHERE save_id = ? AND suspect_id = ?",
            [saveId, suspectId]
        );
        if (rows.length === 0) return null;
        const row = rows[0];
        return {
            tension: typeof row.tension === "number" ? row.tension : null,
            questions_left: typeof row.questions_left === "number" ? row.questions_left : null,
            used_item_ids: typeof row.used_item_ids === "string" ? JSON.parse(row.used_item_ids || "[]") : (Array.isArray(row.used_item_ids) ? row.used_item_ids : []),
            leaked_secrets: typeof row.leaked_secrets === "string" ? JSON.parse(row.leaked_secrets || "[]") : (Array.isArray(row.leaked_secrets) ? row.leaked_secrets : []),
            history: typeof row.history === "string" ? JSON.parse(row.history || "[]") : (Array.isArray(row.history) ? row.history : [])
        };
    } catch {
        return null;
    }
}

export async function saveInterrogationStateToDb(pool, saveId, suspectId, data, logger = console) {
    if (!pool || !saveId) return;
    try {
        const sql = `
            INSERT INTO interrogation_state 
              (save_id, suspect_id, tension, questions_left, used_item_ids, leaked_secrets, history)
            VALUES (?, ?, ?, ?, ?, ?, ?)
            ON DUPLICATE KEY UPDATE
              tension = VALUES(tension),
              questions_left = VALUES(questions_left),
              used_item_ids = VALUES(used_item_ids),
              leaked_secrets = VALUES(leaked_secrets),
              history = VALUES(history),
              updated_at = NOW();
        `;
        await pool.query(sql, [
            saveId,
            suspectId,
            data.tension,
            data.questions_left,
            JSON.stringify(data.used_item_ids || []),
            JSON.stringify(data.leaked_secrets || []),
            JSON.stringify(data.history || [])
        ]);
        logger.log(`[db] interrogation_state 저장 완료: save_id=${saveId}, suspect_id=${suspectId}, tension=${data.tension}, questions_left=${data.questions_left}`);
    } catch (err) {
        logger.warn(`[db] interrogation_state 저장 실패 (${suspectId}): ${err.message}`);
    }
}

// 라운드제 (Docs/Specs/Interrogation_Rounds.md 3-4): 더 이상 아무것도 소비·충전하지 않는다. 상태를 그대로 돌려준다.
// 다른 용의자가 잠겨 있으면 409 SUSPECT_LOCKED (R10). 잠긴 용의자 본인은 200.
export function createStartHandler({ store, pool = null }) {
    return async (req, res, next) => {
        try {
            const id = requireSuspectId(req.body?.suspect_id);
            const saveId = await resolveSaveId(req, pool);

            // DB 동기화
            if (pool && saveId) {
                const dbState = await fetchInterrogationStateFromDb(pool, saveId, id);
                if (dbState) {
                    await store.updateGame(draft => {
                        const s = draft.suspects[id];
                        if (s) {
                            if (typeof dbState.tension === "number") s.tension = dbState.tension;
                            if (typeof dbState.questions_left === "number") s.questions_left = dbState.questions_left;
                            if (Array.isArray(dbState.used_item_ids)) s.used_item_ids = dbState.used_item_ids;
                            if (Array.isArray(dbState.leaked_secrets)) s.leaked_secrets = dbState.leaked_secrets;
                            if (Array.isArray(dbState.history)) s.history = dbState.history;
                        }
                    });
                }
            }

            const game = store.getGame();
            assertNotLocked(game, id, store.all());
            const current = store.get(id);
            res.json({ success: true, resumed: true, ...summarizeState(current, game) });
        } catch (error) {
            next(error);
        }
    };
}

// ==========================================
// 심문 세션 종료 (POST /api/interrogation/end)
// ==========================================
// 라운드제: 남은 질문을 지우지 않는다. 심문창을 닫아도 라운드의 질문은 남는다. 상태만 돌려준다.
export function createEndHandler({ store }) {
    return async (req, res, next) => {
        try {
            const id = requireSuspectId(req.body?.suspect_id);
            res.json({ success: true, ended: false, ...summarizeState(store.get(id), store.getGame()) });
        } catch (error) {
            next(error);
        }
    };
}

// ==========================================
// 심문 대화 (POST /api/chat)
// ==========================================
export function createChatHandler({ store, generate, pool = null, random = Math.random, logger = console }) {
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

            const saveId = await resolveSaveId(req, pool);

            // DB에 영속화된 상태가 있으면 동기화
            if (pool && saveId) {
                const dbState = await fetchInterrogationStateFromDb(pool, saveId, id);
                if (dbState) {
                    await store.updateGame(draft => {
                        const s = draft.suspects[id];
                        if (s) {
                            if (typeof dbState.tension === "number") s.tension = dbState.tension;
                            if (typeof dbState.questions_left === "number") s.questions_left = dbState.questions_left;
                            if (Array.isArray(dbState.used_item_ids)) s.used_item_ids = dbState.used_item_ids;
                            if (Array.isArray(dbState.leaked_secrets)) s.leaked_secrets = dbState.leaked_secrets;
                            if (Array.isArray(dbState.history)) s.history = dbState.history;
                        }
                    });
                }
            }

            // R1·R10: interrogating 이고 질문이 남아 있어야 하며, 다른 용의자가 잠겨 있으면 안 된다
            const state = store.get(id);
            const game = store.getGame();
            assertCanAsk(game, state);
            assertNotLocked(game, id, store.all());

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
                        rejectReason,
                        round: game.round,
                        phase: game.phase,
                        round_questions_left: summarizeRound(store).round_questions_left,
                        round_ended: false,
                        history: state.history
                    });
                }
            }

            // 증거 등급과 증감분 (호출 전 긴장도 기준)
            const evidenceTierVal = isItem ? await getEvidenceTier(pool, id, itemId) : "";
            const evidence = isItem
                ? { itemId, tier: evidenceTierVal, delta: 0, silent: !message }
                : null;
            if (evidence) evidence.delta = evidenceDelta(evidence.tier, state.tension);

            // 누설 주사위 (호출 전 긴장도)
            const ladder = getSecretLadder(suspect);
            const nextSecret = ladder.find(s => !state.leaked_secrets.includes(s.index)) || null;
            const remaining = ladder.length - state.leaked_secrets.length;
            const leakAllowed = rollLeak(state.tension, remaining, random);

            const systemInstruction = buildSystemPrompt({ suspect, state, leakAllowed, nextSecret, evidence });
            const contents = buildUserPrompt({ history: state.history, message, evidence });

            // 이 턴이 1라운드의 마지막 질문일 수 있으면 감정 대상 목록을 LLM 호출과 함께 읽어 둔다 (F1·F2).
            // 감정은 쉬는 시간 전환과 같은 쓰기 안에서 일어나야 하는데, 쓰기 큐 안에서는 DB 를 기다릴 수 없다.
            const mayEndBreak = game.round < ROUNDS
                && Object.values(store.all()).reduce((sum, x) => sum + x.questions_left, 0) <= 1;
            const appraisablePromise = mayEndBreak ? fetchAppraisableIds(pool) : Promise.resolve(null);

            // LLM 1회 호출. 여기서(또는 감정 대상 조회에서) 던지면 상태는 바뀌지 않는다.
            const [gen, appraisableIds] = await Promise.all([
                generate({ systemInstruction, contents, responseSchema: RESPONSE_SCHEMA }),
                appraisablePromise
            ]);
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

            // 용의자 갱신·잠금·라운드 종료 판정을 한 번의 원자적 쓰기로 (R2·R3·R8·R10).
            // LLM 을 기다리는 사이 다른 요청이 상태를 바꿨을 수 있으므로 쓰기 큐 안에서 R1·R10 을 다시 검사한다 (던지면 상태 불변).
            let transition = { roundEnded: false, forensicsPending: false };
            let firstOfRound = false;
            const root = await store.updateGame(draft => {
                const s = draft.suspects[id];
                const g = { round: draft.round, phase: draft.phase, locked_suspect_id: draft.locked_suspect_id };
                assertCanAsk(g, s);
                assertNotLocked(g, id, draft.suspects);

                // R8: 이 라운드에서 이 용의자의 첫 질문이면 심문한 라운드 수 +1
                firstOfRound = !s.history.some(h => h.round === draft.round);
                if (firstOfRound) s.sessions_used += 1;

                s.tension = turn.next;
                s.questions_left = Math.max(0, s.questions_left - 1);
                if (evidence) {
                    s.evidence_left = Math.max(0, s.evidence_left - 1);
                    s.used_item_ids.push(itemId);
                }
                if (leaked) s.leaked_secrets.push(nextSecret.index);
                s.history.push({ role: "player", text: playerText, round: draft.round, tension_after: state.tension, leaked: false, item_id: itemId || null });
                s.history.push({ role: "suspect", text: reply, round: draft.round, tension_after: turn.next, leaked, emotion });

                // R10: 첫 질문에서 잠그고, 질문이 0 이 되면 푼다
                if (!draft.locked_suspect_id) draft.locked_suspect_id = id;
                if (s.questions_left === 0) {
                    // R2: 질문 소진 시 표시값도 0, 잠금 해제 (R10)
                    exhaustSuspect(draft, id);
                    // R3: 다섯 명 모두 0 이면 라운드 종료. break 전환이면 같은 쓰기 안에서 감정 (F1)
                    transition = endRoundIfExhausted(draft, appraisableIds);
                }
            });
            const roundEnded = transition.roundEnded;
            const updated = root.suspects[id];
            if (firstOfRound) await syncChatCount({ pool, logger, tag: "chat" }, id, updated.sessions_used);

            // MySQL interrogation_state 테이블에 실시간 저장 (save_id, suspect_id 기준)
            if (pool && saveId) {
                await saveInterrogationStateToDb(pool, saveId, id, updated, logger);
            }

            const bpm = bpmForTurn(updated.tension, leaked);
            logger.log(`[chat] ${suspect.name}: pressure ${pressure}${evidence ? ` + 증거(${evidence.tier}) ${evidence.delta}` : ""} = ${turn.delta} | 긴장도 ${state.tension} -> ${updated.tension} | bpm ${bpm} | 감정 ${emotion}${leaked ? ` | 누설 [${nextSecret.index}]` : ""} | 남은 질문 ${updated.questions_left}`);
            // 동시 요청 때문에 미리 읽지 못한 채 이 턴이 라운드를 끝냈으면, 바로 뒤 쓰기로 감정한다 (멱등이라 겹쳐도 안전)
            await afterRoundTransition({ store, pool, logger }, root, transition);
            const roundQuestionsLeft = Object.values(root.suspects).reduce((sum, x) => sum + x.questions_left, 0);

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
                evidenceRejected: false,
                round: root.round,
                phase: root.phase,
                round_questions_left: roundQuestionsLeft,
                round_ended: roundEnded,
                history: updated.history
            });
        } catch (error) {
            next(error);
        }
    };
}

// ==========================================
// 상태 조회 (GET /api/interrogation/state/:suspect_id)
// ==========================================
export function createStateHandler({ store, pool = null }) {
    return async (req, res, next) => {
        try {
            const id = requireSuspectId(req.params.suspect_id);
            const saveId = await resolveSaveId(req, pool);

            // DB 동기화
            if (pool && saveId) {
                const dbState = await fetchInterrogationStateFromDb(pool, saveId, id);
                if (dbState) {
                    await store.updateGame(draft => {
                        const s = draft.suspects[id];
                        if (s) {
                            if (typeof dbState.tension === "number") s.tension = dbState.tension;
                            if (typeof dbState.questions_left === "number") s.questions_left = dbState.questions_left;
                            if (Array.isArray(dbState.used_item_ids)) s.used_item_ids = dbState.used_item_ids;
                            if (Array.isArray(dbState.leaked_secrets)) s.leaked_secrets = dbState.leaked_secrets;
                            if (Array.isArray(dbState.history)) s.history = dbState.history;
                        }
                    });
                }
            }

            const state = store.get(id);
            res.json({ success: true, ...summarizeState(state, store.getGame()), state });
        } catch (error) {
            next(error);
        }
    };
}

// ==========================================
// 지목 (POST /api/accuse). 1라운드가 끝난 뒤(쉬는 시간·2라운드·종료) 1회 (R7).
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
            const game = store.getGame();
            if (!canAccuse(game)) {
                const all = store.all();
                const remaining = SUSPECT_IDS
                    .filter(sid => all[sid].questions_left > 0)
                    .map(sid => ({ suspect_id: sid, questions_left: all[sid].questions_left }));
                throw new ApiError(409, "ROUND_NOT_FINISHED", "1라운드를 마친 뒤 지목할 수 있습니다.", {
                    round: game.round, phase: game.phase, remaining
                });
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
// 디버그 초기화 (POST /api/reset-tension). 해당 용의자 상태 전체 초기화 + 루트 round 1 · interrogating (R9). 빈 ID 는 400.
// ==========================================
export function createResetHandler({ store, pool = null, logger = console }) {
    return async (req, res, next) => {
        try {
            const raw = req.body?.suspect_id;
            if (raw === undefined || raw === null || String(raw).trim() === "") {
                throw new ApiError(400, "SUSPECT_ID_REQUIRED", "suspect_id 가 필요합니다.");
            }
            const id = requireSuspectId(raw);
            const saveId = await resolveSaveId(req, pool);

            const state = await store.reset(id);
            
            // DB 초기화
            if (pool && saveId) {
                await saveInterrogationStateToDb(pool, saveId, id, state, logger);
                logger.log(`[db] interrogation_state 초기화 완료: save_id=${saveId}, suspect_id=${id}`);
            }

            // interrogation_log.chat_count 도 sessions_used(0) 와 맞춘다 (명세 3-1). 실패는 경고만, start 와 동일 (S3 F3).
            await syncChatCount({ pool, logger, tag: "reset" }, id, state.sessions_used);
            logger.log(`[reset] ${id}: 상태 초기화 (긴장도 ${state.tension})`);
            res.json({ success: true, message: `용의자 [${id}] 상태를 초기화했습니다.`, ...summarizeState(state, store.getGame()) });
        } catch (error) {
            next(error);
        }
    };
}

// ==========================================
// 라운드 (GET /api/round, POST /api/round/next) — Docs/Specs/Interrogation_Rounds.md 3-4
// ==========================================
export function createRoundHandler({ store }) {
    return (req, res, next) => {
        try {
            res.json(summarizeRound(store));
        } catch (error) {
            next(error);
        }
    };
}

// R4: break 일 때만. round+1, interrogating, 다섯 명 충전, 라운드 시작 긴장도 = 현재 긴장도.
export function createNextRoundHandler({ store, logger = console }) {
    return async (req, res, next) => {
        try {
            const game = store.getGame();
            await store.setRound({ round: game.round + 1, phase: "interrogating" }, true, draft => {
                // 같은 쓰기 큐 안에서 다시 검사한다 (동시 요청이 두 번 넘기지 않게)
                if (draft.phase !== "break" || draft.round !== game.round) {
                    throw new ApiError(409, "ROUND_NOT_BREAK", "쉬는 시간에만 다음 라운드를 시작할 수 있습니다.", {
                        round: draft.round, phase: draft.phase
                    });
                }
            });
            logger.log(`[round] ${game.round + 1}라운드 시작 (라운드당 질문 ${store.questionsPerRound})`);
            res.json(summarizeRound(store));
        } catch (error) {
            next(error);
        }
    };
}

// 쉬는 시간 기록 화면용 대화 기록 (GET /api/interrogation/history/:suspect_id).
// 긴장도·누설·감정은 넣지 않는다 (수치 비노출). 옛 기록(round 없음)은 round null.
export function createHistoryHandler({ store, pool = null }) {
    return async (req, res, next) => {
        try {
            const id = requireSuspectId(req.params.suspect_id);
            const saveId = await resolveSaveId(req, pool);

            // DB 동기화
            if (pool && saveId) {
                const dbState = await fetchInterrogationStateFromDb(pool, saveId, id);
                if (dbState) {
                    await store.updateGame(draft => {
                        const s = draft.suspects[id];
                        if (s) {
                            if (typeof dbState.tension === "number") s.tension = dbState.tension;
                            if (typeof dbState.questions_left === "number") s.questions_left = dbState.questions_left;
                            if (Array.isArray(dbState.used_item_ids)) s.used_item_ids = dbState.used_item_ids;
                            if (Array.isArray(dbState.leaked_secrets)) s.leaked_secrets = dbState.leaked_secrets;
                            if (Array.isArray(dbState.history)) s.history = dbState.history;
                        }
                    });
                }
            }

            const turns = store.get(id).history.map(h => ({
                round: Number.isInteger(h.round) ? h.round : null,
                role: h.role === "player" ? "player" : "suspect",
                text: String(h.text ?? ""),
                item_id: h.role === "player" && h.item_id ? h.item_id : null
            }));
            res.json({ success: true, suspect_id: id, turns });
        } catch (error) {
            next(error);
        }
    };
}

// ==========================================
// 발표 모드 (POST /api/demo/*) — Docs/Specs/Demo_Skip.md 3장. 시연 영상 녹화용이고 DEMO_MODE=1 일 때만 등록한다.
// 기존 엔드포인트·상태 규칙은 바꾸지 않는다. 라운드 종료(R3)·감정(F1)·잠금 해제(R10)는 /api/chat 과 같은 함수를 쓴다.
// 대화 기록·비밀 누설 기록·sessions_used 는 건드리지 않는다.
// ==========================================

// 심문 단계가 아니면 409 ROUND_NOT_INTERROGATING. game 은 getGame() 또는 쓰기 큐 안의 draft
function assertInterrogating(game) {
    if (game.phase !== "interrogating") {
        throw new ApiError(409, "ROUND_NOT_INTERROGATING", "심문 단계에서만 쓸 수 있습니다.", {
            round: game.round, phase: game.phase
        });
    }
}

// F8: 그 용의자의 이번 라운드 남은 질문을 0 으로, 잠금 해제. 그걸로 다섯 명이 모두 0 이 되면 평소처럼 라운드 종료.
export function createDemoFinishSuspectHandler({ store, pool = null, logger = console }) {
    return async (req, res, next) => {
        try {
            const id = requireSuspectId(req.body?.suspect_id);
            const game = store.getGame();
            assertInterrogating(game);

            // 이 쓰기가 1라운드를 끝낼 수 있으면 감정 대상 목록을 쓰기 큐 밖에서 미리 읽는다 (/api/chat 과 같은 이유 — 큐 안에서는 DB 를 기다릴 수 없다).
            // 조회가 실패하면 500 이고 상태는 그대로다.
            const all = store.all();
            const mayEndBreak = game.round < ROUNDS && SUSPECT_IDS.every(sid => sid === id || all[sid].questions_left === 0);
            const appraisableIds = mayEndBreak ? await fetchAppraisableIds(pool) : null;

            let transition = { roundEnded: false, forensicsPending: false };
            const root = await store.updateGame(draft => {
                assertInterrogating(draft);
                exhaustSuspect(draft, id);
                transition = endRoundIfExhausted(draft, appraisableIds);
            });
            logger.log(`[demo] ${getSuspect(id).name}: 이번 라운드 질문 끝내기 (잠금 ${root.locked_suspect_id ?? "없음"})`);
            await afterRoundTransition({ store, pool, logger }, root, transition);
            res.json({ ...summarizeRound(store), round_ended: transition.roundEnded });
        } catch (error) {
            next(error);
        }
    };
}

// F9: 다섯 명 모두 남은 질문 0·잠금 해제 -> 라운드 종료 (1라운드 -> break + 감정, 2라운드 -> final)
export function createDemoEndRoundHandler({ store, pool = null, logger = console }) {
    return async (req, res, next) => {
        try {
            const game = store.getGame();
            assertInterrogating(game);

            // 1라운드면 반드시 쉬는 시간 전환이므로 감정 대상 목록을 미리 읽는다
            const appraisableIds = game.round < ROUNDS ? await fetchAppraisableIds(pool) : null;

            let transition = { roundEnded: false, forensicsPending: false };
            const root = await store.updateGame(draft => {
                assertInterrogating(draft);
                for (const sid of Object.keys(draft.suspects)) exhaustSuspect(draft, sid);
                transition = endRoundIfExhausted(draft, appraisableIds);
            });
            logger.log(`[demo] ${root.round}라운드 끝내기`);
            await afterRoundTransition({ store, pool, logger }, root, transition);
            res.json({ ...summarizeRound(store), round_ended: transition.roundEnded });
        } catch (error) {
            next(error);
        }
    };
}

// F10·F11: 그 용의자 긴장도를 0~100 으로 잘라 대입. 라운드 시작 긴장도(바닥)·질문 수는 그대로
export function createDemoTensionHandler({ store, logger = console }) {
    return async (req, res, next) => {
        try {
            const id = requireSuspectId(req.body?.suspect_id);
            const raw = req.body?.tension;
            if (typeof raw !== "number" || !Number.isFinite(raw)) {
                throw new ApiError(400, "INVALID_TENSION", "tension 은 숫자여야 합니다.", { tension: raw ?? null });
            }
            const tension = clamp(Math.round(raw), TENSION_MIN, TENSION_MAX);
            assertInterrogating(store.getGame());

            let before = null;
            await store.updateGame(draft => {
                assertInterrogating(draft);
                before = draft.suspects[id].tension;
                draft.suspects[id].tension = tension;
            });
            const bpm = tensionToBpm(tension);
            logger.log(`[demo] ${getSuspect(id).name}: 긴장도 ${before} -> ${tension} | bpm ${bpm}`);
            res.json({ success: true, suspect_id: id, tension, bpm });
        } catch (error) {
            next(error);
        }
    };
}

// DEMO_MODE 가 "1" 일 때만 발표 모드 라우트를 켠다
export function isDemoMode(env = {}) {
    return String(env?.DEMO_MODE ?? "").trim() === "1";
}

// ==========================================
// 앱 조립
// ==========================================
export function createApp({ store, generate, pool = null, random = Math.random, logger = console, env = process.env } = {}) {
    if (!store) throw new Error("createApp: store 가 필요합니다.");
    if (!generate) throw new Error("createApp: generate 가 필요합니다.");

    // 라운드당 질문 수 (환경변수 QUESTIONS_PER_ROUND, 기본 8). 상태 저장소에 주입해 초기 충전·라운드 전환·초기화가 같이 쓴다.
    const questionsPerRound = resolveQuestionsPerRound(env, logger);
    if (store.questionsPerRound !== questionsPerRound) store.setQuestionsPerRound(questionsPerRound);
    logger.log(`[round] 라운드당 질문 ${questionsPerRound}`);

    const app = express();
    app.use(express.json());
    app.use(cors());

    // 로그인·회원가입 라우터 (Server/routes/auth.js, PR #75). DB 풀은 createApp 에 주입된 것을 쓴다.
    app.use("/api/auth", createAuthRouter(pool));
    
    // 심문 상태 라우터 (ES Module 표준화 및 JWT/save_id 연동)
    app.use('/api/interrogation', createInterrogationRouter(pool));

    // 세션별 세이브로그(인벤토리 등) 라우터
    app.use('/api/savelogs', createSaveLogsRouter(pool));

    const startHandler = createStartHandler({ store, pool });
    app.post("/api/interrogation/start", startHandler);
    app.post("/api/suspects/interrogate", startHandler);
    app.post("/api/interrogation/end", createEndHandler({ store }));
    app.post("/api/chat", createChatHandler({ store, generate, pool, random, logger }));
    app.get("/api/interrogation/state/:suspect_id", createStateHandler({ store, pool }));
    app.get("/api/interrogation/history/:suspect_id", createHistoryHandler({ store, pool }));
    app.get("/api/round", createRoundHandler({ store }));
    app.post("/api/round/next", createNextRoundHandler({ store, logger }));
    app.post("/api/accuse", createAccuseHandler({ store, logger }));
    app.post("/api/reset-tension", createResetHandler({ store, pool, logger }));

    // 발표 모드 (Docs/Specs/Demo_Skip.md). 꺼져 있으면 라우트가 없어 404 다
    if (isDemoMode(env)) {
        app.post("/api/demo/finish-suspect", createDemoFinishSuspectHandler({ store, pool, logger }));
        app.post("/api/demo/end-round", createDemoEndRoundHandler({ store, pool, logger }));
        app.post("/api/demo/tension", createDemoTensionHandler({ store, logger }));
        logger.log("[demo] 발표 모드 켜짐");
    }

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
    // 감정 완료 행은 desc_after 를 desc_r2 로 바꾸고 is_forensics_done(0/1)을 더한다 (Forensics_Round2.md F4).
    // 행 수와 순서는 감정 여부와 무관하게 그대로다 (F5 — 아이템 창이 "슬롯 i = 응답 i" 로 매핑한다). desc_r2 는 응답에 싣지 않는다.
    // 순서는 item_id 오름차순으로 고정한다 (QA_Fix_Flow_Ending.md 7장 — DB 기본 순서에 맡기지 않는다).
    app.get("/api/inventory", async (req, res, next) => {
        try {
            // DB 열은 desc_round1·desc_round2 (Inventory_Column_Rename.md). 응답 필드 이름 desc_after 를 지키려고 별칭으로 읽는다.
            const [rows] = await pool.query("SELECT item_id, room_id, item_name, desc_round1 AS desc_after, desc_round2 AS desc_r2, is_takeable, is_used_in_int FROM items ORDER BY item_id");
            const acquired = new Set(store.getAcquired().map(v => String(v).toLowerCase()));
            const forensics = new Set(store.getForensics().item_ids.map(v => String(v).toLowerCase()));
            const inventory = rows.map(({ desc_r2: descR2, ...row }) => {
                const done = forensics.has(String(row.item_id).toLowerCase());
                const hasR2 = typeof descR2 === "string" && descR2.trim() !== "";
                return {
                    ...row,
                    desc_after: done && hasR2 ? descR2 : row.desc_after,
                    is_acquired: acquired.has(String(row.item_id).toLowerCase()) ? 1 : 0,
                    is_forensics_done: done ? 1 : 0
                };
            });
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

    // 획득 목록 초기화 ("다시 하기"). 감정 상태도 비운다 (Forensics_Round2.md F8). DB is_used_in_int 는 건드리지 않는다 (명세 3-2 ⚠, UNITY-71/N).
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
    // 라운드당 질문 수는 load 전에 정해야 새 상태 파일의 초기 충전이 맞다. 경고·기동 로그는 createApp 이 한 번 찍는다.
    const questionsPerRound = resolveQuestionsPerRound(process.env, { warn() {} });
    const store = createStateStore({ filePath: stateFile, suspects: SUSPECTS, questionsPerRound });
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
