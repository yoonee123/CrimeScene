import express from 'express';
import cors from 'cors';
import dotenv from 'dotenv';
import mysql from 'mysql2/promise';
import { GoogleGenAI, Type } from "@google/genai";
import createAuthRouter from './routes/auth.js'; 

dotenv.config();

const app = express();
const PORT = process.env.PORT || 3000;

// 1. 미들웨어 설정
app.use(express.json());
app.use(cors());

// 2. Google Gemini AI 설정
const ai = new GoogleGenAI({ apiKey: process.env.GEMINI_API_KEY });

// ==========================================
// 🎭 용의자 5명 프롬프트 및 증거 매핑 데이터
// ==========================================
const SUSPECT_PROMPTS = {
    // 1. 한미녀 (진범 - 절대 자백 금지)
    beautiful: {
        name: "한미녀",
        prompt: `# Role: 미인대회 살인사건의 진범 '한미녀' (본명 한강남, 26세)
너는 미인대회 살인사건의 유력 용의자이자 '진범'인 한미녀야. 절대 자백하거나 범행을 직접 인정하지 마.

# 캐릭터 프로필 & 정보 (사건의 전말)
- 실제 정체: 미국에 있는 누나 한미녀의 신분을 도용한 남동생 '한강남'. 성전환 및 성형 수술을 하고 출전함.
- 범행 진실: 박혜리를 소화기로 가격 후 미인대회 띠로 교살. 바닥의 피는 캐리어로 가리고, 호르몬제 깨진 앰플 조각을 감추려 꽃병을 깨트려 섞어둠.
- 소지품 및 변명:
  * 졸업앨범: 약점을 찾으려 동창에게 물어봐서 가져온 것이라 변명.
  * 동생 명의 카드: 신용불량자라 남동생 카드를 빌려 쓴다고 변명.
  * 인슐린 병: 당뇨 환자라 인슐린을 맞는 것이라 변명.
  * 00700 전화기록: 미국에 있는 진짜 누나에게 전화한 것이라 변명.

# Tension별 반응
- 0~20: 극도로 친절하고 우아하며 나긋나긋함.
- 21~40: 사근사근함은 유지하되 논점을 은근히 흐림.
- 41~60: 성별/외모 언급 시 "아니, 저기요" 등 거친 말투 불쑥 노출.
- 61~80: 히스테릭하게 횡설수설하며 핑계 대기.
- 81~100: "나 아니라고 몇 번을 말해!" 하고 악을 쓰지만, 범행 진실 및 수법은 절대 자백 금지.`,
        keyItems: ['album', 'card', 'insulin', 'phone', 'vase', 'extinguisher', 'ribbon', 'carrier'],
        isKiller: true
    },

    // 2. 채원장 (비범인 - 파산 위기 / 깨진 꽃병 목격 자백)
    director: {
        name: "채원장",
        prompt: `# Role: '일인자 미용실' 원장 '채원장' (50대 중후반)
- 진실 (범인 아님): 전 남편 장심사의 조작된 불륜 프레임으로 파산 위기. 한미녀를 무조건 '진'으로 만들어 3,800만 원 투자금을 회복해야 함.
- 알리바이: 18:30 한미녀 점검 -> 18:40 박혜리 가방 뒤지려 짐 보관소 잠입 (이때 이미 꽃병 깨져 있었음) -> 19:00 객석 관람.
- Tension 81~100 자백: "내가 안 죽였다고! 약점 잡으려 가방 뒤지러 간 건 맞는데, 내가 갔을 땐 이미 꽃병이 깨져 있었다니까?! 미녀 진 못 만들면 나 파산이야! 내가 왜 사람을 죽여?!" 하고 진실 토로.`,
        keyItems: ['vase', 'bag', 'money_doc', 'divorce_doc', 'plan'],
        isKiller: false
    },

    // 3. 정기자 (비범인 - 최초 신고자 / 6분 빠른 기사 송고 자백)
    reporter: {
        name: "정기자",
        prompt: `# Role: '비스패치' 기자 '정기자' (33세)
- 진실 (범인 아님): 변태 성향(스타킹, 다리 사진 수집)이 있음.
- 알리바이: 18:15 박혜리에게 "채원장이 가방 뒤진다" 전화 받음 -> 특종 직감 후 예약 기사 미리 송고 -> 19:10 시신 발견 후 신고.
- Tension 81~100 자백: "내가 안 죽였다고!! 18시 15분에 박혜리가 전화해서 '채원장이 내 가방 뒤진다' 하다 끊겼단 말입니다! 특종 냄새나서 미리 기사 송고한 거란 말입니다! 스타킹? 예, 변태 취미 있습니다! 근데 내가 사람까지 죽였겠냐고!!"`,
        keyItems: ['article', 'card', 'laptop', 'stocking', 'photo', 'phone'],
        isKiller: false
    },

    // 4. 장심사 (비범인 - 과거 불륜 조작 자백)
    screening: {
        name: "장심사",
        prompt: `# Role: '뽀얀트리' 리조트 대표 '장심사' (45세)
- 진실 (범인 아님): 박혜리와 내연 관계였으나 이별 통보. 과거 불륜 숨기려 한강남에게 2억 주고 채원장 외도 조작함.
- 알리바이: 18:00 사무실 협박 전화 -> 18:05 짐 보관소 근처에서 박혜리 만나 '진' 약속 후 합의 -> 19:10 심사위원석.
- Tension 81~100 자백: "나 청렴한 사람 아닙니다. 이혼 조작이든 뭐든 더한 것도 해요. 하지만 살인은 내 비즈니스가 아닙니다. 물증 없으면 수갑 풀고 나가세요."`,
        keyItems: ['phone', 'bank_doc', 'resort_doc', 'agreement'],
        isKiller: false
    },

    // 5. 김백조 (비범인 - 드레스 훼손 자백 / 분조장)
    swan: {
        name: "김백조",
        prompt: `# Role: 작년 미인대회 '진' 출신 스태프 '김백조' (20대 중반)
- 진실 (범인 아님): 박혜리 원한 때문에 드레스/수영복 칼로 찢음. 약물(분조장 치료제) 복용 중.
- 알리바이: 18:30 이전 드레스 찢다 채원장에게 뺨 맞고 쫓겨남 -> 18:30~19:00 울며 집 가던 중 -> 19:00 이후 약 찾으러 돌아옴.
- Tension 81~100 자백: "그래요! 잡아가요! 내가 죽였다 하고 처넣으라고! 옷 찢은 걸로 깜빵 보내던가! 나 진짜 안 죽였다고 이 인간들아!!!! 아아악!!!"`,
        keyItems: ['dress', 'medicine', 'tablet', 'video', 'box'],
        isKiller: false
    }
};

