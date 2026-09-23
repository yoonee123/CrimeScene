# 통합 보고: 용의자 초상화·수첩 용의자 탭 (UNITY-222)

- 세션: `[통합] 용의자 초상화·수첩 용의자 탭 (UNITY-222)`, 2026-09-23
- 입력: `Docs/Integration/Integration_2026-09-23_SuspectPortraits.md`
- 근거: `Docs/Specs/Suspect_Portraits_Notebook.md`, `Docs/Reviews/2026-09-23_S2_SuspectPortraits.md`, `Docs/Reviews/2026-09-23_S3_SuspectPortraits.md`, `Docs/Reviews/2026-09-23_S2_PortraitScaleFix.md`, `Docs/Reviews/2026-09-23_S2_PortraitAim.md`
- 결과: **통합 완료.** 지시서 4장 7항목 전부 통과(4장), 작업 보드 `UNITY-222 INTEGRATED`

## 1. 머지한 것

| PR | 내용 | 머지 |
|---|---|---|
| #231 | 초상화 도구·슬롯 사진·수첩 용의자 탭 (S2 구현 + S3 결함 수정 `1aca06a`) | `f407f6e` — 통합 세션이 사용자 승인 뒤 `--merge --admin` |
| #237 | 촬영 도구 수정: 모델 스케일 적응·대상 격리 | `83ac3e8` — 사용자 |
| #238 | 씬: 수첩 용의자 탭·슬롯 초상화 자리 | `38fef03` — 사용자 |
| #239 | 초상화 PNG 5장 (+ 한미녀 교체 `3024193`) | `b425b06` — 브레인 |
| #242 | 촬영 도구 수정: 조준점을 모델 top 기준으로 통일 | `9cd051b` — 브레인 |
| #243 | 조준점 통일 규칙으로 4장 재촬영 | `2684ab3` — 브레인 |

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

### 2-1. 조준점 — 한미녀만 얼굴이 아래로 치우쳤다

사진을 머지한 뒤 사용자가 `beautiful` 의 얼굴이 사진 중앙이 아니라 아래쪽에 있다고 지적했다.

**원인.** 이 리그만 휴머노이드 Head 본이 머리 위쪽에 있다. 당시 규칙은 `headPos + 0.10 × unitScale` 이었는데, 조준점에서 모델 top 까지의 거리를 배율로 나눠 보면 이 하나만 튄다.

| id | headY | 모델 top | top − 조준점 | (top−조준점) / 배율 |
|---|---|---|---|---|
| director | 4.123 | 4.737 | 0.340 | 0.124 |
| reporter | 4.510 | 5.157 | 0.348 | 0.116 |
| swan | 4.461 | 5.052 | 0.303 | 0.105 |
| screening | 4.485 | 5.173 | 0.397 | 0.136 |
| **beautiful** | 4.588 | 5.043 | **0.177** | **0.064** |

조준점이 정수리에 가까워 얼굴이 아래로 밀렸다. 다른 넷이 멀쩡했던 것은 우연히 본 위치가 비슷해서다.

**임시 조치.** 조준점을 머리 본이 아니라 **모델 top 기준**(`bounds.max.y − 0.12 × unitScale` = 4.710, 기존보다 0.155 낮다)으로 잡아 `beautiful` 만 다시 찍었다(`3024193`). 0.10 / 0.12 / 0.14 를 렌더해 비교하고 0.12 를 골랐다. **이 사진은 당시 도구 상수로는 재현되지 않았다** — 도구와 같은 파이프라인을 `execute_code` 로 재현하되 조준점만 바꿔 찍은 것이라, 메뉴를 다시 누르면 원래대로 돌아가는 상태였다. 이 빚을 보고하고 도구 수정을 권고했다.

