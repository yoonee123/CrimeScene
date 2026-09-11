# 통합 명세: 라운드 4 — 긴장도 초기화 디버그 버튼 (2026-09-11)

- 작성: `[브레인] CrimeScene` 세션
- 대상 세션: `[통합] CrimeScene 라운드 4` (메인 작업 트리 `C:\Unity\Workspace\CrimeScene`, Unity 에디터·MCP 연결. 워크트리 아님)
- 규칙: `CLAUDE.md` 2장 통합 세션, 6-6 Git·PR, 6-7 MCP. **아래 확정 사항만 입력으로 쓴다.** 원 명세 `Docs/Specs/Round4_TensionReset.md`, 검증 보고서 `Docs/Reviews/2026-09-11_S3_round4_review.md` (c)절.
- 머지는 하지 않는다. PR 까지만.
- **진행 상태 (2026-09-11)**: 통합 완료. PR #65 (`feat/round4-tension-reset`, 6a3a318) 머지 대기. 시나리오 1~4 통과. 편차 2건: S2 워크트리가 브랜치에 커밋돼 있어 `git diff origin/main HEAD` 로 적용; 라벨 길이 때문에 버튼 폭 300px. 보고서 `Docs/Reviews/2026-09-11_Integration_round4.md`.

---

## 1. 확정 사항

