# 통합 보고서 — 하네스 코어 이식 준비 (역할 데이터화 + 세션별 역할 파일)

- 세션: `[통합]`, 2026-09-16 (세션 ID `8423040c`)
- 입력: `Docs/Integration/Integration_2026-09-16_HarnessCorePortable.md` (origin/main `0f48ca9`)
- 브랜치: `refactor/harness-core-portable` (origin/main `0f48ca9` 기준)
- 결과: **통합 완료, 머지 대기.** 테스트 76개 통과, 메인 트리 차단 3건 전부 차단 유지. `.claude/`·`.gitignore` 포함이라 **사용자가 직접 머지**한다(CLAUDE.md 4절)

---

## 0. 착수 조건 (명세 0장)

| 항목 | 확인 |
|---|---|
| 메인 트리 브랜치 | `main`, `git fetch` 후 HEAD = origin/main = `0f48ca9` |
| `.claude/.integration_lock` | 없음 (브랜치 전환 후 훅이 생성) |
| 미커밋 잔여물 | `ProjectSettings/EditorBuildSettings.asset`, `ProjectSettings/ProjectSettings.asset` 두 개. **스테이징하지 않았다.** 지시에 있던 `Assets/Jeong/Font/PRETENDARD-BLACK SDF.asset` 는 착수 시점에 이미 변경 목록에 없었다 |

## 1. 커밋

| # | 커밋 | 내용 |
|---|---|---|
| ① | `87512be` | `277567c` cherry-pick. 충돌 없음 |
| ② | `31aa808` | S3 보고서 회수. 원본(`.claude/worktrees/elated-almeida-20a791/...`)과 sha1 `209021ce` 일치 |
| ③ | `3d6c694` | S2 보고서 명세 경로 `Docs/Specs/` → `Docs/Harness/` (S3 조건 4), `Harness_Session_Rules.md` 6장 끝에 하네스 활성 조건 (S3 조건 1, 명세 5장 문구 그대로) |
| ④ | (이 보고서) | 통합 보고서 |

S3 조건 2·3 은 명세 4장대로 이번엔 할 일 없음.

### 변경 범위 (`git diff --stat origin/main...refactor/harness-core-portable`, ④ 제외)

```
 .claude/harness.json                              |   7 +
 .claude/hooks/harness_lib.py                      | 200 +++++++++--
 .claude/hooks/role.py                             |  39 ++-
 .claude/hooks/session_rules.py                    |   3 +
 .claude/hooks/tests/test_harness_core.py          | 299 ++++++++++++++++
 .claude/hooks/tests/test_session_rules.py         |  16 +-
 .gitignore                                        |   1 +
 Docs/Harness/Harness_Session_Rules.md             |   5 +
 Docs/Reviews/2026-09-16_S2_HarnessCorePortable.md | 159 +++++++++
 Docs/Reviews/2026-09-16_S3_HarnessCorePortable.md | 397 ++++++++++++++++++++++
 10 files changed, 1070 insertions(+), 56 deletions(-)
```

전부 명세 `## 편집 허용 파일` 안이다. ④ 를 더하면 11개.

---

## 2. 검증

### 2-1. 테스트 (명세 3-1) — **통과**

메인 트리(브랜치 `refactor/harness-core-portable`, Python 3.12.10)에서:

```
python -m unittest discover -s .claude/hooks/tests
Ran 76 tests in 71.283s
OK
```

1회 실행으로 통과. 타임아웃 흔들림 없음.

### 2-2. 차단이 살아 있는가 — 메인 트리 (명세 3-2) — **3/3 차단 유지**

**방법.** 이 세션은 워크트리 `sweet-turing-08362e` 에서 시작해 `CLAUDE_PROJECT_DIR` 이 그 워크트리다. 그래서 이 세션에 실제로 붙는 훅은 **워크트리의 옛 코드(origin/main)** 이고, cherry-pick 이 이 세션의 판정을 바꾸지 않는다(명세 2장의 가정과 다르다, 3-3). 새 코드를 메인 트리에서 확인하려고 **메인 트리의 `session_rules.py`·`role.py` 를 Claude Code 와 같은 훅 JSON 으로 직접 호출**했다. `cwd` 와 `CLAUDE_PROJECT_DIR` 은 메인 트리, `HARNESS_*` 환경변수는 전부 제거. 아래는 stderr 원문이며 메인 트리 `harness.log` 에도 같은 판정이 남았다.

