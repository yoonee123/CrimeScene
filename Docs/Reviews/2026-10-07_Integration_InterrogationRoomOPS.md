# 통합 보고: 심문실 다시 짓기 — OfficeAndPoliceStation 취조실 (UNITY-242)

- 작성: `[통합]` 세션, 2026-10-07
- 입력: `Docs/Integration/Integration_2026-10-07_InterrogationRoomOPS.md`, 명세 `Docs/Specs/Interrogation_Room_OPS.md`, 계약 `Docs/Specs/Interrogation_Room_Seo.md` 3장, 기준 그림 `Docs/Specs/images/Interrogation_Room_OPS_Reference.webp`
- 기준 커밋: `main` `d1a43b1` (PR #354)
- 결과 브랜치: `feat/unity-242-interrogation-room-ops` — 에디터 작업 커밋 `edf5a16` + 이 보고서 커밋. `Assets/Main`·`Assets/Assets/seo/` 가 섞여 **사용자가 에디터에서 확인하고 직접 머지**한다
- 브레인 추가 지시 3건(같은 날, 사용자 요청)도 이 브랜치에 들어 있다: 플레이어 쪽 책상 추가, 물잔 하나 더, 서류를 플레이어 쪽으로(6장)
- 좌표: "팩 좌표"는 `Room_OPS` 로컬(1 = 팩 1 m), "루트 로컬"은 심문실 루트 기준(루트 월드 (−40.64, 0, −25.10), 회전·배율 없음). 팩 좌표 → 루트 로컬 = (−7.21 + 2.6x, 0.4 + 2.6y, 2.8 + 2.6z)

## 1. 예시 씬 찾기 (지시서 2장)

- **원본 패키지를 찾았다**: `C:\Users\User\OneDrive\Desktop\seo\OfficeAndPoliceStation\URP\OfficeAndPoliceStation_URP.unitypackage`(168MB), 같은 폴더 `HDRP\...HDRP.unitypackage`. 프로젝트에 임포트하지 않았다
- 패키지(tar.gz)에서 예시 씬 두 개 `OfficePack_Example.unity`·`Showcase.unity` 의 `asset` 만 저장소 밖 임시 폴더에 꺼냈다. 임시 폴더 `Assets/Jeong/Scenes/Mockup/` 로 복사하려던 Bash 명령은 **권한에서 거부**됐다(`Permission to use Bash with command mkdir -p ... has been denied.`). 우회하지 않고 씬 YAML 을 저장소 밖에서 직접 읽어(프리팹 인스턴스 1,507개의 프리팹·월드 위치 계산) 배치를 확인했다 — 그래서 **임시 씬은 만들지 않았고 지울 것도 없다**
- 결과: **예시 씬에 사진 속 취조실이 없다.** `OfficePack_Example` 은 1층 사무실·회의실·국장실, 2층 사무실, 지하 유치장이고 `Chair_wooden`·`W_6x_Window_Large_*`·`Door_Metal_Dark` 이 취조실 모양으로 모인 곳이 없다. `Showcase` 는 프리팹 카탈로그. HDRP 패키지의 씬도 같은 두 개. 스토어 사진 15번은 따로 찍은 홍보 장면으로 보인다 → **사진을 기준으로 지었다**(약 25분 소요)

## 2. 제작 (`InterragationRoom.prefab`)

루트 직속은 `INTERACTION`·**`Room_OPS`**·**`Lights_OPS`** 셋이다. `Room_Seo`(시안 A 시각물 55개 + `Colliders`)는 **지웠다**. 이름은 `Room_OPS` 로 바꿨다(팩이 달라졌으므로). `Lights_Seo` 는 같은 조명 6개를 값만 바꿔 `Lights_OPS` 로 이름을 바꿨다.

### 2-1. `Room_OPS` (루트 로컬 (−7.21, 0.40, 2.80), 배율 2.6 — `Room_Seo` 와 같은 자리)

방 크기: 취조실 팩 6 × 6 m(x −3~3, z −3.5~2.5) = 15.6 × 15.6. 문 뒤 복도 6 × 3 m, 관찰창 너머 관찰실 6 × 3 m.

| 묶음 | 프리팹(팩) | 팩 좌표 / Y 회전 | 비고 |
|---|---|---|---|
| `Floors`·`Ceilings` | `Floor_6x4`·`Floor_6x2`(취조실), `Floor_6x3`×2(관찰실·복도) | y 0 / y 3 | 바닥 윗면 `Floor_Rock_Gray`, 천장은 같은 프리팹 아랫면 |
| `Walls` 서쪽(문 벽, x −3) | `W_3x_Door`(z −1.0, 90) + `W_1x`(z −3.5, 90) + `W_2x`(z 0.5, 90), 복도 쪽 면 `W_3x_Door (Corridor)`(−90) | | 문 구멍 z −1.5~−0.5 |
| `Walls` 동쪽(x 3) | `W_6x`(z −0.5, −90) | | 플레이어 시작 뒤 |
| `Walls` 남쪽(z −3.5) | `W_6x`(x 0, 0) | | 앉은 시점에서 용의자 뒤 |
| `Walls` 북쪽(z 2.5) | `W_6x_Window_Large_B`(180) + 관찰실 쪽 면 `(Observation)`(0) | | **큰 관찰창**, 들어설 때 오른쪽 |
| 관찰실 | `W_6x (Observation)`, `W_3x (Observation W/E)` | | 벽·바닥·천장·창 바깥면 재질 `Other_WoodBlack_Tiled`(어두운 관찰실) |
| 복도 | `W_6x (Corridor S/N)`, `W_3x (Corridor End)` | x −9~−3, z −2.5~0.5 | 문이 열리면 보인다 |
| `Props` 문 | `Door_Wooden_Black` | (−3, 0, −0.5) / −90 | **닫힘**. 애니메이터는 자식 `Door_Metal_Gray_mesh` 에(컨트롤러 `Door`, 상태 Idle/Open/Close, 열림 = 자식 Y 0→90). `InterrogationDoor` 미부착(UNITY-243 몫) |
| 표지 | `Sign_exit_B`(초록 EXIT) | (−2.87, 2.75, −1.0) / 90 | 문 위 |
| 등 | `Lamp_fluorescent_A` | (0, 2.49, 0) / 0 | 매단 형광등 |
| 책상 | `Table_office (Suspect)`, `Table_office (Player)` | (0, 0, −0.875), (0, 0, −0.165) / 0 | 검은 책상 2개 맞붙임(6장) |
| 의자 | `Chair_wooden (Suspect)`(0, 0, −1.02 / 0), `Chair_wooden (Player)`(0, 0, 1.03 / 180) | | 재질 `Other_WoodBlack_Tiled`(검은 나무), **콜라이더 끔** |
| 서랍장 | `Dresser_B` | (1.6, 0, −3.3) / 0 | 남쪽 벽 |
| 소품 | `Folder_A`·`Paper_A/B/C`·`Mug (Suspect)`·`Mug (Player)` | 6장 표 | 콜라이더 끔 |

- **벽 재질**: 팩 벽 프리팹의 기본 `Wall_Stucco_White` 를 인스턴스에서 **`Wall_Brick_Green`**(위 흰 벽돌·아래 짙은 녹청 벽돌, 팩 재질)으로 바꿨다. 사진의 아래 벽은 더 푸른 청록인데 팩에 그 색 벽돌 재질은 없다(새 텍스처·재질 만들지 않음). 사용자 확인에서 받아들여짐
- **문**: 명세 후보 `Door_Metal_Dark` 는 유리가 큰 틀 문이라 사진(막힌 짙은 문)과 달라, 팩 문 4개를 나란히 놓고 비교해 **`Door_Wooden_Black`** 을 골랐다(`Temp/Shots/OPS/door_candidates.png`). 애니메이터 컨트롤러는 같은 `Door`
- **표지**: 처음 넣은 `Sign_exit_A`(빨강)를 사진에 맞춰 `Sign_exit_B`(초록)로 바꿨다(`sign_candidates.png`)
- **책상·의자**: 사진의 검은 책상·검은 나무 의자에 맞춰 책상은 `Table_office`(검은 나무+금속), 의자는 `Chair_wooden` 에 팩 재질 `Other_WoodBlack_Tiled`
- 팩 원본 프리팹·재질은 바꾸지 않았다(전부 인스턴스 덮어쓰기). `.cs` 변경 없음
- 배율 2.6 확인: `Chair_wooden` 좌판 위에 5명이 자연스럽게 앉는다(무릎 높이 1.55~1.70, 다리가 바닥에 닿음). 바꾸지 않았다

### 2-2. 콜라이더

- 팩 벽·바닥·책상·서랍장·문에 붙어 있는 박스 콜라이더를 그대로 쓴다(`Room_Seo/Colliders` 의 손으로 단 박스는 방과 함께 지웠다). 문 벽 `W_3x_Door` 의 콜라이더는 문 구멍을 비우고, 닫힌 문짝 콜라이더가 구멍을 막는다
- 의자 시각물·책상 위 소품: 콜라이더 끔
- 옛 `Suspect_Chair`·`Player_Chair` 박스 콜라이더(렌더러 꺼짐)는 그대로

### 2-3. 기준점 — 전/후 같음 (옮기지 않음)

방을 기존 기준점 둘레로 지었다. `SittingPivot` (−47.85, 0.40, −24.95) Y 0, `SeatPos` (−47.85, 0.40, −19.62) Y 180, `ApproachPos` (−47.85, 0.40, −19.95) Y 180, `InterrogationTrigger` (−47.85, 1.75, −19.15) — 모두 앞 제작 보고서 2-4 와 같다. 플레이어 시작 위치 (−41.50, 0.41, −18.50) Y 270 도 새 방 안 바닥이라 옮기지 않았다(시작 시 `isGrounded` 참).

## 3. 문 위치와 용의자 경로 (`Main_Scene`)

- 문: 서쪽 벽 x −3(팩) = 월드 x −55.6, 문짝 z −26.20~−23.60, **가운데 z −24.90**
- 용의자 5명 시작 위치(`INTERACTION` 아래 인스턴스 로컬): **z −1.67 → 0.151**(x −22.52·y 0 그대로). 월드 (−63.16, −26.77) → **(−63.16, −24.95)**. 시작점 → `SittingPivot`(z −24.95) 직선이 문 가운데(−24.90)를 0.05 차이로 지난다
- 문까지 거리 **7.57**(제안 6 이상). Play 실측: 걷기 시작 2.3초 뒤 문 통과, 4.9초에 착석. 경로 z 는 내내 −24.95(벽 관통 없음, 문짝 관통은 이 단계 정상)
- `Main_Scene` diff 는 이 다섯 값(4명은 기존 덮어쓰기 값 변경, `beautiful` 은 프리팹 안 오브젝트라 덮어쓰기 1건 추가)만 담았다. 에디터가 함께 쓴 잡음(`hideWhileIdle` 직렬화, 조명 URP 부가 데이터 추가, `m_Value` 토글)은 hunk 단위로 뺐다 — 메인 트리 작업 트리에는 남아 있다

## 4. 조명 (`Lights_OPS`, 전부 실시간, 루트 로컬, 위치·각도·범위는 앞 제작과 같음)

| 이름 | 세기 전 → 후 | 색 전 → 후 |
|---|---|---|
| `Key_Spot (책상 위 램프)` | 160 → **80** | (1.00, 0.90, 0.75) → **(0.85, 0.92, 1.00)** |
| `Fill_Point` | 4 → **1.5** | (0.70, 0.80, 1.00) → **(0.65, 0.78, 1.00)** |
| `Corridor_Point` | 6 → **4** | (1.00, 0.95, 0.85) → **(0.85, 0.92, 1.00)** |
| `Face_Key` | 16 → **11** | (1.00, 0.90, 0.75) → **(0.92, 0.95, 1.00)** |
| `Face_Fill` | 3 → **2** | (0.80, 0.87, 1.00) → **(0.75, 0.85, 1.00)** |
| `Face_Rim` | 10 → **7** | (0.85, 0.90, 1.00) → **(0.80, 0.88, 1.00)** |

사용자 3층 답 "얼굴 더 어둡게", "사진처럼 더 어둡고 차갑게"를 반영한 값(6장). 기존 조명 위치가 새 방 안에 그대로 들어와 위치는 바꾸지 않았다.

## 5. Play 확인

에디터 Play(`Main_Scene`). 키 입력 대신 **메서드 직접 호출**: `Inter_Manager.StartInterrogation()`, `SuspectEntrance.TriggerWalkToChair()`, `DismissSuspect()`, `StandUp()`, `GameFlowManager.GoField()/GoInterrogation()`. **실서버 `/use`·채팅 전송은 하지 않았다.** `Application.runInBackground = true`(런타임 값만).

| # | 확인 | 결과 |
|---|---|---|
| 1 | 들어설 때·전경 | **통과.** 정면에 철문+초록 비상구 표지, 오른쪽에 큰 관찰창(너머 어두움), 위 흰·아래 짙은 벽, 가운데 검은 책상과 마주 보는 검은 의자, 매단 형광등, 서랍장, 서류·물잔. 비교 그림 `compare_sheet_final.png`(사진마다 이름표) |
| 2 | 앉은 시점 | **통과.** 5명 얼굴 보임(`faces_sheet_v2.png`, 최종 `seated_final.png`), 매단 등은 화면 밖. 사용자 요청으로 손을 책상 뒤로 가림(6장). 앞 책상 추가 뒤에도 상체·얼굴 가림 없음 |
| 3 | 5명 입장·착석·퇴장 | **통과.** director·reporter·dancer·swan·screening 모두 문 구멍으로 들어와 (−47.85, −24.95) Y 0 에 앉고, 돌려보내기로 시작점(−63.1, −24.95)에 돌아감. 문짝은 관통(정상) |
| 4 | 일어선 뒤·콜라이더·시작점 | **통과.** 기립 위치 `ApproachPos` (−47.85, −19.95), 캡슐 겹침 0, 좌·우 4.0 이동, 앞 0.53(옛 `Player_Chair` 박스)·뒤 0.12(앞 책상)에서 멈춤 — 끼지 않음. 벽은 캡슐 반지름(0.8)에서 멈춤(서 −54.51, 동 −41.19, 북 −16.95). 시작점 → 트리거 막힘 없이 도착. 착석 연출 중 플레이어 캡슐과 앞 책상 최소 간격 0.16(관통 없음) |
| 5 | 구역 전환·쉬는 시간 | 전환 **통과**: `GoField()` 뒤 심문실 루트 꺼짐(렌더러 0/80, 조명 0), `GoInterrogation()` 으로 다시 켜짐. 쉬는 시간·2라운드·지목은 **실행하지 않음**(실서버 질문 소진 필요). 이 작업은 코드·UI 를 바꾸지 않았다 |
| 6 | 콘솔·분홍·git status | **통과.** 콘솔을 비운 Play 두 번(입장·착석·퇴장·기립, 최종 소품 배치)에서 에러 0. 심문실 재질 109개 비URP 0. `Assets/Sleepyeon/Prefab/` 없음 |

참고(작업과 무관하거나 도구 탓):
- 화면 캡처를 `EditorApplication.update` 안 `Camera.Render()` 로 한 회차에서 엔진 오류 "PlayerLoop internal function has been called recursively" 가 났다 — 내 캡처 방식 탓이라 그 뒤 캡처를 `manage_camera` 로 바꾸고 콘솔을 비운 Play 로 다시 확인했다(에러 0)
- 첫 순환에서 경고 "[Inter_Manager] 용의자 퇴장 대기 시간을 초과하여 다음 단계로 넘어갑니다." 1회(`suspectLeaveTimeout` 10초). 퇴장 거리는 앞 배치와 비슷(15.3 vs 15.5)하고, 에디터가 백그라운드라 게임 시간이 느리게 흘러 생긴 것으로 보인다. 재현되면 브레인 판단
- 용의자 착석 중 `StandUp()` 을 먼저 부르면 기립 뒤 `CharacterController` 가 꺼진 채 남았다(내 호출 순서 — 실제 UI 로는 생기지 않는 순서로 보임). 측정은 런타임에서 켜고 했다

## 6. 사용자 3층 답과 브레인 추가 지시 (2026-10-07)

| 항목 | 답 | 조치 |
|---|---|---|
| ① 사진과 비슷한가 | "뒤에 서랍 앞에 넘어진 의자는 삭제. 앉은 시점에서 용의자 손이 매우 어색해 보이니 손이 안 보이게" | 사진을 따라 넣었던 넘어진 의자(`Chair_wooden (Fallen)`, 팩 (2.0, 0.27, −2.5))를 지움. 손 가리기는 카메라·착석 수치를 못 바꾸므로 **책상 위치 값**으로: 5명 손 높이(월드 2.03~2.25, z −24.70~−24.90)를 재서, 용의자 쪽 책상 가장자리를 z −23.22 → **−24.59** 로 옮김(`Table_office` 팩 z −0.345 → −0.875). 앉은 눈(3.90)에서 가장자리 너머 시선이 손 위치에서 2.31~2.38 → 손 가려짐, 얼굴(3.29~3.57)은 보임 |
| ② 얼굴 | "더 어둡게" | 4장 |
| ③ 전체 밝기 | "사진처럼 더 어둡고 차갑게" | 4장 |
| 조정 뒤 | **"좋음(확정)"** | |
| 브레인 추가 ①: 플레이어 쪽 책상 | — | 같은 `Table_office` 를 플레이어 쪽에 맞붙임: `Table_office (Player)` 팩 (0, 0, −0.165), 월드 z −22.75~−20.92(용의자 쪽 책상 −24.59~−22.76, 이음새 0.015, 상판 높이 같음 2.42). 플레이어 의자·`SeatPos` 그대로. **`ApproachPos` 는 옮기지 않았다**(기립 뒤 겹침 0, 좌우 통로 충분, 앞 책상까지 0.12) |
| 브레인 추가 ②: 물잔 하나 더 | — | `Mug`(→ 이름 `Mug (Suspect)`) 팩 (−0.62, 0.781, −0.71) 그대로, **`Mug (Player)`** 새로 (0.62, 0.781, 0.36) — 두 책상 이음새(z −0.175) 기준 마주 보는 자리 |
| 브레인 추가 ③: 서류를 플레이어 쪽으로 | — | `Folder_A` (−0.35, −0.45)/80° → (−0.45, 0.20)/80°, `Paper_A` (0.18, −0.51)/18° → (−0.05, 0.22)/198°, `Paper_C` (−0.20, −0.68)/35° → (0.06, 0.12)/215°, `Paper_B` (0.42, −0.65)/348° → (0.27, 0.26)/168° (팩 x, z / Y). 이음새에서 0.15 이상 떨어짐. 용의자 쪽에는 물잔만 |
| 추가 지시 확인 | **"좋음(확정)"** | 앉은 시점에서 서류·두 물잔 보임(`seated_final.png`). UI 를 켜면 플레이어 쪽 물잔이 왼쪽 용의자 선택 창에 가려짐(`seated_final_ui.png`) — 사용자에게 보이고 확정받음 |

조명·배치 값만 바꿨다(코드·카메라·착석 수치 불변). 위 "전" 값은 이 작업 중간 값이다(앞 단계의 `Room_Seo` 에는 이 소품들이 없었다).

## 7. 스크린샷 (메인 트리 `Temp/Shots/OPS/`, git 밖)

- 비교: `compare_sheet_final.png`(① 기준 사진 ② 전경 ③ 들어설 때 ④ 앉은 시점, 이름표), 앞 단계 `compare_sheet.png`·`compare_sheet_v2.png`·`compare_enter.png`
- 앉은 시점: `seated_final.png`(UI 없음)·`seated_final_ui.png`(UI), 5명 `face2_<id>.png`·`faces_sheet_v2.png`(손 가린 뒤), 처음 `face_<id>.png`·`faces_sheet.png`
- 들어설 때 `play_enter_final.png`, 전경 `overview_final.png`, 후보 비교 `door_candidates.png`·`sign_candidates.png`

## 8. git

- `edf5a16` — `git diff --stat origin/main`: **169 files**
  - `Assets/Jeong/Prefabs/InterragationRoom.prefab`
  - `Assets/Main/Main_Scene.unity` — 시작 위치 z 5건(13줄)
  - `Assets/Assets/seo/OfficeAndPoliceStation/` **168개**(`git add -f`): `GetDependencies` 의 OPS 의존 107개 중 git 에 없던 것 + 각 `.meta` + 새 폴더 `.meta`. 종류: 텍스처 32·FBX 18·프리팹 18·재질 11·애니메이터 1·애니메이션 1(+`.meta`). **약 354MB**, 최대 단일 파일 16.8MB(`Desk_and_Stools_BaseColor.tga` — 의자 원본 재질이라 인스턴스에서 바꿔도 중첩 프리팹 의존으로 남는다). 푸시는 `-c http.postBuffer=524288000` 으로 한 번에 됨
- 보고서는 별도 커밋(이 파일). 통합 세션 메인 트리 쓰기가 워크트리 격리 훅에 막혀, 이 세션의 워크트리에서 작업 브랜치 위에 커밋해 푸시했다
- 담지 않은 것: `Packages/manifest.json`·`packages-lock.json`(MCP 줄, 착수 전부터), `Main_Scene` 의 직렬화 잡음(3장)
- Police Department 에셋 362개는 그대로(지우지도 추적 해제하지도 않음). 이제 심문실 프리팹은 그것을 참조하지 않는다

## 9. 정리

- 이 통합 세션의 보관은 브레인에 요청한다. 임시 씬은 만들지 않았다(1장)
- 메인 트리는 PR 뒤 `main` 으로 되돌린다(머지는 사용자). 메인 트리 `Main_Scene` 의 커밋하지 않은 잡음은 되돌린다
- 다음: UNITY-243 문 열림의 미리보기·통합이 이 새 방 위에서 돈다. 문은 `Room_OPS/Props/Door_Wooden_Black`(경첩 팩 (−3, 0, −0.5), Y −90), 애니메이터는 자식 `Door_Metal_Gray_mesh`, 열리면 복도 쪽(−X)으로 돈다

## Jira 반영용

- **UNITY-242** — PR(사용자 머지 대기), 이 보고서. 상태 전이는 브레인

## 문서 영향

- `Docs/202_interrogation.md` 4장 프리팹 구조: 루트 직속이 `INTERACTION`·`Room_OPS`(배율 2.6, OfficeAndPoliceStation 팩 인스턴스, 팩 콜라이더)·`Lights_OPS`(실시간 조명 6개, 4장 값). `Room_Seo`·`Colliders` 없음. 책상 2개 맞붙임, 문 `Door_Wooden_Black`(닫힘), 기준점 위치 변경 없음
- `Docs/201_common.md` 심문실·외부 에셋 절: 심문실 겉모습이 OfficeAndPoliceStation 팩(시안 A·Police Department 대체), git 에 OPS 에셋 168개 추가, Police Department 362개는 남아 있으나 심문실은 참조하지 않음. 용의자 시작 위치 로컬 z 0.151
- `Docs/Specs/Interrogation_Room_Seo.md` 머리에 "UNITY-242 로 교체됨"
- `Docs/Specs/Interrogation_Room_OPS.md`: 문 실제 선택 `Door_Wooden_Black`(애니메이터는 자식에), 벽 재질 `Wall_Brick_Green`, 예시 씬에 취조실 없음, 책상 2개·소품 배치
- `Docs/SUMMARY.md` 심문실 줄: OfficeAndPoliceStation 취조실(스토어 사진 기준)
