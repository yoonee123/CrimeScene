# S3 검증 보고: 사운드 붙이기 — 구역별 BGM·환경음, 효과음 (UNITY-261)

- 작성: `[S3]` 세션, 2026-10-16
- 대상: PR #517 `feat/unity-261-sound` — **검증 head `9a3d0c82a7179af09cf3d358e91655b467f51be3`**(`gh pr view 517 --json headRefOid` 와 같음, 보고서 쓰기 직전에 다시 확인해도 같음). 분기점 `7012efb`
- 입력: 명세 `Docs/Specs/Sound_Hookup.md`(origin/main `ab1e079` — #515 + 정정 #518 의 8-1 장. 이후 main `7205279` 까지 이 명세는 바뀌지 않음), S2 보고서 `Docs/Reviews/2026-10-16_S2_SoundHookup.md`(PR 브랜치). 참고 `AudioManager`(채연주)·`HelperDialogueTrigger`(김서연)·`GameFlowManager`·`RoundState`·`RoundBreakPanel`·`Inter_Manager`·`SuspectEntrance`·`EndingPlayer`·`GameRestart`·`DemoSkip`·`ScreenFader`·`Field.prefab`·`Player_Field.prefab`·`Main_Scene`, `Docs/Planning/시연영상_대본.md`
- 방법: ① 워크트리에서 head 를 detached 로 체크아웃해 배치모드 컴파일 ② 분기점 대비 diff 를 줄 단위로 읽고 S2 2장 폴백 표와 대조 ③ 게임 흐름의 전환 간격을 코드·기록으로 따짐(4번) ④ **저장소 밖 스크래치 Unity 프로젝트 PlayMode** — S2 가 만든 시험 프로젝트를 복사하고(실제 `AudioManager`·`GameFlowManager`·`RoundState` 사본과 이번 세 파일이 저장소와 같은지 `diff` 로 먼저 확인) S3 시험 10개를 더함(3장)
- 브레인이 이미 정한 것(결함으로 잡지 않음): `FieldInteractable.closeClip` 없음, 쉬는 시간 칸이 비면 심문실 음원 유지, 시간 정지 때 바꾸기를 미루고 페이드 없이, `Ambience_Source` 연결·playOnAwake 끄기는 통합 몫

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
