# 통합 보고: 심문실 벽 어둡게 — 전용 재질 복사본 (UNITY-247)

- 입력: `Docs/Integration/Integration_2026-10-10_InterrogationWalls.md` (PR #385)
- 세션: `[통합] UNITY-247 심문실 벽 어둡게`, 2026-10-10
- 결과: **PR #386 머지**(`aa43ab1`, 사용자 직접 머지 — `Assets/Assets/seo/` 경로 포함). 작업 보드 비대상
- Jira: **UNITY-247** — 완료 전이는 브레인

## 1. 요약

벽 재질 `Wall_Brick_Green`(위 흰·아래 짙은 녹청이 **텍스처 한 장**인 재질 하나)을 `Assets/Jeong/` 에 복사해 어둡게 했다. 사용자는 지시서의 W1~W3 를 본 뒤 "흰·녹 섞임 말고 검게" → "무늬 남기고 약간 진회색" 으로 좁혀 **G2** 를 골랐다. 이어서 "천장·바닥도 어울리는 색" 을 요청해 Play 중 비교 뒤 **C3**(바닥 회색 페인트·경찰서 천장)을 골랐다. 바닥·천장은 지시서 범위 밖이라 브레인에 물었고 **브레인 승인 범위 확장(2026-10-10)** 으로 같은 PR 에 넣었다. 팩 원본 재질·텍스처, 씬 환경광·Lighting, UNITY-246 조명·볼륨 값은 바꾸지 않았다.

## 2. 바꾼 렌더러 (`InterragationRoom.prefab` → `Room_OPS`, 재질 슬롯 오버라이드만)

| 대상 | 슬롯 수 | 전 | 후 |
|---|---|---|---|
| 벽 `Walls/` 아래 `W_3x_Door`·`W_1x`·`W_2x`·`W_3x_Door (Corridor)`·`W_6x` ×2·`W_6x_Window_Large_B`·`W_6x (Corridor S)`·`W_6x (Corridor N)`·`W_3x (Corridor End)` | 10 | seo `Wall_Brick_Green` | `Assets/Jeong/Materials/InterrogationRoom/Wall_Brick_Green_Interrogation_G2.mat` |
| 바닥 | 6 | seo `OfficeAndPoliceStation/Materials/Floor_Rock_Gray` | seo `OfficeAndPoliceStation/Materials/Floor_PaintedGrey` (원본 그대로) |
| 천장 | 6 | seo `OfficeAndPoliceStation/Materials/Roof_Plate` | seo `Police Department/Material/Modules/Ceiling` (원본 그대로) |

프리팹 diff 는 위 22개 `m_Materials` 오버라이드뿐이다.

## 3. 시안 값 (모두 URP/Lit, 원본 텍스처·노멀·마스크맵 유지, 원본 Base 색 (1,1,1)·Smoothness 1.0)

| 시안 | Base 색 | Smoothness | 비고 |
|---|---|---|---|
| 지금 | 원본 | 1.0 | UNITY-246 D2 |
| W1 조금 | (0.66, 0.65, 0.60) | 0.7 | |
| W2 많이 | (0.45, 0.45, 0.45) | 0.6 | |
| W3 칙칙 | (0.42, 0.42, 0.38) | 0.5 | |
| B1 검정(무늬 남김) | (0.12, 0.12, 0.12) | 0.4 | 사용자 "검은색으로" |
| B2 검정 단색 | (0.06, 0.06, 0.06), Base Map 뺌 | 0.4 | 노멀맵만 남김 |
| G1 진회 | (0.20, 0.20, 0.20) | 0.4 | 사용자 "약간 진회색" |
| **G2 진회 (채택)** | **(0.28, 0.28, 0.28)** | **0.4** | |
| C1 | G2 + 바닥·천장 같은 재질 복사본 0.45배·Sm 0.5 | | |
| C2 | G2 + 바닥 `Police Department/.../Floor_Cementary`·천장 `Roof_Plate2` | | |
| **C3 (채택)** | **G2 + 바닥 `Floor_PaintedGrey`·천장 `Police Department/.../Ceiling`** | | |

채택하지 않은 복사본(W1·W2·W3·B1·B2·G1, 바닥·천장 0.45배 복사본)은 에디터에서 지웠다. 남은 것은 G2 하나.

## 4. 사용자 답 (3장 "이것만 봐 주세요")

1. 시안: W1~W3 → "흰색하고 진녹색 섞여 있는데 그냥 검은색으로" → "무늬 남기고 너무 검으니까 약간 진회색, 천장·바닥도 어울리는 색" → **"c3 g2"**
2. 용의자 구분: 앉은 시점에서 밝은 옷·얼굴이 진회색 벽 앞에 또렷하다(이미지로 확인, 사용자 이의 없음)

## 5. 저장·확인 (지시서 4장)

| # | 항목 | 결과 |
|---|---|---|
| ① | 들어설 때·앉은 시점이 고른 시안과 같은가 | **통과.** `final_sheet.png`(지금 vs 저장본) |
| ② | 용의자 윤곽 구분 | **통과.** 앉은 시점에서 얼굴·윤곽이 배경과 구분됨 |
| ③ | 같은 팩 재질을 쓰는 다른 구역 | **통과.** `Wall_Brick_Green` 은 심문실 프리팹만 직접 참조. 현장 `Field/Frame/...` 의 바닥·천장은 원본 `Floor_Rock_Gray`·`Roof_Plate` 를 그대로 쓴다 — 팩 원본을 고치지 않았으므로 변화 없음 |
| ④ | 콘솔 에러 0·분홍 재질 0 | **통과.** Play 중 에러 0, 심문실 재질 슬롯 111개 중 분홍·빈 재질 0 |

**방법.** Play 중 `Application.runInBackground = true`(런타임 값), `GameFlowManager.GoInterrogation()`, `SuspectEntrance.TriggerWalkToChair()`(director). 시안 비교는 Play 중 렌더러 슬롯만 바꿔(저장 안 함) 임시 카메라 두 대로 찍었다 — 들어설 때 (−41.50, 4.41, −18.50) Y 270, 앉은 시점 (−47.85, 3.90, −19.62) 에서 용의자 머리를 본다(UNITY-246 과 같은 위치).

**git 추적.** `seo/` 는 `.gitignore` 다. 브레인 지시로 두 재질의 의존을 `AssetDatabase.GetDependencies` 로 뽑아 확인했다 — 천장 `Ceiling.mat`·텍스처 5개와 벽 텍스처 3개는 이미 추적, **`Floor_PaintedGrey.mat` + 텍스처 3개(BaseColor·MaskMap·Normal) + 각 `.meta` = 8개** 가 없어 `git add -f`(약 12 MB, 내용은 팩 원본).

## 6. 스크린샷 (메인 트리 `Temp/Shots/InterrogationWalls/`, git 밖)

- `compare_sheet.png` — 지금·W1·W2·W3 × 들어설 때·앉은 시점
- `black_sheet.png` — 지금·B1·B2
- `gray_sheet.png` — G1·G2·C1·C2·C3
- `final_sheet.png` — 지금 vs 저장본(G2 + C3)

## 7. git

- PR #386 `[Design] 심문실 벽 어둡게 — 전용 재질 복사본 (UNITY-247)` — 12 파일: `Assets/Jeong/` 4(재질 G2 + `.meta`, 폴더 `.meta`, 프리팹), `Assets/Assets/seo/OfficeAndPoliceStation/` 8. 사용자 직접 머지 `aa43ab1`
- 담지 않은 것: 로컬 MCP 줄(`Packages/manifest.json`·`packages-lock.json`)

## 8. 정리

| 대상 | 결과 |
|---|---|
| 로컬·원격 `feat/unity-247-interrogation-walls` | 머지 뒤 지움 |
| 메인 트리 | `main` `aa43ab1`, 남은 변경은 로컬 MCP 줄뿐 |
| 워크트리 `.claude/worktrees/gracious-allen-502d40` | **지우지 않음 — 이 통합 세션의 cwd 로 다시 배정됐다.** 다음 라운드 정리 목록에 올린다 |
| `docs-interrogation-room` | 브레인 — 지우지 않음 |

## 문서 영향

- `Docs/202_interrogation.md` 4장 `InterragationRoom` 구조 행: 방 설명의 "벽 위 흰·아래 짙은 녹청 벽돌 `Wall_Brick_Green`" → **벽은 전용 재질 복사본 `Assets/Jeong/Materials/InterrogationRoom/Wall_Brick_Green_Interrogation_G2.mat`(진회색, Base (0.28,0.28,0.28)·Smoothness 0.4, 2026-10-10 UNITY-247)**, **바닥은 seo `OfficeAndPoliceStation/Materials/Floor_PaintedGrey`, 천장은 seo `Police Department/Material/Modules/Ceiling`**(`Room_OPS` 렌더러 슬롯 오버라이드)
- `Docs/201_common.md` 외부 에셋 팩 절:
  - "올라간 것" 에 한 줄 추가 — 2026-10-10 UNITY-247 PR #386: `seo/OfficeAndPoliceStation/` 의 `Floor_PaintedGrey` 재질 1·텍스처 3 + 각 `.meta` = 8개 `git add -f`(약 12 MB)
  - "`seo/Police Department/` 362개는 이제 심문실이 참조하지 않지만" → 천장 `Modules/Ceiling.mat`(+ 텍스처 5)은 2026-10-10 부터 심문실이 다시 참조한다
  - 사례 한 줄: 팩 재질 색을 바꿀 때는 원본(다른 구역이 같이 쓴다)을 고치지 않고 `Assets/Jeong/` 에 복사본을 두고 프리팹 슬롯만 바꾼다(UNITY-247 벽)
