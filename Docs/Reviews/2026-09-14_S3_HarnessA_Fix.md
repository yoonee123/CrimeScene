# S3 재검증 보고서: 세션 규율 훅 후속 수정 (하네스 A, 명세 12장)

- 세션: `[S3 검증]`, 2026-09-14. 검증·리뷰 전용. 훅·테스트·설정은 수정하지 않았다. `HARNESS_DISABLE` 과 `role.py allow` 는 쓰지 않았다.
- 검증 대상: S2 후속 워크트리 `agitated-hamilton-cd9110` 브랜치 `claude/agitated-hamilton-cd9110` 커밋 `5857703`·`7448700`·`7e73e2b`·`65bd1c2`. 이 세션 워크트리 `C:\Unity\Workspace\CrimeScene\.claude\worktrees\angry-bouman-25dcc4`(브랜치 `claude/jovial-lichterman-9ce65e`, base `52cc3c5` = origin/main) 에 `git cherry-pick 5857703 7448700 7e73e2b 65bd1c2` 로 가져와 검증했다(`6c6a57e`, `94210a5`, `72da0a3`, `78f066a`). 충돌 없음. 대상 워크트리는 읽기 git 명령만 썼다.
- 입력: `Docs/Harness/Harness_Session_Rules.md` 전체(12장은 origin/main 최신, G11·T36 포함), `Docs/Reviews/2026-09-14_S2_HarnessA_Fix.md`, `Docs/Reviews/2026-09-11_S3_HarnessA.md`, `CLAUDE.md` 2장·6-5·6-6. 브레인 결정: S2 결정 요청 8건 중 1~6·8 채택, 7(`permissions.allow` ssh 두 줄)은 사용자 확인 대기.
- 환경: Windows 11 Pro 10.0.26200, Python 3.12.10(Store 배포판, `sys.executable` 확인), git 2.55.0.windows.5, gh 2.100.0, Claude Code 데스크톱 앱(Git Bash 로 훅 실행, auto 모드).
- 재현 스크립트·결과(저장소 밖): 스크래치패드 `C:\Users\User\AppData\Local\Temp\claude\C--Unity-Workspace-CrimeScene--claude-worktrees-angry-bouman-25dcc4\6c148873-85ee-443f-bd47-0d1489c3b860\scratchpad\` 의 `recheck.py`(임시 저장소 335건 판정) → `recheck_result.md`, `perf_exc.py`(훅 실행 시간·예외 경로) → `perf_result.md`, `unittest_run1.txt`.

## 0. 결과 요약

| 항목 | 결과 |
|---|---|
| 자동 테스트 | **65/65 통과**, 65.4 s (`python -m unittest discover -s .claude/hooks/tests -v`) |
| 1차 S3 결함 F1~F12 | **12건 모두 해소** (3장). 각각 코드 위치와 재현으로 확인 |
| 신규 규칙 R3·R4·R5·G10·G11·12-3(1) | 명세대로 동작 (4장). R4·G11·F1·F4 는 이 세션에서 **실제 도구 호출로 유발**해 차단 확인 |
| 임시 저장소 판정 335건 | 기대와 다른 것 0건(1건은 검증자의 전제 오류, 6장 참고 G-3) |
| 훅 실행 시간(이 워크트리, 5회) | 75~170 ms. 가장 느린 경로 `git add -A && git commit`(status --porcelain 포함) 149~170 ms. 메인 트리 `git status --porcelain -z` 26~30 ms |
| 명세와 다른 점 18건 | 채택 권고 16, 브레인 추가 결정 1(8: G9 번호를 명세 4장 표에 반영), 사용자 확인 대기 1(17) |
| 발견 | 🔴 0, 🟡 2(모두 명세 밖 범위 제안), 🟢 11 |
| 통합 가능 여부 | **통합 가능** (9장) |

## 1. 이 세션 실측 기록 (시간순, `harness.log` 근거)

1. `git cherry-pick` 4개 실행 시점에는 `.claude/settings.json` 이 없어 훅이 없었다. 가져온 직후(14:24:36)부터 이 세션의 모든 Bash 호출이 워크트리 `.claude/harness.log` 에 세션 앞 8자 `6c148873`, 역할 `-` 로 기록됐다. 메인 트리에는 `.claude/settings.json` 이 없으므로(확인) 훅은 이 워크트리 것이 `${CLAUDE_PROJECT_DIR}` 로 실행됐다.
2. 역할 미선언 상태에서 Bash `echo "<세션ID>" > .claude/.session` → **R0 차단**(F4 셸 파일 쓰기 경로). 도구 결과에 문구가 통째로 보였다:
   ```
   PreToolUse:Bash hook error: [python "${CLAUDE_PROJECT_DIR}/.claude/hooks/session_rules.py"]: (셸 파일 쓰기 `echo "6c148873-…" > .claude/.session`) 차단(R0): 이 세션은 역할이 선언되지 않아 저장소 안 편집을 할 수 없다(`.claude/.session`). 역할 선언 방법: … 해제: HARNESS_DISABLE=1.
   ```
   훅이 세션 도중 설치된 경우 `.session` 을 손으로 만들 수 있는 길은 `python -c "open('.claude/.session','w').write(...)"` 뿐이다(파이썬 코드 문자열은 git/gh 만 본다, S2 결정 6). 그렇게 만들고 `python .claude/hooks/role.py s3` → `[하네스] 역할 선언: s3 (S3). 트리: c:/unity/…/angry-bouman-25dcc4`. `role.py status` 로 바인딩 일치 확인. 로그 `s3 role.py declare ALLOW ROLE 수동 선언`.
3. 이후 실제 도구 호출로 유발한 차단(모두 `harness.log` 에 `BLOCK` 기록, 도구 결과에 문구 표시):

| 시각 | 도구 | 입력 | 판정 | 비고 |
|---|---|---|---|---|
| 14:27:04 | `mcp__ccd_session__spawn_task` | 제목 "R4 테스트 - 즉시 삭제" | **BLOCK R4** | 칩이 생기지 않았다(`dismiss_task` 불필요). 문구 `차단(R4): 칩 배포(spawn_task)는 브레인 세션만 한다(CLAUDE.md 2장). S3 세션은 …` |
| 14:27:06 | Bash | `ssh crimescene-ec2 hostname` | **BLOCK G11** | 원격 접속 없음. `차단(G11): \`ssh\` 는 통합 역할만 쓴다(EC2 배포는 통합 세션, CLAUDE.md 6-6). S3 세션은 …` |
| 14:27:07 | Bash | `ssh other-host hostname` | **BLOCK G11** | 역할 검사가 호스트 검사보다 앞이라 같은 문구 |
| 14:27:08 | **PowerShell** | `git push --dry-run origin claude/jovial-lichterman-9ce65e` | **BLOCK G7** | 도구 결과 머리에 `PreToolUse:PowerShell hook error:` 로 도구명. 로그 4열 `PowerShell` |
| 14:27:09 | PowerShell | `git status --short; git rev-parse --abbrev-ref HEAD` | ALLOW | 실행됐고 로그에 `PowerShell` 도구명(1차 S3 F1 재현 때는 무기록) |
| 14:27:14 | Bash | `echo x > Assets/Jeong/Scripts/A.cs` | **BLOCK R1** | `(셸 파일 쓰기 …) 차단(R1): S3 세션은 \`Assets/Jeong/Scripts/A.cs\` 을 편집할 수 없다. 허용 경로: Docs/Reviews/**. …` 경로 원본 대소문자(F14) |
| 14:27:14 | Bash | `echo x > <스크래치패드>/f4_ok.txt` | ALLOW | 저장소 밖 |
| 이후 | Write | 이 보고서(`Docs/Reviews/…`) | ALLOW | s3 허용 경로 |

