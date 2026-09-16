# 통합 명세: 하네스 코어 이식 준비

- 대상 브랜치: `refactor/harness-core-portable`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-16
- 입력: 명세 `Docs/Harness/Harness_Core_Portable.md`(9장에 검증 결과), S2 보고서, S3 보고서
- 하네스 개편 **1단계**. S3 판정 **조건부 채택** — 조건은 전부 문서 반영이며 코드 수정은 없다

## 편집 허용 파일

- `.claude/hooks/harness_lib.py`
- `.claude/hooks/role.py`
- `.claude/hooks/session_rules.py`
- `.claude/hooks/tests/test_harness_core.py`
- `.claude/hooks/tests/test_session_rules.py`
- `.claude/harness.json`
- `.gitignore`
- `Docs/Reviews/2026-09-16_S2_HarnessCorePortable.md`
- `Docs/Reviews/2026-09-16_S3_HarnessCorePortable.md`
- `Docs/Harness/Harness_Session_Rules.md`
- `Docs/Reviews/2026-09-16_Integration_HarnessCorePortable.md` (신규)

---

## 0. 착수 조건

**메인 트리가 `main` 에 있어야 한다.** 심문 v2 통합 세션이 PR #118 머지 뒤 정리를 하고 있다. `.claude/.integration_lock` 이 남아 있거나 메인 트리 브랜치가 `main` 이 아니면 **시작하지 말고 기다린다.**

## 1. 가져올 것

### 1-1. 코드 (커밋 1건)

`claude/zen-gates-1f61aa` 의 `277567c` **[Refactor] 하네스 코어 이식 준비: 역할 데이터화 + 세션별 역할 파일**

`origin/main` 기준으로 `refactor/harness-core-portable` 을 만들고 cherry-pick 한다. S2 보고서도 이 커밋에 들어 있다.

### 1-2. S3 보고서 — 커밋되지 않았다. 반드시 회수

`.claude/worktrees/elated-almeida-20a791/Docs/Reviews/2026-09-16_S3_HarnessCorePortable.md`

훅 G7 이 S3 의 커밋을 막아 **디스크에만 있다.** 통합 브랜치로 복사해 커밋한다. **회수하기 전에는 그 워크트리를 지우지 않는다.**

---

## 2. ★ 이 통합은 자기 자신에게 즉시 적용된다

cherry-pick 하는 순간 메인 트리의 훅이 바뀌고, **이 세션의 다음 도구 호출부터 새 훅이 판정한다.**

- 역할 상태가 `.claude/.role` → `.claude/roles/<세션ID>.json` 으로 바뀐다. 옛 `.role` 은 **세션 ID 가 같을 때만** 읽힌다
- 막히면 `python .claude/hooks/role.py integration` 으로 다시 선언한다. 새 경로에 기록된다
- **`HARNESS_DISABLE` 등 해제 스위치를 스스로 켜지 않는다.** 선언으로도 풀리지 않으면 멈추고 보고한다

**다른 열린 세션**(브레인 등)은 이 통합 뒤 첫 편집에서 R0 으로 막힐 수 있다. 각 세션이 재선언하면 된다. 보고서에 적는다.

---

## 3. 검증

### 3-1. 테스트

```
python -m unittest discover -s .claude/hooks/tests
```

**76개(기존 65 + 신규 11) 통과, 실패 0** 이어야 한다. subprocess 30초 타임아웃으로 간헐 실패가 날 수 있다(S3 5회 중 2회, 매번 다른 테스트). **그 경우 한 번 더 돌리고, 두 번 연속 같은 테스트가 실패하면 멈추고 보고한다.**

### 3-2. 차단이 살아 있는가 — 메인 트리에서 직접

S3 는 워크트리에서 확인했다. **메인 트리에서 한 번 더** 아래 3건을 재현하고 차단 메시지 원문을 보고서에 붙인다.

1. 역할 미선언 상태에서 `Docs/` 편집 → **R0**
2. 통합 선언 상태에서 명세 `## 편집 허용 파일` 밖(예: `Assets/Jiho/`) 편집 → **R3** 또는 **C2**
3. `.unity` 텍스트 편집 → **C1**

**하나라도 통과해 버리면 머지하지 않는다.**

### 3-3. 세션별 역할 파일

