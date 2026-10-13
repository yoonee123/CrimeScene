# S3 검증 보고: 수첩 — 아직 안 주운 증거 숨기기 (UNITY-46)

- 작성: `[S3]` 세션, 2026-10-14
- 대상: PR #435 `feat/unity-46-notebook-filter` — **검증 head `f58d8e5ce30feaab72437e9ab523799981da6a37`** (`gh pr view 435 --json headRefOid`)
- 입력: 명세 `Docs/Specs/Notebook_Acquired_Filter.md`(origin/main), S2 보고서 `Docs/Reviews/2026-10-13_S2_NotebookAcquiredFilter.md`(PR 브랜치). 참고 `Docs/204_rooms_notebook.md`, `Docs/206_server.md`, `Assets/Jeong/Scripts/EvidenceState.cs`·`RoundState.cs`·`GameRestart.cs`·`ItemSlotAcquiredFilter.cs`, `Server/index.js`
- 방법: 워크트리에서 PR head 를 detached 로 체크아웃해 배치모드 컴파일, 줄 단위 코드 추적, `Main_Scene.unity` 의 수첩 계층을 YAML 로 펼쳐 부모 사슬 확인(직접 배치된 오브젝트라 프리팹 함정 없음), 실서버 `GET /api/inventory` 1회(읽기 전용)로 응답 모양 확인

## 판정: **통과**

명세 2장의 동작(획득만 보임 · 새로 주우면 다시 받기 · 열린 탭 유지 · 0개 방은 빈칸과 빈 상세 · 빈칸 6칸 · `AcquireItem` 유지 · 그 밖 무변경)이 모두 구현돼 있다. 컴파일 `error CS` 0. 서버는 `is_acquired` 를 JSON 숫자(0/1)로 주므로 `JsonUtility` 의 `int` 필드에 그대로 들어간다. 브레인이 받아들인 S2 판단 6건은 명세 2장을 해치지 않는다. 범위는 `RoomInventoryManager.cs` 와 보고서뿐이고 인코딩·줄바꿈은 원래대로다. 발견은 **정보 6건**뿐이고 고칠 것은 없다.

## 1. 범위·인코딩 (볼 것 4)

| 확인 | 결과 |
|---|---|
| `git diff --stat origin/main...f58d8e5` | `Assets/Sleepyeon/SourceCode/RoomInventoryManager.cs` +95 −4, `Docs/Reviews/2026-10-13_S2_NotebookAcquiredFilter.md` +94. **이 둘뿐** |
| 씬·프리팹·`.meta`·`NotebookManager`·다른 스크립트·`Server/` | 0 |
| 삭제 4줄 | `OnEnable` 의 `StartCoroutine(FetchAllItemsCo())`, `ParseAllItems` 의 `acquiredItemIds.Clear()`·전부 넣던 조건 줄, 첫 탭 조건 줄. S2 보고 1장과 같다 |
| 인코딩 (main → head) | UTF-8, BOM 없음(첫 바이트 `75 73 69`), CRLF 574/574 → 665/665, 홀로 CR 0, 끝 줄바꿈 없음 — **원래와 같다**. `git diff --ignore-cr-at-eol`·`-w` 결과도 +95 −4 그대로(줄바꿈·공백만 바뀐 줄 없음) |
| 3-1 "범위를 넘지 않는다" | 커서 4줄(`:161~162`, `:192~193`), 탭(`OnClickTab`), 요약문 switch(`:448~480`), 아이콘 매핑, 빈칸 6칸(`:515~526`), `AcquireItem`(`:304~311`), 상세·서브 팝업 함수 — **무변경**. 직렬화 필드 추가·삭제 없음(새 필드 3개는 `private`, `ItemData.is_acquired` 는 DTO 라 인스펙터에 안 나온다 — `cachedAllItems` 가 `private`) |
| 최신 main(`4dc9137`)과 병합 | `git merge-tree --write-tree origin/main f58d8e5` 충돌 없음 |
| base(`a0c9777`) 뒤 main 변경 | `Main_Scene.unity`(+813, 녹화 도구·엔딩 구역)와 `Server/index.js`(데모 라우트) 두 건. 수첩 오브젝트·`RoomInventoryManager` 직렬화 값·`reloadSceneOnSuccess`·`/api/inventory` 에는 닿지 않는다(아래 추적의 전제가 main 에서도 같다) |
| 열린 PR 중 이 파일·`Main_Scene` 을 바꾸는 것 | #435 뿐 |