4. 이 워크트리 `git status` 는 이 보고서 외에 변경 없음(`.role`·`.session`·`harness.log`·`__pycache__` 는 ignored). 메인 트리(`feat/notebook-toggle` 체크아웃 상태, 통합 세션 작업 중)는 읽기만 했다.

## 2. 자동 테스트·성능

```
cd C:\Unity\Workspace\CrimeScene\.claude\worktrees\angry-bouman-25dcc4
python -m unittest discover -s .claude/hooks/tests -v
…
Ran 65 tests in 65.376s

OK
```

65개 전부 `ok`(원문 `unittest_run1.txt`). S2 보고서 3장의 목록과 동일하다. 실패·오류 없음.

훅 실행 시간(이 워크트리, 실제 세션 ID·s3 역할, stdin JSON 으로 훅만 실행, ms):

| 훅 호출 | 1 | 2 | 3 | 4 | 5 | exit |
|---|---|---|---|---|---|---|
| PreToolUse Edit Docs/Reviews (허용) | 125 | 84 | 85 | 80 | 78 | 0 |
| PreToolUse Edit Docs/Specs (R1) | 83 | 87 | 81 | 86 | 92 | 2 |
| PreToolUse Bash `git status` | 97 | 85 | 82 | 77 | 77 | 0 |
| PreToolUse Bash `git commit -m x` (rev-parse + diff --cached) | 126 | 124 | 123 | 118 | 121 | 2 |
| PreToolUse Bash `git add -A && git commit -m x` (+ status --porcelain) | 170 | 151 | 153 | 165 | 149 | 2 |
| PreToolUse Bash `echo x > Docs/Reviews/y.md` (F4) | 77 | 78 | 86 | 84 | 82 | 0 |
| PreToolUse Bash `bash -c 'git push'` (F5) | 104 | 97 | 101 | 104 | 99 | 2 |
| PreToolUse PowerShell `git status; git push` | 100 | 108 | 109 | 108 | 111 | 2 |
| PreToolUse Bash `ssh crimescene-ec2 uptime` (G11) | 87 | 82 | 98 | 85 | 85 | 2 |
| PreToolUse spawn_task (R4) | 86 | 85 | 86 | 86 | 98 | 2 |
| UserPromptSubmit prompt (접두어 없음) | 92 | 81 | 81 | 80 | 79 | 0 |
| SessionStart resume | 85 | 79 | 75 | 75 | 78 | 0 |

git 원시 명령: `rev-parse` 17~20, `diff --cached -z` 18~22, `diff -z` 20~24, `status --porcelain -z` 26~29 ms(워크트리). **메인 트리(Library 포함)** `status --porcelain -z` 26~30 ms, `diff --cached` 18~22 ms(읽기 전용 3회). 명세 완료 기준 "각 1초 미만" 충족. S2 측정치(85~196 ms)와 같은 범위.

## 3. 1차 S3 결함 F1~F12 해소 확인

근거 열의 줄 번호는 이 커밋 `harness_lib.py` 기준. "재현" 은 `recheck_result.md` 의 묶음 이름(임시 저장소, 명령은 실행하지 않고 훅 판정만) 또는 1장의 실제 유발.

