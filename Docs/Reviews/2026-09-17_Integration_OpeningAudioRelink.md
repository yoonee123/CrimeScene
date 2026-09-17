# 통합 보고: 오프닝 음원 3종 재연결 (오피스룸 정본 프리팹)

- 작성: `[통합]` 세션, 2026-09-17
- 입력: `Docs/Integration/Integration_2026-09-17_OpeningAudioRelink.md`
- 대상 브랜치: `fix/opening-audio-relink` (기준 `origin/main` `3509daa`)
- Jira: UNITY-218
- 에디터: Unity 2022.3.62f3, MCP for Unity 인스턴스 `CrimeScene@8d79f934fce3cecd`
- **머지는 사용자 몫이다**(`Assets/Main/` 변경, `merge_deny` 대상)

---

## 1. 작업 전 확인 (지시서 2장)

| 항목 | 결과 |
|---|---|
| 선행 조건 | PR #168 `MERGED` (머지 커밋 `58882b2`, 2026-09-17) |
| 메인 트리 | `main`, 깨끗함 → `git pull --ff-only` (`58882b2` → `3509daa`, PR #171 문서 4개) → `git switch -c fix/opening-audio-relink` |
| MCP | 인스턴스 1개. 처음에는 브리지가 연결 직후 끊기는 상태(`Keep-alive failed … Connection closed` 반복, 모든 호출 `ping not answered`)라 사용자에게 Start Session 을 요청했고, 재연결 뒤 진행했다 |
| 컴파일 | `Editor.log` 의 `error CS` 0건 |
| 콘솔 베이스라인 | 편집 모드 에러 0(경고는 전부 MCP 브리지 끊김 기록 → 비우고 시작). Play 베이스라인은 PR #168 보고서의 **에러 0 · 경고 4 · 로그 1** 을 쓴다 |

## 2. 연결한 3곳 (지시서 3장)

에디터에서 프리팹의 모든 컴포넌트를 훑어 끊어진 객체 참조(값은 null 인데 instanceID 가 남은 것)를 셌다. **정확히 3곳**이었고 지시서 1장 표와 일치한다.

| # | 오브젝트 (프리팹 안 경로) | 컴포넌트 · 필드 | 옛 guid → 새 guid | 연결한 파일 |
|---|---|---|---|---|
| 1 | `Office Room/INTERACTION/Opening_Canvas` | `OpeningSequence.typewriterClip` | `2aa3f4c1…` → `518360c12f9b3064da5c0260d5968569` | `Assets/Yeonju/Audio/4_UI/Typewriter.mp3` |
| 2 | `Office Room/INTERACTION/Phone_System/Ringtone_Audio` | `AudioSource.m_audioClip` | `ed6abfc7…` → `7130afdc489b472448a4c308d22fb27b` | `Assets/Yeonju/Audio/3_SFX/Ringtone_Audio.wav` |
| 3 | `Office Room/INTERACTION/Phone_System/Accept_Audio` | `AudioSource.m_audioClip` | `0329c83c…` → `dc27f2a25d835ed4bb87564d3288e151` | `Assets/Yeonju/Audio/3_SFX/Accept_Audio.wav` |

- 방법: `PrefabUtility.LoadPrefabContents` → `SerializedObject` 로 세 필드만 대입 → `SaveAsPrefabAsset`. 텍스트 편집 없음
- 새 guid 는 에디터의 `AssetDatabase.AssetPathToGUID` 로 다시 확인했고 지시서 값과 같다
- `Opening_Canvas` 의 `AudioSource.m_audioClip` 은 원래 비어 있는 값(끊어진 참조 아님)이라 그대로 뒀다. `OpeningSequence` 가 실행 중에 `typewriterClip` 을 넣어 재생한다
- 볼륨·`trimStartTime`·타이밍 값은 바꾸지 않았다

### diff 범위

```
 Assets/Main/Office Room.prefab | 6 +++---
```

프리팹 diff 는 위 3곳의 guid 줄 3개뿐이다(`-3 +3`). 직렬화 잡음 없음, 정규화 불필요. `Main_Scene.unity`·`Assets/Yeonju/` 변경 없음.

## 3. 검증 (지시서 4장)

참고: 에디터가 백그라운드 창이라 Play 에 들어가도 게임 시간이 frame 2 에서 멈췄다. Play 중에만 `Application.runInBackground = true` 를 걸어 진행시켰다. Play 종료 뒤 `PlayerSettings.runInBackground = False` 그대로이고 `ProjectSettings/` 에 변경이 없다.

### 3-1. 저장된 상태 그대로 Play — 통과

| 항목 | 결과 (Play 26초 시점) |
|---|---|
| 활성 상태 | `Office Room` 비활성, `Player (Office)` 비활성, `Player (Interrogation)` 활성 |
| 카메라 · AudioListener | 1대(`Camera.main` = `Player (Interrogation)`) · 1개 |
| 재생 중인 소리 | `Ambience_Source`(`사무실환경음335715`)뿐. 오피스룸 음원 3개는 비활성이라 재생되지 않음 |
| 콘솔 | **에러 0 · 경고 4 · 로그 1** — 베이스라인과 동일 |

착석 → 용의자 선택 → 채팅까지의 동선은 이번에 다시 밟지 않았다. 바꾼 것이 저장 상태에서 비활성인 프리팹의 AudioClip 참조 3개뿐이라 심문실 쪽에 닿는 경로가 없고, 시작 구간 콘솔이 베이스라인과 같다. 사용자 확인 항목에 남긴다.

### 3-2. 오프닝 임시 구성 Play — 타자기·전화벨 통과

편집 모드에서 루트 `Office Room`·`Player (Office)` 를 켜고 `Player (Interrogation)` 을 끈 뒤 Play(저장하지 않음).

| 시점 (Play 시간) | 관찰 (메서드 경로) |
|---|---|
| 4.9초 | `Opening_Canvas` AudioSource: `clip = Typewriter`, **`isPlaying = True`**. `Ringtone_Audio`·`Accept_Audio` 는 clip 이 들어와 있고 `isPlaying = False` |
| 15.5초 | 독백 출력 중(`용의자는 4명.…`), 타자기 `isPlaying = True`, `pitch = 0.986`(코드의 무작위 피치) |
| 23.6초 | 독백 출력 중, 타자기 `isPlaying = True` |
| 30.6초 · 36.4초 | 한 줄이 끝난 대기 구간, 타자기 `isPlaying = False`(코드대로 줄 끝에서 멈춤). `PlayerController`·`PlayerFootsteps` `enabled = False` |
| 43.1초 | 독백 종료. **`Ringtone_Audio.isPlaying = True`**(`time = 5.2초` → 약 38초에 시작), `PlayerController`·`PlayerFootsteps` `enabled = True` |
| 52.8초 | 콘솔 **에러 0 · 경고 4 · 로그 1**, 카메라 1대 · AudioListener 1개 |

- 타자기: 독백과 함께 난다 — **통과**
- 전화벨: 독백 종료 직후 울린다 — **통과**. `loop = False`, 길이 23.3초라 받지 않으면 한 번 울리고 끝난다(값은 바꾸지 않았다)
- 수신음: 아래 4장 참고

### 3-3. 되돌리기

- Play 종료 후 `EditorSceneManager.OpenScene` 으로 저장 없이 다시 열었다: `Office Room` 비활성, `Player (Office)` 비활성, `Player (Interrogation)` 활성, 씬 dirty = False
- `git status`: `Assets/Main/Office Room.prefab` 1개만 변경(+ 이 보고서). 이번에는 TMP 폰트 아틀라스 잡음이 생기지 않았다

## 4. 브레인 판단이 필요한 것

1. **수신음은 clip 을 연결해도 나지 않는다.** `Accept_Audio` 의 AudioSource 는 `playOnAwake = False` 이고, 씬의 어떤 컴포넌트도 이 AudioSource(또는 그 오브젝트)를 참조하지 않는다(Play 중 전수 조사: 참조 0건). `PhoneTrigger`(`Assets/Yeonju/PhoneTrigger.cs`)는 `M` 키에서 벨을 멈추고 안내 문구만 띄울 뿐 수신음을 재생하는 코드가 없다(64–95줄). PR #168 보고서가 적은 "`PhoneSequence` 부재"와 같은 뿌리다. 이번 범위(참조 재연결)로는 해결되지 않으며, 고치려면 `Assets/Yeonju/` 의 코드 또는 프리팹 구성이 바뀌어야 한다(채연주 몫). **사용자 확인 항목 "`M` 뒤 수신음"은 나지 않는 것이 현재의 정상 결과다**
2. 전화벨이 `loop = False` 라 23초 뒤 멈춘다. 시연에서 플레이어가 전화기까지 늦게 가면 벨이 끊긴 상태가 된다. 값 조정은 채연주 몫이라 손대지 않았다
3. 타자기 음원은 78.8초짜리 mp3 의 12초 지점을 글자마다 다시 트는 방식이다(`trimStartTime = 12`). 소리 크기·어긋남은 귀로 들어야 판단할 수 있어 사용자 확인 항목으로 남긴다

## 5. 사용자 확인 항목 (머지 전, 에디터에서)

루트 `Office Room`·`Player (Office)` 를 켜고 `Player (Interrogation)` 을 끈 뒤 Play(저장하지 않는다):

1. **타자기** — 독백 글자와 함께 소리가 나는지, 크기·어긋남이 거슬리지 않는지
2. **전화벨** — 독백이 끝나면 울리는지
3. **`M` 뒤 수신음** — 4장 1번대로 **나지 않을 것이다.** 벨이 멈추고 "전화를 받았습니다" 문구가 뜨는지만 확인
4. 그대로 Play 했을 때 심문실 동선(착석 → 용의자 선택 → 채팅)이 이전과 같은지

## 문서 영향

- `Docs/205_audio_sequence.md` 2장 — "타자기·벨·수신음 clip 참조가 끊어져 있다"를 "정본 프리팹(`Assets/Main/Office Room.prefab`)의 3곳을 다시 연결했다. 타자기·전화벨은 재생된다. 수신음은 clip 은 연결됐지만 재생하는 코드·참조가 없어 나지 않는다"로. `Assets/Yeonju/Office Room.prefab` 사본은 여전히 끊어진 상태(범위 밖, 사용자 결정)
- `Docs/SUMMARY.md`·`Docs/Planning/Plan_Presentation_2026-10-27.md` — 오프닝 무음 상태를 적은 문장이 있으면 같은 내용으로 갱신(PR #171 에서 적은 부분)

## Jira (5단계)

- UNITY-218: 이 PR 이 머지되면 완료 전이. 근거는 이 보고서. 머지는 사용자가 하므로 Jira 반영은 머지 뒤 브레인/Jira 세션이 한다
- 4장 1번(수신음 재생 경로 없음)은 별도 이슈가 필요한지 브레인이 판단한다

## 정리

- 이 라운드의 브랜치: `fix/opening-audio-relink`(로컬·원격). 사용자가 머지한 뒤 메인 트리를 `main` 으로 되돌리고 `git pull --ff-only`, 브랜치 삭제
- 이 라운드는 칩 세션·워크트리를 쓰지 않았다(메인 트리 통합 전용). 보관 요청할 S2·S3 세션 없음
- 그 밖에 남은 것: 빈 폴더 `.claude/worktrees/upbeat-shtern-0ba786`(세션 보관 뒤 사용자 수동 삭제) — 지시서 6장 그대로
