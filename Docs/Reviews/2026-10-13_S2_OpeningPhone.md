# S2 구현 보고 — UNITY-253 오프닝 전화 연출 (벨 반복 · 수신음 · 통화 대사 · 문 열림 신호)

- 세션: `[S2 오프닝 전화]`, 2026-10-13~14
- 입력: `Docs/Specs/Opening_Phone.md` (origin/main `bc51b89`, PR #431)
- 브랜치: `feat/unity-253-opening-phone`
- 바꾼 파일: **`Assets/Yeonju/PhoneTrigger.cs` 하나**(채연주 폴더 — 바인딩 3-1. 사용자가 채연주에게 알림 완료). 다른 파일·프리팹·씬·`.meta` 는 건드리지 않았다
- 상태: IMPLEMENTED

## 1. 결과 요약

| 항목 | 결과 |
|---|---|
| 배치모드 컴파일 (`Unity 2022.3.62f3 -batchmode -quit -nographics`) | **`error CS` 0**, `Tundra build success`, `Exiting batchmode successfully now!`, 종료 코드 0 |
| 임포트가 바꾼 무관한 파일 | `.vscode/settings.json`, `Assets/Assets/seo/Crime Scene Forensics/Models/Materials/` 의 `.mat` 4개(재질 버전 표시 잡음) → `git restore` 로 되돌림. 최종 `git status` 는 `PhoneTrigger.cs` 와 이 보고서뿐 |
| 파일 인코딩 | **UTF-8 BOM 하나(`EF BB BF`) + 작업 트리 CRLF**(인덱스는 LF, `core.autocrlf=true`). 고치기 전과 후가 같다 — 인코딩·줄 끝은 바꾸지 않았다. 한글 주석·문자열 깨짐 없음 |
| 변경량 | `PhoneTrigger.cs` +106 −9 |

## 2. 시나리오 표 (명세 2장 → 코드 위치)

줄 번호는 이 브랜치의 `Assets/Yeonju/PhoneTrigger.cs` 기준.

| # | 명세 2장 | 동작 | 코드 위치 |
|---|---|---|---|
| 1 | 벨 반복 | `StartPhoneRinging()` 이 `ringtoneAudioSource.loop = true` 로 두고 재생. 이미 재생 중이어도 `loop` 는 맞춘다. 받으면 `Stop()` | 64–79 (`loop` 72, `Play` 76), 정지 131–134 |
| 2 | 받는 키 E ⚠1 | `[SerializeField] private KeyCode answerKey = KeyCode.E`. 안내 문구의 키 이름도 이 값(`"…{answerKey}키를 눌러…"` → `E키`) | 필드 13, 안내 122, 입력 126 |
| 3 | 수신음 | `public AudioSource acceptAudioSource`. 받는 순간 `Play()`, 비어 있으면 건너뜀 | 필드 17, 재생 137–140 |
| 4 | 통화 대사 ⚠2 | `callLines` 4줄(명세 3장 문구 그대로, 기본값) · `lineSeconds = 2.5f`. 받는 순간 첫 줄, 이후 `lineSeconds` 마다 다음 줄. 마지막 줄 뒤 `doorGuide` 를 띄우고 **그대로 둔다**(숨기는 코드 없음) | 필드 19–34, `BeginCall` 148–161, `UpdateCall` 165–183, `FinishCall` 186–193 |
| 4-a | 대사 동안 조작을 막지 않음 | 플레이어·커서를 건드리는 코드 없음(자막만 바꾼다) | — |
| 5 | 문 열림 신호 | `public UnityEvent onCallFinished`. 문 안내를 띄우는 순간 **한 번** `Invoke()` (`callFinished` 로 두 번 막음). `ZoneDoor` 를 참조하지 않는다 — `using UnityEngine.Events` 만 추가 | 필드 38, 호출 192, 한 번 보장 167·188–189 |
| 6 | 트리거 밖에서도 계속 | 받은 뒤에는 `Update` 가 `isPlayerNear` 와 상관없이 `UpdateCall()` 만 돈다. `OnTriggerExit` 은 받기 전에만 패널을 끈다 — 그대로 | 108–112, 98 (변경 없음) |
| 7 | 그 밖은 그대로 | 트리거 판정(`OnTriggerEnter`/`Exit`), 이동 시 안내 조건(`isMoving`)은 그대로. 문구의 "M키" 만 2번 키 이름으로 | 81–103, 118–120, 122 |

## 3. 판단한 것

1. **대사 진행을 코루틴이 아니라 `Update` 의 누적 시간으로 했다.** 코루틴은 오브젝트가 꺼지면 죽고 다시 켜져도 이어지지 않는다. 통화 중에 `Office Room` 이 꺼지면(데모 도구·검증 메뉴의 구역 이동 등) `onCallFinished` 가 영영 오지 않아 사무실 문이 잠긴 채 남는다. `Update` 에서 `Time.deltaTime` 을 쌓으면 꺼진 동안 멈췄다가 다시 켜질 때 그 자리부터 이어지고 신호도 그때 한 번 나간다. 이 파일이 원래 `Update` 로 움직이는 구조라 모양도 맞다. `Time.timeScale = 0` 동안은 멈춘다(코루틴의 `WaitForSeconds` 와 같다)
2. **`StartPhoneRinging()` 첫 줄에 `if (hasAnswered) return;` 을 넣었다.** 벨이 반복 재생이 되면서, 받은 뒤에 이 함수가 불리면 벨을 멈출 곳이 없어진다(받는 처리는 한 번뿐). 정상 흐름에서는 일어나지 않지만(4번), 반복 재생을 넣은 이 변경이 만드는 구멍이라 같이 막았다
3. **`loop = true` 는 재생 중이어도 맞춘다.** 원래 `if (… && !isPlaying) Play()` 한 덩어리였던 것을 `null` 확인 안에서 `loop` 를 먼저 두고 재생 여부를 보는 모양으로 나눴다. 프리팹이 `playOnAwake` 등으로 이미 울리고 있어도 반복이 되게 하려는 것이다
4. **`ZoneDoor.Unlock()` 이 `Awake` 뒤에 불리는 근거**(명세 2장 5번, S3 UNITY-97 N1)
   - `Unlock` 은 `PhoneTrigger.Update` 안에서만 나간다. 그리고 **받은 뒤 `callLines.Length × lineSeconds`(기본 10초)** 가 지나야 나간다
   - 받는 것은 오프닝 독백이 끝난 뒤다. `OpeningSequence` 가 독백 동안 플레이어·카메라의 스크립트를 모두 꺼 두므로 플레이어가 전화기 트리거로 걸어갈 수 없고, 독백이 끝나야 `StartPhoneRinging()` → 조작 복귀가 된다(`205_audio_sequence.md` 2장 실측: 약 40초)
   - 사무실 문과 전화기가 둘 다 `Office Room` 안에 있으면 흐름 관리자가 루트를 켜는 한 번의 `SetActive` 에서 문의 `Awake` 가 끝나고, 그 뒤에야 어느 `Update` 든 돈다
   - 따라서 정상 흐름에서 `Unlock` 은 문의 `Awake` 로부터 수십 초 뒤다. **조건은 하나다: 문 오브젝트가 `Office Room` 이 켜질 때 함께 켜져 있어야 한다**(문만 따로 나중에 켜면 이 근거가 깨진다 — 통합 메모 3번)
5. **받기 전에 벨이 울렸는지는 묻지 않았다**(명세 2장 7번 "그 밖은 바꾸지 않는다"). 플레이어가 처음부터 전화기 트리거 안에 놓여 있다면 독백 중에도 E 로 받을 수 있는 구멍은 원래 코드와 같다. 정상 배치에서는 생기지 않으며 통합 Play 확인 ①②가 잡는다
6. **`HideMessage()` 는 이제 아무도 부르지 않지만 지우지 않았다**(원래 `Invoke(nameof(HideMessage), 3.0f)` 로만 쓰였다). 3-1 절차의 "정리 금지" — 지울지는 채연주 판단
7. **⚠ 값은 명세 제안값 그대로다**: `answerKey = E`, 대사 4줄, `lineSeconds = 2.5f`. 문 안내 문구도 명세 문구 그대로
8. 새 필드는 지금 프리팹에 직렬화된 값이 없으므로, 통합이 프리팹을 열면 위 기본값(대사 4줄 포함)이 그대로 들어온다. **한 번 저장된 뒤에는 인스펙터 값이 정본**이고, 코드의 기본값을 바꿔도 프리팹은 따라오지 않는다

## 4. 통합 메모 (`Assets/Main/Office Room.prefab`, 에디터에서)

1. `INTERACTION/Phone_System` 의 `PhoneTrigger` 인스펙터:
   - `Accept Audio Source` ← `INTERACTION/Phone_System/Accept_Audio`(`playOnAwake = false` 그대로 — 코드가 `Play()` 한다)
   - `Answer Key` 가 `E`, `Call Lines` 4줄, `Line Seconds` 2.5, `Door Guide` 문구가 들어와 있는지 확인
   - `Ringtone_Audio` 의 `loop` 는 프리팹에서 바꾸지 않아도 된다(코드가 울릴 때 `true` 로 둔다)
2. `On Call Finished ()` → 사무실 문의 `ZoneDoor.Unlock`(인자 없음). 그 `ZoneDoor.startLocked = true`(UNITY-97 통합에서 `false` 로 둔 값)
3. **사무실 문 오브젝트는 `Office Room` 아래에서 처음부터 켜져 있어야 한다**(3장 4번의 조건 — 문만 따로 늦게 켜지면 `Unlock` 이 `Awake` 보다 먼저 와서 다시 잠길 수 있다)
4. 오프닝 독백 `OpeningSequence.monologueLines` 4번째 줄 "용의자는 4명" → "5명"(명세 4장, 같은 프리팹 값 수정)
5. **E 키 겹침**: `Office Room.prefab` 안에 E 를 쓰는 다른 스크립트(`EvidencePickup`·`FieldInteractable`·`Inter_Trigger`)는 없다(스크립트 guid 를 프리팹 텍스트에서 찾아 0건 — 에디터로 다시 보면 좋다). 문은 통화가 끝날 때까지 잠겨 있고 `PhoneTrigger` 는 받은 뒤 키를 보지 않으므로, 전화기와 문 트리거가 겹쳐도 E 가 두 번 처리되지 않는다
6. 안내 패널 `phonePanel` 은 `Office Room.prefab` 안의 오브젝트다(직렬화 참조가 프리팹 내부 fileID). 그래서 문 안내는 문으로 나가 구역이 바뀌면 `Office Room` 과 함께 꺼진다 — 따로 끄는 코드는 없다. 에디터에서 한 번 확인 권장
7. `Assets/Yeonju/Office Room.prefab`(사본)에도 `PhoneTrigger` 가 붙어 있다. 새 필드는 기본값으로 들어오고 수신음·신호는 비어 있어 건너뛴다 — 손대지 않아도 된다
8. **Play 확인**(명세 4장): ① 독백 → 벨이 받을 때까지 계속 울림(1분 이상) ② 전화기 앞 이동 시 `E키를 눌러` 안내 → E → 벨 멈춤·수신음 ③ 대사 4줄(2.5초씩) → 문 안내가 남아 있음 ④ 그 전에는 문에서 E 무반응, 안내 뒤 `현장으로 출발 [E]` → 현장 ⑤ 다시 하기 → 오프닝 처음부터 같은 흐름 ⑥ 콘솔 에러 0
9. 3층(사용자): 대사 문구·속도(2.5초), 받는 키 E

## 5. 검증 방법 (재현)

```
Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>
```

`Start-Process -PassThru` 뒤 `Wait-Process` 로 종료까지 기다린 다음 로그에서 `error CS` 0건, `Tundra build success`, `Exiting batchmode successfully now!` 를 확인. 로그에 `Start importing Assets/Yeonju/PhoneTrigger.cs` 와 `Assembly-CSharp.dll` 재컴파일이 찍힌다. 키 입력·소리·UnityEvent 연결은 에디터(통합)에서 4장 8번으로 본다.

## 6. 채연주에게 (Jira 댓글용 한 단락)

> **[UNITY-253] `Assets/Yeonju/PhoneTrigger.cs` 를 수정했습니다(정서윤 쪽 Claude, 사전 알림 후).** 왜: `205_audio_sequence.md` 에 남아 있던 오프닝 전화 문제 셋(벨이 23초 뒤 끊김, 받아도 수신음 없음, 받은 뒤 사건 설명 없음)을 발표 시연 전에 풀고, 새로 생기는 사무실 문(`ZoneDoor`, 현장으로 출발 [E])이 **전화를 받은 뒤에만** 열리게 하려고요. 어디를·무엇을: ① `StartPhoneRinging()` 이 벨을 `loop = true` 로 울립니다(받으면 멈춤, 받은 뒤엔 다시 안 울림) ② 받는 키가 M → **E**(`answerKey`, 인스펙터에서 바꿀 수 있고 안내 문구도 이 키로 나옵니다) ③ `acceptAudioSource` 를 추가해 받는 순간 수신음을 냅니다 ④ "전화를 받았습니다" 3초 대신 반장 대사 4줄(`callLines`, 2.5초씩, 인스펙터에서 수정 가능)을 띄우고 마지막에 "[안내] 사무실 문으로 나가 현장으로 출발하세요." 를 남깁니다 ⑤ 그 순간 `onCallFinished`(UnityEvent)를 한 번 보내서 통합 쪽이 인스펙터로 사무실 문 잠금 해제를 잇습니다. 트리거 판정과 이동 시 안내 조건은 그대로이고, 파일 인코딩(UTF-8 BOM·CRLF)도 그대로입니다. 이제 쓰이지 않는 `HideMessage()` 는 지우지 않고 남겨 두었으니 정리 여부는 판단해 주세요. 대사 문구·속도·키는 통합 때 사용자 확인을 받는 제안값입니다.

## 7. 문서 영향

통합(인스펙터 연결) 뒤에 사실이 바뀌는 문서. 브레인이 반영한다.

- `Docs/100_game_design.md` 196줄 조작 표 `| M | 전화 받기, 문 열기 |` — 전화 받기는 **E**(⚠1 확정 시). 문 열기(`DoorController`, M)는 이 작업과 무관
- `Docs/205_audio_sequence.md`
  - 13줄 `PhoneTrigger` 행: "M 키로 수신 → 벨 정지, '전화를 받았습니다' 3초" → E 수신 → 벨 정지·수신음 → 통화 대사 `callLines` → 문 안내 유지, `onCallFinished` 신호. public API 에 `onCallFinished` 추가
  - 28줄 흐름도: `M → … 3초 → (Sleepyeon) 조력자 대사 → 문 → 심문실` → `E → 수신음 → 반장 대사 4줄 → 문 안내 → onCallFinished → 사무실 문 ZoneDoor.Unlock → 현장`
  - 35–37줄 ⚠ 셋(수신음 경로 없음, 벨 `loop = false`, 수신 뒤 연출 없음): 통합 뒤 해결로
  - 59줄 체크리스트 `M → 벨 정지·수신 자막 3초` → 위 흐름
  - 50줄 L1 "`PhoneTrigger.cs` 는 BOM 이 이중" — 지금은 **BOM 하나**(이번 작업 전부터. 2026-10-13 확인)
- `Docs/SUMMARY.md` 23줄 "M 키로 수신 → 조력자 대사 → 문 앞 [M] 안내 → 문 열기" → E 수신 → 반장 대사 → 문 안내 → `현장으로 출발 [E]`
- `Docs/Specs/Field_Flow_Timer.md` 81줄 "오프닝 출구의 잠금 … 지금은 밖에서 읽을 수 없다" → `PhoneTrigger.onCallFinished` 로 해결, 오프닝 출구 `startLocked = true`
- `Docs/Specs/Game_Flow_Manager.md` 19줄 "`PhoneTrigger` 의 `M` 수신도 아무에게 알리지 않으며" — 지금은 `onCallFinished` 가 알린다(배경 서술이라 고칠지는 브레인 판단)
