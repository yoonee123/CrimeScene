# 통합 보고: 심박수 UI 심전도 모니터 (UNITY-244)

- 작성: `[통합]` 세션 `[통합] 심박수 심전도 UI 미리보기 (UNITY-244)`, 2026-10-08
- 입력: `Docs/Integration/Integration_2026-10-08_BpmEcg.md`
- 작업 보드: `INTEGRATION_READY` → `INTEGRATED`

## 1. 머지한 PR

| PR | 내용 | 머지 | 머지한 사람 |
|---|---|---|---|
| #360 | 코드 — `EcgGraph.cs`(+.meta)·`Inter_UI.cs`·S2 보고서. S3 통과 head `fdf101f` | `6debde6` | 통합 세션(사용자 채팅 승인) |
| #371 | 씬 배치 — `Assets/Main/Main_Scene.unity` 만, 커밋 `301dee5` | `4350994` | 사용자(`merge_deny`) |

#360 범위: `git diff --stat origin/main...origin/feat/unity-244-bpm-ecg` = 4파일 +403/−15, 충돌 없음. 머지 전 S2·S3 세션은 브레인이 보관(G-wt 해소 확인).

## 2. 씬 배치 실제 값

| 대상 | 값 |
|---|---|
| `BpmPanel` 부모 | `InterUI` 캔버스 루트 바로 아래(마지막 자식) |
| `BpmPanel` RectTransform | 앵커·피벗 (1,1), anchoredPosition (−20, −90), 260×100 |
| `BpmPanel` 그림 | `Image` 내장 UISprite(Sliced) `#0F2433`, `Outline` `#4FB3D9` effectDistance (1.5, −1.5) |
| `BpmPanel` 하위 Canvas | 있음, overrideSorting 끔, `GraphicRaycaster` 없음 |
| `Ecg` | 앵커 (0,0)~(0.65,1), offsetMin (8,8)·offsetMax (−4,−8), `EcgGraph` 기본값(`sampleCount` 200·`scrollSpeed` 100), raycastTarget 끔 |
| `Number` | 앵커 (0.65,0.35)~(1,1), 오른쪽 여백 10, TMP 40 굵게, 아래·오른쪽 정렬, LiberationSans SDF, 저장 글자 `70` |
| `Label` | 앵커 (0.65,0)~(1,0.35), TMP 14 `#9FC7D8`, 위·오른쪽 정렬, "BPM" |
| `Inter_UI` 연결 | `bpmPanel`=BpmPanel, `bpmText`=Number, `ecgGraph`=Ecg, `bpmLabelText`=Label, `bpmIcon` 비움. 문턱 0.4·0.75 기본값 |
| 옛 판 | 이름 `BpmPanel` → `BpmPanel_Old`(투명 래퍼, 켜 둠), 하트 상자 `BpmPanel_Old/Panel` 끔 |
| `SessionInfoText` | `InterPanel` 에 둔 채 피벗 (1,1), anchoredPosition (1069, 342), 360×40, 위·오른쪽 정렬, 글자 크기 30 그대로 — 판 아래 8px |

**옛 하트 상자 처리**: 씬 전체 참조를 조사한 결과, 옛 `BpmPanel`·`Panel`·하트 `Image`·`Text (TMP)` 를 가리키는 것은 `Inter_UI` 의 세 칸(이번에 새 판으로 바꿈)과 부모 계층뿐이었다. **지워도 됨.**

**씬 잡음(커밋에서 뺌)**: 용의자 `SuspectEntrance.hideWhileIdle` 직렬화 5곳, 스크롤바 `m_Value` 2곳, 심문실 프리팹 인스턴스의 URP `UniversalAdditionalLightData` 자동 추가 3개. 저장한 뒤 hunk 단위(`git apply --cached`)로 10개 덩어리만 담았다.

## 3. 확인 (저장된 씬, 에디터 Play)

키 입력 대신 메서드 직접 호출: `Inter_Manager.StartInterrogation`, 용의자 선택 버튼·돌려보내기 버튼 `onClick.Invoke`, `Inter_UI.UpdateBPM`. 실서버 `/use` 호출 없음. 게임 창 940×529(16:9).

