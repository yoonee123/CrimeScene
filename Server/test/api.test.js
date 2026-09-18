// 5-B API: 가짜 generate 로 세션 409·질문 소진·증거 거절·재제출 거절·지목 조건·생성 실패 시 상태 불변
import { test } from "node:test";
import assert from "node:assert/strict";
import { createApp, summarizeState, NOT_ACQUIRED_MESSAGE } from "../index.js";
import { createStateStore } from "../lib/state.js";
import { SUSPECTS, SUSPECT_IDS } from "../data/suspects.js";
import { QUESTIONS_PER_SESSION, EVIDENCE_PER_SESSION, tensionToBpm, LEAK_BPM_SPIKE } from "../lib/tension.js";

const silent = { log() {}, warn() {}, error() {} };

// 가짜 generate: 큐에서 응답을 꺼내 돌려준다. 호출 인자를 기록한다.
function fakeGenerate(queue = []) {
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

// 가짜 items 테이블 (증거 획득 테스트용). 실제 DB 의 일부만 흉내 낸다.
const FAKE_ITEMS = [
    { item_id: "dress", room_id: "room_keep", item_name: "드레스", desc_after: "찢긴 드레스", is_takeable: 1, is_used_in_int: 0 },
    { item_id: "yearbook", room_id: "room_lodging", item_name: "졸업앨범", desc_after: "졸업앨범", is_takeable: 1, is_used_in_int: 0 },
    { item_id: "park_tb", room_id: "room_lodging", item_name: "박미녀 태블릿", desc_after: "태블릿", is_takeable: 1, is_used_in_int: 0 },
    { item_id: "insulin", room_id: "room_lodging", item_name: "인슐린", desc_after: "인슐린", is_takeable: 1, is_used_in_int: 0 },
    { item_id: "fixed_vase", room_id: "room_keep", item_name: "고정 꽃병", desc_after: "꽃병", is_takeable: 0, is_used_in_int: 0 }
];

// 가짜 DB 풀: 쿼리 기록 + items 조회만 응답
function fakePool(items = FAKE_ITEMS) {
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
            if (sql.includes("FROM items")) return [items.map(i => ({ ...i }))];
            return [[]];
        }
    };
}

async function startServer({ generate, pool, random } = {}) {
    const store = createStateStore({ filePath: null });
    const gen = generate || fakeGenerate();
    const app = createApp({ store, generate: gen, pool: pool || fakePool(), random: random || (() => 0.99), logger: silent, env: {} });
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
    return { store, generate: gen, call, close };
}

test("start: 세션 시작 요약, 별칭 경로, chat_count 를 sessions_used 로 동기화", async () => {
    const pool = fakePool();
    const s = await startServer({ pool });
    try {
        const r1 = await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
        assert.equal(r1.status, 200);
        assert.equal(r1.body.success, true);
        assert.equal(r1.body.sessions_used, 1);
        assert.equal(r1.body.questions_left, QUESTIONS_PER_SESSION);
        assert.equal(r1.body.evidence_left, EVIDENCE_PER_SESSION);
        assert.equal(r1.body.tension, 25);
        assert.equal(r1.body.bpm, tensionToBpm(25));
        assert.equal(pool.queries[0].params[0], 1);
        assert.equal(pool.queries[0].params[1], "swan");

        // 활성 세션 중 재호출은 이어 가기 (세션 소비 없음)
        const r2 = await s.call("POST", "/api/suspects/interrogate", { suspect_id: "swan" });
        assert.equal(r2.status, 200);
        assert.equal(r2.body.resumed, true);
        assert.equal(r2.body.sessions_used, 1);

        // 종료 후 별칭 경로로 두 번째 세션
        await s.call("POST", "/api/interrogation/end", { suspect_id: "swan" });
        const r3 = await s.call("POST", "/api/suspects/interrogate", { suspect_id: "gimbaekjo" });
        assert.equal(r3.status, 200);
        assert.equal(r3.body.sessions_used, 2);
        assert.equal(r3.body.suspect_id, "swan");
        assert.equal(pool.queries.at(-1).params[0], 2);
    } finally { await s.close(); }
});

test("start: 세션 2회 소진 후 409 NO_SESSIONS_LEFT", async () => {
    const s = await startServer();
    try {
        for (let i = 0; i < 2; i++) {
            await s.call("POST", "/api/interrogation/start", { suspect_id: "director" });
            await s.call("POST", "/api/interrogation/end", { suspect_id: "director" });
        }
        const r = await s.call("POST", "/api/interrogation/start", { suspect_id: "director" });
        assert.equal(r.status, 409);
        assert.equal(r.body.code, "NO_SESSIONS_LEFT");
        assert.equal(r.body.success, false);
    } finally { await s.close(); }
});

