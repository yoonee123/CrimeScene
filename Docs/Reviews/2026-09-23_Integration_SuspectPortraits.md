# 통합 보고: 용의자 초상화·수첩 용의자 탭 (UNITY-222)

- 세션: `[통합] 용의자 초상화·수첩 용의자 탭 (UNITY-222)`, 2026-09-23
- 입력: `Docs/Integration/Integration_2026-09-23_SuspectPortraits.md`
- 근거: `Docs/Specs/Suspect_Portraits_Notebook.md`, `Docs/Reviews/2026-09-23_S2_SuspectPortraits.md`, `Docs/Reviews/2026-09-23_S3_SuspectPortraits.md`, `Docs/Reviews/2026-09-23_S2_PortraitScaleFix.md`
- 결과: **통합 완료.** 다만 Play 확인 일부는 이 PC 의 네트워크 문제로 끝단까지 가지 못했다(4장 참고)

## 1. 머지한 것

| PR | 내용 | 머지 |
|---|---|---|
| #231 | 초상화 도구·슬롯 사진·수첩 용의자 탭 (S2 구현 + S3 결함 수정 `1aca06a`) | `f407f6e` — 통합 세션이 사용자 승인 뒤 `--merge --admin` |
| #237 | 촬영 도구 수정: 모델 스케일 적응·대상 격리 | `83ac3e8` — 사용자 |
| #238 | 씬: 수첩 용의자 탭·슬롯 초상화 자리 | `38fef03` — 사용자 |
| #239 | 초상화 PNG 5장 | 브레인 |

머지 전 확인: PR #231 head `1aca06a` 가 지시서와 일치, 변경 범위가 `Assets/Jeong/`·`Assets/Resources/SuspectPortraits/`·`Docs/Reviews/` 뿐(881 insertions, 삭제 0), 결함 수정 커밋이 촬영 도구 2곳·주석 1줄뿐임을 직접 읽어 확인.

## 2. 촬영

**첫 시도는 실패했다.** 콘솔은 `완료: 5/5장` 으로 성공을 보고했지만 사진 5장이 전부 턱·입술·머리카락의 초근접 컷이었다. 단색 배경이 아니므로 S3 D1 잔존은 아니었다.

실측으로 원인을 셋으로 좁혔다.

| id | 모델 높이 | lossyScale | 휴머노이드 Head 본 | 카메라→표면 최단거리 |
|---|---|---|---|---|
| director | 4.65 m | 2.60 | **`Neck2`** | **0.000** |
| reporter | 5.08 m | 2.60 | `mixamorig9:Head` | **0.000** |
| beautiful | 4.71 m | **81.90** | `mixamorig:Head` | 0.023 |
| swan | 4.90 m | 2.60 | `mixamorig2:Head` | 0.008 |
| screening | 4.95 m | 2.60 | **`Neck2`** | **0.000** |

1. **스케일.** 상수가 1.7 m 사람 기준인데 모델은 4.65~5.08 m. `FOV 30°`·거리 0.6 m 면 머리 평면에서 세로 0.322 m 만 보이는데 이 모델들의 머리는 0.46~0.69 m 였다
2. **카메라가 머리 안쪽.** director·reporter·screening 은 최단거리 0.000 — `NearClip` 이 얼굴을 잘랐다
3. **리그 2종이 Head 본으로 `Neck2` 를 돌려준다**(director·screening) — 조준점이 목이라 프레임이 턱으로 내려갔다

**그리고 S3 D3 의 재해석.** 거리만 스케일에 맞춰 시험 렌더를 떴더니 한 장에 얼굴이 3개 겹쳐 나왔다. 용의자 5명이 **같은 좌표에 겹쳐 서 있다**(전원 x≈−63.1, z≈−26.8). S3 가 "머리 뒤 0.8 m 안 소품"으로 본 것은 소품이 아니라 다른 용의자였고, `BackDepth` 조정으로는 풀 수 없다. 격리가 답이다.

