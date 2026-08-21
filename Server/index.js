// crime-scene-server/index.js
import express from 'express';
import cors from 'cors';
import dotenv from 'dotenv';
import mysql from 'mysql2/promise'; // 지호 님의 비동기 MySQL 라이브러리
import { GoogleGenAI, Type } from "@google/genai";

dotenv.config();

const app = express();
const PORT = process.env.PORT || 3000;

// 1. 미들웨어 설정
app.use(express.json());
app.use(cors());

// 2. Google Gemini AI 설정
const ai = new GoogleGenAI({ apiKey: process.env.GEMINI_API_KEY });
let currentTension = 10;
let isRetried = false;

// 박미녀 페르소나 및 시스템 프롬프트
const BAKMINYEO_SYSTEM_PROMPT = `# Role: 미인대회 살인사건의 진범 '박미녀' (본명 박강남, 26세)
너는 미인대회 살인사건의 유력 용의자이자 '진범'인 박미녀야. 플레이어(수사관)의 대화 세션에 참여하여 취조를 받는 연기를 해야 해.

# 캐릭터 프로필 & 정보 (사건의 전말)
- 실제 정체: 미국에 있는 누나 박미녀의 신분을 도용한 남동생 '박강남'. 성전환 및 성형 수술을 하고 출전함. 우승 욕구가 광기 수준으로 강력함.
- 진실: 본인이 박혜리를 살해한 진범임. 비밀을 눈치챈 박혜리를 소화기로 치고 미인대회 띠로 목을 졸랐음. 바닥의 피는 캐리어로 가리고, 호르몬제 깨진 앰플 조각을 감추려 꽃병을 깨트려 섞어둠.
- 소지품 및 변명:
  * 중앙여고 졸업앨범: "동창인 박혜리 정보를 얻으려고 가져왔다"고 거짓말함.
  * 동생 명의 카드: "남동생(박강남) 카드"를 빌려 쓴다고 변명함.
  * 인슐린 병: 사실은 여성 호르몬제 앰플임. "당뇨 환자"라고 변명함.`;

// 3. MySQL 데이터베이스 연결 풀 설정 (지호 님 설정 기반)
const pool = mysql.createPool({
    host: process.env.DB_HOST,
    user: process.env.DB_USER,
    password: process.env.DB_PASSWORD,
    database: process.env.DB_NAME,
    waitForConnections: true,
    connectionLimit: 10,
    queueLimit: 0
});

