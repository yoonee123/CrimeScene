// 국과수 자동 감정 (Docs/Specs/Forensics_Round2.md 4-4 의 1~13)
import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs/promises";
import path from "node:path";
import os from "node:os";
import { createStateStore, STATE_VERSION } from "../lib/state.js";
import { SUSPECT_IDS } from "../data/suspects.js";
import { fakePool, startServer, silent } from "./helpers.js";

// 감정용 가짜 items. 순서는 실제 DB 처럼 섞어 둔다 (F5 순서 검사용)
const ITEMS = [
    { item_id: "insulin", room_id: "room_lodging", item_name: "인슐린", desc_round1: "1R 인슐린", desc_round2: "2R 에스트라디올데포", is_appraisable: 1, is_takeable: 1, is_used_in_int: 0 },
    { item_id: "yearbook", room_id: "room_lodging", item_name: "졸업앨범", desc_round1: "1R 졸업앨범", desc_round2: null, is_appraisable: 0, is_takeable: 1, is_used_in_int: 0 },
    { item_id: "credit_card", room_id: "room_keep", item_name: "신용카드", desc_round1: "1R 신용카드", desc_round2: null, is_appraisable: 1, is_takeable: 1, is_used_in_int: 0 },
    { item_id: "makeup_bag", room_id: "room_keep", item_name: "화장품 파우치", desc_round1: "1R 파우치", desc_round2: "쓰이면 안 되는 값", is_appraisable: 0, is_takeable: 1, is_used_in_int: 0 },
    { item_id: "energy_drink", room_id: "room_keep", item_name: "에너지 드링크", desc_round1: "1R 드링크", desc_round2: "2R 미검출", is_appraisable: 1, is_takeable: 1, is_used_in_int: 0 },
    { item_id: "park_sp", room_id: "room_lodging", item_name: "박미녀 스마트폰", desc_round1: "1R 폰", desc_round2: "2R 00700", is_appraisable: 1, is_takeable: 1, is_used_in_int: 0 },
    // 감정서 2종: 2026-10-06 결정으로 현장에서 줍는 일반 아이템, 감정 대상 아님
    { item_id: "autopsy_report", room_id: "room_keep", item_name: "시신 부검 소견서", desc_round1: "부검 전문", desc_round2: null, is_appraisable: 0, is_takeable: 1, is_used_in_int: 0 },
    { item_id: "phone_forensics", room_id: "room_keep", item_name: "스마트폰 포렌식 보고서", desc_round1: "포렌식 전문", desc_round2: null, is_appraisable: 0, is_takeable: 1, is_used_in_int: 0 }
];

// 라운드당 질문 2 -> 10회에 쉬는 시간
const ENV = { QUESTIONS_PER_ROUND: "2" };

async function start(items = ITEMS, store) {
    return startServer({ pool: fakePool(items), env: ENV, store });
}

async function acquire(s, ...ids) {
    for (const id of ids) {
        const r = await s.call("POST", "/api/inventory/acquire", { item_id: id });
        assert.equal(r.status, 200, `${id}: ${JSON.stringify(r.body)}`);
    }
}

// 다섯 명 질문을 모두 써서 1라운드를 끝낸다 (API 경유 -> 실제 전환 경로)
async function finishRound(s) {
    let last;
    for (const id of SUSPECT_IDS) {
        for (let i = 0; i < 2; i++) {
            last = await s.call("POST", "/api/chat", { suspect_id: id, message: `질문 ${i}` });
            assert.equal(last.status, 200, `${id} ${i}: ${JSON.stringify(last.body)}`);
        }
    }
    assert.equal(last.body.phase, "break");
    return last;
}

const rowOf = (body, id) => body.inventory.find(r => r.item_id === id);
const sorted = arr => [...arr].sort();

test("감정 1: 1라운드 전원 소진 -> phase break, forensics_item_ids 가 채워진다", async () => {
    const s = await start();
    try {
        await acquire(s, "insulin", "park_sp");
        const before = await s.call("GET", "/api/round");
        assert.deepEqual(before.body.forensics, { done: false, item_ids: [], new_item_ids: [] });

        const last = await finishRound(s);
        assert.equal(last.body.round_ended, true);
        const g = await s.call("GET", "/api/round");
        assert.equal(g.body.phase, "break");
        assert.equal(g.body.forensics.done, true);
        assert.deepEqual(sorted(g.body.forensics.item_ids), ["insulin", "park_sp"]);
        assert.deepEqual(sorted(g.body.forensics.new_item_ids), ["insulin", "park_sp"]);
    } finally { await s.close(); }
});

