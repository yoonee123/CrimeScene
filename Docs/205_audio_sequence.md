# 205 — 오디오 · 오프닝/전화 연출 · 자막 (Assets/Yeonju)

> 소유: 연주. 스크립트 `Assets/Yeonju/*.cs`, 오디오 `Assets/Yeonju/Audio/`, 씬 `Interrogation Room.unity`, `YJ_Test_Scene.unity`, 프리팹 `Office Room.prefab`, `Interragation Room.prefab`.
> 기획 근거: `SUMMARY.md` 코어 루프 1~2단계, `100_game_design.md` 7장.

## 1. 구성 요소

| 클래스 | 역할 | public API |
|---|---|---|
| `AudioManager` | 싱글톤(`Instance`, DontDestroyOnLoad). 소스 4개: BGM(페이드 크로스), 앰비언스(루프, 볼륨 0.4), SFX(PlayOneShot), UI | `PlayBGM(clip, fade, loop)`, `StopBGM(fade)`, `PlayAmbience(clip, fade)`, `StopAmbience(fade)`, `PlaySFX(clip, vol)`, `PlayUISound(clip, vol)` |
| `AudioSystem` | `AudioManager` 와 거의 같은 싱글톤(소스: BGM/앰비언스/SFX/Voice) | ⚠ 중복. 씬 사용 0 — 하나로 정리 |
| `OpeningSequence` | 시작 시 플레이어·카메라의 모든 MonoBehaviour 비활성 + 커서 잠금 → 독백 `monologueLines[]` 를 타자기 효과(글자당 `typingSpeed`, 음원 `trimStartTime` 부터 재생)로 출력 → 페이드 패널 해제 → `phoneTrigger.StartPhoneRinging()` → 스크립트 복구, 커서 해제 | 인스펙터 |
| `PhoneTrigger` | 전화벨 재생(`StartPhoneRinging`). 트리거 안에서 이동 입력 시 안내 자막, M 키로 수신 → 벨 정지, "전화를 받았습니다" 3초 | `StartPhoneRinging()` |
| `PhoneSequence` | 구버전: 30초 타이머 후 자동 벨, M 수신 (`Debug.Log` 안내) | ⚠ `PhoneTrigger` 와 중복. 하나로 |
| `TypewriterEffect` | 단일 TMP 에 `fullText` 를 타자기 효과로 출력 (자막 범용) | 인스펙터 |
| `ShowTextOnInput` | 첫 이동 입력 시 미리 적어둔 자막 표시 | — |
| `ConsoleToUI` | `Application.logMessageReceived` 를 받아 **모든 Debug.Log 를 화면 자막**으로 3초 표시 | ⚠ 디버그 로그가 그대로 플레이어에게 노출됨. 자막 전용 API 로 분리 권장 |
| `PlayerFootsteps` | CharacterController 수평 속도 + 입력이 있을 때 `stepInterval` 마다 발소리(피치 0.95~1.05) | 인스펙터 |

## 2. 오프닝 흐름 (Office Room)

```
Scene 시작 → OpeningSequence.Start: 플레이어 조작 OFF, 페이드 패널 ON, 커서 잠금
  → 1.0s → 독백 N줄 (줄마다 타자기, 줄 끝 1.5s)
  → 페이드아웃 fadeDuration
  → PhoneTrigger.StartPhoneRinging()  (벨 루프)
  → 조작 ON, 커서 해제 (⚠ 이후 PlayerController 가 다시 잠금 — 커서 정책 통일 필요)
플레이어가 전화기 트리거 진입 + 이동 → "[안내] 전화기 근처…" → M → 벨 정지, "전화를 받았습니다" 3초
  → (Sleepyeon) 조력자 대사 → 문 → 심문실
```

- `Main_Scene` 에서는 `Office Room ` 프리팹 인스턴스와 `Player (Office)` 가 **비활성**이라 오프닝이 돌지 않는다. 활성화하려면 `MainCamera` 태그 카메라 2개 문제를 먼저 정리 (`201_common.md` 3장)
- ⚠ 확인 필요: 오프닝 독백의 실제 대사(스토리 공개 범위). 인스펙터에만 있음

## 3. 사운드 목록

`Assets/Yeonju/Audio/` 하위 폴더별 파일 (⚠ 확인 필요: 목록·용도 표를 여기 채울 것). 현재 코드에서 참조하는 용도: 타자기, 전화벨, 수화기, 발소리, 수첩 닫힘(Sleepyeon), 탭 전환·팝업(Sleepyeon), 타이머 경고(Sleepyeon).

## 4. 알려진 문제 (2026-09-09)

| # | 내용 | 권고 |
|---|---|---|
| L1 | `AudioManager.cs`, `ConsoleToUI.cs`, `PhoneSequence.cs`, `ShowTextOnInput.cs`, `TypewriterEffect.cs` 가 CP949 로 저장 → 인스펙터 헤더·로그 한글 깨짐. `OpeningSequence.cs`, `PhoneTrigger.cs`, `PlayerFootsteps.cs` 는 BOM 이 이중으로 들어감 | 전부 UTF-8(BOM 없음)로 재저장 |
| L2 | `AudioSystem` ↔ `AudioManager` 중복, `PhoneSequence` ↔ `PhoneTrigger` 중복 | 각 하나로 |
| L3 | Main_Scene 의 `AudioManager.ambienceSource` 미연결 → `PlayAmbience` 호출 시 NRE | 연결 또는 null 가드 |
| H2 | `OpeningSequence` 가 플레이어의 **모든** MonoBehaviour 를 끄고 커서를 직접 조작 → `PlayerController`, `Inter_Manager` 와 정책 충돌 | 공용 조작 차단 API 로 교체 (`201_common.md` 4.2) |
| — | 안내 문구를 `Debug.Log` 로 출력하고 `ConsoleToUI` 가 자막화 | 자막 API 분리 |

## 5. 테스트 체크리스트

- [ ] 오프닝 독백 타자기 소리가 줄 끝에서 멈춤, 페이드아웃 후 조작 가능
- [ ] 전화벨 → 트리거 진입·이동 시 안내 → M → 벨 정지·수신 자막 3초
- [ ] BGM 크로스페이드, 앰비언스 볼륨 0.4
- [ ] 발소리가 정지 즉시 끊김

---
**관련 문서**: `SUMMARY.md` · `204_rooms_notebook.md` · `201_common.md`
