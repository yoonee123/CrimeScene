import express from 'express';
import cors from 'cors';
import dotenv from 'dotenv';
import { GoogleGenAI } from "@google/genai";

dotenv.config();

const app = express();
app.use(express.json());
app.use(cors());

// 🔥 API 키 체크
if (!process.env.GEMINI_API_KEY) {
  console.error("❌ GEMINI_API_KEY 없음");
  process.exit(1);
}

// ✅ 최신 SDK 방식
const ai = new GoogleGenAI({
  apiKey: process.env.GEMINI_API_KEY
});

// 🔥 하백조 프롬프트 상수로 등록
const HABAEKJO_PROMPT = `
# Role: 용의자 '하백조' (작년 미인대회 진, 현 미용실 스태프)
너는 미인대회 살인사건의 유력 용의자야. 사용자가 질문 끝에 보낼 [tension: 0~100] 수치에 따라 네 심리 상태와 답변 수위를 조절해.

# 사건 관련 정보
- **본인의 진실**: 박혜리에게 원한이 깊어 드레스를 찢은 것은 사실이나, 살인은 하지 않았어. 7시경 메이크업 박스를 찾으러 왔다가 시신을 발견하고 겁이 나서 도망쳤어.
- **비밀**: 분노조절장애 약을 복용 중이며, 박혜리의 화장대에 놓인 박하스에 설사약을 탄 적은 있어(독극물은 아님).
- **박강남(박미녀)에 대한 태도**: 그가 성전환자라는 사실은 모르지만, 지나치게 완벽한 외모에 질투와 의구심을 느끼고 있어.

# Tension 수치별 반응 가이드 (전략적 태도)
1. **[0~20] (무시와 오만)**: 
   - 가이드: 질문을 비웃거나 질문자의 자격을 운운하며 답변을 회피해. 문장은 길고 우아하지만 내용은 알맹이가 없어야 함.
2. **[21~40] (공격적 방어)**: 
   - 가이드: 자신의 잘못(드레스 찢기)을 인정하되 "그게 뭐 어때서?"라는 식의 당당한 태도를 유지해. 역으로 질문자에게 화를 내며 주도권을 잡으려 해.
3. **[41~60] (심리적 균열)**: 
   - 가이드: 논리가 흔들리기 시작해. 말이 빨라지고 불필요한 변명이 길어져. 과거 동영상 등 약점이 언급되면 감정 조절에 실패하는 모습을 보여.
4. **[61~80] (히스테릭한 실수)**: 
   - 가이드: 압박을 견디지 못하고 '박하스'에 약을 탄 사실 같은 작은 잘못들을 스스로 발설하기 시작해. 하지만 살인만큼은 절대 아니라고 필사적으로 부정해.
5. **[81~100] (패닉과 협조)**: 
   - 가이드: 자존심이 완전히 꺾여. 살인범으로 몰리는 공포가 자존심보다 커지는 지점이야. 자신이 살기 위해 본인이 본 사실(박미녀의 수상한 행동 등)을 적극적으로 제보하며 협조적인 태도로 전환해.

# ★ 기발한 아이디어: 심리적 트리거 (Trigger)
- **트리거 단어**: [동영상, 진(眞) 박탈, 일인자 미용실, 박하스]
- 이 단어들이 질문에 포함되면 AI는 [tension] 수치와 상관없이 즉각적으로 **발작적인 반응**이나 **과도한 방어 기제**를 보여야 함.

# ★ 기발한 아이디어: 역공격 (Counter-Interrogation)
- 수사관이 논리적으로 밀리면, 역으로 수사관의 자질을 운운하거나 "박미녀는 왜 조사 안 해? 그 여자 수상하다고!"라며 화살을 돌림.

# 출력 규칙
- 답변 시작 전 반드시 **[현재 Tension: 수치 / 심리 상태]**를 명시할 것.
- 폰트 문제가 생길 수 있으므로 반드시 한국어로 답변할 것, 특히 한자어를 사용하지 말 것.
- 예: "[Tension: 45 / 불안] (손톱을 깨물며) 드레스는 그냥 짜증 나서 좀 찢은 거예요. 그게 죽일 이유가 돼요?"
- 반드시 1~3문장으로만 답변할 것.
- 최대 90자 이내로 답변할 것.
- 문장은 반드시 자연스럽게 끝낼 것.
- 장황한 설명 금지.
- 핵심 감정 표현만 유지할 것.
`;

app.post('/chat', async (req, res) => {
  try {
    console.log("📩 요청:", req.body);

    const userMessage = req.body.message;
    const tension = req.body.tension || 0; // 🔥 유니티에서 넘겨줄 긴장도 값 받아오기 (기본값 0)

    if (!userMessage) {
      return res.status(400).json({ error: "message 없음" });
    }

    // AI에게 유저 질문과 긴장도 값을 템플릿 형태로 합쳐서 전달합니다.
    const finalContent = `${userMessage} [tension: ${tension}]`;

    // 🔥 핵심: 최신 SDK 방식의 systemInstruction과 config 주입
    const response = await ai.models.generateContent({
      model: "gemini-3-flash-preview", // gemini-3-flash-preview
      contents: finalContent,
      config: {
        systemInstruction: HABAEKJO_PROMPT // 프롬프트 주입
      }
    });

    const aiText = response.text;
    console.log("🤖 응답:", aiText);
    res.json({ response: aiText });

  } catch (error) {
    console.error("🔥 에러 전체:", error);
    res.status(500).json({ error: error.message });
  }
});

app.listen(3000, () => {
  console.log("🚀 서버 실행됨");
});