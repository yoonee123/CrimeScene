# 하네스 재설정: 얇은 구성 (2026-09-17)

- 작성: `[브레인] CrimeScene` 세션. 결정 근거는 1장, 확정 구성은 3·4장
- 이 문서가 **하네스 정본**이다. `Harness_Session_Rules.md`(역할 훅 명세), `Harness_Core_Portable.md`(1단계), `Harness_UserScope_Hooks.md`(4단계)는 **폐기됐다.** 역사 기록으로만 남긴다
- 근거: Claude Code 공식 문서 `permissions`·`settings`·`hooks` (2026-09-17 확인, v2.1.268)

---

## 1. 왜 재설정했나

2026-09-16 하루 동안 하네스 때문에 막힌 것과 하네스가 막아 준 것을 세어 봤다.

| 막힌 일 (비용) | 원인 |
|---|---|
| 브레인이 편집 중 R0 로 두 번 차단 (세션 재시작·cwd 이동) | 트리당 역할 파일 |
| 칩 세션 3개가 첫 메시지 역할을 기록하지 못함 | 역할 선언 훅 |
| 브레인이 칩을 띄우다 R4 차단 | 역할 파일이 메인 트리 기준 |
| S3 가 커밋을 못 해 보고서를 따로 회수 | G7 역할별 git 권한 |
| 통합 세션이 R3 차단, 다음 코드 통합은 G8 차단 예정 | 훅이 통합 명세 경로를 파싱 (문서 이동으로 깨짐) |
| 폰트 에셋 되돌리기가 C1 차단 | `.asset` 판정 |
| 브레인의 문서 작업이 G1 오탐으로 차단 (문자열 안 `git stash`) | 셸 명령 파싱 |
| 훅 한 번 고치는 데 S2→S3→통합→머지→정리 | 2,000줄·테스트 76개 |

| 막아 준 일 (가치) | 규칙 |
|---|---|
| 브레인이 씬 포함 PR 을 머지하려던 것 2회 | G6 머지 범위 |
| 브레인의 `git branch -D` | G5 |

**비용의 대부분이 역할 추적 장치에서 나왔고, 가치는 되돌릴 수 없는 사고를 막는 몇 개 규칙에서 나왔다.** 한편 실제로 결함을 잡아낸 것은 훅이 아니라 **S3 검증**이었다 — 프리팹 함정, `NoticeBox` 충돌, 워크트리 판정 후퇴 전부.

**결론**: 역할 추적을 버리고, 되돌릴 수 없는 사고만 기계로 막는다. 역할 규율은 규약 문서와 칩 문구로 지킨다.

## 2. 원칙

1. **막을 수 있는 것만 막는다.** Claude Code 내장 `permissions.deny` 로 되는 것은 전부 그것으로 한다. 훅은 deny 로 표현할 수 없는 것에만 쓴다
2. **상태를 갖지 않는다.** 역할 파일, 세션 파일, 잠금 파일, 로그 파일을 만들지 않는다. 훅이 판단에 필요한 것은 그 자리에서 `git` 에 물어본다
3. **공통은 사용자 홈에, 프로젝트 값은 저장소에.** 규약 문서와 같은 경계다. `permissions` 배열과 `hooks` 는 **두 층이 합쳐진다** (공식 문서: "Across non-managed scopes Claude Code merges the arrays as usual", 훅은 "merge across settings levels rather than replacing")
4. **deny 는 항상 이긴다.** "Rules are evaluated in order: deny, then ask, then allow." allow 로 deny 에 예외를 낼 수 없다. 그러니 deny 는 정말 막아야 하는 것만 적는다

## 3. 확정 구성

### 3-1. 사용자 홈 `~/.claude/settings.json` — 모든 프로젝트

```json
"permissions": {
  "deny": [
    "Bash(git push --force *)", "Bash(git push -f *)", "Bash(git push --force-with-lease *)",
    "Bash(git reset --hard *)", "Bash(git clean -f *)", "Bash(git stash)", "Bash(git stash pop *)",
    "Bash(rm -rf *)",
    "PowerShell(git push --force *)", "PowerShell(git push -f *)", "PowerShell(git reset --hard *)",
    "PowerShell(git clean -f *)", "PowerShell(Remove-Item -Recurse -Force *)",
    "Read(//**/.env)", "Read(//**/.env.*)", "Read(//**/*.pem)", "Read(//**/*.ppk)", "Read(//**/id_rsa*)",
    "Edit(//**/*.unity)", "Edit(//**/*.prefab)", "Edit(//**/*.meta)"
  ]
}
```

