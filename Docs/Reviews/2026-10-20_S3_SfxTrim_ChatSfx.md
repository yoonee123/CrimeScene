# S3 검증 보고: 효과음 자르기(UNITY-267)·심문 채팅 효과음(UNITY-268)

- 작성: `[S3]` 세션, 2026-10-20. 작은 일 둘을 묶은 검증(홈 규약 4장 "아주 작은 일은 묶는다") — **판정은 작업 id 별로 따로** 적는다
- 대상
  - **UNITY-267** PR #558 `feat/sfx-trim` — **검증 head `af867c0f57c40eecee8b5c72a1d2167251ec616d`**
  - **UNITY-268** PR #559 `feat/chat-sfx` — **검증 head `a86b92983f493f8774a0e66dabad76c20730e7a1`**
  - 둘 다 `gh pr view <번호> --json headRefOid` 와 같음(시작할 때·보고서 쓰기 직전 두 번). 분기점 둘 다 `4f6257a`. 검증 시작 때 main `69a552a`, 보고서 쓸 때 main `65ff447`(#562 — 체크리스트 문서 하나만 바뀜)
- 입력: 명세 `Docs/Specs/Sfx_Trim.md`(#554·#555)·`Docs/Specs/Chat_Sfx.md`(#556), S2 보고서 `Docs/Reviews/2026-10-16_S2_SfxTrim.md`·`2026-10-16_S2_ChatSfx.md`(각 PR 브랜치), 통합 지시서 `Docs/Integration/Integration_2026-10-16_SoundLeakReset.md` 11·12장. 참고 `Sfx.cs`·`Inter_UI.cs`·`Inter_Manager.cs`·`DemoSkip.cs`·`AudioManager.cs`(채연주)·`TypewriterEffect.cs`(채연주)
- 방법: ① `git merge-tree`·`git grep` 으로 범위·충돌·guid ② 두 PR 의 음원을 `git archive` 로 **저장소 밖 스크래치**에 꺼내 Python 3.12 + numpy 로 측정(RIFF 를 직접 읽는 리더 — 24-bit·`WAVE_FORMAT_EXTENSIBLE` 원본도 읽음), 원본과의 **정규화 상호상관**으로 어느 구간을 잘랐는지 되짚음(타자기 mp3 는 Windows 내장 해독기로 스크래치에 풀어서) ③ #559 의 `Sfx.Play` 두 줄을 호출처(`OnClickSend`·`SendRequestWithHumanDelay`·`HandleServerResponse`)부터 따라감 ④ 이 세션 워크트리를 #559 head 로 detached 체크아웃하고 #558 음원 다섯을 얹어(두 PR 이 함께 머지된 꼴) 배치모드 임포트·컴파일. 워크트리 `Assets/` 에 임시 파일 없음, 운영 서버 요청 없음
- 브레인·사용자가 이미 정한 것(결함으로 잡지 않음): 끼익(`Sfx_Creak_Short`)은 사용자 결정("아예 쓰지마")으로 만들지 않음 — 명세 여섯 중 다섯. 소리 취향(어느 구간·짝·크기)은 사용자가 들어 보고 확정(각 S2 보고서 4장) — 판정 대상 아님. 누설 턴에 답 소리와 삐가 함께 울리는 것은 명세 `Chat_Sfx.md` 2장이 받아들임

## 판정

| 작업 | PR · head | 판정 | 한 줄 |
|---|---|---|---|
| **UNITY-267** | #558 `af867c0` | **통과** | 다섯 파일 모두 PCM 16-bit 모노·원본 표본율·피크 −6.00 dBFS·2.5초 이하·끝 표본 0. 누설 삐는 1.200초에 삐 두 번(시작 0.30·0.90초, 세기 정점 0.33·0.93초) — `Inter_UI` 번쩍 정점(0.30·0.90초)과 맞음. 원본 구간은 S2 표와 상관 1.000 으로 일치. 범위 13 파일, `Assets/Yeonju` 0 |
| **UNITY-268** | #559 `a86b929` | **통과** | `sendClip` 은 질문 말풍선 생성 직후 한 번, `replyClip` 은 지금 용의자 답을 말풍선에 채운 직후 한 번 — 명세 2장 두 지점과 같다. 복원·증거 거절·409·시스템 안내·누설 안내·통신 실패·타임아웃·파싱 실패·다른 용의자 답·대기 말풍선·녹화 도구 F8~F11 은 소리 줄을 타지 않는다. 칸이 빈 지금 씬은 main 과 같은 동작. 음원 둘 −12.00 dBFS·0.635초/1.400초. 컴파일 `error CS` 0 |

결함 **0**. 관찰 **2**(5장 — 둘 다 이 PR 에서 고칠 것 아님, O1 은 브레인 결정 필요).

## 1. 공통 — 범위·충돌·guid

| 볼 것 | 결과 | 근거 |
|---|---|---|
| #558 범위 | **통과** | `gh pr view 558 --json files` 13 파일 모두 추가: `Assets/Jeong/Audio.meta`·`Assets/Jeong/Audio/Sfx.meta`(폴더), `Sfx_{Door,Camera,Paper,Key}_Short.wav`·`Sfx_LeakBeep_Twice.wav` + `.meta` 다섯, S2 보고서. `Assets/Yeonju`·스크립트·씬·프리팹 0(`git diff --stat 4f6257a af867c0 -- Assets/Yeonju` 빈 출력) |
| #559 범위 | **통과** | 8 파일: `ChatManager.cs`(+10 −0), 폴더 `.meta` 둘, `Sfx_ChatSend_Short.wav`·`Sfx_ChatReply_Short.wav` + `.meta` 둘, S2 보고서. `Assets/Yeonju` 0 |
| 두 PR 의 같은 폴더 `.meta` 둘 | **통과** | 두 브랜치의 blob 이 같다 — `Audio.meta` `44efb71…`(guid `8f454b96…`), `Audio/Sfx.meta` `a0e1260…`(guid `06adff7a…`). 같은 경로에 같은 내용 추가라 git 이 충돌 없이 합친다 |
| 머지 순서·main 충돌 | **통과** | `git merge-tree --write-tree` 네 번 모두 종료 코드 0·충돌 0: main+#558 → `fac2b2f`, main+#559 → `d9d2255`, #558+#559 → `b97199d`, #559+#558 → `b97199d`(같은 트리 — 순서 무관). 보고서 쓰기 직전 새 main `65ff447` 로 다시: +#558 → `aa83331`, +#559 → `bc17406`, 둘 다 충돌 0. main 은 분기점 `4f6257a` 뒤로 `Docs/` 만 바뀜(`Assets/` 0) |
| guid 중복 | **통과** | 두 PR 의 새 guid 아홉(폴더 둘 + 음원 일곱)을 `git grep -E` 로 origin/main 전체에서 찾음 → 0건(종료 코드 1). 같은 아홉을 이 워크트리(origin/main 체크아웃) 전체 Grep 으로도 0건. 일곱 음원 guid 는 서로 다름 |
| `.meta` 내용 | **통과** | 음원 일곱 모두 `AudioImporter` 기본값 — 원본 음원(`문 소리_369622.wav.meta`·`Typewriter.mp3.meta`)의 설정 줄과 guid 말고 같음(`loadType 0`·`compressionFormat 1`·`quality 1`·`forceToMono 0`·`normalize 1`·`preloadAudioData 0`). O2 참고 |
| 원본 무변경 | **통과** | 두 PR 모두 `Assets/Yeonju` 를 건드리지 않고 main 도 분기점 뒤 `Assets/` 무변경 — 측정에 쓴 원본은 origin/main 의 파일 그대로 |

## 2. UNITY-267 — 효과음 다섯

### 2-1. 측정 표 (명세 `Sfx_Trim.md` 3장·6장 값과 대조)

S3 가 다시 잰 값. 피크 = 표본 피크. 앞 무음 = 5 ms RMS 가 파일 피크 −40 dB 에 처음 닿는 시각(S2 와 같은 정의, 괄호는 표본이 −60 dBFS 를 처음 넘는 시각). 덩어리 = 20 ms RMS 가 파일 최대 −12 dB 안(사이 160 ms 이상 조용하면 나눔). 원본 구간 = 새 파일(앞 10 ms·끝 200 ms 페이드 뺌)과 원본 모노 믹스의 정규화 상호상관 최댓값 위치.

| 파일 | 형식 | 길이 | 피크 | 앞 무음 | 끝 | 덩어리 | 원본 구간(상관) |
|---|---|---|---|---|---|---|---|
| `Sfx_Door_Short` | 96 kHz·16-bit·모노 = 원본 96 kHz | **0.540초** | **−6.00** | 0.020(0.002) | 마지막 표본 0, 마지막 10 ms 전부 0, 끝 200 ms RMS −42 → −57 → −67 → −77 dBFS | 1(0.02~0.18초) | 원본 **0.040초**, (L−R)/2 와 **1.000** |
| `Sfx_Camera_Short` | 48 kHz·16-bit·모노 = 원본 48 kHz | **0.430초** | **−6.00** | 0.015(0.002) | 표본 0, 10 ms 최대 −90 dBFS, RMS −51 → −72 | 1(0.04~0.10초) | 원본 **0.190초**, (L+R)/2 와 **1.000** |
| `Sfx_Paper_Short` | 48 kHz·16-bit·모노 = 원본 48 kHz | **0.865초** | **−6.00** | 0.020(0.003) | 표본 0, 10 ms 최대 −90 dBFS, RMS −30 → −34 → −49 → −67 | 1(0.32~0.74초) | 원본 **0.035초**, **1.000** |
| `Sfx_Key_Short` | 44.1 kHz·16-bit·모노 = 원본 44.1 kHz | **1.870초** | **−6.00** | 0.025(0.005) | 표본 0, 10 ms 전부 0, RMS −56 → −82 | 3(0.52·1.08·1.40초 — 한 번 짤랑 안의 타격, S2 1장과 같음) | 원본 **0.330초**, **1.000** |
| `Sfx_LeakBeep_Twice` | 44.1 kHz·16-bit·모노 = 원본 44.1 kHz | **1.200초** | **−6.00** | **0.299(0.300) — 의도** | 표본 0, 10 ms 최대 −73 dBFS, RMS −27 → −26 → −41 → −55 | **2**(시작 0.30·0.90초, 세기 정점 0.33·0.93초) | 두 삐 모두 원본 **1.0005초**의 삐(상관 1.000·0.9997), 두 삐끼리 0.9997 |
| 명세 값 | WAV PCM 16-bit·원본 표본율·채널 원본대로 또는 모노 | 2.5초 이하, 6번 약 1.2초 | −6 ±1 | 0.05초 이하(6번은 정점 맞춤) | 페이드 0.1~0.2초·딸깍 없음 | 한 번, 6번 두 번(0.3·0.9초 근처) | 목표 구간(통합 대략값 — S2 가 파형으로 정함) |

- **모두 명세 안이다.** 끝은 다섯 모두 마지막 표본이 정확히 0 이고 끝 200 ms RMS 가 단조롭게 줄어든다 — 끝 딸깍 없음. 처음 5 ms 의 표본 간 최대 점프는 파일 피크보다 46~64 dB 낮다(누설 삐는 앞 0.30초가 디지털 0) — 시작 딸깍 없음
- 원본 구간은 S2 1장 표의 "원본에서 쓴 구간" 시작값(0.040·0.190·0.035·0.330·1.0005초)과 다섯 모두 같고 상관이 1.000 — 보고서에 적힌 대로 잘랐다. 문 소리는 S2 말대로 **원본 좌우가 위상 반전**(좌우 상관 −0.999)이고 새 파일은 (L−R)/2 와 일치한다
- 누설 삐의 두 번째 삐는 0.90초에 시작해 1.05~1.20초 페이드로 끝난다(원본 삐 0.60초 중 앞 0.30초). 원본 삐의 50 ms RMS 모양(정점 대비 −4 → −10 → −21 …)과 새 파일의 첫 삐(−10 → −16 → −27 … dBFS, 6 dB 정규화)가 같다
- 대안(문 B·카메라 B)·끼익은 커밋에 없다 — 파일 목록 13개로 확인

### 2-2. 누설 삐가 번쩍 정점에 맞나 (코드)

- `Inter_UI.PlayLeakCue`(`Inter_UI.cs:419~438`)가 `PlayLeakSound()`(`:425`) 다음 줄들에서 `StartCoroutine(LeakFlashRoutine())`(`:430`) — 소리와 번쩍이 **같은 프레임**에 시작한다
- `LeakFlashRoutine` 의 세기는 `Mathf.Sin(Mathf.PI * Mathf.Repeat(Clamp01(elapsed / duration) * count, 1f))`(`:474~475`) → `leakFlashSeconds` 1.2·`leakFlashCount` 2 이면 정점이 **0.30·0.90초**. 새 파일의 삐 시작 0.30·0.90초, 세기 정점 0.33·0.93초 — 30 ms 차이로 맞는다
- `PlayLeakSound`(`:441~450`)는 `leakClip` 이 있으면 그것을 `leakAudioSource.PlayOneShot` — 칸 연결(`leakClip ← Sfx_LeakBeep_Twice`)은 통합 몫(지시서 11장). `Inter_UI` 는 이 PR 에서 바뀌지 않음

## 3. UNITY-268 — 심문 채팅 효과음

### 3-1. 코드 (`ChatManager.cs`, #559 head 기준 줄 번호)

| 볼 것 | 결과 | 근거 |
|---|---|---|
| 칸 둘 | **통과** | `[Header("효과음")]` 아래 `[Tooltip]` + `[SerializeField] private AudioClip sendClip`·`replyClip`(`:35~41`). 명세 2장 "칸" 그대로 |
| 보낼 때 위치 | **통과** | `OnClickSend` 의 `CreateMessage(playerMessagePrefab, displayMessage)`(`:469`) 바로 뒤 `Sfx.Play(sendClip)`(`:470`) — "플레이어 질문 말풍선이 대화창에 뜰 때". 앞의 `isProcessing`(`:419`)·`inputLocked`(`:422~426`)·빈 입력(`:431`) 은 모두 말풍선 전에 `return` |
| 답할 때 위치 | **통과** | `HandleServerResponse` 의 `if (requestSuspectId == currentSuspectId)` 안 `ShowOrUpdateAiBubble(bubbleToUpdate, replyText)`(`:715`) 바로 뒤 `Sfx.Play(replyClip)`(`:717`) — "용의자 답 말풍선이 채워질 때". `ShowOrUpdateAiBubble` 안(`:1381~1391`)이 아니라 이 호출 한 곳이라 같은 함수를 쓰는 실패 문구·안내에는 붙지 않는다 |
| 칸이 빈 지금 씬 = main | **통과** | 새 필드는 씬에 직렬화 값이 없어 null → `Sfx.Play` 첫 줄 `if (clip == null) return;`(`Sfx.cs:26`). diff 는 +10 −0 — 칸 부분 일곱 줄(주석·`Header`·`Tooltip` 둘·필드 둘·빈 줄)과 `Sfx.Play` 두 줄·주석 한 줄뿐, 앞뒤 상태 변경(기록·입력창 비우기·코루틴 시작·감정·BPM·누설) 순서 그대로. `Sfx` 는 예외를 밖으로 내지 않는다(`Sfx.cs:31~43`·`:78~87`) — 칸이 차도 흐름이 끊기지 않음 |

### 3-2. 안 울리는 경로 (호출처부터 따라감)

| 경로 | 왜 안 울리나 (줄) |
|---|---|
| 대화 복원 `SetCurrentSuspect` → `RestoreConversation` | `:195` → `:1433~1445` 가 `CreateMessage` 를 직접 부른다. 소리 줄 없음 |
| 대기 말풍선 "음. . ."·"그거는요 . . ." | `SendRequestWithHumanDelay` `:563`(`CreateMessage`)·`:594`(`UpdateBubbleText`) |
| 증거 거절(200 `evidenceRejected`) | `HandleServerResponse` `:677~701` — `ShowGuidance`/`DestroyBubble` 후 `:700 return`, 소리 줄(`:717`)보다 앞 |
| 409 거절(질문 없음·용의자 잠김·기타) | `:610~615` → `HandleChatRejected`(`:947~981`) — 다른 함수, 소리 줄 없음 |
| 타임아웃 | `:616~624` — `DestroyBubble` + `ShowSystemNotice`, `HandleServerResponse` 를 타지 않음 |
| 통신 실패 | `:625~634` — `ShowOrUpdateAiBubble(bubble, NetworkErrorMessage)` 직접. 소리 줄은 `HandleServerResponse` 안에만 있다 |
| 파싱 실패·빈 응답 | `:656~670` 에서 `return` |
| 다른 용의자의 답(보류) | `:713` 조건 밖 `else`(`:735~738`) — 기록만 |
| 시스템 안내·누설 안내 줄 | `ShowSystemNotice`(`:998~1010`)·`ShowLeakNotice`(`:821~825`) — 소리 줄 없음 |
| 질문을 다 쓴 뒤 잠금 안내 | `:748~753` `ShowGuidance(null, …, true)` — 답 소리는 그 앞 `:717` 에서 답에 대해 한 번만 |
| 녹화 도구 F8~F11 (`DemoSkip`) | `OnClickSend`·`HandleServerResponse` 를 부르지 않는다(`grep` — `DemoSkip.cs` 는 `chatManager` 의 `currentSuspectId`·`IsProcessing`·`BoundSuspect`·`interrogationUI` 만 읽음, `:236`·`:274`·`:287~292`·`:343`). 답을 기다리는 중이면 F 키를 거절(`:274~278`) |
| 심문 창이 닫힌 뒤 늦게 온 답 | 답을 기다리는 중 돌려보내기는 답 뒤로 미뤄진다(`Inter_Manager.cs:452~457`) — 답 소리는 창이 보일 때 난다 |

- 같은 꼴의 타자 소리 중복도 없다: 채연주 `TypewriterEffect`(글자마다 `PlayOneShot`)는 guid `ed93b7bf…` 가 씬·프리팹 어디에도 없다(Grep 0) — 채팅 말풍선(`ChatBubble.cs`)에도 소리 코드 없음

### 3-3. 음원 측정 (명세 `Chat_Sfx.md` 2장 값과 대조, 정의는 2-1 과 같음)

| 파일 | 형식 | 길이 | 피크 | 앞 무음 | 끝 | 덩어리 | 원본 구간(상관) |
|---|---|---|---|---|---|---|---|
| `Sfx_ChatSend_Short` | 44.1 kHz·16-bit·모노 = 원본 `키보드 소리_856610.wav` 44.1 kHz | **0.635초** | **−12.00** | 0.005(0.001) | 표본 0, 10 ms 최대 −67 dBFS, RMS −34 → −27 → −29 → −51(타닥이 페이드 0.10초 앞까지 이어짐) | 1(타닥 여럿이 한 덩어리) | 원본 **0.665초**, (L+R)/2 와 **1.000** — S2 3장과 같음 |
| `Sfx_ChatReply_Short` | 48 kHz·16-bit·모노 = 원본 `Typewriter.mp3` 48 kHz(첫 프레임 헤더: MPEG1 Layer III·256 kbps·joint stereo) | **1.400초** | **−12.00** | 0.025(0.021) | 표본 0, 10 ms 전부 0, RMS −37 → −57 → −61 → −70 | 4(타자 일곱 번이 −12 dB 기준으로 넷 — 한 동작) | 해독본 **6.050초**, (L+R)/2 와 **1.000**(0.99999) — S2 3장 "6.05~7.45초(해독본 기준)"와 같음. S3 도 S2 와 같은 Windows 내장 `Windows.Media.Transcoding.MediaTranscoder`(PowerShell 5.1)로 스크래치에 풀었다 — 해독본 48 kHz 스테레오 78.829초, 첫 소리 5.471초(S2 "앞 5.4초 무음"과 같음). 내려받은 도구 없음 |
| 명세 값 | WAV(267 과 같은 방법) | 보낼 때 0.5~1초, 답할 때 1~1.5초 | −12 ±1 | — | 끝 페이드 | 한 번 | 키보드 → 보낼 때, 타자기 → 답할 때(⚠1, 사용자 확정) |

### 3-4. 누설 연출과 겹칠 때 (명세 2장 "받아들인다")

- 순서: 같은 `HandleServerResponse` 호출 안에서 `Sfx.Play(replyClip)`(`:717`) → `PlayLeakCue()`(`:730`) → `ShowLeakNotice()`(`:731`) — 같은 프레임. 답 소리는 `AudioManager.sfxSource.PlayOneShot`(`AudioManager.cs:138~144`, DontDestroyOnLoad), 삐는 `Inter_UI.leakAudioSource.PlayOneShot`(`Inter_UI.cs:449`) — **다른 소스**라 서로 끊지 않는다. `PlayLeakSound` 의 `leakAudioSource.Stop()`(`:448`)은 누설 소스만 멈춘다
- 들리는 모양: 타자 소리(0~1.40초) 위에 삐 두 번(0.30·0.90초). 크기는 답 −12 dBFS × 효과음 볼륨, 삐 −6 dBFS × `LeakAudio` 볼륨 0.5(약 −12 dBFS) — 둘이 겹쳐도 약 −6 dBFS 로 클리핑 여유가 있다
- 누설 안내 줄(`ShowLeakNotice`)은 소리를 내지 않는다(3-2). 연속 누설은 `PlayLeakCue` 가 앞 삐만 멈추고 다시 낸다 — 답 소리는 응답마다 한 번

## 4. 컴파일·임포트 (두 PR 함께)

| 볼 것 | 결과 | 근거 |
|---|---|---|
| 띄우기 전 디스크 | 여유 **98 GB**(끝난 뒤 88 GB) | `Get-PSDrive C` |
| 대상 | #559 head `a86b929` + #558 음원 다섯 | 이 세션 워크트리를 `git switch --detach a86b929` 뒤 `git checkout af867c0 -- Assets/Jeong/Audio` — 두 PR 이 함께 머지된 `Assets/` 와 같은 꼴(main 은 `Assets/` 무변경) |
| 컴파일 | **통과** | `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치>` 를 `Start-Process` + `Wait-Process` 로 끝까지. Library 없어 전체 임포트 → `Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)`(캐시 히트 아님) → `*** Tundra build success (12.70 seconds), 601 items updated, 652 evaluated` → `Exiting batchmode successfully now!`, return code 0. **`error CS` 0, `warning CS` 0**. `Assembly-CSharp.rsp` 에 `ChatManager.cs`·`Sfx.cs` 있음, `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 `sendClip`·`replyClip` 문자열 있음 |
| 음원 임포트 | **통과** | 일곱 음원과 폴더 둘이 각자 guid 로 `Start importing … → (artifact id …)` — 오류·경고 줄 없음. 임포트 뒤 일곱 `.meta` 가 다시 쓰이지 않았다(`git status` 에 수정 없음 — 커밋된 `.meta` 그대로 받아들임) |
| 정리 | — | 임포트 부산물 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`·seo `wallet_01.mat` 은 `git restore`, 얹은 #558 음원은 `git restore --source=HEAD --staged --worktree` 로 되돌린 뒤 이 보고서 브랜치로 옮김. 워크트리 `Assets/` 에 임시 파일 없음 |

## 5. 관찰 (결함 아님)

| # | 내용 | 누가 |
|---|---|---|
| O1 | **통합 지시서 11장이 아직 `Sfx_Creak_Short.wav` 를 다시 연결하라고 적고 있다**(새 파일 다섯 나열에 Creak 포함, "원본 끼익 → Creak"). 사용자 결정으로 그 파일은 없다 — 끼익 칸(방 문 닫힘 5·가구 열기 20)을 비워 둘지 다른 음원을 쓸지 정해야 통합이 헤매지 않는다(S2 보고서 4장 "명세와 달라진 점"과 같은 이야기) | 브레인 |
| O2 | `.meta` 의 `normalize: 1` 은 Unity 가져오기 설정에서 **Force To Mono 로 섞을 때만** 쓰인다(`forceToMono: 0`, 게다가 파일이 이미 모노) — 파일에 넣은 크기(−6·−12 dBFS)가 그대로 간다. `preloadAudioData: 0` 은 원본 음원들과 같은 이 프로젝트 기본값 | — |

## 6. task_guard

- `python ~/.claude/hooks/task_guard.py set UNITY-267 VERIFIED --role S3` → `ALLOW UNITY-267 VERIFIED (S3)`
- `python ~/.claude/hooks/task_guard.py set UNITY-268 VERIFIED --role S3` → `ALLOW UNITY-268 VERIFIED (S3)`
- 통합 몫(지시서 11·12장): `Inter_UI.leakClip` ← `Sfx_LeakBeep_Twice`, 비운 칸에 문·카메라·종이·열쇠 다시 연결(끼익 칸은 O1), `ChatManager.sendClip`·`replyClip` ← 채팅 음원 둘. 검증한 커밋은 위 두 head 다 — 그 뒤 커밋이 생기면 S3 재확인 대상