## 2. 배치모드 컴파일 (볼 것 1)

- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, 워크트리에 `Library` 가 없어 전체 임포트부터
- **스크립트 컴파일**: `[641/652] Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)` — 캐시 히트 아닌 실제 컴파일 → `*** Tundra build success (21.05 seconds), 601 items updated` → `Loaded All Assemblies`. **`error CS` 0건, `warning CS` 0건**. `Assets/Sleepyeon` 에 asmdef 가 없어 `RoomInventoryManager.cs` 는 이 `Assembly-CSharp.dll` 에 들어간다
- **주의 — 정상 종료 문구는 없다.** 컴파일 뒤 에셋 임포트 중에 **C 드라이브가 가득 차**(`Failed to write the asset file …`, 여유 약 0.5 GB) Unity 가 `Exiting batchmode successfully now!` 없이 끝났다. 컴파일 오류는 임포트 전에 `Tundra build failed` 로 드러나므로 판정에는 영향이 없다. 같은 이유로 저장소 밖 스크래치 프로젝트에서 돌리려던 리플렉션 시뮬레이션은 임포트 중 중단돼 결과가 없다 — 아래 3~5장은 줄 단위 추적과 씬·서버 확인으로 판정했다
- 임포트 뒤 `git status` 깨끗(되돌릴 파일 없음)

## 3. `is_acquired` 해석 (볼 것 2)

| 확인 | 근거 | 결과 |
|---|---|---|
| 서버가 숫자로 주는가 | `Server/index.js:758`(main 기준, PR base `a0c9777` 에서는 `:630`) `is_acquired: acquired.has(…) ? 1 : 0`, `Docs/206_server.md:124` "`is_acquired`(0/1)", 서버 테스트 `api.test.js:582`·`:593`(`assert.equal(…, 1)`) | JS 숫자 → JSON 정수 |
| 실서버 응답 | 2026-10-14 `GET http://15.165.65.99:3000/api/inventory` 1회 | `{success, total_items: 25, acquired_count: 0, inventory}` — 25행 모두 `is_acquired` 가 **정수**(지금은 전부 0). 불리언·문자열 없음 |
| `JsonUtility` 가 `int` 에 채우는가 | 같은 엔드포인트·같은 필드를 `EvidenceState`(`EvidenceState.cs:18` `public int is_acquired;`, `:354` `if (item.is_acquired == 1)`)가 이미 같은 방식으로 읽어 운영 중(UNITY-42, 아이템 창 필터가 그 결과로 동작) | 같은 DTO 모양이라 채워진다 |
| `== 1` 만 획득 | `RoomInventoryManager.cs:271` | 맞다 |
| `cachedAllItems` 는 전체 | `:264` `cachedAllItems = parsedList`(응답 전체, 25행) | 맞다 — 설명·아이콘 조회와 2라운드 `desc_after` 가 여기서 나온다(`:392`, `:442`) |
| 서버가 획득으로 안 주는 id | `:277` `RemoveAll(id => !serverAcquiredIds.Contains(id))` | 빠진다(다시 하기·초기화 뒤 남지 않음) |
| 비정상 응답 | `ParseItemsFromJson` 이 `null`(빈 `inventory`·JSON 아님) → `:261` 조건에서 건너뜀 | 이전 목록 유지, 로그만 |

## 4. 수명·동시성 (볼 것 3)

### 4-1. 씬에서의 위치 (전제)

