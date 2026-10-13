// 발표 모드 녹화 도구 /api/demo/* (Docs/Specs/Demo_Skip.md 3장의 ①~⑨)
import { test } from "node:test";
import assert from "node:assert/strict";
import { SUSPECT_IDS, getSuspect, getSecretLadder } from "../data/suspects.js";
import { QUESTIONS_PER_ROUND, EVIDENCE_PER_ROUND, tensionToBpm } from "../lib/tension.js";
import { createApp } from "../index.js";
import { createStateStore } from "../lib/state.js";
import { fakeGenerate, fakePool, startServer } from "./helpers.js";

const DEMO = { DEMO_MODE: "1" };
const ROUTES = [
    ["/api/demo/finish-suspect", { suspect_id: "swan" }],
    ["/api/demo/end-round", {}],
    ["/api/demo/tension", { suspect_id: "swan", tension: 85 }]
];

// 감정용 가짜 items (insulin·park_sp 는 감정 대상, yearbook 은 아님)
const ITEMS = [
    { item_id: "insulin", room_id: "room_lodging", item_name: "인슐린", desc_round1: "1R 인슐린", desc_round2: "2R 호르몬제", is_appraisable: 1, is_takeable: 1, is_used_in_int: 0 },
    { item_id: "yearbook", room_id: "room_lodging", item_name: "졸업앨범", desc_round1: "1R 졸업앨범", desc_round2: null, is_appraisable: 0, is_takeable: 1, is_used_in_int: 0 },
    { item_id: "park_sp", room_id: "room_lodging", item_name: "박미녀 스마트폰", desc_round1: "1R 폰", desc_round2: "2R 00700", is_appraisable: 1, is_takeable: 1, is_used_in_int: 0 }
];

async function start(opts = {}) {
    return startServer({ pool: fakePool(ITEMS), env: DEMO, ...opts });
}

async function acquire(s, ...ids) {
    for (const id of ids) {
        const r = await s.call("POST", "/api/inventory/acquire", { item_id: id });
        assert.equal(r.status, 200, `${id}: ${JSON.stringify(r.body)}`);
    }
}

const questionsOf = body => Object.fromEntries(body.suspects.map(x => [x.suspect_id, x.questions_left]));

test("데모 1: DEMO_MODE 가 없거나 1 이 아니면 세 라우트 모두 404", async () => {
    for (const env of [{}, { DEMO_MODE: "0" }, { DEMO_MODE: "true" }]) {
        const s = await startServer({ env });
        try {
            for (const [path, body] of ROUTES) {
                const res = await fetch(s.base + path, {
                    method: "POST",
                    headers: { "content-type": "application/json" },
                    body: JSON.stringify(body)
                });
                assert.equal(res.status, 404, `${JSON.stringify(env)} ${path}`);
            }
            // 기존 API 는 그대로
            assert.equal((await s.call("GET", "/api/round")).status, 200);
        } finally { await s.close(); }
    }
});

test("데모 1-1: DEMO_MODE=1 이면 기동 로그 '[demo] 발표 모드 켜짐', 아니면 없다", () => {
    for (const [env, expected] of [[DEMO, true], [{ DEMO_MODE: " 1 " }, true], [{}, false]]) {
        const lines = [];
        const logger = { log: m => lines.push(m), warn() {}, error() {} };
        createApp({ store: createStateStore({ filePath: null }), generate: fakeGenerate(), logger, env });
        assert.equal(lines.includes("[demo] 발표 모드 켜짐"), expected, JSON.stringify(env));
    }
});

