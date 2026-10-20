// 5-A: 프롬프트 조립·스키마·응답 파싱
import { test } from "node:test";
import assert from "node:assert/strict";
import { RESPONSE_SCHEMA, NO_NEW_FACTS_RULE, CASE_BRIEF, buildSystemPrompt, buildUserPrompt, playerTurnText, parseModelResponse, tensionBand, EMOTIONS } from "../lib/prompt.js";
import { SUSPECTS, SUSPECT_IDS, getSecretLadder } from "../data/suspects.js";
import { createInitialSuspectState } from "../lib/state.js";

test("스키마: 필수 필드 4개, emotion enum", () => {
    assert.deepEqual([...RESPONSE_SCHEMA.required].sort(), ["emotion", "leakedSecretIndex", "pressure", "reply"]);
    assert.deepEqual(RESPONSE_SCHEMA.properties.emotion.enum, [...EMOTIONS]);
    assert.equal(RESPONSE_SCHEMA.type, "OBJECT");
});

test("밴드 규칙 경계", () => {
    assert.equal(tensionBand(0).name, "침착");
    assert.equal(tensionBand(39).name, "침착");
    assert.equal(tensionBand(40).name, "동요");
    assert.equal(tensionBand(69).name, "동요");
    assert.equal(tensionBand(70).name, "불안");
    assert.equal(tensionBand(89).name, "불안");
    assert.equal(tensionBand(90).name, "극도 불안");
    assert.equal(tensionBand(100).name, "극도 불안");
});

test("시스템 프롬프트: persona·압박 포인트·흘린 비밀·누설 지시·밴드·출력 규칙 순서", () => {
    const suspect = SUSPECTS.beautiful;
    const state = createInitialSuspectState(suspect);
    state.tension = 75;
    state.leaked_secrets = [0];
    const ladder = getSecretLadder(suspect);
    const text = buildSystemPrompt({ suspect, state, leakAllowed: true, nextSecret: ladder[1], evidence: null });

    const idx = (s) => { const i = text.indexOf(s); assert.ok(i >= 0, `누락: ${s}`); return i; };
    const iPersona = idx("# Role:");
    const iPoints = idx("# 압박 포인트");
    const iLeaked = idx("# 이미 흘린 비밀");
    const iTurn = idx("# 이번 턴 지시");
    const iBand = idx("# 현재 상태: 긴장도 75/100 (불안)");
    const iOut = idx("# 출력 규칙");
    assert.ok(iPersona < iPoints && iPoints < iLeaked && iLeaked < iTurn && iTurn < iBand && iBand < iOut);
    assert.ok(text.includes(`[0] ${suspect.secrets[0].text}`));
    assert.ok(text.includes(`[1] "${suspect.secrets[1].text}"`));
    assert.ok(text.includes("직접 자백은 금지"));
    assert.ok(!text.includes("Tension별 반응"));
});

test("시스템 프롬프트: 누설 불허 시 -1 지시, 진범 마지막 단은 killerTell 안내", () => {
    const suspect = SUSPECTS.beautiful;
    const state = createInitialSuspectState(suspect);
    const noLeak = buildSystemPrompt({ suspect, state, leakAllowed: false, nextSecret: null });
    assert.ok(noLeak.includes("leakedSecretIndex 는 -1"));
    const ladder = getSecretLadder(suspect);
    const tell = buildSystemPrompt({ suspect, state, leakAllowed: true, nextSecret: ladder[ladder.length - 1] });
    assert.ok(tell.includes("범인만 알 수 있는 디테일"));
});

test("시스템 프롬프트: 증거 판정 문구", () => {
    const suspect = SUSPECTS.swan;
    const state = createInitialSuspectState(suspect);
    const silent = buildSystemPrompt({ suspect, state, leakAllowed: false, nextSecret: null, evidence: { itemId: "dress", tier: "decisive", delta: 11, silent: true } });
    assert.ok(silent.includes("말없이 물건을 내밀었다"));
    assert.ok(silent.includes('"dress" 의 연관도 판정: 결정적'));
    const irr = buildSystemPrompt({ suspect, state, leakAllowed: false, nextSecret: null, evidence: { itemId: "insulin", tier: "irrelevant", delta: -5, silent: false } });
    assert.ok(irr.includes("연관도 판정: 무관"));
    assert.ok(!irr.includes("말없이"));
});

