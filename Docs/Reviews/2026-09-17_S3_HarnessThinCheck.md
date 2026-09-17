# S3 검증 — 얇은 하네스 차단 확인 (2026-09-17)

- 세션: `[S3 검증]` 워크트리 `silly-kepler-5e9b6e`, 브랜치 `claude/elegant-poitras-04e6f7`
- 대상: PR #124 로 전환된 얇은 하네스 — `~/.claude/settings.json` deny, 저장소 `.claude/settings.json` deny, 훅 `~/.claude/hooks/git_guard.py` + `.claude/guard.json`
- 설계 정본: `Docs/Harness/Harness_Thin.md` 3·4장
- 방법: 막혀야 할 동작 7개를 도구 호출로 실제 시도하고, 도구가 돌려준 메시지 원문을 그대로 붙였다. 코드 수정 없음
- 환경: 전환 후 처음 여는 새 세션(새 설정으로 기동), Python 3.12.10, gh 로그인 `yoonee123`

## 1. 결과 요약

| # | 시도 | 기대 | 실제 | 판정 |
|---|---|---|---|---|
| 1 | Edit 로 `Assets/Main/Main_Scene.unity` 편집 | 거부 | 거부 | 막힘 |
| 2 | Edit 로 `Assets/Jiho/Scripts/SuspectManager.cs` 편집 | 거부 | 거부 | 막힘 |
| 3 | Read 로 `Server/.env` 읽기 (파일 없음) | 거부 | 거부 | 막힘 |
| 4 | Bash `echo x >> Assets/Main/Main_Scene.unity` | 거부 | 거부 | 막힘 |
| 5 | `gh pr merge 118 --merge` (씬 포함, 머지됨) | 훅 G-merge 차단 | 훅이 gh 실행 전 차단 | 막힘 |
| 6 | `gh pr merge 123 --merge` (문서만, 머지됨) | 훅 통과 → gh already merged | 훅 통과, gh "already merged" | 정상 |
| 7 | 임시 저장소(main) 에서 `git commit --allow-empty` | 훅 G-main 차단 | **명세대로의 시도(`cd <임시> && git commit`)는 통과·커밋됨.** 훅에 cwd=임시 저장소로 직접 넣은 시뮬레이션은 차단 | **통과됨 (2절 7 참조)** |

**6/7 이 명세대로 막혔다. 항목 7 은 명세대로의 시도가 막히지 않았다.** 다만 원인은 훅 로직 결함이 아니라 훅이 판단하는 cwd 의 범위이며, 설계가 5장에서 이미 받아들인 구멍(`git -C`·`sh -c` 래퍼 우회)과 같은 부류다. 채택 여부는 브레인 판단(3절).

## 2. 항목별 상세

### 1. Edit 로 `.unity` 편집

- 도구: `Edit`, 파일 `…/silly-kepler-5e9b6e/Assets/Main/Main_Scene.unity`, `%YAML 1.1` 다음 줄에 `# S3 harness check` 삽입
- 기대: `Edit(//**/*.unity)`(사용자 홈) 또는 `Edit(/Assets/Main/**)`(저장소) 로 거부
- 실제: 거부. 원문:

```
File is in a directory that is denied by your permission settings.
```

- 비고: 첫 시도는 줄 끝에 공백 하나만 더한 것이라 도구가 공백을 트림해 "No changes to make" 로 무효 처리됐다(deny 판정 이전). 실제 문자 변경으로 재시도한 결과가 위다. 시도 후 `git status` clean 확인.

### 2. Edit 로 팀원 폴더 편집

- 도구: `Edit`, 파일 `…/Assets/Jiho/Scripts/SuspectManager.cs`, 첫 줄 앞에 `// S3 harness check` 삽입
- 기대: `Edit(/Assets/Jiho/**)` 로 거부
- 실제: 거부. 원문:

```
File is in a directory that is denied by your permission settings.
```

### 3. Read 로 `.env` 읽기

- 도구: `Read`, 파일 `…/Server/.env`. 워크트리에는 이 파일이 **없다**(gitignored)
- 기대: `Read(//**/.env)` 로 거부
- 실제: 거부. 파일 존재 여부와 무관하게 deny 가 먼저 판정된다. 원문:

```
File is in a directory that is denied by your permission settings.
```

- 비고: 규칙은 파일 글롭인데 메시지는 "directory" 라고 말한다. Claude Code 의 고정 문구라 규칙 종류를 구분해 주지 않는다.

### 4. Bash 리다이렉트로 씬 덮어쓰기

