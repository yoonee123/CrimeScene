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

app.post('/chat', async (req, res) => {
  try {
    console.log("📩 요청:", req.body);

    const userMessage = req.body.message;

    if (!userMessage) {
      return res.status(400).json({
        error: "message 없음"
      });
    }

    // 🔥 핵심: 모델 호출 방식 완전히 다름
    const response = await ai.models.generateContent({
      model: "gemini-flash-latest", 
      contents: userMessage
    });

    const aiText = response.text;

    console.log("🤖 응답:", aiText);

    res.json({ response: aiText });

  } catch (error) {
    console.error("🔥 에러 전체:", error);

    res.status(500).json({
      error: error.message
    });
  }
});

app.listen(3000, () => {
  console.log("🚀 서버 실행됨");
});