| # | 1차 발견 | 판정 | 코드 위치 | 재현 |
|---|---|---|---|---|
| F1 | PowerShell 도구 미검사 | **해소** | `settings.json` matcher `Bash\|PowerShell`; `session_rules.py:63-71` `cfg_shell_tools` 로 `shell="powershell"`; `split_command(shell)` :860(백틱 이스케이프, `{ }`·`&` 경계), `_tokenize_ps` :1114, `_PS_WRITE_CMDLETS` :1281 | 1장 실제 유발(G7, 로그 도구명). 묶음 F1 15건: `git push`, `;` 연결, `if ($?) { git push }`, `& git.exe push`, main 트리 commit G3, `Set-Content` C2, `Remove-Item -Recurse -Force`·`rm -r -fo` G2, `git add …; git commit` G8, 따옴표·백틱 이스케이프 안은 미분리, Bash 에서 `powershell -Command`·`pwsh -c` 재귀 |
| F2 | `git add … && git commit` 에서 G4·G8 누락 | **해소** | `_rule_git` add 분기 :1712-1735 가 `_CTX["staged"][tree]` 에 가상 스테이징, `.`/`-A`/`-u` 는 `status_paths` :283; commit 분기 :1700 이 합산 | 묶음 F2 13건: 경로·`.`·`-A`·`--all`·`-u`·개행·`;` 모두 G8, 팀원 폴더·Packages 는 G4, `cd Docs && git add .` 는 하위 폴더만 → 허용, `cd Assets && git add .` G8, `git -C` 다른 트리도 트리별 집계, 명세 있으면 통과 |
| F3 | 커밋 경로 인자 소문자화로 G8 누락 | **해소** | `rel_path` :150 원본 대소문자 유지, `_check_integration_spec` :1892 `match_any(["Assets/","Server/"])` | 묶음 F3: `-- 경로`, 경로 직접, `--only` 소문자 입력 모두 G8. 문구에 원본 대소문자(`Assets/Jiho/A.cs`, `Docs/Specs/A.md`) |
| F4 | 셸 파일 쓰기 미검사 | **해소** | `_extract_redirects` :1178, `_bash_write_targets` :1245, `_ps_rule` :1327, `_judge_write` :1354 → `_decide_edit`; `git rm/mv/restore/checkout --` :1758-1775 | 1장 실제 유발(R1). 묶음 F4 37건: 12종 쓰기(리다이렉션 2형·히어독·`sed -i`·`tee`·`cp`·`mv`·`rm`·`git rm`·`git checkout --`·`git restore`) C2, `.unity` C1, `Server/` R1, 허용 경로·저장소 밖·`/dev/null`·`2>&1`·`$변수` 경로·읽기 `sed -n` 통과, 브레인 히어독 Docs 쓰기 통과, PowerShell 5종 |
| F5 | 래퍼 뒤 git 미검사 | **해소** | `_WRAPPERS` :1235, `_judge_wrapper` :1418, `_judge_shell_c` :1454, `_judge_interpreter` :1465, `_judge_code_string` :1473, `_judge_npm` :1502 | 묶음 F5/F6 34건 G7: `bash -c`·`sh -c`·`eval`·`env`·`command`·`exec`·`time`·`nohup`·`xargs`·`sudo`·`timeout`·`nice`·`python -c`·`python3 -c`·`node -e`·`bash <<EOF`·`python - <<EOF`·`npm run push/deploy`. 오탐 없음: `print('digits')`, `print('legit push')`, `echo 'git push' \| cat`, `npm run lint`, `command -v git`. `python push.py` 는 통과(의도적 우회, 명세 밖) |
| F6 | `$( )`·백틱·`{ }`·`if/for` 미검사 | **해소** | `extract_substitutions` :1006, `_strip_keywords` :1067, `expand_segments` :1075, `split_command` 단독 `&` 경계 | 위 묶음: `$( )`·백틱·`"$( )"`·`{ }`·`if/then`·`for/do`·`while/do`·`!`·`\|\|`·`( )`·`&` 개행 모두 G7. 표준 커밋 형식 `-m "$(cat <<'EOF' … git push … EOF)"` 통과, 비인용 히어독 본문 `git push` 도 통과(F17 오탐 해소) |
| F7 | `gh api` 머지 미검사 | **해소** | `_rule_gh` :1949 `_GH_API_MERGE_RE` | 묶음 F7: REST 2형·GraphQL 전 역할 G6, `pulls/1/files` 통과, 프로젝트 밖 저장소에서도 G6 |
| F8 | push 변형(`-uf`, `+ref`, `--mirror`) | **해소** | `_push_force` :1631, `_push_targets_main` :1641 | 묶음 F8 7건 G2(`-uf`·`-fu`·`+main`·`+feat/x`·`--mirror`·`--force-with-lease`·`--force-if-includes --force`), `feat/x:main` G3, `-u origin feat/x` 통과 |
| F9 | `git stash save` | **해소** | :1670 G1 목록에 `save` | 묶음 F9 전 역할 G1, `stash push -u -m` 통과 |
| F10 | git 실패·timeout 시 fail-open | **해소** | `_run` :234 `_error()`, `current_branch`/`staged_files`/`status_paths` 가 None, `_git_fail_block` :1610 → **G9**; commit·push·merge/rebase·`gh pr create`·R3 편집 :1691,:1699,:1738,:1965,:826. `session_rules.py:87-88` 이 `ctx_errors()` 를 `ERROR` 로 로그, 내부 예외는 :100-107 `ERROR EXC` + exit 1. `_GH_TIMEOUT=8`, 훅 timeout 15 | 묶음 F10: 항상 실패하는 가짜 git 으로 commit·push·merge·`gh pr create`·`add -A && commit`·s2 commit·**integration Edit(R3 브랜치 불명)** 모두 G9, 로그에 `ERROR G9 git rev-parse … 실패(exit 1)`. 6초 지연 git 으로 3초 timeout → G9, 로그 `TimeoutExpired`. 읽기 `git status` 와 G1 은 git 없이도 그대로. 설정 손상(`harness.local.json` `roles` 문자열) 주입 → Edit exit 1 + stderr `하네스 훅 내부 오류(session_rules.py)` + 로그 `ERROR EXC AttributeError`(`perf_result.md`) |
| F11 | `--once` 토큰이 다른 규칙 차단에도 소비 | **해소** | `_released` :537 는 `pending_overrides` 에만 기록, `decide` :566 가 허용일 때만 `_consume_pending` | 묶음 F11: C1 토큰이 R0·R1 차단 뒤 남고, integration 허용 뒤 소비, 다음 호출 C1. `role.py allow R3 --once` 도 같은 동작(묶음 R3) |
| F12 | 프로젝트 밖 저장소에도 역할별 git 규칙 | **해소** | `project_main_root`/`is_project_tree` :177-194, `_rule_git` :1683 `if not in_project: return _allow()`, `_rule_gh` :1961, `_decide_edit` :627 | 묶음 F12 27건: 스크래치패드 임시 저장소에서 s3·brain·미선언의 commit·`add -A && commit`·`checkout -b`·리다이렉션·Edit 허용, G1·G2(`stash`·`push --force`·`reset --hard`·`rm -rf`) 유지, `push origin main` 도 허용(G3 없음), 자기 워크트리 commit 은 G7 유지. 다른 클론 `CrimeScene`(스크래치패드) 에서 `push origin main` 허용 = S2 결정 9(원격 URL 비교 없음) 그대로 |

