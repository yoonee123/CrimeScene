---
task: UNITY-262
role: S2
integration_group: sound-leak
---
# 명세: 비밀 누설 연출 — 심장 소리 · 심박수 판 번쩍 · 안내 한 줄

- 작성: `[브레인]` 세션, 2026-10-16. **상태: 확정**(⚠ 항목은 제안값 — 통합 3층에서 정한다)
- Jira **UNITY-262**
- 범위: **S2 는 `Assets/Jeong/` 만** — 수정 `ChatManager.cs`·`Inter_UI.cs`. 씬·프리팹·팀원 폴더·`Server/` 는 건드리지 않는다
- 병렬: UNITY-261(사운드 붙이기 — `GameAudio`·`Sfx`·`RoomDoor` 등)과 같은 통합으로 묶는다(`integration_group: sound-leak`). **이 작업은 UNITY-261 의 새 파일(`Sfx` 등)을 쓰지 않는다** — 소리는 `Inter_UI` 의 자기 `AudioSource` 로

## 1. 왜 하나

용의자가 비밀을 흘리는 턴이 시연의 핵심 장면인데 **화면에 아무 표시가 없다.** 서버는 채팅 응답에 `leaked`(그 턴에 비밀 사다리 한 단을 흘렸는가)를 이미 보내고(`Server/index.js` 응답 `leaked`), 클라이언트도 `ChatManager.ServerResponse.leaked` 로 받지만 쓰는 곳이 없다. 서버의 누설 턴 심박수 +15 는 화면 곡선(65~160, 정본 — 2026-10-13 결정)에 나오지 않는다. 사용자 승인(2026-10-16): 심장 소리 + 심박수 판 붉게 번쩍 + 짧은 안내 한 줄.

## 2. 확정 결정 (2026-10-16)

| 항목 | 결정 |
|---|---|
| 언제 | 채팅 응답의 `leaked == true` 인 턴, **용의자 답 말풍선이 보인 뒤** |
| 무엇 | ① 심장 소리 한 번 ② 심박수 판 붉게 번쩍(숫자·곡선은 그대로 — 화면 곡선이 정본) ③ 대화창에 안내 한 줄 |
| 안 하는 때 | 증거 거절 응답(`evidenceRejected`), 실패·타임아웃, 대화 복원(기록 다시 불러오기), 녹화 도구(F8~F11 — 채팅이 아님) |
| 비우면 | 소리 필드가 비면 소리 없이, 번쩍 대상이 없으면 번쩍 없이 — 예외 없음. 새 필드가 모두 빈 지금 씬에서도 ③ 안내 한 줄은 나온다(대화창만 있으면) ⚠ |

## 3. `ChatManager` 수정

- `HandleServerResponse` 에서 답 말풍선을 채운 뒤 `data.leaked` 면 `interrogationUI?.PlayLeakCue()` 와 안내 한 줄
- 안내 한 줄: 인스펙터 문자열 `leakNoticeText = "— 무언가 숨기던 것을 흘린 것 같다 —"` ⚠. 대화창의 시스템 줄 경로로 낸다 — 지금 `ShowSystemNotice(string)`(`ChatManager.cs:942`)이 "안내 칸이 있으면 그 칸, 없으면 `systemMessagePrefab` 말풍선" 으로 동작하는데, **누설 안내는 대화 흐름 안에 남아야 하므로 말풍선으로** 내는 것이 기본 ⚠(안내 칸은 다음 안내에 덮인다). 어떤 경로가 맞는지 코드로 보고 S2 판단, 보고서에
- 누설은 **이 응답의 용의자가 지금 앉아 있는 용의자일 때만**(늦게 온 다른 용의자 답에는 연출 없음)
- 이벤트 `public event System.Action<string> OnLeak`(용의자 id) — 다른 화면이 쓸 수 있게(선택)

## 4. `Inter_UI` 수정 — `public void PlayLeakCue()`

