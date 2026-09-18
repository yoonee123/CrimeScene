// 심문 라운드제 (Docs/Specs/Interrogation_Rounds.md 3-5 의 1~16)
import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs/promises";
import path from "node:path";
import os from "node:os";
import { createStateStore } from "../lib/state.js";
import { SUSPECT_IDS } from "../data/suspects.js";
import { QUESTIONS_PER_ROUND, EVIDENCE_PER_ROUND, resolveQuestionsPerRound } from "../lib/tension.js";
import { fakeGenerate, fakePool, startServer, endRoundDirectly, silent } from "./helpers.js";

async function ask(s, id, n, message = "질문") {
    let last;
    for (let i = 0; i < n; i++) {
        last = await s.call("POST", "/api/chat", { suspect_id: id, message: `${message} ${i}` });
        assert.equal(last.status, 200, `${id} ${i}: ${JSON.stringify(last.body)}`);
    }
    return last;
}

// 다섯 명 모두 n 회씩. 마지막 응답을 돌려준다.
async function askAll(s, n) {
    let last;
    for (const id of SUSPECT_IDS) last = await ask(s, id, n);
    return last;
}

async function tmpFile() {
    const dir = await fs.mkdtemp(path.join(os.tmpdir(), "crimescene-rounds-"));
    return path.join(dir, "state.json");
}

test("라운드 1: 새 상태에서 start 없이 바로 chat 가능, round 1 · interrogating", async () => {
    const s = await startServer();
    try {
        const r = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "어디 있었죠?" });
        assert.equal(r.status, 200);
        assert.equal(r.body.round, 1);
        assert.equal(r.body.phase, "interrogating");
        assert.equal(r.body.round_ended, false);
        assert.equal(r.body.questions_left, QUESTIONS_PER_ROUND - 1);
        assert.equal(r.body.round_questions_left, QUESTIONS_PER_ROUND * 5 - 1);
        const g = await s.call("GET", "/api/round");
        assert.equal(g.body.round, 1);
        assert.equal(g.body.phase, "interrogating");
        assert.equal(g.body.can_accuse, false);
    } finally { await s.close(); }
});

test("라운드 2: 한 용의자 8회 -> 그 용의자 409 NO_QUESTIONS_LEFT(extra.phase interrogating), 다른 용의자는 가능", async () => {
    const s = await startServer();
    try {
        const last = await ask(s, "director", QUESTIONS_PER_ROUND);
        assert.equal(last.body.questions_left, 0);
        assert.equal(last.body.round_ended, false);
        const r = await s.call("POST", "/api/chat", { suspect_id: "director", message: "하나 더" });
        assert.equal(r.status, 409);
        assert.equal(r.body.code, "NO_QUESTIONS_LEFT");
        assert.equal(r.body.phase, "interrogating");
        assert.equal(r.body.round, 1);
        const other = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "당신은요?" });
        assert.equal(other.status, 200);
    } finally { await s.close(); }
});

test("라운드 3: 다섯 명 8회씩(40회) -> 마지막 응답 round_ended, GET /api/round 는 break·can_accuse", async () => {
    const s = await startServer();
    try {
        const last = await askAll(s, QUESTIONS_PER_ROUND);
        assert.equal(last.body.round_ended, true);
        assert.equal(last.body.phase, "break");
        assert.equal(last.body.round_questions_left, 0);
        const g = await s.call("GET", "/api/round");
        assert.equal(g.status, 200);
        assert.equal(g.body.phase, "break");
        assert.equal(g.body.round, 1);
        assert.equal(g.body.rounds, 2);
        assert.equal(g.body.can_accuse, true);
        assert.equal(g.body.locked_suspect_id, null);
        assert.deepEqual(g.body.accusation, { done: false, suspect_id: null });
        assert.deepEqual(g.body.suspects.map(x => x.suspect_id), [...SUSPECT_IDS]);
        assert.ok(g.body.suspects.every(x => x.questions_left === 0 && x.evidence_left === 0));
        assert.equal("isKiller" in g.body.accusation, false);
    } finally { await s.close(); }
});