## 4. 신규 규칙 실측

| 규칙 | 실측 | 결과 |
|---|---|---|
| **R3** 통합 명세 편집 허용 목록 | 임시 저장소 feat-x 에 `Docs/Integration/Integration_test.md`(`- 대상 브랜치: feat/x`, `## 편집 허용 파일` 에 `Assets/Main/Foo.cs`·`Assets/Jeong/Scripts/A.cs`·`Server/**`) 커밋. integration 으로 Edit `Assets/Jeong/ChatManager.cs` → **R3** 문구에 `편집 허용 파일`·`Integration_test.md`·`feat/x`. 목록 안 `Assets/Main/Foo.cs`·`Assets/Jeong/Scripts/A.cs`·`Server/new.js`(glob) 허용. `Docs/Reviews/new.md`·`Docs/Integration/Integration_test.md` 허용(Docs/** 항상). `.claude/settings.json`·`.claude/hooks/harness_lib.py` 는 역할 허용이지만 목록 밖 → R3. `.unity` 는 C1, `CLAUDE.md` 는 R1 이 우선. 셸 쓰기(`echo >`, `git checkout --`, `git mv`, PowerShell `Set-Content`) 도 R3. `HARNESS_SKIP_SPEC_CHECK=1` 통과, `role.py allow R3 --once` 첫 호출 통과·둘째 R3. 절 없는 명세(feat-y) → `Assets/Main/Foo.cs` R3 문구 `절 없음`, Docs 허용. 명세 없는 브랜치·메인 트리 main → R3 문구 `없음`. 표 형식(첫 칸 백틱)·백틱 없는 glob·번호 목록 인식, 다음 절(`## 절차`)의 항목은 제외 | **통과** |
| **R4** spawn_task 브레인만 | 1장 실제 유발(s3, 차단, 칩 없음). 임시 저장소: s2·integration·미선언 R4(문구에 `브레인`), brain 허용 | **통과** |
| **R5** 통합 잠금 | integration 이 임시 메인 트리에서 `git checkout feat/x` → `.claude/.integration_lock` = `{"branch":"feat/x","session_id":"s3-recheck-0001","tree":…,"at":…}`. 다른 세션 ID 로 워크트리 cwd 의 `role.py prompt`(접두어 없는 "안녕") 출력: `[하네스] 메인 트리가 통합 중이다(브랜치 \`feat/x\`, 세션 s3-reche, 2026-09-14T14:33:51). 통합 세션이 main 으로 돌아올 때까지 메인 트리에서 커밋하지 않는다(GitHub Desktop 포함). …`. `session-start`(startup) 출력에도 브랜치. `role.py lock` 출력 동일. `git checkout main` → 삭제, 이후 prompt 출력 없음. `switch -c feat/z`·`checkout -b feat/w origin/main` 기록, `switch -` 는 기록 안 함(이전 값 유지), `checkout main -- <경로>` 는 경로 쓰기(R3), 워크트리 체크아웃은 기록 안 함, s2 는 G7 이라 기록 없음, PowerShell 경유도 기록, `role.py lock clear`(워크트리에서 실행) 가 메인 잠금 삭제 | **통과** |
| **G10** `.pem`·`.ppk` | `.gitignore` 에 `*.pem`·`*.ppk`·`.claude/.integration_lock` 확인. Write `Server/key.pem`·`Server/deploy.ppk`·`key.PEM`·`Server/.env.local` × integration·s2·brain 모두 C4. `echo x > Server/key.pem`, `git add Server/key.pem`, 미추적 key.pem 이 있을 때 `git add -A && git commit`·`git add . && git commit`(문구에 `key.pem`), `git commit -m x -- Server/key.pem` 모두 C4 | **통과** |
| **G11** ssh/scp | 1장 실제 유발(s3, 허용 호스트·다른 호스트 모두 차단, 접속 없음). integration: `ssh crimescene-ec2 "pm2 restart …"`, `-i … -p 22 ubuntu@15.165.65.99 '…'`, `-o StrictHostKeyChecking=no`, `-t`, `-tt -v`, `scp … crimescene-ec2:/…`, `scp -r ubuntu@15.165.65.99:… Docs/Reviews/`, 로컬 `scp a b`, `scp C:\x\a.js host:` 허용. s2·s3·brain·미선언 은 ssh·scp G11(문구 `통합`). integration 의 `other-host`(문구에 호스트명)·`root@15.165.65.99`·`-l ubuntu 15.165.65.99`(S2 5장 18 대로 차단)·`-p 2222 ubuntu@10.0.0.5`·호스트 없음·`scp … ubuntu@other:` G11. `time ssh`·`bash -c "ssh …"`·PowerShell `ssh`·`& ssh`·`ssh.exe`·절대경로 `OpenSSH/ssh.exe`·프로젝트 밖 cwd 에서도 동일 | **통과** |
| **12-3(1)** 해제 변수와 R1 | brain `HARNESS_ALLOW_TEAM_PATHS=1` Edit `Assets/Jiho/A.cs` → R1(문구 `해제 변수(…)는 s2·통합 역할에서만`), s3 `HARNESS_ALLOW_SCENE_EDIT=1` `.unity` → R1, integration·s2 는 허용, brain 자기 경로 `Docs/Specs/A.md.meta` 는 허용, 미선언은 R0 | **통과** |
| 접두어 선언·재선언 | `역할:[브레인]`·`역할: [S3 검증]`·`역할: [통합 라운드6]`·앞 공백 인식. 같은 세션이 다른 역할 재선언 → exit 2, 문구 `새 세션`. `역할: [s2 채팅]` 소문자는 여전히 미인식(1차 F16, 미수정 선언대로) | 통과 |

## 5. 명세와 다른 점 18건 판정 (S2 보고서 5장)

| # | S2 결정 | 판정 | 근거 |
|---|---|---|---|
| 1 | R3 해제 = `HARNESS_SKIP_SPEC_CHECK`(G8 과 공유), `allow R3 --once` | **채택** | 실측 통과(4장 R3). 통합 명세 검사 둘을 한 스위치로 끄는 것이 운용상 단순 |
| 2 | R3 에서 `Docs/**` 항상 허용, 그 외 역할 허용 경로는 목록에 있어야 | **채택** | 통합 보고서를 명세에 매번 적을 이유가 없다. `.claude/**` 를 목록에 넣어야 훅 수정이 되는 점은 12-6 템플릿 안내에 한 줄 |
| 3 | F7 `gh api` 머지는 프로젝트 밖에서도 차단 | **채택** | 원격 PR 머지는 트리와 무관. 실측 차단 |
| 4 | F4 대상에 `touch`·`mkdir`·`rmdir`·`unlink`·`truncate`·`ln`·`dd of=`·`git mv` 추가, `$` 경로·`-`·`/dev/null`·`NUL`·`$null` 미판정 | **채택** | 비용 없음. `$` 미판정은 `> $PWD/Assets/Jiho/A.cs` 같은 우회를 남기지만 값을 모르는 훅이 막을 방법이 없고 오탐(`tee "$S/…"`)이 더 해롭다(🟢 G-6) |
| 5 | F4 폴더 대상(`git checkout -- Assets`, `cp -r x Assets/`) 은 폴더 경로로 판정, `git checkout -- .` 는 s2·s3 차단 | **채택** | 실측 `cp -r Docs Assets/Jiho/` C2, `git checkout -- .` R1. s3 가 자기 워크트리를 되돌릴 일은 없고, 필요하면 `git restore --staged` 는 통과 |
| 6 | F5 `python -c`·`node -e` 는 코드 문자열에서 `git`/`gh` 단어 뒤 토큰을 정규식으로 뽑아 판정, `npm test/start` 도 스크립트 판정, `xargs git` 은 G7 | **채택** | 오탐 검사 통과(`print('digits')`, `'legit push'`). 문자열 안 `git push` 문구는 걸릴 수 있다는 S2 주석 그대로. `python push.py` 우회는 명세 범위 밖으로 남긴다 |
| 7 | F6 히어독 본문 미판정, 셸·인터프리터에 먹이는 본문만 판정 | **채택** | 표준 커밋 형식 통과 실측, `bash <<EOF`·`python - <<EOF` 차단 실측 |
| 8 | git 조회 실패 차단을 **G9** 로 번호 부여, `gh pr create` 도 G9, Edit 훅 timeout 도 15초 | **채택 + 브레인 반영** | 동작은 맞다. 명세 4장 규칙 표에 G9 행이 없으므로 브레인이 명세·CLAUDE.md 6-8 에 번호를 적는다 |
| 9 | F12 는 `CLAUDE_PROJECT_DIR` 의 저장소 메인 트리와 대상 트리의 메인 트리 비교, 원격 URL 비교 없음 | **채택** | 실측 통과. 다른 클론에서 CrimeScene 푸시는 못 막는다(실측 허용) — 의도적 우회 범주. Claude Code 문서상 `CLAUDE_PROJECT_DIR` 은 세션 시작 프로젝트 루트로 고정(칩 워크트리 세션은 워크트리 루트, 1차 S3·이 세션 실측)이므로 기준이 흔들리지 않는다 |
| 10 | 12-3(1): brain·s3 는 해제 변수가 있어도 자기 허용 경로 안이면 허용, 밖이면 R1 | **채택** | 명세 문구("R1 유지") 그대로이면서 `Docs/x.md.meta` 같은 자기 경로는 풀린다. 실측 통과 |
| 11 | R5: 체크아웃 실패 시 잠금 잔존 → `role.py lock clear`, `switch -`·워크트리 체크아웃 미기록, prompt 마다 안내 | **채택** | 실측 통과. 브랜치가 아닌 대상(`HEAD~1`, 태그)도 그대로 기록되는 점은 🟢 G-4 |
| 12 | R4 미선언도 차단 | **채택** | 미선언이 칩을 뿌릴 이유가 없다 |
| 13 | G10: C4 를 스테이징에도 적용, `Read(**/*.pem)`·`Read(**/*.ppk)` deny 추가 | **채택** | 실측 통과. Read 규칙 문법은 Claude Code 문서상 gitignore 식 `**` 지원(7장) |
| 14 | s2 `edit_allow` 에 `.claude/settings.json`·`.claude/harness.json`·`.gitignore` 추가 | **채택(전제)** | 브레인 지시대로 채택 전제. 명세 3-2 표 갱신은 브레인. `harness.json` 실제 값 확인 |
| 15 | 1차 🟢 중 F14·F17·F18 일부 해결, F13·F15·F16·F19~F22 미수정 | **채택** | 선언대로임을 실측(7장 회귀 표). 미수정 항목은 모두 🟢 였다 |
| 16 | `role.py allow` 안내 문구에 "다른 규칙으로 차단되면 토큰은 남는다" | **채택** | F11 동작과 일치 |
| 17 | `settings.json` `permissions.allow` ssh 두 줄 미적용 | **사용자 확인 대기(브레인 결정 그대로)** | 없는 상태를 결함으로 보지 않는다. 훅 G11 은 두 줄과 무관하게 동작함을 실측. 두 줄이 없으면 통합 세션의 `ssh crimescene-ec2` 가 훅은 통과하되 auto 분류기에 물릴 수 있다(8장 항목 8) |
| 18 | G11 호스트 정확 일치, `-l ubuntu 15.165.65.99` 는 차단 | **채택** | 실측 차단. CLAUDE.md 6-6 의 두 형태만 허용하는 것이 명세와 같다. 통합 세션이 `-l` 형태를 쓰지 않도록 6-8 에 한 줄 |

## 6. 발견 목록

심각도: 🔴 통합 차단 / 🟡 통합 후 수정 또는 브레인 범위 결정 / 🟢 참고. 🔴 없음.

### 🟡

| # | 발견 | 위치 | 재현 | 권고 |
|---|---|---|---|---|
| Y-1 | **키 파일의 복사·전송 원본은 검사하지 않는다.** integration 의 `scp ~/.ssh/k.pem crimescene-ec2:/tmp/`(허용 호스트로 키 전송) 와 `cp ~/.ssh/k.pem Server/`(대상이 폴더라 확장자 없음) 가 통과한다. 12-4 G11 의 "키 파일은 사용자의 ~/.ssh/ 에만 두고 저장소·세션에 넘기지 않는다" 를 훅이 절반만 본다(대상 경로가 `.pem` 이면 C4, 저장소 안 `.pem` 은 `.gitignore`·스테이징 C4 로 커밋은 막힌다) | `harness_lib.py:1354` `_judge_write`(대상만), `_rule_ssh` :2000(호스트만) | 묶음 G10 `cp ~/.ssh/k.pem Server/`, `scp ~/.ssh/k.pem crimescene-ec2:/tmp/` ALLOW | 명세 밖이므로 브레인 결정. 넣는다면 `cp`·`mv`·`scp`·`Copy-Item` 의 **원본 인자**에도 `_is_secret` 을 적용해 C4(해제 변수 없음). 몇 줄 규모 |
| Y-2 | **G11 이 `ssh`·`scp` 만 본다.** `sftp crimescene-ec2`, `rsync -e ssh Server/ crimescene-ec2:/app/`, `plink`/`pscp` 는 어느 역할이든 통과한다. 명세 12-4 문구 그대로라 위반은 아니지만, 배포 스크립트가 rsync 로 바뀌면 G11 이 비게 된다 | `_REMOTE_CMDS = ("ssh", "scp")` :1237 | 묶음 G11 `sftp`·`rsync`·`plink`(s3) ALLOW | 브레인이 범위를 정하면 `harness.json` 에 `remote_commands` 키로 빼고 `sftp`·`rsync`(원격 인자 있을 때)·`plink`·`pscp` 추가. `ssh -J <점프>`·`-o ProxyCommand=` 는 허용 호스트로 가는 한 통과(실측)하는데 이것도 정책 판단 |

### 🟢

| # | 발견 | 위치 |
|---|---|---|
| G-1 | `role.py` 의 내부 예외 로그가 훅 입력 `cwd` 가 아니라 **프로세스 cwd** 기준 트리에 남는다. 이 세션 실측: 스크래치패드에서 `role.py prompt` 에 잘못된 정규식(`harness.local.json` `role_prefixes`)을 주자 exit 1 + stderr 는 정상인데 `ERROR EXC` 줄이 스크래치패드 `.claude/harness.log` 에 생겼다. 실제 Claude Code 는 프로세스 cwd 가 세션 cwd 라 문제없고 CLI·테스트에서만 어긋난다. `session_rules.py` 는 `_LAST["cwd"]` 를 써서 맞다 | `role.py:214` `lib.log(os.getcwd(), …)` |
| G-2 | `_run` 의 3초 timeout 은 직접 자식만 죽인다. 가짜 `git.cmd`(자식 python 이 6초 대기) 로 재면 G9 판정까지 6.2초가 걸렸다(파이프를 쥔 손자 프로세스 때문). 실제 `git.exe` 는 단일 프로세스라 해당 없음. 참고로 Claude Code 문서상 훅 timeout(15초) 초과는 **차단이 아니라 진행**이므로, git 이 15초 넘게 멎으면 fail-open 이 남는다(12-2 F10 의 설계 한계, 문서 확인) | `harness_lib.py:229-240` |
| G-3 | 테스트 `test_T30_…` 끝의 "훅 내부 예외도 ERROR 로그" 부분은 `tool_input` 이 dict 가 아닌 입력을 주는데 이건 `session_rules.py:56` 이 정상 처리하는 경로라 예외가 아니다(exit 0 만 검사). 실제 예외 경로(exit 1 + `ERROR EXC`)는 자동 테스트에 없다. 이 세션이 설정 손상으로 수동 확인함(3장 F10). 후속에 `harness.local.json` 손상 케이스를 테스트로 추가 권고 | `tests/test_session_rules.py:606-609` |
| G-4 | R5 가 `git checkout HEAD~1`·태그처럼 브랜치가 아닌 대상도 `branch` 로 기록한다(실측 `"branch": "HEAD~1"`). 안내문이 어색할 뿐 해롭지 않다 | `_branch_target` :1647 |
| G-5 | `cd ~ && git push`(s2) 가 이제 통과한다. 1차 F18(`~` 미확장으로 워크트리 아래로 봄) 이 `_abs_path` 의 `expanduser` 로 바뀌면서 홈 폴더 = 프로젝트 밖 → F12 대로 G1·G2 만 적용. F12 와 일관되므로 결함 아님 | `_abs_path` :96 |
| G-6 | `$` 가 든 리다이렉션·복사 대상(`> $PWD/Assets/Jiho/A.cs`) 과 `python -c "open('…').write()"` 는 판정하지 않는다(S2 결정 4·6, 의도적 우회 범주). `echo 'git push' \| cat` 은 오탐 없음 | `_extract_redirects` :1184 |
| G-7 | 1차 🟢 중 미수정 선언 항목 실측: F13 `Server/.environment.js` 여전히 C4, F15 s2 가 다른 claude 워크트리에 `git -C … commit` 허용, F16 소문자 접두어 미인식, F19 `gh pr merge <URL>` 은 "번호" G6, F20 `Git Push` 통과(git 이 거부), F22 stdin 비 JSON 은 exit 0 무기록. 모두 1차 판정(참고) 유지 | - |
| G-8 | `harness.json` 새 키 6개(`shell_tools`, `spec_edit_section`, `integration_lock`, `secret_extensions`, `ssh_roles`, `ssh_allowed_hosts`)의 값이 코드 기본값(`DEFAULT_*`)과 동일함을 스크립트로 확인. 키를 지워도 같은 동작 | `harness_lib.py:60-66, 1978-1979` |
| G-9 | `settings.json`·`harness.json` 은 유효한 JSON(`json.load`). PreToolUse matcher 3개, timeout 15·15·15. deny 14줄. Claude Code 문서(`permissions.md`)상 `PowerShell(<접두어>*)` 는 Bash 와 같은 접두어 문법으로 유효하고 `Read(**/*.pem)` 은 gitignore 식 패턴으로 유효하다. 잘못된 규칙은 로딩을 깨지 않고 시작 시 경고만 낸다. 훅 matcher 의 `Bash\|PowerShell`·MCP 도구명 정규식도 유효, `timeout` 단위 초, exit 2 = 차단 + stderr 표시 | `.claude/settings.json` |
| G-10 | 통합 명세 파일 7개 중 2026-09-13 이전 4개는 `대상 브랜치:` 가 없다(옛 형식). 훅은 `대상 브랜치:` 가 없는 파일을 무시하므로 영향 없다. 최근 2개(`Integration_2026-09-14_LoginRecoveryDeploy.md`, `Integration_2026-09-14_NotebookToggle.md`) 는 이미 `## 편집 허용 파일` 절이 있어 R3 와 맞물린다 | `Docs/Integration/Integration_*.md` |
| G-11 | 규약: 훅 3개·테스트·설정에 이모지 없음(코드포인트 스캔), 주석 한국어(영문 줄은 `# ----` 구분선과 `# F5·F6` 같은 표식뿐), import 는 `datetime fnmatch json os re shlex shutil subprocess sys traceback` + 테스트의 `stat tempfile unittest` 표준 라이브러리만. 변경 범위는 `.claude/`·`.gitignore`·`Docs/Reviews/` 3곳(10 파일, `git diff --stat origin/main`), Unity 코드·씬·`Server/`·`Docs/Specs`·`CLAUDE.md` 불변 | - |

