// 심문 엔진 v2: LLM 1회 호출용 프롬프트 조립, 구조화 출력 스키마, 응답 파싱 (명세 5장).
// @google/genai 의 Type 열거값은 "OBJECT"/"STRING"/"INTEGER" 문자열과 같으므로 SDK 를 import 하지 않는다.

import { PRESSURE_MIN, PRESSURE_MAX } from "./tension.js";
import { getSecretLadder } from "../data/suspects.js";

export const EMOTIONS = Object.freeze(["angry", "panic", "nervous", "sad", "smirk", "normal"]);
export const REPLY_MAX_LENGTH = 90;

// 구조화 출력 스키마 (responseSchema)
export const RESPONSE_SCHEMA = Object.freeze({
    type: "OBJECT",
    properties: {
        pressure: {
            type: "INTEGER",
            description: `수사관의 이번 질문이 용의자를 얼마나 압박했는지 (${PRESSURE_MIN}~${PRESSURE_MAX}). 압박 포인트 정면 타격 15~20, 관련 주제 6~14, 평범한 질문 1~5, 무관·우호적 -3~-10`
        },
        reply: {
            type: "STRING",
            description: `용의자의 대사 (최대 ${REPLY_MAX_LENGTH}자, 1~3문장)`
        },
        emotion: {
            type: "STRING",
            description: "대사에 어울리는 감정",
            enum: [...EMOTIONS]
        },
        leakedSecretIndex: {
            type: "INTEGER",
            description: "이번 대사에서 흘린 비밀의 번호. 흘리지 않았으면 -1"
        }
    },
    required: ["pressure", "reply", "emotion", "leakedSecretIndex"]
});

// 긴장도 밴드별 말투·감정 규칙 (강제 아님)
export function tensionBand(tension) {
    if (tension >= 90) {
        return {
            name: "극도 불안",
            emotions: ["panic", "nervous"],
            guide: "극도로 불안하다. 말을 더듬고 앞뒤가 흔들리지만 질문에는 반드시 논리적으로 답한다. 자백하거나 구걸하지 않는다."
        };
    }
    if (tension >= 70) {
        return {
            name: "불안",
            emotions: ["nervous", "angry", "panic"],
            guide: "불안해서 말을 더듬거나 사소한 말실수를 한다. 그래도 질문에는 답한다."
        };
    }
    if (tension >= 40) {
        return {
            name: "동요",
            emotions: ["nervous", "sad", "angry"],
            guide: "동요한다. 방어적이거나 짜증을 내지만 논리는 유지한다."
        };
    }
    return {
        name: "침착",
        emotions: ["normal", "smirk"],
        guide: "침착하다. 여유 있게 받아넘긴다."
    };
}

const TIER_LABEL = { decisive: "결정적", related: "관련", irrelevant: "무관" };

// ④ 이번 턴 지시 공통 줄 (명세 Suspect_Persona_Cover 3-2): persona 는 겉 이야기만 담으므로, 그 밖의 사실을 새로 인정·창작하지 못하게 막는다.
export const NO_NEW_FACTS_RULE = '- 위에 적힌 "겉으로 내세우는 이야기"와 "이미 흘린 비밀" 밖의 사실을 새로 인정하거나 지어내지 않는다. 모르는 것을 물으면 부인하거나 둘러댄다.';

// 공통 사건 블록 (명세 Suspect_Victim_Context 2-1): 다섯 용의자에게 같은 공개 사실만 준다. 비밀·killerTell·hint·사인·흉기·시각 순서는 넣지 않는다.
export const CASE_BRIEF = `# 사건 (모든 등장인물이 아는 공개 사실)
- 미인대회 대회장의 짐 보관소에서 참가자 박혜리가 숨진 채 발견됐다. 19:10 에 신고됐다.
- 수사관이 "피해자"라고 하면 박혜리를 말한다.
- 등장인물: 한미녀(참가자) · 채원장('일인자 미용실' 원장) · 장심사(심사위원, '뽀얀트리' 리조트 대표) · 정기자('비스패치' 기자) · 김백조(작년 '진' 출신 스태프).
- 피해자 박혜리와 한미녀는 다른 사람이다.`;

