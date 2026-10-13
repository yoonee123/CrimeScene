# 통합 지시: 채연주 대기실 씬 — 깨끗한 새 PR 로 교체 (PR #363 대체)

- 대상 브랜치: **`feat/yeonju-room-stay-clean`** — 이 지시서를 받은 통합 세션이 **`origin/main`** 에서 만든다. 원본은 채연주 브랜치 **`origin/room_stay`**(PR #363, head `a1200e1`)
- 작성: `[브레인]` 세션 `[브레인] 심문실 라운드 이어서`, 2026-10-13
- **사용자 결정(2026-10-13)**: #363 은 그대로 머지하지 않는다. 채연주가 직접 정리하기 어려워 **우리가 쓰는 것만 담은 새 PR 로 교체**하고 #363 은 닫는다. 채연주에게는 사용자가 알린다(바인딩 3-1 절 2번)
- **왜 새 브랜치인가**: `room_stay` 에 삭제 커밋을 더해도 큰 파일이 커밋 기록에 남아 머지하면 저장소로 그대로 들어온다(약 600MB). 새 브랜치에 **필요한 파일만 처음부터** 담아야 용량이 빠진다
- 작업 보드 비대상. Jira 없음(채연주 작업 — 아래 6장 메모를 사용자에게 넘긴다)
- 성격: **파일 선별 + 에디터 확인.** 메인 트리로 `cd` 해서 작업한다. 사용자가 메인 트리에서 에디터를 연다. UnityMCP 가 세션에 안 붙으면 8080/mcp 직접 호출, **인스턴스가 CrimeScene 인지 매번 확인**

## 편집 허용 파일

- `Assets/Yeonju/` 아래 **새로 추가되는 파일만**(원본 `origin/room_stay` 에서 가져온다). 이미 `main` 에 있는 채연주 파일(오디오·스크립트·`Office Room.prefab` 등)은 **건드리지 않는다**
- `Docs/Reviews/2026-10-13_Integration_YeonjuRoomStayClean.md`(보고서 — docs PR)
- 팀원 폴더는 저장소 설정상 편집할 때마다 **사용자에게 묻는다(ask)** — 그대로 승인받아 진행한다. `.unity`·`.meta` 는 텍스트 편집이 막혀 있으니 **`git checkout origin/room_stay -- <경로>` 로 파일째 가져오기만** 한다(내용을 손으로 고치지 않는다)

`Assets/Main/`·다른 팀원 폴더·`Assets/Jeong/`·`Server/`·`Packages/`·`ProjectSettings/` 는 바꾸지 않는다.

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗(MCP 줄 제외) → `git pull --ff-only origin main` → `git fetch origin room_stay` → `git switch -c feat/yeonju-room-stay-clean`
2. 2장대로 가져올 목록 확정 → 3장 가져오기 → 4장 에디터 확인 → 5장 git → 6장 보고

## 2. 가져올 것 (브레인 사전 조사 — 에디터로 최종 확정)

씬 `Assets/Yeonju/Scenes/fieldpractice-room_stay.unity` 의 GUID 를 따라간 결과(텍스트 기준, 2026-10-13) 씬이 쓰는 채연주 에셋은 아래뿐이다. **최종 목록은 에디터에서 `AssetDatabase.GetDependencies(씬경로, true)` 로 다시 뽑아** `Assets/Yeonju/` 안의 것만 취한다(모델이 이름으로 찾는 텍스처·재질도 포함되는지 이것으로 확인).

| 가져온다 (씬이 씀) |
|---|
| `Scenes/fieldpractice-room_stay.unity` (+`.meta`), 폴더 `Scenes.meta` |
| `Assets/Audio_Speaker/Musical.fbx` |
| `Assets/Blush_Case/Solid+Perfume+…kathzerrato_.fbx` |
| `Assets/Cable_Case/Cable_Case/Cable_caseFBX.FBX` |
| `Assets/Dress/3d-model.fbx/3d-model.fbx` |
| `Assets/Dress/zara+dresses.obj` (+`.mtl` — obj 재질 정의) |
| `Assets/Room/FAIR+STAND.fbx` |
| `Assets/Shadow/ROSE+PALETTE.obj` (+`.mtl`) |
| `Assets/Tissue_Box/TissueBox.fbx` |
| `Assets/Tribute/cupcakes.fbx` |
| `Assets/carton/carton.fbx`, `carton/carton.jpg`, `carton/Materials/carton.mat` |
| `makeup-booth/makeup booth.FBX` |
| 위 파일들의 `.meta`, 그리고 그 경로의 **폴더 `.meta`** 전부(GUID 유지) |
| GetDependencies 로 추가로 잡힌 텍스처·재질(있으면) |

| 가져오지 않는다 |
|---|
| `makeup-booth/textures.rar`·`model standa.rar` (압축 파일, 112 MB) |
| `*.max`(드레스 36 MB·carton)·`makeup_tools/*.blend` — 원본 작업 파일, 다른 PC 에서 가져오기 오류 |
| `Assets/makeup_tools/` 전체(텍스처 5장 약 220 MB) — 씬에서 안 씀 |
| `Assets/Dress/3d-dress-model.fbx/` — 중복 |
| `makeup-booth/makeup booth.obj.meta` — 본 파일 없는 메타 |
| `Assets/Yeonju/Scenes.unity`(+`.meta`) — 실수로 저장된 씬 |
| `carton/carton.obj`, GetDependencies 에 안 잡힌 텍스처(Cable_Case 4K·Tissue_Box 맵 등) |

**판단 기준**: GetDependencies 에 잡히면 가져오고, 안 잡히면 가져오지 않는다. 표와 다르게 나오면 그 결과를 따르고 보고서에 차이를 적는다. **가져오는 파일 중 단일 20 MB 이상**(예: `Musical.fbx` 57 MB·`FAIR+STAND.fbx` 53 MB·`makeup booth.FBX` 42 MB·`zara+dresses.obj` 30 MB)은 목록과 크기를 사용자에게 보이고 그대로 넣을지 묻는다(줄이는 작업은 하지 않는다 — 채연주 후속).

## 3. 가져오기

- `git checkout origin/room_stay -- <경로>` 를 파일·폴더 메타 단위로(묶은 명령이 분류기에 막히면 나눠서)
- 가져온 뒤 `git status` 로 목록 확인, 2장 "가져오지 않는다" 가 하나도 없는지 확인

## 4. 에디터 확인

- 에셋 새로고침 뒤 콘솔: 가져오기 오류 0(`.max`·`.blend` 관련 오류가 없어야 한다)
- `fieldpractice-room_stay.unity` 를 열어 **Missing(빠진 메시·재질·프리팹) 0**, 분홍 재질 0. 스크린샷 한 장(`Temp/Shots/YeonjuRoomStay/` — 보고서에는 경로만)
- 씬을 **저장하지 않는다**. `Main_Scene` 열림 상태로 되돌린다

## 5. git

- 커밋 `[Feat] 채연주 대기실 씬 초안 — 쓰는 에셋만 (PR #363 정리본)`, 본문에 원본 브랜치·head·뺀 파일 목록과 이유
- 범위: `git diff --stat origin/main` 이 `Assets/Yeonju/` 신규 파일뿐인지. 총 용량을 PR 본문에 적는다
- PR `--base main`. **팀원 폴더라 사용자가 직접 머지한다**(merge_deny). 채팅에 범위·용량 보고 후 머지를 부탁한다
- PR 이 올라가면 **#363 은 닫는다**: `gh pr close 363 --comment "<정리본 PR 번호> 로 교체 — 쓰는 에셋만 담고 .rar·.max·.blend·미사용 텍스처를 뺐습니다. 이후 작업은 main 에서 새 브랜치로 해 주세요."` (원격 `room_stay` 브랜치는 **지우지 않는다** — 채연주 것)
- 머지 뒤 `git switch main` → `git pull --ff-only origin main`

**차단을 만났을 때**: 분류기가 "명령이 복잡해 워크트리 안에 머무는지 확인할 수 없다" 며 묶은 명령을 막으면 하나씩 나눠 실행은 된다. 그 밖의 차단은 우회하지 말고 멈춰서 정확한 문구를 보고한다.

## 6. 보고서·정리

`Docs/Reviews/2026-10-13_Integration_YeonjuRoomStayClean.md` — 가져온 파일·뺀 파일 표(크기), GetDependencies 결과와 2장 표의 차이, 총 용량(원본 대비), 4장 확인, 새 PR·닫은 PR 번호.

**채연주에게 전할 메모**(보고서 끝에, 사용자가 전달): ① 이후 작업은 `main` 최신에서 새 브랜치로 ② `.rar`·`.max`·`.blend` 는 프로젝트에 넣지 말 것(FBX·텍스처만) ③ 20 MB 넘는 모델·텍스처는 줄이거나 2K 로 ④ 뺀 원본 파일은 채연주 PC 에 그대로 있다.

`## 문서 영향`: `Docs/Teammate_Field_Assets.md`(팀원 에셋 올리는 법)에 ②·③ 규칙이 없으면 한 줄씩.

정리: 이 세션 cwd·`docs-interrogation-room`(브레인)은 지우지 않는다. 그 밖에 이 작업으로 생긴 것 없음.
