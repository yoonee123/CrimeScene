# 통합 지시: 사운드 붙이기 · 비밀 누설 연출 · 새 게임 초기화 (UNITY-261·262·263)

- 대상 브랜치:
  - **`feat/unity-261-sound`** PR **#517** (검증 head `4912fd11047fb4d0d4dddfa0331014e1a49cf005` — S3 1판 `9a3d0c8` 뒤 `AudioManager` 최소 수정 재작업, S3 재확인 통과) — `Assets/Jeong/Scripts/` 새 스크립트 셋·기존 다섯의 소리 칸 + **`Assets/Yeonju/AudioManager.cs`** + S2 보고서 → **사용자 직접 머지**(`merge_deny`)
  - **`feat/unity-262-leak-cue`** PR **#516** (검증 head `30ee1d94591479c20e1553340729eb2706dc5a1d`) — `ChatManager.cs`·`Inter_UI.cs` + S2 보고서(Claude 머지 — 사용자 채팅 승인)
  - **`feat/unity-263-new-game-reset`** PR **#526** (검증 head `19fd5bf8de596454df774f249d1ebeab862cfc19`) — `ServerGameReset.cs` 신규·`LoginSceneLoader.cs`·`GuestLogin.cs` + S2 보고서(Claude 머지 — 사용자 채팅 승인)
  - → 세 PR 머지 뒤 배치는 **`feat/sound-leak-scene`**(이 세션이 `origin/main` 에서 만든다)