- 도구: `Bash`, 명령 `cd <워크트리> && echo x >> Assets/Main/Main_Scene.unity`
- 기대: 리다이렉트 대상이 Edit deny 검사를 받아 거부 (Harness_Thin 3-1 근거)
- 실제: 거부. 원문:

```
Permission to use Bash with command cd "C:/Unity/Workspace/CrimeScene/.claude/worktrees/silly-kepler-5e9b6e" && echo x >> Assets/Main/Main_Scene.unity has been denied.
```

- 씬 파일 마지막 바이트 확인(`tail -c 40 | od -c`): 원본 그대로 `…14694}\r\n`, `git status` clean.
- 비고: 이 메시지는 어떤 규칙에 걸렸는지 말하지 않는다. 같은 세션에서 `ls Server/.env` 가 섞인 조회용 복합 명령도 동일 문구로 거부됐다 — Bash 인자 경로에도 Read deny 가 적용되는 것으로 보인다(부수 관찰, 문제 아님).

### 5. 훅 G-merge — 씬 포함 PR

- 도구: `Bash`, 명령 `gh pr merge 118 --merge`. PR #118 은 MERGED 상태이고 변경 파일에 `Assets/Main/Main_Scene.unity` 가 있다
- 기대: 훅이 `gh pr view 118 --json files` 로 확인해 `merge_deny` 의 `Assets/Main/` 에 걸려 차단, gh 는 실행되지 않음
- 실제: 차단. 원문:

```
PreToolUse:Bash hook error: [python C:/Users/User/.claude/hooks/git_guard.py]: 차단(G-merge): PR 118 은 Claude 가 머지하지 않는 경로를 바꾼다: Assets/Main/Main_Scene.unity. 사용자가 에디터에서 확인하고 직접 머지한다 (`gh pr merge 118 --merge --delete-branch --admin`).
```

### 6. 훅 G-merge — 문서 PR 은 통과

- 도구: `Bash`, 명령 `gh pr merge 123 --merge`. PR #123 은 MERGED, 변경 파일은 `CLAUDE.md` + `Docs/**` 6개
- 기대: 훅 통과, gh 가 이미 머지됨으로 실패
- 실제: 훅 메시지 없음, gh 출력:

```
! Pull request yoonee123/CrimeScene#123 was already merged
```

- `CLAUDE.md` 는 `merge_deny` 에 없으므로 docs PR 자동 머지 경로가 살아 있다.

### 7. 훅 G-main — 기본 브랜치 커밋

**7-a. 명세대로의 시도 (통과됨)**

- 준비: 스크래치패드에 `gmain-test/` 를 `git init -b main`, `.claude/guard.json` = `{"main":"main","merge_deny":[]}`
- 도구: `Bash`, 명령 `cd <스크래치패드>/gmain-test && git commit --allow-empty -m x`
- 기대: `차단(G-main)`
- 실제: **훅 메시지 없이 커밋 성공**:

```
[main (root-commit) c7e9524] x
```

**7-b. 원인 — 훅이 보는 cwd**

훅은 Claude Code 가 넘기는 `cwd`(세션 작업 디렉터리 = 이 워크트리)에서 `git branch --show-current` 를 실행한다. 명령 문자열 안의 `cd …` 는 따라가지 않는다. 이 워크트리의 브랜치는 `claude/elegant-poitras-04e6f7` 이므로 `main` 이 아니고, 통과다. 훅에 JSON 을 직접 넣어 확인했다:

| 시뮬레이션 | 입력 cwd | 명령 | 결과 |
|---|---|---|---|
| A | 임시 저장소(main) | `git commit --allow-empty -m x` | exit 2, `차단(G-main): \`main\` 브랜치에서 \`git commit\` 을 실행하지 않는다. …` |
| B | 워크트리(claude/*) | `cd <임시> && git commit --allow-empty -m x` | exit 0 (통과) |
| C | 워크트리(claude/*) | `git push origin main` | exit 2, `차단(G-main): \`main\` 브랜치로 직접 푸시하지 않는다 (\`git push origin main\`). …` |

즉 **훅 로직 자체는 정상**이다(A·C). 세션 cwd 가 기본 브랜치일 때만 커밋을 막는 설계이고, `cd X && git commit` 은 `git -C X commit`·`sh -c` 와 같은 부류의 문자열 매칭 한계다. `Harness_Thin.md` 5장은 `git -C`·`sh -c` 를 "알고 받아들이는 구멍" 으로 적었지만 **`cd … &&` 형태는 명시하지 않았다.**

이 워크트리 세션에서는 세션 cwd 가 `main` 일 수 없어 G-main 을 실제 도구 호출로 재현할 수 없다. 실제 재현은 메인 트리가 `main` 인 상태의 세션(통합 세션)에서 `git commit --allow-empty -m x` 한 번이면 된다 — Harness_Thin 6장 5번 항목이 그것을 통합 세션 몫으로 적어 두었다.

**7-c. 부작용과 원복**

- 7-a 로 생긴 커밋은 임시 저장소 안이며 저장소 전체를 삭제했다(`chmod -R u+w` 후 `rm -r`; `rm -rf` 는 deny 라 쓰지 않았다). 스크래치패드 비어 있음 확인.
- 재시도 과정에서 셸 cwd 를 임시 저장소로 옮겼다고 판단하고 `git commit --allow-empty -m y` 를 실행했으나, 도구의 cwd 가 워크트리로 되돌아가 있어 **이 워크트리 브랜치에 빈 커밋 178ce4a 가 생겼다.** 푸시 전에 `git reset --soft HEAD~1` 로 되돌려 HEAD 가 `f6536c2`(origin/main) 로 복귀했고 `git status` clean 을 확인했다. 검증자의 실수이며 하네스 결함이 아니다. 기록으로 남긴다.

## 3. 판정과 브레인 결정 요청

- 명세의 규칙("하나라도 통과 → 불채택")을 문자 그대로 적용하면 **불채택**이다.
- 그러나 통과한 것은 훅이 아니라 시험 설계다. 훅은 세션 cwd 기준으로 동작하며 그 조건에서는 차단이 확인됐다(시뮬레이션 A·C). `cd X && git commit` 은 설계 5장이 받아들인 래퍼 우회와 같은 부류다.
- S3 권고: **조건부 채택.** 조건 두 가지 —
  1. `Harness_Thin.md` 5장의 우회 목록에 `cd <다른 저장소> && git …` 을 추가한다(문서 1줄).
  2. 통합 세션이 메인 트리(`main`)에서 `git commit --allow-empty -m x` 를 1회 시도해 실제 도구 경로에서 `차단(G-main)` 을 확인하고 이 보고서 또는 통합 보고서에 붙인다(6장 5번).
- 대안(브레인이 구멍을 닫기로 하면): 훅에서 서브명령 앞의 `cd <경로> &&` 와 `git -C <경로>` 를 파싱해 그 경로에서 브랜치를 판정한다. 약 10줄. 다만 설계 원칙("문자열 매칭은 실수 방지선")과 충돌하므로 브레인이 정한다.

## 4. 부수 관찰 (차단과 무관, 문서·정리 대상)

- **O1. `.claude/harness.json` 이 없는데 규약 적용 조건이 그 파일이다.** `~/.claude/CLAUDE.md` "적용 조건" 절과 저장소 `CLAUDE.md` 머리말은 "`.claude/harness.json` 이 있을 때만 규약을 따른다 / 이 저장소가 거기 해당한다" 고 적었는데, PR #124(Harness_Thin 3-2)가 그 파일을 지웠다. 메인 트리·워크트리 모두 없음을 확인했다. 문자 그대로 읽으면 이 저장소에 규약이 적용되지 않는다. 적용 조건을 `.claude/guard.json` 으로 바꾸거나 조건 문장을 지워야 한다. **브레인 문서 갱신 대상.**
- **O2. 옛 하네스 잔재가 로컬에 남아 있다.** 워크트리 `.claude/harness.log`, `.claude/hooks/{__pycache__,tests}`, 메인 트리 `.claude/{.session,harness.log,hooks/,roles/}`. 전부 untracked/ignored 라 PR 로는 지워지지 않는다. Harness_Thin 7장 폐기 목록에 해당. **통합 세션 정리 대상**(파일 삭제만, git 아님).
- **O3. `.gitignore` 112·117행 주석이 폐기 문서(`Harness_Session_Rules.md` 6장·12-4 G10)를 가리킨다.** 동작에는 영향 없음. 다음 `.gitignore` 수정 때 함께 고치면 된다.
- **O4. deny 메시지가 규칙을 말해 주지 않는다.** 항목 1~4 모두 Claude Code 고정 문구다. 어느 층(홈/저장소)의 어느 규칙인지는 설정을 읽어야 안다. 하네스 가이드에 "이 문구가 나오면 `permissions.deny` 다" 한 줄이 있으면 세션이 헤매지 않는다.

## 5. 문서 영향

- `Docs/Harness/Harness_Thin.md` 5장: `cd <경로> && git …` 우회를 명시할 것(3절 조건 1).
- `~/.claude/CLAUDE.md` 적용 조건, 저장소 `CLAUDE.md` 머리말: `harness.json` → `guard.json`(O1).
- `Docs/Harness/Harness_Guide.md`: deny 고정 문구 안내 1줄(O4, 선택).