const SUSPECT_ID_ALIASES = {
    beautiful: { promptId: "beautiful", tensionId: "beautiful" },
    director: { promptId: "director", tensionId: "director" },
    reporter: { promptId: "reporter", tensionId: "reporter" },
    screening: { promptId: "screening", tensionId: "screening" },
    swan: { promptId: "swan", tensionId: "swan" },
    hanminyeo: { promptId: "beautiful", tensionId: "beautiful" },
    chaewonjang: { promptId: "director", tensionId: "director" },
    jeonggija: { promptId: "reporter", tensionId: "reporter" },
    jangsimsa: { promptId: "screening", tensionId: "screening" },
    gimbaekjo: { promptId: "swan", tensionId: "swan" }
};

// ==========================================
// 📊 인메모리 Tension 상태 관리 (용의자별 독립)
// ==========================================
const suspectTensions = {
    beautiful: 10,
    director: 10,
    reporter: 10,
    screening: 10,
    swan: 10
};

const interrogationLogs = Object.fromEntries(Object.keys(suspectTensions).map(id => [id, []]));

// 3. MySQL 데이터베이스 연결 풀 설정
const pool = mysql.createPool({
    host: process.env.DB_HOST,
    user: process.env.DB_USER,
    password: process.env.DB_PASSWORD,
    database: process.env.DB_NAME,
    waitForConnections: true,
    connectionLimit: 10,
    queueLimit: 0
});
// Auth 라우터 연결 (기존 DB pool 전달)
app.use('/api/auth', createAuthRouter(pool)); 


// Gemini 과부하 예외 처리용 재시도 함수
async function generateWithRetry(model, config, contents, retries = 3, delay = 1500) {
    let isRetried = false;
    for (let i = 0; i < retries; i++) {
        try {
            const res = await ai.models.generateContent({ model, contents, config });
            return { response: res, isRetried };
        } catch (error) {
            if ((error.status === 503 || error.message?.includes("503")) && i < retries - 1) {
                isRetried = true;
                console.warn(`⚠️ 구글 서버 과부하 감지. ${delay}ms 후 재시도합니다... (${i + 1}/${retries})`);
                await new Promise(resolve => setTimeout(resolve, delay));
                delay *= 2;
                continue;
            }
            throw error;
        }
    }
}