test("데모 2: finish-suspect -> 그 용의자만 질문 0·잠금 해제, 다른 용의자에게 질문 가능. 기록·누설·심문 라운드 수는 그대로", async () => {
    const s = await start();
    try {
        const first = await s.call("POST", "/api/chat", { suspect_id: "director", message: "어디 있었죠?" });
        assert.equal(first.status, 200);
        const locked = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "당신은요?" });
        assert.equal(locked.status, 409);
        assert.equal(locked.body.code, "SUSPECT_LOCKED");
        const before = s.store.get("director");

        const r = await s.call("POST", "/api/demo/finish-suspect", { suspect_id: "director" });
        assert.equal(r.status, 200, JSON.stringify(r.body));
        assert.equal(r.body.success, true);
        assert.equal(r.body.round_ended, false);
        assert.equal(r.body.round, 1);
        assert.equal(r.body.phase, "interrogating");
        assert.equal(r.body.locked_suspect_id, null);
        assert.equal(r.body.round_questions_left, QUESTIONS_PER_ROUND * 4);
        const q = questionsOf(r.body);
        assert.equal(q.director, 0);
        for (const id of SUSPECT_IDS.filter(x => x !== "director")) assert.equal(q[id], QUESTIONS_PER_ROUND);
        // GET /api/round 와 같은 모양 + round_ended
        const g = (await s.call("GET", "/api/round")).body;
        assert.deepEqual(Object.keys(r.body).filter(k => k !== "round_ended"), Object.keys(g));

        const after = s.store.get("director");
        assert.equal(after.questions_left, 0);
        assert.equal(after.session_active, false);
        assert.equal(after.evidence_left, 0);
        assert.deepEqual(after.history, before.history);
        assert.deepEqual(after.leaked_secrets, before.leaked_secrets);
        assert.equal(after.sessions_used, before.sessions_used);
        assert.equal(after.tension, before.tension);

        // 끝낸 용의자는 R1 대로 409, 다른 용의자는 질문 가능
        const again = await s.call("POST", "/api/chat", { suspect_id: "director", message: "하나 더" });
        assert.equal(again.status, 409);
        assert.equal(again.body.code, "NO_QUESTIONS_LEFT");
        const other = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "당신은요?" });
        assert.equal(other.status, 200);
        assert.equal(s.store.getGame().locked_suspect_id, "swan");
    } finally { await s.close(); }
});

test("데모 2-1: 질문하지 않은 용의자를 끝내도 다른 용의자의 잠금은 그대로다", async () => {
    const s = await start();
    try {
        await s.call("POST", "/api/chat", { suspect_id: "director", message: "질문" });
        const r = await s.call("POST", "/api/demo/finish-suspect", { suspect_id: "swan" });
        assert.equal(r.status, 200);
        assert.equal(r.body.locked_suspect_id, "director");
        assert.equal(questionsOf(r.body).swan, 0);
        assert.equal(s.store.get("swan").sessions_used, 0);
    } finally { await s.close(); }
});

test("데모 3: finish-suspect 로 다섯 번째가 0 이 되면 1라운드 -> break + 감정", async () => {
    const s = await start();
    try {
        await acquire(s, "insulin", "yearbook");
        let last;
        for (const [i, id] of SUSPECT_IDS.entries()) {
            last = await s.call("POST", "/api/demo/finish-suspect", { suspect_id: id });
            assert.equal(last.status, 200, JSON.stringify(last.body));
            const isLast = i === SUSPECT_IDS.length - 1;
            assert.equal(last.body.round_ended, isLast, id);
            assert.equal(last.body.phase, isLast ? "break" : "interrogating", id);
        }
        assert.equal(last.body.round_questions_left, 0);
        assert.equal(last.body.can_accuse, true);
        assert.equal(last.body.locked_suspect_id, null);
        assert.deepEqual(last.body.forensics, { done: true, item_ids: ["insulin"], new_item_ids: ["insulin"] });
        const inv = (await s.call("GET", "/api/inventory")).body.inventory;
        assert.equal(inv.find(r => r.item_id === "insulin").desc_after, "2R 호르몬제");
    } finally { await s.close(); }
});

test("데모 4: end-round 1라운드 -> break + 감정(획득한 감정 대상만), 다섯 명 질문 0·잠금 해제", async () => {
    const s = await start();
    try {
        await acquire(s, "insulin", "yearbook");
        await s.call("POST", "/api/chat", { suspect_id: "beautiful", message: "질문" });
        assert.equal(s.store.getGame().locked_suspect_id, "beautiful");

        const r = await s.call("POST", "/api/demo/end-round");
        assert.equal(r.status, 200, JSON.stringify(r.body));
        assert.equal(r.body.round_ended, true);
        assert.equal(r.body.round, 1);
        assert.equal(r.body.phase, "break");
        assert.equal(r.body.can_accuse, true);
        assert.equal(r.body.locked_suspect_id, null);
        assert.equal(r.body.round_questions_left, 0);
        // 감정 대상이지만 줍지 않은 park_sp, 주웠지만 감정 대상이 아닌 yearbook 은 없다
        assert.deepEqual(r.body.forensics, { done: true, item_ids: ["insulin"], new_item_ids: ["insulin"] });
        for (const id of SUSPECT_IDS) {
            const st = s.store.get(id);
            assert.equal(st.questions_left, 0, id);
            assert.equal(st.session_active, false, id);
            assert.equal(st.evidence_left, 0, id);
        }
        // 대화 기록은 그대로
        assert.equal(s.store.get("beautiful").history.length, 2);
    } finally { await s.close(); }
});

