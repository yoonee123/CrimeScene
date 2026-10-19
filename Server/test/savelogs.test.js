import { test } from "node:test";
import assert from "node:assert/strict";
import jwt from 'jsonwebtoken';
import { startServer, silent } from "./helpers.js";

const JWT_SECRET = process.env.JWT_SECRET || 'your_jwt_secret_key';

// 가짜 DB 풀: savelogs 테이블 시뮬레이션
function fakeSaveLogsPool(initialInventory = []) {
    const queries = [];
    let inventory = initialInventory;
    return {
        queries,
        async query(sql, params) {
            queries.push({ sql, params });
            if (/SELECT inventory_items FROM savelogs/i.test(sql)) {
                return [[{ inventory_items: JSON.stringify(inventory) }]];
            }
            if (/UPDATE savelogs/i.test(sql) && /SET inventory_items = \?/i.test(sql)) {
                inventory = JSON.parse(params[0]);
                return [{ affectedRows: 1 }];
            }
            return [[]];
        }
    };
}

test("savelogs inventory API: 인증 토큰 없이 요청하면 401", async () => {
    const s = await startServer();
    try {
        const getRes = await s.call("GET", "/api/savelogs/inventory");
        assert.equal(getRes.status, 401);
        
        const postRes = await s.call("POST", "/api/savelogs/inventory", { inventory_items: [] });
        assert.equal(postRes.status, 401);
    } finally {
        await s.close();
    }
});

test("savelogs inventory API: 조회 및 업데이트 (정상 경로)", async () => {
    const pool = fakeSaveLogsPool(["item1", "item2"]);
    const s = await startServer({ pool });
    
    // 유효한 토큰 생성 (saveId 포함)
    const token = jwt.sign({ userId: 'user1', username: 'testuser', saveId: 100 }, JWT_SECRET);
    const headers = { "Authorization": `Bearer ${token}`, "Content-Type": "application/json" };

    const callWithAuth = async (method, path, body) => {
        const res = await fetch(s.base + path, {
            method,
            headers,
            body: body ? JSON.stringify(body) : undefined
        });
        return { status: res.status, body: await res.json() };
    };

    try {
        // 1. 조회 테스트
        const getRes = await callWithAuth("GET", "/api/savelogs/inventory");
        assert.equal(getRes.status, 200);
        assert.equal(getRes.body.success, true);
        assert.deepEqual(getRes.body.inventory, ["item1", "item2"]);
        assert.equal(pool.queries[0].params[0], 100);

        // 2. 업데이트 테스트
        const newInventory = ["item1", "item2", "item3"];
        const postRes = await callWithAuth("POST", "/api/savelogs/inventory", { inventory_items: newInventory });
        assert.equal(postRes.status, 200);
        assert.equal(postRes.body.success, true);
        assert.deepEqual(postRes.body.inventory, newInventory);

        // 3. 다시 조회해서 반영 확인
        const getRes2 = await callWithAuth("GET", "/api/savelogs/inventory");
        assert.deepEqual(getRes2.body.inventory, newInventory);
    } finally {
        await s.close();
    }
});

test("savelogs inventory API: 잘못된 데이터 업데이트 시 400", async () => {
    const s = await startServer();
    const token = jwt.sign({ userId: 'user1', username: 'testuser', saveId: 100 }, JWT_SECRET);
    
    const callWithAuth = async (method, path, body) => {
        const res = await fetch(s.base + path, {
            method,
            headers: { "Authorization": `Bearer ${token}`, "Content-Type": "application/json" },
            body: body ? JSON.stringify(body) : undefined
        });
        return { status: res.status, body: await res.json() };
    };

    try {
        const postRes = await callWithAuth("POST", "/api/savelogs/inventory", { inventory_items: "not an array" });
        assert.equal(postRes.status, 400);
        assert.equal(postRes.body.success, false);
    } finally {
        await s.close();
    }
});

test("savelogs session-check API: 세션 정보 및 DB 레코드 반환 확인", async () => {
    const dbRecord = { save_id: 100, user_id: 'user1', current_room_id: '1', updated_at: new Date().toISOString() };
    const pool = {
        queries: [],
        async query(sql, params) {
            this.queries.push({ sql, params });
            if (/SELECT.*FROM savelogs WHERE save_id = \?/i.test(sql)) {
                return [[dbRecord]];
            }
            return [[]];
        }
    };
    const s = await startServer({ pool });
    const token = jwt.sign({ userId: 'user1', username: 'testuser', saveId: 100 }, JWT_SECRET);

    try {
        const res = await fetch(s.base + "/api/savelogs/session-check", {
            headers: { "Authorization": `Bearer ${token}` }
        });
        const body = await res.json();

        assert.equal(res.status, 200);
        assert.equal(body.success, true);
        assert.equal(body.session.userId, 'user1');
        assert.equal(body.session.saveId, 100);
        assert.deepEqual(body.session.dbRecord, dbRecord);
    } finally {
        await s.close();
    }
});