- 필드(`[SerializeField]`/`public` + `[Tooltip]`, 기존 필드 이름 관례대로): `leakAudioSource`(AudioSource, 선택) + `leakClip`(AudioClip, 선택 — 소스가 있으면 `PlayOneShot`), `leakFlashColor`(기본 `bpmDangerColor`), `leakFlashSeconds = 1.2f` ⚠, `leakFlashCount = 2` ⚠, `leakFlashTarget`(Graphic, 선택 — 비면 `bpmText`·`ecgGraph` 색만)
- 번쩍: 대상 색을 `leakFlashColor` 로 갔다 돌아오기 `leakFlashCount` 번(`Time.unscaledDeltaTime`). 끝나면 **원래 색 규칙(`BpmToColor`)으로 돌아간다** — 번쩍 중 `UpdateBPM` 이 와도 끝난 뒤 맞는 색. 심장 아이콘(`bpmIcon`)은 한 번 크게 뛰기 ⚠
- 판이 꺼져 있거나(`bpmPanel` 비활성) UI 가 숨은 뒤면 아무것도 안 한다. 연속 누설이면 앞 번쩍을 멈추고 새로
- 숫자(`CurrentBpm`)·곡선·색 구간 계산은 **바꾸지 않는다**

## 5. 하지 않을 것

- 서버 변경, `bpm` 을 화면에 쓰기(정본 결정 유지)
- 기록 화면(`RoundBreakPanel`)에 누설 표시 — 발표 뒤 후보
- 팀원 폴더 수정

## 6. 통합 몫 (UNITY-261 과 같은 통합)

- `Inter_UI` 의 `leakAudioSource`(심문 UI 아래 새 `AudioSource`, playOnAwake 끔)·`leakClip` ← `Assets/Yeonju/Audio/3_SFX/심박수_485804.wav` ⚠, `leakFlashTarget` ← 심박수 판 배경 이미지 ⚠
- Play 확인: 실서버에서 누설이 날 때까지 질문하기는 오래 걸린다 — **녹화 도구 F10(긴장도 85)** 은 발표 모드에서만 된다. 발표 모드를 켜지 않으면 `PlayLeakCue()` 를 메서드로 불러 보고, 실제 `leaked` 응답은 관통 QA 에서 본다
- 3층(사용자): 번쩍 색·길이·횟수, 심장 소리, 안내 문구

## 7. 테스트 (S2)

- 배치모드 컴파일 error CS 0
- `leaked` 가 거짓인 지금 응답 = 지금 동작(코드 경로 대조), 새 필드가 빈 씬에서 예외 없음
- 번쩍 뒤 색이 `BpmToColor` 규칙으로 돌아오는지(코드 경로 또는 스크래치 PlayMode — 필수 아님)

## 8. 문서 영향 (S2 보고서 끝에)

`202_interrogation.md`(`ChatManager`·`Inter_UI` 행 — 누설 연출·새 필드), `100_game_design.md` 6장(누설은 화면 연출로 보인다), `Planning/시연영상_대본.md`("답 내용으로" → "누설 연출로").

## 9. ⚠ 확인 필요

- ⚠1 안내 문구 `— 무언가 숨기던 것을 흘린 것 같다 —`
- ⚠2 번쩍 1.2초·2번, 심장 아이콘 크게 뛰기
- ⚠3 안내를 말풍선으로(대화 흐름에 남김)
- ⚠4 심장 소리 음원

> **2026-10-16 통합 반영 (씬 PR #557, 3층 사용자 확정).** 번쩍은 **안 B** — `leakFlashTarget` = 심박수 판(`BpmPanel`) 배경, `leakFlashColor` = 기본값(`bpmDangerColor` `#EF5A52`). 위험 구간에서는 정점에 숫자·선이 배경에 묻히는 것을 보고 골랐다. ⚠4 는 `심박수_485804.wav`(7초, 삐가 이어짐) 대신 **"번쩍 두 번에 삐–삐 두 번만"** 으로 정해 `Inter_UI.leakClip` 을 비워 두었다 — 새 음원 `Sfx_LeakBeep_Twice.wav`(UNITY-267, 약 1.2초)가 오면 연결. `LeakAudio` 볼륨 0.5. ⚠1·⚠2·⚠3 은 그대로(기본값). **2026-10-20 연결함**(씬 PR #566, `Reviews/2026-10-20_Integration_SfxChat.md` — 3층 "괜찮아").
