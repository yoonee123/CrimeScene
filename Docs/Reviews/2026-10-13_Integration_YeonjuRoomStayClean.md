# 통합 보고: 채연주 대기실 씬 정리본 (PR #363 대체)

- 작성: `[통합]` 세션, 2026-10-13
- 입력: `Docs/Integration/Integration_2026-10-13_YeonjuRoomStayClean.md` (PR #394)
- 원본: `origin/room_stay` (PR #363, head `a1200e1`)
- 결과: **새 PR #395** (`feat/yeonju-room-stay-clean`, 커밋 `7723293`) — 팀원 폴더라 사용자 직접 머지. **PR #363 닫음**(지시서 5장 문구). 원격 `room_stay` 는 남겨 둠
- 작업 보드 비대상, Jira 없음

## 1. 가져온 파일 (55개, 211.3 MB)

에디터(메인 트리, 인스턴스 `CrimeScene@8d79f934fce3cecd`)에서 `AssetDatabase.GetDependencies("Assets/Yeonju/Scenes/fieldpractice-room_stay.unity", true)` 로 뽑은 `Assets/Yeonju/` 안의 것과, 그 `.meta`·폴더 `.meta` 를 `git checkout origin/room_stay -- <경로>` 로 가져왔다(내용 손편집 없음, GUID 유지).

| 파일 (`Assets/Yeonju/` 기준) | 크기 |
|---|---|
| `Scenes/fieldpractice-room_stay.unity` | 0.3 MB |
| `Assets/Audio_Speaker/Musical.fbx` | **57.0 MB** |
| `Assets/Room/FAIR+STAND.fbx` | **53.0 MB** |
| `makeup-booth/makeup booth.FBX` | **42.1 MB** |
| `Assets/Dress/zara+dresses.obj` (+`.mtl` 1 KB) | **30.3 MB** |
| `Assets/Tribute/cupcakes.fbx` | 6.9 MB |
| `Assets/Tissue_Box/Metal029_2K_NormalGL.jpg` | 5.9 MB |
| `Assets/Tissue_Box/Paper001_2K_NormalGL.jpg` | 4.9 MB |
| `Assets/Tissue_Box/Metal029_2K_Color.jpg` | 3.6 MB |
| `Assets/carton/carton.jpg` | 2.5 MB |
| `Assets/Dress/3d-model.fbx/3d-model.fbx` | 1.5 MB |
| `Assets/Tissue_Box/Paper001_2K_Color.jpg` | 1.4 MB |
| `Assets/Blush_Case/Solid+Perfume+…kathzerrato_.fbx` | 1.2 MB |
| `Assets/Cable_Case/Cable_Case/Cable_caseFBX.FBX` | 0.3 MB |
| `Assets/Shadow/ROSE+PALETTE.obj` (+`.mtl` 2 KB) | 0.2 MB |
| `Assets/Tissue_Box/TissueBox.fbx` | 0.1 MB |
| `Assets/carton/carton.fbx`, `carton/Materials/carton.mat` | 0.03 MB |
| 위 파일의 `.meta` + 폴더 `.meta`(`Scenes`·`Assets`·각 하위 폴더·`makeup-booth`) | — |

20 MB 이상 4개(굵게)는 목록과 크기를 사용자에게 보이고 **"그대로 넣어"** 확인을 받았다.

## 2. 뺀 파일 (원본 대비 −496.2 MB)

| 파일 | 크기 | 이유 |
|---|---|---|
| `makeup-booth/textures.rar`, `model standa.rar` | 74.6 + 37.6 MB | 압축 파일 |
| `Assets/makeup_tools/` 전체 (텍스처 5장, `.fbx`, `.blend`) | 222.3 MB | 씬에서 안 씀. `.blend` 는 원본 작업 파일 |
| `Assets/Dress/zara+dresses+2011.max`, `carton/carton.max` | 35.7 + 0.6 MB | 원본 작업 파일 |
| `Assets/Cable_Case/Cable_Case/Text/` (4K 텍스처 10장) | 118.6 MB | GetDependencies 에 안 잡힘 |
| `Assets/Tissue_Box/` Metal029 Metalness·Roughness, Paper001 Roughness | 5.1 MB | GetDependencies 에 안 잡힘 |
| `Assets/Dress/3d-dress-model.fbx/` | 1.5 MB | 중복 |
| `carton/carton.obj` | 0.004 MB | 씬에서 안 씀 |
| `makeup-booth/makeup booth.obj.meta` | — | 본 파일 없는 메타 |
| `Assets/Yeonju/Scenes.unity` (+`.meta`) | 0.02 MB | 실수로 저장된 씬 |

**총 용량**: 원본 신규 파일 707.5 MB(116개, `.meta` 포함) → **211.3 MB(55개)**.

## 3. GetDependencies 결과와 지시서 2장 표의 차이

| 항목 | 지시서 2장 | 에디터 결과 | 처리 |
|---|---|---|---|
| Tissue_Box 텍스처 | "Tissue_Box 맵 등" 안 가져옴 | **4장을 씀**: `Metal029_2K_Color`·`Metal029_2K_NormalGL`·`Paper001_2K_Color`·`Paper001_2K_NormalGL`. `TissueBox.fbx` 가 재질 검색(이름)으로 찾는다 | 판단 기준대로 **가져옴**. 나머지 3장(Metalness·Roughness)은 안 잡혀 뺌 |
| Cable_Case 4K 텍스처 | 안 가져옴 | 안 잡힘 | 표와 같음 |
| `.mtl` 2개 | 가져옴 | GetDependencies 에는 안 나옴(obj 가져올 때 읽는 원본 정의) | 표대로 **가져옴** — 1~2 KB, 빼면 obj 재질이 달라질 수 있음 |
| 그 밖의 모델·carton 재질·텍스처·씬 | 가져옴 | 모두 잡힘 | 표와 같음 |

판정 방법: 이름으로 찾힐 수 있는 후보 텍스처(Tissue_Box·Cable_Case)도 일단 함께 가져와 가져오기를 한 번 돌린 뒤 GetDependencies 로 판정했다. 안 잡힌 것은 커밋 전에 `git rm` 으로 뺐고, 뺀 뒤 다시 새로고침해 의존성이 그대로인지 확인했다.

## 4. 에디터 확인

- **가져오기 오류 0**: 콘솔 error·warning 0. Editor.log 에 `Assets/Yeonju/` 가져오기 실패 줄 없음(`.max`·`.blend` 는 들어오지 않았다)
- **씬 Missing 0**: `fieldpractice-room_stay.unity` 를 열어 GameObject 18,693개를 순회한 결과, Missing 스크립트·프리팹·참조·메시·재질 모두 0
- **분홍 재질 0**: 셰이더는 URP Lit 18,620·AutodeskInteractive 5·`S_Simple_Asset` 셰이더 그래프 3. 내장(Standard)·오류 셰이더 없음
- 스크린샷: `Temp/Shots/YeonjuRoomStay/camera.png`(씬 Main Camera — 복도), `Temp/Shots/YeonjuRoomStay/props.png`(채연주 소품 구역 위에서 본 모습 — 부스·드레스·박스가 텍스처와 함께 보임)
- 씬은 **저장하지 않음**. `Main_Scene` 을 다시 열어 둠(dirty 아님)

## 5. git

- `git diff --stat origin/main HEAD`: 55 files changed — 모두 `Assets/Yeonju/` 신규 파일. 기존 채연주 파일·다른 폴더 변경 없음
- 메인 트리의 `Packages/manifest.json`·`packages-lock.json` MCP 줄은 커밋하지 않음(로컬 유지)
- PR #395 는 `merge_deny`(팀원 폴더)라 **사용자가 직접 머지**한다. 머지 뒤 통합 세션이 메인 트리를 `main` 으로 되돌리고 `git pull --ff-only` 한다

## 6. 채연주에게 전할 메모 (사용자가 전달)

1. 이후 작업은 **`main` 최신에서 새 브랜치**를 따서 해 주세요. `room_stay` 는 정리본(#395)으로 대체돼 닫혔습니다(브랜치는 남아 있습니다).
2. **`.rar`·`.max`·`.blend` 는 프로젝트에 넣지 마세요.** Unity 에는 FBX(또는 OBJ+MTL)와 텍스처만 넣습니다. `.max`·`.blend` 는 해당 프로그램이 없는 PC 에서 가져오기 오류가 납니다.
3. **20 MB 넘는 모델·텍스처는 줄이거나 2K 로** 맞춰 주세요. 지금 `Musical.fbx`(57 MB)·`FAIR+STAND.fbx`(53 MB)·`makeup booth.FBX`(42 MB)·`zara+dresses.obj`(30 MB)가 해당합니다 — 폴리곤 줄이기나 FBX 재내보내기를 부탁합니다.
4. 뺀 원본 파일(`.rar`·`.max`·`.blend`·`makeup_tools`·Cable_Case 4K 텍스처 등)은 채연주 PC 와 `room_stay` 브랜치에 그대로 있습니다. 씬에서 새로 쓰게 되면 필요한 것만 다시 넣으면 됩니다.

## 문서 영향

- `Docs/Teammate_Field_Assets.md`: 지금은 "드라이브 zip 을 받아 설치하는 법"만 있고 **팀원이 에셋을 올릴 때의 규칙이 없다**. 아래 두 줄 추가를 권한다.
  - `.rar`·`.max`·`.blend` 같은 원본·압축 파일은 프로젝트에 넣지 않는다 — FBX(OBJ+MTL)·텍스처만
  - 단일 20 MB 넘는 모델·텍스처는 줄이거나 2K 로 맞춘 뒤 올린다

## 정리

- 이 작업으로 생긴 워크트리·브랜치 없음(작업은 메인 트리에서 했다). 이 세션 cwd 와 `docs-interrogation-room`(브레인)은 지우지 않는다
- `feat/yeonju-room-stay-clean` 은 PR #395 머지 때 삭제된다