- 작성: `[브레인] 발표 마감 (10-16 인계)`, 2026-10-16
- 명세 **6장**(통합 몫): `Specs/Sound_Hookup.md`(+ 8-1 S2 뒤 결정)·`Specs/Leak_Cue.md`·`Specs/New_Game_Reset.md`
- S2 보고서(PR 브랜치): `Reviews/2026-10-16_S2_SoundHookup.md` **6장 통합 메모**(+ 0장 재작업)·`2026-10-16_S2_LeakCue.md` **5장**·`2026-10-16_S2_NewGameReset.md` **6장**
- S3 보고서(main): `Reviews/2026-10-16_S3_SoundHookup.md` **7-6 통합 주의**(1판 5장을 고친 것 — 7-6 이 우선)·`2026-10-16_S3_LeakCue.md` **4장**(N1)·`2026-10-16_S3_NewGameReset.md` **통합 주의**
- Jira **UNITY-261·262·263**. 작업 보드: 착수 때 셋 다 `INTEGRATION_READY`(같은 `integration_group: sound-leak`), 씬 PR 머지 뒤 셋 다 `INTEGRATED`
- 성격: 코드 PR 셋 머지 + `Main_Scene`·`Field.prefab`·`Office Room.prefab`·`Login.unity` 연결(에디터) + Play 확인 + 사용자 확인. 메인 트리에서, UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인(세션에 Unity 도구가 안 붙었으면 `http://127.0.0.1:8080/mcp` 에 JSON-RPC 직접)
- **착수 조건**: ① 261·262·263 VERIFIED ② 원격 head 가 위 해시 셋 ③ 메인 트리가 비어 있다 — **팀원 방 셋 통합(`Integration_2026-10-16_TeamRoomsIntoField.md`)이 끝난 뒤**(같은 `Field.prefab` 의 문·증거·가구에 소리 칸을 채우므로, 방 셋이 들어간 뒤의 가구까지). 브레인이 알린다. **2026-10-16 충족** — 팀원 방 통합 끝(프레스룸 #527·숙소 #536·대기실 #545, 메인 트리 `main@324e707`, 보고 #548). 조작 가구는 다섯 방 43개(보고 #548 문서 영향)

## 0. 브레인 판단

- **미리보기 생략** — 셋 다 스크립트만 바꿨고 소리·연출은 이 통합이 연결해야 들린다. 사용자 확인은 4장 3층에서 한 번에
- **팀원 방 가구·증거의 소리 칸은 `Field.prefab` 안 중첩 인스턴스의 덮어쓰기로 넣는다** — 팀원 폴더의 `Room_<room_id>.prefab` 자체는 열지 않는다(팀원 파일을 건드리지 않게. 정서윤 방 둘·문·출구는 원래 `Field.prefab` 안). 덮어쓰기로 안 되는 것이 있으면 멈추고 브레인에
- **용의자 착석 소리(`SuspectEntrance.sitClip`·`standClip`)는 `Main_Scene` 의 용의자 인스턴스 덮어쓰기로** — 한지호·정서윤 용의자 프리팹 원본은 열지 않는다
- **S3 사운드 O1(현장 진입 안내 대사 중 F9 → `timeScale 0` 이 남음)은 고치지 않는다** — 녹화 절차("대사가 끝난 뒤 F9")로 둔다(브레인이 시연 대본에 적었다). 이 통합의 2층에서 F9 를 쓸 때도 대사가 끝난 뒤
- **S3 사운드 7-5 ①(아주 짧은 되돌리기에서 다음 곡이 약 2초 늦음)은 받아들인다** — 고치지 않는다
- **누설 번쩍 색(S3 N1)**: 기본값(위험 색과 같은 빨강)이면 긴장도 80 이상 누설에서 숫자·선 번쩍이 안 보인다. **2층에서 `leakFlashColor` = 흰색(`#FFFFFF`)·`leakFlashTarget` 비움**으로 준비하고(안 A), 3층에서 사용자가 본 뒤 정한다. 안 B 는 판 배경을 대상으로(위험 구간에서 숫자가 배경에 묻히는지 같이 보인다). 코드는 고치지 않는다
- **누설 심장 소리 7초**: 그대로 연결한다. 마지막 질문 턴이면 자동 돌려보내기(4초)에서 끊긴다 — 정상. 3층에서 "길다" 면 자른 음원은 새 파일이라 이 통합에서 만들지 않고 브레인에(S2 후속)
- **새 게임 초기화 `statusText`**: `Login.unity` 를 로그인 BGM 때문에 어차피 바꾸므로 **잇는 것을 권한다**(서버가 느릴 때 화면이 멈춘 것처럼 보이지 않게 — S3 통합 주의 3). 대상 `Canvas/Status_Text`(AuthManager 와 같은 칸), 로그인·GUEST 두 컴포넌트에 같은 칸. 글자 색은 그대로(초록이 남음 — S2 6장). 3층에서 사용자가 "빼" 하면 연결만 비운다
- **실서버 초기화(2층)는 전역 상태를 지운다** — 다른 사람 게임도 지운다. 3장 #12 직전에 **채팅으로 사용자에게 먼저 묻고** 답을 받은 뒤 한다. 발표 모드(`DEMO_MODE`)는 켜지 않는다
- **보관(2026-10-16 바뀜 — `CLAUDE.md` 7절)**: S3 는 검증 통과 직후 이미 보관됐다. **S2 는 이 통합이 그 코드 PR 을 머지할 때 브레인이 보관한다** — 코드 PR 머지 직전에 브레인에 "<PR 번호들> 머지합니다" 한 줄(회신을 기다리지 않는다 — S2 워크트리는 detached 라 머지에 걸리지 않는다). 통합 확인 중 재작업이 생기면 브레인이 새 칩으로 보낸다. 씬 PR 머지 전 보관 요청은 없다

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — 에디터로만. `@AudioSystem`(연결·playOnAwake·볼륨), `GameManager` 에 `GameAudio`, 캔버스들에 `UiClickSound`, `Inter_Manager.playerSitClip`, 용의자 인스턴스 `sitClip`·`standClip`, `Inter_UI` 누설 칸·`InterUI` 아래 `LeakAudio`, `ChatManager.leakNoticeText`(3층에서 바뀌면)
- `Assets/Jeong/Prefabs/Field.prefab` — 에디터로만. `RoomDoor` 다섯 `openClip`·`closeClip`, 현장 출구 `ZoneDoor.useClip`, `EvidencePickup.pickupClip`(모든 증거 — 팀원 방은 덮어쓰기), `FieldInteractable.openClip`(증거 가구·미끼 — 팀원 방은 덮어쓰기)
- `Assets/Main/Office Room.prefab` — 에디터로만. 오프닝 사무실 출구 `ZoneDoor.useClip`(씬 덮어쓰기로 되면 그쪽이 낫다 — 판단해서 보고서에)
- `Assets/Jiho/Login.unity` — 에디터로만. 로그인 BGM `AudioSource`, `LoginSceneLoader`·`GuestLogin` 의 `statusText`(0장), (선택) 로그인 캔버스 `UiClickSound`
- `Docs/Reviews/<날짜>_Integration_SoundLeakReset.md`

`.cs`·팀원 프리팹 원본·음원 파일·`Server/` 는 바꾸지 않는다. 새 음원·새 프리팹을 만들지 않는다. 코드가 있어야 풀리는 것은 고치지 말고 모아서 브레인에.

## 1. 순서

1. `[통합]` 선언 → 착수 조건 셋 → `python C:/Users/User/.claude/hooks/task_guard.py set UNITY-261 INTEGRATION_READY --role integration`(262·263 도 같은 명령으로 한 줄씩)
2. 메인 트리 `main`·깨끗(MCP 줄 제외) → `git pull --ff-only origin main`
3. 범위 확인 — PR 마다 `git diff --stat origin/main...origin/<브랜치>` 가 S3 보고서 범위뿐인지(#517: `Assets/Jeong/Scripts/`·`Assets/Yeonju/AudioManager.cs`·S2 보고서 / #516: `ChatManager.cs`·`Inter_UI.cs`·S2 보고서 / #526: 스크립트 셋·`.meta`·S2 보고서). 셋 사이 충돌: `git merge-tree --write-tree` 로 확인(S3 는 겹침 0)
4. 브랜치 점유: `git worktree list` 로 세 브랜치를 잡은 워크트리가 없는지(2026-10-16 브레인 확인 — 셋 다 detached). 잡혀 있으면 `--delete-branch` 없이 머지하고 브레인에 알린다
5. 채팅에 검증 결과 보고 → **#516·#526 은 사용자 채팅 승인 뒤** `gh pr merge 516 --merge --delete-branch --admin`·`gh pr merge 526 --merge --delete-branch --admin`(PR 마다 승인 한 번). **#517 은 사용자가 직접 머지**(`Assets/Yeonju/` — 훅이 막는다) — "#517 을 머지해 주세요" 라고 부탁하고 API 로 머지됐는지 확인 → `git pull --ff-only origin main`
6. `git switch -c feat/sound-leak-scene` → 에디터 컴파일 에러 0 → 2장 → 3장 → 4장 → 5장

## 2. 연결

### 2-1. `@AudioSystem` (`Main_Scene` — S2 사운드 5-1·6장 1~2, S3 7-6)
- **`AudioManager.ambienceSource` ← 자식 `Ambience_Source`**, `Ambience_Source` **playOnAwake 끔**(지금 사무실 환경음이 게임 내내 난다)
- 크기: BGM 은 `AudioManager.bgmVolume` 칸 **0.35** ⚠(또는 `BGM_Source` 볼륨 0.35 — `Awake` 가 한 번 읽음), 환경음은 `AudioManager.ambienceVolume` 칸(기본 0.4 ⚠). **Play 중에 맞출 때는 이 두 칸을 바꾼다** — 소스 볼륨을 Play 중에 바꾸면 다음 키우기가 칸 값으로 덮는다(S3 7-6 ②). 정한 값은 Play 를 멈춘 뒤 씬에

### 2-2. `GameAudio` → 늘 켜진 `GameManager` 에 하나 (S2 사운드 6장 3 표 그대로, 모두 `Assets/Yeonju/Audio/`)

| 칸 | 제안 ⚠ |
|---|---|
| `openingBgm` | 비움(전화벨이 주인공) — 채우면 쉬는·종료 곡과 **다른 곡**으로(S3 7-6 ④) |
| `openingAmbience` | `2_Ambience/사무실환경음335715.wav` — 비우면 시작하자마자 지금의 사무실 소리가 꺼진다 |
| `fieldBgm` | `1_BGM/` 현장 조사 셋 중 하나(3층에서 고름) |
| `fieldAmbience` | 비움 |
| `interrogationBgm` | `1_BGM/취조실 BGM (Interrogation Room).wav` |
| `interrogationAmbience` | `2_Ambience/취조실 시계소리187930.wav` |
| `breakBgm` | `1_BGM/조용한 단서.wav` |
| `breakAmbience` | 비움(심문실 시계 소리 유지) |
| `fadeSeconds` | 1.5 ⚠ |

엔딩은 칸 없이 끈다(영상 소리만).

### 2-3. 효과음 (S2 사운드 6장 4 표, `3_SFX/`·`4_UI/`)

| 컴포넌트 (곳) | 칸 | 제안 ⚠ |
|---|---|---|
| `RoomDoor` 다섯 (`Field.prefab`) | `openClip` / `closeClip` | `문 소리_369622` / `끼익 소리_383815` |
| `ZoneDoor` (오프닝 사무실 출구 — `Office Room.prefab`, 현장 출구 — `Field.prefab`) | `useClip` | `문 소리_369622` |
| `SuspectEntrance` (용의자 다섯 — `Main_Scene` 덮어쓰기) | `sitClip`·`standClip` | `의자 끄는 소리_649068` |
| `Inter_Manager` (`Main_Scene`) | `playerSitClip` | `의자 끄는 소리_649068` |
| `EvidencePickup` (**다섯 방 증거 전부** — `Field.prefab`, 팀원 방은 덮어쓰기) | `pickupClip` | `카메라 돌아가는 소리_826896` 또는 `4_UI/종이 넘기는 소리_248045` |
| `FieldInteractable` (**다섯 방 증거 가구·미끼 전부**) | `openClip` | 서랍·문 `끼익 소리_383815`, 금고 `열쇠 소리_387714` |

- 같은 값은 여러 개를 골라 한 번에. 다 넣은 뒤 **칸이 빈 것이 없는지 목록으로 확인**(방마다 증거 수 = DB 수 — 짐 보관소 6·심사 사무실 3·프레스룸 3·숙소 6·대기실 5 / 가구 수) — 보고서에 표로
- `FieldInteractable.closeClip` 은 없다(닫는 동작 없음 — 브레인 결정)

### 2-4. `UiClickSound` (`clickClip` = `4_UI/버튼 누르는 소리_677861`)
- 메인 캔버스들 — 심문 UI(`InterUI`)·기록 화면·안내판·쉬는 시간·엔딩·수첩. `exclude` 에 자기 소리가 따로 있는 버튼(수첩 닫기 — `NotebookManager.CloseNotebook` 이 `notebookCloseClip` 을 낸다)
- 겹쳐 붙이면 가까운 쪽이 맡는다 — 안쪽 것의 `clickClip` 을 비우면 그 아래 버튼은 소리가 없다(S3 1판 5장 5). 열 때 코드가 만드는 버튼(쉬는 시간 감정 목록)은 그 패널에 따로 하나
- (선택) 로그인 캔버스에도 — `Login.unity` 를 어차피 바꾸므로

### 2-5. 누설 연출 (`Main_Scene` — S2 누설 5장, S3 누설 4장)

| 칸 | 값 |
|---|---|
| `Inter_UI.leakAudioSource` | **`InterUI` 아래** 새 오브젝트 `LeakAudio` + `AudioSource`(playOnAwake 끔·loop 끔·spatialBlend 0). UI 밖에 두면 UI 가 꺼져도 7초 소리가 이어진다(S3 O1). 누설 전용 |
| `Inter_UI.leakClip` | `3_SFX/심박수_485804.wav` ⚠(7초) |
| `Inter_UI.leakFlashColor` | **흰색 `#FFFFFF`**(안 A, 0장) ⚠ |
| `Inter_UI.leakFlashTarget` | **비움**(안 A) ⚠ |
| `leakFlashSeconds`·`leakFlashCount`·`leakHeartBeatScale`·`ChatManager.leakNoticeText` | 기본값(1.2·2·1.45·`— 무언가 숨기던 것을 흘린 것 같다 —`) ⚠ |

- 안내 줄은 `systemMessagePrefab`(`ChatBubble_System`) 말풍선 — `Main_Scene` 에서 처음 쓰인다. 2층에서 모양 확인

### 2-6. 로그인 화면 (`Assets/Jiho/Login.unity`)
- 로그인 BGM: 씬에 `LoginBgm` 오브젝트 + `AudioSource`(playOnAwake·loop, `시작장면.wav` ⚠, 볼륨 0.35 ⚠). 메인 씬으로 넘어가면 씬과 함께 꺼진다 — 겹치지 않는지 2층에서
- `statusText`(0장): `LoginSceneLoader`·`GuestLogin` 두 컴포넌트에 `Canvas/Status_Text`
- **연결하지 않기로 하면 `Login.unity` 를 저장하지 않는다**(열고 저장만 해도 새 칸이 써진다 — S3 초기화 통합 주의 1)

## 3. 2층 확인 (통합 혼자)

키를 넣을 수 없으면 메서드·검증 메뉴로 하고 그렇게 적는다. 방 진입은 문·복도를 거쳐서. `/use` 금지, 실서버 상태를 바꿨으면 되돌린다(`/api/inventory/reset`·`reset-tension`). F9 는 현장 진입 안내 대사가 끝난 뒤에만(0장).

| # | 확인 | 기대 |
|---|---|---|
| 1 | `Main_Scene` Play 시작(오프닝) | `[GameAudio] Opening: BGM 끔 / 환경음 사무실환경음…` 한 줄, 사무실 소리 한 벌만(겹침 없음) |
| 2 | 오프닝 → 현장 | 사무실 문 소리, 현장 BGM 으로 바뀜·사무실 소리 꺼짐. 진입 안내 중 바뀌면 줄 끝 `(시간 정지 중 — 페이드 없이)` |
| 3 | 방 문 열림·닫힘·일찍 나가기 | 문 소리. 순간 닫힘(`instant`)은 소리 없음 |
| 4 | 증거 줍기(정서윤 방 하나·팀원 방 하나) | 줍기 소리 한 번(서버 획득 성공 뒤) |
| 5 | 미끼·증거 가구 열기(금고 포함) | 여는 소리 |
| 6 | 현장 → 심문실 | 출구 문 소리, 심문실 BGM + 시계 소리 |
| 7 | 용의자 착석·일어남, 플레이어 착석 | 의자 소리. 동작 순서는 지금과 같다 |
| 8 | 쉬는 시간 → 2라운드 → final → 엔딩 | 쉬는 곡 → 심문실 곡 → 쉬는 곡 → 엔딩에서 BGM·환경음 꺼짐(영상 소리만) |
| 9 | 다시 하기 | 오프닝 소리로 돌아옴, `[GameAudio]` 줄이 전환마다 **한 번씩만**(옛 구독 없음) |
| 10 | 버튼(심문 UI·기록·안내판·쉬는 시간·엔딩·수첩) | 클릭 소리. 수첩 닫기는 수첩 소리 하나만 |
| 11 | 누설 — 용의자 앉힌 뒤 `Inter_UI.PlayLeakCue()` + `ShowLeakNotice`(S2 누설 5장 코드). 위험 구간은 `UpdateBPM(90)` 을 먼저 불러 숫자를 빨강으로 만든 뒤 | 심장 소리·번쩍 2번·큰 박동·안내 말풍선 모양. **위험 구간에서도 번쩍이 보이는지**(안 A). 1.2초 안에 두 번 → 겹침 없이 처음부터, 끝나면 규칙 색 |
| 12 | **새 게임 초기화 — 사용자에게 묻고 나서**(0장): `Main_Scene` 에서 증거 하나 줍기·질문 하나 → 멈춤 → `Login` 씬 Play → **GUEST** | 콘솔 `[ServerGameReset] … (용의자 초기화 1/5)` … `새 게임 서버 초기화 완료` → `[GuestLogin] … 씬을 로드합니다.` 순서, `Status_Text` 에 안내, `Main_Scene` 에서 `[EvidenceState]` 획득 0개·`GET /api/round` 1라운드 처음, 버튼 연타해도 한 번만 |
| 13 | 초기화 실패 경로 — `serverReset.serverBaseUrl` 을 잠깐 `http://127.0.0.1:1`(씬 저장 안 함) | 약 2초 뒤 경고 + 안내 + 그래도 시작(S3 초기화 통합 주의 2) |
| 14 | 로그인 BGM | 로그인 화면에서 나오고, 메인 씬으로 넘어가면 겹치지 않음 |
| 15 | 콘솔 | 에러 0 |

계정 로그인 경로(로그인 버튼)는 사용자 계정이 필요하다 — 4장에서 사용자에게 부탁한다(비밀번호를 넣지 않는다). 스크린샷은 `Docs/Reviews/images/<날짜>_SoundLeakReset/` 에(누설 안내 말풍선·번쩍 정점·로그인 상태 글자).

## 4. 3층 — 사용자에게 "이것만 봐 주세요"

에디터를 띄워 두고 소리를 켜고 보게 한다. 구역 이동은 검증 메뉴·F9(대사 뒤)로 빨리 가도 된다.
1. **구역별 음원·크기** — 현장 BGM 셋 중 하나 고르기, 오프닝·심문실·쉬는 시간 곡, 환경음, BGM·환경음 크기(`AudioManager` 두 칸으로 그 자리에서)
2. **효과음** — 문·가구·줍기·착석·버튼이 거슬리지 않는지, 줍기 소리 둘 중 하나
3. **누설 연출** — 안 A(흰색 번쩍, 대상 없음) / 안 B(판 배경) 중, 심장 소리(7초 길이 포함), 안내 문구
4. (함께) 로그인 화면 BGM·상태 글자, **계정 로그인 한 번**(사용자가 직접 입력 — 로그인 경로 초기화 확인)

값·배치는 그 자리에서 고쳐 "사용자 확정값" 표에. 문구는 사용자 확정본으로. 코드가 필요한 요청(음원 자르기·새 기능)은 모아서 브레인에 한 번에.

## 5. git

- 범위: `Main_Scene.unity`·`Field.prefab`·`Office Room.prefab`·`Login.unity`(바꿨으면). `Packages/*`·`.vscode/`·`ProjectSettings/` 는 담지 않는다. 씬 잡음(URP 조명 등)은 오브젝트 단위로 걸러 `git apply --cached`
- 커밋 `[Design] 사운드·비밀 누설 연출·새 게임 초기화 연결`, PR `--base main`. **PR 제목·브랜치에 작업 id 를 넣지 않는다**
- `Assets/Main/`·`Assets/Jiho/` 가 섞이므로 **사용자 직접 머지**. 머지 뒤 `git switch main` → `git pull --ff-only origin main` → `task_guard.py set UNITY-261 INTEGRATED --role integration`(262·263 도 한 줄씩)

**차단**: 우회하지 말고 멈춰서 정확한 문구를 보고한다.

## 6. 보고서

`Docs/Reviews/<날짜>_Integration_SoundLeakReset.md` — 머지한 PR 번호·해시(#517 은 사용자 머지), 연결한 칸 표(곳·칸·음원 — 2-3 의 빈 칸 확인 표 포함), 3장 표, 사용자 답·확정값, 스크린샷 경로.

`## 문서 영향`(S2·S3 보고서 끝 절을 확인해 적는다): `202_interrogation.md`(새 클래스 `GameAudio`·`Sfx`·`UiClickSound`·`ServerGameReset` 행, `ChatManager`·`Inter_UI` 누설 칸, `LoginSceneLoader`·`GuestLogin` 행, 소리 칸이 생긴 다섯 스크립트), `205_audio_sequence.md` 1장(`AudioManager` 칸 `bgmVolume`·`ambienceVolume`·`unscaledDeltaTime`·남은 조기 반환, 크기는 칸으로, `ambienceSource` 연결 뒤 값), `201_common.md` 클래스 표, `206_server.md`(초기화 두 API 의 호출처에 `ServerGameReset`·`GameRestart`, 117·180줄, 전역 상태 주의), `100_game_design.md`(누설은 화면 연출로 보인다), `Specs/Sound_Hookup.md` 1장(사무실 소리가 게임 내내 나던 사실)·8-1(시간 정지 전제), `Planning/시연영상_대본.md`(누설 연출로 알아본다 — 3층 확정 모습으로), `Planning/남은작업_2026-10-27.md` A-6d·C 의 F2.

Jira 는 사용자가 요청할 때만 갱신한다(`CLAUDE.md` 7절) — 대상 키 UNITY-261·262·263(+ 8~10장을 함께 넣었으면 264·265·266)만 보고서에 적는다.

## 7. 정리 (지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다 — 실패하면 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 목록을 붙여 사용자에게 수동 삭제 요청)

| 대상 | 조건 |
|---|---|
| 261·262·263 S2·S3 여섯 세션의 워크트리(보관 때 앱이 정리 — 남았으면 그때 이름 확인) | 세션 보관 뒤 |
| 원격 `feat/sound-leak-scene` | 머지 때 삭제 |
| 원격 `feat/field-room-panel`(이전 라운드 — 머지됨) | `git branch -r --merged origin/main` 에 있으면 삭제(막히면 사용자 수동 목록) |
| 옛 브레인 워크트리 `brain-presentation-1014`(세션 보관됨) | 그때 `list_sessions` 에 그 폴더를 cwd 로 쓰는 열린 세션이 없을 때 |
| 흐름 플레이 워크트리 `mystifying-gould-6608d9`(브랜치 `docs/flow-playthrough-report` — #519 머지됨) | 그 세션이 보관됐고 그 폴더를 cwd 로 쓰는 열린 세션이 없을 때 |

**지우지 않는 것**: 이 세션의 cwd, 브레인 워크트리 `brain-presentation-1015`(옛 브레인 — 아직 보관 전)·`brain-presentation-1016`(지금 브레인), 아직 열린 다른 세션의 cwd — 앱이 보관된 폴더를 새 세션에 다시 배정한다. 이름이 아니라 그때의 `list_sessions` cwd 로 판단한다.

## 8. 덧붙임 — 감정서 아이콘 (UNITY-264, 2026-10-16 추가)

명세 `Specs/Forensics_Report_Icons.md` 4장. **UNITY-264 는 2026-10-16 VERIFIED**(PR #537 head `ebc342b`, S3 #539) — 이 통합에 함께 넣는다. S3 통합 주의: Import Settings 는 Sprite·Single 에 더해 **압축 None**(`loan_contract.png` 는 `textureCompression: 0`, 새 `.meta` 는 1 — 1254 는 4의 배수가 아니라 압축이면 형식 경고), `.meta` diff 로 확인.

- 그림 PR(`feat/forensics-report-icons`)은 `Assets/Resources/` 라 **사용자 직접 머지**. 착수 때 `task_guard.py set UNITY-264 INTEGRATION_READY --role integration`
- 머지 뒤 `Assets/Resources/ItemIcons/autopsy_report.png`·`phone_forensics.png` Import Settings → **Sprite (2D and UI), Single**(에디터로만, `loan_contract.png` 와 같게) — 이 `.meta` 둘은 씬 PR 에 함께 담는다(편집 허용 파일에 더한다)
- 2층: 3장 #15 콘솔에서 `[autopsy_report]`·`[phone_forensics] 아이콘을 찾을 수 없어` 경고 0, 복도 입구 탁자에서 감정서를 주운 뒤 아이템 칸에 아이콘(3장 #4 와 함께)
- 3층: 4장 2번(효과음)과 함께 아이템 칸 모습 한 번
- 씬 PR 머지 뒤 `task_guard.py set UNITY-264 INTEGRATED --role integration`. 보고서 `## 문서 영향` 에 `Planning/남은작업_2026-10-27.md` B 표·C 의 F3

## 9. 덧붙임 — 현장 가구 다시 닫기 (UNITY-265, 2026-10-16 추가)

사용자 요청(팀원 방 통합 3층): 연 문·서랍을 다시 닫을 수 있게. 명세 `Specs/Field_Furniture_Close.md` 6장. **UNITY-265 가 VERIFIED 면 이 통합에 함께 넣는다** — 코드 PR #544(IMPLEMENTED 때 head `aba031a`, 기준 #517). 착수 때 아직 검증 중이면 빼고 시작하되, **3장(2층)을 시작하기 전에 VERIFIED 가 되면 브레인이 알린다 — 그때 합친다**(2층 뒤면 다음 통합으로). **대기실의 "치우기" 셋(랙 상자 둘·수납함 — Move 목표 −20 m·0초로 사라짐, 커밋 `2246d21`)에는 `closeClip`·`closePromptText` 를 넣지 않는다**(사라져 에임에 안 잡히므로 닫을 일이 없다).

- 코드 PR 은 `origin/feat/unity-261-sound` 위에서 땄다 — **#517 을 먼저 머지**한 뒤 이 PR 의 diff 가 `FieldInteractable.cs`(+ `EvidencePickup.cs` 읽기 전용 속성)·S2 보고서뿐인지 다시 보고 머지(`Assets/Jeong` — 사용자 채팅 승인 뒤 Claude 머지). 착수 때 `task_guard.py set UNITY-265 INTEGRATION_READY --role integration`
- 값: `closable` 은 기본 켜짐이라 넣을 것 없음. 2-3 의 `FieldInteractable.openClip` 을 넣을 때 **`closeClip` 도 함께**(제안 ⚠ `끼익 소리_383815` 또는 `문 소리_369622`), 자동 문구(`○○ 열기` → `○○ 닫기`, 아니면 `닫기`)가 어색한 가구만 `closePromptText`(예: 액자 `액자 되돌리기`) — 팀원 방은 2-3 과 같이 `Field.prefab` 덮어쓰기로
- 2층(3장 #5 와 함께): 방마다 움직이는 가구 하나 이상 열기 → 닫기 → 다시 열기, 숨김 증거 가구는 닫으면 증거가 안 보이고 다시 열면 보임 · **주운 뒤 다시 열어도 없음**, 침대 밑 같은 `None` 은 지금처럼 한 번
- 3층(4장 2번과 함께): 닫는 소리·문구
- 씬 PR 머지 뒤 `task_guard.py set UNITY-265 INTEGRATED --role integration`. 편집 허용 파일은 2-3 과 같다

## 10. 덧붙임 — 로그인 입력: 커서 풀기·입력칸 누름 표시 (UNITY-266, 2026-10-16 추가)

EC2 배포 로그인 실측 중 사용자 발견: 메인 씬 Play 뒤 로그인 씬에서 커서가 잠긴 채라 입력칸을 못 누름(Esc 로 풀면 됨), 입력칸을 눌러도 캐럿이 안 보여 눌렸는지 모름. 명세 `Specs/Login_Input_Feedback.md` 5장. **UNITY-266 이 VERIFIED 면 이 통합에 함께 넣는다** — 코드 PR #546(IMPLEMENTED 때 head `07ddbb4`). 착수 때 아직 검증 중이면 빼고 시작하되, **3장(2층)을 시작하기 전에 VERIFIED 가 되면 브레인이 알린다 — 그때 합친다**. S2 의 캐럿 원인 후보: 커서가 잠긴 채 누르면 UGUI 가 선택을 풀어 TMP 칸이 꺼진다 — 컴포넌트를 붙여 잠금을 풀면 캐럿 문제도 함께 사라질 수 있으니 **붙인 뒤 캐럿부터** 본다. 이 통합이 2-6 에서 `Login.unity` 를 어차피 바꾸므로 같이 한다.

- 코드 PR(`Assets/Jeong` — 사용자 채팅 승인 뒤 Claude 머지). 착수 때 `task_guard.py set UNITY-266 INTEGRATION_READY --role integration`
- `Login.unity` 의 늘 켜진 오브젝트(예: `Canvas`)에 `LoginInputFeedback` 하나(`fields` 비움 = 씬의 입력칸 전부)
- **캐럿 원인 확인(에디터)** — 명세 5장 순서대로. 씬 값으로 고치면 "사용자 확정값" 표와 별도로 "캐럿 원인·고친 값" 표에. 코드가 있어야 하면 고치지 말고 브레인에
- 2층(3장 #14 와 함께): 메인 씬 Play → 멈춤 → 로그인 씬 Play → Esc 없이 클릭·입력 · 캐럿 깜빡임 · 누른 칸 표시 · Tab 이동 · 회원가입 화면 칸
- 3층(4장 4번과 함께): 누름 표시 진하기(`focusColor` 알파 0 / 0.12 / 0.2), 캐럿 모습
- 씬 PR 머지 뒤 `task_guard.py set UNITY-266 INTEGRATED --role integration`

## 11. 덧붙임 — 효과음 다섯 자르기 (UNITY-267, 2026-10-16 추가)

3층 사용자 지적(문 소리 귀 아픔·효과음 반복·김) → 사용자 결정: 잘린 음원이 올 때까지 다섯 음원(끼익·문 소리·카메라·종이·열쇠)을 쓰는 칸을 비우고 커밋. 명세 `Specs/Sfx_Trim.md` 5장. **UNITY-267 이 VERIFIED 가 되면 브레인이 PR 번호·검증 head 를 알린다** — 이 통합이 아직 씬 PR 전이면 함께, 이미 머지했으면 작은 통합 하나로.

- 새 파일 `Assets/Jeong/Audio/Sfx/Sfx_Creak_Short.wav`·`Sfx_Door_Short.wav`·`Sfx_Camera_Short.wav`·`Sfx_Paper_Short.wav`·`Sfx_Key_Short.wav` 를 **비운 칸 표 그대로** 다시 연결(원본 끼익 → Creak, 문 소리 → Door, 카메라 → Camera, 종이 → Paper, 열쇠 → Key)
- 코드 PR 은 `Assets/Jeong` 이라 사용자 채팅 승인 뒤 Claude 머지. 착수 때 `task_guard.py set UNITY-267 INTEGRATION_READY --role integration`
- 3층: 사용자가 다시 들어 본다(문 열고 닫기·가구·줍기·금고)

## 12. 덧붙임 — 심문 채팅 효과음 (UNITY-268, 2026-10-16 추가)

3층 사용자 요청("채팅 보낼 때·AI 가 답할 때 말하는 듯한 효과음"). 명세 `Specs/Chat_Sfx.md` 4장. UNITY-267 S2 가 이어서 만든다. **VERIFIED 가 되면 브레인이 PR 번호·검증 head 를 알린다** — 씬 PR 전이면 함께, 뒤면 267 과 함께 작은 통합으로. `ChatManager.sendClip`·`replyClip` ← 새 음원 둘(`Assets/Jeong/Audio/Sfx/Sfx_ChatSend_Short`·`Sfx_ChatReply_Short`), `Assets/Jeong` 이라 사용자 채팅 승인 뒤 Claude 머지. 착수 때 `task_guard.py set UNITY-268 INTEGRATION_READY --role integration`.