`Main_Scene` 의 `RoomInventoryManager` 는 씬 최상위 `Noteebook_Canvas`(켜짐)에 있다. 이 오브젝트를 참조하는 다른 컴포넌트는 없다(`GameFlowManager` roots 포함 — `fileID: 1042314689` 를 가리키는 것은 자기 컴포넌트의 `m_GameObject` 뿐). 수첩 여닫기는 그 아래 `Panel` 만 켜고 끈다(`NotebookManager.notebookPanel`, `NotebookToggle`). 따라서 **`OnEnable` 은 씬 시작 때 한 번, `OnDisable` 은 씬을 내릴 때 한 번**이고, 구독은 씬 내내 유지되며 수첩이 닫힌 채로도 다시 받는다.

### 4-2. 구독

| 상황 | 위치 | 결과 |
|---|---|---|
| `OnEnable` 때 `EvidenceState.Instance` 있음 | `:159` → `:197~208` | 구독 1개 |
| `OnEnable` 때 없음(늦게 깨어남) | `:200` 에서 그냥 돌아옴 → `Update` `:185~188` 이 매 프레임 재시도 | 첫 `Update` 에서 구독. `EvidenceState.Start` 의 첫 `Refresh` 응답보다 먼저다(응답은 네트워크 왕복 뒤) |
| 중복 구독 | `:200` `state == subscribedState` 면 돌아옴 | 매 프레임 불려도 1개 |
| 인스턴스가 바뀜 | `:202~205` 옛것 해제 후 새것 구독. 옛것이 파괴되면 Unity `==` 가 `null` 로 보아 `Update` 가 새것을 잡는다 | 1개 |
| 끄기 | `OnDisable` `:167~171` | 해제, `subscribedState = null` |
| 다시 켜기 | `OnEnable` | 다시 1개 |
| 테스트 씬(`Sleep_yeon_Scene`) | `EvidenceState`·`GameRestart` 없음(스크립트 guid 0건) | 매 프레임 `Instance == null` 확인만, 예외 없음. S2 판단 7 과 같다 |

`ItemSlotAcquiredFilter` 와 같은 모양(`Subscribe` 의 같은-인스턴스 검사, `OnDisable` 해제)이다. 지연 구독 자리만 다르다(그쪽은 요청 끝, 이쪽은 `Update`) — 명세 2-3 이 `Update` 를 지정했다.

### 4-3. 겹친 요청 (명세 2-3 하위)

- 진행 중이면 `fetchQueued = true` 만(`:221~225`), 끝나면 `fetchRoutine = null` 뒤 대기분을 한 번 더(`:246~252`). 여러 번 와도 한 번이다
- **"진행 중" 이 영영 남는 경로가 없다**: `FetchAllItemsCo` 는 첫 문장에서 반드시 `yield` 하므로(`:233`) `StartCoroutine` 이 끝난 코루틴을 돌려주는 일이 없고(`:226` 대입이 꼬리의 `null` 을 덮어쓰지 않는다), 실패 경로(`:235~238`)도 꼬리를 지난다. 끄면 `OnDisable` 이 `StopCoroutine` 과 `null` 을 함께 한다(`:174~179`) — 컴포넌트만 꺼질 때도 다시 켜면 새로 받는다(S2 판단 4)
- `RequestFetch` 의 `activeInHierarchy` 검사(`:219`)는 꺼진 오브젝트에서 `StartCoroutine` 예외를 막는다. 꺼져 있으면 구독도 풀려 있으므로 놓치는 신호는 `OnEnable` 의 새 요청이 메운다

### 4-4. `OnChanged` 가 오는 때 (명세 2-3 "다시 받으면 2라운드 `desc_after` 도")