test("미등록 suspect_id 는 모든 경로에서 400", async () => {
    const s = await startServer();
    try {
        for (const [m, p] of [
            ["POST", "/api/interrogation/start"], ["POST", "/api/interrogation/end"], ["POST", "/api/chat"],
            ["POST", "/api/accuse"], ["POST", "/api/reset-tension"], ["POST", "/api/suspects/interrogate"]
        ]) {
            const r = await s.call(m, p, { suspect_id: "nobody", message: "안녕" });
            assert.equal(r.status, 400, `${m} ${p}`);
            assert.equal(r.body.code, "UNKNOWN_SUSPECT");
        }
        const g = await s.call("GET", "/api/interrogation/state/nobody");
        assert.equal(g.status, 400);
        const r = await s.call("POST", "/api/reset-tension", {});
        assert.equal(r.status, 400);
        assert.equal(r.body.code, "SUSPECT_ID_REQUIRED");
    } finally { await s.close(); }
});

test("chat: 활성 세션 없으면 409 NO_QUESTIONS_LEFT, 빈 요청은 400", async () => {
    const s = await startServer();
    try {
        const r = await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "어디 있었죠?" });
        assert.equal(r.status, 409);
        assert.equal(r.body.code, "NO_QUESTIONS_LEFT");
        await s.call("POST", "/api/interrogation/start", { suspect_id: "beautiful" });
        const e = await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "", is_item: false, item_id: "" });
        assert.equal(e.status, 400);
        assert.equal(e.body.code, "EMPTY_REQUEST");
    } finally { await s.close(); }
});

test("chat: 기존 응답 필드 유지 + 신규 필드, 점수 반영, 기록 누적", async () => {
    const generate = fakeGenerate([
        { pressure: 18, reply: "아, 앨범이요? 그냥 동창한테 받은 거예요.", emotion: "nervous", leakedSecretIndex: -1 }
    ]);
    const s = await startServer({ generate });
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "beautiful" });
        const r = await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "이 졸업앨범은 왜 갖고 있죠?", is_item: false, item_id: "" });
        assert.equal(r.status, 200);
        const b = r.body;
        // 기존 필드 이름·타입
        assert.equal(b.success, true);
        assert.equal(b.suspect_id, "beautiful");
        assert.equal(typeof b.response, "string");
        assert.equal(b.emotion, "nervous");
        assert.equal(b.tension, 28);
        assert.equal(b.tensionDelta, 18);
        assert.equal(b.bpm, tensionToBpm(28));
        assert.equal(b.evidenceValid, false);
        assert.equal(b.deceptive, true);
        assert.equal(b.caseResolved, false);
        assert.equal(b.isRetried, false);
        // 신규 필드
        assert.equal(b.questions_left, QUESTIONS_PER_SESSION - 1);
        assert.equal(b.evidence_left, EVIDENCE_PER_SESSION);
        assert.equal(b.leaked, false);
        assert.equal(b.pressure, 18);
        assert.equal(b.evidenceDelta, 0);
        assert.equal(b.evidenceRejected, false);

        // 프롬프트에 persona 와 질문이 들어갔다
        const args = generate.calls[0];
        assert.ok(args.systemInstruction.includes("# Role:"));
        assert.ok(args.contents.includes("수사관: 이 졸업앨범은 왜 갖고 있죠?"));
        assert.equal(args.responseSchema.type, "OBJECT");

        const st = s.store.get("beautiful");
        assert.equal(st.history.length, 2);
        assert.equal(st.history[0].role, "player");
        assert.equal(st.history[1].role, "suspect");
        assert.equal(st.history[1].tension_after, 28);

        // 두 번째 호출의 사용자 프롬프트에 기록이 실린다
        await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "그래서요?" });
        assert.ok(generate.calls[1].contents.includes("용의자: 아, 앨범이요?"));
    } finally { await s.close(); }
});

test("chat: 압박 포인트 키워드 없는 15점 이상은 10으로, 세션 바닥 적용", async () => {
    const generate = fakeGenerate([
        { pressure: 20, reply: "네?", emotion: "normal", leakedSecretIndex: -1 },
        { pressure: -10, reply: "고마워요.", emotion: "smirk", leakedSecretIndex: -1 },
        { pressure: -10, reply: "고마워요.", emotion: "smirk", leakedSecretIndex: -1 }
    ]);
    const s = await startServer({ generate });
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "screening" }); // 시작 5
        const r1 = await s.call("POST", "/api/chat", { suspect_id: "screening", message: "오늘 날씨 어때요?" });
        assert.equal(r1.body.pressure, 10);
        assert.equal(r1.body.tension, 15);
        const r2 = await s.call("POST", "/api/chat", { suspect_id: "screening", message: "멋지시네요." });
        assert.equal(r2.body.pressure, -10);
        assert.equal(r2.body.tension, 5);
        assert.equal(r2.body.tensionDelta, -10);
        const r3 = await s.call("POST", "/api/chat", { suspect_id: "screening", message: "정말 멋지세요." });
        assert.equal(r3.body.tension, 5);
        assert.equal(r3.body.tensionDelta, 0);
    } finally { await s.close(); }
});

