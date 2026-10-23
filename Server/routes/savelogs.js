import express from 'express';
import authenticateToken from '../middleware/authMiddleware.js';

export default function createSaveLogsRouter(pool) {
  const router = express.Router();

  // [1] 현재 세션 인벤토리 조회 API (GET /api/savelogs/inventory)
  router.get('/inventory', authenticateToken, async (req, res, next) => {
    try {
      const { saveId, isGuest } = req.user;
      
      // 게스트 모드 예외 처리
      if (isGuest || !saveId) {
        console.log(`👤 [게스트 인벤토리 조회] DB 조회 생략`);
        return res.json({ success: true, isGuest: true, inventory: [] });
      }

      console.log(`🔍 [인벤토리 조회 요청] Save ID: ${saveId}`);

      const [rows] = await pool.query(
        'SELECT inventory_items FROM savelogs WHERE save_id = ?',
        [saveId]
      );

      if (rows.length === 0) {
        return res.status(404).json({ success: false, message: '세션 정보를 찾을 수 없습니다.' });
      }

      // JSON 파싱 처리 (DB 상에 문자열 또는 JSON 객체로 저장된 경우 고려)
      let inventory = rows[0].inventory_items;
      if (typeof inventory === 'string') {
        try {
          inventory = JSON.parse(inventory || '[]');
        } catch {
          inventory = [];
        }
      }

      res.json({ success: true, inventory: inventory || [] });
    } catch (error) {
      console.error('[Get Inventory Error]', error);
      next(error);
    }
  });

  // [1-1] 세션 정보 확인 API (GET /api/savelogs/session-check)
  router.get('/session-check', authenticateToken, async (req, res, next) => {
    try {
      const { userId, username, saveId, isGuest } = req.user;

      // 게스트 모드 예외 처리
      if (isGuest || !saveId) {
        console.log(`👤 [게스트 세션 체크] DB 조회 생략`);
        return res.json({
          success: true,
          isGuest: true,
          session: {
            userId,
            username,
            saveId: null,
            dbRecord: null
          }
        });
      }

      console.log(`🔍 [세션 체크 요청] User: ${username} (ID: ${userId}) | Save ID: ${saveId}`);

      const [rows] = await pool.query(
        'SELECT save_id, user_id, current_room_id, updated_at FROM savelogs WHERE save_id = ?',
        [saveId]
      );

      res.json({
        success: true,
        session: {
          userId,
          username,
          saveId,
          dbRecord: rows[0] || null
        }
      });
    } catch (error) {
      console.error('[Session Check Error]', error);
      next(error);
    }
  });

  // [2] 현재 세션 인벤토리 아이템 업데이트 API (POST /api/savelogs/inventory)
  // Request Body 예시: { "inventory_items": ["item_key_01", "item_letter_02"] } 또는 객체 배열 형태
  router.post('/inventory', authenticateToken, async (req, res, next) => {
    try {
      const { saveId, isGuest } = req.user;
      const { inventory_items } = req.body;

      if (!inventory_items || !Array.isArray(inventory_items)) {
        return res.status(400).json({ 
          success: false, 
          message: '올바른 inventory_items 배열 데이터를 전달해주세요.' 
        });
      }

      // 게스트 모드 예외 처리
      if (isGuest || !saveId) {
        console.log(`👤 [게스트 인벤토리 업데이트] 메모리 유지 (DB 저장 생략) | 아이템 목록:`, inventory_items);
        return res.json({ 
          success: true, 
          isGuest: true,
          message: '게스트 모드: 인벤토리가 임시 반영되었습니다.',
          inventory: inventory_items
        });
      }

      console.log(`📦 [인벤토리 업데이트 요청] Save ID: ${saveId} | 아이템 목록:`, inventory_items);

      const sql = `
        UPDATE savelogs 
        SET inventory_items = ?, updated_at = NOW() 
        WHERE save_id = ?
      `;

      await pool.query(sql, [JSON.stringify(inventory_items), saveId]);

      console.log(`✅ [인벤토리 업데이트 완료] Save ID: ${saveId}`);

      res.json({ 
        success: true, 
        message: '인벤토리 데이터가 성공적으로 저장되었습니다.',
        inventory: inventory_items
      });
    } catch (error) {
      console.error('[Update Inventory Error]', error);
      next(error);
    }
  });

  /**
 * 현장 방 이동 및 조사 완료 상태 업데이트 (PATCH /api/savelogs/field-state)
 * Request Body: { "current_room_id": "room_keep", "visited_rooms": ["room_keep", "room_press"] }
 */
router.patch('/field-state', authenticateToken, async (req, res, next) => {
  try {
    const saveId = req.user.saveId;
    const { current_room_id, visited_rooms } = req.body;

    if (!saveId) {
      return res.status(400).json({ success: false, message: '유효한 세션(saveId)이 없습니다.' });
    }

    // 조사 완료된 방 목록을 JSON 형태로 변환
    const visitedJson = JSON.stringify(visited_rooms || []);

    const sql = `
      UPDATE savelogs 
      SET current_room_id = ?, visited_rooms = ?, updated_at = NOW() 
      WHERE save_id = ?
    `;

    await pool.query(sql, [current_room_id, visitedJson, saveId]);

    return res.json({
      success: true,
      message: '현장 조사 위치 및 방문 상태가 저장되었습니다.',
      save_id: saveId,
      current_room_id,
      visited_rooms
    });
  } catch (error) {
    console.error('❌ [Field State Update Error]', error);
    next(error);
  }
});

  return router;
}