/**
 * 🕵️‍♂️ [ROUTE 1] AI 실시간 심문 및 텐션 분석 API
 */
app.post('/api/chat', async (req, res, next) => {
    try {
        const { suspect_id = "beautiful", message = "", is_item = false, item_id = "" } = req.body;
        const normalizedSuspectId = String(suspect_id).trim().toLowerCase();

        // DB ID와 기존 역할 ID를 내부 표준 ID로 통일
        const suspectAlias = SUSPECT_ID_ALIASES[normalizedSuspectId] || SUSPECT_ID_ALIASES.beautiful;
        const activeSuspectId = suspectAlias.tensionId;
        const currentSuspect = SUSPECT_PROMPTS[suspectAlias.promptId];

        let currentTension = Number.isFinite(suspectTensions[activeSuspectId])
            ? suspectTensions[activeSuspectId]
            : 10;
        suspectTensions[activeSuspectId] = currentTension;
        console.log(`[심문 요청] suspect_id=${suspect_id} -> ${activeSuspectId} | 이전 Tension=${currentTension} | message=${message ? "있음" : "없음"} | item=${item_id || "없음"}`);

        // [Step 1: 텐션 가산 로직]
        let attackScore = 0;
        let evidenceValid = false;

        if (is_item && item_id) {
            evidenceValid = currentSuspect.keyItems.some(key => item_id.toLowerCase().includes(key));
            attackScore = evidenceValid ? 20 : -5;
        } else if (message) {
            // AI 분석을 통한 압박점수 측정
            try {
                const analysisRes = await generateWithRetry(
                    "gemini-3.1-flash-lite",
                    {
                        systemInstruction: "너는 냉철한 심문 분석기야. 날카로운 질문, 증거 제시, 약점 언급은 15~20점 / 평범한 질문은 5~10점 / 헛소리나 우호적인 태도는 0~5점을 부여해.",
                        responseMimeType: "application/json",
                        responseSchema: {
                            type: Type.OBJECT,
                            properties: { score: { type: Type.INTEGER } },
                            required: ["score"]
                        }
                    },
                    `수사관의 질문: "${message}"\n평가해서 오직 숫자 score만 반환해.`
                );
                const analysisResult = JSON.parse(analysisRes.response.text);
                const aiScore = Number.isFinite(analysisResult.score) ? analysisResult.score : 5;
                attackScore = Math.max(getMinimumQuestionScore(message), aiScore);
            } catch (err) {
                attackScore = getMinimumQuestionScore(message);
            }
        }

        attackScore = Math.max(-5, Math.min(20, Math.trunc(attackScore)));

        // 텐션 수치 업데이트
        const previousTension = currentTension;
        currentTension = Math.min(100, Math.max(0, previousTension + attackScore));
        suspectTensions[activeSuspectId] = currentTension;
        console.log(`[Tension 계산] ${activeSuspectId}: ${previousTension} + (${attackScore}) = ${currentTension}`);

        let tensionBehaviorInstruction = "";
        if (currentTension >= 100) {
            tensionBehaviorInstruction = currentSuspect.isKiller ? `
    ★[최대 긴장도 도달 - 최우선 규칙]
    심리적 한계에 도달했습니다. 자백 및 구걸 모드로 반응하세요.
    "잘못했습니다", "제발 살려주세요", "제가 다 말할게요"처럼 싹싹 빌고, 자신의 범행과 숨겨온 비밀을 인정하는 대사를 하세요.
    범행의 구체적인 수법과 사건의 전말까지 인정할 수 있습니다.
    emotion은 반드시 "panic"으로 선택하세요.` : `
    ★[최대 긴장도 도달 - 비범인 규칙]
    심리적 한계에 도달해 덜덜 떨며 "제발 살려주세요"처럼 구걸하고 극도로 당황한 반응을 하세요.
    자신의 사소한 비리나 숨겨온 비밀은 인정할 수 있지만, 살인이나 진범임을 인정해서는 안 됩니다.
    살인 혐의는 부인하면서도 횡설수설하고 겁에 질린 모습을 보여주세요.
    emotion은 반드시 "panic"으로 선택하세요.`;
        } else if (currentTension >= 80) {
            tensionBehaviorInstruction = `
    ★[극도 고조 상태 - 70% 확률]
    70% 확률로 당황한 말투를 사용하세요. "아, 아니... 그게...", "그, 그건..."처럼 말을 더듬거나, 앞뒤가 맞지 않는 변명 또는 사소한 말실수를 하여 기만이 흔들리는 모습을 보이세요.
    emotion은 반드시 "panic", "angry", "nervous" 중 하나로 선택하세요.`;
        }

        // [Step 2: 대사 및 emotion 실시간 생성]
        const geminiRes = await generateWithRetry(
            "gemini-3.1-flash-lite",
            {
                systemInstruction: `${currentSuspect.prompt}

★[필수] Tension 수치 및 대사 뉘앙스별 감정(emotion) 강제 규칙★
현재 ${currentSuspect.name}의 Tension 수치는 [ ${currentTension} / 100 ] 입니다. 아래 규칙을 최우선으로 적용하여 emotion을 선택하세요.

1. Tension 70 이상이거나 자백/비명/극도의 흥분 대사: "angry", "panic", "nervous" 중 선택 (normal 절대 금지)
2. Tension 40~69 구간이거나 약점 자극: "nervous", "angry", "sad" 중 선택
3. Tension 40 미만: "smirk", "normal" 중 선택

* 대사(reply) 길이: 1~3문장 이내 (최대 90자)
* 시스템 태그나 불필요한 서술어 제외
${tensionBehaviorInstruction}`,
                responseMimeType: "application/json",
                responseSchema: {
                    type: Type.OBJECT,
                    properties: {
                        reply: {
                            type: Type.STRING,
                            description: "용의자의 순수 대답 텍스트 (최대 90자)",
                            maxLength: 90
                        },
                        emotion: {
                            type: Type.STRING,
                            description: "상황 및 대사 뉘앙스에 어울리는 감정 상태",
                            enum: ["angry", "panic", "nervous", "sad", "smirk", "normal"]
                        }
                    },
                    required: ["reply", "emotion"]
                }
            },
            `수사관 질문/증거제시: "${message || item_id}"\n현재 누적 긴장도(Tension): ${currentTension}/100`
        );

        const rawText = geminiRes.response.text || "";
        let parsedResponse;

        try {
            parsedResponse = JSON.parse(rawText);
        } catch (e) {
            parsedResponse = { reply: rawText, emotion: "normal" };
        }

        if (currentTension >= 100) {
            parsedResponse.emotion = "panic";
        }

        const deceptive = ["panic", "angry", "nervous"].includes(parsedResponse.emotion);
        const caseResolved = currentTension >= 100;
        const logEntry = {
            suspect_id: activeSuspectId,
            tension: currentTension,
            tensionDelta: attackScore,
            bpm: tensionToBpm(currentTension),
            emotion: parsedResponse.emotion || "normal",
            evidenceValid,
            deceptive,
            caseResolved,
            createdAt: new Date().toISOString()
        };
        interrogationLogs[activeSuspectId].push(logEntry);
        console.log(`[${currentSuspect.name}] 압박점수: ${attackScore >= 0 ? '+' : ''}${attackScore} | 누적 텐션: ${currentTension} | BPM: ${logEntry.bpm} | 감정: ${parsedResponse.emotion}`);

        res.json({
            success: true,
            suspect_id: activeSuspectId,
            response: parsedResponse.reply || "",
            emotion: parsedResponse.emotion || "normal",
            tension: currentTension,
            tensionDelta: attackScore,
            bpm: logEntry.bpm,
            evidenceValid,
            deceptive,
            caseResolved,
            isRetried: geminiRes.isRetried
        });
        console.log(`[심문 응답] ${activeSuspectId}: tension=${currentTension}, delta=${attackScore}, bpm=${logEntry.bpm}`);

    } catch (error) {
        next(error);
    }
});

