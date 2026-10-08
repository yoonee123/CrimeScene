# 통합 지시: 심박수 UI 심전도 모니터 (UNITY-244)

- 대상 브랜치: **`feat/unity-244-bpm-ecg`** (PR **#360**, 검증 대상 head **`fdf101f`**) → 머지 뒤 씬 배치는 **`feat/unity-244-bpm-ecg-scene`**(이 세션이 `origin/main` 에서 만든다)
- 작성: `[브레인]` 세션 `[브레인] 심문실 라운드 이어서`, 2026-10-08
- 명세: `Docs/Specs/Bpm_Ecg_Ui.md`(6장 배치·7장 확인). S2 보고서: PR 브랜치 `Docs/Reviews/2026-10-07_S2_BpmEcg.md`(**6장 통합 메모**). S3 보고서: `Docs/Reviews/2026-10-08_S3_BpmEcg.md`(PR #368 머지)
- 미리보기: 완료(`Integration_2026-10-07_BpmEcgPreview.md`). 사용자 3층(판 크기·위치, 선 속도, 색 문턱)은 **끝났다 — 다시 부탁하지 않는다**
- Jira **UNITY-244**. 작업 보드: 착수 `INTEGRATION_READY`, 씬 PR 머지 뒤 `INTEGRATED`
- 성격: **코드 PR 머지 + 씬 배치(에디터).** 메인 트리로 `cd` 해서 작업한다. 사용자가 메인 트리에서 에디터를 연다. UnityMCP 가 세션에 안 붙으면 8080/mcp 직접 호출, **인스턴스가 CrimeScene 인지 매번 확인**
- **착수 조건**: ① UNITY-244 **VERIFIED** ② 원격 head 가 `fdf101f` ③ **메인 트리가 비어 있다** — UNITY-243 문 통합(`feat/unity-243-door-wiring`)이 `main` 으로 돌아올 때까지 기다린다(그 세션이 끝나면 브레인이 알린다)

## 0. 브레인 판단 — S3 관찰

- ① 색이 흔들림 포함 `CurrentBpm` 기준이라 95/96·124/125 근처에서 0.5초마다 오갈 수 있다 → **그대로 둔다.** 사용자가 미리보기에서 그 동작을 보고 "지금 값 그대로" 로 정했다
- ② 거의 매 프레임 `SetVerticesDirty` → **판(`BpmPanel`)에 하위 `Canvas` 를 붙인다**(아래 2장, `GraphicRaycaster` 는 붙이지 않는다). 다시 그리기를 판 안에 가둔다
- ③ `timeScale` 0 때 선·박동이 같이 멈춤 → 문제 없음

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — **에디터로만**. 심문 UI(`InterUI`) 아래 판 추가·연결, 옛 하트 상자 끄기, `SessionInfoText` 위치
- `Docs/Reviews/2026-10-08_Integration_BpmEcg.md` (보고서 — docs PR)

`.cs`·프리팹·`Server/`·팀원 폴더는 바꾸지 않는다. 씬 잡음은 hunk 단위로 뺀다.

## 1. 순서

1. `[통합]` 선언 → 착수 조건 셋 확인 → `python "$env:USERPROFILE\.claude\hooks\task_guard.py" set UNITY-244 INTEGRATION_READY --role integration`
2. 메인 트리 `main`·깨끗(`Packages/*` MCP 줄 제외) → `git pull --ff-only origin main`
3. #360 범위 확인: `git diff --stat origin/main...origin/feat/unity-244-bpm-ecg` 가 `EcgGraph.cs`(+.meta)·`Inter_UI.cs`·S2 보고서뿐인지
4. **보관 요청 — 머지 전에**: 브레인에 "UNITY-244 S2·S3 세션 보관 요청" → 회신 받고 진행. `git worktree list` 로 브랜치를 잡은 워크트리가 없는지(S2 `optimistic-edison-b96d55` 가 잡고 있으면 G-wt 가 막는다)
5. 채팅에 검증 결과(S3 판정·해시, diff 범위) 보고 → **사용자가 이 세션 채팅에서 직접 승인** → `gh pr merge 360 --merge --delete-branch --admin` → `git pull --ff-only origin main`
6. `git switch -c feat/unity-244-bpm-ecg-scene` → 에디터 컴파일 에러 0 → 2장 → 3장 → 4장

## 2. 씬 배치 — 미리보기에서 사용자가 확정한 값 그대로

| 대상 | 값 |
|---|---|
| `BpmPanel` 부모 | **`InterUI` 캔버스 루트 바로 아래**(`InterPanel` 아래가 아니다 — `InterPanel` 이 화면보다 크고 중심이 −129 어긋나 오른쪽 위 앵커가 화면 밖이다) |
| `BpmPanel` RectTransform | 앵커·피벗 (1,1), anchoredPosition (−20, −90), 크기 260×100 |
| `BpmPanel` 그림 | `Image` UISprite(Sliced) `#0F2433` + `Outline` `#4FB3D9` 1.5px |
| `BpmPanel` 하위 Canvas | `Canvas` 추가(overrideSorting 끔), `GraphicRaycaster` 없음 — 0장 ② |
| `Ecg` | 왼쪽 65%, 안쪽 여백 8, `EcgGraph`(기본값 그대로: `sampleCount` 200·`scrollSpeed` 100), raycastTarget 끔 |
| `Number` | TMP 40 굵게, 오른쪽 정렬, LiberationSans SDF(또는 기존 폰트), 저장 글자 `70` |
| `Label` | TMP 14, `#9FC7D8`, "BPM" |
| `Inter_UI` 연결 | `bpmPanel`=BpmPanel, `bpmText`=Number, `ecgGraph`=Ecg, `bpmLabelText`=Label, **`bpmIcon` 비움**. 문턱 `bpmWarnThreshold` 0.4·`bpmDangerThreshold` 0.75 기본값 |
| 옛 하트 상자 | 옛 `BpmPanel/Panel`(검은 배경·하트) — **끈다**(지우지 않는다. 다른 참조가 없으면 보고서에 "지워도 됨" 으로 적는다) |
| `SessionInfoText` | `InterPanel` 에 둔 채 판 아래 8px, 오른쪽 정렬, 360×40, 글자 크기 30 그대로 |

판 이름이 기존 `BpmPanel` 과 겹치면 기존 것을 `BpmPanel_Old` 로 바꾸고 새 판을 `BpmPanel` 로 한다.

## 3. 확인 (명세 7장 — 저장된 씬으로 한 번 더)

키 입력 대신 메서드 직접 호출이면 그렇게 적는다. 실서버 `/use` 금지.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 심문 시작 | 오른쪽 위에 판, 선이 흐른다 |
| 2 | 긴장도 30·60·90 (`UpdateBPM` 직접) | 초록 → 주황 → 빨강, 박동 빨라짐 |
| 3 | 돌려보내기 → 다시 앉기 | 판 숨김 → 다시 뜨고 선 새로 시작 |
| 4 | 겹침 | 용의자 얼굴·버튼·아이템 창·남은 질문 줄과 안 겹침(쉬는 시간 화면이 덮는 것은 정상) |
| 5 | 문 열림과 함께 | UNITY-243 문이 같은 화면에서 여닫혀도 판·선 정상 |
| 6 | 콘솔 | 이번 작업 에러 0 (`SuspectManager.cs:243` 서버 응답 에러는 범위 밖 — 나오면 적기만) |

스크린샷 `Temp/Shots/BpmEcgIntegration/` — 이름표를 붙여 한 장으로. 3층 사용자 부탁은 **없다**.

## 4. git

- 범위: `Assets/Main/Main_Scene.unity` 만(잡음 hunk 제외). `Packages/*`·`.vscode/`·`ProjectSettings/` 는 담지 않는다
- 커밋 `[Design] 심박수 심전도 판 씬 배치 (UNITY-244)`, PR `--base main`, 본문 템플릿 형식
- **`Assets/Main/` 이 섞이므로 사용자가 에디터에서 확인하고 직접 머지한다**(`merge_deny`). 채팅에 범위를 보고하고 머지를 부탁한다
- 머지 뒤 `git switch main` → `git pull --ff-only origin main` → `task_guard.py set UNITY-244 INTEGRATED --role integration`

**차단을 만났을 때**: 분류기가 "명령이 복잡해 워크트리 안에 머무는지 확인할 수 없다" 며 묶은 명령을 막으면 하나씩 나눠 실행은 된다. 그 밖의 차단은 우회하지 말고 멈춰서 정확한 문구를 보고한다. **`Server/` 는 건드리지 않는다**(한지호 작업 중).

## 5. 보고서

`Docs/Reviews/2026-10-08_Integration_BpmEcg.md` — 머지한 PR 번호·해시, 2장 실제 값, 3장 표, 스크린샷 경로, 옛 하트 상자 처리.

`## 문서 영향`:
- `Docs/202_interrogation.md` — 심박수 표시 "하트 + `{n} bpm`" → "심전도 선(`EcgGraph`) + 숫자 + 'BPM', 진행도 초록·주황·빨강(96·125 bpm)", `Inter_UI` 필드(`ecgGraph`·`bpmLabelText`·문턱), 씬 위치(InterUI 루트 오른쪽 위)
- `Docs/SUMMARY.md` — 심문 UI 구현 상태
- `Docs/Specs/Bpm_Ecg_Ui.md` — ⚠ 값 확정(판 260×100·(−20,−90), `scrollSpeed` 100, 문턱 0.4·0.75 — 사용자 2026-10-08)

Jira 반영용: **UNITY-244** — 완료 전이는 브레인.

## 6. 정리 (지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다)

| 대상 | 조건 |
|---|---|
| 워크트리 `.claude/worktrees/optimistic-edison-b96d55`(UNITY-244 S2), 로컬 브랜치 `feat/unity-244-bpm-ecg`·`claude/optimistic-edison-b96d55` | S2 보관 뒤. 원격은 #360 머지 때 삭제 |
| UNITY-244 S3 워크트리(`silly-euclid-454f40` 로 보임)·`claude/*` 브랜치 | S3 보관 뒤. 이름은 브레인 회신에 |
| 원격 브랜치 `feat/unity-244-bpm-ecg-scene` | 머지 때 삭제 |

**지우지 않는 것**: 이 세션의 cwd(`gracious-allen-502d40`), `docs-interrogation-room`(브레인), UNITY-243 통합 세션 cwd(`objective-shtern-e92bed`).

삭제가 실패하면 경로를 모아 사용자에게 수동 삭제를 요청한다.
