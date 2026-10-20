# 205 — 오디오 · 오프닝/전화 연출 · 자막 (Assets/Yeonju)

> 소유: 연주. 스크립트 `Assets/Yeonju/*.cs`, 오디오 `Assets/Yeonju/Audio/`, 씬 `Interrogation Room.unity`, `YJ_Test_Scene.unity`, 프리팹 `Office Room.prefab`, `Interragation Room.prefab`.
> 기획 근거: `SUMMARY.md` 코어 루프 1~2단계, `100_game_design.md` 7장.

## 1. 구성 요소

| 클래스 | 역할 | public API |
|---|---|---|
| `AudioManager` | 싱글톤(`Instance`, DontDestroyOnLoad). 소스 4개: BGM(페이드 크로스), 앰비언스(루프), SFX(PlayOneShot), UI. **2026-10-16 최소 수정(UNITY-261 재작업, 코드 PR #517 — 채연주 폴더, 바인딩 3-1·사용자 승인)**: 키우기 목표가 칸이 됐다 — `bgmVolume`(0 이하면 `Awake` 때 BGM 소스 볼륨, 그것도 0 이면 0.5)·`ambienceVolume`(기본 0.4, 전에는 0.4 고정). 페이드 다섯은 `Time.unscaledDeltaTime` 이라 시간 정지(`timeScale 0` — 조력자 대사) 중에도 끝까지 간다. **크기는 소스가 아니라 이 두 칸으로 정한다** — Play 중에 소스 볼륨을 바꾸면 다음 키우기가 칸 값으로 덮는다(`bgmVolume` 은 `Awake` 에서 한 번만 읽는다). 줄이기 시작 볼륨·끄기 뒤 복원·공개 API·싱글턴은 그대로. **남은 것**: `PlayBGM`·`PlayAmbience` 첫 줄의 조기 반환(같은 곡이 재생 중이면 건너뜀 — 줄이는 중인 이전 곡도 "재생 중" 이다)과 소스 null 검사 없음(소스가 비면 `NullReferenceException`). 이제 `GameAudio`(BGM·환경음)와 `Sfx`(효과음·UI)가 부른다(`Assets/Jeong`, `202_interrogation.md` 1장 — `GameAudio` 는 같은 곡을 다시 요청하지 않고 줄이기가 끝날 때까지 다음 바꾸기를 미뤄 조기 반환을 피한다). 파일은 CP949 그대로다(L1). **`Main_Scene` `@AudioSystem` 씬 값**(2026-10-16 통합, 씬 PR #557): `ambienceSource` ← 자식 `Ambience_Source`(전에는 비어 있었다), `Ambience_Source` playOnAwake 끔(전에는 사무실 환경음이 구역과 무관하게 게임 내내 났다), `bgmVolume` **0.35**, `ambienceVolume` **0.4** | `PlayBGM(clip, fade, loop)`, `StopBGM(fade)`, `PlayAmbience(clip, fade)`, `StopAmbience(fade)`, `PlaySFX(clip, vol)`, `PlayUISound(clip, vol)`, 인스펙터 `bgmSource`·`ambienceSource`·`sfxSource`·`uiSource`, **`bgmVolume`(0 = 시작 때 소스 볼륨)·`ambienceVolume`(0.4)(2026-10-16)** |
| `AudioSystem` | `AudioManager` 와 거의 같은 싱글톤(소스: BGM/앰비언스/SFX/Voice) | ⚠ 중복. 씬 사용 0 — 하나로 정리 |
| `OpeningSequence` | 시작 시 플레이어·카메라의 모든 MonoBehaviour 비활성 + 커서 잠금 → 독백 `monologueLines[]` 를 타자기 효과(글자당 `typingSpeed`, 음원 `trimStartTime` 부터 재생)로 출력 → 페이드 패널 해제 → `phoneTrigger.StartPhoneRinging()` → 스크립트 복구, 커서 해제 | 인스펙터 |
| `PhoneTrigger` | 전화벨 재생(`StartPhoneRinging`, 받을 때까지 `loop = true`). 트리거 안에서 이동 입력 시 안내 자막, E 키(`answerKey`)로 수신 → 벨 정지·수신음(`acceptAudioSource`) → 반장 대사 `callLines` 4줄(`lineSeconds` 2.5초씩) → 문 안내(`doorGuide`)를 띄운 채 유지하고 그 순간 `onCallFinished` 한 번 (2026-10-14, UNITY-253) | `StartPhoneRinging()`, `onCallFinished`(UnityEvent) |
| `PhoneSequence` | 구버전: 30초 타이머 후 자동 벨, M 수신 (`Debug.Log` 안내) | ⚠ `PhoneTrigger` 와 중복. 하나로 |
| `TypewriterEffect` | 단일 TMP 에 `fullText` 를 타자기 효과로 출력 (자막 범용) | 인스펙터 |
| `ShowTextOnInput` | 첫 이동 입력 시 미리 적어둔 자막 표시 | — |
| `ConsoleToUI` | `Application.logMessageReceived` 를 받아 **모든 Debug.Log 를 화면 자막**으로 3초 표시 | ⚠ 디버그 로그가 그대로 플레이어에게 노출됨. 자막 전용 API 로 분리 권장 |
| `PlayerFootsteps` | CharacterController 수평 속도 + 입력이 있을 때 `stepInterval` 마다 발소리(피치 0.95~1.05) | 인스펙터 |

- 전체 볼륨은 `VolumeSettings`(`Assets/Jeong`, `AudioListener.volume`, `PlayerPrefs MasterVolume`)가 모든 `AudioSource` 위에 곱한다. `AudioManager` 의 소스별 볼륨과 별개다 (2026-10-14, UNITY-254, `202_interrogation.md`)

## 2. 오프닝 흐름 (Office Room)

```
Scene 시작 → OpeningSequence.Start: 플레이어 조작 OFF, 페이드 패널 ON, 커서 잠금
  → 1.0s → 독백 4줄 (줄마다 타자기 글자당 0.1s, 줄 끝 1.5s)
  → 페이드아웃 fadeDuration
  → PhoneTrigger.StartPhoneRinging()  (벨 루프)
  → 조작 ON, 커서 해제 (⚠ 이후 PlayerController 가 다시 잠금 — 커서 정책 통일 필요)
플레이어가 전화기 트리거 진입 + 이동 → "[안내] 전화기 근처…" → E → 벨 정지, 수신음
  → 반장 대사 4줄 (2.5s씩) → 문 안내 (그대로 둠) → onCallFinished
  → 사무실 문 ZoneDoor.Unlock → 현장으로 출발 [E] → 현장
```

- **`Main_Scene` 상태 (2026-09-17, PR #168).** 정본 프리팹은 `Assets/Main/Office Room.prefab`(파일명 끝 공백 제거, guid 유지)이다. 씬의 인스턴스 `Office Room` 과 `Player (Office)` 는 **루트만 비활성**으로 저장돼 있고 그 안(`INTERACTION` 포함)은 활성이다 — **루트와 `Player (Office)` 를 켜고 `Player (Interrogation)` 을 끄면 오프닝이 돈다**(독백 타자기 → 약 40초 뒤 조작 복귀 → 전화기 접근 감지 → 안내 패널. 콘솔 에러 0). 켜고 끄는 일은 게임 흐름 관리자가 맡는다(`Specs/Game_Flow_Manager.md`). 오프닝은 발표 시연에 포함한다(2026-09-17 확정)
- **카메라.** 플레이어를 한쪽만 켜면 카메라는 1대다. **둘을 동시에 켜면** `MainCamera` 태그 카메라 2대·`AudioListener` 2개가 되고 `Camera.main` 이 어느 쪽을 잡을지 보장되지 않는다(실측에서는 `Player (Office)`). 그래서 흐름 관리자는 이전 플레이어를 끈 뒤에 다음 플레이어를 켠다
- **음원 3종 재연결 완료 (UNITY-218, PR #174, 2026-09-17).** 2026-08-31 음원 폴더 구조화(`a3e6900`) 때 `.meta` 가 따라가지 않아 정본 프리팹의 AudioClip 참조 3곳이 끊겨 있었다. 다시 연결한 곳: `INTERACTION/Opening_Canvas` 의 `OpeningSequence.typewriterClip` ← `Audio/4_UI/Typewriter.mp3`, `INTERACTION/Phone_System/Ringtone_Audio` 의 `AudioSource.clip` ← `Audio/3_SFX/Ringtone_Audio.wav`, `INTERACTION/Phone_System/Accept_Audio` 의 `AudioSource.clip` ← `Audio/3_SFX/Accept_Audio.wav`. Play Mode 에서 타자기(독백 중 재생, 줄 끝에서 멈춤)와 전화벨(독백 직후 약 38초)을 확인했다. `Assets/Yeonju/Office Room.prefab` 사본은 끊긴 채로 남아 있다(연주 몫)
- ~~**⚠ 수신음은 재생 경로가 없다.**~~ **해소 (2026-10-14, UNITY-253 — 코드 PR #433, 씬 PR #456).** `PhoneTrigger.acceptAudioSource` ← `INTERACTION/Phone_System/Accept_Audio`(`playOnAwake = false` 그대로). 받는 순간 코드가 재생한다
- ~~**⚠ 전화벨은 `loop = false`, 길이 23초다.**~~ **해소 (2026-10-14, UNITY-253).** `StartPhoneRinging()` 이 울릴 때 `loop = true` 로 두어 받을 때까지 반복한다(프리팹의 `loop` 값과 무관). 통합 실측: 울린 지 65초 뒤에도 재생 중
- ~~**⚠ 전화 수신 뒤의 연출이 프리팹에 없다.**~~ **해소 (2026-10-14, UNITY-253).** 받으면 반장 대사 4줄(`callLines`, 2.5초씩 — 사용자 확정) 뒤 문 안내를 남기고, `PhoneTrigger.onCallFinished` → 사무실 문 `ZoneDoor.Unlock` 으로 현장 출구를 연다(위 흐름도). 통합 보고 `Reviews/2026-10-14_Integration_OpeningNotebookLogin.md` 2-1
- **흐름 관리자 연결 (PR #182, 2026-09-18).** `Office Room` 과 `Player (Office)` 는 `GameFlowManager` 의 Opening 구역이다. 저장된 `startZone` 은 Interrogation 이라 Play 직후에는 오프닝이 돌지 않고, Play 중 `GameManager` 의 `GameFlowManager` 우클릭 `검증: Opening 으로` 로 들어간다. **→ 2026-10-14 부터 `startZone = Opening` 이라 Play 하면 오프닝부터 돈다**(씬 PR #445). 통합 세션의 실측: **오프닝은 재진입 때 다시 돌지 않는다**(`OpeningSequence.Start` 는 처음 켜질 때 한 번). **연출 도중 구역을 떠나면 `Player (Office)` 의 스크립트가 꺼진 채 남는다** — "다시 하기"(N) 명세 때 다뤄야 할 재료
- ~~**⚠ 오프닝 → 현장 출구가 없다.**~~ **해소 (2026-10-14, UNITY-97 — 코드 PR #418, 씬 PR #445).** `Door_1` 에는 여전히 콜라이더도 문 스크립트도 없어(2026-09-17 통합 조사) 문 뒤 `ZoneTriggerVolume`(쓰지 않은 채 2026-10-16 삭제, #511) 대신 **사무실 문(로컬 z −4.4) 앞 바닥 트리거 `INTERACTION/FieldExitDoor` 에 `ZoneDoor`**(target `Field`)를 두었다. 트리거 안에서 `현장으로 출발 [E]`(`Opening_Canvas/FieldExitPrompt`, 화면 가운데 아래 — 독백·전화 안내 패널과 겹치지 않음) → E → 화면이 어두워졌다(`ScreenFader`) 현장 복도 시작 자리에서 밝아진다. **지금은 처음부터 열려 있다**(`startLocked = false`) — 전화 수신 신호를 `ZoneDoor.Unlock()` 에 잇고 `startLocked` 를 켜는 일은 오프닝 연출 통합(UNITY-253, `Specs/Opening_Phone.md`) 몫. **→ 2026-10-14 부터 잠긴 채 시작하고(`startLocked = true`) 전화 대사가 끝나면 `PhoneTrigger.onCallFinished` → `ZoneDoor.Unlock` 으로 열린다**(씬 PR #456). 상세 `Specs/Field_Flow_Timer.md` 4장, `Reviews/2026-10-13_Integration_FieldBundle.md` 3장
- ~~⚠ 확인 필요: 오프닝 독백의 실제 대사(스토리 공개 범위). 인스펙터에만 있음~~ **해소 (2026-10-14, 씬 PR #456).** 독백은 4줄(8줄에서 줄임, 사용자 확정), 글자당 0.1초(`typingSpeed` — 사용자 확정, 0.05 는 너무 빠름), 줄 사이 1.5초(`OpeningSequence.cs` 코드 상수). 문구의 정본은 `Assets/Main/Office Room.prefab` 의 `OpeningSequence.monologueLines`(인스펙터)

## 3. 사운드 목록

`Assets/Yeonju/Audio/` 하위 폴더별 파일 (⚠ 확인 필요: 목록·용도 표를 여기 채울 것). 현재 코드에서 참조하는 용도: 타자기, 전화벨, 수화기, 발소리, 수첩 닫힘(Sleepyeon), 탭 전환·팝업(Sleepyeon), 타이머 경고(Sleepyeon). **2026-10-16(UNITY-261)부터** 구역 BGM·환경음(`GameAudio` — `1_BGM/현장 조사 BGM (Crime Scene Investigation)`·`조용한 단서`, `2_Ambience/사무실환경음335715`·`취조실 시계소리187930`), 의자 끄는 소리(`3_SFX/의자 끄는 소리_649068`)·버튼 소리(`4_UI/버튼 누르는 소리_677861`)도 쓴다 — 어디에 무엇을 넣었는지는 `202_interrogation.md` 1장 씬 값. **2026-10-20(UNITY-267·268, 씬 PR #566)부터 효과음은 원본을 첫 한 번만 자른 판 `Assets/Jeong/Audio/Sfx/`** 를 쓴다 — `Sfx_Door_Short`(문·서랍·액자·출구)·`Sfx_Camera_Short`(증거 줍기)·`Sfx_Paper_Short`(들여다보기·뒤지기)·`Sfx_Key_Short`(금고)·`Sfx_LeakBeep_Twice`(누설)·`Sfx_ChatSend_Short`·`Sfx_ChatReply_Short`(채팅)·`Sfx_Sit_Soft`(착석·일어남 — 걸음 소리로 만든 '털썩', 0.19초, 2026-10-20 UNITY-269)·`Sfx_Furniture_Short`(가구 9칸·대기실 메이크업 상자 — 천 스침 '쓱', 0.33초, 2026-10-20 UNITY-272). 원본 `3_SFX/끼익 소리_383815`·`문 소리_369622`·`카메라 돌아가는 소리_826896`·`열쇠 소리_387714`·`심박수_485804`·`4_UI/종이 넘기는 소리_248045` 는 씬·프리팹에서 참조하지 않는다(길고 반복 녹음 — 끼익은 사용자 "아예 쓰지마"로 쓰지 않음). 의자 끄는 소리는 착석·일어남을 비웠고(3층 사용자 "너무 크고 거칠어", 부드러운 착석 소리 UNITY-269), 현장 캐리어·상자 밀기·대기실 치우기도 2026-10-20 관통 QA(#574)에 `Sfx_Door_Short` 로 바꿨다가 UNITY-272(#591)부터 `Sfx_Furniture_Short` 라 의자 끄는 소리는 **어떤 씬·프리팹도 참조하지 않는다**. 착석·일어남은 UNITY-269(#591)부터 `Sfx_Sit_Soft`. 로그인 화면 BGM 은 `Login.unity` 의 `LoginBgm`(`시작장면`, playOnAwake·loop, 볼륨 0.35)

## 4. 알려진 문제 (2026-09-09)

| # | 내용 | 권고 |
|---|---|---|
| L1 | `AudioManager.cs`, `ConsoleToUI.cs`, `PhoneSequence.cs`, `ShowTextOnInput.cs`, `TypewriterEffect.cs` 가 CP949 로 저장 → 인스펙터 헤더·로그 한글 깨짐. ~~`OpeningSequence.cs`, `PhoneTrigger.cs`, `PlayerFootsteps.cs` 는 BOM 이 이중으로 들어감~~ — 2026-10-14 확인: 셋 다 BOM 하나(`EF BB BF` 뒤 바로 본문) | 전부 UTF-8(BOM 없음)로 재저장 |
| L2 | `AudioSystem` ↔ `AudioManager` 중복, `PhoneSequence` ↔ `PhoneTrigger` 중복 | 각 하나로 |
| ~~L3~~ | ~~Main_Scene 의 `AudioManager.ambienceSource` 미연결 → `PlayAmbience` 호출 시 NRE~~ | **해소 (2026-10-16, UNITY-261 씬 PR #557)** — `ambienceSource` ← `Ambience_Source` 연결(1장). null 가드는 여전히 없다(소스가 비면 NRE — `GameAudio`·`Sfx` 는 예외를 잡아 경고 한 번으로 넘긴다) |
| H2 | `OpeningSequence` 가 플레이어의 **모든** MonoBehaviour 를 끄고 커서를 직접 조작 → `PlayerController`, `Inter_Manager` 와 정책 충돌 | 공용 조작 차단 API 로 교체 (`201_common.md` 4.2) |
| — | 안내 문구를 `Debug.Log` 로 출력하고 `ConsoleToUI` 가 자막화 | 자막 API 분리 |

## 5. 테스트 체크리스트

- [ ] 오프닝 독백 타자기 소리가 줄 끝에서 멈춤, 페이드아웃 후 조작 가능
- [ ] 전화벨(받을 때까지 반복) → 트리거 진입·이동 시 안내 → E → 벨 정지·수신음 → 반장 대사 4줄(2.5초씩) → 문 안내 → 사무실 문 열림 → `현장으로 출발 [E]` → 현장
- [ ] BGM 크로스페이드, 앰비언스 볼륨 0.4
- [ ] 발소리가 정지 즉시 끊김

---
**관련 문서**: `SUMMARY.md` · `204_rooms_notebook.md` · `201_common.md`
