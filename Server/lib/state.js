// 심문 엔진 v2: 용의자 상태 영속화 (명세 3-1). 1차는 JSON 파일, 2차 DB 는 이 모듈만 교체한다.
// - 프로세스 시작 시 load(). 파일이 없으면 캐릭터별 시작 긴장도로 초기화.
// - 쓰기는 임시 파일에 쓴 뒤 rename 으로 원자적 교체. 쓰기 요청은 큐로 직렬화한다.
// - update()·setAccusation()·reset() 은 복제본을 고친 뒤 저장이 성공했을 때만 메모리 상태를 바꾼다 (실패 시 상태 불변).
//   읽기-수정-저장-교체 전체를 같은 큐에 태워 동시 호출이 서로의 변경을 덮어쓰지 않게 한다 (S3 F2).

import fs from "node:fs/promises";
import path from "node:path";
import { SUSPECTS, getSuspect } from "../data/suspects.js";
import { TENSION_MIN, TENSION_MAX, clamp } from "./tension.js";

export const STATE_VERSION = 2;

// 용의자 한 명의 초기 상태
export function createInitialSuspectState(suspect) {
    return {
        suspect_id: suspect.id,
        tension: suspect.startTension,
        sessions_used: 0,
        session_active: false,
        questions_left: 0,
        session_start_tension: suspect.startTension,
        // 세션 밖에서는 0 (questions_left 와 같은 이유). 세션 시작 때 EVIDENCE_PER_SESSION 으로 채운다 (index.js)
        evidence_left: 0,
        used_item_ids: [],
        leaked_secrets: [],
        history: []
    };
}

export function createInitialRootState(suspects = SUSPECTS) {
    const root = {
        version: STATE_VERSION,
        updated_at: null,
        accusation: { done: false, suspect_id: null, isKiller: null, at: null },
        // 현장에서 획득한 증거 item_id 목록 (Docs/Specs/Evidence_Acquisition.md 3-1). 용의자별 reset 과 무관하다.
        acquired_item_ids: [],
        suspects: {}
    };
    for (const id of Object.keys(suspects)) {
        root.suspects[id] = createInitialSuspectState(suspects[id]);
    }
    return root;
}

// 파일에서 읽은 상태를 초기 상태 위에 덮어 누락 필드를 보완한다.
function normalizeRoot(loaded, suspects) {
    const root = createInitialRootState(suspects);
    if (!loaded || typeof loaded !== "object") return root;
    if (loaded.accusation && typeof loaded.accusation === "object") {
        root.accusation = { ...root.accusation, ...loaded.accusation };
    }
    // 획득 목록: 배열이 아니면 빈 배열, 문자열만 남기고 중복 제거
    root.acquired_item_ids = Array.isArray(loaded.acquired_item_ids)
        ? [...new Set(loaded.acquired_item_ids.filter(v => typeof v === "string" && v.trim() !== ""))]
        : [];
    const src = loaded.suspects && typeof loaded.suspects === "object" ? loaded.suspects : {};
    for (const id of Object.keys(root.suspects)) {
        const s = src[id];
        if (!s || typeof s !== "object") continue;
        const base = root.suspects[id];
        const merged = { ...base, ...s, suspect_id: id };
        merged.tension = clamp(Number.isFinite(merged.tension) ? merged.tension : base.tension, TENSION_MIN, TENSION_MAX);
        merged.session_start_tension = clamp(
            Number.isFinite(merged.session_start_tension) ? merged.session_start_tension : merged.tension,
            TENSION_MIN, TENSION_MAX);
        merged.sessions_used = Number.isFinite(merged.sessions_used) ? merged.sessions_used : 0;
        merged.questions_left = Number.isFinite(merged.questions_left) ? merged.questions_left : 0;
        merged.evidence_left = Number.isFinite(merged.evidence_left) ? merged.evidence_left : 0;
        merged.session_active = Boolean(merged.session_active);
        merged.used_item_ids = Array.isArray(merged.used_item_ids) ? merged.used_item_ids : [];
        merged.leaked_secrets = Array.isArray(merged.leaked_secrets) ? merged.leaked_secrets : [];
        merged.history = Array.isArray(merged.history) ? merged.history : [];
        root.suspects[id] = merged;
    }
    return root;
}

function deepClone(value) {
    return JSON.parse(JSON.stringify(value));
}

