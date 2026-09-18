// 5-A: 상태 저장/복원, 원자적 쓰기, 초기화
import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs/promises";
import path from "node:path";
import os from "node:os";
import { createStateStore, createInitialSuspectState } from "../lib/state.js";
import { SUSPECTS } from "../data/suspects.js";
import { EVIDENCE_PER_SESSION, QUESTIONS_PER_ROUND, EVIDENCE_PER_ROUND } from "../lib/tension.js";

async function tmpFile(name = "state.json") {
    const dir = await fs.mkdtemp(path.join(os.tmpdir(), "crimescene-state-"));
    return path.join(dir, name);
}

test("파일 없음 -> 캐릭터별 시작 긴장도로 초기화하고 파일 생성", async () => {
    const file = await tmpFile();
    const store = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await store.load();
    for (const id of Object.keys(SUSPECTS)) {
        const s = store.get(id);
        assert.equal(s.tension, SUSPECTS[id].startTension);
        assert.equal(s.sessions_used, 0);
        assert.equal(s.session_active, true);
        assert.equal(s.questions_left, QUESTIONS_PER_ROUND);
        assert.equal(s.evidence_left, EVIDENCE_PER_ROUND);
        assert.deepEqual(s.used_item_ids, []);
        assert.deepEqual(s.leaked_secrets, []);
        assert.deepEqual(s.history, []);
    }
    const written = JSON.parse(await fs.readFile(file, "utf8"));
    assert.equal(written.version, 3);
    assert.equal(written.round, 1);
    assert.equal(written.phase, "interrogating");
    assert.equal(written.locked_suspect_id, null);
    assert.equal(written.suspects.swan.tension, 25);
});

test("update 후 새 저장소로 복원하면 같은 상태", async () => {
    const file = await tmpFile();
    const a = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await a.load();
    await a.update("director", s => {
        s.tension = 42;
        s.sessions_used = 1;
        s.session_active = true;
        s.questions_left = 5;
        s.session_start_tension = 15;
        s.evidence_left = 1;
        s.used_item_ids.push("loan_contract");
        s.leaked_secrets.push(0);
        s.history.push({ role: "player", text: "질문", tension_after: 15, leaked: false });
    });
    await a.setAccusation({ done: true, suspect_id: "swan", isKiller: false, at: "t" });

    const b = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await b.load();
    assert.deepEqual(b.get("director"), a.get("director"));
    assert.equal(b.get("director").tension, 42);
    assert.deepEqual(b.get("director").used_item_ids, ["loan_contract"]);
    assert.deepEqual(b.getAccusation(), { done: true, suspect_id: "swan", isKiller: false, at: "t" });
    // 임시 파일이 남지 않는다
    const files = await fs.readdir(path.dirname(file));
    assert.deepEqual(files, [path.basename(file)]);
});

test("get 은 복제본을 돌려준다 (외부 변경이 상태에 반영되지 않음)", async () => {
    const store = createStateStore({ filePath: null });
    const s = store.get("swan");
    s.tension = 99;
    assert.equal(store.get("swan").tension, 25);
});

test("손상된 파일은 백업 후 초기화", async () => {
    const file = await tmpFile();
    await fs.writeFile(file, "{ not json", "utf8");
    const warns = [];
    const store = createStateStore({ filePath: file, logger: { log() {}, warn: m => warns.push(m) } });
    await store.load();
    assert.equal(store.get("beautiful").tension, 10);
    assert.equal(warns.length, 1);
    const files = await fs.readdir(path.dirname(file));
    assert.ok(files.some(f => f.includes(".corrupt-")));
    assert.ok(files.includes(path.basename(file)));
});

test("필드가 빠진 파일은 기본값으로 보완", async () => {
    const file = await tmpFile();
    await fs.writeFile(file, JSON.stringify({ suspects: { reporter: { tension: 70 } } }), "utf8");
    const store = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await store.load();
    const r = store.get("reporter");
    assert.equal(r.tension, 70);
    assert.equal(r.evidence_left, EVIDENCE_PER_ROUND);
    assert.deepEqual(r.history, []);
    assert.equal(store.get("swan").tension, 25);
});

