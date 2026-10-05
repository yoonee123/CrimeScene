# 통합 보고: seo 에셋 팩 URP 전환·정리 (UNITY-233)

- 날짜: 2026-10-05, `[통합]` 세션 (메인 트리, 에디터 연결)
- 입력: `Docs/Integration/Integration_2026-10-05_SeoAssetPacks.md`, `Docs/Specs/Seo_Asset_Packs.md` (PR #273 → #274 보드 판단 → #275 정정)
- 코드 PR: #276 `feat/seo-asset-cleanup` — 실제 diff 는 `.gitignore` 4줄뿐
- 작업 보드: 전이 명령 없음(지시서 0-1, 통합 전용 작업은 보드 비대상)

**결과: 명세 5장 1~6 통과, 7 은 미달(8.8G, 사유는 5장).** 명세가 틀렸던 지점 하나(`NewsRoom/HDRP/` 삭제)를 실행 전에 발견해 브레인 정정을 받았다 — 3장.

---

## 1. 착수 전 기록

| 팩 | 용량 | 프리팹 |
|---|---|---|
| `1890s Bedroom Pack` | 4.6G | 190 |
| `OfficeAndPoliceStation` | 2.2G | 222 |
| `Police Department` | 1.3G | 148 |
| `LeartesStudios/NewsRoom` | 1.2G | 95 |
| `G-Star/OldOfficeInterior` | 1.1G | **0** |
| `Crime Scene Forensics` | 388M | 70 |
| **`Assets/Assets/seo` 합계** | **11G** | 725 |

## 2. URP `.unitypackage` 임포트 (명세 3-1)

`AssetDatabase.ImportPackage(path, false)` 로 작은 것부터 하나씩. 매번 콘솔·풀린 경로 확인.

| # | 파일 | 풀린 경로 | 콘솔 | 결과 |
|---|---|---|---|---|
| 1 | `Police Department/Packages/URP.unitypackage` | 팩 제자리 + **`Assets/Settings/`·`Assets/Presets/`·`Assets/Readme.asset`** (URP 템플릿이 섞여 있었다) | 에러 0 · 경고 0 | 재질 141 URP, 잔여 Built-in 25 (프리팹 2개 분홍) |
| 2 | `OfficeAndPoliceStation/URP/OfficeAndPoliceStation_URP.unitypackage` | 팩 제자리 (+ `URP/PostProcessing.asset`, `Scenes/ShowcaseSettings.lighting`) | 에러 0 · 경고 48 (샘플 씬 라이트맵 "Overriding existing asset with new GUID") | 재질 65 URP, 프리팹 222 전부 정상 |
| 3 | `G-Star/OldOfficeInterior/OldOfficeInterior_URP.unitypackage` | **`Assets/G-Star/OldOfficeInterior/`** (명세 ⚠ 대로 밖에 풀림) | 에러 0 · 경고 174 (셰이더 include 줄바꿈 169, 재질 이름 불일치 5) | 프리팹 **0 → 93** |
| 4 | `LeartesStudios/NewsRoom/URP/URP_NewsRoom.unitypackage` | **`NewsRoom/HDRP/Art/` 제자리 덮어쓰기** + URP 샘플 씬 2개·볼륨 프로필만 `Assets/LeartesStudios/NewsRoom/Scene/` | 에러 0 · 경고: 샘플 씬 GUID 충돌 2(새 GUID 자동 부여), 콜리전 메시 normals 재계산 | 프리팹 95 전부 정상 |

**밖에 풀린 것의 처리** (에디터 `AssetDatabase.MoveAsset`, guid 유지)

- `Assets/G-Star/OldOfficeInterior/*` → `seo/G-Star/OldOfficeInterior/` 안으로 9개 폴더 이동, 빈 `Assets/G-Star` 삭제
- `Assets/LeartesStudios/NewsRoom/Scene` → `seo/LeartesStudios/NewsRoom/Scene`, 빈 `Assets/LeartesStudios` 삭제. **씬 2개는 남긴다**(브레인: 프레스룸 조립 예시)
- `Assets/Settings/`·`Assets/Presets/`·`Assets/Readme.asset` — `ProjectSettings`(Graphics·Quality 포함)와 `Assets` 전체를 GUID 로 검색해 **외부 참조 0** 확인 후 삭제(브레인 승인, 편집 허용 경로 확장)

## 3. ⚠ NewsRoom — 명세 3-4 가 틀렸던 지점

명세 초판은 "4번 임포트 뒤 `NewsRoom/HDRP/`(추출본) 를 지운다"였다. **그렇게 했으면 팩이 통째로 사라졌다.**

- URP 패키지의 에셋 guid 가 HDRP 추출본과 같다. `.unitypackage` 는 guid 가 이미 있으면 **기존 경로의 에셋을 덮어쓴다** — 새 폴더를 만들지 않는다
- 그래서 URP 판 재질·셰이더그래프가 `HDRP/Art/` 안에 들어앉았다. 프리팹 95개 전부 `HDRP/Art/Prefabs`, 재질 121개 중 66개가 URP 셰이더그래프(`S_Simple_Asset` 52·`S_EmissiveScreen` 14). `URP/`·`Built-In/` 폴더에는 `.unitypackage` 와 readme 뿐이었다
- 처리(명세 3-5): `HDRP/Art` → **`NewsRoom/Art`** 로 이동 → `HDRP/`(샘플 씬만 남음)·`Built-In/`·`URP/` 삭제. 최종 모양은 `NewsRoom/Art/` + `NewsRoom/Scene/`
- 잔여 재질 `MI_*` 55개(`Art/Meshes/Materials` 30, `Art/Meshes/SmallProps/Materials` 25)는 없는 HDRP Lit(guid `6e4ae406…`)을 가리켜 이미 깨져 있었다. 프리팹·남긴 URP 씬·모든 `.meta`(모델 재질 리매핑)·`ProjectSettings` 에서 **참조 0** 확인 후 삭제

**다음 사람에게:** `.unitypackage` 를 "다른 판" 위에 임포트하면 폴더 이름은 그대로 두고 내용만 바뀐다. 폴더 이름으로 판을 판단하지 말고 재질의 셰이더를 본다.

## 4. 재질 변환 (명세 3-2)

전체 `Render Pipeline Converter` 대신 `Edit > Rendering > Materials > Convert Selected Built-in Materials to URP` 를 **선택한 재질에만** 적용(통합 제안·브레인 승인 — 전체 변환기는 추적 재질 3개 `Furniture_ges1/Sky/sky.mat`·`Interiors_A/materials/sky 1.mat`·`sky 2.mat` 까지 바꾼다).

| 팩 | 변환 | 결과 셰이더 | 실패 |
|---|---|---|---|
| `1890s Bedroom Pack` | 126 | `Universal Render Pipeline/Lit` | 0 |
| `Crime Scene Forensics` | 39 | `Universal Render Pipeline/Autodesk Interactive/AutodeskInteractive` (원본이 `Autodesk Interactive` 라서) | 0 |
| `Police Department` 잔여 | 25 (`Textures/CriminalDoc`·`CriminalPhoto/Materials`) | `Universal Render Pipeline/Lit` | 0 |

변환 메뉴는 확인 대화상자를 띄운다 — MCP 호출이 그 창에서 멈추므로 사용자가 Proceed 를 눌렀다. 변환 뒤 추적 파일 변경 0.

참고: G-Star 재질은 `Unreal/*` 이름의 팩 자체 셰이더(`Shaders/*.hlsl`)를 쓴다. URP 에서 지원되고 렌더링도 정상이다(5장 2번).

## 5. 확인 (명세 5장)

| # | 확인 | 결과 |
|---|---|---|
| 1 | 임포트마다 콘솔 | **통과.** 에러 0 ×4. 경고는 2장 표 |
| 2 | 여섯 팩 프리팹 3개씩 빈 씬 배치 | **통과.** 팩당 3개(+Police `BoardA_Full`) 19개를 저장하지 않은 빈 씬에 놓고 촬영 — 변환 전 분홍은 `BoardA_Full` 하나, Police 25개 변환 뒤 0. 전수 검사로도 프리팹 817개 깨진 재질 슬롯 0 |
| 3 | `G-Star` 프리팹 수 | **통과.** 0 → 93 |
| 4 | 삭제 후 Missing Script·Prefab | **통과.** 프리팹 817개 전수 Missing Script 0 · Missing Prefab 0, 콘솔 에러·경고 0 |
| 5 | `Main_Scene` 열기 | **통과.** Missing 0, dirty 아님, 콘솔 에러 0 |
| 6 | `git status` | **통과.** ` M .gitignore` 만. `git diff --stat origin/main` → `.gitignore \| 4 ++++` |
| 7 | 용량 8G 안쪽 | **미달 — 8.8G.** 기준(8G)은 `NewsRoom/HDRP/` 409M 삭제를 전제했는데 3장 정정으로 본체가 남았고(408M), G-Star 추출본 360M 이 새로 생겼다. 남은 정리 후보는 6장 |

**삭제 후 팩별**

| 팩 | 용량 전 → 후 | 프리팹 전 → 후 |
|---|---|---|
| `1890s Bedroom Pack` | 4.6G → 4.6G | 190 → 190 |
| `OfficeAndPoliceStation` | 2.2G → 1.8G | 222 → 221 (`FPS Controller` 삭제) |
| `Police Department` | 1.3G → 1.3G | 148 → 148 |
| `LeartesStudios/NewsRoom` | 1.2G → 408M | 95 → 95 |
| `G-Star/OldOfficeInterior` | 1.1G → 360M | **0 → 93** |
| `Crime Scene Forensics` | 388M → 387M | 70 → 70 |
| **합계** | **11G → 8.8G** | **725 → 817** |

git 기준: 남은 파일 8,368개(`.meta` 포함), 전부 `.gitignore` 대상. `.unitypackage` 0개, 100 MB 넘는 파일 0개. (브레인 착수 전 측정은 7,229개 / 8.26 GB — 증가분은 G-Star 추출본이다.)

## 6. 삭제 목록 (diff 에 남지 않으므로 여기가 유일한 기록)

에디터 `AssetDatabase.DeleteAssets` 한 번, 요청 76 · 실패 0. (첫 시도는 자동 모드 분류기가 거부 → 사용자가 `.claude/settings.local.json` 에 `mcp__UnityMCP__execute_code` 허용을 넣은 뒤 실행.)

- 샘플 씬 7개: `1890s Bedroom Pack/Scenes/Demo.unity`, `Crime Scene Forensics/Sample Scene/Sample Scene.unity`, `OfficeAndPoliceStation/Scenes/OfficePack_Example.unity`·`Showcase.unity`, `Police Department/Scenes/Overview.unity`·`Overview 2.unity`·`Police Department.unity`
- 폴더: `LeartesStudios/NewsRoom/HDRP`(HDRP 샘플 씬 2개·`HDRP_ImportExtraFogs_NewsRoom.unitypackage` 포함), `NewsRoom/Built-In`, `NewsRoom/URP`, `OfficeAndPoliceStation/Scripts`(`AutoSnap`·`LightFlicker`·`LightOptimize`·`SimplePlayerController`), `OfficeAndPoliceStation/Prefabs/FPS Controller`, `OfficeAndPoliceStation/HDRP`
- `.unitypackage`: `OfficeAndPoliceStation_URP`, `OldOfficeInterior_BuldIn`·`_HDRP`·`_URP`, `Police Department/Packages/URP`
- NewsRoom 잔여 재질 `MI_*` 55개
- `seo` 밖: `Assets/Settings`, `Assets/Presets`, `Assets/Readme.asset`

스크립트 참조 재확인(삭제 전 guid 검색): `LightFlicker`·`AutoSnap` 0, `LightOptimize` → `OfficePack_Example.unity` 만, `SimplePlayerController` → `FPS Controller.prefab` 만. 명세 근거와 일치.

**남긴 것 (명세 목록 밖)**

- 지운 씬의 라이트맵·라이팅 데이터: `OfficeAndPoliceStation/Scenes/`(166M — `OfficePack_Example/`, `*.lighting` 2개), `Police Department/Scenes/`(199M — `LightLev/`, `Police Department/`). 이제 쓰는 씬이 없다. **지우면 8.4G 안쪽이 된다 — 후속 후보**
- 빈 폴더 `1890s Bedroom Pack/Scenes/`
- G-Star 데모 씬 `OldOfficeInterior/Maps/Demo.unity`·`Overview.unity` (URP 패키지가 새로 가져온 것, 693K)
- `OfficeAndPoliceStation/URP/PostProcessing.asset`, `Police Department/Packages/Upgrade to URP.pdf`

## 7. 정리

- 원격 브랜치 `docs/forensics-round2`·`docs/forensics-glyphs`: 결과는 채팅 보고에 적는다
- 브레인 워크트리 `.claude/worktrees/docs-forensics` 는 남김(지시서)
- 이 보고서용 워크트리 `.claude/worktrees/docs-seo-report`(Docs 만 sparse) 는 머지 뒤 제거
- 사용자가 이번에 넣은 `.claude/settings.local.json`(`mcp__UnityMCP__execute_code` 허용)은 **되돌리기를 권했다**

## 문서 영향

- `Docs/201_common.md` — 외부 에셋 팩 자리: `Assets/Assets/seo/` 는 **git 에 올리지 않는다**(`.gitignore` 에 `/Assets/Assets/seo/`·`/Assets/Assets/seo.meta`). 씬이 쓰는 에셋만 배치 뒤 `git add -f`(명세 4-3). seo 팩은 전부 URP 재질이다. URP 규약에 "`.unitypackage` 는 guid 가 같으면 기존 경로를 덮어쓴다 — 폴더 이름으로 판을 판단하지 않는다"를 더할 만하다
- `Docs/100_game_design.md` 현장 장 — 쓸 수 있는 방 에셋: 침실(1890s Bedroom 190), 사무실·경찰서(OfficeAndPoliceStation 221, Police Department 148), 프레스룸(NewsRoom 95, 조립 예시 씬 `NewsRoom/Scene/URP_NewsRoom.unity`), 낡은 사무실(G-Star 93), 감식 도구(Crime Scene Forensics 70)
- `Docs/Specs/Seo_Asset_Packs.md` 5-7 기준값 — 정정 뒤에는 8G 가 맞지 않는다(8.8G, 라이트맵 잔여를 지우면 약 8.4G)