| 때 | 경로 | 결과 |
|---|---|---|
| 현장에서 주움 | `EvidenceState.AcquireRoutine` `:296~304` — 새것이면 브리지(`AcquireItem`, 즉시 반영) → `RaiseChanged` | 다시 받기. 결과는 같은 목록(명세 2-6) |
| 쉬는 시간 감정 | `RoundState.cs:406~415` `RefreshEvidence` → `EvidenceState.Refresh` → `OnChanged` | 다시 받기 → `cachedAllItems` 의 `desc_after` 가 2라운드 값(서버 `index.js:757`, main 기준) → `RefreshAllRooms` 가 열린 탭 상세까지 다시 그림 |
| 다시 하기 | `Main_Scene` 의 `GameRestart.reloadSceneOnSuccess: 1`(`Main_Scene.unity:1325`) → **씬을 다시 부른다**. 새 `RoomInventoryManager` 의 `OnEnable` 첫 요청이 `is_acquired` 0 을 받아 빈칸 | 비워진다(발견 I1 — S2 보고서 표의 경로 기술만 다르다) |
| 아이템 창 열기 | `ItemSlotAcquiredFilter.cs:76` `EvidenceState.Instance?.Refresh()` | 다시 받기(같은 서버 상태) |

### 4-5. 열린 탭 유지·빈 방 (명세 2-3·2-4·2-5)

- **첫 탭은 처음 받을 때만**: `:288` `isFirstLoad = string.IsNullOrEmpty(currentSelectedRoomId)`. `currentSelectedRoomId` 는 `OnClickTab` 만 쓰고(`:322`), 그 뒤로는 비지 않는다. 씬을 다시 부르면 새 인스턴스라 다시 첫 탭이다(기존 시작 동작과 같다)
- **다시 받은 뒤는 `RefreshAllRooms()`**(`:290`) — 방 페이지의 켜짐/꺼짐(`roomPageObject.SetActive`)을 건드리지 않으므로 열린 탭이 그대로이고, `OnClickTab` 을 안 거치므로 탭 효과음이 나지 않는다
- **다시 그리기가 다른 탭을 덮지 않는다**: `PopulateRoomContent` → `ShowDetailForMapping` 이 방마다 상세 패널을 `SetAsLastSibling` 하는데, `Main_Scene` 에서 상세 패널은 **방 페이지 안에 따로** 있다(예: `Item Details (2) < Accommodation_Page < Panel`, 다섯 방 모두 같은 모양 — `room_panel` 은 상세 패널 오브젝트 미연결로 텍스트·아이콘만 직접 연결). 형제 순서는 페이지 안에서만 바뀐다. 서브 팝업(`… _View Details`)은 페이지 밖 `Panel` 직속이라 영향이 없다
- **0개 방**: 빈칸 6칸(`:515~526`, 무변경) + `:543~547` `ShowDetailForMapping(mapping, "", "", null)` → 이름·설명 빈 문자열, `detailIconImage` 꺼짐(`:587~590`). 이전 방·이전 상태의 상세가 남지 않는다
- **첫 아이템 자동 상세**: `:529~542` 가 `acquiredRoomItems[0]` — 주운 것 중 첫째(S2 판단 1 의 순서)
- **빈칸 6칸**: 주운 것이 있든 없든 합계 6칸 유지. DB 에서 한 방의 증거는 최대 6개(`room_keep`·`room_lodging` 6개, 실서버 응답 기준)라 넘치는 방이 없다

## 5. S2 판단 6건 × 명세 2장

| S2 판단 | 명세 2장에 닿는 곳 | 해치는가 |
|---|---|---|
| 1. 주운 순서 유지(`:277~284`) | 2-2(획득만), 2-4(첫 아이템 = 주운 것 중 첫째) | 아니다 — 집합은 서버의 `is_acquired == 1` 과 정확히 같고 순서만 지킨다. 씬 처음엔 서버 순서 |
| 2. `RefreshAllRooms()` 로 그리기, 효과음 없음 | 2-3(열린 탭 유지) | 아니다 — 오히려 이것이 "첫 탭으로 튀지 않게" 를 만족시킨다(4-5) |
| 3. 0개 방 상세 비우기는 기존 `ShowDetailForMapping` 재사용 | 2-4(상세 패널 비움) | 아니다 — 이름·설명·아이콘이 비워진다. 패널 오브젝트를 끄지 않는 것은 `OnClickTab` 이 늘 켜는 기존 규칙과 같다 |
| 4. 시작 조건 `activeInHierarchy`, `OnDisable` 에서 멈춤 | 2-3(구독 `OnEnable`/`OnDisable`, 겹침 방지) | 아니다(4-3) |
| 5. 감정·다시 하기 경로 | 2-3(2라운드 `desc_after` 반영) | 아니다(4-4). 다시 하기 기술만 정정(I1) |
| 6. 시작 때 요청 2번 | 2-3 하위(끝난 뒤 한 번 더) | 아니다 — 마지막 상태가 남는다. 23~25행 응답 두 번 |