수정 둘(`unitScale = bounds.size.y / 1.7f` 로 거리·near·far·조준점 보정, 촬영 중 다른 용의자 `Renderer.enabled` 만 끄고 복원)을 임시 렌더로 먼저 확인한 뒤 브레인이 S2 에 배포했다(PR #237).

**재촬영 결과.** 로그의 배율이 S2 보고서 6장 기대표와 정확히 일치했다.

| 용의자 | 배율 | 모델 높이 | 거리 | 격리한 다른 용의자 렌더러 |
|---|---|---|---|---|
| director | 2.74 | 4.65 m | 1.64 m | 26 |
| beautiful | 2.77 | 4.71 m | 1.66 m | 36 |
| swan | 2.88 | 4.90 m | 1.73 m | 32 |
| screening | 2.91 | 4.95 m | 1.75 m | 27 |
| reporter | 2.99 | 5.08 m | 1.79 m | 31 |

`완료: 5/5장`, 경고 0. `beautiful` 은 `lossyScale` 81.90 이지만 월드 bounds 기준이라 2.77 로 정상이었다. 격리 수가 0 인 것은 없다.

**쓴 메뉴: `CrimeScene/용의자 초상화 찍기 (보조 조명 강제)`.** 기본 메뉴(씬 조명)로 먼저 찍어 비교했는데 5장 모두 어둡고 색이 죽었으며 특히 `beautiful` 은 얼굴을 알아보기 어려웠다. 보조 조명판이 5장 모두 나아 **일관성을 위해 전부 보조 조명판으로 남겼다.**

눈으로 확인: 5장 모두 정면 얼굴이 프레임에 들어오고 배경은 `#1E1E1E` 단색, 다른 용의자가 겹쳐 들어오지 않는다. 임포트는 5장 모두 512×512, `Sprite (2D and UI)`, `Single`. 촬영이 씬을 바꾸지 않았고 임시 오브젝트 잔존 0.

## 3. 씬 배치 (`Assets/Main/Main_Scene.unity`, PR #238)

수첩 용의자 탭

| 항목 | 값 |
|---|---|
| 탭 버튼 | `Noteebook_Canvas/Panel/Tabs_/Suspects` (라벨 "용의자", 70×30, 마지막 탭) |
| 페이지 | `Noteebook_Canvas/Panel/Suspects_Page` (Panel 에 stretch, 기존 페이지 다음 sibling) |
| 컴포넌트 | `SuspectNotebookTab` |
| 연결 | `suspectButtons` 5(`Suspect_Button_0`~`4`), `suspectButtonLabels` 5(각 `Label`), `portraitImage`=`Portrait`(150×150), `nameText`=`Name_Text`, `profileText`=`Profile_Text`(420×170 Auto Size), `relationsText`=`Relations_Text`, `emptyText`=`Empty_Text`, `notebookManager`, `tabIndex` −1 |
| 서버 | `serverBaseUrl` `http://15.165.65.99:3000` — `ChatManager`·`RoundState` 와 같은 값임을 실측 확인 |
| NotebookManager | `tabPages`·`tabButtons` 끝에 각각 추가(5→6). **`memoInputs` 는 건드리지 않았다** |

`memoInputs` 는 원래 0개였다 — 메모 키 `NotebookMemo_Tab_<index>` 가 밀릴 위험이 애초에 없었다.

버튼·글자는 기존 탭 버튼과 방 탭 상세보기 TMP 를 복제해 글꼴·스타일을 맞췄다.

슬롯 (5개, 프리팹 인스턴스 오버라이드만)

- `Image` 를 179.78 정사각으로(가로 159.30 → 179.78, 세로 유지), **스프라이트 비움**, `preserveAspect` 켬
- 오브젝트 이름이 `Image` 라 `SuspectSelectRoundGate.portraitImageName` 기본값 그대로 맞는다
- `leave_Button` 끔
- **프리팹 원본 `Assets/Jiho/Prefabs/Suspect_Slot.prefab` 무수정 확인** — 작업 뒤 원본 값 그대로: `Image` sizeDelta (159.30, 179.78), sprite `UIMask`, `leave_Button` active `True`

## 4. Play Mode 확인

| # | 확인 | 결과 |
|---|---|---|
| 1 | 슬롯 5개에 각자 사진 | **통과(단서 있음)** — 서버 순서 `beautiful`·`director`·`reporter`·`screening`·`swan` 로 5장 주입, 179.78 정사각, `preserveAspect` |
| 2 | 다 쓴 용의자 슬롯 회색·사진 흐려짐·버튼 안 눌림 | **통과(단서 있음)** — 슬롯 `CanvasGroup.alpha` 1.00 → 0.35(사진 포함 슬롯 전체), `interrogate_Button.interactable` false, 대조군 슬롯 무변화, 복원도 정상 |
| 3 | 수첩 용의자 탭 | **통과** — 서버에서 5명(한미녀·채원장·정기자·장심사·김백조), 처음 열면 첫 번째 선택, 이름·프로필·관계 표시 |
| 4 | 기존 방 탭 | **통과** — 6개 탭 배타 전환, 방 탭 5개 내용 그대로(스크롤 항목 6개씩) |
| 5 | 닫았다 다시 열기 | **통과** — `selectedIndex` 2(정기자) 유지 |
| 6 | 서버 차단 시 안내 | **통과** — "용의자 정보를 불러오지 못했습니다." 표시, 복구 후 재진입하면 재시도 성공 |
| 7 | 콘솔 | 코드 에러 **0** |

3~6번은 서버가 정상이던 첫 Play 에서 끝단까지 확인했다.

**1·2번의 단서.** 재촬영 뒤 Play 때 이 PC 의 Unity 가 게임 서버에 닿지 못했다. 같은 시각 셸에서는 `http://15.165.65.99:3000/api/suspects` 가 HTTP 200(21 ms)인데 Unity 프로세스에서는 15 초 타임아웃이었다(`RoundState`·`SuspectManager`·`EvidenceState` 모두 `Request timeout`). 서버가 아니라 이 PC 의 네트워크 문제다. 그래서 1·2번은 **서버가 주는 값 대신 슬롯 id 와 완료 상태를 직접 넣어** 주입·흐림 경로를 검증했다. 서버가 "이번 라운드 질문 소진"을 알려 주는 **끝단까지의 흐름은 확인하지 못했다** — 네트워크가 복구되면 한 번 더 볼 값이다.

7번의 콘솔 에러는 전부 위 타임아웃이고 코드 에러는 없다.

## 5. 변경 범위

- PR #238: `Assets/Main/Main_Scene.unity` 1개 파일, +2410 −1 (삭제 1줄은 스크롤바 `m_Size` 부동소수 끝자리 잡음)
- PR #239: `Assets/Resources/SuspectPortraits/` PNG 5 + `.meta` 5

메인 트리에 남아 있던 커밋되지 않은 변경 둘은 지시서 1장대로 처리했다. 폰트 에셋(TMP 동적 아틀라스)은 되돌렸다. `Assets/Jiho/Login.unity` 는 지시서 예상과 달리 **main 에 없는 로컬 변경**이었고(CanvasScaler `Scale With Screen Size`, 800×600 → 1920×1080), 사용자에게 물어 버리고 origin/main 판을 택했다. 사용자가 한지호에게 이미 요청해 둔 건이라 확인됐다(`Docs/203_suspect_items.md` L7).

## 6. 정리

- 원격 브랜치 삭제: `feat/suspect-portraits`(#231), `feat/unity-222-portraits`(#238), `fix/portrait-scale`(#237)
- 워크트리: 이번 라운드의 S2·S3 칩 워크트리는 세션 보관 뒤 제거 대상 — 아래 "남은 것"
- 메인 트리는 `main` 으로 복귀

## 남은 것

- PR #239 머지 뒤: 원격 `feat/unity-222-portrait-pngs` 삭제, 통합 브랜치 로컬 정리, 작업 보드 `UNITY-222 INTEGRATED`
- 워크트리 `.claude/worktrees/` 의 `docs-portraits`·`elastic-colden-7504ff`·`recursing-borg-2dec67`·`strange-davinci-b88fc5` — 각 세션 보관 뒤 제거(`recursing-borg-2dec67` 은 `fix/portrait-scale` 을 잡고 있다)
- **이 PC 의 Unity 네트워크** — 복구되면 Play 1·2번을 서버 끝단까지 한 번 더
- 지목 UI(UNITY-71)와 `SuspectNotebookTab.OpenFor` 연결은 범위 밖(S3 D2 주석만 남아 있다)

## 문서 영향

- `Docs/201_common.md` 3장 통합 씬 표 — 수첩에 용의자 탭(`Suspects_Page`/`SuspectNotebookTab`, `NotebookManager` 배열 6개로), 용의자 선택 슬롯 `Image` 정사각·스프라이트 비움·`leave_Button` 끔
- `Docs/202_interrogation.md` 스크립트 표 — `SuspectNotebookTab` 추가, `SuspectSelectRoundGate` 에 초상화 주입, 에디터 도구 `SuspectPortraitCapture`(메뉴 2개, 스케일 적응·대상 격리)
- `Docs/203_suspect_items.md` — 슬롯 사진 자리와 `leave_Button` 끔
- `Docs/SUMMARY.md` — 한 줄
- `Docs/Specs/Suspect_Portraits_Notebook.md` 3장 — 촬영 상수는 사람 기준값에 `unitScale` 이 곱해진다는 점, 용의자가 같은 좌표에 겹쳐 있어 격리가 필수라는 점(이미 3-1 에 반영됨)