test("chat: 질문 소진 시 세션 자동 종료, 이후 409", async () => {
    const s = await startServer();
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "reporter" });
        let last;
        for (let i = 0; i < QUESTIONS_PER_SESSION; i++) {
            last = await s.call("POST", "/api/chat", { suspect_id: "reporter", message: `질문 ${i}` });
            assert.equal(last.status, 200);
        }
        assert.equal(last.body.questions_left, 0);
        assert.equal(last.body.session_active, false);
        const st = s.store.get("reporter");
        assert.equal(st.session_active, false);
        assert.equal(st.history.length, QUESTIONS_PER_SESSION * 2);
        const r = await s.call("POST", "/api/chat", { suspect_id: "reporter", message: "하나만 더" });
        assert.equal(r.status, 409);
        assert.equal(r.body.code, "NO_QUESTIONS_LEFT");
        // 두 번째 세션은 기록·긴장도가 이어진다
        const r2 = await s.call("POST", "/api/interrogation/start", { suspect_id: "reporter" });
        assert.equal(r2.body.sessions_used, 2);
        assert.equal(r2.body.tension, st.tension);
        assert.equal(s.store.get("reporter").session_start_tension, st.tension);
    } finally { await s.close(); }
});

test("chat: 증거 등급 반영, 세션당 1회 제한,같은 item 재제출 거절 (질문 미소비)", async () => {
    const generate = fakeGenerate([
        { pressure: 0, reply: "그, 그건...", emotion: "panic", leakedSecretIndex: -1 },
        { pressure: 0, reply: "이건 제 게 아닌데요.", emotion: "normal", leakedSecretIndex: -1 }
    ]);
    const s = await startServer({ generate });
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" }); // 시작 25
        for (const id of ["dress", "park_tb", "insulin"]) await s.store.acquire(id); // 획득 선행 (미획득은 NOT_ACQUIRED)
        // 결정적 증거만 제출 (메시지 없음): round(1.0 * 15 * 0.75) = 11
        const r1 = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "", is_item: true, item_id: "dress" });
        assert.equal(r1.status, 200);
        assert.equal(r1.body.evidenceValid, true);
        assert.equal(r1.body.pressure, 0);
        assert.equal(r1.body.evidenceDelta, 11);
        assert.equal(r1.body.tension, 36);
        assert.equal(r1.body.evidence_left, 0);
        assert.equal(r1.body.questions_left, QUESTIONS_PER_SESSION - 1);
        assert.ok(generate.calls[0].systemInstruction.includes("말없이 물건을 내밀었다"));

        // 같은 item 재제출 -> 거절, 상태 불변 (횟수도 소진 상태지만 사유는 재제출이 우선)
        const before = s.store.get("swan");
        const r2 = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "이거 또", is_item: true, item_id: "dress" });
        assert.equal(r2.status, 200);
        assert.equal(r2.body.evidenceRejected, true);
        assert.equal(r2.body.rejectReason, "ITEM_ALREADY_USED");
        assert.equal(r2.body.response, SUSPECTS.swan.rejectReply);
        assert.equal(r2.body.tension, 36);
        assert.equal(r2.body.tensionDelta, 0);
        assert.equal(r2.body.evidenceValid, false);
        assert.equal(r2.body.caseResolved, false);
        assert.equal(r2.body.questions_left, QUESTIONS_PER_SESSION - 1);
        assert.deepEqual(s.store.get("swan"), before);
        assert.equal(generate.calls.length, 1);

        // 같은 세션의 두 번째 증거 -> 세션 횟수 소진 거절
        const r3 = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "", is_item: true, item_id: "park_tb" });
        assert.equal(r3.body.evidenceRejected, true);
        assert.equal(r3.body.rejectReason, "NO_EVIDENCE_LEFT");
        assert.equal(r3.body.questions_left, QUESTIONS_PER_SESSION - 1);
        assert.equal(generate.calls.length, 1);

        // 두 번째 세션 (바닥 36). 무관 증거: round(-0.5 * 15 * (0.5 + 0.36)) = round(-6.45) = -6, 바닥에 막혀 36 유지
        await s.call("POST", "/api/interrogation/end", { suspect_id: "swan" });
        await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
        const r4 = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "이건 뭐죠?", is_item: true, item_id: "insulin" });
        assert.equal(r4.body.evidenceRejected, false);
        assert.equal(r4.body.evidenceValid, false);
        assert.equal(r4.body.evidenceDelta, -6);
        assert.equal(r4.body.tension, 36);
        assert.equal(r4.body.tensionDelta, 0);
        assert.equal(r4.body.evidence_left, 0);
        assert.equal(generate.calls.length, 2);
    } finally { await s.close(); }
});

// ==========================================
// 세션 경계 회귀 (Docs/Specs/Evidence_Per_Session.md 6장 2~7번. 1번은 state.test.js)
// ==========================================
test("증거 세션 단위 2·3: start 후 evidence_left 1, 1회 제출하면 0 이고 used_item_ids 에 기록", async () => {
    const s = await startServer();
    try {
        assert.equal(s.store.get("beautiful").evidence_left, 0);
        const st = await s.call("POST", "/api/interrogation/start", { suspect_id: "beautiful" });
        assert.equal(st.body.resumed, false);
        assert.equal(st.body.evidence_left, 1);
        assert.equal(s.store.get("beautiful").evidence_left, 1);

        await s.store.acquire("yearbook");
        const r = await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "이건 뭐죠", is_item: true, item_id: "yearbook" });
        assert.equal(r.status, 200);
        assert.equal(r.body.evidenceRejected, false);
        assert.equal(r.body.evidence_left, 0);
        const after = s.store.get("beautiful");
        assert.equal(after.evidence_left, 0);
        assert.deepEqual(after.used_item_ids, ["yearbook"]);
    } finally { await s.close(); }
});

