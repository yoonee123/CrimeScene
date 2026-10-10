# 통합 보고: 심문실 분위기 — 더 어둡고 칙칙하게 (UNITY-246)

- 입력: `Docs/Integration/Integration_2026-10-10_InterrogationMood.md` (PR #381)
- 세션: `[통합] UNITY-246 심문실 분위기`, 2026-10-10
- 대상 브랜치: `feat/unity-246-interrogation-mood` → **PR #382** (커밋 `15c9dba` 시안 C, `2da0e84` 책상·얼굴 조명 올림)
- 작업 보드 비대상(전이 명령 없음). Jira **UNITY-246** — 완료 전이는 브레인

## 1. 결과 요약

사용자가 **시안 C** 를 골랐다. 이어서 "용의자 얼굴이 너무 어둡다"고 해서 **책상·얼굴 조명만 올린 D2** 를 확정했다. 후처리는 URP 에셋·렌더러를 바꾸지 않고 켜진다. 렌더러 `URP-HighFidelity-Renderer` 에 `PostProcessData` 가 이미 연결돼 있어서, 카메라의 Post Processing 칸 하나만 켜면 됐다. 이 때문에 지시서의 "멈추고 브레인에 보고" 조건에는 해당하지 않았다.

## 2. 시안 (Play 중 런타임 값, 비교용)

조명 순서: Key_Spot(책상 위 램프) / Fill_Point / Corridor_Point / Face_Key / Face_Fill / Face_Rim

| 시안 | 세기 | 색 | 후처리 |
|---|---|---|---|
| 지금 | 80 / 1.5 / 4 / 11 / 2 / 7 | 푸른 기(2026-10-07 보고서 4장) | 없음 |
| A 조명만 | 48 / 0.9 / 2.4 / 8.8 / 1.6 / 5.6 | 3장 표의 "후" 색(채도 낮은 누런 회녹) | 없음 |
| B 조명+후처리 | A 와 같음 | A 와 같음 | 채도 −35, Post Exposure −0.4, Vignette 0.3(부드러움 0.4) |
| **C 더 강하게** | 44 / 0.5 / 1.8 / 8.8 / 1.2 / 5.0 | A 와 같음 | 채도 −55, Post Exposure −0.7, Vignette 0.4(부드러움 0.4) |
| C2 (벽 어둡게 요청) | 30 / 0.25 / 0.9 / 8.8 / 1.2 / 5.0 | A 와 같음 | C + 대비 +10, Gain −0.25 |
| C3 | C2 와 같음 | A 와 같음 | C2 + Shadows Midtones Highlights 하이라이트 −0.6(시작 0.3) |
| D1 (얼굴 밝게 요청) | **60** / 0.5 / 1.8 / **12** / **1.8** / 5.0 | A 와 같음 | C 와 같음 |
| **D2** | **72** / 0.5 / 1.8 / **15** / **2.4** / 5.0 | A 와 같음 | C 와 같음 |

**벽 관련 사실.** 위쪽 흰 벽돌은 조명보다 씬 환경광(Skybox, 세기 1)을 주로 받는다. 그래서 조명을 낮춘 C2 로는 벽이 거의 어두워지지 않았고, 하이라이트를 누른 C3 에서야 눈에 띄게 어두워졌다(대신 얼굴 밝은 부분도 죽는다). 벽 재질 색을 바꾸거나 씬 환경광을 낮추는 방법은 편집 허용 범위 밖이다. 환경광은 씬이 하나라 모든 구역에 영향을 준다. 사용자는 이 설명을 듣고 C 를 골랐다.

## 3. 사용자 답

| 질문 | 답 |
|---|---|
| 어느 시안 | "C로 하는데 벽도 다 색을 전반적으로 어둡게 고쳐봐" → C2·C3 비교 → **"그냥 C 앞시안으로 해봐"** |
| 얼굴이 보이는가 | 저장 뒤 "심문 책상쪽 조명만 살짝 더 올리면 좋겠다 용의자 얼굴이 너무 어둡다" → D1·D2 비교 → **"d2"** |
| 다른 구역 화면 | 통합이 확인(4장 ③) |

## 4. 저장한 값 (전 → 후)

**`Assets/Jeong/Prefabs/InterragationRoom.prefab` — `Lights_OPS`** (위치·각도·범위 그대로, 씬 인스턴스에 조명 덮어쓰기 없음)

| 이름 | 세기 | 색 |
|---|---|---|
| `Key_Spot (책상 위 램프)` | 80 → **72** | (0.85, 0.92, 1.00) → **(0.80, 0.80, 0.72)** |
| `Fill_Point` | 1.5 → **0.5** | (0.65, 0.78, 1.00) → **(0.72, 0.76, 0.70)** |
| `Corridor_Point` | 4 → **1.8** | (0.85, 0.92, 1.00) → **(0.78, 0.80, 0.74)** |
| `Face_Key` | 11 → **15** | (0.92, 0.95, 1.00) → **(0.84, 0.85, 0.79)** |
| `Face_Fill` | 2 → **2.4** | (0.75, 0.85, 1.00) → **(0.74, 0.77, 0.72)** |
| `Face_Rim` | 7 → **5** | (0.80, 0.88, 1.00) → **(0.76, 0.78, 0.73)** |

**프리팹 루트 아래 `Volume`**(새 자식, 레이어 Default, Global, priority 0, weight 1) → 프로필 `Assets/Jeong/Settings/InterrogationMood_Volume.asset`(새 파일, `Assets/Jeong/Settings/` 폴더도 새로 만듦)
- Color Adjustments: Post Exposure **−0.7**, 채도 **−55** (나머지 override 꺼짐)
- Vignette: 세기 **0.4**, 부드러움 **0.4** (나머지 override 꺼짐)

**`Assets/Main/Main_Scene.unity`**: `Player (Interrogation)/Main Camera` 의 `UniversalAdditionalCameraData.m_RenderPostProcessing` 0 → **1**, 이 한 줄만. 저장 때 생긴 씬 잡음(자동 추가된 `UniversalAdditionalLightData`, `hideWhileIdle` 등 hunk 16개)은 `git apply --cached --unidiff-zero` 로 빼고 담지 않았다.

## 5. Play 확인 (에디터, 메인 트리, 인스턴스 CrimeScene)

| # | 항목 | 결과 |
|---|---|---|
| ① | 들어설 때·앉은 시점이 고른 시안과 같은가 | **통과.** `final2_sheet.png`(C+D2) |
| ② | 용의자 얼굴이 보이는가 | **통과.** `final2_face.png` — 얼굴 확대(FOV 20)에서 표정이 보인다 |
| ③ | 구역 전환 뒤 그쪽 화면 그대로인가 | **통과.** `GameFlowManager.GoField()`·`GoOpening()` 에서 `InterragationRoom` 이 비활성이라 켜진 Volume 이 0개다. `Player (Field)`·`Player (Office)` 카메라는 Post Processing 꺼짐이라 볼륨이 있어도 적용되지 않는다. 현장 화면 `final_field.png` 에 채도·비네트 변화 없음 |
| ④ | 심박수 판·채팅 UI 가 어두워지지 않는가 | **통과(영향 없음).** `BpmPanel` 은 `InterUI`(Screen Space Overlay) 안의 하위 캔버스다(`rootCanvas=InterUI`, 렌더 모드 Overlay). 꺼진 상태에서 읽었을 때 WorldSpace 로 나왔지만 켜서 확인하니 Overlay 다 |
| ⑤ | 콘솔 에러 | **0.** 경고는 기존 것뿐(`HelperDialogueTrigger` 의 프리팹 에셋 참조 등, 이번 변경과 무관) |

**방법.** Play 중 `Application.runInBackground = true`(런타임 값, PlayerSettings 아님)로 두고 `SuspectEntrance.TriggerWalkToChair()` 로 용의자 한 명(director)을 앉혔다. 앉은 시점은 플레이어 카메라 설정을 복사한 임시 카메라(Play 중에만 있고 저장 안 함)로 찍었다. 위치는 SeatPos 위 눈높이 (−47.85, 3.90, −19.62)이고 용의자 머리 쪽을 본다. 들어설 때는 실제 플레이어 카메라를 그대로 렌더했다.

## 6. 스크린샷 (메인 트리 `Temp/Shots/InterrogationMood/`, git 밖)

- 시안 비교: `compare_sheet.png`(지금·A·B·C × 들어설 때·앉은 시점, 이름표)
- 벽 어둡게: `compare_C2C3.png`
- 얼굴 밝게: `compare_D.png`(C·D1·D2)
- 최종: `final2_sheet.png`(`final2_enter/seated/face.png`), C 만 저장했을 때 `final_sheet.png`, 현장 `final_field.png`

## 7. git

- PR **#382** `[Design] 심문실 분위기 — 더 어둡고 칙칙하게 (UNITY-246)`. 범위: 프리팹 1, 볼륨 프로필 + `.meta`, `Settings.meta`, `Main_Scene.unity` 2줄
- `Main_Scene` 이 섞여 있어(`merge_deny`) **사용자가 직접 머지했다** — 머지 커밋 `c526bd8`
- 머지 뒤 메인 트리: 작업 파일에 남은 씬 잡음(4장)을 `git restore` 로 되돌린 뒤 `git switch main` → `git pull --ff-only origin main`. 에디터에서 씬을 디스크 값으로 다시 열어 확인했다 — 저장 안 함 표시 없음, 카메라 Post Processing 켬, `Volume` 있음, Key 72. 남은 변경은 로컬 MCP 줄(`Packages/*`)뿐이다

## 문서 영향

- `Docs/202_interrogation.md` 4장 `InterragationRoom` 구조 행의 `Lights_OPS` 설명: "세기·색만 더 어둡고 차갑게. 값은 `Reviews/2026-10-07_…OPS.md` 4장"을 고친다 → 색이 **채도 낮은 누런 회녹**이고 값은 **이 보고서 4장**. 그리고 루트 직속이 **넷**이 된다: `INTERACTION`·`Room_OPS`·`Lights_OPS`·**`Volume`**(Global, 프로필 `Assets/Jeong/Settings/InterrogationMood_Volume.asset` — 채도 −55·노출 −0.7·비네트 0.4, 심문실 루트와 함께 꺼짐)
- `Docs/201_common.md` 통합 씬 구성 표 `Player (Interrogation)` 행: 자식 `Main Camera` 가 **Post Processing 켬**(2026-10-10, UNITY-246). 다른 구역 카메라(`Player (Field)`·`Player (Office)`)는 꺼짐. 후처리는 렌더러 `URP-HighFidelity-Renderer` 의 기존 `PostProcessData` 로 동작하고 URP 에셋은 바꾸지 않았다
- 참고 사실(문서화 여부는 브레인 판단): 심문실 벽 밝기는 씬 환경광(Skybox)이 좌우하므로 조명 값만으로는 크게 낮아지지 않는다

## 8. 정리

| 대상 | 결과 |
|---|---|
| 원격 `feat/unity-246-interrogation-mood` | **삭제.** 사용자가 브랜치 삭제 없이 머지해서 통합이 `git push origin --delete` 로 지웠다 |
| 로컬 `feat/unity-246-interrogation-mood` | **삭제**(`git branch -d`) |
| 옛 라운드 로컬 `claude/*` 브랜치 | **31개 모두 삭제**(`git branch -d`, 사용자 승인 2026-10-10). 거부(머지 안 됨) 0, 워크트리에 걸린 것 0 |
| 워크트리 `.claude/worktrees/gracious-allen-502d40` | **지우지 않음.** 지우기 직전 확인에서 앱이 이 폴더를 **이 통합 세션의 cwd 로 다시 배정**한 것을 확인했다(세션 시작 때 브랜치 `claude/quizzical-shamir-c2b2cd`, 지금은 이 보고서의 docs 브랜치). 이 세션을 보관한 뒤 **다음 라운드 통합 지시서의 정리 목록**에 넣는다. 로컬 브랜치 `claude/gracious-allen-502d40` 는 위 31개에 포함돼 지웠다 |
| `docs-interrogation-room`(브레인) | 지시대로 손대지 않음 |

이번 라운드에는 S2·S3 칩 세션이 없어 보관 요청은 없다.
