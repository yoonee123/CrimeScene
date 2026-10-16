# S3 검증 보고: 사운드 붙이기 — 구역별 BGM·환경음, 효과음 (UNITY-261)

- 작성: `[S3]` 세션, 2026-10-16
- 대상: PR #517 `feat/unity-261-sound` — **검증 head `9a3d0c82a7179af09cf3d358e91655b467f51be3`**(`gh pr view 517 --json headRefOid` 와 같음, 보고서 쓰기 직전에 다시 확인해도 같음). 분기점 `7012efb`
- 입력: 명세 `Docs/Specs/Sound_Hookup.md`(origin/main `ab1e079` — #515 + 정정 #518 의 8-1 장. 이후 main `7205279` 까지 이 명세는 바뀌지 않음), S2 보고서 `Docs/Reviews/2026-10-16_S2_SoundHookup.md`(PR 브랜치). 참고 `AudioManager`(채연주)·`HelperDialogueTrigger`(김서연)·`GameFlowManager`·`RoundState`·`RoundBreakPanel`·`Inter_Manager`·`SuspectEntrance`·`EndingPlayer`·`GameRestart`·`DemoSkip`·`ScreenFader`·`Field.prefab`·`Player_Field.prefab`·`Main_Scene`, `Docs/Planning/시연영상_대본.md`
- 방법: ① 워크트리에서 head 를 detached 로 체크아웃해 배치모드 컴파일 ② 분기점 대비 diff 를 줄 단위로 읽고 S2 2장 폴백 표와 대조 ③ 게임 흐름의 전환 간격을 코드·기록으로 따짐(4번) ④ **저장소 밖 스크래치 Unity 프로젝트 PlayMode** — S2 가 만든 시험 프로젝트를 복사하고(실제 `AudioManager`·`GameFlowManager`·`RoundState` 사본과 이번 세 파일이 저장소와 같은지 `diff` 로 먼저 확인) S3 시험 10개를 더함(3장)
- 브레인이 이미 정한 것(결함으로 잡지 않음): `FieldInteractable.closeClip` 없음, 쉬는 시간 칸이 비면 심문실 음원 유지, 시간 정지 때 바꾸기를 미루고 페이드 없이, `Ambience_Source` 연결·playOnAwake 끄기는 통합 몫
- **재확인(head `4912fd1`, AudioManager 최소 수정): 7장 — 통과.** 1~6장은 `9a3d0c8` 시점 기록이라 고치지 않았다(F1·F2 는 7장에서 닫힘)

## 판정: **통과**

명세 3장(`GameAudio`)·4장(`Sfx`·`UiClickSound`·기존 다섯 스크립트의 소리 칸)이 모두 구현돼 있다. 컴파일 `error CS` 0·Tundra success. **새 칸이 모두 빈 지금 `Main_Scene` 에서 기존 스크립트 동작은 main 과 같다** — 더한 것은 칸 선언과 `Sfx.Play` 한 줄씩(+`ZoneDoor` 의 함수 끝 `return` 하나, `FieldInteractable` 의 `if` → `else if` 하나)뿐이고 상태 변경 순서는 그대로다. 범위는 `Assets/Jeong/Scripts/` 의 스크립트(+Unity 기본 `.meta` 셋)·S2 보고서뿐, #516 과 파일이 겹치지 않고 최신 main 과 충돌하지 않는다. 스크래치 PlayMode **20 / 20 통과**(S2 10 + S3 10).

**4번 결론 — `AudioManager` 볼륨 문제는 평소 플레이에서는 사실상 걸리지 않고, 발표 녹화 대본의 F9 경로에서는 걸린다.** BGM 요청 두 번 사이가 페이드 창(재생 중 곡 바꾸기 3초, 조용할 때 켜기·끄기 1.5초)보다 짧으면 볼륨 기준이 줄어든 채 남는다(예 0.35 → **0.117**). 줄어든 기준은 `AudioManager`(DontDestroyOnLoad)에 남아 **다시 하기로도 돌아오지 않고**, Play(앱)를 다시 시작해야 돌아온다. 쉬는 시간 1.5초 안에 2라운드를 시작하면 **2라운드 내내 쉬는 시간 곡**이 나온다. 평소 흐름은 쉬는 시간·종료 화면이 용의자 퇴장(기록 약 6~10초) 뒤에야 열려 간격이 창보다 훨씬 길다. 녹화 대본 8번(실패 엔딩: 다시 하기 → 현장 F9 → 1라운드 F9)은 심문실에 들어서자마자 F9 를 누르면 3초 안이고, 4번·6번도 화면이 열리자마자 누르면 걸린다(2장).

발견은 **F1 중간**(위 4번 — 원인은 `AudioManager`, 이 PR 의 명세 위반은 아님), **F2 낮음**(현장 진입 안내는 들어서자마자가 아니라 첫 걸음에 걸려, 보통은 페이드가 대사 8초 동안 중간 볼륨에 멈춘다 — S2 4-1 전제와 다름), 범위 밖 관찰 **O1**(대사 중 F9 를 누르면 `timeScale 0` 이 남음, 코드 읽기만)이다. 고칠지·어디서 고칠지는 브레인 판단(4장).

## 1. 확인 표 (꼭 볼 것 1~6)

| # | 볼 것 | 결과 | 근거 |
|---|---|---|---|
| 1 | 컴파일 | **통과** | 띄우기 전 `df -h /c` 여유 **116 GB**(끝난 뒤 112 GB). `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치>/compile_517.log` 를 `Start-Process` + `Wait-Process` 로 끝까지 → 워크트리에 `Library` 가 없어 전체 임포트: `Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)` → `*** Tundra build success (13.47 seconds), 601 items updated, 652 evaluated` → `Exiting batchmode successfully now!`, return code 0. **`error CS` 0**. `Assembly-CSharp.rsp` 에 `GameAudio.cs`·`Sfx.cs`·`UiClickSound.cs` 셋 다 있음. 바꾼 여섯 파일 이름이 들어간 `warning CS` 0. 같은 이름의 클래스(`Sfx`·`GameAudio`·`UiClickSound`)는 저장소에 이 셋뿐. 임포트가 바꾼 무관한 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` |
| 2 | 폴백(새 칸 빈 지금 씬 = main) | **통과** | 아래 1-2 표. 새 컴포넌트 둘은 씬·프리팹 어디에도 붙어 있지 않다. `Sfx.Play`·`Sfx.PlayUI` 는 첫 줄 `if (clip == null) return;`(`Sfx.cs:26`·`:52`), `UiClickSound.HookButtons` 는 `if (clickClip == null) return;`(`:48`) — 리스너를 하나도 더하지 않는다. `GameAudio` 는 BGM 칸 넷·환경음 칸 넷이 모두 비면 `AudioManager` 를 한 번도 부르지 않는다(`GameAudio.cs:195~197`). S2 시험 A·G·H 재실행 통과 |
| 3 | `GameAudio` | **통과**(F2 참고) | 구역·단계: `OnZoneChanged` 와 `RoundState.OnPhaseChanged`·`OnChanged` 구독(`:120~153`) → 예약만(`:169~182`) → `Update` 에서 `Apply`(`:97~107`). `ResolveClips`(`:236~271`) — Opening·Field·Interrogation(쉬는 시간·종료면 break 칸, 비면 심문실 칸)·Ending(둘 다 null = 끔)·None/Title 은 손대지 않음. 같은 클립 다시 요청 안 함(`:284`·`:305`). 시험 S3 V0(실제 페이드 1.5초, 간격 3.5초): 심문실 → 쉬는 시간 → 2라운드 → Final → 엔딩(끔, 볼륨 0.35 복원) → 다시 하기 → 현장, BGM 볼륨 내내 0.350. **시간 정지**: `Update` 가 `Time.timeScale <= 0` 이면 미룸을 끝내고 `fade = 0`(`:102`·`:216~217`) — S2 시험 D·I 통과. 단 현장 진입 안내가 실제로 언제 시간을 멈추는지는 S2 전제와 다르다(F2). **다시 하기**: `GameRestart.Succeed` 가 `SceneManager.LoadScene`(`GameRestart.cs:239`·`:245`) → `GameAudio` 는 `GameManager` 와 함께 파괴, `OnDisable` 에서 셋 다 해제(`:85~89`, `:155~166`). S2 시험 E(옛 관리자 구독 0, 새 관리자 1·`OnChanged` 1·`OnPhaseChanged` 1) 통과, S3 V0~V3 의 다시 하기 흉내도 새 `GameAudio` 가 오프닝·현장 음원으로 바꿈. **관리자 없는 씬**: `GameFlowManager` 가 없으면 `Apply` 첫 줄에서 돌아가 경고도 없음(`:193`), `AudioManager` 만 없으면 경고 한 번(`:204~213`). **예외**: 구독 처리는 플래그만 바꾸고, `Apply` 전체와 `AudioManager` 호출 둘이 `try/catch`(`:191~232`, `:289~298`, `:310~319`) — S2 시험 F(뒤 구독자도 전환 받음) 통과. `AudioManager` 를 부르는 다른 코드는 저장소에 없다(`grep PlayBGM\|StopBGM\|PlayAmbience\|StopAmbience\|PlaySFX\|PlayUISound`), 같은 꼴의 `AudioSystem`(채연주)은 씬·프리팹 어디에도 붙어 있지 않다, `AudioManager` 는 `Main_Scene` 에만 있다(로그인 씬에 없음 — 싱글턴이 바뀌지 않음) |
| 4 | `AudioManager` 볼륨 문제가 실제 흐름에서 걸리는가 | **걸린다 — 녹화 대본 F9 경로**(평소 플레이는 사실상 아님) | 2장 |
| 5 | `UiClickSound` | **통과** | `GetComponentsInChildren<Button>(true)`(꺼진 것 포함, `:50`), `exclude` 참조 비교(`:68~78`), 이미 붙인 버튼은 `hooked.Contains` 로 건너뜀(`:55`) — 다시 켜질 때 두 번 붙지 않음, 겹친 `UiClickSound` 는 가까운 쪽이 맡음(`:58`), `OnDestroy` 에서 떼어 냄(`:37~44`), 소리는 `Sfx.PlayUI` → `AudioManager.PlayUISound`(UI 소스, `:82`). 버튼의 원래 리스너 뒤에 붙고 `interactable == false` 면 `onClick` 자체가 안 불린다. 패널을 끄거나 씬을 다시 부르는 버튼이어도 재생은 DontDestroyOnLoad 쪽이라 끊기지 않음. S2 시험 H 재실행 통과 |
| 6 | 범위·겹침·충돌 | **통과** | `git diff --name-only origin/main...9a3d0c8` 에서 `Assets/Jeong/Scripts/` 와 S2 보고서 밖 파일 0. 팀원 폴더·`AudioManager`·`.unity`·`.prefab`·`Server/`·`Packages`·`ProjectSettings` 0. `.meta` 셋은 `MonoImporter` 기본값(뒤 공백 세 줄은 Unity 기본 형식), guid 셋 저장소에서 유일. `.cs` 는 저장소 기준 LF(`i/lf`). #516(head `30ee1d9`)의 파일 `ChatManager.cs`·`Inter_UI.cs`·`2026-10-16_S2_LeakCue.md` 와 **겹침 0**(`comm -12`). `git merge-tree --write-tree origin/main 9a3d0c8` → 트리 `0caf602…`, 충돌 0 |

### 1-2. 기존 스크립트 diff 줄 단위 대조 (분기점 `7012efb` → `9a3d0c8`)

| 파일 | 더한 것 | 상태 변경 순서 | 빈 칸일 때 |
|---|---|---|---|
| `RoomDoor.cs` | 칸 둘(`:47~52`), `Open` 의 `if (!targetOpen)` 안 `SetBlocker(false)` 뒤 `if (!instant) Sfx.Play(openClip);`(`:182`), `TryBeginPendingClose` 의 `if (closePendingInstant) SnapLeaf();` 에 `else Sfx.Play(closeClip);`(`:230`) | `closePending`·`targetOpen`·`SetBlocker`·`SnapLeaf`·`closePendingInstant = false` 순서 그대로 | `Sfx.Play(null)` 즉시 반환 |
| `ZoneDoor.cs` | 칸 하나(`:46~48`), 페이더 없을 때 `atBlack()` 앞 `Sfx.Play(useClip);`(`:189`), `FadeOutIn` 실패 분기 끝 `return;`(`:198`) + 성공 뒤 `Sfx.Play(useClip);`(`:201`) | 실패 분기의 `return` 은 함수 끝이라 main 과 같은 흐름. `FadeOutIn` 이 `atBlack` 을 같은 프레임에 불러 문이 꺼져도 `Sfx` 는 정적이라 무관 | 그대로 |
| `SuspectEntrance.cs` | 칸 둘(`:58~63`), `animator.SetBool("isSitting", true)` 뒤 `Sfx.Play(sitClip);`(`:320`), `LeaveChairRoutine` 의 `SetUpperBodyLayerWeight(0f)` 뒤 `if (wasSeated) Sfx.Play(standClip);`(`:378`, `wasSeated` 는 기존 인자) | 코루틴 안 상태 줄 사이에 끼웠고 `Sfx` 는 예외를 내지 않아 코루틴이 끊기지 않음 | 그대로 |
| `Inter_Manager.cs` | 칸 하나(`:26~28`), `// 1-2. 착석 연출` 아래 `elapsed = 0f;` 앞 `Sfx.Play(playerSitClip);`(`:400`) | 그대로 | 그대로 |
| `EvidencePickup.cs` | 칸 하나(`:26~28`), 성공 콜백 `if (ok)` 안 첫 줄 `Sfx.Play(pickupClip);`(`:184`) | 이어지는 `SetPromptVisible(false)`·`SetActive(false)` 그대로 | 그대로 |
| `FieldInteractable.cs` | 칸 하나(`openClip`, `:154~155`), 툴팁 한 줄 수정, `if (sfx != null)` → `if (openClip != null) { Sfx.Play(openClip); } else if (sfx != null)`(`:300~309`) | 소리는 움직임 시작 뒤 같은 자리 | `openClip` 이 비면 기존 `sfx` 경로 그대로(그 칸도 지금 프리팹·씬에서 빔 — S2 확인) |

## 2. 4번 — `AudioManager` 볼륨 문제가 실제 흐름에서 걸리는가

### 2-1. 어느 간격이면 걸리나 (`Assets/Yeonju/AudioManager.cs`)

| 앞 요청 | 창 | 창 안에 다음 BGM 요청이 오면 |
|---|---|---|
| `PlayBGM(새 곡)` — 다른 곡이 재생 중 | **3.0초**(줄이기 `fadeSeconds` + 키우기 `fadeSeconds`) | 줄이기 중(0~1.5초)에 **이전 곡**으로 되돌리는 요청 → `:38` `bgmSource.clip == clip && isPlaying` 이 참(아직 이전 곡)이라 조기 반환 → 진행 중인 코루틴이 새 곡으로 마저 바꿈 → **요청과 다른 곡이 계속 나옴**(`GameAudio` 는 요청한 곡으로 기억해 다시 부르지 않음). 그 밖 → 그때의 볼륨이 새 기준(`:46`) → 키우기가 그 값까지만(`:66`·`:70`) → **계속 작음**(0 이었으면 0.5 로 튐) |
| `PlayBGM` — 조용할 때 | **1.5초**(키우기) | 위와 같이 기준이 줄어듦 |
| `StopBGM` | **1.5초** | 끄기 페이드의 시작 볼륨으로 복원(`:153`·`:160`) → 줄어든 볼륨이 기준으로 남음 |

- 줄어든 기준은 다음 요청마다 "그때 볼륨" 으로 이어져 **돌아오지 않는다**. `AudioManager` 는 DontDestroyOnLoad 라 **다시 하기(씬 다시 부르기) 뒤에도 남는다** — Play·앱을 다시 시작해야 인스펙터 값으로 돌아온다
- 환경음은 키우기 목표가 0.4 고정(`:113`·`:117`)이라 다음 `PlayAmbience` 때 0.4 로 돌아온다(대신 인스펙터 0.3 이 무시 — S2 5-2 ③)
- 페이드는 `Time.deltaTime`(최대 `maximumDeltaTime` 0.333초로 잘림)이라 씬 로드 멈춤도 게임 시간으로는 짧게 센다

### 2-2. 흐름별 간격 (명세 6장 제안 배치: 오프닝 BGM 없음·현장·심문실·쉬는 시간 곡·엔딩 끔)

| 두 요청 | 창 | 평소 플레이 | 발표 녹화(`시연영상_대본.md`) |
|---|---|---|---|
| 시작(오프닝 BGM 끄기 — `BGM_Source` 는 클립 없음·playOnAwake 0) → 현장 켜기 | 1.5 | 오프닝 독백 약 28초 + 전화(흐름 플레이 보고 #519) — 안 걸림 | 같음 |
| 현장 켜기 → 심문실 | 1.5(진입 안내로 멈췄으면 대사 뒤 남은 시간) | 방 조사 수 분 — 안 걸림 | 대본 2: 증거 6개 다 줍고 F9 — 안 걸림. **대본 8 "현장 F9"**: 진입 안내(8초) 끝나자마자 누르면 남은 페이드 안 → **걸림**, 대사 중에 누르면 O1 |
| 심문실 들어서기(현장 곡 → 심문실 곡) → 쉬는 시간 | 3.0 | 착석·용의자 호출·질문 — 안 걸림 | **대본 8 "1라운드 F9"**: 들어서자마자(화면 밝아짐 0.4초 + 응답) 누르면 3초 안 → **걸림**(V4 와 같은 꼴: 0.5초 뒤 바꾸면 0.117) |
| 쉬는 시간(심문실 곡 → 쉬는 곡) → 2라운드 | 3.0 | 마지막 답 → ESC 또는 4초(`autoDismissDelay`) → 용의자 퇴장(일어나기 약 1.75초 + 걷기 약 15 m ÷ 2 m/s + 회전 1초 — `Reviews/2026-09-10_Integration_round2.md:75`, `2026-10-07_Integration_InterrogationRoomOPS.md:93`) → 그 뒤에야 화면(`RoundBreakPanel.CanAutoOpen`) — 안 걸림 | 대본 4: F8 로 셋째 용의자를 보낸 뒤 좌석 대기에서 F9 → 화면이 **바로** 열림(앉은 용의자 없음) → "보고서 보여 주고" 2라운드 시작. 3초 넘게 보여 주면 안 걸림, **3초 안에 누르면 걸림**(V1) |
| 2라운드 → Final(심문실 곡 → 쉬는 곡) → 엔딩 끄기 | 3.0 | 퇴장 뒤 화면 → 지목하기·고르기·확인 + 응답 + 결과 문구 2초(`accuseResultDelay`) — 안 걸림 | 대본 6: F9 → 화면 바로 → 지목 세 번 + 응답 + 2초. 세 번 누르기·응답이 1초 안이면 3초 안 → **경계**(V2 2.7초 → 0.280) |
| 엔딩 끄기 → 다시 하기 뒤 오프닝 끄기 | 1.5(게임 시간) | 영상 건너뛰기 + 다시 하기 + 서버 초기화 6번 + 씬 로드가 1초 안이면 걸림(V3 0.8초 → 0.163) — 드묾 | 대본 7 → 8: 성공 영상 뒤 다시 하기 — 영상을 보면 안 걸림 |

- 대본 6 이 경계에 걸리거나 8 이 걸리면 그 뒤 녹화 전부(다시 하기를 거쳐도)의 BGM 이 작다 — 8 은 "따로 녹화해 이어 붙임" 이라 성공 쪽과 볼륨이 달라질 수 있다
- S2 보고서 4-2 의 "서로 다른 곡 사이를 페이드 시간(1.5초 × 2) 안에 오가는 것은 … 지금 흐름에서는 생기지 않는다" 는 평소 플레이에만 맞다

### 2-3. 스크래치 측정 (실제 `AudioManager` 사본, BGM 인스펙터 0.35·환경음 0.3, `fadeSeconds` 1.5)

| 시험 | 순서 | 결과 |
|---|---|---|
| V0 대조군 | 심문실 → 3.5초 → 쉬는 시간 → 3.5초 → 2라운드 → 3.5초 → Final → 3.5초 → 엔딩 → 다시 하기 → 현장 | BGM 볼륨 내내 **0.350**, 엔딩에서 꺼지고 복원 |
| V1a | 쉬는 시간 **1.0초** 뒤 2라운드 | 2라운드 3.5초 뒤 **`quiet`(쉬는 곡) 0.350 재생, `GameAudio` 요청은 `inter`** — 2라운드 내내 쉬는 시간 곡. Final 에서도 그대로(같은 곡) |
| V1b | 쉬는 시간 **2.0초** 뒤 2라운드 | 2라운드 `inter` **0.117** → Final 0.117 → 다시 하기 뒤 현장 **0.117** |
| V1c | 쉬는 시간 **2.9초** 뒤 2라운드 | 0.327 → 다시 하기 뒤 0.327 |
| V2a | Final **2.7초** 뒤 엔딩 | 끈 뒤 복원 **0.280** → 다시 하기 뒤 현장 0.280 → 심문실 0.280 |
| V2b | Final **3.2초** 뒤 엔딩 | 0.350 그대로 |
| V3a | 엔딩 **0.8초** 뒤 다시 하기 | BGM 0.163 → 현장 **0.163**. 환경음은 0.121 에서 다시 0.4 로 키우는 중(돌아옴) |
| V3b | 엔딩 **1.6초** 뒤 다시 하기 | 0.350 그대로 |
| V4 | 오프닝 2초 → 현장 **0.5초** → 심문실 | 오프닝 환경음 **0.400**(인스펙터 0.3 무시 — ③), 심문실 BGM **0.117**(조용할 때 켜기 1.5초 창 안), 환경음 0.400(돌아옴) |

### 2-4. 고치는 길 (브레인 판단 — S3 는 고치지 않는다)

- (가) **`AudioManager` 최소 수정**(채연주, 바인딩 3-1 절차): `Awake` 에서 소스별 기준 볼륨을 기억해 키우기 목표(`:66`·`:70`·`:113`·`:117`)와 끄기 복원(`:160`)에 쓴다 + 조기 반환(`:38`·`:87`)을 `bgmSource.clip` 이 아니라 마지막 요청 곡(끄면 비움)과 비교한다. 선택으로 `Time.unscaledDeltaTime`(`:51`·`:64`·`:99`·`:111`·`:154`, S2 5-2 ①) — 그러면 F2 도 사라진다. ③(환경음 0.4 고정)도 같이 풀려 3층에서 환경음 크기를 인스펙터로 정할 수 있다(지금 0.4 → 인스펙터 0.3 으로 소리가 바뀜)
- (나) **`GameAudio` 만**(Jeong, #517 작은 재작업): 직전 BGM 요청 뒤 창(곡 바꾸기 3초·켜기/끄기 1.5초)이 지나기 전 요청은 미뤄 마지막 것만 보낸다. `AudioManager` 를 안 건드리지만 전환이 최대 3초 늦고, ③·① 은 그대로
- (다) **녹화 절차만**: 구역·단계가 바뀐 뒤 3초 기다리고 다음 F9·버튼을 누른다, 녹화(장면) 사이에는 Play 를 다시 시작한다. 코드 0, 실수 여지

## 3. 시험 (스크래치)

- 위치: 저장소 밖 `…\scratchpad\S3SoundTest`(S2 의 `SoundTest` 복사본, 이 세션 스크래치). `Assets/Game/` 의 `AudioManager.cs`·`GameFlowManager.cs`·`RoundState.cs`·`GameAudio.cs`·`Sfx.cs`·`UiClickSound.cs` 가 저장소(head·main)와 같은지 줄바꿈을 빼고 `diff` — 여섯 다 같음. 대역은 `UIFocus`·`PlayerController`·`EvidenceState` 셋(S2 그대로)
- 실행: `Unity.exe -batchmode -projectPath <위> -runTests -testPlatform PlayMode -testResults <xml> -logFile <log>`(-nographics 없이). **20 / 20 통과** — S2 `SoundTests` 10(A·B·C·D·E·F·F2·G·H·I) + S3 `S3VolumeTests` 10(V0·V1a~c·V2a~b·V3a~b·V4·V5). S3 시험의 단정은 오류·예외 없음(V5 는 대조군도)이고, 숫자는 `[S3]` 로그 줄을 2-3 표·F2 로 옮겼다
- V5(진입 안내 트리거, F2): `Field.prefab` 값 그대로 — 시작 자리 `playerSpawn` x=-16(`Field.prefab` 의 `1883534629987527773`), 안내 `FieldEntryGuide` x=-15.5·y=1.25 + 트리거 상자 두 개(0.28×2.5×3.7 중심 −0.02 / 0.98×2.5×2.45 중심 0.61·0·0.625), `Player_Field` CharacterController 반지름 0.3·높이 1.8·중심 y 0.9·skin 0.08. 결과: **대조군(트리거 안에서 시작) 걸림 / 시작 자리 제자리 60 물리 단계 안 걸림 / 앞으로 0.005 m 씩 걸으면 0.105 m 에서 걸림**. 첫 시도는 배치모드의 짧은 프레임 시간 탓에 한 번 이동이 `minMoveDistance`(0.001)보다 작아 움직이지 않아 버리고 고정 간격으로 다시 했다
- 한계: 대역·빈 씬이고 소리를 귀로 듣지 않았다(볼륨·클립·재생 여부 값만). 씬 연결 뒤 실제 소리는 통합 2·3층

## 4. 결함

### F1 (중간) 짧은 간격의 BGM 전환에서 볼륨 기준이 줄어든 채 남는다 / 다른 곡이 남는다 — 원인 `AudioManager`, 이 PR 의 명세 위반 아님

- 재현: 2-3 표 V1a·V1b·V2a·V3a·V4. 실제 게임에서는 녹화 대본 8번 — 다시 하기 → 현장에서 진입 안내가 끝나자마자 F9 → 심문실 화면이 밝아지자마자 F9 → 쉬는 시간. 결과 BGM 이 0.35 의 약 1/3 로 남아 Play 를 다시 시작할 때까지 유지
- 고칠 곳: 2-4 (가)·(나)·(다) 중 브레인 판단. `GameAudio` 는 명세대로 `AudioManager` 를 고치지 않고 쓴다 — 같은 곡 다시 요청 안 함(S2 4-2)으로 막을 수 있는 경우는 이미 막았다

### F2 (낮음) 현장 진입 안내는 들어서자마자가 아니라 첫 걸음에 시간을 멈춘다 — 보통은 페이드가 대사 동안 중간 볼륨에 멈춘다

- 사실: 시작 자리(x=-16, 캡슐 앞 끝 −15.7)와 진입 안내 첫 상자 앞면(−15.66) 사이가 0.04 m 떨어져 있어, 들어선 자리에서는 트리거가 걸리지 않는다(V5). 플레이어가 앞으로 약 0.1 m 걸을 때 `HelperDialogueTrigger.cs:61` 이 `timeScale 0` 을 걸고 대사 4줄 × 2초 = **8초**(`Field.prefab` `FieldEntryGuide` 의 `messages`·`messageTime 2`) 동안 멈춘다
- 그래서 `GameAudio` 는 물리 3번(약 0.06초) 뒤 보통 **시간이 흐를 때** 1.5초 페이드를 시작하고, 화면이 다시 밝아진 뒤(`ScreenFader` `inSeconds 0.4`) 1.5초 안에 걸음을 떼면 그 페이드가 대사 8초 동안 중간에 멈춘다(예: 1초에 걸으면 현장 BGM 약 0.2·사무실 소리 절반쯤 남음). 대사가 끝나면 마저 바뀐다 — 볼륨이 영구로 줄지는 않는다. 다만 멈춰 있는 동안이나 대사 직후 남은 시간에 다른 BGM 요청(F9)이 오면 F1 로 이어진다
- S2 보고서 4-1 의 "그 직후 물리 단계에서 진입 안내가 시간을 멈춘다" 와 시험 I(구역 전환 다음 물리 단계에 `timeScale 0`)는 이 배치와 다르다. 브레인이 받아들인 "시간 정지 때 미루고 페이드 없이" 는 **이미 시간이 멈춘 뒤의 전환**(대사 중 F9 등)에서만 실제로 쓰인다. 2층에서는 `[GameAudio] Field: …` 로그 끝에 `(시간 정지 중 — 페이드 없이)` 가 붙는지로 구분된다(보통은 안 붙는다)
- 고칠 곳(브레인 판단): 2-4 (가)의 `unscaledDeltaTime` 이면 사라짐 / `GameAudio` 가 현장 진입만 페이드 없이(검은 화면 직후라 어색하지 않음 — `GameAudio.cs:216~217`) / 3층에서 들어 보고 그대로

### O1 (범위 밖 관찰 — 코드 읽기만, 실행하지 않음) 대사 중 F9 를 누르면 `timeScale 0` 이 남는다

- `DemoSkip.EndStage` 는 현장에서 바로 `GoInterrogation()`(`DemoSkip.cs` F9, 시간 확인 없음) → `GameFlowManager` 가 현장 루트를 끔 → `HelperDialogueTrigger` 의 `ShowSequence` 코루틴이 멈춰 `FinishDialogue`(`Time.timeScale = 1f`, `HelperDialogueTrigger.cs:110`)가 불리지 않는다. 그 파일에 `OnDisable`·`OnDestroy` 복원 없음(227줄 전체), `timeScale` 을 바꾸는 곳은 저장소에 이 파일의 두 줄(`:61`·`:110`)뿐. 심문실이 멈춘 채가 될 것으로 보인다 — 녹화 대본 8 의 "현장 F9" 가 진입 안내 대사 중이면 해당
- 이 PR 결함이 아니다(`GameAudio` 는 시간이 멈춰 있으면 페이드 없이 바꾼다). 고칠지(김서연 `HelperDialogueTrigger` 에 복원, 또는 `DemoSkip` 이 대사 중 F9 를 무시)·녹화 절차("대사가 끝난 뒤 F9")로 둘지는 브레인 판단

## 5. 통합 주의

1. `@AudioSystem` 의 `AudioManager.ambienceSource` ← `Ambience_Source` 연결, `Ambience_Source` playOnAwake 끔(S2 6-1, 씬에서 `ambienceSource: {fileID: 0}` 확인). 연결 뒤 환경음은 첫 전환부터 **0.4 고정**이라 인스펙터 볼륨(0.3)은 무시된다(V4) — 3층에서 환경음 크기를 인스펙터로 못 정한다(2-4 (가) 전까지)
2. **3층에서 소리를 들을 때 구역·단계가 바뀐 뒤 3초 안에 다음 전환을 하지 않는다**(F1 을 음원 탓으로 오해하지 않게). 볼륨이 이상하면 다시 하기가 아니라 Play 를 다시 시작한다
3. 2층 로그: 전환마다 `[GameAudio] <구역>: BGM … / 환경음 …` 한 줄. 현장 진입 줄에 `(시간 정지 중 — 페이드 없이)` 가 안 붙으면 F2 경우(진입 안내 대사 동안 소리가 반쯤 바뀐 채 멈춤)다
4. `BGM_Source` 볼륨 1 → 0.35 ⚠(명세 6장) — `AudioManager` 의 키우기가 그 값으로 돌아간다(F1 이 없을 때)
5. `UiClickSound` 를 겹쳐 붙일 때 안쪽 것의 `clickClip` 을 비우면 그 아래 버튼은 소리가 없다(가까운 쪽이 맡음, `UiClickSound.cs:58`). 켜진 채 있는 캔버스 아래에서 코드가 새로 만든 버튼(쉬는 시간 감정 목록)은 그 패널에 따로 붙인다(S2 4-8)
6. 씬을 저장하면 새 칸이 `{fileID: 0}` 줄로 생긴다 — 무해

## 6. 문서 영향

- S2 보고서 "문서 영향" 그대로(`202_interrogation.md`·`205_audio_sequence.md`·`201_common.md`·`Specs/Sound_Hookup.md`)
- 더할 것: `Docs/205_audio_sequence.md` 1장 — `AudioManager` 의 조기 반환(`:38`·`:87`)이 페이드 중인 이전 곡과 비교한다는 것, 줄어든 기준 볼륨이 DontDestroyOnLoad 로 다시 하기 뒤에도 남는다는 것(F1). 고치면 고친 뒤 동작으로
- `Docs/Planning/시연영상_대본.md` — 2-4 (다)·O1 을 녹화 절차로 두기로 하면 주의 두 줄(전환 뒤 3초 기다리기, 현장 진입 안내가 끝난 뒤 F9, 녹화 사이 Play 다시 시작) — 브레인 판단 뒤
- `Docs/Specs/Sound_Hookup.md` 8-1 — 시간 정지 결정의 전제("들어서자마자")가 실제 배치와 다르다(F2) — 브레인 판단 뒤

## 7. 재확인 (AudioManager 최소 수정, 4912fd1)

- 작성: `[S3]` 세션, 2026-10-16. 브레인 지시(바뀐 부분만). **작업 상태는 VERIFIED 그대로 — `task_guard.py` 를 부르지 않았다**(규약 4장 C)
- 대상: PR #517 **head `4912fd11047fb4d0d4dddfa0331014e1a49cf005`**(`gh pr view 517 --json headRefOid` 와 같음, 이 절을 쓰기 직전 다시 확인) = 앞 head `9a3d0c8` 위 커밋 하나 `[Fix] 사운드 재작업 — AudioManager 페이드 unscaled·고정 목표 볼륨`. 입력: 브레인 메시지(사용자 결정 2026-10-16 — `AudioManager` 최소 수정), S2 보고서 0장(PR 브랜치)
- 방법: `git diff 9a3d0c8 4912fd1` 줄 단위, `AudioManager.cs` 바이트 대조(Python `-I`), 워크트리에서 head 를 detached 로 배치모드 컴파일, 스크래치 PlayMode — 이 커밋의 `AudioManager.cs`·`GameAudio.cs` 를 blob 그대로 넣고(`git show` → `cmp` 바이트 같음) S2 시험 13 + 1판 S3 시험 10 + 재확인 시험 10

### 판정: **재확인 통과**

F1(짧은 간격 BGM 전환의 볼륨 기준 줄어듦·다른 곡이 남음)과 F2(시간 정지 중 페이드 멈춤)가 닫혔다. 1판의 재현 순서를 그대로 다시 돌리면 볼륨 기준이 0.350 으로 유지되고(1판 0.117·0.280·0.163), 쉬는 시간 1초 만의 2라운드에서도 요청한 2라운드 곡이 나온다. 미루기 중 몰린 전환·엔딩 끄기·다시 하기·시간 정지에서 마지막 상태가 반드시 적용된다. 바뀐 범위는 두 파일 + S2 보고서뿐이고, `AudioManager.cs` 는 CP949 그대로 바꾼 줄 말고는 바이트가 같다. 컴파일 `error CS` 0. 빈 칸 폴백은 그대로다. 새로 생긴 것은 **낮음 관찰 1건**(7-5 ①: 아주 짧은 되돌리기에서 다음 곡이 약 2초 늦게 시작)뿐이고 통합을 막지 않는다.

### 7-1. 확인 표 (브레인 볼 것 ①~⑥)

| # | 볼 것 | 결과 | 근거 |
|---|---|---|---|
| ① | 범위 | **통과** | `git diff --stat 9a3d0c8 4912fd1`: `Assets/Jeong/Scripts/GameAudio.cs`(+22 −7) · `Assets/Yeonju/AudioManager.cs`(+16 −9) · `Docs/Reviews/2026-10-16_S2_SoundHookup.md` — **이 셋뿐**. `.meta`·씬·프리팹·다른 팀원 파일 0. PR 전체(`origin/main...4912fd1`)로도 `Assets/Jeong/Scripts/`·`Assets/Yeonju/AudioManager.cs`·S2 보고서 밖 파일 0. `git merge-tree --write-tree origin/main 4912fd1`(main `6537e1b`) → 충돌 0. #516(head `30ee1d9`)과 겹침 0. 분기점 뒤 main 에서 `AudioManager.cs`·`GameAudio.cs` 를 바꾼 커밋 0. `Assets/Yeonju/` 가 섞여 사용자 직접 머지 대상(바인딩 4절) |
| ② | `AudioManager.cs` 인코딩 | **통과** | 앞 blob(= origin/main blob, `cmp` 같음) 4828 바이트·뒤 5233 바이트, 둘 다 BOM 없음·LF·**CP949 로 전체 해석 성공**(UTF-8 로는 실패 — 원래부터 CP949). 바이트 줄 대조(`difflib`): **같은 줄 153 / 162**, 바뀐 9줄(앞 `:51`·`:64`·`:66`·`:70`·`:99`·`:111`·`:113`·`:117`·`:154` → 뒤 `:58`·`:71`·`:73`·`:77`·`:106`·`:118`·`:120`·`:124`·`:161`)·더한 7줄(`:14~19`, `:30`). **더한 7줄은 모두 ASCII**(툴팁 영어). 한글이 든 바뀐 줄은 앞 `:113` → 뒤 `:120` 하나이고 주석 부분 바이트가 같다(`2f2f20c8afb0e6c0bd20b1e2babb20babcb7fd20302e3420bcb3c1a4` — "환경음 기본 볼륨 0.4 설정", 앞뒤 일치). 깨진 글자 0. 바뀐 내용은 S2 0-2 표와 같다: 페이드 다섯 `Time.deltaTime` → `Time.unscaledDeltaTime`, BGM 키우기 목표 `startVolume > 0 ? startVolume : 0.5f` → `bgmVolume`(`Awake` 의 살아남는 인스턴스에서 0 이하면 `bgmSource.volume`, 그것도 0 이면 0.5 — `:30`), 환경음 목표 `0.4f` → `ambienceVolume`(기본 0.4). 줄이기 시작 볼륨·`FadeOutStop` 복원(`:167`)·조기 반환(`:45`·`:94`)·공개 API·싱글턴은 그대로 |
| ③ | 재컴파일 | **통과** | 띄우기 전 `df -h /c` 여유 **94 GB**. 같은 워크트리(1판 `Library` 있음)에서 `Unity.exe -batchmode -quit -nographics …` → `Start importing Assets/Yeonju/AudioManager.cs`·`Assets/Jeong/Scripts/GameAudio.cs` → `Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)` → `*** Tundra build success (4.46 seconds), 9 items updated, 652 evaluated` → return code 0. **`error CS` 0**, 두 파일 이름이 든 `warning CS` 0. 임포트가 바꾼 `.vscode/settings.json` 은 `git restore` |
| ④ | 2-4 재현·F2 가 닫혔나 | **닫힘** | 7-2 표. 1판 V 시험을 새 head 로 그대로 다시 돌린 값(로그)과, 같은 순서를 단정으로 만든 재확인 시험 RC1~RC6 |
| ⑤ | 미루기가 전환을 잃지 않나·새 위험 | **잃지 않음**(낮음 관찰 1) | 7-3·7-5 |
| ⑥ | 빈 칸 폴백 | **그대로** | `GameAudio` 의 새 코드는 미루기 시각(`holdUntil`)을 **실제로 바꿨을 때만**(`bgmChanged || ambienceChanged`, `:234~237`) 정하고, 칸이 모두 비면 `Apply` 가 `AudioManager` 를 부르기 전에 돌아간다(`:207~209`, 1판과 같은 줄) — 미루기도 생기지 않는다. `AudioManager` 의 바뀐 곳은 페이드 안과 `Awake` 의 칸 기본값뿐이고, `AudioManager` 를 부르는 코드는 여전히 `GameAudio`·`Sfx` 뿐이다(`grep`). 새 직렬화 칸 둘은 씬에 값이 없어 기본값(0 → 시작 볼륨, 0.4) = 고치기 전 동작. `Sfx`·`UiClickSound`·기존 다섯 스크립트는 이 커밋에서 바뀌지 않음. S2 시험 A(칸 모두 비움 — 사무실 소리 0.3 그대로·BGM 안 건드림)·M(`bgmVolume` 0 + 소스 0 → 0.5, `ambienceVolume` 0.3 → 0.3) 통과 |

### 7-2. 1판 재현 → 새 head (실제 `AudioManager`·`GameAudio` 커밋 사본, BGM 소스 0.35·환경음 소스 0.3, `fadeSeconds` 1.5)

| 순서 | 1판 `9a3d0c8` | 새 head `4912fd1` |
|---|---|---|
| 쉬는 시간 **1.0초** 뒤 2라운드 (V1a / RC1) | 2라운드 내내 **쉬는 곡** 0.350, `GameAudio` 기억은 `inter` | **`inter` 0.350**, 기억 `inter`. 요청 뒤 3.53초에 다 커짐 |
| 쉬는 시간 **2.0초** 뒤 2라운드 (V1b / RC2) | 0.117 → 다시 하기 뒤 현장 0.117 | **0.350** → Final 0.350 → 엔딩 끔 → 다시 하기 뒤 현장 **0.350** |
| 쉬는 시간 2.9초 뒤 2라운드 (V1c) | 0.327 이어짐 | 0.350 |
| Final **2.7초** 뒤 엔딩 (V2a / RC3) | 0.280 → 다시 하기 뒤 현장·심문실 0.280 | 다시 하기 뒤 현장 **0.350**·심문실 **0.350**·환경음 0.400 |
| 엔딩 **0.8초** 뒤 다시 하기 (V3a / RC4) | 현장 0.163 | 오프닝 환경음 0.400 → 현장 **0.350** |
| 현장 켠 뒤 **0.5초** 만에 심문실 (V4 / RC5) | 심문실 0.117 | 심문실 **0.350**·환경음 0.400 (1판 V4 는 3.5초에 재서 0.219 — 미루기로 키우는 중, 5초 뒤 0.350) |
| **F2** 페이드 시작 0.5초 뒤 시간 정지 (RC6) | (1판 대조군 C: 시간 정지 중 볼륨 0 에 멈춤) | 멈추기 직전 현장 BGM 0.104·사무실 소리 0.282 → **멈춘 지 2초에 0.350, 사무실 소리 꺼짐**. S2 시험 C: 시간 정지 중 0.5초 0.117/0.134, 1.8초 0.35/0.4 |

- 로그에 남는 0.280·0.163 같은 값은 **멈춘 소스의 볼륨 칸**이다(`FadeOutStop` 이 줄이기 시작 값으로 복원 — 그대로 둔 줄). 다음 키우기가 `bgmVolume` 으로 가므로 들리는 소리에는 남지 않는다(같은 행의 현장 0.350)
- 시험 집계: 새 head 로 **33개 전부 돌림 — 32 통과, 1 실패(RC3)**. RC3 실패는 시험 쪽 문제였다: 다시 하기 흉내가 `RoundState` 를 그대로 둬 Final 단계가 남았고, 그래서 다시 하기 뒤 심문실에서 쉬는 곡이 맞게 나왔다(실제로는 씬과 함께 새 `RoundState` 가 1라운드 `Interrogating` 으로 생긴다 — `GameRestart` 의 씬 다시 부르기). 흉내에서 `RoundState` 도 새로 만들게 고쳐 **재확인 시험 묶음 10 / 10 통과**(RC3 심문실 `inter` 0.350). S2 시험 13(A~M)·1판 S3 시험 10 은 첫 실행에서 통과

### 7-3. 미루기 (`GameAudio.cs:74~75`·`:107`·`:114~119`·`:236~237`) — 전환을 잃지 않나

- 코드: 페이드로 실제로 바꾸면 `holdUntil = unscaledTime + fade`. `Update` 는 `applyPending && (시간 정지 || 물리 3번) && !IsHeld()` 일 때만 `Apply` — 미루는 동안 `applyPending` 은 참으로 남고, `Apply` 는 그때의 `Current`·`Phase` 를 읽으므로(`ResolveClips`) **마지막 상태 하나**가 나간다. `IsHeld` 는 앞 프레임 시각(`unscaledTime − unscaledDeltaTime`)과 비교한다 — `AudioManager` 의 줄이기 루프는 `unscaledDeltaTime` 누적이 `fade` 이상이 되는 첫 프레임에 끝나 곡을 바꾸고, 그 프레임의 `GameAudio.Update` 는 코루틴보다 먼저 돌므로 그 프레임에는 아직 미루고 다음 프레임에 보낸다. 줄이기가 끝난 뒤에는 `bgmSource.clip` 이 새 곡이라 이전 곡으로 되돌리는 요청이 조기 반환(`:45`)에 걸리지 않고, 끄기(`FadeOutStop`, 같은 길이)는 이미 멈춰 `isPlaying` 이 거짓이라 걸리지 않는다. 페이드 0(시간 정지) 바꾸기는 미루기를 만들지 않는다(그 자리에서 끝남). 시간이 멈춰도 `unscaledTime` 으로 풀린다
- 시험:

| 시험 | 순서 | 결과 |
|---|---|---|
| RC7 몰림 | 쉬는 시간 → 0.2초 → 2라운드 → 0.2초 → 쉬는 시간 → 0.2초 → 2라운드 → 0.2초 → Final | 마지막 상태 **Final = 쉬는 곡 0.350**, 기억 `quiet` |
| RC8 미루기 중 엔딩 | Final → **0.3초** → 엔딩 | 반드시 꺼짐(5초 뒤 재생 거짓·환경음 꺼짐·기억 끔). 멈춘 때 요청 뒤 **2.76초**(미루기 약 1.2초 + 끄기 1.5초) |
| RC9 미루기 중 다시 하기 | 쉬는 시간 → **0.5초** → 씬 다시 부르기 흉내 | 새 `GameAudio` 가 오프닝으로: BGM 꺼짐·사무실 소리 0.400 → 현장 0.350 |
| RC10 시간 정지 중 미루기 | 쉬는 시간 → 0.3초 → `timeScale 0` + 2라운드 | 멈춘 채 4초 뒤 `inter` 0.350 — 미루기가 풀리고 적용 |

### 7-4. 1판 발견의 상태

| 1판 | 지금 |
|---|---|
| F1 (중간) 볼륨 기준 줄어듦 · 다른 곡이 남음 | **닫힘** — 키우기 목표 고정(`bgmVolume`·`ambienceVolume`)과 `GameAudio` 미루기 |
| F2 (낮음) 진입 안내가 첫 걸음에 시간을 멈춰 페이드가 대사 동안 멈춤 | **닫힘** — 페이드가 `unscaledDeltaTime`(RC6). `GameAudio` 의 "시간 정지 중 페이드 없이"·물리 3번 미루기는 남았지만 무해(S2 0-3) — 대사 중 전환은 한 번에 바뀌고 볼륨은 목표값 |
| S2 5-2 ③ 환경음 0.4 고정 | **풀림** — `AudioManager.ambienceVolume` 칸(기본 0.4) |
| O1 (범위 밖) 대사 중 F9 → `timeScale 0` 남음 | **그대로**(이 커밋 범위 밖). 소리는 이제 시간 정지와 무관하게 끝까지 가지만 게임 시간은 멈춘 채일 것 — 브레인 판단 사항 |
| S2 5-2 ④ 조기 반환·⑤ 소스 null | `AudioManager` 에 그대로. `AudioManager` 를 부르는 코드가 `GameAudio`·`Sfx` 뿐이라 ④ 는 미루기로 피해진다 |

### 7-5. 새 위험 (지연이 체감될 경로)

1. **낮음 — 아주 짧은 되돌리기에서 다음 곡이 약 2초 늦게 시작한다.** 쉬는 시간 1초 만에 2라운드(RC1): 쉬는 곡으로 바꾼 줄이기가 끝날 때(쉬는 시간 시작 뒤 1.5초)까지 미루고, 그때 막 켜진 쉬는 곡(볼륨 0 근처)을 1.5초 동안 줄인 뒤 2라운드 곡을 켠다 — 2라운드 곡은 요청 뒤 약 2초에 시작해 3.53초에 다 커지고, 그 사이 약 1.5초는 거의 무음이다(코드 경로 + RC1 의 다 커진 시각. 곡이 시작된 시각은 측정 방식 탓에 따로 못 쟀다 — 요청 때 이전 `inter` 가 아직 줄어드는 중이라 바로 잡혔다). 실제로는 녹화 대본 4번에서 쉬는 시간 화면이 열리고 1.5초 안에 [2라운드 시작]을 누를 때만 생긴다. 고치지 않아도 된다고 본다 — 판단은 브레인(고친다면 `AudioManager` 줄이기가 볼륨 0 근처에서 바로 끝나게 하는 것이 가장 작다)
2. 엔딩 끄기가 앞 전환 뒤 1.5초 안에 오면 최대 1.5초 늦게 시작한다(RC8: 2.76초에 멈춤) — 영상 소리와 BGM 이 잠깐 겹친다. 실제 흐름은 Final → 엔딩 사이에 지목 세 번 + 응답 + 결과 문구 2초(`accuseResultDelay`)가 있어 생기지 않는다
3. 평소 흐름(전환 간격 수 초~수 분)에서는 미루기가 걸리지 않는다 — 1판 2-2 표의 간격 그대로

### 7-6. 통합 주의 (1판 5장 고침)

1. 1판 5장 1번의 "환경음 0.4 고정이라 인스펙터 볼륨 무시" 는 이제 틀리다 — **BGM 크기는 `BGM_Source` 볼륨(시작할 때 `Awake` 가 한 번 읽음) 또는 `AudioManager.bgmVolume` 칸, 환경음 크기는 `AudioManager.ambienceVolume` 칸(기본 0.4)**. `ambienceSource` 연결·`Ambience_Source` playOnAwake 끄기는 그대로 통합 몫
2. **3층에서 Play 중에 크기를 맞출 때는 `AudioManager` 의 두 칸을 바꾼다** — `BGM_Source`·`Ambience_Source` 의 볼륨을 Play 중에 바꾸면 다음 키우기가 칸 값으로 덮는다(`bgmVolume` 은 `Awake` 에서 한 번만 읽음). 정한 값은 Play 를 멈춘 뒤 씬에 넣는다
3. 1판 5장 2번(3층에서 전환 뒤 3초 기다리기)은 이제 필요 없다 — 짧은 간격이어도 볼륨이 유지된다. 다만 전환이 몰리면 다음 곡이 최대 1.5초(되돌리기는 약 2초) 늦게 들린다(7-5)
4. `openingBgm` 을 채울 때는 쉬는 곡·종료 곡과 다른 곡으로 한다 — 엔딩 끄기가 줄어드는 1.5초 안에 다시 하기가 끝나면 새 씬의 `GameAudio`(미루기 없음)가 같은 곡을 불러 `AudioManager` 조기 반환(`:45`)에 걸려 오프닝이 조용해질 수 있다(코드 경로, 시험 안 함). 제안 배치(오프닝 BGM 비움)에서는 해당 없음
5. 1판 5장 3~6번 그대로

### 7-7. 문서 영향 (재확인 — 1판 6장에 더해)

- S2 보고서 "문서 영향(재작업 1)" 그대로(`205_audio_sequence.md` 1장 `AudioManager` 줄 — 칸 `bgmVolume`·`ambienceVolume`, `unscaledDeltaTime`, 남은 조기 반환 / `Specs/Sound_Hookup.md` 8-1)
- 1판 6장의 "`205` 에 줄어든 기준 볼륨이 남는다는 것" 과 "`시연영상_대본.md` 녹화 주의(전환 뒤 3초)" 는 **고쳐졌으므로 적지 않는다**. O1(대사 중 F9)만 남는다 — 대본에 "현장 진입 안내가 끝난 뒤 F9" 한 줄을 둘지는 브레인 판단
- `205_audio_sequence.md` 에 7-6 ② 한 줄(크기는 `AudioManager` 칸으로, 소스 볼륨은 시작할 때만 읽힘)