test("증거 세션 단위 4: 같은 세션의 두 번째 증거는 NO_EVIDENCE_LEFT 거절, 질문·긴장도·상태 불변", async () => {
    const generate = fakeGenerate();
    const s = await startServer({ generate });
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "beautiful" });
        for (const id of ["yearbook", "dress"]) await s.store.acquire(id);
        const r1 = await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "이건 뭐죠", is_item: true, item_id: "yearbook" });
        const before = s.store.get("beautiful");

        const r2 = await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "이것도 보시죠", is_item: true, item_id: "dress" });
        assert.equal(r2.status, 200);
        assert.equal(r2.body.evidenceRejected, true);
        assert.equal(r2.body.rejectReason, "NO_EVIDENCE_LEFT");
        assert.equal(r2.body.response, SUSPECTS.beautiful.rejectReply);
        assert.equal(r2.body.questions_left, r1.body.questions_left);
        assert.equal(r2.body.tension, r1.body.tension);
        assert.equal(r2.body.tensionDelta, 0);
        assert.equal(r2.body.evidence_left, 0);
        assert.deepEqual(s.store.get("beautiful"), before);
        assert.equal(generate.calls.length, 1);
    } finally { await s.close(); }
});

test("증거 세션 단위 5·6: 종료하면 0, 두 번째 세션에서 다시 1, 1차 세션 증거는 ITEM_ALREADY_USED", async () => {
    const generate = fakeGenerate();
    const s = await startServer({ generate });
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "beautiful" });
        for (const id of ["yearbook", "dress"]) await s.store.acquire(id);
        await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "이건 뭐죠", is_item: true, item_id: "yearbook" });

        // 증거를 쓰지 않고 끝내도 비활성 세션의 표시값은 0 (director 로 확인)
        await s.call("POST", "/api/interrogation/start", { suspect_id: "director" });
        const endUnused = await s.call("POST", "/api/interrogation/end", { suspect_id: "director" });
        assert.equal(endUnused.body.ended, true);
        assert.equal(endUnused.body.evidence_left, 0);

        const end = await s.call("POST", "/api/interrogation/end", { suspect_id: "beautiful" });
        assert.equal(end.body.evidence_left, 0);
        const st2 = await s.call("POST", "/api/interrogation/start", { suspect_id: "beautiful" });
        assert.equal(st2.body.resumed, false);
        assert.equal(st2.body.sessions_used, 2);
        assert.equal(st2.body.evidence_left, 1);
        // 재제출 금지는 세션을 넘어 유지된다
        assert.deepEqual(s.store.get("beautiful").used_item_ids, ["yearbook"]);

        const before = s.store.get("beautiful");
        const again = await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "다시 보시죠", is_item: true, item_id: "YearBook" });
        assert.equal(again.body.evidenceRejected, true);
        assert.equal(again.body.rejectReason, "ITEM_ALREADY_USED");
        assert.equal(again.body.questions_left, QUESTIONS_PER_SESSION);
        assert.equal(again.body.evidence_left, 1);
        assert.deepEqual(s.store.get("beautiful"), before);
        assert.equal(generate.calls.length, 1);

        // 거절은 횟수를 쓰지 않으므로 다른 증거는 낼 수 있다
        const other = await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "그럼 이건요", is_item: true, item_id: "dress" });
        assert.equal(other.body.evidenceRejected, false);
        assert.equal(other.body.evidence_left, 0);
        assert.deepEqual(s.store.get("beautiful").used_item_ids, ["yearbook", "dress"]);
    } finally { await s.close(); }
});

// 명세 4-3 질문 소진 자동 종료: 증거를 안 내고 질문을 다 써도 끝난 세션의 evidence_left 는 0 이다.
test("증거 세션 단위: 증거 없이 질문을 소진해 자동 종료되면 evidence_left 0 (chat 응답·state 조회)", async () => {
    const s = await startServer();
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "reporter" });
        let last;
        for (let i = 0; i < QUESTIONS_PER_SESSION; i++) {
            last = await s.call("POST", "/api/chat", { suspect_id: "reporter", message: `질문 ${i}` });
            assert.equal(last.status, 200);
            // 마지막 질문 전까지는 증거 횟수가 남아 있다
            if (i < QUESTIONS_PER_SESSION - 1) assert.equal(last.body.evidence_left, 1);
        }
        assert.equal(last.body.questions_left, 0);
        assert.equal(last.body.session_active, false);
        assert.equal(last.body.evidence_left, 0);

        const g = await s.call("GET", "/api/interrogation/state/reporter");
        assert.equal(g.status, 200);
        assert.equal(g.body.session_active, false);
        assert.equal(g.body.evidence_left, 0);
        assert.equal(g.body.state.evidence_left, 0);
        assert.deepEqual(g.body.state.used_item_ids, []);

        // 다음 세션은 다시 1
        const st2 = await s.call("POST", "/api/interrogation/start", { suspect_id: "reporter" });
        assert.equal(st2.body.evidence_left, 1);
    } finally { await s.close(); }
});