test("데모 4-1: end-round 때 감정 대상 조회가 실패하면 500 이고 상태는 그대로", async () => {
    const pool = fakePool(ITEMS);
    let fail = true;
    const query = pool.query.bind(pool);
    pool.query = async (sql, params) => {
        if (fail && sql.includes("is_appraisable")) throw new Error("db down");
        return query(sql, params);
    };
    const s = await startServer({ pool, env: DEMO });
    try {
        await acquire(s, "insulin");
        const r = await s.call("POST", "/api/demo/end-round");
        assert.equal(r.status, 500);
        assert.equal(s.store.getGame().phase, "interrogating");
        assert.equal(s.store.get("swan").questions_left, QUESTIONS_PER_ROUND);
        assert.deepEqual(s.store.getForensics().item_ids, []);

        fail = false;
        const ok = await s.call("POST", "/api/demo/end-round");
        assert.equal(ok.status, 200);
        assert.equal(ok.body.phase, "break");
        assert.deepEqual(ok.body.forensics.item_ids, ["insulin"]);
    } finally { await s.close(); }
});

test("데모 5: end-round 2라운드 -> final, 감정 없음", async () => {
    const s = await start();
    try {
        await acquire(s, "insulin");
        assert.equal((await s.call("POST", "/api/demo/end-round")).body.phase, "break");
        assert.equal((await s.call("POST", "/api/round/next")).status, 200);
        await acquire(s, "park_sp");

        const r = await s.call("POST", "/api/demo/end-round");
        assert.equal(r.status, 200, JSON.stringify(r.body));
        assert.equal(r.body.round_ended, true);
        assert.equal(r.body.round, 2);
        assert.equal(r.body.phase, "final");
        assert.equal(r.body.locked_suspect_id, null);
        // 2라운드 종료에서는 감정하지 않는다 — 1라운드 감정 그대로, park_sp 는 열리지 않는다
        assert.deepEqual(r.body.forensics, { done: true, item_ids: ["insulin"], new_item_ids: ["insulin"] });
    } finally { await s.close(); }
});

test("데모 6: break·final 에서 세 라우트 -> 409 ROUND_NOT_INTERROGATING, 상태 그대로", async () => {
    const s = await start();
    try {
        await s.call("POST", "/api/demo/end-round");
        for (const phase of ["break", "final"]) {
            assert.equal(s.store.getGame().phase, phase);
            const snapshot = s.store.all();
            for (const [path, body] of ROUTES) {
                const r = await s.call("POST", path, body);
                assert.equal(r.status, 409, `${phase} ${path}`);
                assert.equal(r.body.code, "ROUND_NOT_INTERROGATING");
                assert.equal(r.body.phase, phase);
            }
            assert.deepEqual(s.store.all(), snapshot);
            if (phase === "break") {
                await s.call("POST", "/api/round/next");
                await s.call("POST", "/api/demo/end-round");
            }
        }
    } finally { await s.close(); }
});

test("데모 6-1: 없는 suspect_id 는 400 UNKNOWN_SUSPECT, 숫자가 아닌 tension 은 400 INVALID_TENSION", async () => {
    const s = await start();
    try {
        for (const path of ["/api/demo/finish-suspect", "/api/demo/tension"]) {
            const r = await s.call("POST", path, { suspect_id: "nobody", tension: 50 });
            assert.equal(r.status, 400, path);
            assert.equal(r.body.code, "UNKNOWN_SUSPECT");
        }
        for (const tension of [undefined, null, "85", "abc", true]) {
            const r = await s.call("POST", "/api/demo/tension", { suspect_id: "swan", tension });
            assert.equal(r.status, 400, String(tension));
            assert.equal(r.body.code, "INVALID_TENSION");
        }
        assert.equal(s.store.get("swan").tension, getSuspect("swan").startTension);
    } finally { await s.close(); }
});

