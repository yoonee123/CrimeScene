import { test } from "node:test";
import assert from "node:assert/strict";
import { startServer } from "./helpers.js";

test("게스트 모드: guest-login 및 savelogs/interrogation 게스트 예외 처리 검증", async () => {
    // 게스트 모드 테스트에서는 DB 쿼리가 발생하지 않으므로 빈 쿼리 풀 사용
    const pool = {
        queries: [],
        async query(sql, params) {
            this.queries.push({ sql, params });
            return [[]];
        }
    };
    const s = await startServer({ pool });

    try {
        // 1. 게스트 로그인 요청 (POST /api/auth/guest-login)
        const loginRes = await s.call("POST", "/api/auth/guest-login", {});
        assert.equal(loginRes.status, 200);
        assert.equal(loginRes.body.success, true);
        assert.equal(loginRes.body.isGuest, true);
        assert.equal(loginRes.body.save_id, null);
        
        const token = loginRes.body.token;
        assert.ok(token, "게스트 JWT 토큰이 발급되어야 함");

        const authHeader = { "Authorization": `Bearer ${token}`, "Content-Type": "application/json" };

        // 2. 인벤토리 조회 (/api/savelogs/inventory) -> DB 쿼리 없이 성공 및 빈 배열 반환
        const invGetRes = await fetch(s.base + "/api/savelogs/inventory", { headers: authHeader });
        const invGetBody = await invGetRes.json();
        assert.equal(invGetRes.status, 200);
        assert.equal(invGetBody.success, true);
        assert.equal(invGetBody.isGuest, true);
        assert.deepEqual(invGetBody.inventory, []);

        // 3. 인벤토리 업데이트 (/api/savelogs/inventory) -> DB 쿼리 없이 임시 반영 성공
        const invPostRes = await fetch(s.base + "/api/savelogs/inventory", {
            method: "POST",
            headers: authHeader,
            body: JSON.stringify({ inventory_items: ["guest_item_1"] })
        });
        const invPostBody = await invPostRes.json();
        assert.equal(invPostRes.status, 200);
        assert.equal(invPostBody.success, true);
        assert.equal(invPostBody.isGuest, true);
        assert.deepEqual(invPostBody.inventory, ["guest_item_1"]);

        // 4. 세션 체크 (/api/savelogs/session-check) -> DB 조회 없이 게스트 세션 정보 반환
        const sessionCheckRes = await fetch(s.base + "/api/savelogs/session-check", { headers: authHeader });
        const sessionCheckBody = await sessionCheckRes.json();
        assert.equal(sessionCheckRes.status, 200);
        assert.equal(sessionCheckBody.success, true);
        assert.equal(sessionCheckBody.session.saveId, null);
        assert.equal(sessionCheckBody.session.dbRecord, null);

        // 5. 심문 상태 조회 (/api/interrogation/:suspectId) -> DB 조회 없이 data: null 반환
        const intGetRes = await fetch(s.base + "/api/interrogation/seo", { headers: authHeader });
        const intGetBody = await intGetRes.json();
        assert.equal(intGetRes.status, 200);
        assert.equal(intGetBody.success, true);
        assert.equal(intGetBody.isGuest, true);
        assert.equal(intGetBody.data, null);

        // 6. 심문 상태 갱신 (/api/interrogation/:suspectId/update) -> DB 쿼리 없이 임시 저장 성공
        const intPostRes = await fetch(s.base + "/api/interrogation/seo/update", {
            method: "POST",
            headers: authHeader,
            body: JSON.stringify({ tension: 50, questions_left: 7 })
        });
        const intPostBody = await intPostRes.json();
        assert.equal(intPostRes.status, 200);
        assert.equal(intPostBody.success, true);
        assert.equal(intPostBody.isGuest, true);

        // 7. 대화 내역 추가 및 조회 (/api/interrogation/:suspectId/dialogue) -> 메모리 상 임시 히스토리 유지
        const dlgPostRes = await fetch(s.base + "/api/interrogation/seo/dialogue", {
            method: "POST",
            headers: authHeader,
            body: JSON.stringify({ newMessage: { role: "player", text: "게스트의 질문" } })
        });
        const dlgPostBody = await dlgPostRes.json();
        assert.equal(dlgPostRes.status, 200);
        assert.equal(dlgPostBody.success, true);
        assert.equal(dlgPostBody.isGuest, true);
        assert.equal(dlgPostBody.history.length, 1);
        assert.equal(dlgPostBody.history[0].text, "게스트의 질문");

        const dlgGetRes = await fetch(s.base + "/api/interrogation/seo/dialogue", { headers: authHeader });
        const dlgGetBody = await dlgGetRes.json();
        assert.equal(dlgGetRes.status, 200);
        assert.deepEqual(dlgGetBody.history, []); // 각 요청별 상태 유지 검증 (GET은 독립 실행)

        // **검증 핵심**: 게스트 모드 요청 동안 DB 쿼리가 단 한 번도 실행되지 않았어야 함
        assert.equal(pool.queries.length, 0, "게스트 모드에서는 DB 쿼리가 전혀 호출되지 않아야 함");

    } finally {
        await s.close();
    }
});