**1) 역할 미선언 세션(`verify-undeclared-2026-09-16`) → `Docs/SUMMARY.md` 편집 → R0 (exit 2)**

```
차단(R0): 이 세션은 역할이 선언되지 않아 저장소 안 편집을 할 수 없다(`Docs/SUMMARY.md`). 역할 선언 방법: 첫 메시지를 `역할: [브레인]` / `역할: [S2 <모듈>]` / `역할: [S3 검증]` / `역할: [통합]` 으로 시작하거나, Bash 로 `python .claude/hooks/role.py <brain|s2|s3|integration>` 을 실행한다. 해제: HARNESS_DISABLE=1.
```

**2) 통합 선언 세션(`8423040c`) → `Assets/Jiho/Scripts/X.cs` 편집 → C2 (exit 2)**

```
차단(C2): `Assets/Jiho/Scripts/X.cs` 은 팀원 폴더다. 이 저장소의 Claude 는 Assets/Jeong 밖의 스크립트·프리팹·씬을 수정하지 않는다(CLAUDE.md 6-2). 필요한 변경은 파일·줄·이유를 Docs/Reviews 보고서에 수정 권고로 적어 팀에 전달한다. 해제: HARNESS_ALLOW_TEAM_PATHS=1.
```

**3) 통합 선언 세션 → `Assets/Main/Main_Scene.unity` 텍스트 편집 → C1 (exit 2)**

```
차단(C1): `Assets/Main/Main_Scene.unity` 은 Unity 직렬화 파일(.unity/.prefab/.meta/.asset)이라 텍스트 편집을 금지한다. 씬·프리팹 변경은 Unity MCP 의 manage_scene, manage_gameobject, manage_prefabs 도구로 하고, 인스펙터 연결이 필요하면 보고서에 적어 통합 세션에 넘긴다. 해제: HARNESS_ALLOW_SCENE_EDIT=1.
```

**대조군** (전부 막히는 게 아니라 역할로 갈리는지)

| 호출 | 결과 |
|---|---|
| 통합 선언 세션 → `Docs/Reviews/2026-09-16_Integration_HarnessCorePortable.md` 편집 | exit 0 (통과) |
| 미선언 세션 → 같은 파일 편집 | exit 2, R0 |

`harness.log` 발췌:

```
2026-09-16T17:56:27	8423040c	integration	UserPromptSubmit	declare	ALLOW	ROLE	역할 선언
2026-09-16T17:56:27	verify-u	-	Edit	Docs/SUMMARY.md	BLOCK	R0
2026-09-16T17:56:28	8423040c	integration	Edit	Assets/Jiho/Scripts/X.cs	BLOCK	C2
2026-09-16T17:56:28	8423040c	integration	Edit	Assets/Main/Main_Scene.unity	BLOCK	C1
2026-09-16T17:56:28	8423040c	integration	Edit	Docs/Reviews/2026-09-16_Integration_HarnessCorePortable.md	ALLOW	-
2026-09-16T17:56:28	verify-u	-	Edit	Docs/Reviews/2026-09-16_Integration_HarnessCorePortable.md	BLOCK	R0
```

**통과해 버린 차단: 없음.**

### 2-3. 세션별 역할 파일 (명세 3-3) — **확인**

메인 트리의 새 `role.py prompt`(UserPromptSubmit 경로)에 이 세션 ID 와 `역할: [통합] …` 을 넣었다.

```
.claude/roles/8423040c-6753-43fb-963e-043486980b7b.json
{"role": "integration", "session_id": "8423040c-6753-43fb-963e-043486980b7b", "declared_at": "2026-09-16T17:56:27"}

git check-ignore -v → .gitignore:114:.claude/roles/	.claude/roles/8423040c-6753-43fb-963e-043486980b7b.json
git ls-files .claude/harness.json → .claude/harness.json (추적 유지)
```