// 상태 저장소. filePath 가 null 이면 메모리 전용 (테스트용).
export function createStateStore({ filePath, suspects = SUSPECTS, logger = console } = {}) {
    let root = createInitialRootState(suspects);
    let writeQueue = Promise.resolve();

    async function writeAtomic(nextRoot) {
        if (!filePath) return;
        const dir = path.dirname(filePath);
        const tmp = `${filePath}.${process.pid}.tmp`;
        await fs.mkdir(dir, { recursive: true });
        await fs.writeFile(tmp, JSON.stringify(nextRoot, null, 2), "utf8");
        await fs.rename(tmp, filePath);
    }

    // 쓰기를 직렬화한다. 앞선 쓰기가 실패해도 다음 쓰기는 진행한다.
    function persist(nextRoot) {
        const snapshot = deepClone(nextRoot);
        const run = writeQueue.then(() => writeAtomic(snapshot));
        writeQueue = run.catch(() => {});
        return run;
    }

    // 갱신을 직렬화한다. build(root) 가 새 root 를 만들고, 저장이 성공하면 그때 메모리를 교체한다.
    // 앞선 갱신이 끝난 뒤의 root 로 build 를 실행하므로 동시 호출이 서로의 변경을 잃지 않는다.
    // 저장 실패 시 root 는 그대로이고, 다음 갱신은 계속 진행한다.
    function commit(build) {
        const run = writeQueue.then(async () => {
            const nextRoot = build(root);
            await writeAtomic(deepClone(nextRoot));
            root = nextRoot;
            return nextRoot;
        });
        writeQueue = run.catch(() => {});
        return run;
    }

    async function load() {
        if (!filePath) return root;
        let text;
        try {
            text = await fs.readFile(filePath, "utf8");
        } catch (err) {
            if (err.code === "ENOENT") {
                root = createInitialRootState(suspects);
                await persist(root);
                logger.log(`[state] 상태 파일이 없어 초기화했습니다: ${filePath}`);
                return root;
            }
            throw err;
        }
        try {
            root = normalizeRoot(JSON.parse(text), suspects);
        } catch (err) {
            // 손상된 파일은 백업해 두고 초기화한다.
            const backup = `${filePath}.corrupt-${Date.now()}`;
            await fs.rename(filePath, backup).catch(() => {});
            logger.warn(`[state] 상태 파일 파싱 실패. ${backup} 로 옮기고 초기화합니다: ${err.message}`);
            root = createInitialRootState(suspects);
            await persist(root);
        }
        return root;
    }

    function assertId(id) {
        if (!root.suspects[id]) throw new Error(`알 수 없는 suspect_id: ${id}`);
    }

    // 읽기 전용 복제본
    function get(id) {
        assertId(id);
        return deepClone(root.suspects[id]);
    }

    function all() {
        return deepClone(root.suspects);
    }

    function getAccusation() {
        return deepClone(root.accusation);
    }

    // 복제본을 mutator 로 고친 뒤 저장. 저장 성공 시에만 메모리 상태를 교체한다.
    async function update(id, mutator) {
        assertId(id);
        const nextRoot = await commit(current => {
            const draft = deepClone(current.suspects[id]);
            mutator(draft);
            return {
                ...current,
                updated_at: new Date().toISOString(),
                suspects: { ...current.suspects, [id]: draft }
            };
        });
        return deepClone(nextRoot.suspects[id]);
    }

    async function setAccusation(accusation) {
        const nextRoot = await commit(current => ({
            ...current,
            updated_at: new Date().toISOString(),
            accusation: { ...accusation }
        }));
        return deepClone(nextRoot.accusation);
    }

    // 디버그 초기화: 해당 용의자 상태 전체를 초기값으로. 지목 기록도 함께 지운다 (2026-09-11 확정).
    async function reset(id) {
        assertId(id);
        const suspect = suspects[id] || getSuspect(id);
        const nextRoot = await commit(current => ({
            ...current,
            updated_at: new Date().toISOString(),
            accusation: { done: false, suspect_id: null, isKiller: null, at: null },
            suspects: { ...current.suspects, [id]: createInitialSuspectState(suspect) }
        }));
        return deepClone(nextRoot.suspects[id]);
    }

    // ------------------------------------------------------------
    // 증거 획득 목록 (Docs/Specs/Evidence_Acquisition.md 3-1)
    // ------------------------------------------------------------

    // 획득한 item_id 목록 (복제본)
    function getAcquired() {
        return [...root.acquired_item_ids];
    }

    // 없으면 추가, 있으면 그대로 (멱등). 갱신된 배열의 복제본을 돌려준다.
    async function acquire(itemId) {
        const id = String(itemId ?? "").trim();
        if (!id) throw new Error("acquire: item_id 가 비어 있습니다.");
        const nextRoot = await commit(current => {
            if (current.acquired_item_ids.includes(id)) return current;
            return {
                ...current,
                updated_at: new Date().toISOString(),
                acquired_item_ids: [...current.acquired_item_ids, id]
            };
        });
        return [...nextRoot.acquired_item_ids];
    }

    // 획득 목록만 비운다. 용의자 상태·지목 기록은 건드리지 않는다.
    async function resetAcquired() {
        const nextRoot = await commit(current => ({
            ...current,
            updated_at: new Date().toISOString(),
            acquired_item_ids: []
        }));
        return [...nextRoot.acquired_item_ids];
    }

    // 대기 중인 쓰기가 끝날 때까지 기다린다 (테스트·종료용)
    async function flush() {
        await writeQueue;
    }

    return {
        load, get, all, getAccusation, update, setAccusation, reset,
        getAcquired, acquire, resetAcquired,
        flush, get filePath() { return filePath; }
    };
}