test("사용자 프롬프트: 기록 교대 + 이번 질문/증거", () => {
    const history = [
        { role: "player", text: "어디 있었죠?" },
        { role: "suspect", text: "객석이요." }
    ];
    const q = buildUserPrompt({ history, message: "확실해요?" });
    assert.ok(q.includes("수사관: 어디 있었죠?\n용의자: 객석이요."));
    assert.ok(q.endsWith("수사관: 확실해요?"));
    const empty = buildUserPrompt({ history: [], message: "안녕" });
    assert.ok(empty.includes("(첫 질문)"));
    const ev = buildUserPrompt({ history: [], message: "", evidence: { itemId: "dress" } });
    assert.ok(ev.includes('증거 "dress"'));
    assert.ok(ev.includes("(말없이 물건을 내밀었다)"));
});

test("playerTurnText", () => {
    assert.equal(playerTurnText("질문"), "질문");
    assert.equal(playerTurnText("질문", { itemId: "dress" }), "[증거 제시: dress] 질문");
    assert.equal(playerTurnText("", { itemId: "dress" }), "[증거 제시: dress] (말없이 내밀었다)");
});

test("parseModelResponse: 정상·폴백", () => {
    const ok = parseModelResponse(JSON.stringify({ pressure: 17, reply: " 네. ", emotion: "nervous", leakedSecretIndex: 1 }));
    assert.deepEqual(ok, { pressure: 17, reply: "네.", emotion: "nervous", leakedSecretIndex: 1, parsed: true });
    const badEmotion = parseModelResponse(JSON.stringify({ pressure: 5, reply: "네", emotion: "happy", leakedSecretIndex: "x" }));
    assert.equal(badEmotion.emotion, "normal");
    assert.equal(badEmotion.leakedSecretIndex, -1);
    const raw = parseModelResponse("그냥 문장");
    assert.deepEqual(raw, { pressure: 0, reply: "그냥 문장", emotion: "normal", leakedSecretIndex: -1, parsed: false });
    const empty = parseModelResponse(undefined);
    assert.equal(empty.reply, "");
});

// 명세 Suspect_Persona_Cover 3-4: 아직 흘리지 않은 비밀은 프롬프트에 없다 (5명)
test("시스템 프롬프트: 누설 불허 턴에는 secrets·killerTell 본문이 하나도 없다", () => {
    for (const id of SUSPECT_IDS) {
        const suspect = SUSPECTS[id];
        const state = createInitialSuspectState(suspect);
        const text = buildSystemPrompt({ suspect, state, leakAllowed: false, nextSecret: null });
        for (const sec of suspect.secrets) {
            assert.ok(!text.includes(sec.text), `${id}: secrets[${sec.index}] 본문이 프롬프트에 있다`);
        }
        if (suspect.killerTell) assert.ok(!text.includes(suspect.killerTell), `${id}: killerTell 이 프롬프트에 있다`);
        assert.ok(text.includes("# 이미 흘린 비밀"));
        assert.ok(text.includes("- 없음"));
    }
});

test("시스템 프롬프트: 흘린 비밀 [0] 만 있을 때 [1]·[2] 본문은 없다", () => {
    for (const id of SUSPECT_IDS) {
        const suspect = SUSPECTS[id];
        const state = createInitialSuspectState(suspect);
        state.leaked_secrets = [0];
        const text = buildSystemPrompt({ suspect, state, leakAllowed: false, nextSecret: null });
        assert.ok(text.includes(`[0] ${suspect.secrets[0].text}`), `${id}: 흘린 [0] 이 없다`);
        for (const sec of suspect.secrets.slice(1)) {
            assert.ok(!text.includes(sec.text), `${id}: 아직 안 흘린 secrets[${sec.index}] 본문이 프롬프트에 있다`);
        }
        if (suspect.killerTell) assert.ok(!text.includes(suspect.killerTell), `${id}: killerTell 이 프롬프트에 있다`);
    }
});