근거:

- **`Edit(path)` deny 는 Edit·Write·NotebookEdit 을 모두 막는다** (v2.1.228+). `Write(...)` 규칙은 무시되므로 쓰지 않는다
- **`Read(path)` deny 는 Edit·Write 도 막는다.** `.env` 는 읽기도 쓰기도 막힌다
- **사용자 홈의 `/path` 는 `~/.claude/path` 에 고정된다.** 모든 프로젝트에 적용하려면 `//**/…` 절대 경로 글롭을 쓴다. Windows 도 POSIX 로 정규화돼 `//**/.env` 가 모든 드라이브에 걸린다
- **`> file` 리다이렉트는 Edit deny 검사를 받는다.** `> Main_Scene.unity` 는 막힌다. `sed -i`·`cp` 는 못 막는다(5장)
- `git stash` 는 **맨 호출만** 막는다(정확 일치). `git stash push -m` 은 허용 — 워크트리 공유 스택 사고 방지
- `--force-with-lease` 도 막는다. 팀 저장소에서 쓸 일이 없다

### 3-2. 저장소 `.claude/settings.json` — CrimeScene 값

```json
"permissions": {
  "allow": ["Bash(gh pr merge *)", "Bash(ssh crimescene-ec2 *)", "Bash(ssh ubuntu@15.165.65.99 *)"],
  "deny": [
    "Edit(/Assets/Jiho/**)", "Edit(/Assets/Sleepyeon/**)", "Edit(/Assets/Yeonju/**)", "Edit(/Assets/etc/**)",
    "Edit(/Assets/Main/**)", "Edit(/Packages/**)", "Edit(/ProjectSettings/**)", "Edit(/UserSettings/**)"
  ]
}
```

- 저장소 settings 의 `/path` 는 **저장소 루트**에 고정되고, **워크트리 세션에서는 그 워크트리 루트**에 고정된다(공식 문서). `.claude/worktrees/*` 안에서도 그대로 통한다
- **`Assets/Main/**` 은 텍스트 편집을 막는 것이다.** 통합 세션은 Unity 에디터로 씬을 고치므로 Edit 도구를 쓰지 않는다. 에디터가 저장한 파일을 `git add` 하는 것은 막히지 않는다
- 훅 등록(`hooks` 키)은 **없앤다.** `.claude/hooks/`·`harness.json`·`harness.log`·`.role`·`.session`·`roles/` 를 지운다
- `permissions.allow` 세 줄은 그대로. 사용자가 넣은 것이다

### 3-3. 훅 — 사용자 홈에 파일 하나, 상태 없음

`~/.claude/hooks/git_guard.py` (약 130줄, 표준 라이브러리만). `~/.claude/settings.json` 등록:

```json
"hooks": {
  "PreToolUse": [{ "matcher": "Bash|PowerShell",
    "hooks": [{ "type": "command", "command": "python C:/Users/User/.claude/hooks/git_guard.py", "timeout": 15 }] }],
  "UserPromptSubmit": [{
    "hooks": [{ "type": "command", "command": "python C:/Users/User/.claude/hooks/git_guard.py --notice", "timeout": 5 }] }]
}
```

훅이 하는 일 **세 가지**이고, 전부 저장소에 `.claude/guard.json` 이 있을 때만 동작한다(없으면 즉시 종료).

| # | 검사 | 판단 재료 | 결과 |
|---|---|---|---|
| G-main | `git commit`·`git push` 를 **기본 브랜치에서**, 또는 `git push … main` | `git branch --show-current` == `guard.json.main` | 차단 (exit 2) |
| G-merge | `gh pr merge <N>` 의 변경 파일이 **금지 경로**에 걸림 | `gh pr view N --json files` + `guard.json.merge_deny` | 차단 (exit 2) |
| N-tree | 저장소 **메인 트리**가 기본 브랜치가 아님 | `git -C <메인 트리> branch --show-current` | 프롬프트에 **안내만** (`--notice`) |

메인 트리는 `git rev-parse --git-common-dir` 의 부모로 찾는다. 경로 문자열에 의존하지 않는다(옛 하네스의 D-3 후퇴를 피한다). 복합 명령(`&&`·`;`·`|`)은 나눠서 각각 본다. 2026-09-17 임시 저장소로 11개 경우를 확인했다.

