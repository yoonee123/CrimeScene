# S2 구현 보고: 사운드 붙이기 — 구역별 BGM·환경음, 주요 효과음 (UNITY-261)

- 작성: `[S2]` 세션, 2026-10-16
- 입력: `Docs/Specs/Sound_Hookup.md` (origin/main `7012efb`, PR #515)
- 브랜치: `feat/unity-261-sound` (origin/main `7012efb` 에서). 커밋 둘 — 첫 구현 `9a3d0c8`(S3 통과, #521) + 재작업 1(0장, `AudioManager` 최소 수정)
- 바꾼 파일 — 첫 구현은 모두 `Assets/Jeong/Scripts/`
  - 신규: `GameAudio.cs`, `Sfx.cs`, `UiClickSound.cs` + Unity 가 만든 `.cs.meta` 셋(텍스트로 만들지 않음)
  - 수정: `RoomDoor.cs`, `ZoneDoor.cs`, `SuspectEntrance.cs`, `Inter_Manager.cs`, `EvidencePickup.cs`, `FieldInteractable.cs` — 선택 소리 칸 + 재생 한 줄씩
  - 재작업 1: **`Assets/Yeonju/AudioManager.cs`(채연주 — 바인딩 3-1, 사용자 승인)** +16 −9 줄, `GameAudio.cs` +22 −7 줄
  - 이 보고서
- 바꾸지 않은 것: 씬·프리팹·`.meta` 텍스트·`Server/`, 음원·`AudioSystem.cs`, `ChatManager.cs`·`Inter_UI.cs`(UNITY-262 몫). 첫 구현에서는 `AudioManager.cs` 도 읽기만 했다(0장에서 고침)
- ⚠ 음원 배치·`fadeSeconds 1.5`·BGM 볼륨 0.35 는 명세 제안값 그대로 두었다(툴팁에 ⚠ 표시). 3층에서 사용자가 정한다

## 0. 재작업 1 — `AudioManager` 최소 수정 (2026-10-16 브레인 지시, S3 보고 F1·F2)

작업 상태는 VERIFIED 그대로다(규약 4장 C — `task_guard.py` 를 부르지 않았다). S3 재확인 대상은 이 절의 두 파일이다.

### 0-1. 왜

S3 보고(`Reviews/2026-10-16_S3_SoundHookup.md`) 2장: ① 전환 뒤 1.5~3초 안에 다음 BGM 전환이 오면 `AudioManager` 의 볼륨 기준이 줄어든 채 남는다(0.35 → 0.117, 다시 하기로도 안 돌아옴 — F1, 녹화 대본 F9 경로) ② 현장 진입 안내는 첫 걸음에 시간을 멈춰, 페이드가 대사 8초 동안 중간 볼륨에 멈춘다(F2 — 1판 4-1 의 "들어서자마자" 전제가 틀렸다). 시연 영상이 핵심 산출물이라 고친다(브레인).

### 0-2. `Assets/Yeonju/AudioManager.cs` — 전·후 (+16 −9)

| 줄(후) | 전 | 후 | 이유 |
|---|---|---|---|
| `:14~19` | — | `[Header("Volume")]` · `[SerializeField] private float bgmVolume = 0f;` · `[SerializeField] private float ambienceVolume = 0.4f;` + 툴팁 둘 + 빈 줄 | 키우기 목표를 고정값으로 |
| `:30` | — | `if (bgmVolume <= 0f) bgmVolume = (bgmSource != null && bgmSource.volume > 0f) ? bgmSource.volume : 0.5f;` (`DontDestroyOnLoad` 다음, 살아남는 인스턴스만) | 기본값 = 시작할 때의 `bgmSource` 볼륨, 0 이면 0.5 — **고치기 전 첫 키우기와 같은 값** |
| `:58`·`:71`·`:106`·`:118`·`:161` | `t += Time.deltaTime)` | `t += Time.unscaledDeltaTime)` | 페이드 다섯(BGM 줄이기·키우기, 환경음 줄이기·키우기, 끄기) — `timeScale 0` 에서도 끝까지 간다(F2) |
| `:73` | `Mathf.Lerp(0, startVolume > 0 ? startVolume : 0.5f, t / duration)` | `Mathf.Lerp(0, bgmVolume, t / duration)` | 키우기 목표가 "부를 때의 볼륨" 이 아니라 고정값 — 페이드 도중 다시 불려도 기준이 줄지 않는다(F1) |
| `:77` | `bgmSource.volume = startVolume > 0 ? startVolume : 0.5f;` | `bgmSource.volume = bgmVolume;` | 같음 |
| `:120` | `Mathf.Lerp(0, 0.4f, t / duration); // (한글 주석)` | `Mathf.Lerp(0, ambienceVolume, t / duration); // (한글 주석 그대로)` | 환경음 목표 0.4 고정 → 칸(기본 0.4, 지금과 같음) |
| `:124` | `ambienceSource.volume = 0.4f;` | `ambienceSource.volume = ambienceVolume;` | 같음 |

- 그 밖은 바꾸지 않았다 — 이름·공개 API(`PlayBGM`·`StopBGM`·`PlayAmbience`·`StopAmbience`·`PlaySFX`·`PlayUISound`)·싱글턴·`AudioSystem.cs`. 줄이기의 시작 볼륨(`startVolume`, `:53`·`:102`)과 끄기 뒤 복원(`FadeOutStop` `:167`)은 그대로 — 키우기가 늘 고정 목표로 가므로 줄어든 값이 남지 않는다. 조기 반환(`:45`·`:94`, "같은 곡이 재생 중이면 건너뛰기")도 그대로 두고 `GameAudio` 쪽에서 피한다(0-3)
- **인코딩**: 이 파일은 **CP949**(한국어 윈도)다. 편집 도구로 고치면 UTF-8 로 다시 써져 한글 주석에 깨진 글자 152개가 들어간다(스크래치 사본으로 확인). 그래서 사용자 승인을 받아 **CP949 로 읽고 정해진 ASCII 조각만 바꿔 CP949 로 다시 쓰는 스크립트**로 고쳤다 — 바꾸지 않은 줄의 바이트는 그대로, 깨진 글자 0, 스크래치에서 시험한 사본과 바이트가 같다(`cmp`). 같은 이유로 새 툴팁은 영어로 썼다(한글을 쓰면 Unity 가 UTF-8 로 읽어 인스펙터에서 깨진다)
- 효과: ③(인스펙터 환경음 볼륨 무시)도 풀렸다 — 환경음 크기는 이제 `ambienceVolume` 칸(기본 0.4)으로 정한다. `Ambience_Source` 자체의 볼륨(0.3)은 첫 키우기 전 playOnAwake 동안만 쓰인다
- 남는 것: ④(조기 반환)는 `AudioManager` 에 그대로다 — `GameAudio` 가 아닌 코드가 `PlayBGM` 을 짧은 간격으로 부르면 여전히 걸린다(지금 그런 코드는 없다). ⑤(소스 null 검사)도 그대로

### 0-3. `Assets/Jeong/Scripts/GameAudio.cs` (+22 −7)

- **더한 것 — 줄이기가 끝날 때까지 다음 바꾸기를 미룬다**(`:74~75` `holdUntil`, `:107` 조건, `:114~119` `IsHeld`, `:236~237`). S3 V1a — 쉬는 시간 1초 만에 2라운드를 시작하면 2라운드 내내 쉬는 곡이 남는다 — 는 볼륨이 아니라 `AudioManager` 의 조기 반환(줄이는 중인 이전 곡을 다시 부르면 "이미 재생 중" 으로 보고 건너뜀) 탓이라 0-2 로는 안 풀린다. 브레인 지시의 "`AudioManager` 는 그 밖은 바꾸지 않는다" 를 지키려고 `GameAudio` 에서 피했다: 페이드로 바꾼 뒤 `fadeSeconds`(줄이기 시간)가 지나기 전의 바꾸기는 그 뒤로 미루고, 그때의 최신 상태 하나만 보낸다. 줄이기가 끝나는 프레임에는 `AudioManager` 코루틴이 `GameAudio.Update` 뒤에 곡을 바꾸므로 **앞 프레임 시각**(`unscaledTime − unscaledDeltaTime`)으로 비교해 한 프레임 더 기다린다. 전환이 몰리면 다음 곡이 최대 `fadeSeconds`(1.5초) 늦게 시작한다 — 이전 곡이 줄어드는 시간과 같아 들리는 차이는 거의 없다
- **그대로 둔 것 — 겹쳐도 무해**: 시간 정지 때 페이드 없이 바꾸기(`:227~229`)와 물리 3번 미루기(`SettleFixedSteps`). 0-2 로 `AudioManager` 가 시간이 멈춰도 페이드하게 됐으니 꼭 필요하지 않다. 남겨도 대사 중 전환(F9 등)이 한 번에 바뀔 뿐이고, 페이드 0 은 목표 볼륨(`bgmVolume`)으로 바로 가므로 기준이 줄지 않는다. 물리 3번(약 0.06초)은 들리지 않는다. 지우면 S3 가 확인한 경로가 바뀌므로 두었다
- 요약 주석(`:3~18`)을 지금 동작으로 고쳤다 — 1판의 "`AudioManager` 는 고치지 않고 쓰기만 한다"·"현장에 들어서자마자"(F2 로 틀림) 문장을 뺐다

### 0-4. 검증

- 배치모드 컴파일 두 번(디스크 여유 95.8 GB 확인 뒤) — 두 파일을 고친 뒤, 그리고 `GameAudio` 주석 한 줄(`:227`)을 고친 뒤 — 둘 다 종료 코드 0 · **`error CS` 0** · `Tundra build success`. 임포트가 바꾼 `.vscode/settings.json` 은 `git restore`
- 스크래치 PlayMode **13 / 13 통과** — 1판 10개(C 는 아래처럼 바꿈) + 새 3개. `AudioManager` 사본은 이 커밋의 파일과 바이트가 같다

| 시험 | 본 것 | 결과 |
|---|---|---|
| C (바뀜) `timeScale 0` 에서 `PlayBGM`·`PlayAmbience`(1.5초) | 1판 대조군은 볼륨이 0 에 멈췄다 → 이제 0.5초 뒤 BGM 0.117·환경음 0.134 로 키우는 중, 1.8초 뒤 **0.35 · 0.4**(목표) | 통과 |
| J **2초 간격 전환 뒤 볼륨 유지** (S3 V1b·V2a·V3a) | 심문실 → 쉬는 시간 → **2.0초** → 2라운드 → Final → **2.7초** → 엔딩 → **0.8초** → 다시 하기(`Restart`) → 현장 | 2라운드 `inter` **0.35**(고치기 전 0.117), 다시 하기 뒤 현장 `field` **0.35** 재생 중 |
| L **1초 안 되돌리기** (S3 V1a) | 쉬는 시간 **1.0초** 뒤 2라운드 | 요청한 `inter` 가 0.35 로 재생(고치기 전 쉬는 곡이 남음) |
| M 볼륨 칸 | `bgmVolume` 0 + 소스 볼륨 0 → **0.5**(고치기 전과 같은 기본), `ambienceVolume` 0.3 → 환경음 **0.3** | 통과 |
| A·B·D·E·F·F2·G·H·I | 1판과 같음(B 의 BGM 0.35·엔딩 뒤 복원, D·I 시간 정지 중 전환, E 다시 하기 구독 하나) | 통과 |

- 한계: 대역·빈 씬, 귀로 듣지 않았다. S3 의 V5(진입 안내 트리거 실제 배치)는 다시 돌리지 않았다 — 0-2 뒤에는 진입 안내가 언제 시간을 멈춰도 페이드가 계속 가므로 결과에 영향이 없다

### 0-5. 채연주에게 (바인딩 3-1 — 알리는 것은 사용자)

1. 요청을 먼저 → 이번에는 발표 녹화 일정 때문에 브레인 판단으로 직접 고쳤다. **알리는 것은 사용자 몫**이다
2. 고친 내용을 채연주 티켓에 남긴다 — 문구 초안(티켓 키는 브레인이 정한다):

   > **AudioManager.cs 최소 수정 (2026-10-16, 정서윤 · UNITY-261 사운드 붙이기, PR #517)**
   > 발표 녹화 중 BGM 이 작아진 채 남는 문제(전환 뒤 3초 안에 다음 전환이 오면 키우기 목표가 "그때의 볼륨" 이라 기준이 계속 줄어듦, 다시 하기로도 안 돌아옴)와, 조력자 대사가 시간을 멈추면(`timeScale 0`) 페이드가 같이 멈추는 문제를 고쳤습니다.
   > - 페이드 다섯 곳 `Time.deltaTime` → `Time.unscaledDeltaTime`
   > - BGM 키우기 목표: 새 칸 `bgmVolume`(0 이면 시작할 때의 BGM 소스 볼륨, 그것도 0 이면 0.5 — 지금까지와 같은 기본)
   > - 환경음 키우기 목표 0.4 고정 → 새 칸 `ambienceVolume`(기본 0.4)
   > - 이름·공개 함수·싱글턴은 그대로입니다. 파일이 CP949 라 한글 주석은 바이트 그대로 두고 바꾼 줄만 고쳤습니다(새 툴팁은 영어)
   > - 남은 것(고치지 않음): 같은 곡이 재생 중이면 건너뛰는 첫 줄 — 끄는 도중 같은 곡을 다시 부르면 그대로 꺼집니다. 소스가 비면 NullReference
3. 범위: 위 두 가지(F1·F2)만. 정리·리팩터링 없음

## 문서 영향 (재작업 1 — 아래 1판 "문서 영향" 에 더해)

- `Docs/205_audio_sequence.md` 1장 `AudioManager` 줄: "앰비언스(루프, 볼륨 0.4)" → 키우기 목표는 칸 `bgmVolume`(기본 = 시작할 때 BGM 소스 볼륨)·`ambienceVolume`(기본 0.4), 페이드는 `unscaledDeltaTime`(시간 정지 중에도 진행). 남은 것 — 조기 반환(재생 중인 같은 곡이면 건너뜀)
- 통합 메모(6장) 2번: BGM 크기는 `BGM_Source` 볼륨(시작할 때 읽음) 또는 `AudioManager.bgmVolume` 칸, 환경음 크기는 `AudioManager.ambienceVolume` 칸(기본 0.4)으로 정한다 — "인스펙터로 못 바꾼다" 는 이제 틀리다
- S3 보고 F2 와 함께 `Docs/Specs/Sound_Hookup.md` 8-1(시간 정지 결정의 전제) — 0-3 대로 "시간 정지 대비는 `AudioManager` 의 `unscaledDeltaTime` 으로" 가 사실이 된다(브레인)

## 1. 명세 → 코드 위치

| 명세 | 코드 | 비고 |
|---|---|---|
| 3장 필드: 구역마다 `bgm`·`ambience`(`opening*`·`field*`·`interrogation*`·`break*`), `fadeSeconds = 1.5f` ⚠ | `GameAudio.cs:19~49` | `[SerializeField] private` + `[Tooltip]`. 툴팁에 비웠을 때 동작과 제안 음원 |
| 3장 구독 `OnZoneChanged` + 구독 때 `Current` 가 정해져 있으면 한 번 적용 | `GameAudio.cs:120~153`(`TrySubscribe`) | 처음 구독은 `Start`(다른 관리자 `Awake` 뒤), 다시 켜지면 `OnEnable`, 늦게 깨어나면 `Update` 에서 다시 시도(`FieldRoomTimer` 방식) |
| 3장 심문실 `RoundState.OnPhaseChanged` — `Break`·`Final` 이면 쉬는 시간 음원 | `GameAudio.cs:135~148`, `:250~258`, `:274~279` | `OnChanged` 도 본다 — `OnPhaseChanged` 는 첫 조회로 값을 채울 때 발행하지 않아서(판단 4-4) |
| 3장 엔딩은 BGM·환경음을 끈다 | `GameAudio.cs:260~264` | 칸 없음 |
| 3장 `PlayBGM`·`PlayAmbience`·`StopBGM`·`StopAmbience`, 빈 클립은 끈다 ⚠3 | `GameAudio.cs:282~322` | 쉬는 시간 칸만 예외 — 비면 심문실 칸을 쓴다(판단 4-3) |
| 3장 시간 정지 대비 | `GameAudio.cs:91~114`(미루기), `:216~217`(`fade = 0`) | 판단 4-1 |
| 3장 다시 하기 뒤 새 씬이 다시 구독, 옛 구독 해제 | `GameAudio.cs:85~89`(`OnDisable` → `Unsubscribe` `:155~166`) | `OnDestroy` 앞에는 늘 `OnDisable` 이 오므로 `OnDisable` 하나로 푼다. 시험 E |
| 3장 관리자 없는 씬: 아무것도 안 한다(경고 한 줄 이하) | `GameAudio.cs:193`, `:204~213` | `GameFlowManager` 가 없으면 조용히, `AudioManager` 만 없으면 경고 한 번 |
| 4장 `Sfx.Play(clip, volume = 1f)` — 있으면 `PlaySFX`, 없으면 카메라 위치 `PlayClipAtPoint`, null 이면 아무것도 안 함 | `Sfx.cs:24~47`, `:76~88` | UI 용 `Sfx.PlayUI`(`PlayUISound`) `:50~73` 도 같은 모양 |
| 4장 `RoomDoor` `openClip`·`closeClip`, `instant` 면 소리 없음 | 필드 `RoomDoor.cs:47~52`, 열기 `:182`, 닫기 `:230` | 닫기 소리는 **실제로 닫히기 시작할 때**(문간에 걸쳐 미룬 닫기 포함, 판단 4-6) |
| 4장 `ZoneDoor` `useClip`(전환을 시작할 때) | 필드 `ZoneDoor.cs:46~48`, 재생 `:189`(페이드 없음)·`:201`(페이드 걸림) | 다른 페이드와 겹쳐 E 가 무시되면 내지 않는다 |
| 4장 `SuspectEntrance` `sitClip`·`standClip` | 필드 `SuspectEntrance.cs:58~63`, 앉기 `:320`, 일어나기 `:378` | 일어나기는 앉아 있었을 때만(걸어오다 돌아가면 없음) |
| 4장 `Inter_Manager` `playerSitClip`(좌석으로 이동이 끝날 때) | 필드 `Inter_Manager.cs:26~28`, 재생 `:400` | 의자 앞 이동이 끝나고 앉기 연출(1-2)을 시작할 때(판단 4-7) |
| 4장 `EvidencePickup` `pickupClip`(서버 획득 성공 콜백) | 필드 `EvidencePickup.cs:26~28`, 재생 `:184` | 오브젝트를 끄기 전에 부른다 — 재생은 `AudioManager` 쪽이라 꺼져도 끊기지 않는다 |
| 4장 `FieldInteractable` `openClip`·`closeClip`(움직임 시작) | 필드 `FieldInteractable.cs:154~155`, 재생 `:300~309` | **`closeClip` 은 만들지 않았다** — 가구에 닫는 동작이 없다(판단 4-5, 판단 요청) |
| 4장 `UiClickSound` — 아래 모든 `Button`(꺼진 것 포함)에 `Start` 에서, `exclude` | `UiClickSound.cs` 전체(84줄). 훑기 `:46~70` | 다시 켜질 때 한 번 더 훑기·겹친 `UiClickSound` 처리를 더했다(판단 4-8) |
| 4장 재생은 그 자리에서 부르고 기다리지 않는다 | 모든 `Sfx.Play` 호출 | `PlayOneShot`·`PlayClipAtPoint` 뿐. 기존 줄의 순서는 그대로 두고 한 줄씩 끼웠다 |

## 2. 폴백 — 새 칸이 모두 비면 지금 동작 그대로

새 컴포넌트(`GameAudio`·`UiClickSound`)는 지금 씬 어디에도 붙어 있지 않다. 붙이고 비워 둔 경우와 기존 다섯 스크립트의 새 칸이 빈 경우를 코드 경로로 대조했다.

| 지점 | 칸이 비었을 때 지나는 경로 | 결과 | 시험 |
|---|---|---|---|
| `GameAudio` 를 붙이고 8칸 모두 비움 | `Apply` → `HasAnyBgm()`·`HasAnyAmbience()` 둘 다 false → `return` (`GameAudio.cs:195~197`) | `AudioManager` 를 한 번도 부르지 않는다 — 지금 나는 `Ambience_Source` 의 사무실환경음(5-1)도 그대로 | A |
| `GameAudio` BGM 칸만 채움 | `touchAmbience == false` → 환경음은 호출하지 않는다 (`:220`) | 환경음은 지금 그대로 | (B 의 BGM 부분) |
| `Sfx.Play(null)`·`Sfx.PlayUI(null)` | `Sfx.cs:26`·`:52` 첫 줄 `return` | 아무것도 안 함, 오브젝트도 안 만든다 | G |
| `RoomDoor` `openClip`·`closeClip` 비움 | `Open`·`TryBeginPendingClose` 의 상태 변경(`targetOpen`·막이) 뒤 같은 프레임에 `Sfx.Play(null)` → `return` | 상태·순서 그대로 | — |
| `ZoneDoor` `useClip` 비움 | `FadeOutIn` 결과 판정 뒤 `Sfx.Play(null)` → `return`. 무시 경로(`FadeOutIn` false)는 전과 같이 `FinishTransition` | 그대로 | — |
| `SuspectEntrance` `sitClip`·`standClip` 비움 | 코루틴 안 `Sfx.Play(null)` → `return`. `Sfx` 는 예외를 밖으로 내지 않으므로 코루틴이 끊길 일이 없다 | 그대로 | — |
| `Inter_Manager` `playerSitClip` 비움 | `MoveToSeatRoutine` 안 `Sfx.Play(null)` → `return` | 그대로 | — |
| `EvidencePickup` `pickupClip` 비움 | 성공 콜백 안 `Sfx.Play(null)` → `return`, 이어 안내 끄기·`SetActive(false)` 그대로 | 그대로 | — |
| `FieldInteractable` `openClip` 비움 | `if (openClip != null)` 거짓 → `else if (sfx != null)` 기존 경로 그대로. 기존 `sfx` 칸도 지금 모든 프리팹·씬에서 비어 있다(`sfx:` 값·`propertyPath: sfx` 덮어쓰기 grep 0건) | 그대로 | — |
| `UiClickSound` 를 붙이고 `clickClip` 비움 | `HookButtons` 첫 줄 `return` (`UiClickSound.cs:48`) — 리스너를 하나도 더하지 않는다 | 그대로 | H |
| 기존 씬·프리팹의 직렬화 데이터 | 새 칸은 기본값 null 로 읽힌다. 씬·프리팹 파일은 저장하기 전까지 바뀌지 않는다(통합이 씬을 저장하면 `openClip: {fileID: 0}` 같은 줄이 생긴다 — 무해) | — | 배치 컴파일 |

## 3. 검증

- **배치모드 컴파일 두 번** (`Unity.exe 2022.3.62f3 -batchmode -quit -nographics`, `Start-Process` + `Wait-Process` 로 끝까지): 첫 구현 뒤 종료 코드 0 · `error CS` **0**, 4-1 미루기를 더한 최종본 뒤 종료 코드 0 · `error CS` **0**. 디스크 여유는 시작 때 124 GB
- 임포트가 바꾼 무관한 파일 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` 로 되돌렸다
- **스크래치 프로젝트 PlayMode 10/10 통과** (명세 7장 "가능하면"). 저장소 밖 스크래치 프로젝트에 **실제 `AudioManager.cs`·`GameFlowManager.cs`·`RoundState.cs` 사본**과 이번 세 파일을 넣고(`UIFocus`·`PlayerController`·`EvidenceState` 만 대역), `-runTests -testPlatform PlayMode`. 배치모드에서도 오디오가 실제로 돌았다(`AudioSource.isPlaying` 확인 — `audioWorks=True`). `@AudioSystem` 은 씬과 같은 모양(BGM 0.35 · 환경음 0.3)으로 만들었다

| 시험 | 본 것 |
|---|---|
| A 칸 모두 비움 | 구역 셋·쉬는 시간을 지나도 재생 중이던 사무실 소리 클립·볼륨 0.3 그대로, BGM 손대지 않음, 오류 로그 0 |
| B 구역·단계 전환 | 오프닝(환경음만) → 현장(BGM, 환경음 칸이 비어 꺼짐) → 심문실(BGM+환경음) → 쉬는 시간(BGM 만 바뀌고 환경음은 심문실 것 유지) → 2라운드(심문실 BGM 으로, 볼륨 0.35) → Final(쉬는 시간 BGM) → 엔딩(둘 다 끔, 볼륨 복원) → `GameFlowManager.Restart`(오프닝 환경음) |
| C 대조군 | `AudioManager.PlayBGM(clip, 1.5)` 를 `timeScale 0` 에 부르면 볼륨이 **0 에 멈춘다**(0.5초 뒤 0). 시간이 다시 흐르면 끝까지 간다 — 명세가 걱정한 문제가 실제로 있다 |
| D 시간 정지 중 전환 | `timeScale 0` 에서 구역을 바꾸면 바로 바뀐다 — 클립 교체, 볼륨 0.35 |
| I 전환 직후 시간 정지 (현장 진입 안내) | 구역을 바꾸고 다음 물리 단계에서 `timeScale 0` → 현장 BGM 이 볼륨 0.35 로 재생, 사무실 소리는 꺼짐 |
| E 다시 하기 흉내 | 옛 `GameAudio`·`GameFlowManager` 를 없애면 옛 관리자 `OnZoneChanged`·`RoundState.OnChanged` 구독 0. 새것을 만들면 새 관리자에 1개, `RoundState` 의 `OnChanged`·`OnPhaseChanged` 각 1개, 오프닝 음원으로 바뀌고 심문실 BGM 꺼짐 |
| F `ambienceSource` 가 빈 `AudioManager`(지금 씬) | 환경음 재생 실패는 경고로 잡히고, BGM 은 바뀌고, **`GameAudio` 뒤에 구독한 다른 구독자도 전환을 받는다** |
| F2 같은 상태에서 환경음 끄기 | `StopAmbience` 는 `AudioManager` 코루틴 안에서 `NullReferenceException` 을 로그로 낸다 — `GameAudio` 가 잡을 수 없다(기록용, 5-1) |
| G `Sfx` 폴백 | null → 아무것도 없음, `AudioManager` 없음 → 카메라 위치 재생, `sfxSource` 가 빔 → 경고 한 번 + 대신 재생, 오류 0 |
| H `UiClickSound` | 켜진 버튼·꺼진 버튼에 붙음, `exclude` 는 없음, 겹친 `UiClickSound` 아래 버튼은 한 번만, 켜져 있는 동안 새로 만든 버튼은 다시 켜질 때 붙음, 기존 버튼은 두 번 붙지 않음, `clickClip` 이 비면 소리 없음 |

- 스크래치 시험은 대역을 쓰고 씬이 아니므로 **씬 연결 뒤 실제 소리는 통합 2·3층에서 본다**. 시험 파일은 저장소에 넣지 않았다(필요하면 S3 에 넘길 수 있다)

## 4. 판단한 것

### 4-1. 시간 정지 — 실제로 있다: 현장에 들어서자마자

- `Time.timeScale = 0` 을 거는 곳은 저장소 전체에서 김서연의 `HelperDialogueTrigger.cs:61` 하나다(대사가 끝나면 `:110` 에서 1). 명세의 `FieldEntryGuide` 는 클래스가 아니라 **`Field.prefab` 안의 오브젝트 이름**이고, 거기에 이 컴포넌트가 붙어 있다("현장에 도착했다…" 등 여러 줄, `messageTime 2`). 같은 컴포넌트가 방 트리거 다섯(`room_press_Trigger`·`room_panel_Trigger`·`room_lodging_Trigger`·`room_keep_Trigger`·`room_stay_Trigger`)에도 있다
- **문제**: 오프닝 → 현장 전환은 화면이 검은 순간에 일어나고, 그 직후 물리 단계에서 진입 안내가 시간을 멈춘다. 전환 때 바로 페이드를 걸면 `AudioManager` 의 페이드(`Time.deltaTime`)가 시작하자마자 멈춰, **대사 내내 현장 BGM 은 0 근처이고 사무실 소리는 거의 그대로 남는다**. 대사가 끝나야 마저 바뀐다(시험 C 가 멈춤을 재현)
- **처리**: `GameAudio` 는 바꾸기를 **물리 3번 뒤로 미룬다**(`SettleFixedSteps`, 보통 0.06초). 그 사이 시간이 멈추면 `fade = 0` 으로 바로, 아니면 `fadeSeconds` 로 바꾼다. 시간이 멈추면 `FixedUpdate` 도 돌지 않으므로 `Update` 가 `timeScale` 을 보고 바로 처리한다. 진입 안내가 뜨는 순간 소리가 한 번에 바뀌는데, 화면이 검은색에서 밝아지는 중이라 어색하지 않다고 봤다 — 3층에서 들어 본다
- 방 트리거(방에 들어설 때)는 구역 전환이 아니라 `GameAudio` 와 무관하다. 그 대사 중에 문이 열리고 닫히는 소리(`RoomDoor`)는 `PlayOneShot` 이라 시간 정지와 상관없이 난다
- 남는 경우: 페이드가 이미 한참 진행된 뒤(물리 3번 넘어) 시간이 멈추면 그 페이드는 대사 동안 멈췄다가 이어진다. 지금 흐름에서는 구역 전환 직후 말고는 그런 순간을 찾지 못했다. 근본 해결은 `AudioManager` 가 `unscaledDeltaTime` 으로 페이드하는 것(5-2 ①)

### 4-2. 같은 클립 다시 요청하지 않기

`AudioManager` 는 페이드 도중 다시 불리면 **그때의 (반쯤 줄어든) 볼륨을 새 기준으로 삼는다**(5-2 ②). 구역 전환과 `RoundState` 이벤트가 겹쳐 같은 곡을 두 번 부르면 소리가 영영 작아질 수 있어, `GameAudio` 가 마지막으로 요청한 클립을 기억하고 같으면 부르지 않는다(`GameAudio.cs:284`·`:305`). 서로 다른 곡 사이를 페이드 시간(1.5초 × 2) 안에 오가는 것은 못 막는다 — 지금 흐름에서는 생기지 않는다

### 4-3. 빈 칸 규칙 ⚠3

- 구역 칸(오프닝·현장·심문실)이 비면 그 소스를 끈다 — 명세대로
- **쉬는 시간 칸은 다르게 했다**: 비면 끄지 않고 심문실 칸을 그대로 쓴다. 쉬는 시간은 구역이 아니라 같은 방 안의 단계라, 제안 배치(쉬는 시간 BGM `조용한 단서` 만, 환경음 없음)에서 취조실 시계 소리가 쉬는 시간에만 끊기는 것이 어색하다고 봤다. 쉬는 시간에 환경음을 끄고 싶으면 이 규칙을 바꿔야 한다(판단 요청 ②)
- **소리 종류별로 통째로 비면 손대지 않는다**: BGM 칸 넷이 모두 비면 BGM 은, 환경음 칸 넷이 모두 비면 환경음은 한 번도 부르지 않는다. 지금 나는 사무실 소리(5-1)를 "모두 비면 지금 그대로" 에 맞추려는 것이다. 한 칸이라도 채우면 그 종류는 규칙대로 돈다 — 예를 들어 심문실 환경음만 채우면 오프닝 칸이 비어 시작하자마자 사무실 소리가 꺼진다(6장 통합 메모)

### 4-4. `RoundState` 는 `OnChanged` 도 본다

`OnPhaseChanged` 는 첫 조회로 값을 채울 때는 발행하지 않는다(`RoundState.cs:62`·`:385`). 시작 구역을 심문실로 둔 시험·서버가 이미 쉬는 시간인 경우 첫 조회가 구역 전환보다 늦으면 쉬는 시간 음원을 놓치므로 `OnChanged` 도 구독했다. 채팅 응답마다 오지만 같은 클립이면 아무것도 하지 않는다(4-2)

### 4-5. `FieldInteractable` 의 `closeClip` — 만들지 않았다 (판단 요청 ①)

`FieldInteractable` 에는 닫는 동작이 없다. `Operate` 는 늘 목표 위치·회전으로만 가고(`openOnce` 가 false 여도 다시 열기만 한다), 꺼질 때도 목표값으로 맞춘다. 칸을 만들면 통합이 채워도 영영 소리가 나지 않으므로 `openClip` 하나만 두었다. 기존 `sfx` 칸(같은 오브젝트 `AudioSource` 나 위치 재생)과 둘 다 채우면 `openClip` 만 낸다 — 같은 순간 두 번 나지 않게. 가구를 다시 닫게 하는 것은 이 명세 범위 밖이다

### 4-6. `RoomDoor` 닫기 소리 시점

`Close()` 를 받아도 플레이어가 문간에 걸쳐 있으면 닫기를 미룬다. 소리는 `Close()` 가 아니라 **문짝이 실제로 닫히기 시작할 때**(`TryBeginPendingClose`) 낸다. `FieldRoomTimer` 는 매 프레임 `Open()`·`Close()` 를 부르지만 상태가 바뀔 때만 소리가 난다(`Open` 은 `!targetOpen` 일 때만, 닫기는 미룬 닫기가 시작될 때 한 번). 현장 진입 초기화의 `Open(true)` 는 `instant` 라 소리가 없다

### 4-7. `Inter_Manager` 착석 소리 시점

"좌석으로 이동이 끝날 때" 를 **의자 앞까지 걸어간 뒤 앉기 연출(1-2)을 시작할 때**로 읽었다. 앉기(0.8초)가 끝난 뒤에는 0.5초 기다림이 더 있어 의자 소리로는 늦다. 한 줄만 옮기면 되는 일이라 3층에서 늦거나 이르면 바로 바꿀 수 있다

### 4-8. `UiClickSound` 에 더한 것

- **다시 켜질 때 한 번 더 훑는다** — 켜져 있는 동안 코드가 만든 버튼(쉬는 시간 감정 목록 `RoundBreakPanel.cs:698` 의 `Instantiate`)도 다음에 켜질 때 붙는다. 이미 붙인 버튼은 건너뛴다
- **겹치면 가까운 쪽이 맡는다** — 캔버스 아래 패널에도 `UiClickSound` 를 붙이면 그 아래 버튼은 패널 쪽 것만 붙인다(두 번 나지 않게)
- 한계: 켜진 채로 있는 캔버스 아래에서 새로 만든 버튼은 그 캔버스가 다시 켜지기 전까지 소리가 없다. 감정 목록처럼 패널이 열릴 때 만드는 버튼에도 소리를 내려면 그 패널(열고 닫는 오브젝트)에 `UiClickSound` 를 따로 붙인다
- 소리는 버튼의 원래 OnClick 뒤에 붙는다(같은 프레임). 버튼이 씬을 다시 부르거나(다시 하기) 패널을 꺼도 재생은 `AudioManager`(DontDestroyOnLoad) 쪽이라 끊기지 않는다

### 4-9. 예외를 밖으로 내지 않는다

`GameFlowManager.OnZoneChanged` 는 구독자를 격리하지 않고 부른다(`GameFlowManager.cs:214`). `GameAudio` 에서 예외가 나면 뒤에 구독한 현장 타이머·안내판 등이 전환을 받지 못하므로, `GameAudio` 의 구독자는 예약만 하고(`RequestApply`) 실제 호출은 `Update` 에서 `try/catch` 로 감싼다. `AudioManager` 소스 연결이 비어 예외가 나면 경고 한 번 뒤 그 소스는 더 부르지 않는다. `Sfx` 도 같다 — 문·용의자 코루틴·서버 콜백 한가운데서 불리므로 예외를 내면 그 흐름이 끊긴다

## 5. 고칠 것이 보인 곳 (고치지 않음 — 담당에게 전달)

### 5-1. `Main_Scene` 의 `@AudioSystem` (씬 값 — 통합 몫)

`@AudioSystem` 은 프리팹 인스턴스가 아닌 씬 루트 오브젝트라(`m_PrefabInstance: 0`) 씬 파일에서 값을 직접 읽었다. 그래도 통합 2층에서 에디터로 한 번 확인한다

| 항목 | 지금 | 영향 |
|---|---|---|
| `AudioManager.ambienceSource` | **비어 있음**(`{fileID: 0}`). 자식 `Ambience_Source` 가 있는데 연결이 안 됐다 | `PlayAmbience` 는 예외(`GameAudio` 가 경고로 잡음), `StopAmbience` 는 코루틴 안 예외 로그(시험 F2). **통합이 연결해야 환경음이 돈다** |
| `Ambience_Source` | `사무실환경음` · playOnAwake · loop · 볼륨 0.3 | **지금 게임 내내 사무실 소리가 난다**(현장·심문실·엔딩 포함). 명세 1장 "환경음이 전혀 나오지 않는다" 와 다르다. `GameAudio` 를 채우면 첫 구역부터 칸 값으로 바뀐다 |
| `BGM_Source` 볼륨 | 1 | 제안 0.35 ⚠ (명세 6장) |
| `uiSource` | `Voice_Source`(볼륨 1)에 연결 | 이름만 다르고 쓰는 데 문제없다 |

### 5-2. `Assets/Yeonju/AudioManager.cs` (채연주)

> **재작업 1(0장)에서 ①·②·③ 을 고쳤다.** ④·⑤ 는 그대로다. 아래 표의 줄 번호는 고치기 전 파일 기준

| | 줄 | 내용 | 고치는 법(제안) |
|---|---|---|---|
| ① | `:51`·`:64`·`:99`·`:111`·`:154` | 페이드가 `Time.deltaTime` 이라 `timeScale 0` 에서 멈춘다(시험 C) | `Time.unscaledDeltaTime`. 고치면 4-1 미루기가 없어도 된다 |
| ② | `:46`·`:95`·`:153` | 페이드 기준 볼륨이 "부를 때의 볼륨" 이다. 페이드 도중 다시 부르면 반쯤 줄어든 볼륨이 새 기준이 되어 **계속 작은 채로 남고**, 0 이었으면 `0.5f`(`:66`·`:70`)로 튄다(인스펙터 값 0.35 보다 크다) | `Awake` 에서 소스별 기준 볼륨을 기억해 그 값으로 키운다 |
| ③ | `:113`·`:117` | 환경음 키우기 목표가 `0.4f` 고정 — `Ambience_Source` 인스펙터 볼륨(0.3)이 첫 전환 뒤 무시된다. **3층에서 환경음 크기를 인스펙터로 정할 수 없다** | ②와 같이 기준 볼륨으로 |
| ④ | `:38`·`:87` | 같은 클립이 재생 중이면 건너뛴다 — `StopBGM` 이 줄이는 도중(1.5초 안) 같은 곡을 다시 부르면 건너뛰어 그대로 꺼진다 | `Stop` 페이드 중이면 건너뛰지 않기. 지금 배치안에서는 끄고 1.5초 안에 같은 곡으로 돌아오는 흐름이 없다 |
| ⑤ | `:9~12` | 소스가 비어 있으면 모든 메서드가 `NullReferenceException` | 소스 null 검사. 5-1 의 빈 `ambienceSource` 가 이 경우다 |
| — | `AudioSystem.cs` | `AudioManager` 와 거의 같은 싱글턴 한 벌 더(이미 `205_audio_sequence.md` 1장·`ProjectAudit` 에 적힘) | — |

②·③ 은 3층 볼륨 조정에 직접 걸린다. 발표 전에 고치려면 채연주 요청 또는 3-1절 절차(확인 후 직접)로 — 판단은 브레인(판단 요청 ③) → **브레인이 3-1절로 고치기로 정함(0장)**

## 6. 통합 메모 (`Main_Scene` — 사용자 직접 머지)

1. **`@AudioSystem` 의 `AudioManager.ambienceSource` 에 자식 `Ambience_Source` 를 연결한다**(5-1) — 하지 않으면 환경음 칸을 채워도 소리가 바뀌지 않는다
2. `BGM_Source` 볼륨 0.35 ⚠ (3층) — `AudioManager` 가 시작할 때 이 값을 BGM 목표로 읽는다(또는 `AudioManager.bgmVolume` 칸에 직접). 환경음 크기는 `AudioManager.ambienceVolume` 칸(기본 0.4) — 재작업 1(0-2)
3. **`GameAudio`** 를 늘 켜진 `GameManager` 에 붙인다(씬에 하나). 제안 배치 ⚠ (명세 6장):

| 칸 | 음원 (`Assets/Yeonju/Audio/`) |
|---|---|
| `openingBgm` | 비움 (전화벨이 주인공) |
| `openingAmbience` | `2_Ambience/사무실환경음335715.wav` |
| `fieldBgm` | `1_BGM/` 현장 조사 셋 중 하나 — `현장 조사 BGM (Crime Scene Investigation)`·`현장조사 BGM 2 (Crime Scene Investigation)`·`현장조사584118` |
| `fieldAmbience` | 비움 (명세 제안 없음 — 비우면 현장에서 사무실 소리가 꺼진다) |
| `interrogationBgm` | `1_BGM/취조실 BGM (Interrogation Room).wav` |
| `interrogationAmbience` | `2_Ambience/취조실 시계소리187930.wav` |
| `breakBgm` | `1_BGM/조용한 단서.wav` |
| `breakAmbience` | 비움 (심문실 시계 소리 유지, 4-3) |
| `fadeSeconds` | 1.5 ⚠ |

   - 환경음 칸을 하나라도 채우면 **오프닝 칸이 비었을 때 시작하자마자 지금의 사무실 소리가 꺼진다**(4-3). 사무실 소리를 살리려면 `openingAmbience` 에 같은 파일을 넣는다(같은 클립이면 끊김 없이 이어진다)
   - 확인 로그: 바뀔 때마다 `[GameAudio] Field: BGM <이름> / 환경음 끔` 한 줄. 진입 안내로 시간이 멈춘 채 바뀌면 끝에 `(시간 정지 중 — 페이드 없이)`
4. 효과음 칸 (제안 ⚠, 모두 `3_SFX/`·`4_UI/`)

| 컴포넌트 (붙은 곳) | 칸 | 제안 |
|---|---|---|
| `RoomDoor` (`Field/RoomDoors/Door_<room>` — 프리팹 `Field.prefab` 안) | `openClip` / `closeClip` | `문 소리_369622` / `끼익 소리_383815` |
| `ZoneDoor` (오프닝 사무실 출구·현장 출구) | `useClip` | `문 소리_369622` |
| `SuspectEntrance` (용의자 모델 다섯) | `sitClip`·`standClip` | `의자 끄는 소리_649068` |
| `Inter_Manager` | `playerSitClip` | `의자 끄는 소리_649068` |
| `EvidencePickup` (현장 증거마다 — `Field.prefab`) | `pickupClip` | `카메라 돌아가는 소리_826896` 또는 `4_UI/종이 넘기는 소리_248045` |
| `FieldInteractable` (증거 가구 6 · 미끼 10 — `Field.prefab`) | `openClip` | 서랍·문 `끼익 소리_383815`, 금고 `열쇠 소리_387714` |

   - 증거·가구·문은 `Field.prefab` 안이라 칸마다 손으로 넣으면 수가 많다. 같은 값이면 에디터에서 여러 개를 골라 한 번에 넣는다
5. **`UiClickSound`** (`clickClip` = `4_UI/버튼 누르는 소리_677861`): 메인 캔버스들 — 심문 UI·기록 화면·안내판·쉬는 시간·엔딩·수첩. `exclude` 에 자기 소리가 따로 있는 버튼(수첩 닫기 버튼 등 — `NotebookManager.CloseNotebook` 이 `notebookCloseClip` 을 낸다, `Assets/Sleepyeon/SourceCode/NotebookManager.cs:112~114`)을 넣는다. 쉬는 시간 감정 목록처럼 열 때 만드는 버튼에도 소리가 필요하면 그 패널 오브젝트에 하나 더 붙인다(4-8)
6. 로그인 화면 BGM(`Login.unity`, `시작장면.wav`)은 코드 없이 씬 값 — 명세 6장대로 통합 몫(한지호 폴더, 사용자 머지)
7. 3층(사용자): 구역마다 BGM·환경음, 현장 진입 안내 때 소리가 한 번에 바뀌는 것이 괜찮은지(4-1), 효과음이 거슬리지 않는지, 착석 소리 시점(4-7), 볼륨

## 7. 판단 요청 (브레인)

1. **`FieldInteractable.closeClip`** — 닫는 동작이 없어 만들지 않았다(4-5). 이대로 둘지
2. **쉬는 시간 빈 칸 = 심문실 칸 유지**(4-3, ⚠3 과 다르게 함). 이대로 둘지
3. **`AudioManager` ②·③**(5-2) — 3층 볼륨 조정에 걸린다. 채연주 요청으로 할지, 발표 뒤로 둘지 → 브레인 결정: 3-1절로 고침(0장)
4. 명세 1장 "환경음이 전혀 나오지 않는다" 는 사실과 다르다 — 지금은 사무실 소리가 게임 내내 난다(5-1). 명세 고칠지

## 문서 영향

- `Docs/202_interrogation.md` 1장 스크립트 표: 신규 `GameAudio`(구역별 BGM·환경음, `GameManager` 에 1개, `AudioManager` 를 쓴다)·`Sfx`(정적, 효과음 도우미)·`UiClickSound`(캔버스마다, 버튼 클릭 소리) 세 줄. 기존 `RoomDoor`(`openClip`·`closeClip`)·`ZoneDoor`(`useClip`)·`SuspectEntrance`(`sitClip`·`standClip`)·`Inter_Manager`(`playerSitClip`)·`EvidencePickup`(`pickupClip`)·`FieldInteractable`(`openClip`, 기존 `sfx` 보다 먼저) 줄에 선택 소리 칸
- `Docs/205_audio_sequence.md` 1장: `AudioManager` 를 이제 `GameAudio`(BGM·환경음)와 `Sfx`(효과음·UI)가 부른다. 환경음 키우기 목표 0.4 고정·페이드 `Time.deltaTime`·볼륨 기준 문제(5-2). `Main_Scene` 의 `ambienceSource` 연결은 통합 뒤 값으로
- `Docs/201_common.md` 8장 핵심 클래스 인덱스: `GameAudio`·`Sfx`·`UiClickSound` (Jeong)
- `Docs/Specs/Sound_Hookup.md` 1장: 지금 사무실환경음이 게임 내내 난다는 사실(5-1), 4장 `FieldInteractable` 은 `openClip` 만(4-5) — 브레인 판단 뒤
