// 5-A 엔진 코어: 공식·클램프·바닥·주사위 경계·심박수
import { test } from "node:test";
import assert from "node:assert/strict";
import {
    clampPressure, guardPressure, evidenceDelta, roundHalfEven, applyTurn, leakProbability, rollLeak, tensionToBpm, bpmForTurn,
    PRESSURE_MIN, PRESSURE_MAX, TURN_DELTA_MIN, TURN_DELTA_MAX, LEAK_BPM_SPIKE
} from "../lib/tension.js";

test("clampPressure: 정수·범위 클램프, 비숫자는 0", () => {
    assert.equal(clampPressure(25), PRESSURE_MAX);
    assert.equal(clampPressure(-30), PRESSURE_MIN);
    assert.equal(clampPressure(7.9), 7);
    assert.equal(clampPressure("12"), 12);
    assert.equal(clampPressure("abc"), 0);
    assert.equal(clampPressure(undefined), 0);
    assert.equal(clampPressure(NaN), 0);
});

test("guardPressure: 압박 포인트 키워드 없이 15 이상이면 10, 키워드 있으면 유지", () => {
    const points = [{ topic: "졸업앨범", keywords: ["앨범", "동창"] }];
    assert.equal(guardPressure(18, "날씨 좋죠?", points), 10);
    assert.equal(guardPressure(15, "취미가 뭐예요", points), 10);
    assert.equal(guardPressure(18, "이 앨범은 왜 가지고 있죠?", points), 18);
    assert.equal(guardPressure(20, "졸업앨범 얘기 좀 하죠", points), 20);
    assert.equal(guardPressure(14, "날씨 좋죠?", points), 14);
    assert.equal(guardPressure(-5, "날씨 좋죠?", points), -5);
});

test("roundHalfEven: .5 는 짝수 쪽, 나머지는 일반 반올림", () => {
    assert.equal(roundHalfEven(10.5), 10);
    assert.equal(roundHalfEven(19.5), 20);
    assert.equal(roundHalfEven(-5.25), -5);
    assert.equal(roundHalfEven(-9.75), -10);
    assert.equal(roundHalfEven(-4.5), -4);
    assert.equal(roundHalfEven(7.51), 8);
    assert.equal(roundHalfEven(7.49), 7);
});

test("evidenceDelta: 명세 2-2 예시 값", () => {
    assert.equal(evidenceDelta("decisive", 20), 10);
    assert.equal(evidenceDelta("decisive", 80), 20);
    assert.equal(evidenceDelta("irrelevant", 20), -5);
    assert.equal(evidenceDelta("irrelevant", 80), -10);
    assert.equal(evidenceDelta("related", 20), 5);
    assert.equal(evidenceDelta("related", 80), 10);
    assert.equal(evidenceDelta("decisive", 0), 8);
    assert.equal(evidenceDelta("decisive", 100), 22);
    assert.throws(() => evidenceDelta("unknown", 50));
});

test("applyTurn: 총 변화 클램프 -15 ~ +35", () => {
    const up = applyTurn({ tension: 10, sessionStartTension: 10, pressure: 20, evidenceDelta: 23 });
    assert.equal(up.delta, TURN_DELTA_MAX);
    assert.equal(up.next, 45);
    const down = applyTurn({ tension: 50, sessionStartTension: 0, pressure: -10, evidenceDelta: -10 });
    assert.equal(down.delta, TURN_DELTA_MIN);
    assert.equal(down.next, 35);
});

test("applyTurn: 세션 시작 긴장도 아래로 내려가지 않는다 (바닥)", () => {
    const r = applyTurn({ tension: 32, sessionStartTension: 30, pressure: -10, evidenceDelta: 0 });
    assert.equal(r.delta, -10);
    assert.equal(r.next, 30);
    assert.equal(r.applied, -2);
    const same = applyTurn({ tension: 30, sessionStartTension: 30, pressure: -8 });
    assert.equal(same.next, 30);
    assert.equal(same.applied, 0);
});

test("applyTurn: 상한 100", () => {
    const r = applyTurn({ tension: 95, sessionStartTension: 50, pressure: 20, evidenceDelta: 10 });
    assert.equal(r.delta, 30);
    assert.equal(r.next, 100);
    assert.equal(r.applied, 5);
});

test("leakProbability: 경계값", () => {
    assert.equal(leakProbability(0), 0);
    assert.equal(leakProbability(39), 0);
    assert.equal(leakProbability(40), 0);
    assert.ok(Math.abs(leakProbability(70) - 0.4) < 1e-9);
    assert.ok(Math.abs(leakProbability(100) - 0.8) < 1e-9);
    assert.ok(Math.abs(leakProbability(150) - 0.8) < 1e-9);
});

test("rollLeak: 남은 비밀 없으면 false, 주사위 경계", () => {
    assert.equal(rollLeak(100, 0, () => 0), false);
    assert.equal(rollLeak(39, 3, () => 0), false);
    assert.equal(rollLeak(40, 3, () => 0), false);
    assert.equal(rollLeak(100, 3, () => 0.79), true);
    assert.equal(rollLeak(100, 3, () => 0.8), false);
    assert.equal(rollLeak(70, 1, () => 0.39), true);
    assert.equal(rollLeak(70, 1, () => 0.4), false);
});

test("tensionToBpm: 명세 2-5 곡선", () => {
    assert.equal(tensionToBpm(0), 62);
    assert.equal(tensionToBpm(25), 75);
    assert.equal(tensionToBpm(50), 104);
    assert.equal(tensionToBpm(75), 132);
    assert.equal(tensionToBpm(100), 145);
    assert.equal(tensionToBpm(-5), 62);
    assert.equal(tensionToBpm(200), 145);
});

test("bpmForTurn: 누설 턴 +15", () => {
    assert.equal(bpmForTurn(50, false), 104);
    assert.equal(bpmForTurn(50, true), 104 + LEAK_BPM_SPIKE);
});