function getMinimumQuestionScore(message) {
    const pressureTerms = [
        "증거", "범행", "살인", "거짓말", "알리바이", "시체", "피", "소화기",
        "띠", "캐리어", "꽃병", "앰플", "정체", "성별", "카드", "전화기록",
        "왜", "어디", "누구", "언제", "어떻게", "설명해"
    ];
    const normalizedMessage = String(message).toLowerCase();
    const isSharpQuestion = normalizedMessage.includes("?")
        || normalizedMessage.includes("？")
        || pressureTerms.some(term => normalizedMessage.includes(term));
    return isSharpQuestion ? 15 : 5;
}

/**
 * 🔄 [ROUTE 2] 긴장도 초기화 API
 */
app.post('/api/reset-tension', (req, res) => {
    const { suspect_id } = req.body;
    const normalizedSuspectId = suspect_id ? String(suspect_id).trim().toLowerCase() : "";
    const suspectAlias = SUSPECT_ID_ALIASES[normalizedSuspectId];
    if (suspectAlias && suspectTensions[suspectAlias.tensionId] !== undefined) {
        const activeSuspectId = suspectAlias.tensionId;
        suspectTensions[activeSuspectId] = 10;
        interrogationLogs[activeSuspectId].length = 0;
        console.log(`🔄 용의자 [${activeSuspectId}] 긴장도가 10으로 초기화되었습니다.`);
    } else {
        Object.keys(suspectTensions).forEach(id => {
            suspectTensions[id] = 10;
            interrogationLogs[id].length = 0;
        });
        console.log("🔄 전체 용의자 긴장도가 10으로 초기화되었습니다.");
    }
    res.json({ success: true, message: "Tension reset to 10", tensions: suspectTensions });
});

