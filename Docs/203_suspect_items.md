# 203 — 용의자 선택 UI · 심문용 아이템 인벤토리 (Assets/Jiho)

> 소유: 지호. 스크립트 `Assets/Jiho/Scripts/`, 프리팹 `Assets/Jiho/Prefabs/`, `SuspectManager.prefab`, `Suspect_ScrollView.prefab`, 테스트 씬 `SuspectSelect/SuspectSelect_Scene.unity`.
> 기획 근거: `100_game_design.md` 3~4장. 서버: `206_server.md` 2·4장.

## 1. 구성 요소

| 클래스 | 역할 | public API |
|---|---|---|
| `SuspectManager` | `OnEnable` 시 `GET /api/suspects` + `GET /api/suspects/interrogate-count` 를 순서대로 호출해 미리 배치된 슬롯(`prePlacedSlots`)에 이름·"N번 심문한 용의자" 바인딩. 심문 버튼 → `ChatManager.SetCurrentSuspect`, `POST /api/suspects/interrogate`, 선택 캔버스 off, `SuspectEntrance.TriggerWalkToChair()` | 인스펙터 필드(`suspectSelectionPanel`, `prePlacedSlots`, `suspectEntrances`, `suspectSelectionCanvas`, `interManager`, `chatManager`) |
| `ItemInventoryManager` | `OnEnable` 시 `GET /api/inventory` → `ItemSlot.Setup` 으로 슬롯 바인딩. 안내 박스(`ShowNotice/HideNotice`), 경고 토스트 5초. `PostUseItem(itemId)` → `POST /api/inventory/use` | `PostUseItem`, `ShowNotice`, `HideNotice`, `ShowWarningToast`, 필드 `chatManager` |
| `ItemSlot` | 슬롯 1개. 클릭 토글 → `ChatManager.SelectItemForAttack / ClearSelectedItem`. **2026-10-20(UNITY-270 F16, #579)**: 공개 정적 `ItemSlot.ClearSelection()` — `ChatManager.ClearSelectedItem` 끝에서 불러 남은 슬롯 선택을 푼다(돌려보낸 뒤 다른 아이템 선택 때 "중복 선택" 안 뜸). 사용된 아이템(`is_used_in_int==1`)은 비활성. 한 번에 하나만 선택(static `currentSelectedSlot`) | `Setup(id, name, icon, used, manager)`, `OnSlotClicked()`, 중첩 DTO `ItemData` |
| `InputFieldEnterSubmit` | TMP 입력창에서 Enter 로 전송 버튼 클릭 | — |
| (`Assets/Jeong`) `LoginSceneLoader` | **`Login.unity` 의 `AuthManager` 오브젝트에 붙어 있다 (PR #182, 2026-09-18).** `loginButton` 이 `AuthManager` 의 로그인 버튼(`loginButton` — 지금 경로 `Canvas/Login Panel/LoginCard/loginButton`, 2026-10-15 UNITY-257 에서 부모만 `LoginCard` 로 바뀜)을 가리키며, 클릭마다 `PlayerPrefs` 의 `AuthToken` 키를 지운 뒤 키가 새로 생기면 `Main_Scene` 을 로드한다. **로그인 버튼 오브젝트를 바꾸면 이 로더의 `loginButton` 도 같이 바꿔야 한다.** `AuthManager` 는 고치지 않는다(`202_interrogation.md` 1장) | — |

## 2. 슬롯 바인딩 방식

- 슬롯은 프리팹을 런타임 생성하지 않고 **씬에 미리 배치**한 고정 슬롯을 순서대로 채운다 (`Mathf.Min(응답 개수, 슬롯 개수)`)
- 용의자 슬롯 자식 이름 규약: `Name_Text(TMP)`, `Seate_Text(TMP)`, `interrogate_Button`
- 아이템 아이콘: `Resources.Load<Sprite>($"ItemIcons/{item_id}")`
- 아이템 이름은 첫 번째 또는 두 번째 공백에서 줄바꿈해 표시

## 3. 데이터 흐름

```
SuspectManager.OnEnable → GET /api/suspects ─┐
                        → GET /interrogate-count ┴→ suspect_id 로 chat_count 결합 → 슬롯 i ↔ response.suspects[i] ↔ suspectEntrances[i]
심문 버튼(i) → ChatManager.SetCurrentSuspect(suspect_id) → POST /api/suspects/interrogate {suspect_id} → suspectEntrances[i].TriggerWalkToChair()
ItemInventoryManager.OnEnable → GET /api/inventory → prePlacedSlots[i].Setup(inventory[i])
ItemSlot 클릭 → ChatManager.SelectItemForAttack(name, id)  (해제: ClearSelectedItem)
```

## 4. 알려진 문제 (2026-09-09, `Reviews/2026-09-08_S3_main_review.md`)

| # | 내용 | 권고 |
|---|---|---|
| H5 | DB 행 순서와 `suspectEntrances[i]` 를 **인덱스로** 짝지음. 서버 쿼리에 `ORDER BY` 가 없어 순서가 바뀌면 엉뚱한 모델이 걸어옴 | `suspect_id` 로 매칭 (씬 용의자 오브젝트 이름이 이미 `swan/reporter/screening/director/beautiful`). 서버에 `ORDER BY suspect_id` 요청 |
| ~~M3~~ **해결(2026-10-20 #579 — `ItemSlot.ClearSelection`)** | 전송 후 `ChatManager` 는 첨부를 해제하지만 `ItemSlot` 은 선택 상태로 남아 다음 아이템 선택 시 "중복 선택 불가" 토스트. `PostUseItem` 호출부가 없어 `is_used_in_int` 가 갱신되지 않음 | main 에 있는 `ChatManager.OnEvidenceJudged(suspect_id, item_id, evidenceValid)` 이벤트(PR #55)를 구독 → 슬롯 리셋 + `PostUseItem`. `evidenceValid=false` 도 사용 처리할지 ⚠ 확인 필요 |
| M6 | `ItemSlot.ItemData` 가 Sleepyeon 의 최상위 `ItemData` 와 이름이 같음 | 공용 DTO 로 통합 (`201_common.md` 4.1) |
| M7 | 서버 주소 하드코딩 2곳 | `ServerConfig` 도입 시 교체 |
| L4 | `SuspectManager` 가 상시 활성이라 `chat_count` 를 씬 로드 시 1회만 조회 | 선택 UI 열릴 때 재조회 |
| — | `ItemInventoryManager.cs:121` 주석의 URL 이 `/api/items/use` (실제 `/api/inventory/use`) | 주석 수정 |
| L1 | `InputFieldEnterSubmit.cs` CP949 인코딩 | UTF-8 재저장 |
| ~~**L5**~~ | **해소 (2026-09-23, PR #229).** 라벨을 66×53 으로 줄이고 왼쪽으로 옮겨 입력 칸을 덮지 않게 했다(Raycast Target 해제 대신 위치·크기 조정). 옛 기술: **(2026-09-18 사용자 실측) `Login.unity` 회원가입 패널의 라벨 `Text (TMP)`("아 이 디 : / 비밀번호 : / 닉네임 …", 200×50)이 형제 중 마지막이라 맨 위에 그려지고 Raycast Target 이 켜져 있어 `Input_Username` 위쪽 24px·`Input_Password` 아래쪽 21px 를 왼쪽 134px 폭만큼 덮는다. 두 칸은 오른쪽 끝 조금만 눌린다(닉네임 칸은 멀쩡)** | 그 라벨의 **Raycast Target 해제** (한지호). 로그인 기능 자체는 정상(실제 계정 로그인 → `Main_Scene` 로드 확인 2026-09-18) |
| ~~**L6**~~ | **해소 (2026-09-23, PR #229).** `AuthManager.Update` 가 Tab/Shift+Tab 으로 `FindSelectableOnDown/Up` 을 `Select()` 한다. 패널을 열 때마다 첫 칸에 포커스가 간다(`FocusInputField`). 칸 순서는 씬 Navigation 설정을 따른다. 옛 기술: **(요청, 2026-09-18 사용자)** 로그인·회원가입 입력 칸에서 **Tab 키로 다음 칸으로 이동**이 안 된다. `StandaloneInputModule` 은 Tab 을 다루지 않으므로 스크립트가 필요하다 | 한지호: `Update` 에서 Tab 입력 시 `EventSystem.current.currentSelectedGameObject` 의 `Selectable.FindSelectableOnDown()`(Shift+Tab 은 `OnUp`) 을 `Select()` 하는 스크립트 하나를 `Login.unity` 에 붙인다. 입력 칸 순서는 각 `TMP_InputField` 의 Navigation 을 Explicit 으로 지정하면 확실하다. `InputFieldEnterSubmit` 옆에 두면 된다 |
| ~~**L7**~~ | **해소 (2026-10-15, UNITY-257 씬 PR #500 사용자 머지).** 로그인 화면 통합에서 `Canvas` 의 Canvas Scaler 를 **`Scale With Screen Size`·1920×1080·Match 0.5** 로 저장했다(한지호에게 알린 뒤 통합이 직접). 1280×720·1600×900·1920×1080·2560×1440 에서 같은 모습(잘림·겹침 없음). 아래 "로그인 화면" 절. 옛 기술: **(요청, 2026-09-23)** `Login.unity` 캔버스가 `Constant Pixel Size`·기준 800×600 이라 다른 해상도에서 화면이 어그러진다. 사용자가 로컬에서 `Scale With Screen Size`·1920×1080 으로 바꿔 봤고(그 변경은 통합 때 버렸다), **한지호에게 요청해 둔 상태** | ~~한지호: `Login.unity` 의 Canvas Scaler 를 `Scale With Screen Size`, 기준 해상도 1920×1080 으로 저장~~ — 끝남 |

## 5. 테스트 체크리스트

- [ ] 용의자 5명 이름·심문 횟수 표시, 버튼 클릭 시 해당 모델만 걸어옴
- [ ] 아이템 슬롯 아이콘 로드, 사용된 아이템 비활성
- [ ] 아이템 선택 → 안내 문구, 다른 슬롯 클릭 시 경고 토스트, 같은 슬롯 재클릭 시 해제
- [ ] 전송 후 슬롯 선택 상태 해제 (M3 반영 후)

---
**관련 문서**: `100_game_design.md` · `202_interrogation.md` · `206_server.md` · `201_common.md`

## 라운드제 영향 (2026-09-18, UNITY-221)

- **"N번 심문한 용의자" 의 N 은 이제 "그 용의자를 심문한 라운드 수"(0~2)** 다. 값 출처(`chat_count`)는 그대로 — 서버가 라운드 첫 질문 때 맞춘다(`206_server.md` 1장 R8)
- `POST /api/suspects/interrogate`(심문 버튼)는 이제 **아무것도 소비하지 않는다.** 다른 용의자 심문 중(잠금)이면 409 `SUSPECT_LOCKED` 가 오며 동작에는 영향이 없다
- **선택 창 회색 처리**는 `Assets/Jeong` 의 `SuspectSelectRoundGate` 를 씬의 `SuspectUI` 루트에 덧붙여서 한다(`SuspectManager.cs`·프리팹 원본 무수정). **가정: 슬롯 i = `/api/suspects` 응답 i번째, `suspectEntrances` 도 같은 순서**(2026-09-18 통합에서 일치 확인). 한지호가 순서를 바꾸면 틀어진다 — 바꿀 때 알려 달라
- 지목 UI(UNITY-71): 최소 지목이 쉬는 시간 화면에 먼저 들어갔다. 한지호 UI 는 `RoundBreakPanel.useExternalAccuseUI` 를 켜고 `onAccuseRequested` 에 연결해 대체한다. `GET /api/round` 의 `can_accuse` 로 버튼을 열고, 결과로 `GameFlowManager.RequestEnding(isKiller)` 를 부른다

## 용의자 초상화·슬롯 정리 (2026-09-23, UNITY-222)

- 슬롯 자식 `Image` 에 **초상화가 런타임에 들어간다**(`SuspectSelectRoundGate`, `Assets/Resources/SuspectPortraits/<suspect_id>.png`). 씬에서는 스프라이트를 비워 두고 크기만 179.78 정사각·`preserveAspect` 로 맞춰 뒀다. 라운드를 마친 용의자는 슬롯 전체(사진 포함)가 0.35 로 흐려진다
- **`leave_Button` 은 씬 인스턴스 5개에서 꺼 뒀다**(사용자 결정). `Assets/Jiho/Prefabs/Suspect_Slot.prefab` 원본은 그대로다 — 프리팹을 다시 배치하면 버튼이 살아난다
- 초상화는 에디터 도구로 다시 만들 수 있다: `CrimeScene/용의자 초상화 찍기 (보조 조명 강제)`. 씬 조명만 쓰는 기본 메뉴는 어둡다. 규칙은 `Specs/Suspect_Portraits_Notebook.md` 3-1·3-2
- 수첩에도 용의자 탭이 생겼다(`SuspectNotebookTab`, `202_interrogation.md`). 내용은 서버 `profile`·`relations` 를 그대로 보여 주는 단계다 — 문구 다듬기는 나중

## 아이템 창 미획득 필터 (2026-09-23, UNITY-226)

- 2026-09-18 에 요청했던 "슬롯 필터"를 우리 쪽 덧붙임으로 해결했다: `InterUI/InterPanel/Itemch` 의 `ItemSlotAcquiredFilter`(`Assets/Jeong`). **`ItemInventoryManager`·`ItemSlot`·프리팹 원본은 그대로다.** 한지호가 `is_acquired` 를 직접 보게 되면 이 컴포넌트를 떼면 된다
- 알아 둘 것 두 가지
  - `ItemInventoryManager` 는 상시 활성인 `GameManager` 에 붙어 있어 `OnEnable` 이 **게임 시작 때 한 번만** 돈다. 창을 여닫을 때마다 도는 것은 `Itemch` 쪽이다
  - 씬의 `ItemSlot` 23개(2026-10-20 #574 부터 25개 — 늘린 둘도 같은 값)는 `itemId` 가 옛 값 `fire extinguisher`(공백)로 직렬화돼 있다. 런타임에 `Setup` 이 덮어쓰므로 게임에는 영향이 없지만, **슬롯의 `itemId` 를 믿는 코드는 위험하다**(2026-09-23 실측)

## 로그인 화면 (2026-10-15, UNITY-257)

`Login.unity` 를 사용자 기준 그림(가죽 파우치)대로 다시 꾸몄다 — 통합이 에디터로, 씬 PR #500 사용자 머지 `6b2df42`(한지호에게 알림 완료). **`AuthManager` 코드와 그 직렬화 참조는 그대로다** — 기존 오브젝트는 지우지 않고 옮기고 꾸몄다. 상세 `Reviews/2026-10-14_Integration_LoginReference.md` 2장, 달라진 것 `Specs/Login_Reference.md` 8장

- **캔버스 하나**(`Canvas`), Canvas Scaler `Scale With Screen Size` 1920×1080·Match 0.5(L7). 패널 셋(`Login Panel`·`Register Panel`·`Find Account Panel_ID`)은 2.87배 키워 둔 것을 **1배·화면 늘림 앵커**로 되돌리고 배경 `Image` 는 투명·Raycast 끔. 부품은 모두 **가운데 앵커**, 소리 버튼(`Canvas/VolumeControl`)만 오른쪽 위. 배경 `Background`(`AspectRatioFitter` Envelope)·`Background_Dim`(검정 0.62)은 캔버스 바로 아래
- 로그인: `Login Panel/LoginCard` 아래 파우치·판·입력칸·`loginButton`(금색 판 `로그인`)·`Btn_Guest`(`GuestLogin`, Jeong)·`Btn_RevealPassword`(`PasswordRevealToggle`, Jeong). 링크 `Btn_GoToRegister`·`Btn_Find Account` 는 `Login Panel` 바로 아래(파우치 밑, 밑줄). `Status_Text` 는 캔버스 바로 아래 — 글자 색은 그대로 `AuthManager` 가 정한다
- **비밀번호 칸 셋은 Content Type `Password`** — `Login Panel/LoginCard/Input_Password`·`Register Panel/Input_Password`·`Find Account Panel_ID/reset_Password_SubPanel/Input_newPass`(전에는 13칸 모두 Standard 였다)
- 회원가입·계정 찾기 패널: 같은 파우치 그림(9-slice)에 칸마다 판. **칸 이름은 안내 문구(placeholder)로** 보이고, 옛 라벨 TMP 셋(`Register Panel/Text (TMP)`·`find_Id_SubPanel/inputBox_name`·`reset_Password_SubPanel/InputBox_name`)은 **꺼 뒀다**(지우지 않음 — L5 의 라벨). 계정 찾기 패널 제목은 `아이디 찾기` → `계정 찾기`
- 알아 둘 것(통합 발견, 고치지 않음): `AuthManager` 는 Enter 키로 로그인하지 않는다(버튼만). 상태 문구 빨강 #FF0000 은 어두운 배경에서 대비가 낮다 — 둘 다 `AuthManager` 코드 몫이라 원하면 후속