test("라운드 4: break 에서 chat 409, round/next -> round 2 · interrogating, 질문 8·증거 1, 하한 = 전환 시점 긴장도", async () => {
    const s = await startServer({ generate: fakeGenerate(Array(40).fill({ pressure: 12, reply: "음.", emotion: "normal", leakedSecretIndex: -1 })) });
    try {
        await askAll(s, QUESTIONS_PER_ROUND);
        const blocked = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "쉬는 시간인데요" });
        assert.equal(blocked.status, 409);
        assert.equal(blocked.body.code, "NO_QUESTIONS_LEFT");
        assert.equal(blocked.body.phase, "break");

        const tensions = Object.fromEntries(SUSPECT_IDS.map(id => [id, s.store.get(id).tension]));
        const n = await s.call("POST", "/api/round/next");
        assert.equal(n.status, 200);
        assert.equal(n.body.round, 2);
        assert.equal(n.body.phase, "interrogating");
        assert.equal(n.body.can_accuse, true);
        assert.equal(n.body.round_questions_left, QUESTIONS_PER_ROUND * 5);
        for (const id of SUSPECT_IDS) {
            const st = s.store.get(id);
            assert.equal(st.questions_left, QUESTIONS_PER_ROUND, id);
            assert.equal(st.evidence_left, EVIDENCE_PER_ROUND, id);
            assert.equal(st.session_active, true, id);
            assert.equal(st.session_start_tension, tensions[id], id);
            assert.equal(st.tension, tensions[id], id);
        }
    } finally { await s.close(); }
});

test("라운드 5: 1라운드 interrogating 에서 round/next 409 ROUND_NOT_BREAK, accuse 409 ROUND_NOT_FINISHED(remaining)", async () => {
    const s = await startServer();
    try {
        await ask(s, "director", QUESTIONS_PER_ROUND);
        const n = await s.call("POST", "/api/round/next");
        assert.equal(n.status, 409);
        assert.equal(n.body.code, "ROUND_NOT_BREAK");
        assert.equal(s.store.getGame().round, 1);
        const a = await s.call("POST", "/api/accuse", { suspect_id: "swan" });
        assert.equal(a.status, 409);
        assert.equal(a.body.code, "ROUND_NOT_FINISHED");
        assert.deepEqual(a.body.remaining.map(r => r.suspect_id), SUSPECT_IDS.filter(id => id !== "director"));
        assert.ok(a.body.remaining.every(r => r.questions_left === QUESTIONS_PER_ROUND));
    } finally { await s.close(); }
});

test("라운드 6: 2라운드 도중 accuse 성공. 2라운드 40회 -> final (별도 판)", async () => {
    const s = await startServer();
    try {
        await endRoundDirectly(s.store);
        await s.call("POST", "/api/round/next");
        await ask(s, "swan", 3);
        const a = await s.call("POST", "/api/accuse", { suspect_id: "swan" });
        assert.equal(a.status, 200);
        assert.equal(a.body.isKiller, false);
    } finally { await s.close(); }

    const t = await startServer();
    try {
        await endRoundDirectly(t.store);
        await t.call("POST", "/api/round/next");
        const last = await askAll(t, QUESTIONS_PER_ROUND);
        assert.equal(last.body.round_ended, true);
        assert.equal(last.body.phase, "final");
        const g = await t.call("GET", "/api/round");
        assert.equal(g.body.round, 2);
        assert.equal(g.body.phase, "final");
        assert.equal(g.body.can_accuse, true);
        const n = await t.call("POST", "/api/round/next");
        assert.equal(n.status, 409);
        assert.equal(n.body.code, "ROUND_NOT_BREAK");
    } finally { await t.close(); }
});

test("라운드 7: end 뒤에도 questions_left 유지, start 는 질문을 충전하지 않는다", async () => {
    const s = await startServer();
    try {
        await ask(s, "reporter", 3);
        const e = await s.call("POST", "/api/interrogation/end", { suspect_id: "reporter" });
        assert.equal(e.body.ended, false);
        assert.equal(e.body.questions_left, QUESTIONS_PER_ROUND - 3);
        const st = await s.call("POST", "/api/interrogation/start", { suspect_id: "reporter" });
        assert.equal(st.body.questions_left, QUESTIONS_PER_ROUND - 3);
        assert.equal(st.body.resumed, true);

        await ask(s, "reporter", QUESTIONS_PER_ROUND - 3);
        const st2 = await s.call("POST", "/api/interrogation/start", { suspect_id: "reporter" });
        assert.equal(st2.status, 200);
        assert.equal(st2.body.questions_left, 0);
        assert.equal(s.store.get("reporter").questions_left, 0);
    } finally { await s.close(); }
});