| # | 확인 | 결과 |
|---|---|---|
| 1 | 심문 시작 | 통과. 착석 → 용의자(beautiful)가 문으로 입장·착석 → 오른쪽 위에 판, 선 흐름(71) |
| 2 | 긴장도 30·60·90 | 통과. 82 초록 · 105 주황 · 141 빨강, 박동 빨라짐 |
| 3 | 돌려보내기 → 다시 앉기 | 통과. 판 숨김 → 다른 용의자(slot 2) 착석 뒤 다시 뜨고 선이 평평하게 새로 시작(70) |
| 4 | 겹침 | 통과. 디버그·돌려보내기 버튼, 아이템 창, 남은 질문 줄과 사각형 겹침 없음. 쉬는 시간 화면(RoundUI 정렬 20, 전체 화면)이 덮는 것은 정상 |
| 5 | 문 열림과 함께 | 통과. 한 Play 안에서 문 Open/Close 4번(입장·퇴장·재입장) 동안 판 표시·숨김이 착석 흐름대로, 선·숫자 정상 |
| 6 | 콘솔 | 에러 0 |

하위 Canvas 런타임 확인: `Canvas` 있음, overrideSorting 끔, `GraphicRaycaster` 없음.

스크린샷: 메인 트리 `Temp/Shots/BpmEcgIntegration/` — 한 장 요약 `BpmEcgIntegration_sheet.png`, 원본 `01_start`·`02_t30`·`03_t60`·`04_t90`·`05_resit`. (⑤ 에서 남은 질문 줄이 비어 있는 것은 재착석 직후 서버 응답 전이라 정상.) 미리보기 때 것은 `Temp/Shots/BpmEcgPreview/`.

3층 사용자 확인: 없음(미리보기 2026-10-08 에서 끝남 — 판 크기·위치, 선 속도, 색 문턱 모두 "지금 값 그대로").

## 4. 정리

| 대상 | 결과 |
|---|---|
| 워크트리 `optimistic-edison-b96d55`(S2) | 제거. 직전 확인: detached `fdf101f`, 커밋 안 된 파일 없음, 열린 세션 없음 |
| 워크트리 `silly-euclid-454f40`(S3) | 제거. 직전 확인: detached `e084dbb`, 커밋 안 된 파일 없음, 열린 세션 없음 |
| 로컬 브랜치 `claude/optimistic-edison-b96d55`·`claude/silly-euclid-454f40`·`feat/unity-244-bpm-ecg-scene` | 삭제(`-d`). `feat/unity-244-bpm-ecg` 로컬은 없었음 |
| 원격 `feat/unity-244-bpm-ecg` | #360 머지 때 삭제 |
| 원격 `feat/unity-244-bpm-ecg-scene` | 수동 삭제(#371 은 사용자가 머지) |

남긴 것: 이 세션 cwd `gracious-allen-502d40`, `docs-interrogation-room`(브레인), `objective-shtern-e92bed`(UNITY-243 통합 세션). 메인 트리는 `main`(`4350994`), `git status` 는 MCP 줄(`Packages/manifest.json`·`packages-lock.json`)뿐.

## 문서 영향

- `Docs/202_interrogation.md` — 심박수 표시 "하트 + `{n} bpm`" → "심전도 선(`EcgGraph`) + 숫자 + 'BPM', 진행도 초록·주황·빨강(96·125 bpm)". `Inter_UI` 필드에 `ecgGraph`·`bpmLabelText`·`bpmColorMin/Max`·`bpmWarnThreshold`·`bpmDangerThreshold`·세 색 추가. 씬 위치는 `InterUI` 캔버스 루트 오른쪽 위(−20,−90) 260×100, 남은 질문 줄은 그 아래
- `Docs/SUMMARY.md` — 심문 UI 구현 상태에 심전도 모니터 반영(UNITY-244 INTEGRATED)
- `Docs/Specs/Bpm_Ecg_Ui.md` — ⚠ 값 확정: 판 260×100·(−20,−90), `scrollSpeed` 100(`sampleCount` 200, 2초 분량), 문턱 0.4·0.75(96·125 bpm) — 사용자 2026-10-08
- `Docs/201_common.md` — 통합 씬 구성에 `InterPanel` 이 화면보다 크고 중심이 −129 어긋나 있어 그 오른쪽 위 앵커가 화면 밖이라는 사실이 있으면 적을 것(이번 판을 `InterUI` 루트에 붙인 이유)

Jira 반영용: **UNITY-244** — 완료 전이는 브레인.