// 이 변경의 핵심 회귀 지점: 이어 가기(resumed)는 store.update 를 타지 않으므로 증거 횟수가 되살아나면 안 된다.
test("증거 세션 단위 7: 활성 세션 중 start 재호출(resumed)은 evidence_left 를 되살리지 않는다", async () => {
    const generate = fakeGenerate();
    const s = await startServer({ generate });
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "beautiful" });
        for (const id of ["yearbook", "dress"]) await s.store.acquire(id);
        await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "이건 뭐죠", is_item: true, item_id: "yearbook" });

        for (const p of ["/api/interrogation/start", "/api/suspects/interrogate"]) {
            const r = await s.call("POST", p, { suspect_id: "beautiful" });
            assert.equal(r.status, 200, p);
            assert.equal(r.body.resumed, true, p);
            assert.equal(r.body.sessions_used, 1, p);
            assert.equal(r.body.evidence_left, 0, p);
            assert.equal(r.body.questions_left, QUESTIONS_PER_SESSION - 1, p);
        }
        assert.equal(s.store.get("beautiful").evidence_left, 0);

        const rej = await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "이것도요", is_item: true, item_id: "dress" });
        assert.equal(rej.body.evidenceRejected, true);
        assert.equal(rej.body.rejectReason, "NO_EVIDENCE_LEFT");
        assert.equal(generate.calls.length, 1);
    } finally { await s.close(); }
});

test("chat: 누설 주사위와 사다리 순서, 누설 턴 bpm 스파이크", async () => {
    // 첫 호출: 주사위 성공, 모델이 엉뚱한 단계(2)를 흘렸다고 함 -> 무시
    // 둘째 호출: 주사위 성공, 다음 단계(0) -> 기록
    // 셋째 호출: 주사위 실패 -> 모델이 0 을 흘렸다 해도 무시
    const generate = fakeGenerate([
        { pressure: 20, reply: "…", emotion: "nervous", leakedSecretIndex: 2 },
        { pressure: 20, reply: "약은... 그냥 치료제예요.", emotion: "nervous", leakedSecretIndex: 0 },
        { pressure: 5, reply: "…", emotion: "nervous", leakedSecretIndex: 1 }
    ]);
    const rolls = [0.0, 0.0, 0.99];
    const s = await startServer({ generate, random: () => rolls.shift() });
    try {
        const store = s.store;
        await store.update("swan", st => { st.tension = 60; });
        await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });

        const r1 = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "약 얘기 좀 하죠." });
        assert.equal(r1.body.leaked, false);
        assert.deepEqual(store.get("swan").leaked_secrets, []);
        assert.ok(generate.calls[0].systemInstruction.includes(`[0] "${SUSPECTS.swan.secrets[0].text}"`));

        const r2 = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "약 얘기 계속." });
        assert.equal(r2.body.leaked, true);
        assert.equal(r2.body.bpm, tensionToBpm(r2.body.tension) + LEAK_BPM_SPIKE);
        assert.deepEqual(store.get("swan").leaked_secrets, [0]);
        assert.equal(store.get("swan").history.at(-1).leaked, true);

        const r3 = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "드레스는요?" });
        assert.equal(r3.body.leaked, false);
        assert.equal(r3.body.bpm, tensionToBpm(r3.body.tension));
        assert.deepEqual(store.get("swan").leaked_secrets, [0]);
        assert.ok(generate.calls[2].systemInstruction.includes("leakedSecretIndex 는 -1"));
        assert.ok(generate.calls[2].systemInstruction.includes(`[0] ${SUSPECTS.swan.secrets[0].text}`));
    } finally { await s.close(); }
});

test("chat: 40 미만에서는 주사위를 굴려도 누설 지시가 없다", async () => {
    const generate = fakeGenerate([{ pressure: 5, reply: "네", emotion: "normal", leakedSecretIndex: 0 }]);
    const s = await startServer({ generate, random: () => 0 });
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "screening" }); // 5
        const r = await s.call("POST", "/api/chat", { suspect_id: "screening", message: "안녕하세요" });
        assert.equal(r.body.leaked, false);
        assert.ok(generate.calls[0].systemInstruction.includes("비밀을 새로 흘리지 않는다"));
    } finally { await s.close(); }
});

test("chat: 생성 실패 시 500, 상태 불변 (질문·긴장도·기록)", async () => {
    const generate = fakeGenerate([new Error("gemini down")]);
    const s = await startServer({ generate });
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "director" });
        const before = s.store.get("director");
        const r = await s.call("POST", "/api/chat", { suspect_id: "director", message: "가방은 왜 뒤졌죠?" });
        assert.equal(r.status, 500);
        assert.equal(r.body.success, false);
        assert.equal(r.body.code, "INTERNAL_ERROR");
        assert.deepEqual(s.store.get("director"), before);
        assert.equal(before.questions_left, QUESTIONS_PER_SESSION);
    } finally { await s.close(); }
});