## 6. 발견

| # | 심각도 | 파일:줄 | 내용 | 재현·근거 |
|---|---|---|---|---|
| I1 | 정보 | S2 보고서 2장 표 "다시 하기" 행 | `GameRestart.cs:229` 의 `EvidenceState.Refresh` 는 `reloadSceneOnSuccess == false` 일 때만 도는 갈래다. `Main_Scene` 은 `reloadSceneOnSuccess: 1` 이라 실제로는 씬 재시작 → 새 인스턴스의 첫 요청으로 비워진다. **결과(다시 빈칸)는 같다** | `GameRestart.cs:24`·`:225~231`, `Main_Scene.unity:1325` |
| I2 | 정보 | `RoomInventoryManager.cs:231` | 요청에 시간 제한(`request.timeout`)이 없다(기존 그대로). 이번에 겹침 방지가 들어와 서버가 응답을 붙잡으면 그 요청이 OS 수준에서 끝날 때까지 다음 다시 받기가 밀린다. 예전엔 `OnEnable` 마다 독립 요청이었다. 명세 범위 밖이라 결함으로 올리지 않는다 — 필요하면 발표 뒤 김서연에게 `timeout` 한 줄 제안(같은 엔드포인트를 받는 `ItemSlotAcquiredFilter.cs:108` 은 10초) | 코드 추적 |
| I3 | 정보 | `:277`, `:246~252` | 줍기 직전에 시작된 요청이 줍기 뒤에 **옛 상태**로 돌아오면, 브리지가 넣은 id 를 `:277` 이 잠깐 뺐다가 대기 중이던 다음 요청이 되살린다. 최종 상태는 맞다(명세 3-1 "마지막 상태가 남게"). 줍는 동안 수첩은 닫혀 있어 보이지 않는다 | `EvidenceState.cs:301`(브리지)→`:303`(`OnChanged`, 진행 중이면 대기) |
| I4 | 정보 | `:174~178` | `StopCoroutine` 으로 멈춘 코루틴은 `using` 의 `Dispose` 가 돌지 않아 `UnityWebRequest` 가 GC 종료자에서 정리된다. `Main_Scene` 에서는 씬을 내릴 때만 일어나고(4-1), `ItemSlotAcquiredFilter.cs:84~88` 과 같은 방식이다 | 코드 추적 |
| I5 | 정보 | `:290` | 서브 팝업(상세 크게 보기)이 열린 채 `OnChanged` 가 오면(예: 쉬는 시간에 수첩을 연 채 감정 결과가 반영) 팝업 글은 이전 값으로 남는다. 상세 패널은 새 값이고, 팝업을 닫았다 열면 새 값이다. `OnClickTab` 을 안 거치는 S2 판단 2 의 의도된 결과다 | 코드 추적 |
| I6 | 정보 | `:288~295` | 씬 시작의 첫 요청이 실패하면 `currentSelectedRoomId` 가 빈 채로 남아, 나중에 처음 성공한 응답(예: 줍기 뒤)에서 `OnClickTab(첫 탭)` 이 돌며 탭 효과음이 한 번 난다. 기존에도 첫 응답 때 효과음이 났다(시작 시점만 다르다) | 코드 추적 |

