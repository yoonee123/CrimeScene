import express from 'express';
import authenticateToken from '../middleware/authMiddleware.js';

const router = express.Router();

export default function createInterrogationRouter(pool) {
  // [1] 심문 상태 조회 API (GET /api/interrogation/:suspectId)
  router.get('/:suspectId', authenticateToken, async (req, res, next) => {
    try {
      const { saveId, isGuest } = req.user; 
      const { suspectId } = req.params;

      // 게스트 모드 예외 처리
      if (isGuest || !saveId) {
        console.log(`👤 [게스트 심문 조회] DB 조회 생략 | 용의자: ${suspectId}`);
        return res.json({ success: true, isGuest: true, data: null });
      }

      console.log(`🔍 [심문 조회 요청] Save ID: ${saveId} | 용의자: ${suspectId}`);
      
      // save_id와 suspect_id 조건으로 DB 조회
      const [rows] = await pool.query(
        'SELECT * FROM interrogation_state WHERE save_id = ? AND suspect_id = ?',
        [saveId, suspectId]
        
      );

      if (rows.length === 0) {
        return res.status(404).json({ success: false, message: '심문 상태 정보가 없습니다.' });
      }

      res.json({ success: true, data: rows[0] });
    } catch (error) {
      console.error('[Get Interrogation Error]', error);
      next(error);
    }
  });

  // [2] 심문 상태 갱신/저장 API (POST /api/interrogation/:suspectId/update)
  router.post('/:suspectId/update', authenticateToken, async (req, res, next) => {
    try {
      const { saveId, isGuest } = req.user;
      const { suspectId } = req.params;
      const { tension, questions_left, used_item_ids, leaked_secrets, history } = req.body;

      // 게스트 모드 예외 처리
      if (isGuest || !saveId) {
        console.log(`👤 [게스트 심문 상태 저장] DB 저장 생략 | 용의자: ${suspectId} | 긴장도: ${tension}`);
        return res.json({ success: true, isGuest: true, message: '게스트 모드: 임시 저장 완료' });
      }

      console.log(`💾 [심문 저장 요청] Save ID: ${saveId} | 용의자: ${suspectId} | 긴장도: ${tension}`);

      const sql = `
        INSERT INTO interrogation_state 
          (save_id, suspect_id, tension, questions_left, used_item_ids, leaked_secrets, history)
        VALUES (?, ?, ?, ?, ?, ?, ?)
        ON DUPLICATE KEY UPDATE
          tension = VALUES(tension),
          questions_left = VALUES(questions_left),
          used_item_ids = VALUES(used_item_ids),
          leaked_secrets = VALUES(leaked_secrets),
          history = VALUES(history),
          updated_at = NOW();
      `;

      await pool.query(sql, [
        saveId,
        suspectId,
        tension,
        questions_left,
        JSON.stringify(used_item_ids || []),
        JSON.stringify(leaked_secrets || []),
        JSON.stringify(history || [])
      ]);

      res.json({ success: true, message: '저장 완료' });
    } catch (error) {
      console.error('[Update Interrogation Error]', error);
      next(error);
    }
  });

  // [3] 대화 내역 추가/업데이트 API (POST /api/interrogation/:suspectId/dialogue)
  router.post('/:suspectId/dialogue', authenticateToken, async (req, res, next) => {
    try {
      const { saveId, isGuest } = req.user;
      const { suspectId } = req.params;
      const { history, newMessage } = req.body;

      // 게스트 모드 예외 처리
      if (isGuest || !saveId) {
        let updatedHistory = Array.isArray(history) ? history : [];
        if (newMessage) updatedHistory.push(newMessage);
        console.log(`👤 [게스트 대화 내역 저장] DB 저장 생략 | 용의자: ${suspectId}`);
        return res.json({ success: true, isGuest: true, message: '게스트 모드: 대화 내역 임시 저장', history: updatedHistory });
      }

      console.log(`💬 [대화 저장 요청] Save ID: ${saveId} | 용의자: ${suspectId}`);

      // 기존 대화 히스토리가 있으면 가져온 뒤 새 메시지 append, 또는 클라이언트가 보낸 전체 history 적용
      let updatedHistory = history;

      if (!updatedHistory && newMessage) {
        const [rows] = await pool.query(
          'SELECT history FROM interrogation_state WHERE save_id = ? AND suspect_id = ?',
          [saveId, suspectId]
        );
        let currentHistory = [];
        if (rows.length > 0 && rows[0].history) {
          currentHistory = typeof rows[0].history === 'string' ? JSON.parse(rows[0].history) : rows[0].history;
        }
        currentHistory.push(newMessage);
        updatedHistory = currentHistory;
      }

      const sql = `
        INSERT INTO interrogation_state (save_id, suspect_id, history, used_item_ids, leaked_secrets)
        VALUES (?, ?, ?, '[]', '[]')
        ON DUPLICATE KEY UPDATE
          history = VALUES(history),
          updated_at = NOW();
      `;

      await pool.query(sql, [
        saveId,
        suspectId,
        JSON.stringify(updatedHistory || [])
      ]);

      console.log(`✅ [대화 저장 완료] Save ID: ${saveId} | 용의자: ${suspectId}`);
      res.json({ success: true, message: '대화 내역이 성공적으로 저장되었습니다.', history: updatedHistory });
    } catch (error) {
      console.error('[Save Dialogue Error]', error);
      next(error);
    }
  });

  // [4] 대화 내역 조회 API (GET /api/interrogation/:suspectId/dialogue)
  router.get('/:suspectId/dialogue', authenticateToken, async (req, res, next) => {
    try {
      const { saveId, isGuest } = req.user;
      const { suspectId } = req.params;

      // 게스트 모드 예외 처리
      if (isGuest || !saveId) {
        console.log(`👤 [게스트 대화 내역 조회] DB 조회 생략 | 용의자: ${suspectId}`);
        return res.json({ success: true, isGuest: true, history: [] });
      }

      const [rows] = await pool.query(
        'SELECT history FROM interrogation_state WHERE save_id = ? AND suspect_id = ?',
        [saveId, suspectId]
      );

      if (rows.length === 0 || !rows[0].history) {
        return res.json({ success: true, history: [] });
      }

      let history = rows[0].history;
      if (typeof history === 'string') {
        history = JSON.parse(history);
      }

      res.json({ success: true, history: history });
    } catch (error) {
      console.error('[Get Dialogue Error]', error);
      next(error);
    }
  });

  return router;
}