`.claude/roles/` 에 이 세션의 파일이 생기고, `.gitignore` 에 `.claude/roles/` 가 들어갔는지 확인한다.

---

## 4. S3 채택 조건 처리

| # | 조건 | 처리 |
|---|---|---|
| 1 | `harness.json` 은 git 추적을 유지해야 한다 | **`Docs/Harness/Harness_Session_Rules.md` 에 추가한다** (5장) |
| 2 | 워크트리 위치 D-3 | 브레인이 `Harness_Core_Portable.md` 9-2 에 기록 완료. **이번엔 할 일 없음** |
| 3 | 4단계 설정 오염 | 브레인이 9-4 에 기록 완료. 4단계 명세로 넘어간다. **이번엔 할 일 없음** |
| 4 | S2 보고서 머리말의 명세 경로 | `Docs/Specs/Harness_Core_Portable.md` → **`Docs/Harness/Harness_Core_Portable.md`** 로 고친다. 폴더 재편(PR #113) 전에 쓴 보고서라 틀렸다. 아직 `main` 에 들어가기 전이라 기록 확정 전이므로 고친다 |

## 5. `Harness_Session_Rules.md` 추가 문구

적절한 절(설정 파일을 설명하는 곳)에 아래를 추가한다.

> **하네스 활성 조건 (2026-09-16).** 훅은 대상 트리에 `.claude/harness.json` 이 있을 때만 검사한다. 워크트리는 메인 트리의 설정도 본다. 따라서
> - **`.claude/harness.json` 은 git 추적 상태를 유지한다.** 빠지거나 `.gitignore` 되면 그 트리의 하네스가 경고 없이 꺼진다
> - **워크트리는 `.claude/worktrees/` 아래에만 만든다.** 메인 트리 판정(`main_tree_of()`)이 이 경로 문자열에 의존하므로, 밖에 만들면 하네스가 경고 없이 꺼진다(`Harness_Core_Portable.md` 9-2)
> - 역할 상태는 `.claude/roles/<세션ID>.json` 에 세션마다 따로 저장한다. 같은 트리를 여러 세션이 써도 덮어쓰지 않는다

그 외 문구는 고치지 않는다.

---

## 6. 커밋·PR

- 브랜치 `refactor/harness-core-portable`
- 커밋 구분: ① cherry-pick 한 코드 ② S3 보고서 회수 ③ S2 보고서 경로 정정 + `Harness_Session_Rules.md` 추가 ④ 통합 보고서
- PR 제목 `[Refactor] 하네스 코어 이식 준비: 역할 데이터화 + 세션별 역할 파일`
- 변경 범위는 **3-dot** `git diff --stat origin/main...refactor/harness-core-portable` 실측값
- **`.claude/`·`.gitignore` 가 포함되므로 Claude 머지 범위 밖이다**(`CLAUDE.md` 4절). 검증 결과를 보고하고 **사용자가 직접 머지**한다

## 7. Jira

하네스 작업은 라운드 게임 기능이 아니다. **Jira 반영 대상이 아니다.**

## 8. 문서 영향 (워크플로 6단계)

보고서 끝에 `## 문서 영향` 절을 쓴다. 예상되는 것:

- `~/.claude/CLAUDE.md` 7장 — "`<트리>/.claude/.role` 에 기록" → `roles/<세션ID>.json`. 역할 목록·라벨이 `harness.json` 에서 온다는 점. 하네스 활성 조건
- `Docs/README.md` 저장소 구조 3절 `.claude/` 표 — `.role` 행 → `roles/`
- `Docs/Harness/Harness_Guide.md` — 역할 선언·수동 복구 절차

**`~/.claude/CLAUDE.md` 는 저장소 밖이다. 통합 세션은 고치지 않는다.** 브레인이 한다.

## 9. 정리 (워크플로 7단계)

머지 확인 후.

- 워크트리 `zen-gates-1f61aa`(S2), `elated-almeida-20a791`(S3, **보고서 회수 확인 후**)
- 로컬 브랜치 `claude/zen-gates-1f61aa`, `claude/elated-almeida-20a791`, `refactor/harness-core-portable`
- 판정 규칙은 `Integration/Integration_2026-09-16_Cleanup.md` 2-1. `-D`·`--force` 금지
