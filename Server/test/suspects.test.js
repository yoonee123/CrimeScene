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

test("증거 등급 표: 값이 유효하고 미등록 조합은 irrelevant", () => {
    for (const id of Object.keys(EVIDENCE_TIERS)) {
        assert.ok(SUSPECT_IDS.includes(id));
        for (const tier of Object.values(EVIDENCE_TIERS[id])) assert.ok(EVIDENCE_TIERS_ALL.includes(tier));
    }
    assert.equal(getEvidenceTier("beautiful", "yearbook"), "decisive");
    assert.equal(getEvidenceTier("beautiful", " Yearbook "), "decisive");
    assert.equal(getEvidenceTier("beautiful", "glass_chop"), "related");
    assert.equal(getEvidenceTier("beautiful", "dress"), "irrelevant");
    assert.equal(getEvidenceTier("swan", "dress"), "decisive");
    assert.equal(getEvidenceTier("nobody", "dress"), "irrelevant");
    assert.equal(getEvidenceTier("beautiful", ""), "irrelevant");
});