test("라운드 8: sessions_used 는 라운드 첫 질문에서만 오르고 chat_count 도 그때만 동기화", async () => {
    const pool = fakePool();
    const s = await startServer({ pool });
    try {
        await ask(s, "swan", 1);
        assert.equal(s.store.get("swan").sessions_used, 1);
        const syncs = () => pool.queries.filter(q => q.sql.startsWith("UPDATE interrogation_log")).length;
        assert.equal(syncs(), 1);
        await ask(s, "swan", 1);
        assert.equal(s.store.get("swan").sessions_used, 1);
        assert.equal(syncs(), 1);

        await endRoundDirectly(s.store);
        await s.call("POST", "/api/round/next");
        assert.equal(s.store.get("swan").sessions_used, 1);
        await ask(s, "swan", 2);
        assert.equal(s.store.get("swan").sessions_used, 2);
        assert.equal(syncs(), 2);
        assert.deepEqual(pool.queries.filter(q => q.sql.startsWith("UPDATE interrogation_log")).at(-1).params, [2, "swan"]);
        const st = await s.call("GET", "/api/interrogation/state/swan");
        assert.equal(st.body.sessions_left, 0);
    } finally { await s.close(); }
});

test("라운드 9: 기록 API 는 round 포함, 긴장도·누설·감정 키가 없다. 옛 기록은 round null", async () => {
    const s = await startServer();
    try {
        await s.store.acquire("dress");
        await s.call("POST", "/api/chat", { suspect_id: "swan", message: "이건 뭐죠?", is_item: true, item_id: "dress" });
        await s.store.update("swan", st => { st.history.unshift({ role: "player", text: "옛 질문", tension_after: 25, leaked: false }); });

        const r = await s.call("GET", "/api/interrogation/history/gimbaekjo");
        assert.equal(r.status, 200);
        assert.equal(r.body.suspect_id, "swan");
        assert.equal(r.body.turns.length, 3);
        for (const t of r.body.turns) {
            assert.deepEqual(Object.keys(t).sort(), ["item_id", "role", "round", "text"]);
            for (const k of ["tension_after", "leaked", "emotion", "tension"]) assert.equal(k in t, false, k);
        }
        assert.deepEqual(r.body.turns[0], { round: null, role: "player", text: "옛 질문", item_id: null });
        assert.equal(r.body.turns[1].round, 1);
        assert.equal(r.body.turns[1].role, "player");
        assert.equal(r.body.turns[1].item_id, "dress");
        assert.equal(r.body.turns[2].role, "suspect");
        assert.equal(r.body.turns[2].item_id, null);

        const bad = await s.call("GET", "/api/interrogation/history/nobody");
        assert.equal(bad.status, 400);
    } finally { await s.close(); }
});

test("라운드 10: 옛 상태 파일(round 없음, v2) 로드 -> round 1 · interrogating, 용의자 필드는 그대로", async () => {
    const file = await tmpFile();
    const old = {
        version: 2,
        accusation: { done: false, suspect_id: null, isKiller: null, at: null },
        acquired_item_ids: ["dress"],
        suspects: { swan: { suspect_id: "swan", tension: 55, sessions_used: 2, session_active: false, questions_left: 0, evidence_left: 0, history: [] } }
    };
    await fs.writeFile(file, JSON.stringify(old), "utf8");
    const store = createStateStore({ filePath: file, logger: silent });
    await store.load();
    assert.deepEqual(store.getGame(), { round: 1, phase: "interrogating", locked_suspect_id: null });
    assert.equal(store.get("swan").tension, 55);
    assert.equal(store.get("swan").questions_left, 0);
    assert.deepEqual(store.getAcquired(), ["dress"]);
    // 파일에 없던 용의자는 새 초기 상태
    assert.equal(store.get("director").questions_left, QUESTIONS_PER_ROUND);

    // 잘못된 값도 기본으로
    await fs.writeFile(file, JSON.stringify({ ...old, round: "x", phase: "nap", locked_suspect_id: "nobody" }), "utf8");
    const b = createStateStore({ filePath: file, logger: silent });
    await b.load();
    assert.deepEqual(b.getGame(), { round: 1, phase: "interrogating", locked_suspect_id: null });
});