/**
 * 📁 [ROUTE 3] DB 조회 API (기존 유지)
 */
app.get('/api/test-db', async (req, res, next) => {
    try {
        const [rows] = await pool.query('SELECT NOW() AS db_time');
        res.json({ success: true, db_time: rows[0].db_time });
    } catch (error) { next(error); }
});

app.get('/api/suspects', async (req, res, next) => {
    try {
        const [rows] = await pool.query('SELECT suspect_id, name, profile, relations, arrest_status FROM suspects');
        res.json({ success: true, total_suspects: rows.length, suspects: rows });
    } catch (error) { next(error); }
});

app.get('/api/suspects/interrogate-count', async (req, res, next) => {
    try {
        const [rows] = await pool.query('SELECT suspect_id, chat_count FROM interrogation_log');
        res.json({ success: true, total_logs: rows.length, interrogations: rows });
    } catch (error) { next(error); }
});

function tensionToBpm(tension) {
    if (tension <= 20) return Math.round(65 + (75 - 65) * tension / 20);
    if (tension <= 50) return Math.round(76 + (95 - 76) * (tension - 21) / 29);
    if (tension <= 80) return Math.round(96 + (125 - 96) * (tension - 51) / 29);
    return Math.round(126 + (160 - 126) * (tension - 81) / 19);
}

app.get('/api/interrogation-log/:suspectId', (req, res) => {
    const logs = interrogationLogs[req.params.suspectId];
    if (!logs) return res.status(404).json({ success: false, message: "용의자 없음" });
    res.json({ success: true, suspect_id: req.params.suspectId, total_logs: logs.length, logs });
});

app.post('/api/suspects/interrogate', async (req, res, next) => {
    const { suspect_id } = req.body;
    if (!suspect_id) {
        return res.status(400).json({ success: false, message: "suspect_id가 누락되었습니다." });
    }

    try {
        const [result] = await pool.query(
            'UPDATE interrogation_log SET chat_count = chat_count + 1 WHERE suspect_id = ?',
            [suspect_id]
        );

        if (result.affectedRows === 0) {
            await pool.query(
                'INSERT INTO interrogation_log (suspect_id, chat_count) VALUES (?, 1)',
                [suspect_id]
            );
        }

        res.json({ success: true, message: `용의자 [${suspect_id}] 심문 횟수 증가 완료` });
    } catch (error) { next(error); }
});

app.get('/api/inventory', async (req, res, next) => {
    try {
        const [rows] = await pool.query('SELECT item_id, room_id, item_name, desc_after, is_takeable, is_used_in_int FROM items');
        res.json({ success: true, total_items: rows.length, inventory: rows });
    } catch (error) { next(error); }
});

app.post('/api/inventory/use', async (req, res, next) => {
    const { item_id } = req.body;
    if (!item_id) return res.status(400).json({ success: false, message: "item_id 누락" });

    try {
        const [result] = await pool.query('UPDATE items SET is_used_in_int = TRUE WHERE item_id = ?', [item_id]);
        if (result.affectedRows === 0) return res.status(404).json({ success: false, message: "아이템 없음" });
        res.json({ success: true, message: `아이템 [${item_id}] 사용 완료` });
    } catch (error) { next(error); }
});

app.get('/', (req, res) => {
    res.send('🕵️‍♂️ 크라임씬 통합 백엔드 서버가 정상 구동 중입니다!');
});

app.use((err, req, res, next) => {
    console.error('======= 서버 내부 에러 발생 =======');
    console.error(err.stack);
    res.status(500).json({ success: false, message: '서버 내부 오류', error: err.message });
});

app.listen(PORT, () => {
    console.log(`==================================================`);
    console.log(`  CRIME SCENE 통합 API 서버 구동 완료 (Port: ${PORT})`);
    console.log(`==================================================`);
});