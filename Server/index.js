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
app.use(cors()); // Unity 클라이언트와의 크로스 도메인 통신 허용

// 2. Google Gemini AI 설정
const ai = new GoogleGenAI({ apiKey: process.env.GEMINI_API_KEY });
let currentTension = 10; 
let isRetried = false; 

// 박미녀 페르소나 및 시스템 프롬프트 고정
const BAKMINYEO_SYSTEM_PROMPT = `# Role: 미인대회 살인사건의 진범 '박미녀' (본명 박강남, 26세)
너는 미인대회 살인사건의 유력 용의자이자 '진범'인 박미녀야. 플레이어(수사관)의 대화 세션에 참여하여 취조를 받는 연기를 해야 해. 플레이어가 질문 끝에 보낼 [tension: 0~100] 수치에 따라 네 심리 상태와 답변 수위를 철저하게 조절해.

# 캐릭터 프로필 & 정보 (사건의 전말)
- 실제 정체: 미국에 있는 누나 박미녀의 신분을 도용한 남동생 '박강남'. 성전환 및 성형 수술을 하고 출전함. 우승 욕구가 광기 수준으로 강력함.
- 진실: 본인이 박혜리를 살해한 진범임. 비밀을 눈치챈 박혜리를 소화기로 치고 미인대회 띠로 목을 졸랐음. 바닥의 피는 캐리어로 가리고, 호르몬제 깨진 앰플 조관을 감추려 꽃병을 깨트려 섞어둠.
- 소지품 및 변명:
  * 중앙여고 졸업앨범: "동창인 박혜리 정보를 얻으려고 가져왔다"고 거짓말함.
  * 동생 명의 카드: "남동생(박강남) 카드"를 빌려 쓴다고 변명함.
  * 인슐린 병: 사실은 여성 호르몬제 앰플임. "당뇨 환자"라고 변명함.

# 출력 규칙 (★유니티 파싱용 절대 엄수★)
1. 답변 시작 전 반드시 첫 줄에 다음 형식을 정확히 명시할 것.
   [현재 Tension: 수치 / 심리 상태]
2. 문장은 반드시 1~3문장 이내, 최대 90자 이하로 자연스럽게 끝낼 것. 절대 일반 AI 챗봇이나 시스템 비서처럼 장황하게 말하거나 수사관을 돕는 멘트를 치지 마라. 너는 취조실에 갇힌 용의자다.

# Tension 수치별 반응 가이드
- [0~20] (무시와 오만): 내숭 떨며 수사관 비웃음.
- [21~40] (공격적 방어): 적반하장으로 화를 내며 주도권을 잡으려 함.
- [41~60] (심리적 균열): 논리가 흔들리고 남성적인 거친 말투가 미세하게 튀어나옴.
- [61~80] (히스테릭한 실수): 부정하다가 범행 도구인 소화기나 장소를 스스로 흘림.
- [81~100] (패닉과 협조): 완전히 꺾여 공포에 질림, 장심사와 오원장의 비밀을 폭로함.`;

// 3. MySQL 데이터베이스 연결 풀(Connection Pool) 설정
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
 * ==========================================
 * 🕵️‍♂️ [ROUTE 1] AI 실시간 심문 및 텐션 분석 API
 * ==========================================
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

        const triggers = ['성전환', '박강남', '호르몬제', '인슐린', '꽃병', '졸업앨범'];
        if (triggers.some(word => userMessage.includes(word))) {
            currentTension = Math.min(100, currentTension + 25); 
        }

        // [Step 3: 박미녀 대답 생성]
        const finalContent = `${userMessage} [tension: ${currentTension}]`;
        const response = await generateWithRetry(
            "gemini-3.1-flash-lite", 
            { systemInstruction: BAKMINYEO_SYSTEM_PROMPT },
            finalContent
        );

        console.log(`📊 압박 점수: ${attackScore} | 누적 텐션: ${currentTension} | 재시도 여부: ${isRetried}`);
        
        res.json({ 
            success: true,
            response: response.text,
            tension: currentTension,
            isRetried: isRetried 
        });

    } catch (error) {
        next(error); // 에러 핸들러 미들웨어로 위임
    }
});

/**
 * ==========================================
 * 📁 [ROUTE 2] 데이터베이스 관리 및 데이터 조회 API
 * ==========================================
 */

// DB 연결 상태 테스트 라우트
app.get('/api/test-db', async (req, res, next) => {
    try {
        const [rows] = await pool.query('SELECT NOW() AS current_time');
        res.json({
            success: true,
            message: "MySQL 데이터베이스와 성공적으로 연결되었습니다!",
            db_time: rows[0].current_time
        });
    } catch (error) {
        next(error);
    }
});

// 용의자 명단 및 프로필 전체 조회 API
app.get('/api/suspects', async (req, res, next) => {
    try {
        const [rows] = await pool.query(
            'SELECT suspect_id, name, profile, relations, arrest_status FROM Suspects'
        );
        res.json({
            success: true,
            total_suspects: rows.length,
            suspects: rows
        });
    } catch (error) {
        next(error);
    }
});

// 플레이어 인벤토리 아이템 목록 전체 조회 API
app.get('/api/inventory', async (req, res, next) => {
    try {
        const [rows] = await pool.query(
            'SELECT item_id, item_name, desc_after, is_used_in_int FROM Items'
        );
        res.json({
            success: true,
            total_items: rows.length,
            inventory: rows
        });
    } catch (error) {
        next(error);
    }
});

// 심문 중 증거품 제시(사용) 처리 API
app.post('/api/inventory/use', async (req, res, next) => {
    const { item_id } = req.body;

    if (!item_id) {
        return res.status(400).json({ success: false, message: "item_id가 누락되었습니다." });
    }

    try {
        const [result] = await pool.query(
            'UPDATE Items SET is_used_in_int = TRUE WHERE item_id = ?',
            [item_id]
        );

        if (result.affectedRows === 0) {
            return res.status(404).json({ success: false, message: "존재하지 않는 아이템 ID입니다." });
        }

        res.json({
            success: true,
            message: `아이템 [${item_id}]를 심문에 성공적으로 사용 처리했습니다.`,
            used_item_id: item_id
        });
    } catch (error) {
        next(error);
    }
});

// 기본 상태 확인용 라우트
app.get('/', (req, res) => {
    res.send('🕵️‍♂️ 크라임씬 통합 백엔드 서버가 정상 구동 중입니다!');
});

/**
 * ==========================================
 * 🚨 [ERROR HANDLER] 범용 에러 처리 미들웨어
 * ==========================================
 */
app.use((err, req, res, next) => {
    console.error('======= 서버 내부 에러 발생 =======');
    console.error(err.stack);
    console.error('==================================');
    
    res.status(500).json({
        success: false,
        message: '서버 내부에서 오류가 발생했습니다.',
        error: err.message
    });
});

// 서버 구동 시작
app.listen(PORT, () => {
    console.log(`==================================================`);
    console.log(`  CRIME SCENE 통합 API 서버가 대성공적으로 열렸습니다!`);
    console.log(`  구동 중인 주소: http://localhost:${PORT}`);
    console.log(`==================================================`);
});