// 라운드제 (Interrogation_Rounds.md 3-1): 게임 시작부터 1라운드가 열려 있으므로 새 상태는 증거 1·질문 8 로 채워져 있다.
test("새 상태의 evidence_left 는 1·questions_left 는 8, 라운드당 제출 횟수 상수는 1 (옛 이름은 별칭)", () => {
    assert.equal(EVIDENCE_PER_ROUND, 1);
    assert.equal(EVIDENCE_PER_SESSION, EVIDENCE_PER_ROUND);
    for (const id of Object.keys(SUSPECTS)) {
        assert.equal(createInitialSuspectState(SUSPECTS[id]).evidence_left, 1);
        assert.equal(createInitialSuspectState(SUSPECTS[id]).questions_left, 8);
    }
    const store = createStateStore({ filePath: null });
    assert.equal(store.get("swan").evidence_left, 1);
});

test("reset: 해당 용의자만 초기값, 지목 기록도 지움, 다른 용의자는 유지", async () => {
    const store = createStateStore({ filePath: null });
    await store.update("swan", s => { s.tension = 90; s.sessions_used = 2; });
    await store.update("director", s => { s.tension = 60; });
    await store.setAccusation({ done: true, suspect_id: "swan", isKiller: false, at: "t" });
    const after = await store.reset("swan");
    assert.deepEqual(after, createInitialSuspectState(SUSPECTS.swan));
    assert.equal(store.get("director").tension, 60);
    assert.equal(store.getAccusation().done, false);
});

test("알 수 없는 ID 는 예외", async () => {
    const store = createStateStore({ filePath: null });
    assert.throws(() => store.get("nobody"));
    await assert.rejects(() => store.update("nobody", () => {}));
});

test("저장 실패 시 메모리 상태 불변", async () => {
    const file = await tmpFile();
    const store = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await store.load();
    // 파일 경로를 디렉터리로 막아 rename 이 실패하게 만든다
    await fs.rm(file);
    await fs.mkdir(file);
    await assert.rejects(() => store.update("swan", s => { s.tension = 77; }));
    assert.equal(store.get("swan").tension, 25);
});

// S3 F2 회귀: 읽기-수정-저장-교체가 직렬화되어 동시 호출이 서로의 변경을 잃지 않는다
test("동시 update: 서로 다른 용의자 두 갱신이 모두 반영된다 (파일 저장소)", async () => {
    const file = await tmpFile();
    const store = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await store.load();
    await Promise.all([
        store.update("swan", s => { s.tension = 77; }),
        store.update("director", s => { s.tension = 66; })
    ]);
    assert.equal(store.get("swan").tension, 77);
    assert.equal(store.get("director").tension, 66);
    await store.flush();
    const written = JSON.parse(await fs.readFile(file, "utf8"));
    assert.equal(written.suspects.swan.tension, 77);
    assert.equal(written.suspects.director.tension, 66);
});

test("동시 update: 같은 용의자 questions_left -1 두 번이면 8 -> 6", async () => {
    const file = await tmpFile();
    const store = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await store.load();
    await store.update("swan", s => { s.questions_left = 8; });
    await Promise.all([
        store.update("swan", s => { s.questions_left -= 1; }),
        store.update("swan", s => { s.questions_left -= 1; })
    ]);
    assert.equal(store.get("swan").questions_left, 6);
    await store.flush();
    const written = JSON.parse(await fs.readFile(file, "utf8"));
    assert.equal(written.suspects.swan.questions_left, 6);
});

test("동시 update: 메모리 전용 저장소(filePath null)에서도 두 용의자 갱신이 모두 반영된다", async () => {
    const store = createStateStore({ filePath: null });
    await Promise.all([
        store.update("swan", s => { s.tension = 77; }),
        store.update("director", s => { s.tension = 66; })
    ]);
    assert.equal(store.get("swan").tension, 77);
    assert.equal(store.get("director").tension, 66);
});

