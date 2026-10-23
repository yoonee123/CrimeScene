---
task: UNITY-253
role: S2
---
# 명세: 오프닝 전화 연출 — 벨 반복 · 수신음 · 통화 대사 · 문 열림 신호

- 작성: `[브레인]` 세션, 2026-10-13. **상태: 확정**(⚠ 항목은 제안값)
- Jira **UNITY-253**
- 범위: **`Assets/Yeonju/PhoneTrigger.cs` 수정만**(채연주 폴더 — 바인딩 3-1. 사용자가 채연주에게 알림 완료 2026-10-13). `OpeningSequence`·`PhoneSequence`·다른 파일·프리팹·씬은 바꾸지 않는다(연결은 통합 몫)
- 병렬: 다른 작업과 파일이 겹치지 않는다
- 함께 보는 문서: `205_audio_sequence.md` 2장(오프닝 흐름·⚠ 셋), `Specs/Field_Flow_Timer.md` 4장(`ZoneDoor`)

## 1. 왜 하나

`205_audio_sequence.md` 2장의 ⚠ 셋이 그대로 남아 있다.
1. **전화벨이 23초 뒤 끊긴다** — `Ringtone_Audio` 가 `loop = false`
2. **받아도 수신음이 없다** — `Accept_Audio` 를 재생하는 코드가 없다
3. **받은 뒤 연출이 없다** — "전화를 받았습니다" 3초가 끝이다. 시연 대본 1장면(0:00~0:40 "오프닝, 전화 받기")에서 사건을 알려 주는 말이 한마디도 없다

그리고 UNITY-97 로 사무실 문에 `ZoneDoor`(현장으로 출발 [E])가 생긴다. 문은 **전화를 받은 뒤** 열려야 한다(사용자 결정 2026-10-13) — 그 신호를 `PhoneTrigger` 가 내보내야 한다.

## 2. 동작

1. **벨 반복**: `StartPhoneRinging()` 에서 `ringtoneAudioSource.loop = true` 로 두고 재생한다(프리팹 값을 코드가 맞춘다). 받으면 멈춘다
2. **받는 키**: `[SerializeField] KeyCode answerKey = KeyCode.E` — 지금은 M 이다. 현장·사무실 문이 모두 E 라 맞춘다(**사용자 확정 2026-10-13**). 안내 문구의 키 이름도 이 값으로 만든다
3. **수신음**: `public AudioSource acceptAudioSource` 추가. 받는 순간 `Play()`(비어 있으면 건너뜀)
4. **통화 대사**: `[TextArea] public string[] callLines` ⚠2 + `public float lineSeconds = 2.5f` ⚠2. 받은 뒤 `phonePanel`/`phoneText` 에 한 줄씩 띄운다(지금의 "전화를 받았습니다" 자리). 마지막 줄 뒤에 **문 안내** `public string doorGuide = "[안내] 사무실 문으로 나가 현장으로 출발하세요."` 를 띄우고 그대로 둔다(문 앞에서 E 를 누를 때까지)
   - 대사 동안 플레이어 조작은 막지 않는다(걸어가며 들어도 된다)
5. **문 열림 신호**: `public UnityEngine.Events.UnityEvent onCallFinished`. 마지막 대사가 끝나 문 안내를 띄우는 순간 한 번 `Invoke()`. 통합이 인스펙터에서 사무실 문의 `ZoneDoor.Unlock()` 을 잇는다(코드가 `ZoneDoor` 를 참조하지 않는다 — 컴파일 의존 없음)
   - `ZoneDoor.Unlock()` 은 문이 켜져 `Awake` 가 끝난 뒤 불려야 한다(그 전이면 `Awake` 가 다시 잠근다, S3 UNITY-97 N1). 전화는 오프닝 독백이 끝난 뒤에야 받을 수 있으므로 정상 흐름에서는 문제없다 — 보고서에 그 근거를 적는다
6. 트리거 밖으로 나가도 이미 받은 뒤의 대사·안내는 계속된다(지금은 받기 전에만 패널을 끈다 — 그대로)
7. 그 밖(트리거 판정·이동 시 안내 문구)은 바꾸지 않는다. 문구 안의 "M키" 는 2번 키 이름으로 바꾼다

## 3. 통화 대사 ⚠2 (제안 — 통합 때 사용자 확인)

조력자는 수사팀 반장, 플레이어는 신입 수사관(오프닝 독백 "당신은 강력 범죄 수사팀의 신입 수사관이다")이다.

1. `[반장] 신입, 사건이다. 지금 바로 움직여.`
2. `[반장] 미인대회 결선장 짐 보관소에서 참가자 박혜리가 숨진 채 발견됐다.`
3. `[반장] 현장은 보존해 뒀다. 방마다 시간은 4분 — 단서를 최대한 챙겨 와.` — 2026-10-22 "2분" → "4분"(방 시간 4분, PR #609). 대사는 `Assets/Main/Office Room.prefab` 의 `Phone_System` `PhoneTrigger.callLines[2]` 에 직렬화돼 있다 — 코드 초기값(`PhoneTrigger.cs`)은 "2분" 그대로이고 프리팹 값이 이긴다
4. `[반장] 용의자 다섯 명은 심문실에 붙잡아 두지. 서둘러.`

- 기본값으로 코드에 넣는다(`callLines` 초기값). 인스펙터에서 바꿀 수 있다

## 4. 통합 몫 (`Assets/Main/Office Room.prefab`)

- `PhoneTrigger.acceptAudioSource` ← `INTERACTION/Phone_System/Accept_Audio`
- `PhoneTrigger.onCallFinished` → 사무실 문 `ZoneDoor.Unlock`, 그 `ZoneDoor.startLocked = true` 로 바꾼다(UNITY-97 통합에서는 `false` 로 둔 값)
- **오프닝 독백의 "용의자는 4명" → "5명"** — `OpeningSequence.monologueLines` 4번째 줄. 용의자는 다섯 명이다(값 수정, 같은 프리팹)
- **Play 확인**: ① 독백 → 벨이 받을 때까지 계속 울림(1분 이상 기다려 확인) ② 전화기 앞 E → 벨 멈춤·수신음 ③ 대사 4줄 → 문 안내 ④ 그 전에는 문에서 E 무반응(잠김), 안내 뒤 `현장으로 출발 [E]` → 현장 ⑤ 다시 하기 → 오프닝 처음부터 같은 흐름 ⑥ 콘솔 에러 0
- 3층: 대사 문구·속도(2.5초)

## 5. 테스트

- 배치모드 컴파일 `error CS` 0, 2장을 시나리오 표로 옮겨 코드 위치를 적는다(보고서)
- **3-1 절차**: 보고서에 "왜·어디를·무엇을" 을 채연주가 읽을 수 있게 적고, 같은 내용을 Jira 댓글로 남길 수 있게 요약 한 단락을 둔다(브레인이 채연주 티켓에 남긴다)

## 6. ⚠ 확인 필요

- ~~⚠1 받는 키 E~~ — **확정(사용자 2026-10-13)**. 기획서 `100_game_design.md` 조작 표(M 전화 받기)도 고친다(문서 영향)
- **⚠2 통화 대사 4줄·2.5초**