test("라운드 11: 마지막 두 용의자의 마지막 질문을 동시에 보내도 phase 는 한 번만 break", async () => {
    // generate 를 늦춰 두 요청이 모두 검사를 통과한 뒤 쓰기 큐에 들어가게 한다
    const slow = () => new Promise(resolve => setTimeout(() => resolve({ text: JSON.stringify({ pressure: 1, reply: "네", emotion: "normal", leakedSecretIndex: -1 }), isRetried: false }), 30));
    const file = await tmpFile();
    const store = createStateStore({ filePath: file, logger: silent });
    await store.load();
    const s = await startServer({ store, generate: fakeGenerate([slow, slow]) });
    try {
        await store.updateGame(d => {
            for (const id of SUSPECT_IDS) { d.suspects[id].questions_left = 0; d.suspects[id].evidence_left = 0; }
            d.suspects.swan.questions_left = 1;
            d.suspects.director.questions_left = 1;
        });
        const [a, b] = await Promise.all([
            s.call("POST", "/api/chat", { suspect_id: "swan", message: "마지막" }),
            s.call("POST", "/api/chat", { suspect_id: "director", message: "마지막" })
        ]);
        assert.equal(a.status, 200);
        assert.equal(b.status, 200);
        assert.equal([a, b].filter(r => r.body.round_ended).length, 1);
        assert.deepEqual(store.getGame(), { round: 1, phase: "break", locked_suspect_id: null });
        await store.flush();
        const written = JSON.parse(await fs.readFile(file, "utf8"));
        assert.equal(written.phase, "break");
        assert.equal(written.round, 1);

        // round/next 를 동시에 두 번 보내도 한 번만 넘어간다
        const [n1, n2] = await Promise.all([s.call("POST", "/api/round/next"), s.call("POST", "/api/round/next")]);
        assert.deepEqual([n1.status, n2.status].sort(), [200, 409]);
        assert.equal(store.getGame().round, 2);
    } finally { await s.close(); }
});

test("라운드 12: QUESTIONS_PER_ROUND=2 -> 초기 충전·round/next·초기화 모두 2, 10회에 break. 0·9·abc 는 8", async () => {
    const s = await startServer({ env: { QUESTIONS_PER_ROUND: "2" } });
    try {
        const g = await s.call("GET", "/api/round");
        assert.equal(g.body.questions_per_round, 2);
        assert.ok(g.body.suspects.every(x => x.questions_left === 2));
        assert.equal(g.body.round_questions_left, 10);
        const last = await askAll(s, 2);
        assert.equal(last.body.round_ended, true);
        assert.equal(last.body.phase, "break");
        const n = await s.call("POST", "/api/round/next");
        assert.ok(n.body.suspects.every(x => x.questions_left === 2));
        const r = await s.call("POST", "/api/reset-tension", { suspect_id: "swan" });
        assert.equal(r.body.questions_left, 2);
        assert.equal(s.store.get("swan").questions_left, 2);
    } finally { await s.close(); }

    // 파일 저장소: main() 처럼 저장소를 먼저 만들어 새 파일의 초기 충전도 같은 값
    const file = await tmpFile();
    const store = createStateStore({ filePath: file, logger: silent, questionsPerRound: resolveQuestionsPerRound({ QUESTIONS_PER_ROUND: "2" }, silent) });
    await store.load();
    assert.equal(store.get("director").questions_left, 2);

    for (const bad of ["0", "9", "abc", "2.5", "-1"]) {
        const warns = [];
        assert.equal(resolveQuestionsPerRound({ QUESTIONS_PER_ROUND: bad }, { warn: m => warns.push(m) }), 8, bad);
        assert.equal(warns.length, 1, bad);
    }
    assert.equal(resolveQuestionsPerRound({}, silent), 8);
    assert.equal(resolveQuestionsPerRound({ QUESTIONS_PER_ROUND: "" }, silent), 8);
    assert.equal(resolveQuestionsPerRound({ QUESTIONS_PER_ROUND: "1" }, silent), 1);
    assert.equal(resolveQuestionsPerRound({ QUESTIONS_PER_ROUND: " 8 " }, silent), 8);
});

