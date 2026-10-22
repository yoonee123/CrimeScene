# 통합 지시: 현장 방 시간 2분 → 4분 · 발표 빌드 다시 만들기

- 대상 브랜치: **`feat/room-time-4min`** — 이 세션이 `origin/main` 에서 만든다. 코드 없이 프리팹·씬 값만
- 작성: `[브레인] 발표 마감 (10-20 인계)`, 2026-10-22
- 사용자 결정(2026-10-22): **"테스트 해봤는데 현장 조사 시간 2분 너무 짧대. 4분으로 올려서 빌드 다시 해줘"**
- 성격: 메인 트리에서, UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인(세션에 Unity 도구가 안 붙었으면 `http://127.0.0.1:8080/mcp` 에 JSON-RPC 직접 — 메모리 `unity-mcp-curl-fallback`. 에디터가 꺼져 있으면 사용자에게 켜 달라고 한다). **빌드 프리즈 — 코드는 바꾸지 않는다.** 값 변경이라 S3 없이 간다(브레인 판단 — 규칙 값이지만 사용자가 값을 직접 정했다)
- Jira 는 갱신하지 않는다(사용자 요청 때만)

## 0. 묶음 표

| 작업 | PR | 브랜치 | 검증 head | 상태 | S3 보고 | 합류 |
|---|---|---|---|---|---|---|
| 방 시간 4분(값) + 발표 빌드 다시 | 이 통합 PR | `feat/room-time-4min` | — | 이 통합 | — (값만) | 이 통합 |

## 편집 허용 파일

- `Assets/Jeong/Prefabs/Field.prefab` — 에디터로만. 2장 표 1·2행
- `Assets/Main/Main_Scene.unity` — 에디터로만. 2장 표 3행(전화 대사가 씬에 직렬화돼 있을 때만)
- `Assets/Main/Office Room.prefab` — 에디터로만. 2장 표 3행 — 전화 대사가 이 프리팹 원본(`Phone_System` 의 `PhoneTrigger.callLines[2]`)에 직렬화돼 있다(통합 확인 2026-10-22). **원본에서 고친다**(씬 덮어쓰기 아님, 브레인 판단 2026-10-22)
- 빌드 결과물은 저장소 밖 `C:/Unity/Builds/` — 커밋하지 않는다
- `Docs/Reviews/2026-10-22_Integration_RoomTime4min.md` + 정본 반영(`100_game_design.md`·`202_interrogation.md`·`SUMMARY.md`·`Specs/Field_Room_Door.md`·`Specs/Field_Flow_Timer.md`·`Specs/Opening_Phone.md`·`Specs/Game_Flow_Manager.md` 의 "방마다 2분" → 4분, `201_common.md` 발표 빌드 절의 빌드 날짜). **`Planning/*` 는 고치지 않는다**(브레인 몫)

`.cs` 는 바꾸지 않는다 — `FieldRoomTimer.cs` 기본값 120 과 `Assets/Yeonju/PhoneTrigger.cs` 의 `callLines` 기본값은 그대로 둔다(씬·프리팹 값이 이긴다).

## 1. 브레인 판단

- 경고 시작(`warnSeconds` 30초)은 그대로 둔다
- 2분을 전제로 쓴 게임 안 문구는 **모두 4분으로**: 아래 2·3행. 그 밖에 화면에 "2분" 이 나오는 곳이 있으면(에디터에서 TMP 글자·대사 배열을 찾아) 같은 방식으로 고치고 보고서에 적는다. 찾다가 애매하면 고치지 말고 브레인에
- 옛 빌드는 지우지 않는다 — 폴더 이름을 `CrimeScene_Presentation_1027_2min` 으로 바꿔 대체용으로 남기고, 새 빌드를 `C:/Unity/Builds/CrimeScene_Presentation_1027/` 에 만든다

## 2. 값

| # | 곳 | 지금 | 바꿀 값 |
|---|---|---|---|
| 1 | `Field.prefab` `FieldUI` 의 `FieldRoomTimer.roomSeconds` | 120 | **240** |
| 2 | `Field.prefab` `Field/FieldEntryGuide` 의 `HelperDialogueTrigger.messages[1]` | "방에 들어가면 문이 닫힌다. 2분이 지나면 문 앞 복도로 나오고, 그 방에는 다시 못 들어간다." | "…**4분**이 지나면…" (나머지 그대로) |
| 3 | 오프닝 전화 대사 `PhoneTrigger.callLines` 중 "방마다 시간은 2분" 줄(씬 `Main_Scene` 의 오프닝 사무실 인스턴스 값 — 직렬화 위치는 에디터에서 확인) | "[반장] 현장은 보존해 뒀다. 방마다 시간은 2분 — 단서를 최대한 챙겨 와." | "…방마다 시간은 **4분** — …" |

## 3. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗(MCP 두 줄·`wallet_01.mat`·`ProjectSettings.asset` 줄 끝 잡음은 원래 것) → `git pull --ff-only origin main` → `git switch -c feat/room-time-4min`
2. 에디터 컴파일 에러 0 → 2장 값 → 저장
3. **2층(에디터 Play)**: 현장 방에 들어가면 타이머가 `04:00` 으로 시작, 30초 남았을 때 빨강 깜빡임, 끝나면 문 앞으로 페이드 이동(UNITY-271 동작 그대로). 오프닝 전화·현장 진입 안내 문구가 "4분". 시간을 다 기다리기 길면 한 방만 끝까지 보고 나머지는 시작값만 본다
4. 옛 빌드 폴더 이름 바꾸기 → **발표 빌드 다시 만들기**(`Integration_2026-10-22_PresentationBuild.md` 2장 설정 그대로 — `demoMode` 켬, 1920×1080, HTTP 허용). 빌드 에러 0, 크기 기록
5. **빌드로 확인**: GUEST → 오프닝 F9 → 현장 → 짐 보관소 들어가 `04:00` 확인 → F9 → 심문실까지. `Player.log` 에러 수
6. 실서버는 확인 뒤 새 게임으로 초기화(다른 사람이 쓰는 중인지 먼저 묻는다). 서버 발표 모드는 끄지 않는다
7. 커밋 `[Design] 현장 방 시간 2분 → 4분`(잡음 제외), PR `--base main`. `Assets/Main` 이 섞이면 **사용자 직접 머지**, `Field.prefab` 만이면 사용자 채팅 승인 뒤 머지
8. 머지 뒤 `git switch main` → pull → 보고서 docs PR(정본 반영, 브레인이 머지) → 브레인에 한 줄(새 빌드 경로·크기·확인 결과)

## 4. 문서 영향 (보고서 끝 `## 문서 영향`)

- 위 "편집 허용 파일" 의 정본 문서들 — "방마다 2분" → "방마다 4분"(2026-10-22 사용자 결정)
