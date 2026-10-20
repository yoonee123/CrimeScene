# 통합 보고: 관통 QA 수정 (1단계 씬·프리팹 값 / 2단계 UNITY-269·270·271)

- 지시: `Docs/Integration/Integration_2026-10-20_QAFix.md`(#573)
- 세션: `[통합] 관통 QA 수정 1단계 값`, 2026-10-20, 메인 트리 + 에디터(UnityMCP `CrimeScene@8d79f934`)
- 결과: **1단계 끝** — F1·F2·F4·F5·F6·F8·F15 를 PR #574 로 머지(사용자 직접). 3층에서 폴리스 라인·심문실 문 OK. 가구 소리는 "문 소리와 같아 어색"해서 새 소리가 필요하다(브레인에 넘김, 5장). **2단계도 끝**(아래 "2단계" — UNITY-269·270·271·272·273 INTEGRATED, 연결 PR #591, EC2 배포 `0a47945`. 가구 소리는 UNITY-272 `Sfx_Furniture_Short` 로 해결)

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

---

# 2단계 — UNITY-269·270·271·272·273 머지·연결 (2026-10-20)

- 시작: 브레인 "2단계 시작"(지시서 3장, #589 까지). 다섯 작업 VERIFIED, 원격 head = 브레인이 알린 검증 해시(직접 확인)
- 결과: **다섯 작업 INTEGRATED**. 연결 PR #591 사용자 머지, EC2 배포 `724b0c5 → 0a47945`(사용자 승인) 실측 통과

## 7. 미리보기 (머지 전, 홈 규약 4장 B — 브레인 요청)

- 판: `origin/main` + #578(`cf840a7`) + #579(`0645bcf`, 재작업 전) 로컬 병합(`preview/qa-field`, 푸시 없음). 임시 연결은 Play 중에만(저장 없음), 방 시간만 미리보기에서 30초
- 사용자 OK: 진입 안내 즉시·조작 멈춤(새 2번째 줄 문구 포함), 방 Tab → 그 방 탭, 시간 끝 페이드 → 문 앞(닫힘)·재진입 불가, 일찍 나가기, 오프닝 F9(발표 모드 클라이언트 플래그만 — 사용자 승인) → 현장·커서, R 키 두 경우, 돌려보낸 뒤 다른 아이템 선택("중복 선택" 안 뜸 — 사용자 "문제 있나?" → 의도한 결과라고 답함)
- 피드백(브레인에 한 번에): ① 감정 보고서 아이콘은 뜨지만 "UI가 처참하네" → 초안 A·B → "가운데 정렬·크게" → C·D → **D 확정**(기준 그림 공유 노트 `forensics_report_draftD_2026-10-20.png`) ② **엔딩 영상 파일 안 깜빡임** — 성공·실패 영상 모두 3.4~4.0초 밝아졌다가 4.08초 검게 끊기고(캡처 밝기 0.465 → 0.078) 6.0초에 한 번 더 어두워짐 → 사용자 "3.8초 → 6.2초 건너뛰기"(코드 재작업 `skipFrom/To` — 브레인 판단) ③ "대기실 메이크업 상자 하이라이팅 꺼"(1단계 F15 누락)

## 8. 머지한 PR (2단계)

| PR | 작업 | 검증 head | 머지 커밋 | 머지 |
|---|---|---|---|---|
| #570 | UNITY-269 착석 소리 | `de388c8` | `506258c` | Claude(사용자 채팅 승인 "#570, #581 둘 다 머지 승인") |
| #581 | UNITY-272 가구 소리 | `c7482ed` | `ba4515f` | Claude(같은 승인) |
| #579 | UNITY-270 엔딩·지목·R·선택·F9·정렬 | `b2fdd8f` | `73145bd` | 사용자(내 머지는 G-merge 가 막음 — `Assets/Jiho/Scripts/ItemSlot.cs`) |
| #578 | UNITY-271 페이드·진입 안내·Tab·아이콘 | `cf840a7` | `f87a36b` | 사용자(`Assets/Sleepyeon`) |
| #561 | UNITY-273 한지호 서버 DB 연동 | `a9aaef0` | `0a47945` | 사용자(#579 뒤) |
| #591 | 연결(이 통합) | `ca82b4f` | `3d462b9` | 사용자(`Assets/Main`·`Assets/Yeonju`) |

- 머지 전 S2 다섯 보관: 브레인 회신 "다섯 모두 보관"(#570 의 S2 는 그 전에 이미 보관 — `list_sessions` 확인으로 회신을 대신해 먼저 머지)
- 머지 전 합친 트리(origin/main + 다섯) 로컬 확인: 에디터 컴파일 에러 0, `Server` `npm test` 131/131
- 사용자가 "머지 로딩이 너무 오래걸리니까 직접해" → #579 를 시도했으나 훅 차단(우회 안 함, 브레인 보고): `차단(G-merge): PR 579 은 Claude 가 머지하지 않는 경로를 바꾼다: Assets/Jiho/Scripts/ItemSlot.cs` → 사용자에게 터미널 명령 안내, 사용자가 머지

## 9. 연결한 칸 (#591, 커밋 `900ff03` 연결 + `ca82b4f` 사용자 확정값)

| 작업 | 어디 | 값 |
|---|---|---|
| 269 | `Main_Scene` `GameManager/InterrogationManager.playerSitClip`, 용의자 다섯 `SuspectEntrance.sitClip`·`standClip` | 비움 → `Sfx_Sit_Soft` (11칸) |
| 272 | `Field.prefab` 캐리어 둘·선반 상자 `openClip`·`closeClip`, 대기실 수납함·상자 둘 `openClip` | `Sfx_Door_Short` → `Sfx_Furniture_Short` (9칸) |
| 272 | `Room_room_stay.prefab` `MakeupChest` `openClip`·`closeClip` | `Sfx_Door_Short` → `Sfx_Furniture_Short` |
| F15 덧 | `Room_room_stay.prefab` `MakeupChest.highlight` | 켬 → **끔**(다른 현장 가구는 모두 꺼져 있었다 — 켜진 것은 이것 하나) |
| 270 F9 | `Main_Scene` `Ending/EndingCanvas` 맨 뒤 | 새 `Backdrop`(검은 전체 화면 Image, 레이캐스트 끔) |
| 270 F9 | `EndingPlayer.startTimeSuccess`·`startTimeFail` | 0 그대로(첫 프레임 뒤 화면 켜기로 시작 깜빡임 없음 — 2층 확인) |
| 270 F9 | `EndingPlayer.skipFrom/To Success·Fail` | 0 → 3.8·6.2(지시서, 커밋 `900ff03`) → **3.45·6.35**(사용자 확정, 커밋 `ca82b4f`) |
| 270 F14 | `InterragationRoom/InterrogationTopUI/RecordButton/Label` | "기록" → "기록 [R]"(폭 66 / 100) |
| 271 F12 | `Field.prefab` `FieldUI` 의 `FieldRoomTimer.entryGuide` | 비움 → `FieldEntryGuide`(켜져 있음 확인 — S3 참고 2) |
| 271 F12 | `FieldEntryGuide.messages[1]` | "방에 들어가면 문이 닫히고, 2분이 지나야 열린다." → "방에 들어가면 문이 닫힌다. 2분이 지나면 문 앞 복도로 나오고, 그 방에는 다시 못 들어간다."(S2 제안, 미리보기 사용자 OK) |
| 271 F12 | `FieldEntryGuide.messages[4]` | "…복도 서쪽 끝 문으로…" → "…복도 동쪽 끝 문으로…"(브레인 판단) |
| 271 F7 | `RoundUI/BreakPanel/ForensicsReportPanel/Box` | 회색 상자 1200×820 → 확정안 D(아래 그림). 새 `Fill`·`Label`·`CloseX`(→ `Close`)·`IconFrame/IconFill/Icon`·`TextColumn`, 기존 제목·구분선·스크롤·닫기 버튼은 옮겨 스타일만 바꿈(참조 그대로). `iconImage` ← `Icon` |

- 270·271 S2 보고서 `## 인스펙터 연결` 과 다른 점 없음. `NotebookToggle.roomInventoryManager` 는 비워 둠(씬에 `RoomInventoryManager` 하나 — 코드가 찾는다)
- 현장에서 R → "심문실에서만" 안내는 그대로(브레인 판단, S3 참고 1)
- 씬 커밋에서 걸러 낸 잡음: URP `UniversalAdditionalLightData` 4 hunk, 스크롤바 `m_Size`·`m_Value` 2 hunk. 걸러 낸 씬의 끊긴 fileID 0

![감정 보고서 — 왼쪽 기준 그림 D(미리보기 초안), 가운데 씬 결과(쉬는 시간 화면 위), 오른쪽 심문실 안내판 카드](images/2026-10-20_QAFix_ForensicsReport_compare.jpg)

## 10. 2층 확인 (2단계)

| # | 확인 | 결과 |
|---|---|---|
| F7 | Play 에서 쉬는 시간 화면 + `Show("victim_sp")`·`Show("glass_chop")` | 기준 그림 D 와 같은 배치·색·글꼴, 이미지 표시. 짧은 설명도 가운데 정렬 |
| F9·F10 | `RequestEnding(true)`·`RequestEnding(false)` 재생 시각 기록 | 화면은 첫 프레임(0.20초)에 켜짐. 건너뛰기 성공 3.80 → 6.20 / 실패 3.80 → 6.32(값 바꾸기 전), 확정값으로 성공 3.48 → 6.32. 영상 끝 → `Login` 씬, 콘솔 에러 0 |
| F12 | `GoField()` 뒤 `hasTriggered`·`timeScale` | 3.1초(페이드 끝)에 안내, 그동안 `timeScale` 0, 11.4초에 끝 |
| 269·272 | 씬·프리팹 값 | 11칸·11칸 채워짐, 씬 인스턴스에서도 같은 값(덮어쓰기 없음) |
| — | 콘솔 | 에러 0. Unity 경고 "First video frame not zero: 2 (0.08s)"(영상 파일 성질) |

- F11(지목 뒤 바로 영상)은 실제 지목이 실서버에 기록을 남겨 `RequestEnding` 직접 호출로 대신했다(코드 경로는 S3 확인). F13·F3·F14·F16·F19 는 미리보기에서 사용자와 함께 확인한 그대로(같은 코드)

## 11. 3층 — 사용자 답 · 확정값

| 항목 | 사용자 | 처리 |
|---|---|---|
| 엔딩 건너뛰기 구간 | 성공 영상을 보며 "6.35초로 건너뛰면 딱 좋을거같은데" → 3.7 → (한 번 더) → 3.6 → (다시) → 3.5 → 3.45 → 3.4 → "**3.45초로 확정해**" | 두 영상 모두 3.45 → 6.35. 실패 영상은 같은 구조라 같은 값(브레인 확인 "skipFromFail·skipToFail 도 넣는다") |
| 감정 보고서 모양 | 미리보기에서 D 확정, 씬 결과 그림 보냄 — 이의 없음 | 그대로 |
| 페이드 이동 느낌 | 미리보기에서 OK — 다시 부탁하지 않음(홈 규약 4장 E) | — |

**사용자 확정값** (검증된 커밋 `900ff03` 뒤에 더한 값 커밋 `ca82b4f`)

| 파일 | 칸 | 전 | 후 |
|---|---|---|---|
| `Assets/Main/Main_Scene.unity` | `EndingPlayer.skipFromSuccess` / `skipFromFail` | 3.8 / 3.8 | 3.45 / 3.45 |
| `Assets/Main/Main_Scene.unity` | `EndingPlayer.skipToSuccess` / `skipToFail` | 6.2 / 6.2 | 6.35 / 6.35 |

## 12. EC2 배포 (#579 + #561, 사용자 승인 "EC2 배포 승인. 지금 다른 사람은 실서버 안 써")

| 단계 | 결과 |
|---|---|
| 배포 전 | 서버 `724b0c5`, 디스크 53%, `JWT_SECRET` 줄 1·`DEMO_MODE` 줄 0(값 미출력), pm2 `crime-server` online |
| 백업 | `~/backup-2026-10-20-qafix/`(`.env` 동일 확인, `data/` 상태 파일 md5 일치) |
| 활성 세션 | `locked_suspect_id = None`(진행 중 심문 없음) |
| 받기 | `git pull --ff-only` → `0a47945`, `npm ci`, `npm test` **131/131**, 디스크 55% |
| 재시작 | `pm2 restart crime-server` — `.env` 7개, 라운드당 질문 8, `[demo]` 없음, 구동 완료 |
| API | `test-db`·`suspects`·`inventory`·`round` 200. `/api/inventory` 25행 **`item_id` 오름차순** |
| #561 실측 | `loan_contract` 획득 → 실장에게 제출: `evidenceValid: true`, `evidenceDelta: 10` / 실장 초기화 → 미녀에게 `victim_sp`(무관): `evidenceValid: false`(델타 −4). pm2 로그 `[getEvidenceTier Error]` 0 |
| 로그인 | 사용자가 Login 씬에서 로그인 — `[LOG_6586]` 기존 세션 `save_id: 1` → **로그인 처리 성공**(157 ms), 500 없음 |
| 되돌리기 | 용의자 다섯 `reset-tension` + `inventory/reset` → 1라운드·질문 40·잠금 없음·획득 0·지목 없음 |

- 로그에 Gemini 429·503 재시도(실측 때 구글 쪽 혼잡 — 재시도 뒤 정상)와 `body-parser` JSON 오류 한 건(`0x%5B%5D=DTAB` — 우리 요청 형태가 아닌 외부 요청)이 있었다. 서버는 계속 정상

## 13. 정리 결과

- 원격 삭제: `feat/sit-sfx-soft`·`feat/furniture-sfx`·`fix/qa-flow-ending`·`fix/qa-field-notebook-report`·`feat/qa-fix-hookup`(main 아닌 브랜치에서). **`Server-DB-Session`(한지호 브랜치)은 팀원 것이라 남겼다**
- 로컬 삭제: 이번 라운드 칩 브랜치 7개(`claude/dreamy-booth-c80c45`·`elated-mendeleev-a21fd1`·`elegant-shamir-7dbc73`·`hungry-borg-555615`·`infallible-edison-80efdd`·`quirky-swirles-3edf39`·`reverent-antonelli-27c699`), `feat/qa-fix-hookup`, 미리보기 `preview/qa-field`·`preview/qa-stage2`. 옛 라운드의 `claude/cranky-yonath-149377`(#513 시점)은 이번 라운드 것이 아니라 남김
- 워크트리: 브레인 `brain-presentation-1016` 제거(지우기 직전 `git worktree list`·열린 세션 없음·커밋 안 된 파일 0 확인, 폴더도 사라짐). 칩 워크트리 `elated-mendeleev-a21fd1`·`elegant-shamir-7dbc73`·`hungry-borg-555615`·`s2-sit-sfx` 는 지우지 않음(앱 몫)
- 상태: UNITY-269·270·271·272·273 **INTEGRATED**

## 문서 영향 (2단계)

- `202_interrogation.md` — 착석 소리 `Sfx_Sit_Soft`(`Inter_Manager`·`SuspectEntrance`), 가구·메이크업 상자 소리 `Sfx_Furniture_Short`·하이라이트 끔, `ChatManager.ClearSelectedItem` 이 슬롯 선택도 풂, `RoundBreakPanel` R 키·지목 뒤 바로 엔딩, `ForensicsReportPanel` 아이콘·판 D, [기록] 버튼 글자 `기록 [R]`(74·114줄)
- `203_suspect_items.md` — `ItemSlot.ClearSelection()`, M3 해결
- `204_rooms_notebook.md` — Tab 으로 그 방 탭, `HelperDialogueTrigger.TriggerNow`·`FieldRoomTimer.entryGuide`
- `205_audio_sequence.md` — `Sfx_Sit_Soft`·`Sfx_Furniture_Short` 추가, 의자 끄는 소리 미참조 문장 갱신
- `206_server.md` — `/api/inventory` 정렬, 5장 `evidence_relevance` DB 판정·상수 대체·"표를 바꿀 때 상수도", 새 2-8(#561 엔드포인트 여섯), 7장 E·L(배포 기록)
- `Specs/Ending_Video.md` — `startTime*`·`skipFrom/To*`(값 3.45 → 6.35)·`loginSceneName` 필드, 끝 → 로그인 씬, 첫 프레임 뒤 화면, `Backdrop`
- `Specs/Demo_Skip.md` — 오프닝 F9 → 현장
- `Specs/Field_Room_Door.md` — 4-3 시간 끝 페이드 이동 설명, 5장 진입 안내 2·5번째 줄(1단계 때 단 ⚠ 지움)
- `Specs/Sound_Hookup.md` — 착석 두 줄·가구 줄
- `Specs/Sit_Sfx_Soft.md` — 가구 소리 `Sfx_Furniture_Short`, 착석 11칸 채움

## 문서 영향 (1단계)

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