test("라운드 13: 잠금 — A 에 1회 질문 -> B 질문·start 409 SUSPECT_LOCKED, A start 200. A 8회째에 해제 -> B 가능", async () => {
    const s = await startServer();
    try {
        await ask(s, "swan", 1);
        assert.equal(s.store.getGame().locked_suspect_id, "swan");
        for (const [p, body] of [["/api/chat", { suspect_id: "director", message: "질문" }], ["/api/interrogation/start", { suspect_id: "director" }], ["/api/suspects/interrogate", { suspect_id: "director" }]]) {
            const r = await s.call("POST", p, body);
            assert.equal(r.status, 409, p);
            assert.equal(r.body.code, "SUSPECT_LOCKED", p);
            assert.equal(r.body.locked_suspect_id, "swan", p);
            assert.equal(r.body.questions_left, QUESTIONS_PER_ROUND - 1, p);
        }
        const self = await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
        assert.equal(self.status, 200);
        assert.equal(self.body.locked_suspect_id, "swan");
        const g = await s.call("GET", "/api/round");
        assert.equal(g.body.locked_suspect_id, "swan");

        const last = await ask(s, "swan", QUESTIONS_PER_ROUND - 1);
        assert.equal(last.body.questions_left, 0);
        assert.equal(s.store.getGame().locked_suspect_id, null);
        const b = await s.call("POST", "/api/chat", { suspect_id: "director", message: "이제 당신" });
        assert.equal(b.status, 200);
        assert.equal(s.store.getGame().locked_suspect_id, "director");
    } finally { await s.close(); }
});

test("라운드 14: 앉기만(start) 하고 질문하지 않으면 잠금 없음 -> 다른 용의자 start 200", async () => {
    const s = await startServer();
    try {
        const a = await s.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
        assert.equal(a.status, 200);
        assert.equal(s.store.getGame().locked_suspect_id, null);
        const b = await s.call("POST", "/api/interrogation/start", { suspect_id: "director" });
        assert.equal(b.status, 200);
        await s.call("POST", "/api/interrogation/end", { suspect_id: "director" });
        assert.equal(s.store.getGame().locked_suspect_id, null);
    } finally { await s.close(); }
});

test("라운드 15: 증거 거절(미획득·재제출) 응답은 잠금을 걸지 않는다", async () => {
    const generate = fakeGenerate();
    const s = await startServer({ generate });
    try {
        const na = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "", is_item: true, item_id: "dress" });
        assert.equal(na.body.rejectReason, "NOT_ACQUIRED");
        assert.equal(na.body.round_ended, false);
        assert.equal(s.store.getGame().locked_suspect_id, null);

        await s.store.acquire("dress");
        await s.call("POST", "/api/chat", { suspect_id: "swan", message: "", is_item: true, item_id: "dress" });
        assert.equal(s.store.getGame().locked_suspect_id, "swan");

        // 다음 라운드(잠금 해제)에서 같은 증거 재제출 -> 거절, 잠금 없음
        await endRoundDirectly(s.store);
        await s.call("POST", "/api/round/next");
        const again = await s.call("POST", "/api/chat", { suspect_id: "swan", message: "", is_item: true, item_id: "dress" });
        assert.equal(again.body.rejectReason, "ITEM_ALREADY_USED");
        assert.equal(s.store.getGame().locked_suspect_id, null);
        assert.equal(generate.calls.length, 1);
    } finally { await s.close(); }
});

test("라운드 16: 잠금은 상태 파일에 남고(앱 재생성 뒤 유지), 초기화·라운드 전환에서 null", async () => {
    const file = await tmpFile();
    const store = createStateStore({ filePath: file, logger: silent });
    await store.load();
    const s = await startServer({ store });
    try {
        await ask(s, "reporter", 1);
    } finally { await s.close(); }

    const store2 = createStateStore({ filePath: file, logger: silent });
    await store2.load();
    assert.equal(store2.getGame().locked_suspect_id, "reporter");
    const t = await startServer({ store: store2 });
    try {
        const blocked = await t.call("POST", "/api/interrogation/start", { suspect_id: "swan" });
        assert.equal(blocked.body.code, "SUSPECT_LOCKED");

        // 초기화(다른 용의자여도)는 루트 잠금을 푼다
        const r = await t.call("POST", "/api/reset-tension", { suspect_id: "swan" });
        assert.equal(r.body.locked_suspect_id, null);
        assert.equal(store2.getGame().locked_suspect_id, null);

        // 라운드 전환도 잠금을 푼다
        await ask(t, "reporter", 1);
        await store2.updateGame(d => { d.phase = "break"; });
        assert.equal(store2.getGame().locked_suspect_id, "reporter");
        const n = await t.call("POST", "/api/round/next");
        assert.equal(n.status, 200);
        assert.equal(n.body.locked_suspect_id, null);
        await store2.flush();
        const written = JSON.parse(await fs.readFile(file, "utf8"));
        assert.equal(written.locked_suspect_id, null);
        assert.equal(written.round, 2);
    } finally { await t.close(); }
});