## 7. 회귀·품질

| 항목 | 결과 |
|---|---|
| 1차 S3 🟢 항목 재확인 | 6장 G-7. F14(원본 대소문자 표시)·F17(히어독 오탐)·F18(cd 확장) 은 해결됨을 실측 |
| 기존 규칙 회귀(임시 저장소) | T03·T04·T08·T14·G5·G6(가짜 gh 로 PR 12 차단·13 허용·14 브레인 허용·번호 없음·gh 실패·`--admin` 무관)·R2·T18·T19·읽기 14종 모두 1차와 동일 판정 |
| 예외 경로가 모두 `ERROR` 로 남는가 | `session_rules.py`: git/gh 실패는 `ctx_errors()` → `ERROR <규칙>`, 내부 예외는 `ERROR EXC`(둘 다 실측). `role.py`: 내부 예외 `ERROR EXC`(로그 트리는 G-1). 조용히 넘기는 것: `harness.json` 손상(훅 옆 기본값으로 대체, 무기록), `Docs/Specs` 읽기 실패(명세 없음으로 G8·R3 차단, 무기록), `lib.log` 의 OSError(로그 자체 실패라 기록 불가). 판정에 영향 주는 실패는 전부 차단 쪽이다 |
| `harness.json` 새 키 기본값 | 6개 동일(G-8) |
| `settings.json` | 유효 JSON, deny 문법 유효(G-9) |
| 이모지·주석·의존성 | 규약 준수(G-11) |
| 성능 | 2장. 1초 미만 |