test("감정 2: 획득하지 않은 감정 대상은 목록에 없다", async () => {
    const s = await start();
    try {
        await acquire(s, "insulin");
        await finishRound(s);
        const f = (await s.call("GET", "/api/round")).body.forensics;
        assert.deepEqual(f.item_ids, ["insulin"]);
        for (const id of ["credit_card", "energy_drink", "park_sp"]) assert.equal(f.item_ids.includes(id), false);
    } finally { await s.close(); }
});

test("감정 3: 감정 대상이 아닌 아이템(yearbook·makeup_bag)은 주웠어도 목록에 없다", async () => {
    const s = await start();
    try {
        await acquire(s, "yearbook", "makeup_bag", "energy_drink");
        await finishRound(s);
        const f = (await s.call("GET", "/api/round")).body.forensics;
        assert.deepEqual(f.item_ids, ["energy_drink"]);
        const inv = (await s.call("GET", "/api/inventory")).body;
        assert.equal(rowOf(inv, "makeup_bag").desc_after, "1R 파우치");
        assert.equal(rowOf(inv, "makeup_bag").is_forensics_done, 0);
    } finally { await s.close(); }
});

test("감정 4: 감정 뒤 GET /api/inventory 는 그 행만 2라운드 텍스트, is_forensics_done 1. desc_r2 는 응답에 없다", async () => {
    const s = await start();
    try {
        await acquire(s, "insulin", "yearbook");
        const pre = (await s.call("GET", "/api/inventory")).body;
        assert.ok(pre.inventory.every(r => r.is_forensics_done === 0));
        assert.equal(rowOf(pre, "insulin").desc_after, "1R 인슐린");

        await finishRound(s);
        const inv = (await s.call("GET", "/api/inventory")).body;
        assert.equal(rowOf(inv, "insulin").desc_after, "2R 에스트라디올데포");
        assert.equal(rowOf(inv, "insulin").is_forensics_done, 1);
        // 감정 대상이지만 줍지 않은 것은 1라운드 그대로
        assert.equal(rowOf(inv, "park_sp").desc_after, "1R 폰");
        assert.equal(rowOf(inv, "park_sp").is_forensics_done, 0);
        assert.equal(rowOf(inv, "yearbook").desc_after, "1R 졸업앨범");
        assert.ok(inv.inventory.every(r => !("desc_r2" in r)));
    } finally { await s.close(); }
});

test("감정 5: desc_r2 가 NULL 인 감정 대상은 설명이 그대로, 이름은 언제나 그대로", async () => {
    const s = await start();
    try {
        await acquire(s, "credit_card", "insulin");
        await finishRound(s);
        const inv = (await s.call("GET", "/api/inventory")).body;
        const card = rowOf(inv, "credit_card");
        assert.equal(card.is_forensics_done, 1);
        assert.equal(card.desc_after, "1R 신용카드");
        for (const item of ITEMS) assert.equal(rowOf(inv, item.item_id).item_name, item.item_name);
    } finally { await s.close(); }
});

test("감정 6: 행 수와 순서가 감정 전후로 같다 (F5)", async () => {
    const s = await start();
    try {
        await acquire(s, "insulin", "credit_card", "energy_drink", "park_sp", "yearbook");
        const pre = (await s.call("GET", "/api/inventory")).body;
        await finishRound(s);
        const post = (await s.call("GET", "/api/inventory")).body;
        assert.equal(post.total_items, pre.total_items);
        assert.equal(post.inventory.length, ITEMS.length);
        assert.deepEqual(post.inventory.map(r => r.item_id), pre.inventory.map(r => r.item_id));
        assert.deepEqual(post.inventory.map(r => r.item_id), ITEMS.map(r => r.item_id).sort());   // item_id 오름차순 고정 (QA_Fix_Flow_Ending.md 7장)
        // 기존 필드는 이름도 자리도 그대로 (가짜 풀은 SELECT 가 고른 열만 준다 — DB 열 이름 desc_round1/2 가 새지 않는다)
        assert.deepEqual(Object.keys(post.inventory[0]),
            ["item_id", "room_id", "item_name", "desc_after", "is_takeable", "is_used_in_int", "is_acquired", "is_forensics_done"]);
    } finally { await s.close(); }
});