// S3 F8: LLM 대기 중 경합. Gemini 호출 전 검사를 둘 다 통과한 요청이 쓰기 큐 안 재검사(R1·R10)에서 걸러지는지 고정한다.
// 먼저 부른 generate 가 먼저 끝나게(30ms·60ms) 해 두 요청이 모두 앞 검사를 통과한 뒤 큐에 들어가게 한다.
function staggeredGenerate() {
    let n = 0;
    return fakeGenerate(Array(2).fill(() => {
        const wait = ++n === 1 ? 30 : 60;
        return new Promise(resolve => setTimeout(() => resolve({ text: JSON.stringify({ pressure: 1, reply: "네", emotion: "normal", leakedSecretIndex: -1 }), isRetried: false }), wait));
    }));
}

test("라운드 17: 잠금 없을 때 A·B 첫 질문 동시 -> 200 하나·409 SUSPECT_LOCKED 하나, 진 쪽 상태 불변 (쓰기 큐 안 R10 재검사)", async () => {
    const s = await startServer({ generate: staggeredGenerate() });
    try {
        const [a, b] = await Promise.all([
            s.call("POST", "/api/chat", { suspect_id: "swan", message: "첫 질문" }),
            s.call("POST", "/api/chat", { suspect_id: "director", message: "첫 질문" })
        ]);
        assert.equal(s.generate.calls.length, 2, "두 요청 모두 Gemini 호출 전 검사를 통과해야 경합이다");
        assert.deepEqual([a.status, b.status].sort(), [200, 409]);
        const [won, lost] = a.status === 200 ? [["swan", a], ["director", b]] : [["director", b], ["swan", a]];
        assert.equal(lost[1].body.code, "SUSPECT_LOCKED");
        assert.equal(s.store.getGame().locked_suspect_id, won[0]);

        const loser = s.store.get(lost[0]);
        assert.equal(loser.questions_left, QUESTIONS_PER_ROUND);
        assert.equal(loser.history.length, 0);
        assert.equal(loser.sessions_used, 0);
        const winner = s.store.get(won[0]);
        assert.equal(winner.questions_left, QUESTIONS_PER_ROUND - 1);
        assert.equal(winner.history.length, 2);
    } finally { await s.close(); }
});

test("라운드 18: 같은 용의자 마지막 질문 둘 동시 -> 200 하나·409 NO_QUESTIONS_LEFT 하나, 한 턴만 반영 (쓰기 큐 안 R1 재검사)", async () => {
    const s = await startServer({ generate: staggeredGenerate() });
    try {
        await s.store.updateGame(d => { d.suspects.swan.questions_left = 1; });
        const [a, b] = await Promise.all([
            s.call("POST", "/api/chat", { suspect_id: "swan", message: "마지막 1" }),
            s.call("POST", "/api/chat", { suspect_id: "swan", message: "마지막 2" })
        ]);
        assert.equal(s.generate.calls.length, 2, "두 요청 모두 Gemini 호출 전 검사를 통과해야 경합이다");
        assert.deepEqual([a.status, b.status].sort(), [200, 409]);
        assert.equal((a.status === 409 ? a : b).body.code, "NO_QUESTIONS_LEFT");

        const swan = s.store.get("swan");
        assert.equal(swan.questions_left, 0);
        assert.equal(swan.history.length, 2);
        assert.equal(swan.sessions_used, 1);
        assert.equal(s.store.getGame().locked_suspect_id, null);
    } finally { await s.close(); }
});
