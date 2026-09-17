// 심문 엔진 v2: 긴장도 공식, 클램프, 누설 주사위, 심박수 변환.
// 명세: Docs/Specs/Interrogation_Engine_v2.md 2장. 모든 수치는 상수로 두어 조정 가능하게 한다.

// N1: 세션당 질문 수 (질문·증거 제출 모두 1회로 센다)
export const QUESTIONS_PER_SESSION = 8;
// R1: 용의자당 심문 세션 수
export const SESSIONS_PER_SUSPECT = 2;
// R5: 세션당 증거 제출 횟수 (2026-09-15 변경: 용의자당 공용 풀 -> 세션 단위)
// 세션은 용의자당 SESSIONS_PER_SUSPECT 회이므로 한 용의자에게 낼 수 있는 증거는 최대 2개이고,
// 한 세션에 몰아서 낼 수는 없다.
export const EVIDENCE_PER_SESSION = 1;

// 긴장도 범위
export const TENSION_MIN = 0;
export const TENSION_MAX = 100;

// 2-1: 질문 압박 점수 범위
export const PRESSURE_MIN = -10;
export const PRESSURE_MAX = 20;
// 5장: 압박 포인트 표 밖의 이유로 15 이상을 주면 이 값으로 낮춘다
export const PRESSURE_SUSPICIOUS_THRESHOLD = 15;
export const PRESSURE_SUSPICIOUS_CAP = 10;

// N4: 증거 기본값과 등급 계수
export const EVIDENCE_BASE = 15;
export const EVIDENCE_TIER_COEF = Object.freeze({
    decisive: 1.0,
    related: 0.5,
    irrelevant: -0.5
});
export const EVIDENCE_TIERS_ALL = Object.freeze(Object.keys(EVIDENCE_TIER_COEF));

// N6: 한 턴 총 변화 클램프
export const TURN_DELTA_MIN = -15;
export const TURN_DELTA_MAX = 35;

// N5: 누설 확률 계수와 시작 구간
export const LEAK_COEF = 0.8;
export const LEAK_START = 40;

// 2-5: 심박수 곡선과 누설 턴 스파이크
export const BPM_MIN = 62;
export const BPM_RANGE = 83;
export const LEAK_BPM_SPIKE = 15;

export function clamp(value, min, max) {
    return Math.min(max, Math.max(min, value));
}

// LLM 이 낸 pressure 를 정수·범위로 클램프한다. 숫자가 아니면 폴백 0.
export function clampPressure(raw) {
    const n = Number(raw);
    if (!Number.isFinite(n)) return 0;
    return clamp(Math.trunc(n), PRESSURE_MIN, PRESSURE_MAX);
}

// 점수 조작 방지 휴리스틱 (5장): 압박 포인트 키워드가 질문에 하나도 없는데 15 이상이면 10 으로 낮춘다.
// pressurePoints 는 data/suspects.js 의 { topic, keywords, ... } 배열.
export function guardPressure(pressure, message, pressurePoints) {
    if (pressure < PRESSURE_SUSPICIOUS_THRESHOLD) return pressure;
    if (matchesPressurePoint(message, pressurePoints)) return pressure;
    return PRESSURE_SUSPICIOUS_CAP;
}

// 질문이 압박 포인트 표의 키워드(또는 주제)를 하나라도 담고 있는지
export function matchesPressurePoint(message, pressurePoints) {
    const text = String(message || "").toLowerCase();
    if (!text) return false;
    for (const point of pressurePoints || []) {
        const words = [point.topic, ...(point.keywords || [])];
        if (words.some(w => w && text.includes(String(w).toLowerCase()))) return true;
    }
    return false;
}

// 정확히 .5 인 값은 짝수 쪽으로 반올림한다 (half-to-even). 명세 2-2 의 예시 4개(+10, +20, -5, -10)를 모두 만족하는 반올림 (2026-09-11 확정).
export function roundHalfEven(value) {
    const floor = Math.floor(value);
    const diff = value - floor;
    if (Math.abs(diff - 0.5) < 1e-9) return floor % 2 === 0 ? floor : floor + 1;
    return Math.round(value);
}

// 2-2: 증거 증감분. evidenceDelta = round(tier × 15 × (0.5 + tension_before / 100))
export function evidenceDelta(tier, tensionBefore) {
    const coef = EVIDENCE_TIER_COEF[tier];
    if (coef === undefined) throw new Error(`알 수 없는 증거 등급: ${tier}`);
    const t = clamp(Number(tensionBefore) || 0, TENSION_MIN, TENSION_MAX);
    return roundHalfEven(coef * EVIDENCE_BASE * (0.5 + t / 100));
}

// 2-3: 한 턴 적용. delta 클램프 후 세션 시작 긴장도를 바닥으로 삼는다.
export function applyTurn({ tension, sessionStartTension, pressure = 0, evidenceDelta: evDelta = 0 }) {
    const delta = clamp(pressure + evDelta, TURN_DELTA_MIN, TURN_DELTA_MAX);
    const floor = clamp(Number(sessionStartTension) || 0, TENSION_MIN, TENSION_MAX);
    const next = clamp(tension + delta, floor, TENSION_MAX);
    return { delta, next, applied: next - tension };
}

// 2-4: 누설 확률. 40 미만 0, 40~100 에서 0.8 × (t - 40) / 60
export function leakProbability(tension) {
    const t = clamp(Number(tension) || 0, TENSION_MIN, TENSION_MAX);
    if (t < LEAK_START) return 0;
    return LEAK_COEF * (t - LEAK_START) / (TENSION_MAX - LEAK_START);
}

// 누설 주사위. random 은 [0,1) 을 돌려주는 함수 (테스트에서 주입).
export function rollLeak(tension, remainingSecrets, random = Math.random) {
    if (!(remainingSecrets > 0)) return false;
    const p = leakProbability(tension);
    if (p <= 0) return false;
    return random() < p;
}

function smoothstep(x) {
    const c = clamp(x, 0, 1);
    return c * c * (3 - 2 * c);
}

// 2-5: bpm(t) = 62 + 83 × smoothstep(t/100). 0:62, 25:75, 50:104, 75:132, 100:145
export function tensionToBpm(tension) {
    const t = clamp(Number(tension) || 0, TENSION_MIN, TENSION_MAX);
    return Math.round(BPM_MIN + BPM_RANGE * smoothstep(t / TENSION_MAX));
}

// 응답용 bpm. 누설 턴은 +15 (저장하지 않는다)
export function bpmForTurn(tension, leaked) {
    return tensionToBpm(tension) + (leaked ? LEAK_BPM_SPIKE : 0);
}