`.claude/guard.json` (CrimeScene):

```json
{ "main": "main",
  "merge_deny": ["Assets/Jiho/", "Assets/Sleepyeon/", "Assets/Yeonju/", "Assets/Main/", "Packages/", "ProjectSettings/",
                 ".claude/", ".gitignore", "GEMINI.md", ".geminiignore"] }
```

`merge_deny` 는 **3-2 의 Edit deny 와 같은 목록 + 저장소 루트 파일**이다. 브레인이 docs PR 을 계속 자동 머지할 수 있으면서, 씬·팀원 폴더·설정이 섞인 PR 은 사용자만 머지한다 — 어제 실제로 두 번 막아 준 규칙(G6)이라 남긴다.

훅 실패(타임아웃·예외)는 **통과**다. 공식 문서: exit 2 가 아니면 도구는 정상 실행. 훅이 고장 나면 조용히 열리므로 `python` 이 없는 PC 에서는 G-main·G-merge 가 동작하지 않는다.

### 3-4. 규약 문서 `~/.claude/CLAUDE.md`

7장(세션 규율 훅)을 이 문서 기준으로 다시 썼다. 역할 선언 절차·R/G 규칙 번호·해제 환경변수·로그를 전부 지웠다. **역할 경계는 이제 규약이지 기계가 아니다.** 2장 결정 경계와 칩 첫 줄이 유일한 장치다.

## 4. 무엇이 막히고 무엇이 안 막히나

| 사고 | 옛 하네스 | 새 구성 | 수단 |
|---|---|---|---|
| 씬·프리팹·meta 텍스트 편집 | 막음 | **막음** | Edit deny (리다이렉트 포함) |
| 팀원 폴더·Packages·ProjectSettings 편집 | 막음 | **막음** | Edit deny (저장소) |
| `.env`·`.pem` 읽기 | 막음 | **막음** | Read deny |
| `push --force`·`reset --hard`·`clean -f`·`rm -rf` | 막음 | **막음** | Bash deny |
| 맨 `git stash` | 막음 | **막음** | Bash deny |
| 기본 브랜치 직접 커밋·푸시 | 막음 | **막음** | 훅 G-main + GitHub 룰셋 |
| 씬·팀원 폴더·설정이 섞인 PR 머지 | 막음 | **막음** | 훅 G-merge |
| 메인 트리가 통합 중일 때 경고 | 안내 | **안내** | 훅 N-tree |
| 역할 미선언 세션의 편집 | 막음 | 안 막음 | 규약 |
| 브레인이 코드 편집 | 막음 | 안 막음 | 규약 |
| S3 가 코드 편집·커밋 | 막음 | 안 막음 | 규약 + 칩 문구 |
| 통합 세션이 명세 밖 파일 편집 | 막음 | 안 막음 | 규약 + 통합 명세 |
| 브레인 외 세션의 칩 배포 | 막음 | 안 막음 | 규약 |
| 통합 명세 없는 코드 커밋 | 막음 | 안 막음 | 규약 |
| ssh 를 통합 세션만 | 막음 | 안 막음 | 규약 |
| `sed -i`·`cp` 로 씬 덮어쓰기 | 막음 | **못 막음** | (5장) |
| `sh -c "git push --force"` 같은 래퍼 우회 | 막음 | **못 막음** | (5장) |

## 5. 알고 받아들이는 구멍

