import { test } from "node:test";
import assert from "node:assert/strict";
import bcrypt from "bcryptjs";
import { startServer } from "./helpers.js";

// 유저 A, B 및 savelogs, interrogation_state 테이블을 모방하는 가짜 DB 풀
function createMultiUserPool() {
    const queries = [];
    let saveIdCounter = 1;

    // 테이블 메모리 저장소
    const users = [
        {
            user_id: "usr_user_a",
            username: "userA",
            password_hash: bcrypt.hashSync("passwordA123!", 10),
            nickname: "탐정A",
            real_name: "홍길동",
            phone_number: "010-1111-1111"
        },
        {
            user_id: "usr_user_b",
            username: "userB",
            password_hash: bcrypt.hashSync("passwordB123!", 10),
            nickname: "탐정B",
            real_name: "이순신",
            phone_number: "010-2222-2222"
        }
    ];

    const savelogs = [];
    const interrogationState = [];

    return {
        queries,
        savelogs,
        interrogationState,
        async query(sql, params = []) {
            queries.push({ sql, params });

            // 1. 유저 조회
            if (/SELECT \* FROM users WHERE username = \?/i.test(sql)) {
                const found = users.filter(u => u.username === params[0]);
                return [found];
            }

            // 2. 로그인 시간 업데이트
            if (/UPDATE users SET last_login_at/i.test(sql)) {
                return [{ affectedRows: 1 }];
            }

            // 3. savelogs 조회 (최신순 1개)
            if (/SELECT save_id FROM savelogs WHERE user_id = \?/i.test(sql)) {
                const filtered = savelogs.filter(s => s.user_id === params[0]);
                filtered.sort((a, b) => b.save_id - a.save_id);
                return [filtered.slice(0, 1)];
            }

            // 4. savelogs 신규 세션 INSERT
            if (/INSERT INTO savelogs/i.test(sql)) {
                const newId = saveIdCounter++;
                const newRow = {
                    save_id: newId,
                    user_id: params[0],
                    current_room_id: params[1],
                    inventory_items: params[2],
                    updated_at: new Date()
                };
                savelogs.push(newRow);
                return [{ insertId: newId, affectedRows: 1 }];
            }

            // 5. savelogs 인벤토리 조회
            if (/SELECT inventory_items FROM savelogs WHERE save_id = \?/i.test(sql)) {
                const found = savelogs.filter(s => s.save_id === Number(params[0]));
                return [found];
            }

            // 6. savelogs 세션 체크
            if (/SELECT save_id, user_id, current_room_id, updated_at FROM savelogs WHERE save_id = \?/i.test(sql)) {
                const found = savelogs.filter(s => s.save_id === Number(params[0]));
                return [found];
            }

            // 7. savelogs 인벤토리 업데이트
            if (/UPDATE\s+savelogs/i.test(sql) && /SET\s+inventory_items/i.test(sql)) {
                const saveId = Number(params[1]);
                const row = savelogs.find(s => s.save_id === saveId);
                if (row) {
                    row.inventory_items = params[0];
                    row.updated_at = new Date();
                    return [{ affectedRows: 1 }];
                }
                return [{ affectedRows: 0 }];
            }

            // 8. interrogation_state 조회
            if (/SELECT \* FROM interrogation_state WHERE save_id = \? AND suspect_id = \?/i.test(sql)) {
                const saveId = Number(params[0]);
                const suspectId = params[1];
                const found = interrogationState.filter(s => s.save_id === saveId && s.suspect_id === suspectId);
                return [found];
            }

            // 9. interrogation_state dialogue 히스토리 조회
            if (/SELECT history FROM interrogation_state WHERE save_id = \? AND suspect_id = \?/i.test(sql)) {
                const saveId = Number(params[0]);
                const suspectId = params[1];
                const found = interrogationState.filter(s => s.save_id === saveId && s.suspect_id === suspectId);
                return [found];
            }

            // 10. interrogation_state 업데이트 / 추가 (ON DUPLICATE KEY UPDATE)
            if (/INSERT INTO interrogation_state/i.test(sql)) {
                const saveId = Number(params[0]);
                const suspectId = params[1];
                let row = interrogationState.find(s => s.save_id === saveId && s.suspect_id === suspectId);
                if (!row) {
                    row = { save_id: saveId, suspect_id: suspectId };
                    interrogationState.push(row);
                }
                if (params.length === 7) {
                    row.tension = params[2];
                    row.questions_left = params[3];
                    row.used_item_ids = params[4];
                    row.leaked_secrets = params[5];
                    row.history = params[6];
                } else if (params.length === 3) {
                    row.history = params[2];
                }
                return [{ affectedRows: 1 }];
            }

            return [[]];
        }
    };
}