**도구 수정과 재현 확인.** 브레인이 권고를 채택해 명세 3-2 에 규칙을 넣고(PR #241) S2 가 도구를 고쳤다(PR #242 — 높이는 `bounds.max.y − AimFromTop(0.12) × unitScale` 하나로 통일, x·z 만 머리 본). 그 도구로 메뉴를 한 번 눌러 재현을 확인했다.

| 기준 | 결과 |
|---|---|
| `beautiful` 조준 높이 4.710 | **4.710** = 모델 top 5.043 − 0.12 × 2.77 (0.332) |
| 배율 5개 동일 | 2.74 / 2.99 / 2.77 / 2.88 / 2.91 — 이전 촬영과 같다 |
| 격리 0 아님 | 26 / 31 / 36 / 32 / 27 |
| 경고 | 0, 비정상 배율 경고 없음 |

**`beautiful.png` 는 md5 까지 동일했다**(`be86e3c69d4c71939d299c3a094b6f72`). 손으로 잡은 조준점과 명세 규칙이 같은 값을 내고 렌더도 결정적이라는 뜻이며, 재현 불가 빚은 이것으로 청산됐다.

**나머지 4장 교체(PR #243).** 조준 높이가 미세하게 움직여 파일이 달라졌다.

| id | 이전 조준 높이 | 새 조준 높이 | 차이 |
|---|---|---|---|
| director | 4.396 | 4.408 | +0.012 |
| reporter | 4.809 | 4.798 | −0.011 |
| swan | 4.749 | 4.706 | −0.043 |
| screening | 4.776 | 4.824 | +0.048 |

눈으로는 거의 차이가 없고 품질도 모두 좋다(swan·screening 이 약간 더 중앙에 온다). **품질이 아니라 재현성 때문에 교체했다** — 그대로 두면 저장소 사진이 도구 출력과 달라 다음에 메뉴를 누르는 사람에게 4장짜리 diff 가 생기고, 조준점을 통일한 이유가 무색해진다. 이제 저장소 사진 5장이 도구 출력과 정확히 일치한다.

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
| 1 | 슬롯 5개에 각자 사진 | **통과** — 서버가 준 순서 `beautiful`·`director`·`reporter`·`screening`·`swan` 로 5장 주입, 179.78 정사각, `preserveAspect` |
| 2 | 다 쓴 용의자 슬롯 회색·사진 흐려짐·버튼 안 눌림 | **통과** — 서버 기준 질문 0 인 `beautiful` 만 `CanvasGroup.alpha` 0.35(사진 포함 슬롯 전체), `interrogate_Button.interactable` false. 나머지 넷은 `CanvasGroup` 자체가 안 붙었다 |
| 3 | 수첩 용의자 탭 | **통과** — 서버에서 5명(한미녀·채원장·정기자·장심사·김백조), 처음 열면 첫 번째 선택, 이름·프로필·관계 표시 |
| 4 | 기존 방 탭 | **통과** — 6개 탭 배타 전환, 방 탭 5개 내용 그대로(스크롤 항목 6개씩) |
| 5 | 닫았다 다시 열기 | **통과** — `selectedIndex` 2(정기자) 유지 |
| 6 | 서버 차단 시 안내 | **통과** — "용의자 정보를 불러오지 못했습니다." 표시, 복구 후 재진입하면 재시도 성공 |
| 7 | 콘솔 | 코드 에러 **0** |

**7항목 전부 서버 끝단까지 통과했다.** 3~6번은 서버가 정상이던 첫 Play 에서, 1·2번은 아래 경위로 마지막 Play 에서 확인했다.

**1·2번이 한 번 미뤄진 경위 — Unity 가 서버에 못 닿았다.** 재촬영 직후 Play 때 `RoundState`·`SuspectManager`·`EvidenceState` 가 전부 `Request timeout` 이었다. 같은 시각 셸에서는 `http://15.165.65.99:3000/api/suspects` 가 HTTP 200(21 ms)인데 Unity 프로세스 안에서 `HttpWebRequest` 로 부르면 15 초 타임아웃이었다 — 서버가 아니라 이 PC 의 문제였다. 원인은 사용자가 밖에서 쓴 가상 어댑터(`192.168.49.1`)였고, 어댑터가 사라진 뒤에도 **Unity 프로세스가 예전 네트워크 상태를 붙들고 있었다.** 어댑터 제거·MCP 재시작으로는 풀리지 않았고 **Unity 재시작으로 해결됐다**(재시작 뒤 `api/suspects` 52 ms).

그 사이에는 서버 값 대신 슬롯 id 와 완료 상태를 직접 넣어 주입·흐림 경로만 확인해 두고, 끝단 확인은 미뤘다.

**재시작 뒤 1·2번 끝단 확인.** `RoundState.IsReady=True`, Round 1/2, Phase `Interrogating`. 마침 서버 기준 `beautiful` 의 이번 라운드 질문이 0 이라 2번 조건이 그대로 맞았다.

| 슬롯 | id | 이름 | 서버 QLeft | 사진 | CanvasGroup | 심문 버튼 | leave_Button |
|---|---|---|---|---|---|---|---|
| 0 | beautiful | 한미녀 | **0** | `beautiful` | **0.35** | **false** | 꺼짐 |
| 1 | director | 채원장 | 7 | `director` | 없음 | true | 꺼짐 |
| 2 | reporter | 정기자 | 8 | `reporter` | 없음 | true | 꺼짐 |
| 3 | screening | 장심사 | 8 | `screening` | 없음 | true | 꺼짐 |
| 4 | swan | 김백조 | 8 | `swan` | 없음 | true | 꺼짐 |

`slotSuspectIds` 가 서버 순서로 채워졌고 이름도 서버 값으로 바인딩됐다. 수첩 용의자 탭도 같은 Play 에서 다시 확인했다 — 5명 조회, 첫 용의자 자동 선택, 초상화가 교체된 `beautiful.png` 로 뜬다. **콘솔 에러 0**, 씬 변경 없음.

## 5. 변경 범위

- PR #238: `Assets/Main/Main_Scene.unity` 1개 파일, +2410 −1 (삭제 1줄은 스크롤바 `m_Size` 부동소수 끝자리 잡음)
- PR #239: `Assets/Resources/SuspectPortraits/` PNG 5 + `.meta` 5 (한미녀 교체 커밋 포함)
- PR #243: `Assets/Resources/SuspectPortraits/` PNG 4 (`.meta` 무변경)

메인 트리에 남아 있던 커밋되지 않은 변경 둘은 지시서 1장대로 처리했다. 폰트 에셋(TMP 동적 아틀라스)은 되돌렸다. `Assets/Jiho/Login.unity` 는 지시서 예상과 달리 **main 에 없는 로컬 변경**이었고(CanvasScaler `Scale With Screen Size`, 800×600 → 1920×1080), 사용자에게 물어 버리고 origin/main 판을 택했다. 사용자가 한지호에게 이미 요청해 둔 건이라 확인됐다(`Docs/203_suspect_items.md` L7).

## 6. 정리

- **원격 브랜치 삭제**: `feat/suspect-portraits`(#231), `feat/unity-222-portraits`(#238), `fix/portrait-scale`(#237), `feat/unity-222-portrait-pngs`(#239), `docs/integration-portraits`(#240), `feat/unity-222-portraits-reshoot`(#243). `fix/portrait-aim`(#242)은 브레인이 머지 때 삭제
- **로컬 브랜치 삭제**: 위와 같은 것들(모두 `origin/main` 에 포함된 것을 확인한 뒤 `-d`). 이번 라운드 브랜치는 남은 것이 없다
- **워크트리 제거**: `elastic-colden-7504ff`·`recursing-borg-2dec67`·`strange-davinci-b88fc5` 셋. 각 워크트리에 커밋되지 않은 파일이 없음을 확인한 뒤 제거했다. `git worktree remove` 는 Unity `Library` 의 긴 경로 때문에 `Filename too long` 으로 실패했고(git 등록은 해제됨), 남은 폴더는 PowerShell 긴 경로 접두어(`\\?\`)로 지운 뒤 `git worktree prune` 했다. `docs-portraits` 는 브레인 것이라 남겨 뒀다
- **작업 보드**: `set UNITY-222 INTEGRATED --role integration`
- **메인 트리**: `main` 복귀, `2684ab3` 까지 pull, 워킹트리 깨끗. Play 중 다시 생긴 TMP 폰트 아틀라스 변경은 되돌렸다(지시서 7장)

## 남은 것

- 브레인 몫: Jira UNITY-222 마감, 아래 `## 문서 영향` 반영, 다음 라운드 지시서 정리 목록에 `docs-portraits` 워크트리
- 지목 UI(UNITY-71)와 `SuspectNotebookTab.OpenFor` 연결은 범위 밖(S3 D2 주석만 남아 있다)
- 참고: **Unity 가 외부 네트워크를 붙들고 있으면 재시작이 답이다**(4장). 가상 어댑터를 쓴 뒤 게임 서버가 안 닿으면 어댑터 제거·MCP 재시작으로는 풀리지 않았다

## 문서 영향

- `Docs/201_common.md` 3장 통합 씬 표 — 수첩에 용의자 탭(`Suspects_Page`/`SuspectNotebookTab`, `NotebookManager` 배열 6개로), 용의자 선택 슬롯 `Image` 정사각·스프라이트 비움·`leave_Button` 끔
- `Docs/202_interrogation.md` 스크립트 표 — `SuspectNotebookTab` 추가, `SuspectSelectRoundGate` 에 초상화 주입, 에디터 도구 `SuspectPortraitCapture`(메뉴 2개, 스케일 적응·대상 격리·조준점 top 기준)
- `Docs/203_suspect_items.md` — 슬롯 사진 자리와 `leave_Button` 끔
- `Docs/SUMMARY.md` — 한 줄
- `Docs/Specs/Suspect_Portraits_Notebook.md` 3장 — 촬영 상수는 사람 기준값에 `unitScale` 이 곱해진다는 점, 용의자가 같은 좌표에 겹쳐 있어 격리가 필수라는 점(3-1), 조준 높이는 `bounds.max.y − 0.12 × unitScale` 하나로 통일하고 조명은 보조광 고정이라는 점(3-2) — **모두 이미 반영돼 있다**
- 초상화를 다시 찍을 일이 생기면 메뉴는 **`(보조 조명 강제)`** 를 쓴다. 저장소의 5장이 그 조건으로 찍힌 것이고, 기본 메뉴로 찍으면 전부 어두워진다