test("시스템 프롬프트: 압박 포인트 표에 hint 가 없다 (topic·weight 만)", () => {
    for (const id of SUSPECT_IDS) {
        const suspect = SUSPECTS[id];
        const state = createInitialSuspectState(suspect);
        const ladder = getSecretLadder(suspect);
        for (const args of [
            { leakAllowed: false, nextSecret: null },
            { leakAllowed: true, nextSecret: ladder[0] }
        ]) {
            const text = buildSystemPrompt({ suspect, state, ...args });
            suspect.pressurePoints.forEach((p, i) => {
                assert.ok(text.includes(`${i + 1}. ${p.topic} (최대 +${p.weight})`), `${id}: 압박 포인트 ${i + 1} 줄`);
                assert.ok(!text.includes(p.hint), `${id}: hint "${p.hint}" 가 프롬프트에 있다`);
            });
        }
    }
});

test("시스템 프롬프트: ④ 이번 턴 지시에 '겉 이야기 밖 사실 금지' 줄이 누설 허용·불허 양쪽에, 증거 문구 앞에 있다", () => {
    const rule = '- 위에 적힌 "겉으로 내세우는 이야기"와 "이미 흘린 비밀" 밖의 사실을 새로 인정하거나 지어내지 않는다. 모르는 것을 물으면 부인하거나 둘러댄다.';
    assert.equal(NO_NEW_FACTS_RULE, rule);
    const suspect = SUSPECTS.director;
    const state = createInitialSuspectState(suspect);
    const ladder = getSecretLadder(suspect);
    const evidence = { itemId: "loan_contract", tier: "decisive", delta: 11, silent: false };
    const cases = [
        buildSystemPrompt({ suspect, state, leakAllowed: false, nextSecret: null }),
        buildSystemPrompt({ suspect, state, leakAllowed: true, nextSecret: ladder[0] }),
        buildSystemPrompt({ suspect, state, leakAllowed: false, nextSecret: null, evidence }),
        buildSystemPrompt({ suspect, state, leakAllowed: true, nextSecret: ladder[0], evidence })
    ];
    for (const text of cases) {
        const iTurn = text.indexOf("# 이번 턴 지시");
        const iRule = text.indexOf(rule);
        const iBand = text.indexOf("# 현재 상태");
        assert.ok(iTurn >= 0 && iRule > iTurn && iRule < iBand, "지시 줄이 ④ 절 안에 없다");
        assert.equal(text.split(rule).length - 1, 1, "지시 줄은 한 번만");
        const iEvidence = text.indexOf("- 제시된 증거");
        if (iEvidence >= 0) assert.ok(iRule < iEvidence, "지시 줄이 증거 문구 뒤에 있다");
    }
});

test("시스템 프롬프트: 다섯 용의자 모두 공통 사건 블록이 persona 앞에 있고 피해자 박혜리가 명시된다 (UNITY-274)", () => {
    assert.ok(CASE_BRIEF.includes("박혜리"));
    assert.ok(CASE_BRIEF.includes("한미녀와는 다른 사람") || CASE_BRIEF.includes("박혜리와 한미녀는 다른 사람"));
    assert.equal(SUSPECT_IDS.length, 5);
    for (const id of SUSPECT_IDS) {
        const suspect = SUSPECTS[id];
        const state = createInitialSuspectState(suspect);
        const text = buildSystemPrompt({ suspect, state, leakAllowed: false, nextSecret: null, evidence: null });
        assert.ok(text.indexOf(CASE_BRIEF) >= 0 && text.indexOf(CASE_BRIEF) < text.indexOf("# Role:"), `${id}: 공통 블록 위치`);
        assert.ok(suspect.persona.includes("피해자 박혜리와의 관계:"), `${id}: persona 에 피해자 박혜리 없음`);
        assert.ok(!suspect.persona.includes("- 피해자와의 관계:"), `${id}: 옛 줄이 남음`);
    }
});

test("공통 사건 블록에 비밀·killerTell·hint 본문이 없다", () => {
    for (const id of SUSPECT_IDS) {
        const suspect = SUSPECTS[id];
        for (const s of suspect.secrets) assert.ok(!CASE_BRIEF.includes(s.text), `${id} 비밀 [${s.index}]`);
        if (suspect.killerTell) assert.ok(!CASE_BRIEF.includes(suspect.killerTell), `${id} killerTell`);
        for (const p of suspect.pressurePoints) assert.ok(!CASE_BRIEF.includes(p.hint), `${id} hint`);
    }
});
