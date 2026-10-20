// 테스트 공용: 가짜 generate·DB 풀, 앱 기동, 라운드 강제 종료. (package.json 의 test/*.test.js 에 걸리지 않는 이름)
import { createApp } from "../index.js";
import { createStateStore } from "../lib/state.js";
import { ROUNDS } from "../lib/tension.js";
import { EVIDENCE_TIERS } from "../data/suspects.js";

export const silent = { log() {}, warn() {}, error() {} };

// 가짜 generate: 큐에서 응답을 꺼내 돌려준다. 호출 인자를 기록한다.
export function fakeGenerate(queue = []) {
    const calls = [];
    const fn = async (args) => {
        calls.push(args);
        const next = queue.length ? queue.shift() : { pressure: 5, reply: "글쎄요.", emotion: "normal", leakedSecretIndex: -1 };
        if (next instanceof Error) throw next;
        if (typeof next === "function") return next(args);
        return { text: JSON.stringify(next), isRetried: false };
    };
    fn.calls = calls;
    fn.queue = queue;
    return fn;
}

// 가짜 items 테이블 (증거 획득 테스트용). 실제 DB 의 일부만 흉내 낸다. 열 이름은 실제 DB 와 같게 둔다 (Inventory_Column_Rename.md).
export const FAKE_ITEMS = [
    { item_id: "dress", room_id: "room_keep", item_name: "드레스", desc_round1: "찢긴 드레스", desc_round2: null, is_takeable: 1, is_used_in_int: 0 },
    { item_id: "yearbook", room_id: "room_lodging", item_name: "졸업앨범", desc_round1: "졸업앨범", desc_round2: null, is_takeable: 1, is_used_in_int: 0 },
    { item_id: "park_tb", room_id: "room_lodging", item_name: "박미녀 태블릿", desc_round1: "태블릿", desc_round2: null, is_takeable: 1, is_used_in_int: 0 },
    { item_id: "insulin", room_id: "room_lodging", item_name: "인슐린", desc_round1: "인슐린", desc_round2: null, is_takeable: 1, is_used_in_int: 0 },
    { item_id: "fixed_vase", room_id: "room_keep", item_name: "고정 꽃병", desc_round1: "꽃병", desc_round2: null, is_takeable: 0, is_used_in_int: 0 }
];

// "SELECT a, b AS c FROM items [ORDER BY col]" 의 열 목록대로 행을 깎는다. 없는 열을 고르면 실제 MySQL 처럼 던진다 (ER_BAD_FIELD_ERROR).
// ORDER BY 가 있으면 그 열 오름차순으로 정렬한다 (없으면 넣은 순서 그대로 — DB 기본 순서 흉내).
function projectItems(sql, items) {
    const m = /^\s*SELECT\s+([\s\S]+?)\s+FROM\s+items(?:\s+ORDER\s+BY\s+(\w+))?\s*$/i.exec(sql);
    if (!m) return items.map(i => ({ ...i }));
    if (m[2]) {
        const key = m[2];
        items = [...items].sort((a, b) => (String(a[key]) < String(b[key]) ? -1 : String(a[key]) > String(b[key]) ? 1 : 0));
    }
    const cols = m[1].split(",").map(part => {
        const [, col, alias] = /^\s*(\w+)(?:\s+AS\s+(\w+))?\s*$/i.exec(part) || [];
        if (!col) throw new Error(`fakePool: SELECT 열을 해석하지 못했다: ${part.trim()}`);
        return { col, alias: alias || col };
    });
    return items.map(i => {
        const row = {};
        for (const { col, alias } of cols) {
            if (!(col in i)) throw Object.assign(new Error(`Unknown column '${col}' in 'field list'`), { code: "ER_BAD_FIELD_ERROR" });
            row[alias] = i[col];
        }
        return row;
    });
}

// 가짜 DB 풀: 쿼리 기록 + items 조회만 응답
export function fakePool(items = FAKE_ITEMS) {
    const queries = [];
    return {
        queries,
        async query(sql, params) {
            queries.push({ sql, params });
            if (sql.startsWith("UPDATE interrogation_log")) return [{ affectedRows: 1 }];
            if (sql.startsWith("INSERT")) return [{ affectedRows: 1 }];
            if (sql.includes("FROM items WHERE item_id = ?")) {
                const want = String(params[0]).toLowerCase();
                return [items.filter(i => i.item_id.toLowerCase() === want).map(i => ({ item_id: i.item_id, is_takeable: i.is_takeable }))];
            }
            // 감정 대상 목록 (Forensics_Round2.md F2)
            if (sql.includes("FROM items WHERE is_appraisable = 1")) {
                return [items.filter(i => Number(i.is_appraisable)).map(i => ({ item_id: i.item_id }))];
            }
            if (sql.includes("FROM items")) return [projectItems(sql, items)];
            // 증거 등급 표: 운영 evidence_relevance 와 같은 내용(서버 상수)으로 답한다. 행 모양은 운영 표와 같게 {tier}
            if (sql.includes("FROM evidence_relevance")) {
                const tier = EVIDENCE_TIERS[params[0]]?.[String(params[1]).toLowerCase()];
                return [tier ? [{ tier }] : []];
            }
            return [[]];
        }
    };
}

export async function startServer({ generate, pool, random, env = {}, store } = {}) {
    const st = store || createStateStore({ filePath: null });
    const gen = generate || fakeGenerate();
    const app = createApp({ store: st, generate: gen, pool: pool || fakePool(), random: random || (() => 0.99), logger: silent, env });
    const server = await new Promise(resolve => {
        const s = app.listen(0, () => resolve(s));
    });
    const base = `http://127.0.0.1:${server.address().port}`;
    const call = async (method, path, body) => {
        const res = await fetch(base + path, {
            method,
            headers: { "content-type": "application/json" },
            body: body === undefined ? undefined : JSON.stringify(body)
        });
        return { status: res.status, body: await res.json() };
    };
    const close = () => new Promise(resolve => server.close(resolve));
    return { store: st, generate: gen, call, close, base };
}

// 질문을 다 쓴 것처럼 현재 라운드를 끝낸다 (다섯 명 질문·증거 0, 잠금 해제, break 또는 final). API 로 40회를 돌리지 않는 테스트용.
export async function endRoundDirectly(store) {
    return store.updateGame(draft => {
        for (const s of Object.values(draft.suspects)) {
            s.questions_left = 0;
            s.evidence_left = 0;
            s.session_active = false;
        }
        draft.locked_suspect_id = null;
        draft.phase = draft.round >= ROUNDS ? "final" : "break";
    });
}