test("유저 A와 유저 B 로그인 및 세션(save_id) 완전 격리 통합 검증", async () => {
    const pool = createMultiUserPool();
    const s = await startServer({ pool });

    try {
        // [검증 1] 유저 A 로그인
        const loginResA = await s.call("POST", "/api/auth/login", {
            username: "userA",
            password: "passwordA123!"
        });
        assert.equal(loginResA.status, 200);
        assert.equal(loginResA.body.success, true);
        const saveIdA = loginResA.body.save_id;
        const tokenA = loginResA.body.token;
        assert.ok(saveIdA, "유저 A의 save_id가 발급되어야 함");
        assert.ok(tokenA, "유저 A의 JWT가 발급되어야 함");

        // [검증 2] 유저 B 로그인
        const loginResB = await s.call("POST", "/api/auth/login", {
            username: "userB",
            password: "passwordB123!"
        });
        assert.equal(loginResB.status, 200);
        assert.equal(loginResB.body.success, true);
        const saveIdB = loginResB.body.save_id;
        const tokenB = loginResB.body.token;
        assert.ok(saveIdB, "유저 B의 save_id가 발급되어야 함");
        assert.ok(tokenB, "유저 B의 JWT가 발급되어야 함");

        // 유저 A와 유저 B의 save_id가 서로 달라야 함
        assert.notEqual(saveIdA, saveIdB, "유저 A와 유저 B의 save_id는 서로 달라야 함");

        const authHeaderA = { "Authorization": `Bearer ${tokenA}`, "Content-Type": "application/json" };
        const authHeaderB = { "Authorization": `Bearer ${tokenB}`, "Content-Type": "application/json" };

        // [검증 3] 인벤토리 독립성 테스트 (/api/savelogs/inventory)
        // 유저 A 인벤토리 업데이트: ['itemA_key', 'itemA_note']
        const putInvA = await fetch(s.base + "/api/savelogs/inventory", {
            method: "POST",
            headers: authHeaderA,
            body: JSON.stringify({ inventory_items: ["itemA_key", "itemA_note"] })
        });
        assert.equal(putInvA.status, 200);

        // 유저 B 인벤토리 업데이트: ['itemB_gun']
        const putInvB = await fetch(s.base + "/api/savelogs/inventory", {
            method: "POST",
            headers: authHeaderB,
            body: JSON.stringify({ inventory_items: ["itemB_gun"] })
        });
        assert.equal(putInvB.status, 200);

        // 유저 A 인벤토리 조회 -> ['itemA_key', 'itemA_note'] 만 있어야 함
        const getInvA = await (await fetch(s.base + "/api/savelogs/inventory", { headers: authHeaderA })).json();
        assert.deepEqual(getInvA.inventory, ["itemA_key", "itemA_note"]);

        // 유저 B 인벤토리 조회 -> ['itemB_gun'] 만 있어야 함
        const getInvB = await (await fetch(s.base + "/api/savelogs/inventory", { headers: authHeaderB })).json();
        assert.deepEqual(getInvB.inventory, ["itemB_gun"]);

        // [검증 4] 심문 상태 독립성 테스트 (/api/interrogation/:suspectId)
        // 유저 A가 용의자 'seo'의 긴장도를 45로 저장
        const putIntA = await fetch(s.base + "/api/interrogation/seo/update", {
            method: "POST",
            headers: authHeaderA,
            body: JSON.stringify({
                tension: 45,
                questions_left: 5,
                used_item_ids: ["itemA_key"],
                leaked_secrets: [0],
                history: [{ role: "player", text: "A의 질문" }]
            })
        });
        assert.equal(putIntA.status, 200);

        // 유저 B가 용의자 'seo'의 긴장도를 85로 저장
        const putIntB = await fetch(s.base + "/api/interrogation/seo/update", {
            method: "POST",
            headers: authHeaderB,
            body: JSON.stringify({
                tension: 85,
                questions_left: 2,
                used_item_ids: ["itemB_gun"],
                leaked_secrets: [0, 1],
                history: [{ role: "player", text: "B의 질문" }]
            })
        });
        assert.equal(putIntB.status, 200);

        // 유저 A가 'seo' 조회 -> tension: 45, used_item_ids: ["itemA_key"]
        const getIntA = await (await fetch(s.base + "/api/interrogation/seo", { headers: authHeaderA })).json();
        assert.equal(getIntA.data.save_id, saveIdA);
        assert.equal(getIntA.data.tension, 45);
        assert.deepEqual(JSON.parse(getIntA.data.used_item_ids), ["itemA_key"]);

        // 유저 B가 'seo' 조회 -> tension: 85, used_item_ids: ["itemB_gun"]
        const getIntB = await (await fetch(s.base + "/api/interrogation/seo", { headers: authHeaderB })).json();
        assert.equal(getIntB.data.save_id, saveIdB);
        assert.equal(getIntB.data.tension, 85);
        assert.deepEqual(JSON.parse(getIntB.data.used_item_ids), ["itemB_gun"]);

        // [검증 5] 대화 기록(dialogue) 독립성 테스트
        const putDlgA = await fetch(s.base + "/api/interrogation/seo/dialogue", {
            method: "POST",
            headers: authHeaderA,
            body: JSON.stringify({ newMessage: { role: "player", text: "A의 단독 질문" } })
        });
        assert.equal(putDlgA.status, 200);

        const putDlgB = await fetch(s.base + "/api/interrogation/seo/dialogue", {
            method: "POST",
            headers: authHeaderB,
            body: JSON.stringify({ newMessage: { role: "player", text: "B의 단독 질문" } })
        });
        assert.equal(putDlgB.status, 200);

        const getDlgA = await (await fetch(s.base + "/api/interrogation/seo/dialogue", { headers: authHeaderA })).json();
        const getDlgB = await (await fetch(s.base + "/api/interrogation/seo/dialogue", { headers: authHeaderB })).json();

        assert.equal(getDlgA.history.some(h => h.text === "A의 단독 질문"), true);
        assert.equal(getDlgA.history.some(h => h.text === "B의 단독 질문"), false);

        assert.equal(getDlgB.history.some(h => h.text === "B의 단독 질문"), true);
        assert.equal(getDlgB.history.some(h => h.text === "A의 단독 질문"), false);

    } finally {
        await s.close();
    }
});