test("chat: JSON 이 아닌 응답은 원문을 대사로, pressure 0", async () => {
    const generate = fakeGenerate([() => ({ text: "그냥 문장입니다.", isRetried: true })]);
    const s = await startServer({ generate });
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "director" });
        const r = await s.call("POST", "/api/chat", { suspect_id: "director", message: "가방?" });
        assert.equal(r.status, 200);
        assert.equal(r.body.response, "그냥 문장입니다.");
        assert.equal(r.body.pressure, 0);
        assert.equal(r.body.emotion, "normal");
        assert.equal(r.body.isRetried, true);
        assert.equal(r.body.tension, 15);
    } finally { await s.close(); }
});

test("end: 남은 질문 소멸, 비활성 시 200 무시", async () => {
    const s = await startServer();
    try {
        const idle = await s.call("POST", "/api/interrogation/end", { suspect_id: "swan" });
        assert.equal(idle.status, 200);
        assert.equal(idle.body.ended, false);
        await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
        const r = await s.call("POST", "/api/interrogation/end", { suspect_id: "swan" });
        assert.equal(r.body.ended, true);
        assert.equal(r.body.questions_left, 0);
        assert.equal(r.body.session_active, false);
        assert.equal(r.body.sessions_used, 1);
    } finally { await s.close(); }
});

test("state: 전체 상태 (history 포함)", async () => {
    const s = await startServer();
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
        await s.call("POST", "/api/chat", { suspect_id: "swan", message: "질문" });
        const r = await s.call("GET", "/api/interrogation/state/gimbaekjo");
        assert.equal(r.status, 200);
        assert.equal(r.body.suspect_id, "swan");
        assert.equal(r.body.state.history.length, 2);
        assert.deepEqual(summarizeState(r.body.state), summarizeState(s.store.get("swan")));
    } finally { await s.close(); }
});

test("accuse: 세션 미소진 409, 전부 소진 후 진범 판정, 2회째 409", async () => {
    const s = await startServer();
    try {
        const early = await s.call("POST", "/api/accuse", { suspect_id: "beautiful" });
        assert.equal(early.status, 409);
        assert.equal(early.body.code, "INTERROGATIONS_REMAINING");
        assert.equal(early.body.remaining.length, 5);

        // 4명만 소진 -> 여전히 409, remaining 1
        for (const id of SUSPECT_IDS.filter(x => x !== "swan")) {
            for (let i = 0; i < 2; i++) {
                await s.call("POST", "/api/interrogation/start", { suspect_id: id });
                await s.call("POST", "/api/interrogation/end", { suspect_id: id });
            }
        }
        const partial = await s.call("POST", "/api/accuse", { suspect_id: "beautiful" });
        assert.equal(partial.status, 409);
        assert.deepEqual(partial.body.remaining.map(r => r.suspect_id), ["swan"]);

        for (let i = 0; i < 2; i++) {
            await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
            await s.call("POST", "/api/interrogation/end", { suspect_id: "swan" });
        }
        const wrong = await s.call("POST", "/api/accuse", { suspect_id: "director" });
        assert.equal(wrong.status, 200);
        assert.deepEqual(wrong.body, { success: true, suspect_id: "director", isKiller: false, ending: "false_ending" });

        const again = await s.call("POST", "/api/accuse", { suspect_id: "beautiful" });
        assert.equal(again.status, 409);
        assert.equal(again.body.code, "ALREADY_ACCUSED");
        assert.equal(again.body.accused_suspect_id, "director");
    } finally { await s.close(); }
});

test("accuse: 진범 지목은 true_ending", async () => {
    const s = await startServer();
    try {
        for (const id of SUSPECT_IDS) await s.store.update(id, st => { st.sessions_used = 2; });
        const r = await s.call("POST", "/api/accuse", { suspect_id: "hanminyeo" });
        assert.equal(r.status, 200);
        assert.equal(r.body.isKiller, true);
        assert.equal(r.body.ending, "true_ending");
    } finally { await s.close(); }
});

test("reset-tension: 해당 용의자 전체 초기화, 지목 기록 해제", async () => {
    const s = await startServer();
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
        await s.store.acquire("dress");
        await s.call("POST", "/api/chat", { suspect_id: "swan", message: "질문", is_item: true, item_id: "dress" });
        const r = await s.call("POST", "/api/reset-tension", { suspect_id: "swan" });
        assert.equal(r.status, 200);
        assert.equal(r.body.success, true);
        assert.equal(typeof r.body.message, "string");
        assert.equal(r.body.tension, 25);
        assert.equal(r.body.sessions_used, 0);
        const st = s.store.get("swan");
        assert.deepEqual(st.used_item_ids, []);
        assert.deepEqual(st.history, []);
        assert.equal(st.evidence_left, 0);
    } finally { await s.close(); }
});