test("감정 7: 감정서 2종은 감정 대상이 아니다 — 주워도 forensics_item_ids 에 들지 않고 설명도 그대로 (옛 F6 삭제)", async () => {
    const s = await start();
    try {
        await acquire(s, "autopsy_report", "phone_forensics", "insulin");
        await finishRound(s);
        const f = (await s.call("GET", "/api/round")).body.forensics;
        assert.deepEqual(f.item_ids, ["insulin"]);
        assert.deepEqual(f.new_item_ids, ["insulin"]);
        const inv = (await s.call("GET", "/api/inventory")).body;
        for (const id of ["autopsy_report", "phone_forensics"]) {
            assert.equal(rowOf(inv, id).is_acquired, 1);
            assert.equal(rowOf(inv, id).is_forensics_done, 0);
        }
        assert.equal(rowOf(inv, "autopsy_report").desc_after, "부검 전문");
    } finally { await s.close(); }
});

test("감정 8: 아무것도 안 주우면 감정서도 자동으로 들어오지 않는다. done 은 참, 목록은 빈 배열", async () => {
    const s = await start();
    try {
        await finishRound(s);
        assert.deepEqual(s.store.getAcquired(), []);
        const f = (await s.call("GET", "/api/round")).body.forensics;
        assert.deepEqual(f, { done: true, item_ids: [], new_item_ids: [] });
        const inv = (await s.call("GET", "/api/inventory")).body;
        assert.ok(inv.inventory.every(r => r.is_acquired === 0 && r.is_forensics_done === 0));
    } finally { await s.close(); }
});

test("감정 9: 같은 전환을 두 번 태워도 목록이 늘지 않는다 (F3 멱등)", async () => {
    const s = await start();
    try {
        await acquire(s, "insulin", "park_sp");
        await finishRound(s);
        const acquiredBefore = s.store.getAcquired();
        const first = s.store.getForensics();
        const again = await s.store.applyForensics(["insulin", "park_sp", "credit_card"]);
        assert.deepEqual(again.item_ids, first.item_ids);
        assert.deepEqual(sorted(again.new_item_ids), ["insulin", "park_sp"]);
        assert.deepEqual(s.store.getAcquired(), acquiredBefore);
        // 대소문자만 다른 id 도 같은 것으로 본다
        await s.store.applyForensics(["INSULIN"]);
        assert.deepEqual(s.store.getForensics().item_ids, first.item_ids);
    } finally { await s.close(); }
});

test("감정 10: inventory/reset 뒤 전부 1라운드 텍스트로 돌아간다", async () => {
    const s = await start();
    try {
        await acquire(s, "insulin", "energy_drink");
        await finishRound(s);
        const r = await s.call("POST", "/api/inventory/reset");
        assert.equal(r.status, 200);
        const inv = (await s.call("GET", "/api/inventory")).body;
        for (const item of ITEMS) {
            const row = rowOf(inv, item.item_id);
            assert.equal(row.desc_after, item.desc_round1);
            assert.equal(row.is_forensics_done, 0);
            assert.equal(row.is_acquired, 0);
        }
        assert.deepEqual((await s.call("GET", "/api/round")).body.forensics, { done: false, item_ids: [], new_item_ids: [] });
    } finally { await s.close(); }
});

test("감정 11: reset-tension 5회 뒤도 1라운드 텍스트", async () => {
    const s = await start();
    try {
        await acquire(s, "insulin", "park_sp");
        await finishRound(s);
        for (const id of SUSPECT_IDS) {
            const r = await s.call("POST", "/api/reset-tension", { suspect_id: id });
            assert.equal(r.status, 200);
        }
        const inv = (await s.call("GET", "/api/inventory")).body;
        assert.equal(rowOf(inv, "insulin").desc_after, "1R 인슐린");
        assert.ok(inv.inventory.every(r => r.is_forensics_done === 0));
        const g = (await s.call("GET", "/api/round")).body;
        assert.equal(g.phase, "interrogating");
        assert.deepEqual(g.forensics, { done: false, item_ids: [], new_item_ids: [] });
    } finally { await s.close(); }
});