- **Bash 규칙은 명령 문자열 매칭이다.** 공식 문서가 명시한다 — `Bash(git push *)` 는 `git -C . push`, `sh -c 'git push'`, `/usr/bin/git push` 를 못 막는다. **보안 경계가 아니라 실수 방지선이다.** 세션이 고의로 우회하는 것은 규약 위반이고, 그런 세션은 규약도 안 지킨다
- **`cd <다른 저장소> && git commit` 도 같은 부류다.** 훅 G-main 은 Claude Code 가 넘기는 세션 cwd 의 브랜치만 본다. 명령 문자열 안의 `cd` 는 따라가지 않으므로 워크트리 세션이 다른 트리로 `cd` 해서 커밋하면 막히지 않는다(S3 2026-09-17 항목 7, `Docs/Reviews/2026-09-17_S3_HarnessThinCheck.md`). 닫으려면 훅에서 `cd <경로> &&`·`git -C <경로>` 를 파싱해 그 경로의 브랜치로 판정하면 된다(약 10줄). 2026-09-17 브레인 판단: 지금은 닫지 않는다 — 실수 방지선의 범위를 넘고, 메인 트리가 통합 중(비-main)일 때는 어차피 안 막힌다. 재발하면 그때 닫는다
- **워크트리 칩 세션은 셸 cwd 를 바꿀 수 없다**(Claude Code 가 호출마다 워크트리로 되돌린다). 그래서 G-main 은 메인 트리에서 연 세션에서만 실측된다. 반대로 메인 트리 세션은 cwd 가 `main` 이면 워크트리 브랜치로의 `git push` 도, 명령 문자열 안에 `&&` 뒤나 줄 머리에 `git commit` 이 들어간 호출도 막는다(2026-09-17 오탐 2회). 브레인은 문서 워크트리로 `cd` 를 한 호출로 먼저 하고 다음 호출에서 push 한다
- **머지 명령은 두 훅이 넓게 본다(2026-09-17 UNITY-216).** G-merge 와 G-task 는 `gh`·`gh.exe`·따옴표로 감싼 전체 경로·플래그가 번호 앞·번호 생략 형태를 본다. 못 보는 것은 `sh -c`, 괄호, PR 번호를 셸 변수로 감춘 것, 번호 생략 + 띄어 쓴 리다이렉트다
- **`sed -i`·`cp`·`mv` 로 씬을 덮어쓰는 것은 못 막는다.** 옛 훅은 이걸 파싱해서 막았다. 실제로 이 경로로 사고 난 적은 없고, `> 파일` 은 Edit deny 가 받아 준다
- **역할 침범을 기계로 못 막는다.** 옛 하네스를 만든 이유(2026-09-11 오염 3건 — 통합 세션이 규약 개정, S3 가 검증 생략 결정, 명세 없이 통합)가 다시 생길 수 있다. 대신 **칩 첫 줄에 역할과 금지를 적는 것**이 유일한 장치이고, 칩은 브레인만 쓴다. 재발하면 그 규칙 하나만 훅으로 되살린다 — 전체를 되살리지 않는다

## 6. 전환 순서

