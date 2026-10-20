// 5-A: 용의자 데이터 구조·사다리 순서·증거 등급 표
import { test } from "node:test";
import assert from "node:assert/strict";
import {
    SUSPECTS, SUSPECT_IDS, resolveSuspectId, getSuspect, getSecretLadder, getEvidenceTier, EVIDENCE_TIERS
} from "../data/suspects.js";
import { EVIDENCE_TIERS_ALL } from "../lib/tension.js";

test("용의자 5명, 필수 필드", () => {
    assert.deepEqual([...SUSPECT_IDS].sort(), ["beautiful", "director", "reporter", "screening", "swan"]);
    for (const id of SUSPECT_IDS) {
        const s = SUSPECTS[id];
        assert.equal(s.id, id);
        assert.ok(s.name);
        assert.equal(typeof s.isKiller, "boolean");
        assert.ok(Number.isInteger(s.startTension) && s.startTension >= 0 && s.startTension <= 100);
        assert.ok(s.persona.length > 50);
        assert.ok(s.pressurePoints.length >= 3);
        for (const p of s.pressurePoints) {
            assert.ok(p.topic && p.hint && Array.isArray(p.keywords) && p.keywords.length > 0);
            assert.ok(p.weight > 0 && p.weight <= 20);
        }
        assert.ok(s.secrets.length >= 2);
        assert.ok(s.rejectReply);
    }
});

test("시작 긴장도 N2", () => {
    assert.equal(SUSPECTS.beautiful.startTension, 10);
    assert.equal(SUSPECTS.director.startTension, 15);
    assert.equal(SUSPECTS.reporter.startTension, 20);
    assert.equal(SUSPECTS.screening.startTension, 5);
    assert.equal(SUSPECTS.swan.startTension, 25);
});

test("진범은 beautiful 한 명, killerTell 보유", () => {
    const killers = SUSPECT_IDS.filter(id => SUSPECTS[id].isKiller);
    assert.deepEqual(killers, ["beautiful"]);
    assert.ok(SUSPECTS.beautiful.killerTell.length > 0);
});

test("사다리 순서: index 0..n 연속, 진범은 killerTell 이 마지막 단", () => {
    for (const id of SUSPECT_IDS) {
        const ladder = getSecretLadder(SUSPECTS[id]);
        ladder.forEach((s, i) => assert.equal(s.index, i));
        const last = ladder[ladder.length - 1];
        if (SUSPECTS[id].isKiller) {
            assert.equal(last.isKillerTell, true);
            assert.equal(ladder.length, SUSPECTS[id].secrets.length + 1);
        } else {
            assert.equal(last.isKillerTell, false);
            assert.equal(ladder.length, SUSPECTS[id].secrets.length);
        }
    }
});

test("별칭 해석과 미등록 ID", () => {
    assert.equal(resolveSuspectId("beautiful"), "beautiful");
    assert.equal(resolveSuspectId(" HanMinYeo "), "beautiful");
    assert.equal(resolveSuspectId("gimbaekjo"), "swan");
    assert.equal(resolveSuspectId("nobody"), null);
    assert.equal(resolveSuspectId(""), null);
    assert.equal(resolveSuspectId(undefined), null);
    assert.equal(getSuspect("nobody"), null);
});

test("증거 등급 표: 값이 유효하고 미등록 조합은 irrelevant", async () => {
    for (const id of Object.keys(EVIDENCE_TIERS)) {
        assert.ok(SUSPECT_IDS.includes(id));
        for (const tier of Object.values(EVIDENCE_TIERS[id])) assert.ok(EVIDENCE_TIERS_ALL.includes(tier));
    }
    assert.equal(await getEvidenceTier(null, "beautiful", "yearbook"), "decisive");
    assert.equal(await getEvidenceTier(null, "beautiful", " Yearbook "), "decisive");
    assert.equal(await getEvidenceTier(null, "beautiful", "glass_chop"), "related");
    assert.equal(await getEvidenceTier(null, "beautiful", "dress"), "irrelevant");
    assert.equal(await getEvidenceTier(null, "swan", "dress"), "decisive");
    assert.equal(await getEvidenceTier(null, "nobody", "dress"), "irrelevant");
    assert.equal(await getEvidenceTier(null, "beautiful", ""), "irrelevant");
});

test("증거 등급: DB 조회가 실패하면 상수 표로 판정한다", async () => {
    const failingPool = { async query() { throw new Error("connect ECONNREFUSED"); } };
    const origError = console.error;
    console.error = () => {};
    try {
        assert.equal(await getEvidenceTier(failingPool, "beautiful", "yearbook"), "decisive");
        assert.equal(await getEvidenceTier(failingPool, "beautiful", "glass_chop"), "related");
        assert.equal(await getEvidenceTier(failingPool, "beautiful", "dress"), "irrelevant");
    } finally {
        console.error = origError;
    }
});

// 명세 Suspect_Persona_Cover 3-4·5장: persona 는 겉 이야기만. 비밀 사다리 내용(금지 어구)이 있으면 안 된다.
// 같은 어구가 pressurePoints[].keywords 에는 남아 있어야 한다(질문 매칭용).
const FORBIDDEN_IN_PERSONA = {
    beautiful: ["한강남", "성전환", "성형", "소화기", "교살", "띠로", "캐리어", "앰플", "호르몬", "신분"],
    director: ["3,800", "3800", "투자금", "파산", "18:40", "18시 40", "짐 보관소", "뒤지", "몰래", "꽃병", "불륜"],
    reporter: ["스타킹", "다리 사진", "수집", "18:15", "18시 15", "예약 기사", "미리 송고", "가방을 뒤진"],
    screening: ["내연", "이별", "18:05", "협박", "2억", "한강남", "조작", "합의"],
    swan: ["분노조절", "치료제", "복용", "찢", "칼", "뺨", "쫓겨", "약을 찾으러"]
};

test("persona 에 비밀 사다리 금지 어구가 없다 (5명)", () => {
    assert.deepEqual(Object.keys(FORBIDDEN_IN_PERSONA).sort(), [...SUSPECT_IDS].sort());
    for (const id of SUSPECT_IDS) {
        const persona = SUSPECTS[id].persona;
        for (const phrase of FORBIDDEN_IN_PERSONA[id]) {
            assert.ok(!persona.includes(phrase), `${id} persona 에 금지 어구 "${phrase}" 가 있다`);
        }
        assert.ok(persona.includes("# 겉으로 내세우는 이야기"), `${id} persona 에 겉 이야기 절이 없다`);
    }
});

test("persona 겉 이야기 형식: 진범만 '진범' 을 알고, 5명 모두 살인을 부인한다", () => {
    for (const id of SUSPECT_IDS) {
        const persona = SUSPECTS[id].persona;
        assert.ok(persona.startsWith("# Role:"), id);
        assert.ok(persona.includes("# 말투"), id);
        assert.equal(persona.includes("진범"), SUSPECTS[id].isKiller, `${id}: 진범 언급은 진범만`);
        assert.ok(/부인한다|인정하지 않는다/.test(persona), `${id}: 부인 문장`);
    }
});
