import express from 'express';
import authenticateToken from '../middleware/authMiddleware.js';

const router = express.Router();

export default function createInterrogationRouter(pool) {
  // [1] 심문 상태 조회 API (GET /api/interrogation/:suspectId)
  router.get('/:suspectId', authenticateToken, async (req, res, next) => {
    try {
      // authenticateToken 미들웨어를 거쳐 extraction된 saveId 사용
      const saveId = req.user.saveId; 
      const { suspectId } = req.params;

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
      const saveId = req.user.saveId;
      const { suspectId } = req.params;
      const { tension, questions_left, used_item_ids, leaked_secrets, history } = req.body;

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

  return router;
}