// ==========================================
// 증거 획득 목록 (Docs/Specs/Evidence_Acquisition.md 3-1·3-3)
// ==========================================
test("acquired_item_ids: 초기값 빈 배열, 파일에도 빈 배열로 저장", async () => {
    const file = await tmpFile();
    const store = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await store.load();
    assert.deepEqual(store.getAcquired(), []);
    const written = JSON.parse(await fs.readFile(file, "utf8"));
    assert.deepEqual(written.acquired_item_ids, []);
    // 메모리 전용도 같다
    assert.deepEqual(createStateStore({ filePath: null }).getAcquired(), []);
});

test("acquire: 멱등, 저장 후 새 저장소로 복원. getAcquired 는 복제본", async () => {
    const file = await tmpFile();
    const a = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await a.load();
    assert.deepEqual(await a.acquire("dress"), ["dress"]);
    assert.deepEqual(await a.acquire("yearbook"), ["dress", "yearbook"]);
    assert.deepEqual(await a.acquire("dress"), ["dress", "yearbook"]);
    await assert.rejects(() => a.acquire(""));
    await assert.rejects(() => a.acquire(undefined));

    const copy = a.getAcquired();
    copy.push("hacked");
    assert.deepEqual(a.getAcquired(), ["dress", "yearbook"]);

    await a.flush();
    const b = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await b.load();
    assert.deepEqual(b.getAcquired(), ["dress", "yearbook"]);
});

test("normalizeRoot: 파일에 acquired_item_ids 가 없거나 배열이 아니면 빈 배열, 문자열이 아닌 항목·중복은 버린다", async () => {
    const file = await tmpFile();
    const a = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await a.load();
    await a.flush();

    // 옛 파일(필드 없음)
    const raw = JSON.parse(await fs.readFile(file, "utf8"));
    delete raw.acquired_item_ids;
    await fs.writeFile(file, JSON.stringify(raw), "utf8");
    const b = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await b.load();
    assert.deepEqual(b.getAcquired(), []);

    // 손상된 값
    raw.acquired_item_ids = ["dress", 3, null, "", "dress", "yearbook"];
    await fs.writeFile(file, JSON.stringify(raw), "utf8");
    const c = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await c.load();
    assert.deepEqual(c.getAcquired(), ["dress", "yearbook"]);

    raw.acquired_item_ids = "dress";
    await fs.writeFile(file, JSON.stringify(raw), "utf8");
    const d = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await d.load();
    assert.deepEqual(d.getAcquired(), []);
});

test("resetAcquired: 비운다. 용의자 상태·지목 기록은 유지", async () => {
    const file = await tmpFile();
    const store = createStateStore({ filePath: file, logger: { log() {}, warn() {} } });
    await store.load();
    await store.acquire("dress");
    await store.update("swan", s => { s.tension = 70; });
    await store.setAccusation({ done: true, suspect_id: "swan", isKiller: false, at: "t" });

    assert.deepEqual(await store.resetAcquired(), []);
    assert.deepEqual(store.getAcquired(), []);
    assert.equal(store.get("swan").tension, 70);
    assert.equal(store.getAccusation().done, true);

    await store.flush();
    const written = JSON.parse(await fs.readFile(file, "utf8"));
    assert.deepEqual(written.acquired_item_ids, []);
    assert.equal(written.suspects.swan.tension, 70);
});

test("reset(suspectId) 는 획득 목록을 건드리지 않는다", async () => {
    const store = createStateStore({ filePath: null });
    await store.acquire("dress");
    await store.acquire("yearbook");
    await store.update("swan", s => { s.tension = 90; });
    await store.reset("swan");
    assert.equal(store.get("swan").tension, SUSPECTS.swan.startTension);
    assert.deepEqual(store.getAcquired(), ["dress", "yearbook"]);
});
