---
task: UNITY-261
role: S2
integration_group: sound-leak
---
# 명세: 사운드 붙이기 — 구역별 BGM·환경음, 주요 효과음

- 작성: `[브레인]` 세션, 2026-10-16. **상태: 확정**(⚠ 항목은 제안값 — 통합 3층에서 들어 보고 정한다)
- Jira **UNITY-261**
- 범위: **S2 는 `Assets/Jeong/` 만.** 음원(`Assets/Yeonju/Audio/`, `Assets/Sleepyeon/Sound/`)과 `AudioManager`(`Assets/Yeonju/AudioManager.cs`)는 **채연주·김서연 것 — 고치지 않고 쓰기만 한다.** 씬·프리팹·`Server/` 는 건드리지 않는다(연결은 통합 몫, 6장)
- 병렬: UNITY-262(비밀 누설 연출, `ChatManager`·`Inter_UI`)와 같은 통합으로 묶는다(`integration_group: sound-leak`). **이 작업은 `ChatManager`·`Inter_UI` 를 바꾸지 않는다**

## 1. 왜 하나

사용자(2026-10-16): "사운드가 좀 부족하지 않나". 확인해 보니 **BGM 이 게임 어디에서도 나오지 않는다.** (정정 2026-10-16, S2 발견: 환경음은 `Main_Scene` `@AudioSystem` 의 `Ambience_Source` 가 `사무실환경음` 을 playOnAwake 로 **게임 내내** 틀고 있다 — 구역과 무관. 그리고 `AudioManager.ambienceSource` 칸이 비어 있어 `PlayAmbience` 가 그 소스를 쓰지 못한다 → 통합이 연결하고 playOnAwake 를 끈다, 6장) 채연주가 BGM 6·환경음 6·효과음·UI 소리를 넣어 두었고 `AudioManager`(BGM 크로스페이드·환경음·효과음·UI 소스 넷, `DontDestroyOnLoad` 싱글턴)도 `Main_Scene` 에 있지만, `PlayBGM`·`PlayAmbience`·`PlaySFX` 를 부르는 코드가 하나도 없다. 지금 나는 소리는 오프닝 전화벨·수신음·독백 타자기, 발소리, 수첩·타이머 소리 정도다.

