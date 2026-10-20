# 통합 보고: 잘린 효과음·누설 삐·채팅 효과음 연결 (UNITY-267·268)

- 지시: `Docs/Integration/Integration_2026-10-20_SfxChat.md`(#564)
- 세션: `[통합] 잘린 효과음·채팅 효과음 연결 (267·268)`, 2026-10-20, 메인 트리 + 에디터(UnityMCP `CrimeScene@8d79f934`)
- 결과: **UNITY-267·268 INTEGRATED**. 3층에서 착석·일어남 의자 소리(10-16 값)를 비움 — 부드러운 착석 소리는 브레인으로(UNITY-269)

## 1. 머지한 PR

| PR | 브랜치 | 검증 head | 머지 커밋 | 머지 |
|---|---|---|---|---|
| #558 `[Design] 효과음 다섯 자르기 — 첫 한 번만·크기 맞춤` | `feat/sfx-trim` | `af867c0` | `8799e08` | Claude (사용자 채팅 승인) |
| #559 `[Feat] 심문 채팅 효과음 — 보낼 때·답할 때` | `feat/chat-sfx` | `a86b929` | `22a64d4` | Claude (사용자 채팅 승인) |
| #566 `[Design] 잘린 효과음·누설 삐·채팅 효과음 연결` | `feat/sfx-chat-scene` | `6a1a492`(연결) + `94453fa`(사용자 확정값) | `920552f` | 사용자 직접 (`Assets/Main`) |

- 착수 조건: 267·268 VERIFIED(S3 `Reviews/2026-10-20_S3_SfxTrim_ChatSfx.md`), 원격 head = 지시서 해시, 메인 트리 `main`(MCP 줄·`wallet_01.mat` 재질 버전 잡음만)
- 범위: #558 `Assets/Jeong/Audio/`(WAV 다섯·`.meta`·폴더 `.meta` 둘) + S2 보고서, #559 `ChatManager.cs` +10 + WAV 둘·`.meta` + S2 보고서. 머지 뒤 에디터 컴파일 에러 0, 새 음원 일곱 Import 확인(길이 Door 0.54·Camera 0.43·Paper 0.87·Key 1.87·LeakBeep 1.20·ChatSend 0.64·ChatReply 1.40초)

## 2. 연결한 칸

| 곳 | 칸 | 값(`Assets/Jeong/Audio/Sfx/`) |
|---|---|---|
| `RoomDoor` 다섯 (`Field.prefab`) | `openClip` / `closeClip` | `Sfx_Door_Short` / `Sfx_Door_Short` |
| `ZoneDoor` 현장 출구 (`Field.prefab`) | `useClip` | `Sfx_Door_Short` |
| `ZoneDoor` 오프닝 사무실 출구 (`Main_Scene` 덮어쓰기 — `Office Room.prefab` 은 그대로) | `useClip` | `Sfx_Door_Short` |
| `EvidencePickup` 25 (`Field.prefab`, 팀원 방 14 는 중첩 인스턴스 덮어쓰기) | `pickupClip` | `Sfx_Camera_Short` |
| `FieldInteractable` 문·서랍·액자 20 (Move·Rotate) | `openClip` / `closeClip` | `Sfx_Door_Short` / `Sfx_Door_Short` |
| `FieldInteractable` 금고 (`Room_room_panel/Furniture/Safe/Door`) | `openClip` / `closeClip` | `Sfx_Key_Short` / `Sfx_Door_Short` |
| `FieldInteractable` 들여다보기·뒤지기 16 (`motion` None — 침대 밑·책상 밑·벤치·선반·쓰레기통·가방·서류 더미·책장) | `openClip` | `Sfx_Paper_Short` (닫기 없음) |
| `Inter_UI` (`Main_Scene`) | `leakClip` | `Sfx_LeakBeep_Twice` (`LeakAudio` 볼륨 0.5 그대로) |
| `ChatManager` (`Main_Scene` — `GameManager` 인스턴스 덮어쓰기) | `sendClip` / `replyClip` | `Sfx_ChatSend_Short` / `Sfx_ChatReply_Short` |

- 이미 값이 있던 칸(짐 보관소 캐리어 둘·상자 `openClip`·`closeClip`, 대기실 치우기 셋 `openClip` — 의자 끄는 소리)은 그대로
- 끼익 칸은 지시서 1장대로 `Sfx_Door_Short` — 명세 `Specs/Sfx_Trim.md` 1번(`Sfx_Creak_Short`)은 만들지 않았다(사용자 "아예 쓰지마")
- `Field.prefab` diff 는 음원 참조만: 문 52·카메라 25·종이 16·열쇠 1 줄(직접 칸 46 + 중첩 덮어쓰기 48)

**빈 칸 확인 표 (`Field.prefab`, 머지본 `920552f`)**

| 방 | 증거 | `pickupClip` 있음 | `FieldInteractable` | `openClip` 있음 | 움직이는 가구(Move·Rotate) | `closeClip` 있음 |
|---|---|---|---|---|---|---|
| 짐 보관소 | 6 | 6 | 10 | 10 | 8 | 8 |
| 숙소 | 6 | 6 | 11 | 11 | 8 | 8 |
| 대기실 | 5 | 5 | 9 | 9 | 3(치우기) | 0 |
| 심사 사무실 | 3 | 3 | 6 | 6 | 6 | 6 |
| 프레스룸 | 3 | 3 | 7 | 7 | 2 | 2 |
| 복도 입구 탁자(감정서) | 2 | 2 | — | — | — | — |
| 합계 | **25** | **25** | **43** | **43** | 27 | **24** |

- `closeClip` 이 없는 3 은 대기실 치우기(사라지는 가구 — 10-16 과 같음)
- 음원별: `openClip` 문 20·종이 16·열쇠 1·의자 6, `closeClip` 문 21·의자 3
- 원본 긴 음원 여섯(`끼익 소리_383815`·`문 소리_369622`·`카메라 돌아가는 소리_826896`·`열쇠 소리_387714`·`종이 넘기는 소리_248045`·`심박수_485804`)은 씬·프리팹 참조 0. `의자 끄는 소리_649068` 은 `Field.prefab`(가구 밀기·치우기)에만 남는다

## 3. 2층 확인 (통합 혼자)

키를 넣을 수 없어 같은 코드 경로를 메서드로 불렀다(`ZoneDoor.Go`·`RoomDoor.Open/Close`·`FieldInteractable.Operate`·`EvidenceState.Acquire` 콜백의 `Sfx.Play(pickupClip)`·`ChatManager.OnClickSend`·`Inter_UI.PlayLeakCue`). 소리는 `@AudioSystem/SFX_Source`·`UI_Source`·`InterUI/LeakAudio` 의 `isPlaying` 시작·끝을 **PlayerLoop `Update` 에 끼운 기록기**로 프레임마다 쟀다(`EditorApplication.update` 는 에디터가 뒤에 있으면 띄엄띄엄 돌아 길이가 틀린다). 잰 길이는 음원 길이 + 0.1~0.2초(프레임 간격·출력 버퍼).

| # | 확인 | 결과 |
|---|---|---|
| 1 | 방 문 열림·닫힘, 출구 문 | 짐 보관소 문 닫기 0.66초, 숙소 문 닫기·열기(0.8초 사이로 겹침) 0.91초, 오프닝 사무실 출구·현장 출구 각 한 번(현장 출구 0.54초) — 통과 |
| 2 | 증거 줍기 | `phone_forensics` 실서버 획득 성공 콜백 뒤 찰칵 0.67초 한 번 — 통과 |
| 3 | 서랍·문·금고·침대 밑 | 숙소 서랍 열기 0.65·닫기 0.65, 금고 열기 1.98(열쇠 1.87)·닫기 0.69, 침대 밑 1.02(종이 0.87) — 통과 |
| 4 | 누설 `PlayLeakCue()` | 판 배경 빨강 정점 **0.29·0.89초**, 1.21초에 원래 색, `LeakAudio` 0~1.21초. 음원 0.05초 RMS 정점 **0.30·0.90초** → 번쩍 두 번과 삐 두 번이 맞물리고 1.2초 뒤 조용 — 통과(관찰 O1) |
| 5 | 질문 보내기 → 답 | 보낼 때 0.63초(타닥), 서버 답 1.45초 뒤 1.40초(타자기) 한 번씩. 용의자를 바꿨다 돌아오기(`SetCurrentSuspect`) — 말풍선 2개 다시 그림, 소리 없음 — 통과 |
| 6 | 콘솔 | 에러 0 — 통과 |

- 서버 상태: 2층 획득 `phone_forensics` 1개, 한미녀 질문 2개(2층·3층). `/api/inventory/reset` 은 부르지 않았다 — 실서버 초기화는 사용자 승인 뒤(메모리)이고, 다음 새 게임 시작(GUEST·로그인)이 획득·질문을 비운다. 내일(10-21) 관통 QA 는 로그인부터라 함께 비워진다

## 4. 3층 — 사용자 답 · 확정값

통합이 Play 를 돌려 순서대로 소리를 내고(PlayerLoop 진행기 19단계, 단계마다 콘솔 `[3층]` 줄) 사용자가 들었다: ① 사무실 출구 → 방 문 닫기·열기 → 서랍 → 옷장 문 → 액자 → 금고(열쇠·닫기) → 침대 밑 → 현장 출구 ② 심문실 착석 뒤 누설 두 번 ③ 질문 보내기·답.

| 항목 | 사용자 | 반영 |
|---|---|---|
| ① 문 소리(끼익 대신) | **"다 괜찮아"** | 그대로 |
| ② 누설 번쩍 + 삐 두 번 | **"다 괜찮아"** | 그대로 |
| ③ 채팅 보낼 때·답할 때 | **"다 괜찮아"** | 그대로 |
| 착석 의자 소리(10-16 값, 이번 칸 아님) | "의자 착석소리인가? 드르륵 소리나는건 좀 별로야. 아니면 화면하고 같이 봐야할거같아" → Game 창을 앞으로 띄워 착석만 다시 → **"별로네 확실히. 일단 소리가 너무 크고 우리 앉는 애니메이션에 비해 너무 거칠어"** → **"착석·일어남 의자 소리 세 칸 비워. 부드러운 착석 소리는 브레인에 넘겨"** | 세 칸 비움(아래), 브레인에 넘김(5장) |

**사용자 확정값 (값만 — 코드·새 파일 없음, 커밋 `94453fa` = 검증된 연결 커밋 `6a1a492` 뒤에 더한 값 전용 커밋)**

| 파일 | 칸 | 전 | 후 |
|---|---|---|---|
| `Main_Scene.unity` | `Inter_Manager.playerSitClip` (`GameManager/InterrogationManager`) | `3_SFX/의자 끄는 소리_649068` | 비움 |
| `Main_Scene.unity` | `SuspectEntrance` 다섯 `sitClip`·`standClip` (`InterragationRoom/INTERACTION/<용의자>`) | `3_SFX/의자 끄는 소리_649068` | 비움 |

- 크기 칸이 없어(`Sfx.Play(clip)` 음량 1 — 효과음 소스 전체 음량을 내리면 다른 효과음도 작아진다) 줄이기는 못 하고, `3_SFX` 에 다른 의자 소리가 없어 바꾸기도 못 해 비우기만 이 자리에서 했다
- 고친 뒤 확인: Unity 테스트는 EditMode·PlayMode 0개(프로젝트에 없음 — 루트 노드만), 컴파일 에러 0, 씬을 디스크에서 다시 불러 의자 칸 0·채팅 칸 연결 확인. 현장 캐리어·상자 밀기·대기실 치우기의 같은 소리는 그대로

## 5. 브레인에 넘긴 것

- **부드러운 착석 소리** — 새 음원(짧고 작은 의자 앉는 소리)이 필요. 브레인이 `Specs/Sit_Sfx_Soft.md`(UNITY-269)로 받았다. 연결할 때 `SuspectEntrance` 칸은 `InterragationRoom` 프리팹 인스턴스에 **씬에서 추가된 컴포넌트**라(프리팹 대응 없음) 씬 값을 바로 바꾸면 된다(관찰 O3)

## 6. 관찰

- **O1 누설 번쩍은 부른 프레임의 간격에 민감하다.** `LeakFlashRoutine` 은 `unscaledDeltaTime` 을 더하므로, 부르는 프레임 직전에 0.6초 넘는 멈춤이 있으면 첫 주기를 건너뛰어 번쩍이 한 번만 보인다. 2층 첫 시도에서 `execute_code` 컴파일로 그 프레임 간격이 0.81초여서 이렇게 보였고, 게임 프레임 안에서 부르면 정상(위 #4). 게임에서는 채팅 응답 콜백(평범한 프레임)에서 부르므로 영향 없음 — 녹화 중 큰 끊김이 겹칠 때만 해당. 조치 없음
- **O2 3층 '함께 볼 때'는 Game 창을 먼저 앞으로.** 첫 회는 Scene 창이 앞이라 사용자가 화면과 소리를 대조할 수 없었다 → `EditorApplication.ExecuteMenuItem("Window/General/Game")` 뒤 다시
- **O3** `SuspectEntrance` 다섯은 `InterragationRoom` 인스턴스에 씬에서 추가된 컴포넌트다(`GetCorrespondingObjectFromSource` null — 10-16 보고의 "인스턴스 덮어쓰기"는 정확히는 추가 컴포넌트의 씬 값)
- 씬 잡음(스크롤바 `m_Value`·`m_Size`, URP `UniversalAdditionalLightData` 추가 셋, 앵커 소수점)은 커밋에서 걸러 `git apply --cached`, 남은 것은 백업 뒤 `git restore`

## 7. 정리 결과

지우기 직전에 `git worktree list`(브랜치)·`list_sessions`(그 폴더를 cwd 로 쓰는 열린 세션 없음)·각 워크트리 `git status`(커밋 안 된 파일 없음)를 다시 확인했다.

| 대상 | 결과 |
|---|---|
| 워크트리 `s2-sfx-trim`·`s3-sfx-chat`·`s2-furniture-close`·`s3-furniture-close`·`s2-login-input`·`s3-unity-266`·`brain-presentation-1015` | `git worktree remove` 일곱 모두 성공, 빈 폴더 없음 |
| 원격 `feat/sfx-trim`·`feat/chat-sfx`·`feat/sfx-chat-scene` | 삭제 |
| 로컬 머지된 브랜치 22 (`feat/sfx-trim`·`feat/chat-sfx`·`feat/sfx-chat-scene`·`feat/field-furniture-close`·`feat/login-input-feedback`·`worktree-s2-sfx-trim`·`worktree-s3-sfx-chat`·`worktree-s2-furniture-close`·`worktree-s3-furniture-close`·`worktree-s2-login-input`·`worktree-s3-unity-266`·`worktree-brain-presentation-1015`·`worktree-brain-presentation-1013`·`worktree-docs-interrogation-room`·`worktree-agent-*` 셋·`docs/s3-forensics`·`docs/s3-helper-dialogue`·`feat/unity-242-interrogation-room-ops`·`fix/helper-dialogue-asset-guard`·`fix/unity-240-inventory-columns`) | `git branch -d` 삭제 |

- **지우지 않은 것**: 이 세션의 메인 트리, 브레인 워크트리 `brain-presentation-1016`(+ 브랜치 `worktree-brain-presentation-1016`), 돌고 있는 `[S2] 부드러운 착석 소리`의 `s2-sit-sfx`(잠김), 머지되지 않은 로컬 브랜치 `chore/room-stay-cleanup`·`claude/cranky-yonath-149377`·`design/room-stay-from-481`·`pr481`(지시서 목록 밖)
- 다음 라운드 통합 정리 목록 후보: 이 통합 세션의 docs 브랜치 `docs/sfx-chat-report`(이 보고서 PR 머지 뒤 원격·로컬), `s2-sit-sfx`(UNITY-269 끝난 뒤)

## 문서 영향

이 PR 에서 고친 정본(지시서 편집 허용):

- `202_interrogation.md` — `Inter_Manager`·`SuspectEntrance` 착석 소리 씬 값 비움(3층), `Inter_UI.leakClip` = `Sfx_LeakBeep_Twice`(번쩍과 맞물림 실측), `ChatManager` 채팅 효과음 `sendClip`·`replyClip`(동작·씬 값·API 칸), `ZoneDoor`·`FieldInteractable`·`EvidencePickup`·`RoomDoor` 씬 값 "UNITY-267 대기" → 잘린 음원
- `205_audio_sequence.md` — 효과음은 잘린 판 `Assets/Jeong/Audio/Sfx/`, 원본 여섯 참조 없음·끼익 안 씀, 의자 소리는 가구 밀기에만
- `Specs/Sound_Hookup.md` — 4장 표 "소리 제안" → 2026-10-20 씬 값, 통합 반영 단락

편집 허용 밖이라 고치지 않은 것(브레인 몫):

- `100_game_design.md` 178행 — "소리(삐–삐 두 번)는 UNITY-267 음원을 기다린다 — 그때까지 소리 없이 번쩍만" → 이제 삐 두 번이 난다
- `Specs/Leak_Cue.md` 48·69행 — `leakClip` 제안 `심박수_485804` / 10-16 비움 → `Sfx_LeakBeep_Twice`
- `Specs/Sfx_Trim.md` 1번(`Sfx_Creak_Short`)·46행 칸 표 — 끼익 대신 `Sfx_Door_Short` 로 대체됨(지시서 1장, S3 O1)
- `Planning/남은작업_2026-10-27.md` 70·71행 — 267·268 INTEGRATED(#566 `920552f`), 착석 의자 소리 비움 → UNITY-269

## Jira

갱신하지 않음(사용자 요청 때만).