// S3 F3 회귀: reset 이 DB chat_count 도 0 으로 되돌린다. DB 실패는 경고만, 200 유지.
test("reset-tension: interrogation_log.chat_count 를 0 으로 동기화, DB 실패 시에도 200", async () => {
    const pool = fakePool();
    const s = await startServer({ pool });
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
        assert.equal(pool.queries.at(-1).params[0], 1);
        const r = await s.call("POST", "/api/reset-tension", { suspect_id: "swan" });
        assert.equal(r.status, 200);
        assert.equal(r.body.sessions_used, 0);
        const last = pool.queries.at(-1);
        assert.ok(last.sql.startsWith("UPDATE interrogation_log SET chat_count = ?"));
        assert.deepEqual(last.params, [0, "swan"]);

        // DB 가 실패해도 reset 은 200 이고 메모리 상태는 초기화된다
        pool.query = async () => { throw new Error("db down"); };
        await s.store.update("swan", st => { st.sessions_used = 2; });
        const r2 = await s.call("POST", "/api/reset-tension", { suspect_id: "swan" });
        assert.equal(r2.status, 200);
        assert.equal(r2.body.sessions_used, 0);
        assert.equal(s.store.get("swan").sessions_used, 0);
    } finally { await s.close(); }
});

test("interrogation-log 호환 경로와 DB 경로 ORDER BY", async () => {
    const pool = fakePool();
    const s = await startServer({ pool });
    try {
        const log = await s.call("GET", "/api/interrogation-log/swan");
        assert.equal(log.status, 200);
        assert.equal(log.body.total_logs, 0);
        await s.call("GET", "/api/suspects");
        assert.ok(pool.queries.at(-1).sql.includes("ORDER BY suspect_id"));
    } finally { await s.close(); }
});

// ==========================================
// 증거 획득 (Docs/Specs/Evidence_Acquisition.md 3-2·3-3)
// ==========================================
test("inventory: 항목마다 is_acquired(0/1), 루트 acquired_count. acquire 뒤 1 로 바뀐다", async () => {
    const s = await startServer();
    try {
        const g1 = await s.call("GET", "/api/inventory");
        assert.equal(g1.status, 200);
        assert.equal(g1.body.success, true);
        assert.equal(g1.body.total_items, FAKE_ITEMS.length);
        assert.equal(g1.body.acquired_count, 0);
        assert.equal(g1.body.inventory.length, FAKE_ITEMS.length);
        for (const row of g1.body.inventory) {
            assert.equal(row.is_acquired, 0, row.item_id);
            // 기존 필드는 그대로
            for (const k of ["item_id", "room_id", "item_name", "desc_after", "is_takeable", "is_used_in_int"]) assert.ok(k in row, k);
        }

        const a = await s.call("POST", "/api/inventory/acquire", { item_id: "dress" });
        assert.equal(a.status, 200);
        assert.deepEqual(a.body, { success: true, item_id: "dress", already: false, acquired_item_ids: ["dress"] });

        const g2 = await s.call("GET", "/api/inventory");
        assert.equal(g2.body.acquired_count, 1);
        assert.equal(g2.body.inventory.find(r => r.item_id === "dress").is_acquired, 1);
        assert.equal(g2.body.inventory.find(r => r.item_id === "yearbook").is_acquired, 0);
    } finally { await s.close(); }
});

test("inventory/acquire: 400 ITEM_ID_REQUIRED, 404 ITEM_NOT_FOUND, 409 NOT_TAKEABLE, 재획득은 200 already:true (멱등)", async () => {
    const s = await startServer();
    try {
        for (const body of [{}, { item_id: "" }, { item_id: "   " }, { item_id: null }]) {
            const r = await s.call("POST", "/api/inventory/acquire", body);
            assert.equal(r.status, 400, JSON.stringify(body));
            assert.equal(r.body.code, "ITEM_ID_REQUIRED");
            assert.equal(r.body.success, false);
        }

        const nf = await s.call("POST", "/api/inventory/acquire", { item_id: "no_such_item" });
        assert.equal(nf.status, 404);
        assert.equal(nf.body.code, "ITEM_NOT_FOUND");
        assert.deepEqual(s.store.getAcquired(), []);

        const nt = await s.call("POST", "/api/inventory/acquire", { item_id: "fixed_vase" });
        assert.equal(nt.status, 409);
        assert.equal(nt.body.code, "NOT_TAKEABLE");
        assert.deepEqual(s.store.getAcquired(), []);

        const a1 = await s.call("POST", "/api/inventory/acquire", { item_id: "yearbook" });
        assert.equal(a1.status, 200);
        assert.equal(a1.body.already, false);
        const a2 = await s.call("POST", "/api/inventory/acquire", { item_id: "yearbook" });
        assert.equal(a2.status, 200);
        assert.equal(a2.body.already, true);
        assert.deepEqual(a2.body.acquired_item_ids, ["yearbook"]);
        assert.deepEqual(s.store.getAcquired(), ["yearbook"]);

        // 대소문자가 달라도 DB 표기(정본)로 한 번만 저장된다
        const a3 = await s.call("POST", "/api/inventory/acquire", { item_id: "YearBook" });
        assert.equal(a3.status, 200);
        assert.equal(a3.body.already, true);
        assert.equal(a3.body.item_id, "yearbook");
        assert.deepEqual(s.store.getAcquired(), ["yearbook"]);
    } finally { await s.close(); }
});

