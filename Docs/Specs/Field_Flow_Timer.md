---
task: UNITY-97
role: S2
---
# 명세: 흐름 연결 — 오프닝 출구 · 현장 방별 4분 · 현장 출구

- 작성: `[브레인]` 세션, 2026-10-13. **상태: 확정**(⚠ 항목은 제안값). **2026-10-14 통합 완료** — 코드 PR #418, 씬 PR #445(사용자 머지), 보고 `Reviews/2026-10-13_Integration_FieldBundle.md`(PR #448). 사용자 확정 모양은 2장 끝, ⚠ 처리는 9장. **2026-10-15 방 문(UNITY-258) 통합으로 5장 갱신** — 문이 연결된 방은 시간 끝에 순간이동 없이 문이 열린다(5-2 4번). 코드 PR #479, 씬 PR #505, 보고 `Reviews/2026-10-15_Integration_FieldRoomDoor.md`(PR #506), 동작 정본 `Specs/Field_Room_Door.md`
- Jira **UNITY-97**
- **2026-10-22 방 시간 2분 → 4분**(사용자 결정 "현장 조사 시간 2분 너무 짧대", PR #609) — `Field.prefab` `roomSeconds` 240. 코드 기본값 `120f` 는 그대로(프리팹 값이 이긴다). 2·5·7장의 시간 표기를 4분으로 고쳤다
- 범위: **신규 스크립트 셋** — `Assets/Jeong/Scripts/ScreenFader.cs`·`ZoneDoor.cs`·`FieldRoomTimer.cs`. **기존 스크립트는 바꾸지 않는다**(`GameFlowManager` 는 공개 API `RequestZone`·`Current`·`OnZoneChanged` 만 쓴다). 씬·프리팹·팀원 폴더는 건드리지 않는다 — 부착·배치는 통합 몫(7장)
- 병렬: UNITY-248(`DemoSkip.cs`)·249(`EndingPlayer.cs`)·250(`Field_Aim.md`)·251(`Player_Crouch.md`) 와 **파일이 겹치지 않는다**
- 함께 보는 문서: `Specs/Game_Flow_Manager.md`(구역 전환), `Specs/Field_Structure.md` 4장(현장 좌표), `205_audio_sequence.md` 2장(오프닝)

## 1. 왜 하나

지금 게임은 **오프닝 → (끊김) → 현장 → (끊김) → 심문실** 이다(`Planning/남은작업_2026-10-27.md`).
- 사무실 문(`Door_1`)에는 콜라이더도 스크립트도 없고 문 뒤에 바닥도 없어 **오프닝에서 나갈 길이 없다**
- 현장에는 **제한 시간도 출구도 없다**. 들어가고 나오는 길은 `GameFlowManager` 검증 메뉴뿐이다

## 2. 확정 결정 (2026-10-13 사용자)

| 항목 | 결정 |
|---|---|
| 현장 제한 시간 | **방에 들어가면 그 방 4분**(2026-10-22 2분 → 4분)**.** 복도에서는 줄지 않는다. 그 방 시간이 0 이 되면 **복도로 내보내고 그 방은 다시 못 들어간다.** 다섯 방을 다 쓰거나 '수사 종료' 를 하면 심문실로 (2026-10-14 사용자 결정으로 "복도로 내보내기" 가 바뀌었다 — 방 문이 생겨 들어가면 닫히고 4분 뒤 열리며 걸어 나간다, 닫힌 문 앞 E 두 번으로 일찍 나가기. `Specs/Field_Room_Door.md` 2장, 2026-10-15 통합) |
| 타이머 모양 | **화면 위 가운데 큰 숫자 + 둘째 줄 방 이름.** 30초 남으면 빨갛게 깜빡임 (기준 그림 아래) |
| 오프닝 출구 | **전화를 받은 뒤 사무실 문에 '현장으로 출발 [E]'** → 화면이 어두워졌다 현장에서 밝아진다 |

**기준 그림 — 이 그림과 같게** (합격 기준, 사용자 확인 2026-10-13)

```
┌──────────────────────────────────────────────┐
│                  ⏱  01:42                     │   ← 남은 시간 (크게)
│                   짐 보관소                    │   ← 지금 방 이름
│                                              │
│                                              │
│                      ·                       │
│                                              │
│                                              │
└──────────────────────────────────────────────┘
  방 안에서만 보인다. 복도에서는 숨는다.
  30초 남으면 숫자가 빨갛게 깜빡임
```

**확정 모양 (2026-10-14 사용자, 통합 3층에서 즉석 조정).** 배치는 위 그림 그대로이고 글꼴·바탕만 바꿨다.
- **반투명 둥근 판**(검정 45 %) **240 × 104**, 위 가운데(−14)
- 숫자 **LiberationSans SDF 56**(자리 폭이 일정해 줄어들 때 흔들리지 않는다)·자간 4
- 방 이름 **Pretendard 24**·불투명 85 %
- 처음 모양(판 없음, 520 × 112, 숫자 Pretendard Black 64·방 이름 30)은 사용자가 "폰트가 좀 못생겨서 더 정돈된 느낌으로" 라고 해 바꿨고, 바꾼 뒤 "타이머 괜찮아". 사진 `Reviews/images/2026-10-13_FieldBundle/11_final_timer_aim.png`·`12_final_timer_warn.png`

## 3. `ScreenFader` (신규)

화면을 검게 덮었다 걷는 공용 페이드. 상시 켜진 Overlay 캔버스에 하나(통합).

| 필드 | 뜻 |
|---|---|
| `Image fadeImage` | 전체 화면 검은 `Image`. 시작할 때 알파 0, 투명할 때는 `raycastTarget = false`, 페이드 중에는 `true`(클릭 막기) |
| `float outSeconds = 0.4f` ⚠1 | 검게 되는 시간 |
| `float holdSeconds = 0.1f` ⚠1 | 검은 채로 머무는 시간 |
| `float inSeconds = 0.4f` ⚠1 | 다시 밝아지는 시간 |

- `public static ScreenFader Instance` — `GameFlowManager` 와 같은 방식(정적 초기화 `RuntimeInitializeOnLoadMethod` 포함, 둘째 인스턴스는 경고 후 비활성)
- `public bool IsFading`
- `public bool FadeOutIn(System.Action atBlack)` — 검게 → `atBlack` 호출 → 머묾 → 밝게. **이미 페이드 중이면 아무것도 하지 않고 `false`**. 시간은 `Time.unscaledDeltaTime`
- 부르는 쪽은 `Instance` 가 null 이면 **`atBlack` 을 바로 부른다**(페이드 없이 동작 — 팀원 연습 씬 등)
- `atBlack` 안에서 예외가 나도 화면이 검은 채 멈추지 않게 밝히기까지 간다 — 코루틴에서는 `finally` 안에 `yield` 를 쓸 수 없어(CS1625) `try/catch` + `Debug.LogException` 으로 잡는다(2026-10-13 구현·S3 확인으로 정정)

## 4. `ZoneDoor` (신규)

"이 자리에서 E 를 누르면 다음 구역으로". 오프닝 출구와 현장 출구 둘 다 이것으로 한다.

| 필드 | 뜻 |
|---|---|
| `GameZone target` | 갈 구역 |
| `string promptText` | 예: `현장으로 출발`, `수사 마치고 심문실로` |
| `bool startLocked = false` | 켜면 `Unlock()` 이 불릴 때까지 안내도 E 도 없다 |
| `bool confirmTwice = false` | 켜면 첫 E 에 `confirmText` 를 띄우고, `confirmWindow` 안에 E 를 한 번 더 눌러야 간다 |
| `string confirmText = "한 번 더 누르면 이동"` ⚠2 | |
| `float confirmWindow = 3f` ⚠2 | |
| `GameObject promptRoot` / `TMP_Text promptLabel` | 자기 안내 UI(오프닝처럼 `FieldPrompt` 가 없는 곳). **둘 다 비어 있으면 `FieldPrompt.Instance` 를 쓴다**(현장) |

- 같은 오브젝트에 `isTrigger` 콜라이더가 있어야 한다(없으면 경고 — 옛 `ZoneTriggerVolume` 과 같은 문구, 그 파일은 2026-10-16 삭제). 플레이어는 `Player` 태그
- `OnEnable` 에서 플레이어가 이미 트리거 안이면 직접 판정한다(`EvidencePickup.IsPlayerInsideTrigger` 와 같은 방식 — 구역 재진입 때 `OnTriggerEnter` 가 오지 않는다)
- 안내 문구: 자기 UI 면 `promptText + " [E]"`(⚠3 — 에임 명세 `Field_Aim.md` 의 "문구 뒤에 키" 와 같은 모양). `FieldPrompt` 를 쓸 때는 `FieldPrompt.Show(this, promptText)` 로 넘기고 모양은 `FieldPrompt` 에 맡긴다. 나갈 때·잠김·비활성 때 `Hide(this)`
  - **구현 (S2 J3)**: 자기 UI 모양은 인스펙터 값 **`promptFormat = "{0} [E]"`** 로 뺐다 — 키나 모양을 바꿀 때 코드가 아니라 값만 고친다. 두 번 누르기 문구도 같은 모양(`한 번 더 누르면 이동 [E]`)
- E: 트리거 안 · 잠기지 않음 · 플레이어가 막히지 않음(`PlayerController.IsBlocked`, 플레이어에서 `GetComponentInParent`) · 페이드 중 아님 → `ScreenFader.FadeOutIn(() => GameFlowManager.Instance?.RequestZone(target))`. 관리자가 없으면 경고 한 줄
- `public void Unlock()` / `public bool IsLocked`. **한 번 풀리면 다시 잠그지 않는다**(다시 하기는 씬을 다시 불러오므로 그때 초기값으로 돌아간다 — `GameRestart`)
- 현장 출구는 **에임 대상이 아니다**(트리거만). 에임 명세(UNITY-250)와 독립이다. 맞추고 싶으면 나중에 후속

**오프닝 출구의 잠금.** 전화를 받았다는 신호는 채연주 폴더 `PhoneTrigger` 에 있고 지금은 밖에서 읽을 수 없다. 그 신호를 내보내 `ZoneDoor.Unlock()` 에 잇는 일은 **오프닝 연출 작업(채연주 폴더, 별도 명세)** 에서 한다. 그 전까지는 통합이 오프닝 출구를 `startLocked = false`(처음부터 열림)로 둔다. (2026-10-14 해소: UNITY-253 — `PhoneTrigger.onCallFinished` 가 반장 대사 끝에 신호를 내고, 통합이 오프닝 출구 `startLocked = true` + `onCallFinished → ZoneDoor.Unlock` 으로 이었다. 코드 PR #433, 씬 PR #456)

## 5. `FieldRoomTimer` (신규)

현장에 하나(통합이 `Field/FieldUI` 에 붙인다).

### 5-1. 인스펙터

| 필드 | 뜻 |
|---|---|
| `RoomEntry[] rooms` | 방 다섯 개(아래) |
| `float roomSeconds = 120f` | 방마다 시간(사용자 확정). **`Field.prefab` 값은 240**(2026-10-22 4분, PR #609) — 코드 기본값은 그대로 |
| `float warnSeconds = 30f` ⚠4 | 이하이면 빨강 깜빡임 |
| `float blinkPeriod = 0.5f` ⚠4 | 깜빡임 주기 |
| `GameObject timerRoot` · `TMP_Text timeLabel` · `TMP_Text roomLabel` | 2장 기준 그림의 UI |
| `Color normalColor = white` · `Color warnColor = red` | |
| `TMP_Text noticeLabel` (선택) | "짐 보관소 조사 시간이 끝났습니다" 같은 알림. 비면 로그만 |
| `float noticeSeconds = 2.5f` ⚠4 | 알림이 떠 있는 시간 |
| `string roomEndedFormat = "{0} 조사 시간이 끝났습니다"` ⚠4 | 방 시간 끝 알림. `{0}` 에 `displayName` (구현 때 인스펙터 값으로 뺐다 — S2 J4) |
| `string allEndedText = "모든 방 조사를 마쳤습니다"` ⚠4 | 다섯 방 소진 알림 (같은 이유, S2 J4) |
| `string roomEndedDoorFormat = "{0} 조사 시간이 끝났습니다 — 문으로 나가세요"` · `string roomLeftFormat = "{0} 조사를 마쳤습니다 — 문으로 나가세요"` | **(2026-10-15 UNITY-258)** 문이 연결된 방의 알림 — 시간 끝(문이 열린다 — **2026-10-20 UNITY-271 부터 쓰지 않음**: 시간 끝은 페이드 → 문 앞 이동, 알림은 `roomEndedFormat`) / 닫힌 문 앞 E 두 번(일찍 나가기). `roomEndedFormat` 은 문 없는 방(순간이동) 전용으로 남는다. `Field_Room_Door.md` 4-3 |
| `Transform player` | 비면 `Player` 태그로 찾는다(켜진 것) |
| `Transform playerSpawn` | 현장에 들어올 때 플레이어를 놓을 자리. 비면 옮기지 않는다 |
| `bool pauseWhileBlocked = false` ⚠5 | 켜면 수첩 등 UI 가 열려 조작이 막힌 동안 시간이 멈춘다. 기본은 **멈추지 않는다** |

`RoomEntry` (직렬화 클래스): `string roomId`(예 `room_keep`) · `string displayName`(예 `짐 보관소`) · `Collider area`(방 안쪽을 덮는 트리거 상자 — **경계(`bounds`)만 쓴다**) · `Transform exitPoint`(그 방 문 앞 복도, 복도 쪽을 봄) · `GameObject doorBlocker`(문 통로를 막는 솔리드 상자, 처음엔 꺼 둠) · **`RoomDoor door`**(2026-10-15 UNITY-258 — 그 방 문. **비면 지금 동작 그대로**: 시간 끝에 `exitPoint` 로 옮기고 `doorBlocker` 를 켠다. 문이 있는 방에서는 `exitPoint`·`doorBlocker` 를 쓰지 않는다 — 지우지 않고 폴백으로 둔다)

### 5-2. 동작

1. **현장일 때만 돈다.** `GameFlowManager.Instance` 가 **없으면 아무것도 하지 않고 UI 를 숨긴다**(팀원 연습 씬에 `Field` 프리팹 인스턴스가 있다 — 거기서 방 시간 뒤 쫓겨나면 안 된다). 있으면 `OnZoneChanged` 를 구독하고 `Current == Field` 일 때만 돈다
2. **현장에 들어올 때**(`OnZoneChanged` 의 다음이 Field, 또는 켜질 때 이미 Field): 모든 방을 초기화 — 남은 시간 `roomSeconds`, 소진 아님(진행 중), `doorBlocker` 끔, **문이 있는 방은 문을 바로 열고(`Open(instant)`) 일찍 나가기를 끈다**(2026-10-15 UNITY-258). `playerSpawn` 이 있으면 플레이어를 그 자리·방향으로 옮긴다(`CharacterController` 를 껐다 옮기고 켠다 — `PlayerController` 낙하 방어와 같은 방식)
3. **매 프레임**: 플레이어 위치가 `area.bounds` 안에 드는 **소진되지 않은** 방을 지금 방으로 본다(트리거 이벤트를 쓰지 않는다 — 재진입 때 이벤트가 안 오는 문제를 피한다). 지금 방이 있으면 그 방 남은 시간을 줄이고 UI 를 보인다. 없으면(복도) UI 를 숨기고 시간은 그대로
   - 표시: `mm:ss`, 초는 올림(시작이 `04:00`, 다음이 `03:59` — 2026-10-22 전에는 `02:00`·`01:59`). `roomLabel` 은 `displayName`
   - `warnSeconds` 이하: `timeLabel` 색이 `blinkPeriod` 마다 `warnColor` ↔ `normalColor`
   - `pauseWhileBlocked` 가 켜져 있고 플레이어가 막혀 있으면 줄지 않는다
   - **(구현, S2 J1)** 방 시간은 `Time.deltaTime`(시간 배율 적용)으로 줄인다 — 김서연 조력자 대사(`HelperDialogueTrigger`)가 `Time.timeScale = 0` 으로 멈추는 동안은 방 시간도 멈춘다. 페이드·깜빡임·알림·두 번 누르기 대기는 `unscaledTime`
   - **(2026-10-15 UNITY-258)** 방 상태는 진행 중 / 끝남 / 닫힘(다 씀) 셋이다. "지금 방" 판정은 **닫힘이 아닌 방**(진행 중·끝남)을 넣는다 — 문이 있는 방은 끝난 뒤에도 플레이어가 안에 서 있는 동안을 알아야 한다. 끝난 방 안에서는 시간이 줄지 않고 `00:00` 을 경고 색으로 고정해 보인다. 문 여닫기는 매 프레임 상태·위치로 맞춘다(진행 중 방 안이면 닫고 일찍 나가기 허용, 밖이면 연다). 표는 `Field_Room_Door.md` 4-2
4. **방 시간이 0**(문이 있는 방은 닫힌 문 앞 E 두 번 — 일찍 나가기 — 도 같다): 그 방을 소진(끝남 이상)으로 표시하고
   - **마지막 남은 방이었으면**(다섯 방 모두 소진) → `ScreenFader.FadeOutIn` 의 검은 순간에 `GameFlowManager.RequestZone(Interrogation)`. 알림 "모든 방 조사를 마쳤습니다" ⚠4. 문이 있는 방이어도 **문을 열지 않고** 바로 간다(걸어 나올 필요 없음)
     - **이 알림은 거의 보이지 않는다**(S2 J6) — 검게 되는 0.4초 동안만 보이고, 심문실로 넘어가며 Field 가 꺼질 때(5번) 같이 숨는다. 브레인이 그대로 받아들였다(S3 97 머리말). 보이게 하려면 전환 전에 기다리거나 알림을 상시 캔버스에 두는 후속이 필요하다
   - **문이 연결된 방**(`RoomEntry.door`, 2026-10-15 UNITY-258) → 페이드·순간이동 **없이** 그 방을 **끝남**으로 두고 문을 연다. 알림 `roomEndedDoorFormat`(시간 끝) / `roomLeftFormat`(일찍 나가기). 끝난 방 안에서는 점 에임이 숨어(`InteractionLocked`) 증거·가구가 E 를 받지 않는다. 플레이어가 걸어 나가 문간을 벗어나면 문이 닫히고 **닫힘(다 씀)** — 다시 못 들어간다. **지금 다섯 방 모두 문이 있다**(씬 PR #505)
   - **문이 없는 방**(폴백) → 검은 순간에 플레이어를 `exitPoint` 로 옮기고 `doorBlocker` 를 켠다. 알림 "<방 이름> 조사 시간이 끝났습니다"(`roomEndedFormat`)
   - 페이드 중에는 같은 처리를 두 번 하지 않는다
5. **현장을 떠날 때**(`OnZoneChanged` 의 이전이 Field): 멈추고 UI·알림을 숨긴다. 초기화는 다음에 들어올 때 한다(2026-10-15 UNITY-258: 모든 문의 일찍 나가기를 끈다. 문 여닫힘은 다음 진입이 맞춘다)
   - **어떤 길로 떠나든 같다** — 시간 소진, 현장 출구(`ZoneDoor`), 녹화 도구 F9(UNITY-248 은 `GoInterrogation()` 을 바로 부른다). 그래서 F9 에 따로 맞출 것이 없다
6. 공개 읽기: `public string CurrentRoomId`(복도면 null) · `public float RemainingInCurrentRoom` · (2026-10-15 UNITY-258) `public static FieldRoomTimer Instance`(둘째는 경고 후 비활성, 정적 초기화 포함) · `public bool InteractionLocked`(현장이고 플레이어가 끝남 상태인 방 안 — `FieldAim` 이 읽고 점을 숨긴다)

### 5-3. 검증 메뉴

백그라운드 에디터에 키를 넣을 수 없으므로(`GameFlowManager` 와 같은 이유) 컨텍스트 메뉴를 둔다. Play 중에만 동작.
- `검증: 지금 방 남은 시간 5초로`(끝난 방이면 바꾸지 않는다)
- `검증: 방 상태 로그` — 방마다 남은 시간·소진 여부, 지금 방 (2026-10-15 UNITY-258: 상태 진행 중/끝남/닫힘, 문 열림/닫힘/움직이는 중/없음, 줍기 막힘)
- (2026-10-15 UNITY-258) `검증: 지금 방 일찍 나가기` — 닫힌 문 앞 E 두 번과 같은 경로. 문 없는 방·끝난 방이면 로그만

## 6. 오프닝 시작 (`startZone`)

`Game_Flow_Manager.md` 9장 5번이 "오프닝 → 현장 출구가 붙은 뒤 `startZone` 을 Opening 으로" 라고 보류해 두었다. 이 작업으로 출구가 생기므로 **통합이 `startZone` 을 `Opening` 으로 바꾼다**(인스펙터 값, 코드 기본값은 그대로). **2026-10-14 바꿨다**(씬 PR #445).

## 7. 통합 몫

- **페이드**: `GameManager` 아래 상시 켜진 Screen Space Overlay 캔버스(정렬 순서를 다른 캔버스보다 높게) + 전체 화면 검은 `Image`(알파 0) + `ScreenFader`
- **오프닝 출구**(`Assets/Main/Office Room.prefab` — 통합만 만진다): 사무실 문 앞 바닥에 트리거 상자 + `ZoneDoor`(target `Field`, `현장으로 출발`, `startLocked = false` — 4장), 사무실 캔버스에 작은 안내 UI(전화 안내 패널과 겹치지 않게)
- **현장**(`Assets/Jeong/Prefabs/Field.prefab`, 에디터로): `FieldUI` 에 `FieldRoomTimer` + 2장 그림의 타이머 UI + 알림 라벨. 방마다 `area`(방 안쪽 12 × 8 × 3, `Field_Structure.md` 4장 중심 좌표 — 벽·문틀 안쪽으로, 복도에 삐져나오지 않게), `exitPoint`(문 앞 복도), `doorBlocker`(문 통로 0.95 × 2.3 을 막는 솔리드 상자, 꺼 둠). `playerSpawn` 은 지금 플레이어 시작 자리(`(−16, 0, 0)`, 동쪽을 봄)
- **현장 출구**: 복도 ~~서쪽 끝(플레이어 시작 자리 근처)~~ **동쪽 끝**(2026-10-20 관통 QA 수정 #574 — 시작 자리 반대편, 트리거 x 217.45, `FieldExitDoorVisual` 을 y 180° 돌려 동쪽 벽에)에 `ZoneDoor`(target `Interrogation`, `수사 마치고 심문실로`, **`confirmTwice = true`** ⚠2) (2026-10-14 현장 후속 #470: 출구 자리에 **보이는 문** `Field/FieldExitDoorVisual` — 사무실과 같은 `Door_1.fbx` 를 실척(배율 0.722)으로 서쪽 벽에 붙이고 문 위에 `심문실` 표지. 콜라이더 없는 모양뿐이고 동작은 `FieldFlow/FieldExitDoor` 그대로 — 에임 대상 아님(4장))
- `GameFlowManager.zones` 에 Field 구역이 들어 있는지 확인(없으면 등록), `startZone = Opening`(6장)
- 조력자 대사 트리거(`room_*_Trigger`, 김서연 `HelperDialogueTrigger`)는 이 작업과 무관하다 — 건드리지 않는다 (2026-10-14 현장 후속 #470: 다섯 트리거는 꺼 두고 현장 진입 때 한 번 뜨는 `Field/FieldEntryGuide` 로 바꿨다 — `204_rooms_notebook.md` 1장. 방 타이머 동작은 그대로) (2026-10-15 방 문 #505: 진입 안내 4줄 → **5줄**, 방 문 동작에 맞춘 문구 — `Field_Room_Door.md` 5장)

**Play 확인**
1. Play → 오프닝 독백 → 전화 → 사무실 문 앞 `현장으로 출발 [E]` → 어두워졌다 현장 복도 시작 자리에서 밝아짐
2. 짐 보관소에 들어서면 위 가운데 `04:00` + `짐 보관소`, 복도로 나오면 숨고 시간 멈춤, 다시 들어가면 이어서
3. `검증: 지금 방 남은 시간 5초로` → 30초 이하 빨강 깜빡임 → 0 에서 복도 문 앞으로 옮겨짐 + 알림, 그 방 문이 막힘
4. 복도 동쪽 끝 출구 E 한 번 → 확인 문구, 한 번 더 → 심문실
5. 다시 하기 → 오프닝부터, 현장 방 시간이 모두 `04:00` 으로 돌아옴
6. 팀원 연습 씬(`FieldPractice/Field_room_keep.unity`)에서 타이머가 뜨지 않음
7. 콘솔 에러 0

## 8. 테스트

- `Assets/Jeong` 에는 테스트 어셈블리가 없다 — 배치모드 컴파일 `error CS` 0, 5-2·4장을 시나리오 표로 옮겨 코드 위치를 적는다(보고서)

## 9. ⚠ 확인 필요

- **⚠1 페이드 0.4 / 0.1 / 0.4 초** — 통합 확인 때 느낌으로 조정(즉석 조정 대상: 값). **2026-10-14 통합 3층에서 사용자 지적 없음 — 그대로 둔다**
- **⚠2 현장 출구 두 번 누르기** — 실수로 수사를 끝내는 것을 막는 안. 문구·3초는 제안
- **⚠3 자기 안내 UI 문구 모양** `<문구> [E]` (인스펙터 `promptFormat`, 4장)
- **⚠4 경고 30초·깜빡임 0.5초·알림 2.5초·알림 문구** — **2026-10-14 통합 3층에서 사용자 지적 없음 — 그대로 둔다.** 문구는 인스펙터 `roomEndedFormat`·`allEndedText`(5-1)
- **⚠5 UI 가 열린 동안 시간을 멈출지** — 기본은 멈추지 않음
- ~~타이머 모양~~ — **2026-10-14 사용자 확정**(2장 끝 "확정 모양")