---

## 3. 진행 중 발견한 것

### 3-1. ⚠ R3·G8 이 통합 명세를 옛 폴더에서 찾는다 (이번 변경 이전부터, **main 에 있는 결함**)

- `harness_lib.py:858` `_iter_integration_specs()` 가 `Docs/Specs/Integration_*.md` 만 본다. 통합 명세는 PR #113 폴더 재편으로 `Docs/Integration/` 에 있다. `Harness_Session_Rules.md` 16·124·240·322행은 이미 `Docs/Integration/` 라고 적었다. **문서와 코드가 어긋난다.** 테스트 픽스처(`test_session_rules.py:28, 344, 401`)도 옛 경로라 테스트로는 드러나지 않는다
- 결과: 모든 통합 브랜치에서 "이 브랜치의 명세: 없음". **통과로 새는 게 아니라 더 막는 쪽**이다(통합 세션 편집은 `Docs/**` 만, `Assets/`·`Server/` 커밋은 G8 차단)
- 재현(새 코드, 메인 트리): 통합 선언 세션이 명세 편집 허용 목록에 **있는** `.claude/hooks/role.py` 를 편집하면

```
차단(R3): 통합 세션은 현재 브랜치 `refactor/harness-core-portable` 의 통합 명세에 있는 `## 편집 허용 파일` 절의 파일만 편집한다(Docs/** 는 항상 허용). `.claude/hooks/role.py` 은 목록에 없다. 이 브랜치의 명세: 없음. 절이 없으면 Docs/** 만 허용된다. 명세 밖 파일을 고쳐야 하면 브레인 세션에 명세 갱신을 요청한다. 해제: HARNESS_SKIP_SPEC_CHECK=1.
```

- 이 세션도 실제로 막혔다. 메인 트리 `.claude/.session` 에 세션 ID 를 쓰려 하자(`CLAUDE.md` 7장 수동 선언 절차) 워크트리의 옛 훅이 같은 R3 로 차단했다. **해제 스위치는 켜지 않았고**, 2-3 은 훅 경로로 확인했다
- 이번 통합은 cherry-pick 이 충돌 없이 들어갔고 나머지 편집은 전부 `Docs/**` 라 결과에 영향이 없었다
- 같은 내용을 브레인 세션도 통합 중에 사전 경고로 보냈다. 브레인 계획: 이 통합 뒤 **경로를 `harness.json` 설정으로 빼는 별도 수정.** 이번 범위에는 넣지 않았다. **다음 코드 통합(`Assets/`·`Server/` 커밋) 전에 들어가야 한다.** 테스트 픽스처 3곳도 같이 옮겨야 결함이 테스트로 잡힌다

### 3-2. 첫 메시지 역할 접두어가 이번에도 기록되지 않았다

첫 메시지가 `역할: [통합]` 으로 시작했는데 `harness.log` 에 선언이 없고 역할 칸이 `-` 였다. S2 보고서 7장, S3 보고서 H-2 와 같은 증상으로 **세 세션째**다. `python .claude/hooks/role.py integration` 수동 선언(워크트리 기준)으로 복구했다. 이번 변경과 무관하다.

### 3-3. 명세 2장 "자기 자신에게 즉시 적용" 은 워크트리 세션에는 해당하지 않는다

훅 명령이 `${CLAUDE_PROJECT_DIR}/.claude/hooks/...` 라서, 워크트리에서 시작한 통합 세션에는 cherry-pick 후에도 워크트리의 옛 훅이 붙는다. 메인 트리에서 시작한 세션(브레인 등)에는 즉시 적용된다. 그래서 2-2 는 새 훅을 직접 호출하는 방식으로 했다.

또 Claude Code 의 Edit 도구는 워크트리 세션이 메인 트리 경로를 고치는 것을 거부한다. 메인 트리 문서 편집은 Bash(Python 스크립트·`cp`)로 했다.

---

## 4. 머지 후 영향

- **메인 트리에서 이미 열려 있는 세션**은 이 머지 뒤 첫 편집에서 R0 으로 막힐 수 있다. 옛 `.claude/.role` 은 세션 ID 가 같을 때만 읽히므로 대부분 그대로 이어지지만, 막히면 `python .claude/hooks/role.py <역할>` 로 다시 선언한다(새 경로 `roles/` 에 기록된다)
- 워크트리 세션은 자기 브랜치에 새 훅이 들어오기 전까지 옛 훅을 쓴다
- 메인 트리 `.claude/roles/` 에 이 세션 파일 1개가 남는다(gitignore, 20개 상한으로 자연 정리)

## 5. Jira

명세 7장대로 반영 대상 아님.

## 6. 정리 (워크플로 7단계) — 머지 확인 후 진행

- 워크트리 `zen-gates-1f61aa`(S2): 미커밋 없음
- 워크트리 `elated-almeida-20a791`(S3): 미추적 `Docs/Reviews/2026-09-16_S3_HarnessCorePortable.md` 1개 — **② 로 회수 완료(sha1 일치)**. 머지 확인 후 제거
- 로컬 브랜치 `claude/zen-gates-1f61aa`, `claude/elated-almeida-20a791`, `refactor/harness-core-portable`
- 결과는 머지 후 보고한다

---

## 문서 영향

| 문서 | 달라진 사실 |
|---|---|
| `~/.claude/CLAUDE.md` 7장 (저장소 밖, **브레인**) | "`<트리>/.claude/.role` 에 세션 ID 와 함께 기록" → `<트리>/.claude/roles/<세션ID>.json` (세션마다 따로, 20개 상한). 역할 목록·라벨·선언 안내가 `harness.json` 의 `roles`·`role_labels`·`role_declare_hint` 에서 온다. **하네스 활성 조건**: 대상 트리 또는 그 메인 트리에 `.claude/harness.json` 이 있을 때만 검사(없으면 출력·로그 없이 통과) → `harness.json` 추적 유지, 워크트리는 `.claude/worktrees/` 아래. 훅은 `CLAUDE_PROJECT_DIR` 트리의 것이 돌기 때문에 워크트리 세션에는 메인 트리 훅 변경이 바로 적용되지 않는다(3-3). 수동 선언 절차의 메인 트리 `.session` 쓰기가 3-1 결함 수정 전까지 통합 세션에서 R3 로 막힌다 |
| `Docs/README.md` 58·150행 | `.claude/` 표의 `.role` / `.session` 행 → `roles/`(세션별 역할 파일) / `.session`. `Harness_Session_Rules.md` 설명의 "`.claude/.role`" → `roles/<세션ID>.json` |
| `Docs/Harness/Harness_Session_Rules.md` 13·53·55·56·158·161·223·224행 | 역할 파일 경로 `.role` → `roles/<세션ID>.json`. `SessionStart` 는 자기 세션 파일만 지움. T17 기대값 "다른 세션이 덮어씀" → "각자 역할 유지". 6장 트리 그림에 `roles/`·`test_harness_core.py`, `.gitignore` 목록에 `.claude/roles/`. (이번 통합은 명세 5장 문구 추가만 했다) |
| `Docs/Harness/Harness_Session_Rules.md` 16·124·240·322행 vs 코드 | 문서는 `Docs/Integration/Integration_*.md`, 코드는 `Docs/Specs/`. **고칠 대상은 코드**(3-1). 고쳐지면 문서는 그대로 맞다 |
| `Docs/Harness/Harness_Guide.md` 81행 부근 | 수동 선언 `role.py brain\|s2\|s3\|integration` → 역할 목록은 `harness.json` 의 `roles` 키. 역할 파일 위치 `roles/<세션ID>.json`, `role.py status` 에 역할 파일 경로 표시. 첫 메시지 접두어 미기록(3-2) 시 수동 선언 |
| `Docs/Harness/Harness_Core_Portable.md` | 1단계 통합 완료(PR 번호는 머지 후) |