test("inventory/reset: 획득 목록만 비운다. 용의자 상태·DB 는 건드리지 않는다", async () => {
    const pool = fakePool();
    const s = await startServer({ pool });
    try {
        await s.call("POST", "/api/inventory/acquire", { item_id: "dress" });
        await s.call("POST", "/api/inventory/acquire", { item_id: "yearbook" });
        await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
        const before = s.store.get("swan");
        const queriesBefore = pool.queries.length;

        const r = await s.call("POST", "/api/inventory/reset");
        assert.equal(r.status, 200);
        assert.deepEqual(r.body, { success: true, acquired_item_ids: [] });
        assert.deepEqual(s.store.getAcquired(), []);
        assert.deepEqual(s.store.get("swan"), before);
        assert.equal(pool.queries.length, queriesBefore, "reset 은 DB 를 부르지 않는다");

        const g = await s.call("GET", "/api/inventory");
        assert.equal(g.body.acquired_count, 0);
        assert.ok(g.body.inventory.every(row => row.is_acquired === 0));
    } finally { await s.close(); }
});

test("chat: 미획득 증거는 NOT_ACQUIRED 거절 — Gemini 미호출, 질문·긴장도·상태 불변, 고정 안내 문구. 획득 뒤에는 통과", async () => {
    const generate = fakeGenerate([{ pressure: 0, reply: "그, 그건...", emotion: "panic", leakedSecretIndex: -1 }]);
    const s = await startServer({ generate });
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
        const before = s.store.get("swan");

        const rej = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "이건 뭐죠?", is_item: true, item_id: "dress" });
        assert.equal(rej.status, 200);
        assert.equal(rej.body.success, true);
        assert.equal(rej.body.evidenceRejected, true);
        assert.equal(rej.body.rejectReason, "NOT_ACQUIRED");
        assert.equal(rej.body.response, NOT_ACQUIRED_MESSAGE);
        assert.notEqual(rej.body.response, SUSPECTS.swan.rejectReply);
        assert.equal(rej.body.tension, before.tension);
        assert.equal(rej.body.tensionDelta, 0);
        assert.equal(rej.body.bpm, tensionToBpm(before.tension));
        assert.equal(rej.body.questions_left, QUESTIONS_PER_SESSION);
        assert.equal(rej.body.evidence_left, EVIDENCE_PER_SESSION);
        assert.equal(rej.body.evidenceValid, false);
        assert.equal(rej.body.caseResolved, false);
        assert.deepEqual(s.store.get("swan"), before);
        assert.equal(generate.calls.length, 0);

        // 획득하면 같은 요청이 통과한다 (Gemini 1회 호출, 질문 소비)
        await s.call("POST", "/api/inventory/acquire", { item_id: "dress" });
        const ok = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "이건 뭐죠?", is_item: true, item_id: "dress" });
        assert.equal(ok.status, 200);
        assert.equal(ok.body.evidenceRejected, false);
        assert.equal(ok.body.evidenceValid, true);
        assert.equal(ok.body.questions_left, QUESTIONS_PER_SESSION - 1);
        assert.equal(generate.calls.length, 1);
    } finally { await s.close(); }
});

test("chat: 거절 우선순위 NOT_ACQUIRED -> ITEM_ALREADY_USED -> NO_EVIDENCE_LEFT", async () => {
    const generate = fakeGenerate();
    const s = await startServer({ generate });
    try {
        await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
        await s.call("POST", "/api/inventory/acquire", { item_id: "dress" });
        await s.call("POST", "/api/chat", { suspect_id: "swan", message: "", is_item: true, item_id: "dress" }); // evidence_left 0, used [dress]
        assert.equal(s.store.get("swan").evidence_left, 0);

        // 횟수 소진 상태에서 미획득 증거 -> NOT_ACQUIRED 가 먼저
        const r1 = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "", is_item: true, item_id: "park_tb" });
        assert.equal(r1.body.rejectReason, "NOT_ACQUIRED");
        assert.equal(r1.body.response, NOT_ACQUIRED_MESSAGE);

        // 횟수 소진 + 재제출 -> ITEM_ALREADY_USED
        const r2 = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "", is_item: true, item_id: "dress" });
        assert.equal(r2.body.rejectReason, "ITEM_ALREADY_USED");
        assert.equal(r2.body.response, SUSPECTS.swan.rejectReply);

        // 횟수 소진 + 획득한 새 증거 -> NO_EVIDENCE_LEFT
        await s.call("POST", "/api/inventory/acquire", { item_id: "park_tb" });
        const r3 = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "", is_item: true, item_id: "park_tb" });
        assert.equal(r3.body.rejectReason, "NO_EVIDENCE_LEFT");
        assert.equal(r3.body.response, SUSPECTS.swan.rejectReply);

        // 획득 판정은 대소문자를 무시한다
        const r4 = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "", is_item: true, item_id: "Dress" });
        assert.equal(r4.body.rejectReason, "ITEM_ALREADY_USED");

        assert.equal(generate.calls.length, 1);
        assert.equal(s.store.get("swan").questions_left, QUESTIONS_PER_SESSION - 1);
    } finally { await s.close(); }
});