test("데모 7: tension -> 값 대입·bpm 응답, 다음 /api/chat 의 누설 주사위가 새 긴장도로 굴러간다", async () => {
    const id = "screening";
    const ladder = getSecretLadder(getSuspect(id));
    const leakReply = { pressure: 0, reply: "그건...", emotion: "nervous", leakedSecretIndex: ladder[0].index };
    // 주사위 0.5: 시작 긴장도(5)에서는 누설 확률 0, 100 에서는 0.8 -> 0.5 < 0.8 이면 누설 허용
    const s = await start({ random: () => 0.5, generate: fakeGenerate([{ ...leakReply }, { ...leakReply }]) });
    try {
        const calm = await s.call("POST", "/api/chat", { suspect_id: id, message: "관계가 어땠죠?" });
        assert.equal(calm.status, 200);
        assert.equal(calm.body.leaked, false);
        const before = s.store.get(id);

        const r = await s.call("POST", "/api/demo/tension", { suspect_id: id, tension: 100 });
        assert.equal(r.status, 200, JSON.stringify(r.body));
        assert.deepEqual(r.body, { success: true, suspect_id: id, tension: 100, bpm: tensionToBpm(100) });
        const after = s.store.get(id);
        assert.equal(after.tension, 100);
        assert.equal(after.session_start_tension, before.session_start_tension);
        assert.equal(after.questions_left, before.questions_left);
        assert.deepEqual(after.history, before.history);
        assert.equal(s.store.getGame().locked_suspect_id, id);

        const panic = await s.call("POST", "/api/chat", { suspect_id: id, message: "관계가 어땠죠?" });
        assert.equal(panic.status, 200);
        assert.equal(panic.body.leaked, true);
        assert.deepEqual(s.store.get(id).leaked_secrets, [ladder[0].index]);
        // 프롬프트도 새 긴장도로 조립됐다 (두 번째 호출만 누설 지시가 들어간다)
        assert.notEqual(s.generate.calls[1].systemInstruction, s.generate.calls[0].systemInstruction);
    } finally { await s.close(); }
});

test("데모 7-1: tension 은 0~100 으로 잘리고 정수로 저장된다", async () => {
    const s = await start();
    try {
        const cases = [[150, 100], [-20, 0], [84.6, 85], [85, 85]];
        for (const [input, expected] of cases) {
            const r = await s.call("POST", "/api/demo/tension", { suspect_id: "swan", tension: input });
            assert.equal(r.status, 200);
            assert.equal(r.body.tension, expected, String(input));
            assert.equal(r.body.bpm, tensionToBpm(expected));
            assert.equal(s.store.get("swan").tension, expected);
        }
    } finally { await s.close(); }
});

test("데모 8: end-round 뒤 /api/round/next 정상 — 다섯 명 충전, 질문 가능", async () => {
    const s = await start();
    try {
        await s.call("POST", "/api/demo/tension", { suspect_id: "swan", tension: 85 });
        await s.call("POST", "/api/demo/end-round");
        const next = await s.call("POST", "/api/round/next");
        assert.equal(next.status, 200, JSON.stringify(next.body));
        assert.equal(next.body.round, 2);
        assert.equal(next.body.phase, "interrogating");
        assert.equal(next.body.round_questions_left, QUESTIONS_PER_ROUND * 5);
        for (const id of SUSPECT_IDS) {
            const st = s.store.get(id);
            assert.equal(st.questions_left, QUESTIONS_PER_ROUND, id);
            assert.equal(st.evidence_left, EVIDENCE_PER_ROUND, id);
            assert.equal(st.session_active, true, id);
        }
        // R4: 라운드 시작 긴장도 = 데모로 올린 현재 긴장도
        assert.equal(s.store.get("swan").session_start_tension, 85);
        const chat = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "2라운드 질문" });
        assert.equal(chat.status, 200);
        assert.equal(chat.body.round, 2);
    } finally { await s.close(); }
});