> **2026-10-16 통합 반영 (씬 PR #557).** 위 정정의 두 사실 — `ambienceSource` 가 비어 있고 `Ambience_Source` 가 playOnAwake 라 사무실 환경음이 게임 내내 났다 — 은 통합에서 고쳤다(`ambienceSource` ← `Ambience_Source`, playOnAwake 끔, `bgmVolume` 0.35·`ambienceVolume` 0.4). 지금 구역별 소리는 `GameAudio` 가 정한다 — 씬 값은 `202_interrogation.md` 1장, `AudioManager` 는 `205_audio_sequence.md` 1장

## 2. 확정 결정 (2026-10-16)

| 항목 | 결정 |
|---|---|
| 방식 | `AudioManager` 를 **그대로 쓴다**(고치지 않음). 없으면 조용히 아무것도 안 한다 |
| 음원 | 이미 있는 것만 쓴다. 어느 음원을 어디에 쓸지는 **인스펙터 값** — 4장은 제안(⚠), 통합 3층에서 사용자가 들어 보고 고른다 |
| 비우면 | 모든 새 필드가 비어 있으면 **지금 동작 그대로**(소리 없음) |
| 볼륨 | 전체 볼륨(`VolumeSettings` → `AudioListener.volume`, 로그인·쉬는 시간 소리 버튼)이 모든 소리에 곱해진다 — 따로 할 일 없음. BGM·효과음 따로 조절은 발표 뒤(체크리스트 D) |

## 3. `GameAudio` (신규, `Assets/Jeong/Scripts/GameAudio.cs`) — 구역별 BGM·환경음

- 필드(`[SerializeField] private` + `[Tooltip]`): 구역마다 `AudioClip bgm`·`AudioClip ambience` — `opening*`, `field*`, `interrogation*`, 그리고 쉬는 시간·종료(라운드 `Break`·`Final`)용 `breakBgm`·`breakAmbience`. `fadeSeconds = 1.5f` ⚠. 엔딩은 필드 없이 **BGM·환경음을 끈다**(영상 소리만)
- 구독: `GameFlowManager.Instance.OnZoneChanged(prev, next)` — `next` 에 맞는 BGM·환경음으로 바꾼다. 구독할 때 이미 `Current` 가 정해져 있으면 그 구역으로 한 번 적용(씬 다시 부르기 — `GameRestart` — 뒤 오프닝 포함). 심문실에서는 `RoundState.Instance.OnPhaseChanged` 도 본다 — `Break`·`Final` 이면 쉬는 시간 음원, `Interrogating` 이면 심문실 음원
- 호출: `AudioManager.Instance.PlayBGM(clip, fade)`·`PlayAmbience`·`StopBGM`·`StopAmbience`. 클립이 비면 그 소스는 **끈다**(이전 구역 소리가 남지 않게) ⚠ — 다르게 판단하면 보고서에
- **시간 정지 대비**: `AudioManager` 의 페이드는 `Time.deltaTime` 으로 돈다. 조력자 대사 등으로 `Time.timeScale == 0` 일 때 구역이 바뀌면 페이드가 멈춘다 — 그때는 `fade = 0` 으로 부르는 등 `GameAudio` 안에서 피한다(`AudioManager` 는 고치지 않는다). 실제로 그런 순간이 있는지(현장 진입 안내 `FieldEntryGuide` 등) 코드에서 확인해 보고서에
- `AudioManager` 는 `DontDestroyOnLoad` 라 다시 하기(씬 다시 부르기) 뒤에도 살아 있다 — 새 씬의 `GameAudio` 가 다시 구독해 오프닝 음원으로 바꾸는지 확인(옛 씬 구독이 남지 않게 `OnDisable`·`OnDestroy` 해제)
- 관리자 없는 씬(팀원 연습 씬): 아무것도 안 한다(경고 한 줄 이하)

## 4. 효과음 — 지금 스크립트에 선택 필드로

공통 도우미 `Sfx.Play(AudioClip clip, float volume = 1f)`(신규 정적 클래스, `Assets/Jeong/Scripts/Sfx.cs`): `AudioManager.Instance` 가 있으면 `PlaySFX`, 없으면 카메라 위치에서 `AudioSource.PlayClipAtPoint`. 클립이 null 이면 아무것도 안 한다.

| 지점 | 스크립트(모두 `Assets/Jeong/Scripts`) | 새 필드 | 소리 — 씬 값 (2026-10-20 확정) |
|---|---|---|---|
| 현장 방 문 열림·닫힘 | `RoomDoor`(`Open`·`Close`, `instant` 일 때는 소리 없음) | `openClip`·`closeClip` | `Sfx_Door_Short` / `Sfx_Door_Short` (끼익 안 씀) |
| 오프닝 사무실 문·현장 출구 문 통과 | `ZoneDoor`(전환을 시작할 때) | `useClip` | `Sfx_Door_Short` |
| 용의자 착석·일어남 | `SuspectEntrance`(앉기 시작·일어나기 시작) | `sitClip`·`standClip` | ~~비움~~ `Sfx_Sit_Soft`(2026-10-20 UNITY-269, 씬 PR #591) |
| 플레이어 착석 | `Inter_Manager`(좌석으로 이동이 끝날 때) | `playerSitClip` | ~~비움~~ `Sfx_Sit_Soft`(2026-10-20 UNITY-269, 씬 PR #591) |
| 증거 줍기 성공 | `EvidencePickup`(서버 획득 성공 콜백) | `pickupClip` | `Sfx_Camera_Short` |
| 미끼·조작 가구 열기·닫기 | `FieldInteractable`(움직임 시작) | `openClip`·`closeClip`(가구마다) | 문·서랍·액자 `Sfx_Door_Short`(열기·닫기), 금고 `Sfx_Key_Short` / `Sfx_Door_Short`, 들여다보기·뒤지기 `Sfx_Paper_Short`(열기만), 캐리어·상자·대기실 치우기 ~~`의자 끄는 소리_649068`~~ ~~`Sfx_Door_Short`(#574)~~ `Sfx_Furniture_Short`(2026-10-20 UNITY-272, 씬 PR #591), 대기실 메이크업 상자 `MakeupChest` `Sfx_Furniture_Short`(열기·닫기, #591) |
| 버튼 클릭 | **신규** `UiClickSound`(`Assets/Jeong/Scripts/UiClickSound.cs`) — 붙은 오브젝트 아래 모든 `Button`(꺼진 것 포함)에 `Start` 에서 클릭 소리를 붙인다. `exclude` 목록 | `clickClip`, `exclude[]` | `버튼 누르는 소리_677861`(UI 소스 — `PlayUISound`) |

> **2026-10-20 통합 반영 (UNITY-267·268, 씬 PR #566).** `Sfx_*` 는 원본을 첫 한 번만 자른 판(`Assets/Jeong/Audio/Sfx/`, 명세 `Specs/Sfx_Trim.md`). 처음 제안한 원본(끼익·문·카메라·종이·열쇠)은 길고 반복 녹음이라 10-16 에 비웠다가 잘린 판으로 다시 넣었다. 채팅 소리는 `Specs/Chat_Sfx.md`, 누설 삐는 `Specs/Leak_Cue.md`. 보고 `Reviews/2026-10-20_Integration_SfxChat.md`

- 소리 때문에 동작 순서가 바뀌면 안 된다 — 재생은 그 자리에서 부르고 기다리지 않는다
- 수첩(김서연 `Paper Flip`)·타이머·전화·독백·발소리는 **그대로**(이미 있음)

## 5. 쓰지 않을 것 / 하지 않을 것

- 팀원 폴더 스크립트(`Assets/Yeonju`·`Assets/Sleepyeon`·`Assets/Jiho`) 수정, `AudioManager`·`AudioSystem` 수정 — 고칠 것이 보이면 보고서에 파일·줄·이유
- 오디오 믹서·BGM/효과음 따로 조절(발표 뒤)
- 서버 변경

## 6. 통합 몫 (`Main_Scene` — 사용자 직접 머지)

- **`@AudioSystem` 의 `AudioManager.ambienceSource` ← `Ambience_Source` 연결, `Ambience_Source` 의 playOnAwake 끔**(지금은 사무실 환경음이 게임 내내 나온다 — S2 발견)

- `GameAudio` 를 늘 켜진 곳(`GameManager` 등)에 붙이고 4장·3장 음원 연결. `UiClickSound` 를 메인 캔버스들(심문 UI·기록 화면·안내판·쉬는 시간·엔딩·수첩)에
- `AudioManager` 의 BGM 소스 볼륨은 인스펙터 값(페이드가 그 값으로 돌아간다 — 코드 줄 `AudioManager.cs:66·70`) — 3층에서 정한다 ⚠ 0.35
- **로그인 화면 BGM**: `Login.unity` 에 `AudioSource`(playOnAwake·loop, `시작장면.wav`) — 코드 없이 씬 값 ⚠. `Login.unity` 는 한지호 폴더라 사용자 머지
- 3층(사용자 — 들어 보고 고르기): 구역마다 BGM·환경음, 효과음이 거슬리지 않는지, 볼륨
- 제안 배치 ⚠: 오프닝 = 환경음 `사무실환경음`(BGM 없음 — 전화벨이 주인공) / 현장 = BGM `현장 조사 BGM` 셋 중 하나 / 심문실 = BGM `취조실 BGM` + 환경음 `취조실 시계소리` / 쉬는 시간·종료 = BGM `조용한 단서` / 엔딩 = 끔

## 7. 테스트 (S2)

- 배치모드 컴파일 error CS 0(디스크 여유 먼저)
- 새 필드가 빈 지금 씬 = 지금 동작(소리 없음, 예외 없음) — 코드 경로 대조
- 가능하면 스크래치 프로젝트 PlayMode 로: 구역 전환 → `PlayBGM` 호출, `timeScale 0` 중 전환, 다시 하기 뒤 구독 하나만 — 필수 아님

## 8. 문서 영향 (S2 보고서 끝에)

`202_interrogation.md` 스크립트 표(새 클래스 셋, 기존 다섯의 새 필드), `205_audio_sequence.md` 1장(`AudioManager` 를 `GameAudio` 가 쓴다), `201_common.md` 클래스 표.

## 8-1. S2 뒤 브레인 결정 (2026-10-16, PR #517)

- `FieldInteractable.closeClip` 은 없다 — 가구에 닫는 동작이 없다(받아들임)
- 쉬는 시간 칸이 비면 끄지 않고 **심문실 음원을 유지**한다(⚠3 대신 — 받아들임)
- 시간 정지는 실제로 있다(현장 진입 안내 `HelperDialogueTrigger` 가 들어서자마자 `timeScale 0`) — `GameAudio` 가 바꾸기를 미루고 멈춰 있으면 페이드 없이 바꾼다(받아들임)
- `AudioManager`(채연주) 의 볼륨 문제 — 페이드 도중 다시 부르면 볼륨 기준이 줄어든 채 남음, 환경음 키우기 목표 0.4 고정 — 는 **S3 가 실제 흐름(구역·단계 전환 간격)에서 걸리는지 확인**한다. 걸리면 채연주에게 알린 뒤 최소 수정 재작업(바인딩 3-1), 아니면 발표 뒤

> **2026-10-16 통합 반영.** ① **`FieldInteractable.closeClip` 은 UNITY-265(코드 PR #544)로 생겼다** — 닫기 시작할 때 `Sfx.Play`. 4장 표 `FieldInteractable` 행의 `openClip`·`closeClip` 은 이제 둘 다 있다. ② **시간 정지 결정의 전제("들어서자마자")는 실제 배치와 달랐다** — 진입 안내는 들어선 자리가 아니라 첫 걸음(약 0.1 m)에 시간을 멈춰, 보통은 페이드가 대사 8초 동안 중간 볼륨에 멈췄다(S3 F2). **`AudioManager` 최소 수정**(재작업 1 `4912fd1` — 페이드 `Time.unscaledDeltaTime`, 키우기 목표 `bgmVolume`·`ambienceVolume` 칸)으로 해결됐고, `GameAudio` 의 "멈춰 있으면 페이드 없이"·물리 3번 미루기는 무해해 남았다. ③ 볼륨 문제는 S3 가 실제 흐름에서 걸리는 것을 확인했고(F1 — 짧은 간격 전환에서 볼륨 기준이 줄어든 채 남음) 같은 최소 수정(바인딩 3-1, 사용자 승인)과 `GameAudio` 의 "줄이기가 끝날 때까지 다음 바꾸기 미루기" 로 닫혔다(S3 재확인 통과). 그래서 2장 "`AudioManager` 를 그대로 쓴다(고치지 않음)", 3장 "`AudioManager` 의 페이드는 `Time.deltaTime`", 6장 "BGM 소스 볼륨은 인스펙터 값(`AudioManager.cs:66·70`)" 은 지금 사실과 다르다 — 크기는 `AudioManager.bgmVolume`·`ambienceVolume` 칸으로 정한다(`205_audio_sequence.md` 1장). ④ 3층에서 6장 제안과 달라진 씬 값: 심문실 BGM `조용한 단서`(제안 `취조실 BGM` 이 긴박해서 — 쉬는 시간과 같은 곡), 방 문·출구·증거 줍기와 대부분의 가구 소리는 **비움**(원본 음원이 길고 반복 녹음이라 잘린 음원 UNITY-267 대기, 사용자 결정). 전체 씬 값은 `202_interrogation.md` 1장

## 9. ⚠ 확인 필요

- ⚠1 4장·6장 음원 배치 — 3층
- ⚠2 `fadeSeconds` 1.5초, BGM 볼륨 0.35
- ⚠3 클립이 빈 구역에서 이전 소리를 끄는 것
