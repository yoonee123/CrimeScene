# 통합 명세: 라운드 3 — 기립 미끄러짐 수정 및 잔여 정리 (2026-09-10)

- 작성: `[브레인] CrimeScene` 세션
- 대상 세션: `[통합] CrimeScene 라운드 3` (메인 작업 트리 `C:\Unity\Workspace\CrimeScene`, Unity 에디터·MCP 연결. 워크트리 아님)
- 규칙: `CLAUDE.md` 2장 통합 세션, 6-6 Git·PR, 6-7 MCP. **아래 확정 사항만 입력으로 쓴다.** 원 명세 `Docs/Specs/Round3_Cleanup.md`, 검증 보고서 `Docs/Reviews/2026-09-10_S3_round3_review.md` (c)절.
- 머지는 하지 않는다. PR 까지만.
- **진행 상태 (2026-09-11)**: 통합 완료. PR #62 (`fix/round3-standup-cleanup`, 9a29489) 머지 대기. 시나리오 1~4 통과, 걷기 시작 2.316s. 보고서 `Docs/Reviews/2026-09-10_Integration_round3.md`.

---

## 1. 확정 사항

| # | 사실 |
|---|---|
| 1 | 채택 코드: S2 워크트리 `C:\Unity\Workspace\CrimeScene\.claude\worktrees\keen-franklin-417720` (origin/main `f17a2e0` 기준, 미커밋). 변경은 `Assets/Jeong/Scripts` 4개 (`SuspectEntrance.cs`, `Inter_UI.cs`, `ChatManager.cs`, `Inter_Manager.cs`), +32/−15. S3 합본 워크트리 `elegant-wescoff-b0d63e` 에서 같은 패치로 컴파일 error 0 / warning 0. |
| 2 | S3 권고: **그대로 채택, 코드 재작업 없음.** 🔴·🟠 없음. 🟡 2건(b-2 폴백 오발동 저확률, b-6 비활성 시 플래그 잔존)은 이월. |
| 3 | **씬·프리팹·인스펙터·애니메이션 컨트롤러 변경 없음.** 새 필드 `sitToStandStateName` 은 기본값 "Sit to Stand" 로 동작한다. 에디터에서 `Main_Scene`·`Suspect.prefab` 을 **저장하지 않는다** (직렬화 줄 6곳이 추가되는 diff 노이즈). |
| 4 | 브랜치 `fix/round3-standup-cleanup`, origin/main(`f17a2e0`) 에서 분기. 커밋 1개, PR 1개. 문서는 넣지 않는다 (브레인 docs PR 별도). |
| 5 | 메인 트리는 현재 `feat/round2-suspect-binding-uifocus`(머지 완료된 브랜치) 에 있다. 새 브랜치로 옮긴 뒤 작업한다. |

---

## 2. 작업 순서

### 2-1. 메인 트리 준비

```bash
cd C:\Unity\Workspace\CrimeScene
git status --short        # 추적 파일 변경이 있으면 중단·보고. 미추적 Docs/Reviews/2026-09-10_Integration_round2.md 가 남아 있으면 삭제해도 됨 (이미 main 에 있음)
git fetch origin
git switch -c fix/round3-standup-cleanup origin/main
```

### 2-2. 패치 적용

```bash
git -C .claude/worktrees/keen-franklin-417720 diff -- Assets/Jeong/Scripts | git apply
git status --short        # M 4개만: SuspectEntrance.cs, Inter_UI.cs, ChatManager.cs, Inter_Manager.cs
```

### 2-3. 컴파일 확인 (MCP)

`set_active_instance` CrimeScene → `refresh_unity` → `read_console` error 0. 씬을 저장하지 않는다.

### 2-4. Play Mode 확인 (MCP)

요령은 라운드 2 와 같다 (`Application.runInBackground = true`, `Inter_Manager.StartInterrogation()`, `interrogate_Button.onClick.Invoke()`, `CloseButton.onClick.Invoke()`).

| # | 시나리오 | 기대 |
|---|---|---|
| 1 | E → `swan` → 질문 1회 → 닫기. 닫기 직후부터 0.1s 간격으로 `Sit to Stand` 상태·`isWalking`·위치를 샘플링 (통합 보고서 라운드 2 의 4장 방식) | **`isWalking=true` 첫 샘플이 닫기 후 ≥ 1.9s** (계산값 ≈ 2.27s), 그 전까지 이동량 0. "기립 전이가 없어 … 강제 전이" 로그 없음. `standUpTimeout` 경고 없음 |
| 2 | 심문 진입 → 패널 표시 직후 입력창 포커스, 커서 보임 → 닫기 → 종료 후 커서 잠김·이동 가능 | 라운드 2 와 동일 (B-2 회귀 없음) |
| 3 | 질문 전송 직후 닫기 → 응답 도착 시각 기록 | 닫기 후 ≈2.3s 이전 도착이면 로그 없음(정상), 이후면 "착석 상태가 아니어서" 또는 "바인딩된 용의자가 없어" 중 하나. 어느 경우든 종료 후 `bpmText` 가 변하지 않음 (BPM 코루틴 재시작 없음) |
| 4 | 종료 후 `UIFocus.Count == 0`. 심문 도중 Play 정지 시 `[Inter_Manager] 심문 진행 중 비활성화` 경고 1회는 정상 | |

### 2-5. 커밋·PR

- `git diff --stat origin/main` 은 `Assets/Jeong/Scripts` 4개 파일만. 씬·프리팹·`.vscode/`·`ProjectSettings/` 가 섞이면 `git checkout --`.
- 커밋 첫 줄: `[Fix] 용의자 기립 미끄러짐 수정 및 심문 잔여 정리 (커서 단일 소유, BPM·감정 가드, UIFocus 해제)`. 본문에 항목 B-8/B-7/B-2/B-3/B-4/B-6/B-9 한 줄씩과 Play Mode 결과.
- `gh pr create --base main`, 템플릿 형식. "주의 사항" 에 씬 무변경과 🟡 이월 2건.
- PR 번호와 시나리오 1 의 측정값(걷기 시작 시각)을 브레인에 보고. 보고서는 `Docs/Reviews/2026-09-10_Integration_round3.md` 로 남기되 커밋하지 않는다 (브레인이 docs PR 에 넣는다).

---

## 3. 이번에 하지 않는 것

- 🟡 b-2 (폴백 조건에서 `sitToStandStateName` 제외), b-6 (비활성 시 코루틴·플래그 정리) — 다음 정리 라운드.
- 팀 전달: Sleepyeon `CanvasMouseController` → `UIFocus` 이관, Jiho `fire extinguisher` 아이콘 경고.

---

## 4. 워크트리 정리 (PR 생성 후, 사용자 확인 후)

`keen-franklin-417720`, `elegant-wescoff-b0d63e` 는 브랜치에 커밋된 것이 없으니 WIP 커밋 보존 후 `git worktree remove`. 문서 워크트리 `docs-round3` 는 docs PR 머지 전까지 유지.
