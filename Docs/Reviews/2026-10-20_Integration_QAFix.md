# 통합 보고: 관통 QA 수정 (1단계 씬·프리팹 값 / 2단계 UNITY-269·270·271)

- 지시: `Docs/Integration/Integration_2026-10-20_QAFix.md`(#573)
- 세션: `[통합] 관통 QA 수정 1단계 값`, 2026-10-20, 메인 트리 + 에디터(UnityMCP `CrimeScene@8d79f934`)
- 결과: **1단계 끝** — F1·F2·F4·F5·F6·F8·F15 를 PR #574 로 머지(사용자 직접). 3층에서 폴리스 라인·심문실 문 OK. 가구 소리는 "문 소리와 같아 어색"해서 새 소리가 필요하다(브레인에 넘김, 5장). **2단계는 브레인의 "2단계 시작" 을 기다린다**(이 보고서에 덧붙인다)

## 1. 머지한 PR (1단계)

| PR | 브랜치 | head | 머지 커밋 | 머지 |
|---|---|---|---|---|
| #574 `[Design] 관통 QA 수정 — 아이템 칸·수첩 탭·가구 소리·폴리스 라인·심문실 문·입력칸·메이크업 상자` | `feat/qa-fix-values` | `6834e98` | `e8ed04e` | 사용자 직접(`Assets/Main`·`Assets/Yeonju` 포함) |

- 범위 `git diff --stat origin/main...HEAD`: `Assets/Jeong/Prefabs/Field.prefab`·`Assets/Main/Main_Scene.unity`·`Assets/Yeonju/Prefabs/Field/Room_room_stay.prefab` 셋. `.cs`·음원·`Server/` 없음
- 씬 커밋에서 걸러 낸 잡음: URP `UniversalAdditionalLightData` 7 hunk, 스크롤바 `m_Size`·`m_Value` 2 hunk. 걸러 낸 씬에 끊긴 fileID 0
- `Room_room_stay.prefab` diff 에는 기존 `FieldInteractable`·`EvidencePickup` 의 새 필드(`closable`·`openClip`·`pickupClip` 등) 직렬화가 함께 들어 있다 — 기본값이라 동작 변화 없음

## 2. 바꾼 값 (전·후)

| # | 어디 | 전 | 후 |
|---|---|---|---|
| F1 | `Main_Scene` `InterUI/InterPanel/Itemch/Scroll View/Viewport/Content` | `ItemSlotPrefab` 23개 | 25개(`(23)`·`(24)` — `(22)` 를 프리팹 연결째 복제, `GridLayoutGroup` 이 배치). `prePlacedSlots` 비움 그대로(자동 수집) |
| F2 | `Main_Scene` `Noteebook_Canvas/Panel/Tabs_` 이름표 | 0 대기실 · 1 짐 보관소 · 3 숙소 · 4 심사 사무실 | 0 **심사 사무실** · 1 **숙소** · 3 **대기실** · 4 **짐 보관소**(2 프레스 룸 그대로). = `roomContentMappings[i].roomId` 의 방 이름(`room_panel`·`room_lodging`·`room_press`·`room_stay`·`room_keep`) |
| F2 | 같은 곳, OnClick | 다섯 방 버튼은 이미 `OnClickTab(mappings[i].roomId)` 였다 — 엇갈린 것은 이름표뿐 | 그대로 |
| F2 | `Tabs_/Suspects` OnClick | `RoomInventoryManager.OnClickTab("room_keep")` | 삭제(용의자 탭 확인). `NotebookManager.SwitchTab(5)` 는 런타임 리스너라 그대로 |
| F4 | `Field.prefab` `FieldInteractable` | `의자 끄는 소리_649068` 9칸: `Room_room_keep/Furniture/Carrier_Big`·`Carrier_Small`·`Props/ShelfN_Box_2` 의 `openClip`·`closeClip`, 대기실 `Rack 1/Single-Transflex (1)`·`Rack 2/carton (3)`·`carton (5)` 의 `openClip` | `Sfx_Door_Short`. 의자 끄는 소리를 참조하는 씬·프리팹 0(guid 검색) |
| F5 | `Field.prefab` `Room_room_keep/Props/PoliceTape_Top`·`TornL`·`TornR` | (200.12, 2.00, 1.84) 0.24배 · (199.75, 1.15, 1.84) · (200.41, 1.25, 1.84) — 문 개구부(폭 1.09) 안 | 문 중심 기준 상인방 위 (0, 2.42) 0.34배(길이 약 1.4 m) · 문설주 바깥 (−0.72, 1.2) · (+0.72, 1.3), 복도 쪽 벽면 z 1.865. 회전 z 4°·282°·82° 그대로 |
| F5 | `Field.prefab` `Room_room_stay`·`Room_room_lodging`·`Room_room_panel`·`Room_room_press` | 테이프 없음 | 방마다 `DoorTape` 아래 같은 셋(원본 `crime_tape_short_01`). 남쪽 두 방은 y 180°, z −1.865 |
| F6 | `Field.prefab` `FieldExitDoorVisual`(문·`심문실` 표지) | 회전 0 — 서쪽 끝 벽(x 182.28) | y 180° — 동쪽 끝 벽(x 217.72) |
| F6 | `Field.prefab` `FieldFlow/FieldExitDoor`(`ZoneDoor` 트리거) | (182.55, 1, 0) | (217.45, 1, 0), y 180°. 시작 자리(184)·진입 안내 트리거(184.5)와 떨어짐. 동쪽 끝 3 m 안에 다른 물체 없음 |
| F8 | `Main_Scene` 채팅 입력칸 `UserInputField/Text Area/Text` 의 TMP `margin` | (13.64, 5.05, 0, 25.60) | (0, 0, 1.99, 12.24) = Placeholder 와 같게 |
| F15 | `Yeonju/Prefabs/Field/Room_room_stay.prefab` | `makeup_bag`(꺼짐, 상자·내용물 통째) ← 3번 책상 `Table1` `책상 밑을 본다` 가 켬 | 새 `MakeupChest`(켜짐, `makeup_bag` 자리): `Visual`(케이블 케이스·상자 모델 인스턴스 루트째 옮김) + 트리거(책상 앞 1.6 × 2 × 1.6) + `FieldInteractable`(`상자 열기`, Rotate, `movingPart` = 뚜껑 `Chest_Cover001` 닫힘 7° → 열림 335°, `revealTargets` = `makeup_bag`, `openClip`·`closeClip` `Sfx_Door_Short`, closable). 걸쇠 `Front` 는 닫힌 뚜껑 앞 가장자리로 고정. `makeup_bag` 에는 내용물 `item`·사진 `photo` 만 남고 `EvidencePickup`(item_id `makeup_bag`) 그대로. 3번 책상 `Table1` 의 `FieldInteractable` 은 끄고 `revealTargets` 비움 |

## 3. 2층 확인 (통합 혼자)

| # | 확인 | 결과 |
|---|---|---|
| F1 | Play → `/api/inventory`(GET 만) | `25개 아이템 데이터 바인딩 완료`(전에는 23). 칸 23 = `victim_sp`, 24 = `yearbook` |
| F2 | 탭 버튼 6개 `onClick.Invoke()` | 이름표대로 페이지가 켜지고 `currentSelectedRoomId` 가 그 방. 로컬 `AcquireItem`(서버 쓰기 없음)으로 휴대폰 → '짐 보관소', 졸업앨범·인슐린 → '숙소', 메이크업 상자 → '대기실', 파파라치 사진 → '심사 사무실' 탭에 보임 |
| F4 | 9칸 실행 값 | `Sfx_Door_Short`. 의자 끄는 소리 참조 0 |
| F5 | 렌더(닫힘·`RoomDoor.Open` 뒤 열림) | 다섯 문 모두 테이프가 벽·상인방에 붙어 있고, 문짝이 열려도 떠 보이지 않음. 남쪽 방도 보임 |
| F6 | 동쪽 끝으로 걸어가기(`CharacterController.Move`) | `ZoneDoor.playerInside`·`promptShown` 참, 안내 `수사 마치고 심문실로 [E]` |
| F8 | 입력 '질문 테스트' | 첫 글자 '질' 의 좌하단이 Placeholder '질' 과 같은 좌표(74.84, 70.51). 화면 캡처도 확인 |
| F15 | 렌더 + `Operate` 호출 | 처음엔 닫힌 상자(걸쇠 보임), 열면 뚜껑 32° 열리고 `makeup_bag` 켜짐·효과음 재생. 3번 책상 '책상 밑을 본다' 안 뜸 |
| — | 콘솔 | 에러 0 |
| — | 테스트 | `Server` `npm test` 123/123. Unity EditMode·PlayMode 테스트는 프로젝트에 없음 |

## 4. 3층 — 사용자 답

통합이 Play 를 현장으로 옮기고 사용자가 걸어 다니며 봤다.

| 항목 | 사용자 | 처리 |
|---|---|---|
| 폴리스 라인(다섯 문) | "OK" | 그대로 |
| 심문실 문 위치(동쪽 끝) | "OK" | 그대로 |
| 가구 소리(F4) | "소리는 드르륵 보다는 나은데, 문 여닫기와 소리가 똑같으니까 어색하긴하다" / "안 겹치는 소리였으면 좋겠는데, 효과음 직접 생성 안되면 내가 소리 찾아올게" | 새 음원은 즉석 값 조정 밖이라 브레인에 넘김. #574 는 `Sfx_Door_Short` 로 머지 |

## 5. 브레인에 넘긴 것

1. **가구 소리 새 음원** — 캐리어·선반 상자·대기실 상자·수납함(9칸)과 메이크업 상자에 문과 겹치지 않는 소리. 후보: UnityMCP `generate_audio` 로 생성, 또는 사용자가 찾아온 파일. 새 파일이라 작업으로(명세·S2 또는 통합 지시)
   - → 브레인이 **UNITY-272** `Specs/Furniture_Sfx.md`(#575)로 작업화, 2단계에 합류. 연결 때 참고: 9칸의 실제 필드는 `sfx` 가 아니라 **`openClip`·`closeClip`**(캐리어 둘·선반 상자는 둘 다, 대기실 셋은 `openClip` 만)이고, 대기실 **`MakeupChest`**(F15)의 `openClip`·`closeClip` 도 `Sfx_Door_Short` 라 같은 처지다
2. **진입 안내 5번째 줄** — `Field/FieldEntryGuide` 의 `messages[4]` 가 "수사를 마치면 **복도 서쪽 끝 문으로** 심문실에 간다." 다. F6 로 출구가 동쪽 끝이 되어 틀린 안내가 됐다. 같은 배열의 2번째 줄을 2단계(UNITY-271 F12)에서 고치니 함께 "동쪽 끝" 으로 바꿀지 판단 부탁(문구 값, `Field.prefab`)

## 6. 관찰

- F2 는 OnClick 이 아니라 이름표만 엇갈려 있었다(QA 보고서의 "OnClickTab 이 엇갈림" 추정과 다름). 게임 오브젝트 이름(`Waiting room`·`Luggage Storage` 등)은 옛 이름 그대로라 이름표와 다르다 — 바꾸지 않았다(빌드 프리즈)
- F5 작업 중 스크립트 경로 실수로 네 방 테이프가 처음엔 `Main_Scene` 루트에 생겼다. Play 중 발견해 씬에서 지우고 `Field.prefab` 에 다시 넣었다 — 커밋에는 들어가지 않았다(씬 `DoorTape` 0, 프리팹 4)
- F15 첫 시도는 모델 프리팹 인스턴스 자식을 옮기려다 Unity 가 거절(`Setting the parent of a transform which resides in a Prefab instance is not possible`)해 일부만 옮겨진 채 저장됐다 → `git restore` 뒤 인스턴스 루트째 옮기는 방식으로 다시 했다
- 머지 뒤 브랜치 정리: 로컬·원격 `feat/qa-fix-values` 삭제(원격은 docs 브랜치에서). 워크트리 정리는 2단계 뒤 6장대로

## 문서 영향

- `100_game_design.md` — 현장 출구 문 위치 서쪽 끝 → 동쪽 끝(2곳)
- `SUMMARY.md` — 같은 내용
- `Specs/Field_Flow_Timer.md` — 현장 출구 자리·확인 절차 서쪽 → 동쪽
- `202_interrogation.md` — `ZoneDoor` 현장 출구 위치, `FieldInteractable` 씬 소리 값(캐리어·상자·치우기 → `Sfx_Door_Short`)·메이크업 상자 `MakeupChest`·닫을 수 있는 가구 25개
- `Specs/Field_Room_Door.md` — 폴리스 테이프 다시 배치, 진입 안내 5번째 줄이 실제와 맞지 않는다는 ⚠(5장 2번)
- `Specs/Forensics_Round2.md` — 아이템 칸 25개 반영
- `201_common.md` — `ItemSlotPrefab` ×23 → ×25
- `203_suspect_items.md` — 씬 `ItemSlot` 개수 25
- `204_rooms_notebook.md` — 탭 i 이름표·`OnClickTab` = `roomContentMappings[i]`, 탭 순서
- `205_audio_sequence.md` — 의자 끄는 소리를 참조하는 씬·프리팹이 없어짐
- `Specs/Sound_Hookup.md` — 캐리어·상자·치우기 소리, 메이크업 상자 소리
- `Specs/Sit_Sfx_Soft.md` — "현장 캐리어·상자의 의자 끄는 소리는 그대로" 가 바뀜
- `Specs/Notebook_Acquired_Filter.md` — 용의자 탭 `OnClickTab("room_keep")` 잔재 지움