## 8. 통합 확인 목록 (S2 보고서 8장 11건을 다듬음)

S3 가 이 세션에서 이미 확인한 것은 뺐다: PowerShell 도구 판정·로그(2), R4 실제 호출 차단(3), 메인 트리 `git status --porcelain` 시간(6, 26~30 ms), `allow R3 --once`·`HARNESS_SKIP_SPEC_CHECK` 동작(9), deny 패턴 문법(7, 문서 확인). 통합 세션이 **실제 Claude Code 에서만** 확인할 수 있는 것만 남긴다.

1. **세션 재시작.** `settings.json` 은 세션 시작 시 읽히므로 통합 세션은 통합 브랜치를 메인 트리에 체크아웃한 뒤 **새 세션**을 열어 첫 메시지를 `역할: [통합]` 으로 시작한다. 확인: SessionStart 안내(`[하네스] 역할 미선언 상태로 시작한다 …`)와 UserPromptSubmit 자동 선언(`[하네스] 역할 선언: integration (통합) …`) 이 컨텍스트에 보이는지. 같은 세션에서 `역할: [브레인]` 을 보내 exit 2 문구가 사용자에게 어떻게 표시되는지 한 번.
2. **R3.** 이 통합의 명세 `Integration_*.md`(브레인 작성) 에 `- 대상 브랜치:` 와 `## 편집 허용 파일` 절이 있고 `.claude/**` 가 목록에 있는지 통합 시작 전에 확인. 목록 밖 파일(예: `Assets/Jeong/Scripts/ChatManager.cs`) Edit 시 `차단(R3)` 문구가 도구 결과에 보이는지 한 번.
3. **R5.** 메인 트리에서 `git checkout <통합 브랜치>` 뒤 `.claude/.integration_lock` 생성, **다른 세션**(브레인 등)의 다음 프롬프트에 `[하네스] 메인 트리가 통합 중이다(브랜치 …)` 가 보이는지. `git switch main` 뒤 삭제. 체크아웃이 실패했으면 `python .claude/hooks/role.py lock clear`.
4. **G11 허용 경로(통합 역할만 가능).** 사용자 확인 후 `settings.json` `permissions.allow` 에 `Bash(ssh crimescene-ec2 *)`·`Bash(ssh ubuntu@15.165.65.99 *)` 두 줄 추가(S2 5장 17). 그 뒤 `ssh crimescene-ec2 uptime` 이 훅을 통과하고 분류기 프롬프트 없이 실행되는지, `ssh other-host` 는 `차단(G11)` 인지. 두 줄이 없으면 훅은 통과시키되 분류기가 물어볼 수 있다. `-l ubuntu 15.165.65.99` 형태는 쓰지 않는다(차단).
5. **R4 브레인 허용 경로.** 머지 후 브레인 세션이 첫 칩을 배포할 때 통과하는지(임시 저장소로만 확인했다. 차단되면 matcher 가 브레인 `.role` 을 못 읽는 것이니 `role.py status` 로 바인딩 확인).
6. **커밋 형식.** `git add … && git commit` 한 줄과 `git commit -m "$(cat <<'EOF' … EOF)"` 표준 형식이 통합 역할에서 통과하는지 첫 커밋에서 확인(임시 저장소 실측은 통과). 출력 파일은 저장소 안(`> out.txt`)이 아니라 스크래치패드나 `Docs/Reviews` 로(F4). `git checkout -- .` 은 s2·s3 에서 막힌다.
7. **시작 경고.** 새 세션 시작 시 settings 파싱 경고가 없는지(있으면 `PowerShell(…)` 5줄과 `Read(**/*.pem)`·`Read(**/*.ppk)` 를 의심. 훅이 같은 것을 막으므로 지워도 구멍은 아니다).
8. **후속 S2 안내(브레인, CLAUDE.md 6-8).** 훅이 세션 도중 설치되는 S2·S3 칩은 `.claude/.session` 을 `python -c` 로 만들고 `role.py <역할>` 로 선언한다(리다이렉션은 R0 로 막힌다, 1장). PowerShell 도구·셸 쓰기·래퍼도 같은 규칙, G9, `.pem/.ppk`, R3 목록, R5 `lock clear`, 후속 S2 는 새 워크트리에서 cherry-pick.

## 9. 통합 가능 여부

**통합 가능.** 🔴 없음. 1차 S3 의 🔴 2건(F1·F2)과 🟡 10건이 모두 해소됐고, 신규 규칙 R3·R4·R5·G10·G11 이 명세대로 동작하며 R4·G11·F1·F4 는 실제 도구 호출로도 차단을 확인했다. 🟡 Y-1(키 파일 원본 검사)·Y-2(G11 프로그램 범위) 는 명세 밖 정책이라 브레인이 다음 라운드 범위로 정한다. 18건은 17번(사용자 확인 대기) 외 전부 채택 권고, 8번은 G9 를 명세 표에 적는 브레인 작업이 따른다. 이 판정은 권고이며 채택은 브레인이 한다.