| # | 사실 |
|---|---|
| 1 | 채택 코드: S2 워크트리 `C:\Unity\Workspace\CrimeScene\.claude\worktrees\heuristic-satoshi-cc81de` (origin/main `41f2deb` 기준, 미커밋). 변경 `Assets/Jeong/Scripts/ChatManager.cs` (+141), `Inter_UI.cs` (+13). S3 워크트리 `peaceful-curie-154e28` 에서 에디터 조건·릴리스 조건 컴파일 모두 error 0 / warning 0. |
| 2 | S3 권고: **그대로 채택, 코드 재작업 없음.** 🟡 4건은 이월 (4장). |
| 3 | 씬 작업 필요: `InterPanel` 아래 버튼 추가와 인스펙터 연결 2건 (2-4). **프리팹은 수정하지 않는다** — `ChatManager` 는 `GameManager` 아래 `Assets/Jiho/Prefabs/ChatManager.prefab` 인스턴스이지만, 버튼 OnClick 은 씬 Button 에 저장되므로 프리팹을 건드리지 않고 연결된다. 씬 diff 에 프리팹 변경이 섞이면 안 된다. |
| 4 | 브랜치 `feat/round4-tension-reset`, origin/main 최신에서 분기. 커밋 1개, PR 1개. 문서는 넣지 않는다 (브레인 PR #64). |
| 5 | 서버 `http://15.165.65.99:3000` 이 살아 있어야 Play Mode 시나리오가 성립한다. 죽어 있으면 시나리오 1 대신 "실패 경로(경고 로그, 로컬 불변)" 만 확인하고 그 사실을 보고한다. |

---

## 2. 작업 순서

### 2-1. 메인 트리 준비

```bash
cd C:\Unity\Workspace\CrimeScene
git status --short        # 추적 파일 변경이 없어야 함. 미추적 Docs/Reviews/2026-09-11_S3_round4_review.md 사본은 S3 세션이 남긴 것으로, 같은 파일이 이미 브레인 PR #64 에 있으므로 삭제한다 (커밋하지 않는다)
git fetch origin
git switch -c feat/round4-tension-reset origin/main
```

### 2-2. 패치 적용

```bash
git -C .claude/worktrees/heuristic-satoshi-cc81de diff -- Assets/Jeong/Scripts | git apply
git status --short        # M 2개만: ChatManager.cs, Inter_UI.cs
```

### 2-3. 컴파일 확인 (MCP)

`set_active_instance` CrimeScene → `refresh_unity` → `read_console` error 0.

### 2-4. 씬 작업 (`Assets/Main/Main_Scene.unity`)

| 항목 | 내용 |
|---|---|
| 버튼 | `InterPanel` 아래 `CloseButton` 을 복제해 `ResetTensionButton` 으로 이름 변경, 옆에 배치. TMP 텍스트 "긴장도 초기화 (디버그)". 크기·스타일은 `CloseButton` 과 동일 |
| OnClick | 기존 복제된 리스너(`Inter_UI.OnClickClose`)를 **제거**하고 `GameManager/ChatManager` 의 `ChatManager.ResetTension` 을 연결 |
| `InterUI` 의 `Inter_UI.resetTensionButton` | ← `ResetTensionButton` (S3 🟡-4: 미연결이면 릴리스에서 버튼이 노출되므로 필수) |
| 저장 | 씬만 저장. `git status` 에 `Assets/Jiho/Prefabs/ChatManager.prefab` 이 나타나면 되돌린다 |

인스펙터 편집은 MCP 도구로 하고 씬 YAML 을 직접 편집하지 않는다.

### 2-5. Play Mode 확인 (MCP)

요령은 이전 라운드와 같다. 버튼 클릭은 `ResetTensionButton` 의 `onClick.Invoke()` 로 대신한다.

| # | 시나리오 | 기대 |
|---|---|---|
| 1 | E → `swan` → 질문 2회 (BPM > 75 확인) → 초기화 버튼 | 클라이언트 로그 `[긴장도 초기화 요청] suspect_id=swan` → `긴장도 초기화: swan -> 10`. 말풍선 0개, 첨부 해제, `bpmText` 65~75. 이어서 질문 1회 → 응답 `tension` ≤ 30 (10 + 점수) |
| 2 | 초기화 직후 `director` 선택 → 질문 1회 → `swan` 재선택 | director 대화는 정상, swan 말풍선 0개 유지 (기록 삭제 확인) |
| 3 | 질문 전송 직후(응답 전) 버튼 | `응답 대기 중이라 긴장도 초기화를 건너뜁니다` 로그, 서버 요청 없음, 이후 응답은 정상 표시 |
| 4 | 관찰 | `OnTensionReset` 발행 1회(시나리오 1), 콘솔 error 0, 새 warning 0. 릴리스 동작(버튼 숨김)은 코드 리뷰로 갈음 |

서버 콘솔을 볼 수 있으면 `용의자 [swan] 긴장도가 10으로 초기화` 도 기록한다.

### 2-6. 커밋·PR

- `git diff --stat origin/main` 은 `Assets/Jeong/Scripts` 2개 + `Assets/Main/Main_Scene.unity` 만. 프리팹·`.vscode/`·`ProjectSettings/` 가 섞이면 `git checkout --`. 씬 diff 가 크면 라운드 2 처럼 정규화 비교로 실제 변경 필드 수를 PR 본문에 적는다.
- 커밋 첫 줄: `[Feat] 긴장도(심박수) 초기화 디버그 버튼 추가`. 본문에 파일별 요약, 씬 연결 3건, Play Mode 결과.
- `gh pr create --base main`, 템플릿 형식. "주의 사항" 에 디버그 전용(릴리스 숨김)과 서버 전체 초기화 위험(팀 전달), 🟡 이월 4건.
- PR 번호와 시나리오 결과를 브레인에 보고. 보고서 `Docs/Reviews/2026-09-11_Integration_round4.md` 는 커밋하지 않고 남긴다 (브레인 docs PR).

---

## 3. 워크트리 정리 (PR 생성 후, 사용자 확인 후)

`heuristic-satoshi-cc81de`, `peaceful-curie-154e28` 제거. `docs-round4` 는 PR #64 머지 전까지 유지.

---

## 4. 이월 (S3 🟡, 다음 정리 라운드)

| # | 내용 |
|---|---|
| r4-1 | 초기화 요청 중 채팅 전송 시 역방향 경합 (질문 기록만 유실). `isResetting` 이면 `OnClickSend` 거부 검토 |
| r4-2 | 2xx + `success=false` 실패 로그에 서버 `message` 포함 |
| r4-3 | 빈 ID 가드가 공백·미등록 ID 를 거르지 않음 — 서버 400 처리 권고와 함께 |
| r4-4 | `Inter_UI.resetTensionButton` 미연결 시 릴리스 노출 — 통합에서 연결하므로 해소, 규칙만 기록 |
| 팀 전달 | 서버: `suspect_id` 빈 값 → 전체 초기화 대신 400 (`206_server.md`) |