// 시스템 프롬프트: 공통 사건 블록 -> persona -> 압박 포인트 표(topic·weight 만, hint 는 넣지 않는다) -> 흘린 비밀 -> 이번 턴 지시 -> 밴드 규칙 -> 출력 규칙
export function buildSystemPrompt({ suspect, state, leakAllowed, nextSecret, evidence = null }) {
    const lines = [];
    lines.push(CASE_BRIEF);
    lines.push("");
    lines.push(suspect.persona.trim());
    lines.push("");

    lines.push("# 압박 포인트 (수사관의 질문이 이 주제를 정면으로 찌르면 pressure 를 높게, 무관하면 낮게 매긴다)");
    suspect.pressurePoints.forEach((p, i) => {
        lines.push(`${i + 1}. ${p.topic} (최대 +${p.weight})`);
    });
    lines.push("");

    const ladder = getSecretLadder(suspect);
    const leaked = ladder.filter(s => state.leaked_secrets.includes(s.index));
    lines.push("# 이미 흘린 비밀 (다시 새로운 사실처럼 말하지 않는다. 추궁당하면 인정한 범위 안에서만 답한다)");
    if (leaked.length === 0) {
        lines.push("- 없음");
    } else {
        for (const s of leaked) lines.push(`- [${s.index}] ${s.text}`);
    }
    lines.push("");

    lines.push("# 이번 턴 지시");
    if (leakAllowed && nextSecret) {
        lines.push(`- 이번 답변에서 다음 비밀 [${nextSecret.index}] "${nextSecret.text}" 을(를) 질문 주제와 연결해 무심코 흘려라. 직접 자백은 금지. 흘렸다면 leakedSecretIndex 에 ${nextSecret.index} 를 적는다.`);
        if (nextSecret.isKillerTell) {
            lines.push("- 이것은 범인만 알 수 있는 디테일이다. 자신이 범인이라고는 절대 말하지 않는다.");
        }
    } else {
        lines.push("- 비밀을 새로 흘리지 않는다. 흔들리더라도 논리적으로 답하라. leakedSecretIndex 는 -1.");
    }
    lines.push(NO_NEW_FACTS_RULE);
    if (evidence) {
        if (evidence.silent) {
            lines.push("- 수사관이 말없이 물건을 내밀었다. 물건에 반응해 답하라. pressure 는 0 으로 둔다.");
        }
        lines.push(`- 제시된 증거 "${evidence.itemId}" 의 연관도 판정: ${TIER_LABEL[evidence.tier] || evidence.tier}. ${evidence.tier === "irrelevant"
            ? "너와 무관한 물건이다. 여유를 되찾고 가볍게 받아넘겨라."
            : evidence.tier === "related"
                ? "너와 관련된 물건이다. 설명이 궁색해진다."
                : "너의 핵심 약점과 직결된 물건이다. 크게 흔들린다."}`);
    }
    lines.push("");

    const band = tensionBand(state.tension);
    lines.push(`# 현재 상태: 긴장도 ${state.tension}/100 (${band.name})`);
    lines.push(`- ${band.guide}`);
    lines.push(`- 이 밴드에서 어울리는 감정: ${band.emotions.join(", ")}. 대사에 맞게 고른다.`);
    lines.push("- 어떤 긴장도에서도 살인을 자백하지 않는다. 구걸하지 않는다. 질문에 답한다.");
    lines.push("- 긴장도 숫자나 점수를 대사에 넣지 않는다.");
    lines.push("");

    lines.push("# 출력 규칙");
    lines.push(`- JSON 만 출력한다: pressure(${PRESSURE_MIN}~${PRESSURE_MAX} 정수), reply(${REPLY_MAX_LENGTH}자 이내 1~3문장), emotion(${EMOTIONS.join("|")}), leakedSecretIndex(-1 또는 비밀 번호)`);
    lines.push("- 시스템 태그, 지문, 괄호 서술을 넣지 않는다.");
    return lines.join("\n");
}

// 사용자 프롬프트: 전체 대화 기록 + 이번 질문(+증거)
export function buildUserPrompt({ history, message, evidence = null }) {
    const lines = [];
    lines.push("# 지금까지의 대화");
    if (!history || history.length === 0) {
        lines.push("(첫 질문)");
    } else {
        for (const h of history) {
            lines.push(`${h.role === "player" ? "수사관" : "용의자"}: ${h.text}`);
        }
    }
    lines.push("");
    lines.push("# 이번 턴");
    if (evidence) {
        lines.push(`수사관이 증거 "${evidence.itemId}" 을(를) 내밀었다.`);
        lines.push(message ? `수사관: ${message}` : "수사관: (말없이 물건을 내밀었다)");
    } else {
        lines.push(`수사관: ${message}`);
    }
    return lines.join("\n");
}

// 대화 기록에 남길 플레이어 발화 텍스트
export function playerTurnText(message, evidence = null) {
    if (evidence) {
        return message ? `[증거 제시: ${evidence.itemId}] ${message}` : `[증거 제시: ${evidence.itemId}] (말없이 내밀었다)`;
    }
    return message;
}

// 모델 응답 파싱. JSON 이 아니면 원문을 대사로 쓰고 나머지는 폴백.
export function parseModelResponse(rawText) {
    const text = String(rawText || "");
    let data = null;
    try {
        data = JSON.parse(text);
    } catch {
        data = null;
    }
    if (!data || typeof data !== "object") {
        return { pressure: 0, reply: text.trim(), emotion: "normal", leakedSecretIndex: -1, parsed: false };
    }
    const emotion = EMOTIONS.includes(data.emotion) ? data.emotion : "normal";
    const leakedSecretIndex = Number.isInteger(data.leakedSecretIndex) ? data.leakedSecretIndex : -1;
    const reply = typeof data.reply === "string" ? data.reply.trim() : "";
    return { pressure: data.pressure, reply, emotion, leakedSecretIndex, parsed: true };
}
