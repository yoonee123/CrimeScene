// UNITY-220: 로그인·회원가입·비밀번호 재설정 요청을 처리할 때 콘솔 출력에 비밀번호가 남지 않는지 확인한다.
// (Docs/Specs/Auth_Log_Masking.md 3장) auth.js 는 console 을 직접 쓰므로 console 메서드와 stdout/stderr 를 함께 가로챈다.
import { test } from "node:test";
import assert from "node:assert/strict";
import { createApp } from "../index.js";
import { createStateStore } from "../lib/state.js";

const silent = { log() {}, warn() {}, error() {} };

// 테스트용 가짜 비밀번호. 실제 비밀 값이 아니다.
const FAKE_PW = "SECRET_PW_9x!";
const FAKE_NEW_PW = "NEW_SECRET_PW_7q!";

// 가짜 DB 풀: users 조회는 항상 빈 결과(존재하지 않는 유저 경로), INSERT/UPDATE 는 성공 흉내.
function fakePool() {
    const queries = [];
    return {
        queries,
        async query(sql, params) {
            queries.push({ sql, params });
            if (/^\s*(INSERT|UPDATE)/i.test(sql)) return [{ affectedRows: 1 }];
            return [[]];
        }
    };
}

async function startServer() {
    const store = createStateStore({ filePath: null });
    const app = createApp({ store, generate: async () => ({ text: "{}", isRetried: false }), pool: fakePool(), logger: silent, env: {} });
    const server = await new Promise(resolve => {
        const s = app.listen(0, () => resolve(s));
    });
    const base = `http://127.0.0.1:${server.address().port}`;
    const call = async (path, body) => {
        const res = await fetch(base + path, {
            method: "POST",
            headers: { "content-type": "application/json" },
            body: JSON.stringify(body)
        });
        return { status: res.status, body: await res.json() };
    };
    const close = () => new Promise(resolve => server.close(resolve));
    return { call, close };
}

// 콘솔 출력을 전부 모은다: console.log/error/warn/info/debug/time/timeEnd + process.stdout/stderr.write
async function captureOutput(fn) {
    const lines = [];
    const record = (...args) => {
        lines.push(args.map(a => (typeof a === "string" ? a : (() => { try { return JSON.stringify(a); } catch { return String(a); } })())).join(" "));
    };
    const consoleMethods = ["log", "error", "warn", "info", "debug", "time", "timeEnd", "timeLog", "dir", "table", "trace"];
    const saved = {};
    for (const m of consoleMethods) {
        saved[m] = console[m];
        console[m] = record;
    }
    const savedOut = process.stdout.write;
    const savedErr = process.stderr.write;
    process.stdout.write = (chunk, ...rest) => { record(String(chunk)); return savedOut.call(process.stdout, chunk, ...rest); };
    process.stderr.write = (chunk, ...rest) => { record(String(chunk)); return savedErr.call(process.stderr, chunk, ...rest); };
    try {
        const result = await fn();
        return { result, output: lines.join("\n"), lines };
    } finally {
        for (const m of consoleMethods) console[m] = saved[m];
        process.stdout.write = savedOut;
        process.stderr.write = savedErr;
    }
}

test("auth 로그 마스킹: login·register·reset-password 요청의 콘솔 출력에 비밀번호가 없다", async () => {
    const s = await startServer();
    try {
        // 1) 로그인 — fakePool 이 users 조회에 빈 결과 → "존재하지 않는 유저" 경로
        const login = await captureOutput(() => s.call("/api/auth/login", { username: "probe", password: FAKE_PW }));
        assert.equal(login.result.status, 401, "빈 users 조회는 존재하지 않는 유저 응답이어야 한다");
        assert.equal(login.result.body.success, false);
        assert.ok(login.lines.length > 0, "로그인 핸들러는 요청 시작 로그를 남긴다 (가로채기가 동작하는지 확인)");
        assert.ok(!login.output.includes(FAKE_PW), `로그인 로그에 비밀번호가 있다:\n${login.output}`);
        assert.ok(!login.output.includes("Login Request Received"), "req.body 를 통째로 찍던 줄이 남아 있다");

        // 2) 회원가입 — 중복 조회 빈 결과 → 해싱·INSERT 성공 경로
        const register = await captureOutput(() => s.call("/api/auth/register", {
            username: "probe", password: FAKE_PW, nickname: "탐정", real_name: "홍길동", phone_number: "010-0000-0000"
        }));
        assert.equal(register.result.status, 201);
        assert.ok(register.lines.length > 0, "회원가입 핸들러는 요청 시작 로그를 남긴다");
        assert.ok(!register.output.includes(FAKE_PW), `회원가입 로그에 비밀번호가 있다:\n${register.output}`);

        // 3) 비밀번호 재설정 — users 조회 빈 결과 → 정보 불일치 경로
        const reset = await captureOutput(() => s.call("/api/auth/reset-password", {
            username: "probe", real_name: "홍길동", phone_number: "010-0000-0000", new_password: FAKE_NEW_PW
        }));
        assert.equal(reset.result.status, 404);
        assert.ok(!reset.output.includes(FAKE_NEW_PW), `재설정 로그에 새 비밀번호가 있다:\n${reset.output}`);
        assert.ok(!reset.output.includes(FAKE_PW));

        // 4) 응답 본문에도 비밀번호가 없다
        for (const r of [login, register, reset]) {
            assert.ok(!JSON.stringify(r.result.body).includes(FAKE_PW));
            assert.ok(!JSON.stringify(r.result.body).includes(FAKE_NEW_PW));
        }
    } finally {
        await s.close();
    }
});

test("auth 로그 마스킹: 필수 값 누락 경로에서도 본문을 찍지 않는다", async () => {
    const s = await startServer();
    try {
        const login = await captureOutput(() => s.call("/api/auth/login", { password: FAKE_PW }));
        assert.equal(login.result.status, 400);
        assert.ok(!login.output.includes(FAKE_PW), `로그인(누락) 로그에 비밀번호가 있다:\n${login.output}`);

        const register = await captureOutput(() => s.call("/api/auth/register", { password: FAKE_PW }));
        assert.equal(register.result.status, 400);
        assert.ok(!register.output.includes(FAKE_PW), `회원가입(누락) 로그에 비밀번호가 있다:\n${register.output}`);

        const reset = await captureOutput(() => s.call("/api/auth/reset-password", { new_password: FAKE_NEW_PW }));
        assert.equal(reset.result.status, 400);
        assert.ok(!reset.output.includes(FAKE_NEW_PW), `재설정(누락) 로그에 비밀번호가 있다:\n${reset.output}`);
    } finally {
        await s.close();
    }
});
