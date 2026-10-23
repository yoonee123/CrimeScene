# 통합 보고: 현장 방 시간 2분 → 4분 · 발표 빌드 다시 만들기

- 작성: `[통합]` 세션, 2026-10-22
- 입력: `Integration/Integration_2026-10-22_RoomTime4min.md`(#607, 편집 허용 보강 #608)
- 결과: PR #609 `[Design] 현장 방 시간 2분 → 4분` — 사용자가 직접 머지(2026-10-22 12:21 KST, 머지 커밋 `7521101`). 작업 id 없음(값 통합), 작업 상태 전이 없음, S3 없음(브레인 판단)

## 1. 착수

| 항목 | 값 |
|---|---|
| 메인 트리 | `main` `f9f67b3` → `git pull --ff-only` `f23ec22` → `feat/room-time-4min`. 원래 잡음 셋(MCP 두 줄·`wallet_01.mat`)만 있음 |
| 에디터 | UnityMCP 인스턴스 `CrimeScene@8d79f934fce3cecd`. 처음에 ping 무응답 — 숨은 "The open scene(s) have been modified externally" 대화 상자가 원인. 디스크의 `Main_Scene` 이 git 과 같아 **Reload** 를 눌러 풀었다. 컴파일 에러 0 |

## 2. 값 (지시서 2장)

| # | 곳 | 전 | 후 |
|---|---|---|---|
| 1 | `Field.prefab` `FieldUI` `FieldRoomTimer.roomSeconds` | 120 | **240** |
| 2 | `Field.prefab` `FieldEntryGuide` `HelperDialogueTrigger.messages[1]` | "…2분이 지나면…" | "…**4분**이 지나면…" |
| 3 | `Office Room.prefab` `INTERACTION/Phone_System` `PhoneTrigger.callLines[2]` | "…방마다 시간은 2분 — …" | "…방마다 시간은 **4분** — …" |
| + | `Field.prefab` `FieldUI/RoomTimer/TimeLabel` 자리 글자 `m_text` | `02:00` | `04:00` |

- 3행: 전화 대사는 지시서가 예상한 씬이 아니라 **`Assets/Main/Office Room.prefab` 원본**에 직렬화돼 있었다(씬 인스턴스 덮어쓰기 없음, 이 프리팹은 `Main_Scene` 에서만 씀). 편집 허용 목록 밖이라 멈추고 브레인에 물었다 → 브레인 판단 "원본에서 고친다"(지시서 #608 로 허용 목록에 더함)
- `+` 행: 화면에 나오지 않는 자리 표시 글자다(`FieldRoomTimer.ShowRoom` 이 글자를 채운 뒤 보인다). 프리팹을 열었을 때 맞추려고 바꿨다 — 브레인 확인
- 화면에 "2분" 이 나오는 다른 곳: 씬·`Field.prefab` 의 모든 컴포넌트 문자열을 훑어 위 셋 말고는 없었다
- `.cs` 는 바꾸지 않았다(`FieldRoomTimer.cs` 기본값 120·`PhoneTrigger.cs` 기본 대사 "2분" 그대로 — 프리팹 값이 이긴다)
- 커밋 `f05b69d` 은 두 파일 4줄뿐이다. `Office Room.prefab` 저장 때 붙은 `useClip: {fileID: 0}` 한 줄(코드에 새로 생긴 필드의 기본값)은 hunk 를 골라 `git apply --cached` 로 뺐다

## 3. 에디터 Play 확인 (2층)

`Main_Scene` Play, PlayerLoop 에 기록기를 끼워 확인했다(끝나고 뺐다). 한 방(짐 보관소)을 끝까지 기다렸다.

| 볼 것 | 결과 |
|---|---|
| 오프닝 전화 3번째 줄 | ✅ "[반장] 현장은 보존해 뒀다. 방마다 시간은 4분 — 단서를 최대한 챙겨 와." |
| 현장 진입 안내 둘째 줄 | ✅ "방에 들어가면 문이 닫힌다. 4분이 지나면 문 앞 복도로 나오고, 그 방에는 다시 못 들어간다." |
| 짐 보관소 타이머 시작 | ✅ `04:00` → `03:59` |
| 실측 | ✅ 11:55:46 `04:00` → 11:59:46 `00:00` — 정확히 4분 |
| 30초 경고 | ✅ `00:30` 부터 0.5초 간격 빨강 ↔ 흰색 깜빡임 |
| 시간 끝 | ✅ 알림 "짐 보관소 조사 시간이 끝났습니다" → 페이드 → 플레이어가 문 앞 `exitPoint`(200, 0, 0.6)로, 문 닫힘, 방 상태 Spent(다시 못 들어감) — UNITY-271 동작 그대로 |
| 콘솔 | 에러 0 |

캡처·기록(저장소 밖): 브레인 세션 공유 노트 폴더 `side-session-notes/local_3589e856-…/roomtime4min/` — `1_phone_line.png`·`2_entry_guide.png`·`3_timer_0400.png`·`4_timer_red.png`·`5_room_end_notice.png`·`play_log.txt`

## 4. 빌드

| 항목 | 값 |
|---|---|
| 옛 빌드 | `C:/Unity/Builds/CrimeScene_Presentation_1027/` → **`CrimeScene_Presentation_1027_2min/`** 으로 이름만 바꿈(지우지 않음, 대체용) |
| 새 빌드 | `C:/Unity/Builds/CrimeScene_Presentation_1027/CrimeScene.exe`(저장소 밖, 커밋 안 함), 2026-10-22 12:01 |
| 설정 | `PresentationBuild` 지시서 2장 그대로 확인 — `DemoSkip.demoMode` 켬·`showHint` 끔, Fullscreen Window·네이티브 끔·1920×1080, HTTP Always allowed, 씬 0 Login · 1 Main_Scene, StandaloneWindows64, Development 끔 |
| 결과 | `Build Finished, Result: Success.` — 에러 0·경고 0, 25.6초(증분) |
| 크기 | 폴더 전체 **1,763.4 MB** |
| 빌드 뒤 잡음 | `Assets/etc/Settings/URP-*.asset` 셋, `ProjectSettings/*BurstAotSettings*.json` 둘 — 커밋하지 않고 `git restore` |

## 5. 빌드로 확인

사용자 선택으로 통합이 화면 조작(computer use)으로 빌드를 돌렸다.

| 장면 | 결과 |
|---|---|
| 로그인 → GUEST | ✅ |
| 오프닝 → F9 | ✅ 현장으로 |
| 현장 진입 안내 | ✅ 안내가 돌고 끝남. 둘째 줄("4분")은 캡처 사이에 지나갔다 — 같은 프리팹 값이라 3장 에디터 확인으로 갈음 |
| 짐 보관소 | ✅ 들어서자 `03:59`(04:00 에서 막 넘어감)·`짐 보관소`, 몇 초 뒤 `03:53` |
| F9 → 심문실 | ✅ 심문 안내 창(1/6), `1라운드 · 남은 질문 40` |

- **Player.log**: 386줄, `Exception` 0, 에러 0. `[ServerGameReset] 새 게임 서버 초기화 완료`, `[DemoSkip] F9 단계 끝내기: 오프닝 끝 -> 현장`·`현장 끝 -> 심문실`
- 캡처(저장소 밖, 같은 폴더): `build_1_keep_0359.jpg`·`build_2_keep_timer_zoom.jpg`·`build_3_interrogation.jpg`

## 6. 실서버

- 사용자에게 "다른 사람이 쓰는 중인지" 물어 "아무도 안 씀" 을 받은 뒤 확인했다
- 확인 뒤 빌드를 다시 띄워 GUEST 로 새 게임 → `[ServerGameReset] 새 게임 서버 초기화 완료` → 빌드 종료. 실서버는 새 게임 상태
- EC2: pm2 `crime-server` online(가동 45시간 — 10-20 발표 모드 기동 그대로), 로그 `[reset]` 다섯 명·`[inventory] 획득 목록 초기화`, `[demo]` 줄 계속 — **발표 모드 켜진 채, 끄지 않았다**

## 7. 정리

- 머지 뒤 메인 트리: `git switch main` → `git pull --ff-only`(`7521101`) → 에디터 `AssetDatabase.Refresh`, `Main_Scene` dirty 아님, `roomSeconds` 240·전화 대사 "4분" 확인
- 로컬 `feat/room-time-4min` 삭제. 원격 `feat/room-time-4min` 은 사용자가 브랜치를 남긴 채 머지해 이 보고서 브랜치에서 지웠다
- 작업 트리는 원래 잡음 셋만(MCP 두 줄·`wallet_01.mat`)

## 문서 영향

- `100_game_design.md` 1장 흐름·조작 표·4장 타이머 — "방마다 2분" → 4분(2026-10-22 사용자 결정) (이 PR 에서 고침)
- `SUMMARY.md` 현장 조사 줄·조력자·문 표·현장 타이머 표 — 4분 (이 PR)
- `202_interrogation.md` `FieldRoomTimer` 행 — 방별 4분, `roomSeconds` 프리팹 240 · 코드 기본 120 (이 PR)
- `Specs/Field_Room_Door.md` 제목·머리말·2장 표·5장 진입 안내 둘째 줄·6장 Play 확인 — 4분, 1장 경위·사용자 인용은 그대로 (이 PR)
- `Specs/Field_Flow_Timer.md` 제목·머리말·2장 표·5장 필드 표·표시·7장 Play 확인 — 4분, `04:00` (이 PR)
- `Specs/Opening_Phone.md` 3장 3번 대사 — "4분", 직렬화 위치(`Office Room.prefab`) 적음 (이 PR)
- `Specs/Game_Flow_Manager.md` 현장 타이머 행 — 4분 (이 PR)
- `201_common.md` 1-1 발표 빌드 — 지금 빌드 날짜·옛 빌드 `_2min` 경로 (이 PR)
- **고치지 않음 — 브레인 몫**: `Planning/*`(`발표_라이브시연_5분.md`·`남은작업_2026-10-27.md`·`시연영상_대본.md` 에 "2분" 이 남아 있다)
- **고치지 않음 — 발견한 낡은 서술(이번 범위 밖, 브레인 판단)**: `100_game_design.md` 4장 방 문 줄, `SUMMARY.md` 현장 타이머 표, `Specs/Field_Room_Door.md` 2장 표, `Specs/Field_Flow_Timer.md` 5-2 4번, `202_interrogation.md` `FieldRoomTimer` 행이 "시간이 0 이면 순간이동 없이 문이 열린다" 고 적고 있다. 이번 Play 에서 본 실제 동작은 UNITY-271(2026-10-20) 대로 **페이드 → 문 앞 `exitPoint` 로 이동 → 문 닫힘** 이다(진입 안내 문구도 이 동작을 말한다)