test("감정 12: v3 상태 파일을 읽으면 forensics_item_ids 가 빈 배열, 저장하면 v4", async () => {
    const dir = await fs.mkdtemp(path.join(os.tmpdir(), "crimescene-forensics-"));
    const file = path.join(dir, "state.json");
    const v3 = {
        version: 3, round: 1, phase: "break", locked_suspect_id: null,
        accusation: { done: false, suspect_id: null, isKiller: null, at: null },
        acquired_item_ids: ["insulin"],
        suspects: {}
    };
    await fs.writeFile(file, JSON.stringify(v3), "utf8");
    const store = createStateStore({ filePath: file, logger: silent });
    await store.load();
    assert.deepEqual(store.getForensics(), { done: false, item_ids: [], new_item_ids: [] });
    assert.deepEqual(store.getAcquired(), ["insulin"]);

    await store.applyForensics(["insulin"]);
    const written = JSON.parse(await fs.readFile(file, "utf8"));
    assert.equal(STATE_VERSION, 4);
    assert.equal(written.version, 4);
    assert.deepEqual(written.forensics_item_ids, ["insulin"]);

    // 다시 읽어도 남는다
    const again = createStateStore({ filePath: file, logger: silent });
    await again.load();
    assert.deepEqual(again.getForensics().item_ids, ["insulin"]);
    assert.equal(again.getForensics().done, true);
});

test("감정 13: 2라운드로 넘어가도 감정 상태가 남는다 (F9)", async () => {
    const s = await start();
    try {
        await acquire(s, "insulin");
        await finishRound(s);
        const next = await s.call("POST", "/api/round/next");
        assert.equal(next.status, 200);
        assert.equal(next.body.round, 2);
        assert.deepEqual(next.body.forensics.item_ids, ["insulin"]);
        const inv = (await s.call("GET", "/api/inventory")).body;
        assert.equal(rowOf(inv, "insulin").desc_after, "2R 에스트라디올데포");

        // 2라운드 종료(final)에서는 다시 감정하지 않는다
        await acquire(s, "park_sp");
        let last;
        for (const id of SUSPECT_IDS) {
            for (let i = 0; i < 2; i++) last = await s.call("POST", "/api/chat", { suspect_id: id, message: `2R ${i}` });
        }
        assert.equal(last.body.phase, "final");
        assert.deepEqual((await s.call("GET", "/api/round")).body.forensics.item_ids, ["insulin"]);
    } finally { await s.close(); }
});

test("감정 14: 감정 대상 조회가 실패하면 마지막 질문이 500 이고 상태는 그대로 (전환·감정이 반쪽으로 남지 않는다)", async () => {
    const pool = fakePool(ITEMS);
    let fail = true;
    const query = pool.query.bind(pool);
    pool.query = async (sql, params) => {
        if (fail && sql.includes("is_appraisable")) throw new Error("db down");
        return query(sql, params);
    };
    const s = await startServer({ pool, env: ENV });
    try {
        await acquire(s, "insulin");
        for (const id of SUSPECT_IDS) {
            for (let i = 0; i < 2; i++) {
                const r = await s.call("POST", "/api/chat", { suspect_id: id, message: `질문 ${i}` });
                const isLast = id === SUSPECT_IDS.at(-1) && i === 1;
                assert.equal(r.status, isLast ? 500 : 200);
            }
        }
        assert.equal(s.store.getGame().phase, "interrogating");
        assert.equal(s.store.get(SUSPECT_IDS.at(-1)).questions_left, 1);
        assert.deepEqual(s.store.getForensics().item_ids, []);

        // DB 가 돌아오면 같은 질문으로 정상 전환
        fail = false;
        const r = await s.call("POST", "/api/chat", { suspect_id: SUSPECT_IDS.at(-1), message: "다시" });
        assert.equal(r.status, 200);
        assert.equal(r.body.phase, "break");
        assert.deepEqual(s.store.getForensics().item_ids, ["insulin"]);
    } finally { await s.close(); }
});