결함(재작업 대상) 없음.

## 7. S2 보고서 8장 "김서연에게 남길 단락" 사실 대조 (볼 것 5)

| 단락 주장 | 대조 |
|---|---|
| 서버 응답 전체를 "획득" 으로 넣고 있었다(`ParseAllItems`) | 맞다 — main `ParseAllItems` 가 응답 전체를 `acquiredItemIds` 에 넣었다 |
| 씬 시작 때 한 번만 받아 새로 주운 것·2라운드 설명이 반영되지 않았다 | 맞다 — `Noteebook_Canvas` 가 늘 켜져 있어 main 의 `OnEnable` 요청은 씬 시작 1회(4-1) |
| ① `int is_acquired`, `== 1` 만, 이미 있던 건 순서 유지, `cachedAllItems` 전체 | 맞다(3장, `:19`·`:264`·`:271`·`:277~284`) |
| ② `OnChanged`(줍기·다시 하기·감정 뒤) 구독, 다시 받아 모든 방 다시 그림, 열린 탭 그대로·효과음 없음, 처음만 첫 탭, 겹치면 한 번만 더, `OnEnable`/`OnDisable`·`Update` 지연 구독 | 맞다(4장). "다시 하기 뒤" 는 실제로는 씬 재시작 뒤 첫 요청과 `EvidenceState.Start` 의 `Refresh` 가 낸 `OnChanged` 로 받는다 — 단락의 표현으로 틀리지 않는다(I1 은 2장 표의 줄 번호 기술만) |
| ③ 주운 게 없는 방은 빈칸 6칸, 상세 이름·설명 비우고 아이콘 숨김 | 맞다(`:543~547` → `:570~590`) |
| 안 바꾼 것: 커서 4줄, 탭·요약문·아이콘 매핑, 빈칸 6칸, `AcquireItem`, 인스펙터 필드(새 필드 private) | 맞다(1장) |
| 테스트 씬에서 서버에 주운 기록이 없으면 방 탭이 모두 빈칸 | 맞다 — `Sleep_yeon_Scene` 에 `EvidenceState` 없음, 첫 요청의 `is_acquired` 대로 |

S2 보고서 7장 "문서 영향" 의 줄 위치(`204_rooms_notebook.md:27`·1장 표, `Specs/Evidence_Acquisition.md:170~171`, `Specs/Field_Structure.md:240`, `SUMMARY.md:36`, `Planning/남은작업_2026-10-27.md:39`)도 origin/main 기준으로 모두 해당 문장이 있다.

## 8. 통합에 넘길 것

- **코드만이라 씬 연결 없음.** PR #435 head `f58d8e5` 를 그대로 통합한다
- **Play 확인**: 명세 4장 ①~⑥ + S2 보고서 6장 추가 항목(수첩을 닫은 채 줍고 열기, 줍는 순간 탭 효과음이 **안 나는지**, 다른 방 탭을 연 채 닫기→줍기→열기에서 그 탭 유지, 콘솔에 `[아이템 서버 연결 실패]`·`[아이템 JSON 파싱 예외 발생]` 없음). 실서버 상태를 바꾸므로 끝나면 다시 하기로 되돌린다
- 여유가 되면 I5(서브 팝업을 연 채 감정 반영)는 3층 느낌 확인 때 한 번 보면 된다 — 결함 아님
- **디스크**: 2026-10-14 검증 중 C 드라이브가 가득 찼다(여유 약 0.5 GB). 이 세션의 워크트리 `Library`(약 3.6 GB)와 스크래치 시뮬레이션 프로젝트(약 0.2 GB)가 포함된다. 통합 전에 공간을 확보해야 에디터 임포트·Play 가 안정적이다

## 9. 문서 영향

- 없음(검증 보고). 머지 뒤 갱신할 문서는 S2 보고서 7장 그대로이고, `204_rooms_notebook.md` 를 고칠 때 "다시 하기는 씬 재시작으로 비워진다"(I1)를 함께 적으면 된다