| # | 할 일 | 누가 | 상태 |
|---|---|---|---|
| 1 | `~/.claude/hooks/git_guard.py` 설치, 임시 저장소로 11개 경우 확인 | 브레인 | 2026-09-17 완료 |
| 2 | `~/.claude/settings.json` 에 3-1 deny + 3-3 훅 등록 (원본은 `~/.claude/harness-backup-<시각>/`) | 브레인 | 2026-09-17 완료 |
| 3 | `~/.claude/CLAUDE.md` 7장 재작성 | 브레인 | 2026-09-17 완료 |
| 4 | CrimeScene: `.claude/settings.json` 을 3-2 로 교체, `.claude/hooks/`·`harness.json` 삭제, `.gitignore` 하네스 줄 정리, `.claude/guard.json` 추가 | **통합** → 사용자 머지 | 명세 `Integration/Integration_2026-09-17_HarnessThin.md` |
| 5 | CrimeScene **새 세션**에서 확인: `.unity` Edit 차단, `Assets/Jiho` Edit 차단, `main` 에서 `git commit` 차단, docs PR 머지 허용, 씬 PR 머지 차단 | S3 | 2026-09-17 완료 — 6/7 차단, 항목 7(`cd <임시> && git commit`)은 시험 설계상 재현 불가·훅 시뮬레이션은 차단. **브레인 판정: 조건부 채택**(5장에 우회 추가, 실측 완료: 2026-09-17 브레인 세션(cwd 메인 트리 `main`)에서 `git push`·문자열 안 `git commit` 이 든 Bash 호출을 훅이 실행 전 `차단(G-main)` 으로 막았다, 2회. 통합 칩은 워크트리 cwd 라 재현 불가, 시뮬레이션은 차단 — `Reviews/2026-09-17_Integration_HarnessThinClose.md`). 보고 `Reviews/2026-09-17_S3_HarnessThinCheck.md`(PR #126) |
| 6 | Portfolio: 같은 절차. **단 `guard.json` 은 두지 않는다** — 그 저장소는 로컬 `main` 직접 커밋 방식이라 G-main 이 모든 커밋을 막는다. 홈 deny + 저장소 deny(게임 저장소 Edit 차단)만 | Portfolio 세션 | **2026-09-17 완료.** Portfolio main `6b8f96b`(설정)·`63b63f6`(검증 보고서 회수). deny 실측 통과(게임 저장소 Edit 1~3 거부, `.env` 거부, 규약 영역·`main` 커밋 허용). 글롭 `//**/Workspace/<이름>/**` 형식 유효. 옛 훅 로그 92건 중 게임 저장소 쓰기 차단 0건이라 deny 4줄은 예방 근거 없음(유지). 명세 `Integration/Integration_2026-09-17_PortfolioHarnessThin.md` |
| 7 | 옛 워크트리 `zen-gates-1f61aa`·`elated-almeida-20a791`, 브랜치 `claude/zen-gates-1f61aa`·`claude/elated-almeida-20a791`·`refactor/harness-core-portable`, 옛 훅 호환 스텁 `Docs/Specs/Integration_2026-09-17_HarnessThin.md` 정리 | 통합·브레인 | **2026-09-17 완료**(PR #129, `Reviews/2026-09-17_Integration_HarnessThinCleanup.md`). 상태 파일 4건·워크트리 6개·로컬 브랜치 16개 정리, `Reviews/2026-09-16_S3_HarnessCorePortable.md` 회수. 잔여는 PR #132 마감 정리로 모두 제거(워크트리 3개·빈 폴더 2개·브랜치 5개, `Reviews/2026-09-17_Integration_HarnessThinClose.md`). 남은 것은 마감 세션 `charming-curran-403203`+`docs/cleanup-2026-09-17b`·`claude/charming-curran-403203`, 브레인 `docs-harness-final`+`docs/harness-thin-final`, 원격 `claude/elegant-poitras-04e6f7`(사용자 판단) — 다음 라운드 정리 때 |
| 8 | 문서: `README` 3절 `.claude/` 표, `Harness_Guide.md`, 저장소 `CLAUDE.md` 3절에 "강제/규약" 구분 | 브레인 | 2026-09-17 완료(PR #123). 규약 적용 조건 `harness.json` → `guard.json` 정정은 S3 관찰 O1 로 같은 날 후속(저장소 `CLAUDE.md`·`Docs/README.md`·홈 `CLAUDE.md`) |

**겹치는 구간의 동작**: 4번 머지 전까지 CrimeScene 에서는 옛 저장소 훅과 새 홈 훅이 **둘 다** 돈다. 둘 다 차단 방향으로만 겹치므로(더 막힐 뿐 열리지 않는다) 안전하다. 4번이 머지되는 커밋에서 옛 훅이 사라지고 홈 훅만 남는다 — 공백 없음.

**열려 있는 세션에는 새 설정이 즉시 적용되지 않는다.** `permissions`·`hooks` 는 세션 시작 시 읽힌다(`/permissions` 로 바꾼 것은 즉시). 4번 머지 후 열려 있는 세션은 **새로 연다.**

## 7. 폐기 목록

| 폐기 | 이유 |
|---|---|
| `Docs/Harness/Harness_Session_Rules.md` | 역할 훅 명세. 역사 기록 |
| `Docs/Harness/Harness_Core_Portable.md` | 1단계. 9장의 발견(D-3 등)은 이 문서 3-3 에 반영 |
| `Docs/Harness/Harness_UserScope_Hooks.md` | 4단계. 이 문서가 대체 |
| PR #121 (닫음), 브랜치 `refactor/harness-core-portable`·`claude/zen-gates-1f61aa`·`claude/elated-almeida-20a791` | 7번 정리(2026-09-17, PR #129)에서 로컬 삭제. `refactor/harness-core-portable` 은 원격에 남아 있어 복구 가능, `zen-gates` 는 미푸시라 reflog 만료 전까지만 `277567c` 로 복구 가능 |
| `.claude/hooks/*.py`, `harness.json`, `harness.log`, `.role`, `.session`, `roles/` | 4번에서 삭제 |
| 규약 7장의 R0~R5·C1~C4·G1~G11 번호 체계 | 새 구성은 규칙이 몇 개 안 돼 번호가 필요 없다 |

## 8. 작업 그래프와 상태 머신 (2026-09-17 추가)

얇은 하네스 위에 두 기능만 얹는다. 역할·7단계·Git·deny·`git_guard.py` 는 그대로다. 하네스가 답해야 할 질문은 둘이다 — **"이 작업을 지금 시작해도 되는가"**(그래프), **"이 작업은 실제로 어디까지 됐는가"**(상태). 에이전트가 "완료했다"고 말하는 것과 하네스상의 완료를 분리한다.

### 8-1. 정본은 두 곳, 같은 사실은 한 곳

| 정보 | 어디 | 누가 쓰나 | git |
|---|---|---|---|
| **정적** — 작업 id, 역할, 의존(`depends_on`), 통합 묶음(`integration_group`) | 그 작업의 명세 `Docs/Specs/<모듈>.md` **front matter** | 브레인 (명세를 쓸 때) | 추적 |
| **동적** — 현재 상태, 누가·어느 워크트리에서·언제, 이력 | **git 공용 폴더** `<메인 트리>/.git/task_state.json` | 각 역할이 `task_guard.py` 로 | git 밖(추적·stash·clean·브랜치 전환과 무관) |

- 편집 허용 범위는 명세 본문의 "편집 허용 파일"과 저장소 `CLAUDE.md` 3절이 이미 갖고 있으므로 front matter 에 다시 적지 않는다.
- 작업 id 는 `[A-Z]+-\d+`. **Jira 키가 있으면 그것을 쓴다**(`UNITY-220`). 두 번째 번호 체계를 만들지 않는다.
- 상태 파일은 워크트리마다 따로 두지 않는다. `git rev-parse --git-common-dir` 가 가리키는 폴더(모든 워크트리가 공유하는 `.git`)에 두어 **모든 워크트리가 같은 파일**을 읽고 쓴다. git 이 관리하지 않는 자리라 브랜치·PR·`.gitignore` 와 얽히지 않는다.
- **작업 트리에 두지 않는 이유 (2026-09-17 실제 발생).** 첫 구현은 메인 트리 `.claude/task_state.json`(미추적)에 뒀다. S2 가 UNITY-215 를 IMPLEMENTED 로 올린 지 몇 시간 뒤, 사용자가 GitHub Desktop 으로 메인 트리 브랜치를 두 번 바꾸자 파일이 사라지고 작업이 READY 로 되돌아갔다. 작업 트리의 미추적 파일은 stash·discard·clean 의 대상이고, `.gitignore` 줄도 그 줄이 없는 옛 브랜치로 가면 효력이 없다. `.git/` 안은 어느 것의 대상도 아니다.
- front matter 는 YAML 부분집합만 쓴다(`key: value`, `key: [a, b]`, `key:` 아래 `- a`). 파서는 표준 라이브러리로 30줄이다.

```
---
task: UNITY-220
role: S2
depends_on: [UNITY-218, UNITY-219]
integration_group: round8
---
# 명세: …
```

### 8-2. 상태와 전이

| 상태 | 뜻 | 저장 |
|---|---|---|
| WAITING | 의존이 아직 DONE 이 아니다 | **파생**(파일에 없음) |
| READY | 의존이 전부 DONE, 세션 미시작 | **파생**(파일에 없음) |
| RUNNING | S2 세션이 작업 중. 시작한 워크트리·시각을 기록 | 저장 |
| IMPLEMENTED | S2 구현·커밋·구현 보고 완료. 검증 전 | 저장 |
| VERIFIED | S3 통과. 미통합 | 저장 |
| INTEGRATION_READY | 통합 세션이 맡음. 같은 `integration_group` 전원이 VERIFIED 이상 | 저장 |
| INTEGRATED | 메인 트리 적용·PR 머지 완료. 5~7단계 전 | 저장 |
| DONE | 브레인 최종 판정 | 저장 |

READY 를 저장하지 않는 이유: 의존 상태에서 계산되므로 저장하면 어긋난다. 브레인의 "READY 설정"은 명세에 front matter 를 쓰는 일 그 자체다.

| 역할 | 허용 전이 | 그 외 |
|---|---|---|
| S2 | READY→RUNNING, RUNNING→IMPLEMENTED, IMPLEMENTED→RUNNING(재작업, VERIFIED 전) | 전부 거부. **S2 는 VERIFIED·DONE 을 만들 수 없다** |
| S3 | IMPLEMENTED→VERIFIED | 전부 거부. RUNNING 을 VERIFIED 로 못 한다 |
| 통합 | VERIFIED→INTEGRATION_READY, INTEGRATION_READY→INTEGRATED | IMPLEMENTED 를 바로 INTEGRATED 로 못 한다 |
| 브레인 | INTEGRATED→DONE, `reset`(DONE 이 아닌 작업을 파생 상태로 되돌림 — 불채택·재시작) | DONE 은 되돌리지 않는다 |

**DONE 은 브레인.** 7단계에서 5(Jira)·7(정리)은 통합, 6(문서 영향)은 브레인이 맡아 **마지막 행위자가 브레인**이다. 기존 흐름과 충돌하지 않고, "S2 가 DONE 을 만들 수 없다"는 핵심도 지킨다.

7단계 대응: 1 스펙 확정 → (파생) READY · 2 S2 시작 → RUNNING · 2 S2 완료 → IMPLEMENTED · 3 S3 통과 → VERIFIED · 4 통합 착수 → INTEGRATION_READY · 4 머지 → INTEGRATED · 5~7 뒤 브레인 → DONE.

### 8-3. 의존 규칙

- **구현 시작**(`start`): `depends_on` 전원이 **DONE** 이어야 한다. 하나라도 아니면 `BLOCKED` 와 기다리는 작업·그 상태를 출력한다.
- **통합 착수**(`INTEGRATION_READY`): 같은 `integration_group` 전원이 **VERIFIED 이상**이어야 한다. `depends_on` 과 섞지 않는다 — 구현 의존은 DONE, 통합 묶음은 VERIFIED. 묶음이 없으면 자기만 VERIFIED 이면 된다. 서로 함께 통합할 작업을 목록으로 서로 적으면 같은 사실을 두 곳에 적게 되므로 **그룹 이름 하나**로 표현한다.
- **병렬**: `depends_on` 이 서로 없고 둘 다 READY 면 병렬 가능. `status` 가 실행 가능·대기·병렬 가능 목록을 낸다.
- **순환**: `depends_on` 그래프에 순환이 있으면 `DEPENDENCY_CYCLE` 과 경로를 출력하고 **어떤 작업도 시작·전이하지 않는다**(exit 2).

### 8-4. 중복 실행 방지 (최소)

- `start` 는 이미 RUNNING 이면 거부하고 소유 워크트리·시작 시각을 보여 준다.
- `IMPLEMENTED` 는 **시작한 워크트리에서만** 만들 수 있다(cwd 의 저장소 루트 비교). 다른 워크트리의 결과는 거부 → 브레인 `reset` 뒤 다시 시작.
- 세션 id·잠금 데몬은 두지 않는다. 워크트리 경로가 소유자다.

### 8-5. 도구와 훅

`~/.claude/hooks/task_guard.py` 하나. 표준 라이브러리만, 상태는 8-1 의 파일뿐, 저장소에 `.claude/guard.json` 이 있을 때만 동작한다. `git_guard.py`(되돌릴 수 없는 git 사고)와 파일을 나눈다 — 검사 대상이 다르고, 한쪽이 고장 나도 다른 쪽이 산다.

| 형태 | 무엇 |
|---|---|
| CLI `status` | 순환 검사 → 작업별 상태(저장/파생), 실행 가능·대기·병렬 가능 목록 |
| CLI `start <id> --role S2` | 8-3·8-4 검사 뒤 RUNNING 기록. 거부는 `BLOCKED`/`DENY` + 이유 |
| CLI `set <id> <상태> --role <역할>` | 8-2 전이 표 검사. 거부는 `DENY` + 이유 + 기대 상태 |
| CLI `reset <id> --role brain` | 저장 항목 삭제(DONE 제외) |
| 훅 UserPromptSubmit `--notice` | 순환이 있거나 저장된 작업이 있으면 한 줄 보드(실행 가능/RUNNING/대기)를 프롬프트에 붙인다 |
| 훅 PreToolUse Bash **G-task** | `gh pr merge <N>` 의 제목·브랜치에 작업 id 가 있으면 그 작업이 **VERIFIED 이상**일 때만 통과. "검증 없이 통합 금지"를 기계가 막는 유일한 지점 |

역할은 `--role` 로 **자기 선언**한다. 얇은 하네스는 역할을 추적하지 않으므로 거짓 선언은 못 막는다 — 5장의 원칙 그대로 실수 방지선이다. 칩 첫 줄에 "시작 전 `task_guard.py start <id> --role S2`, BLOCKED 면 멈춘다" 를 적는 것이 장치다. 훅 실패는 통과(3-3 과 같다).

### 8-6. 바뀌지 않는 것

역할 4종, 결정 경계, 7단계, Git·PR·머지 규칙, deny 두 층, `git_guard.py`, 문서 위치. 추가되는 파일은 `~/.claude/hooks/task_guard.py`(+tests), `.git/task_state.json`(git 밖), 홈 `settings.json` 훅 등록 두 줄뿐이다. 저장소에 추적 파일은 하나도 늘지 않는다.

### 8-7. 첫 실행 기록 (2026-09-17, UNITY-215 = 이 기능 자체)

| 시각 | 상태 | 역할 | 근거 |
|---|---|---|---|
| 17:04 | RUNNING → IMPLEMENTED | S2 | `Reviews/2026-09-17_S2_TaskGuard.md` (379줄, 테스트 27건. C1 재작업 뒤 다시 시작한 것) |
| 17:17 | VERIFIED | S3 | `Reviews/2026-09-17_S3_TaskGuard.md` (조건부 통과, 결함 F1~F6) |
| 17:24 · 17:28 | INTEGRATION_READY · INTEGRATED | 통합 | `Reviews/2026-09-17_Integration_TaskGuard.md` (훅 활성, 초안 PR #142 로 G-task 차단 실측) |
| 17:30 | DONE | 브레인 | UNITY-216 이 WAITING → READY 로 풀림 |
| 17:36 · 17:52 | UNITY-216 RUNNING · IMPLEMENTED | S2 | `Reviews/2026-09-17_S2_TaskGuardHardening.md` (두 훅 보강, 테스트 36건) |
| 18:07 | UNITY-216 VERIFIED | S3 | `Reviews/2026-09-17_S3_TaskGuardHardening.md` (통과, 결함 없음) |
| 18:28 · 18:32 | UNITY-216 INTEGRATION_READY · INTEGRATED | 통합 | `Reviews/2026-09-17_Integration_TaskGuardHardening.md` (설치 지문 일치, 초안 PR #147 로 새 명령 형태 여섯 가지 차단 실측) |
| 18:35 | UNITY-216 DONE | 브레인 | 하네스 작업 종료 |

돌려 보고 바꾼 것은 하나다 — 상태 파일 위치(8-1). 첫 실행에서 남긴 구멍 셋(동시 쓰기 손상, 문법 밖 front matter, `gh.exe`·전체 경로·플래그 선행 형태의 머지 명령 — 마지막은 `git_guard.py` G-merge 도 같았다)은 같은 날 UNITY-216 으로 메웠다. **지금도 남아 있는 것**: 여러 세션이 같은 순간 전이할 때의 조용한 유실(잠금 없음), `sh -c`·괄호·셸 변수로 감춘 머지 명령, 번호 생략 + 띄어 쓴 리다이렉트. 드러나는 방식과 대처는 `Harness_Guide.md` 9장.

### 8-8. 훅을 고치는 절차

등록된 훅 파일(`~/.claude/hooks/*.py`)은 모든 세션에서 실제로 도는 파일이라, Claude 가 쓰려 하면 분류기(Self-Modification)가 막는다. 우회하지 않는다 — 한 세션에서 막힌 쓰기를 다른 세션이 대신 하는 것도 같은 우회다. 그래서 훅을 고치는 라운드는 이 순서로 한다.

| 단계 | 누가 | 무엇 |
|---|---|---|
| 구현 | S2 | 스크래치패드 사본(`work/`)에서 구현·테스트. 원본은 `orig/` 에 보존. 보고서에 네 파일의 sha256 앞 12자 |
| 검증 | S3 | 사본을 지문으로 확인한 뒤 검증. 통과면 VERIFIED |
| 설치 | **사용자** | `work/` 의 파일을 `~/.claude/hooks/` 에 복사. 되돌리기는 `orig/` |
| 확인 | 통합 | 홈 파일 지문이 검증본과 같은지, 홈 경로에서 테스트, 실제 `gh` 로 실측 → INTEGRATED |

검증보다 설치가 먼저 이뤄졌다면 되돌리기 전에 지문 일치·테스트 통과·정상 명령 통과를 확인한다. 훅은 고장 나면 열리므로 셋이 맞으면 되돌리지 않고 S3 가 설치본을 검증한다(UNITY-216 이 그랬다).