// Gemini 과부하 예외 처리용 재시도 함수
async function generateWithRetry(model, config, contents, retries = 3, delay = 1500) {
    for (let i = 0; i < retries; i++) {
        try {
            return await ai.models.generateContent({ model, contents, config });
        } catch (error) {
            if ((error.status === 503 || error.message.includes("503")) && i < retries - 1) {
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
        const userMessage = req.body.message;
        if (!userMessage) return res.status(400).json({ error: "message 없음" });

        isRetried = false;

        // [Step 1: 유저 질문의 '압박 수위' 분석]
        const analysisResponse = await generateWithRetry(
            "gemini-3.1-flash-lite",
            {
                systemInstruction: "너는 냉철한 게임 시스템 분석기야. 날카로운 질문, 증거 제시, 약점 언급은 15~20점 / 평범한 질문은 5~10점 / 헛소리나 우호적인 태도는 0~5점을 부여해.",
                responseMimeType: "application/json",
                responseSchema: {
                    type: Type.OBJECT,
                    properties: { score: { type: Type.INTEGER } },
                    required: ["score"]
                }
            },
            `수사관의 질문: "${userMessage}"\n평가해서 오직 숫자 score만 반환해.`
        );

        const analysisResult = JSON.parse(analysisResponse.text);
        const attackScore = analysisResult.score || 0;

        // [Step 2: 텐션 계산]
        currentTension = Math.min(100, currentTension + attackScore);

        // 지호 님 키워드 + '소화기' 덧붙임
        const triggers = ['성전환', '박강남', '호르몬제', '인슐린', '꽃병', '졸업앨범', '소화기'];
        if (triggers.some(word => userMessage.includes(word))) {
            currentTension = Math.min(100, currentTension + 25);
        }

        // [Step 3: 박미녀 대답 및 감정(emotion) 실시간 생성]
        const response = await generateWithRetry(
            "gemini-3.1-flash-lite",
            {
                systemInstruction: `${BAKMINYEO_SYSTEM_PROMPT}

★[필수] Tension 수치 및 대사 뉘앙스별 감정(emotion) 강제 규칙★
현재 박미녀의 Tension 수치는 [ ${currentTension} / 100 ] 입니다. 아래 규칙을 최우선으로 적용하여 emotion을 선택하세요.

1. Tension이 70 이상이거나, 자백/범행 인정/비명/극도의 흥분 대사일 때:
   - 절대 'normal'을 선택하지 마십시오.
   - 격분/억지/소리침 -> "angry"
   - 완전히 꺾임/자백/패닉 -> "panic" 또는 "nervous"

2. Tension이 40~69 구간이거나, 수사관이 약점을 찔렀을 때:
   - "nervous", "angry", "sad" 중 선택.

3. Tension이 40 미만이거나 도발/여유를 부릴 때:
   - "smirk", "normal" 중 선택.

* 대사(reply)가 분노나 자백 내용인데 emotion이 'normal'이 되는 오류를 엄격히 금지합니다.
* reply 문장에 [현재 Tension: ...] 같은 시스템 태그는 절대로 포함하지 마십시오.`,
                responseMimeType: "application/json",
                responseSchema: {
                    type: Type.OBJECT,
                    properties: {
                        reply: {
                            type: Type.STRING,
                            description: "박미녀의 순수 대답 텍스트 (1~3문장 이내, 최대 90자)",
                            maxLength: 90
                        },
                        emotion: {
                            type: Type.STRING,
                            description: "상황 및 대사 뉘앙스에 어울리는 박미녀의 현재 감정 상태",
                            enum: ["angry", "panic", "nervous", "sad", "smirk", "normal"]
                        }
                    },
                    required: ["reply", "emotion"]
                }
            },
            `수사관 질문: "${userMessage}"\n현재 박미녀 누적 긴장도(Tension): ${currentTension}/100`
        );

        const rawResponseText = response.text || "";
        let parsedResponse;

        try {
            parsedResponse = JSON.parse(rawResponseText);
        } catch (parseError) {
            parsedResponse = { reply: rawResponseText, emotion: "normal" };
        }

        const replyText = parsedResponse.reply || rawResponseText || "";
        const emotionTag = parsedResponse.emotion || "normal";

        console.log(`📊 압박 점수: ${attackScore} | 누적 텐션: ${currentTension} | 반환 감정: ${emotionTag}`);

        res.json({
            success: true,
            response: replyText,
            emotion: emotionTag,
            tension: currentTension,
            isRetried: isRetried
        });

    } catch (error) {
        next(error);
    }
});

/**
 * 🔄 [ROUTE 2] 긴장도 초기화 API
 */
app.post('/api/reset-tension', (req, res) => {
    currentTension = 10;
    console.log("🔄 용의자 긴장도가 10으로 초기화되었습니다.");
    res.json({ success: true, message: "Tension reset to 10", tension: currentTension });
});

/**
 * 📁 [ROUTE 3] DB 조회 API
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
        const [rows] = await pool.query(
            'SELECT suspect_id, chat_count FROM interrogation_log'
        );

        res.json({
            success: true,
            total_logs: rows.length,
            interrogations: rows
        });
    } catch (error) {
        next(error);
    }
});

app.post('/api/suspects/interrogate', async (req, res, next) => {
    const { suspect_id } = req.body;
    if (!suspect_id) {
        return res.status(400).json({ success: false, message: "suspect_id가 누락되었습니다." });
    }

    try {
        // 1. interrogation_log 테이블의 chat_count 증가 시도
        const [result] = await pool.query(
            'UPDATE interrogation_log SET chat_count = chat_count + 1 WHERE suspect_id = ?',
            [suspect_id]
        );

        // 2. 만약 해당 용의자의 로그 레코드가 아직 없다면 새로 생성 (INSERT)
        if (result.affectedRows === 0) {
            await pool.query(
                'INSERT INTO interrogation_log (suspect_id, chat_count) VALUES (?, 1)',
                [suspect_id]
            );
        }

        res.json({
            success: true,
            message: `용의자 [${suspect_id}] 심문 횟수 증가 완료`
        });
    } catch (error) { 
        next(error);
    }
});
// 서윤 님 room_id 추가 적용 쿼리 유지
app.get('/api/inventory', async (req, res, next) => {
    try {
        const [rows] = await pool.query('SELECT item_id, room_id, item_name, desc_after, is_used_in_int FROM items');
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