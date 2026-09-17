# 하네스 가이드 — Claude Code 를 세션 단위로 다루는 법 (5분 읽기)

정서윤용 요약. 규칙의 정본은 **`~/.claude/CLAUDE.md`**(사용자 홈, 모든 프로젝트 공통)와 `Harness/Harness_Thin.md`(설계) 이고, 저장소의 `CLAUDE.md` 에는 이 프로젝트의 바인딩(담당 폴더·편집 허용 경로·머지 범위·문서 지도)만 있다. 이 문서는 "어떻게 쓰면 되는지"만 짧게 적는다. 사용자 입장에서 상황별로 풀어 쓴 것은 `Harness_HowTo_2026-09-17.pdf`, 규칙 한눈에 보기는 `Harness_Overview_2026-09-17.pdf`. 2026-09-17 기준 (얇은 하네스, `Harness_Thin.md`).

---

## 1. 한 문장 원칙

**세션 하나 = 역할 하나.** 결정은 브레인이, 구현은 S2 가, 검증은 S3 가, 적용·PR·머지는 통합이 한다. 열려 있는 세션에 다음 일을 얹지 말고, 일의 종류에 맞는 세션에 말한다.

## 2. 세션 4종과 첫 메시지

| 역할 | 첫 메시지 시작 | 하는 일 | 절대 안 하는 일 |
|---|---|---|---|
| 브레인 | `역할: [브레인] …` | 기획, 명세, 칩 배포, 결과 검토·채택, 다음 라운드, `Docs/`·`CLAUDE.md` 커밋 | 코드·씬·프리팹 수정, 코드 브랜치 커밋 |
| S2 | `역할: [S2 <모듈>] …` | 명세 한 개 범위 구현, 보고서 | 명세 밖 파일, 씬, 남의 폴더, 푸시·PR, **칩 배포** |
| S3 | `역할: [S3 검증] …` | 테스트·리뷰·컴파일, 보고서 | 기능 수정, 코드 커밋, 칩 배포 |
| 통합 | `역할: [통합] …` | 통합 명세대로 적용, 씬 연결, Play Mode, PR, 승인 후 머지, 배포, Jira 전달 | `CLAUDE.md` 수정, 명세 없는 통합, 검증 생략 결정 |

첫 메시지 접두어는 규약이다. 2026-09-17 부터 기계가 읽지는 않지만, 사람과 세션이 읽는다. 칩은 브레인이 쓰므로 **역할과 금지는 칩 첫 줄에** 적힌다 — 그것이 역할 경계를 지키는 유일한 장치다.

## 3. 무엇을 어느 세션에 말하나

| 상황 | 말할 세션 |
|---|---|
| "이거 왜 이래?", "이 에러 뭐야?", "어떻게 할까?" | **브레인** |
| "이 결과 채택해도 돼?", "검증 건너뛰자", "규칙 바꾸자" | **브레인** |
| "명세대로 적용해서 PR 올려", "머지" 승인 | 통합 |
| 티켓 만들기·상태 바꾸기 | Jira 관리 세션 |
| DB 접속, EC2 배포 같은 손작업 | 사용자가 직접(SSH·Workbench). 확인은 브레인에 |

다른 세션에 결정성 질문을 하면 그 세션은 "브레인 세션에 넘긴다"고 답해야 정상이다. 그렇게 답하지 않고 직접 하려 들면 멈추고 브레인에 알린다.

## 4. 라운드 흐름 (7단계)

```
브레인 명세 → [S2 칩] 구현 → [S3 칩] 검증 → 브레인 통합 명세(대상 브랜치: …) → [통합 칩] 적용·PR → 승인 → 머지 → 통합이 Jira 세션에 전달 → 브레인이 문서 반영 → 통합이 워크트리·브랜치 정리
```

- **칩**(spawn_task)은 브레인만 만든다. 클릭하면 새 워크트리에서 새 세션이 열린다. 칩이 끝나면 브레인에 알림이 온다.
- 통합 명세 첫 항목에 `- 대상 브랜치: feat/…` 를 적는다. 통합 세션은 이 문서 없이 통합을 시작하지 않는다(규약 2장 결정 경계).
- 검증 생략은 브레인과 사용자가 정한다. 통합 세션이 "제가 직접 검증했으니 머지"라고 하면 규칙 위반이다(2026-09-11 사례).

## 5. 메인 트리와 워크트리

- **메인 트리(`C:\Unity\Workspace\CrimeScene`)는 Unity 에디터와 통합 세션의 것이다.** 브레인·S2·S3 는 `.claude/worktrees/` 아래 자기 워크트리에서만 일한다.
- 통합 세션이 Unity 검증을 위해 메인 트리를 다른 브랜치로 바꿔 두는 동안 **사용자는 메인 트리에서 커밋하지 않는다** (GitHub Desktop 포함). 2026-09-14 에 그 사이 만든 커밋 `1ca7691 "Size change"` 가 머지에서 빠져 고아가 됐다. 손댈 일이 있으면 통합 세션에 말해서 그 세션이 커밋하게 한다.
- 워크트리·`claude/*` 브랜치 정리는 통합 세션이 사용자 확인 후 한다.

## 6. 기계가 막는 것과 규약으로 지키는 것 (얇은 하네스, 2026-09-17)

역할 추적 훅은 제거했다. 근거와 전체 표는 `Harness_Thin.md` 1·4장.

| 기계가 막는다 (`permissions.deny` · `git_guard.py`) | 규약으로 지킨다 (칩 첫 줄 · 결정 경계) |
|---|---|
| `.unity`·`.prefab`·`.meta` 텍스트 편집 (`> 파일` 리다이렉트 포함) | 역할 밖 경로 편집 (브레인의 코드, S2 의 문서, 통합의 명세 밖 파일) |
| 팀원 폴더·`Assets/Main`·`Packages`·`ProjectSettings` 텍스트 편집 | S3 의 코드 수정·커밋 |
| `.env`·`.pem`·`.ppk` 읽기 | 통합 명세 없는 통합, 검증 생략 결정 |
| `push --force`·`reset --hard`·`clean -f`·`rm -rf`, 맨 stash 호출 | 브레인 외 세션의 칩 배포 |
| 기본 브랜치에서 `git commit`·`git push` | 채팅 승인 없이 머지 |
| 씬·팀원 폴더·`.claude/`·`.gitignore` 가 섞인 PR 을 Claude 가 머지 | 세션 간 결과 품질 (→ S3 검증이 잡는다) |
| 메인 트리가 다른 브랜치일 때 프롬프트에 안내 | 사용자가 GitHub Desktop 으로 메인 트리에 커밋 |

- Bash 규칙은 명령 문자열 매칭이라 `sh -c`·`git -C`·`cd <다른 저장소> &&` 같은 우회는 못 막는다. **실수 방지선이지 보안 경계가 아니다.**
- `File is in a directory that is denied by your permission settings.` 또는 `Permission to use Bash with command … has been denied.` 가 나오면 **`permissions.deny` 에 걸린 것**이다. Claude Code 고정 문구라 어느 규칙인지 말해 주지 않는다 — 홈과 저장소 `settings.json` 의 deny 를 읽는다. 훅 차단은 `차단(G-main)`·`차단(G-merge)` 로 시작한다.
- 훅이 고장 나면 열린다. `python` 이 없는 PC 에서는 훅 항목이 동작하지 않는다.
- 설정은 **새 세션부터** 적용된다. 설정을 바꾼 PR 이 머지되면 열려 있던 세션은 새로 연다.

## 7. 자주 하는 실수 (실제 사례)

1. 통합 세션에 규칙 개정을 시킴 → `CLAUDE.md` 는 브레인만. (09-11)
2. 통합 세션이 검증 생략을 스스로 결정 → 브레인·사용자 결정. (09-11)
3. 통합 명세 없이 통합 시작 → 브레인이 먼저 명세. (09-11)
4. Jira 세션에 "프로젝트 전체 상태 정리" 를 얹음 → 한 세션 한 목적. 큰 일은 브레인이 나눈다. (09-11)
5. 통합 세션에 에러 원인을 물음 → 브레인에. (09-14)
6. S2 세션에 "S3 배포해 줘" → 배포는 브레인. (09-14)
7. 통합 세션이 메인 트리를 다른 브랜치로 둔 사이 사용자가 거기서 커밋 → 커밋 고아. (09-14)

## 8. 치트시트

```
# 문서 PR 머지 (docs/* 는 승인 없이) / 담당 PR 은 채팅에서 "머지" 후
gh pr merge <번호> --merge --delete-branch --admin

# 씬·설정·팀원 폴더가 섞인 PR 은 훅이 막는다 → 사용자가 직접 머지

# 안전장치가 있는 곳
~/.claude/settings.json          permissions.deny (공통) + 훅 등록
~/.claude/hooks/git_guard.py     훅 본체 (상태 없음)
~/.claude/hooks/task_guard.py    작업 그래프·상태 (상태 파일: <메인 트리>/.git/task_state.json)
<저장소>/.claude/settings.json   permissions.deny (프로젝트)
<저장소>/.claude/guard.json      기본 브랜치, Claude 가 머지하면 안 되는 경로
```

브레인이 문서 PR 을 만들 때: `git worktree add` → 그 안에서 편집·커밋·푸시·`gh pr create` → `gh pr merge <번호>`. 머지 대상에 `.claude/`·씬·팀원 폴더가 섞여 있으면 `git_guard.py` 가 막는다 — 그 PR 은 사용자 몫이다.

새 브레인 세션은 언제나 `Docs/Handoff/Brain_Handoff_<날짜>.md` 3절의 첫 메시지를 붙여 넣어 시작한다.

## 9. 작업 그래프·상태 쓰는 법 (2026-09-17, 설계는 `Harness_Thin.md` 8장)

```
# 브레인: 명세 머리에 front matter (id 는 Jira 키)
---
task: UNITY-220
role: S2
depends_on: [UNITY-218]        # 전부 DONE 이어야 시작 가능. 없으면 생략
integration_group: round8      # 같은 그룹 전원 VERIFIED 뒤에 통합. 없으면 생략
---

# 누구나: 보드 보기 (실행 가능 / RUNNING / 대기 / 순환)
python ~/.claude/hooks/task_guard.py status

# S2 첫 일: 시작 선언. BLOCKED 면 멈추고 브레인에 보고
python ~/.claude/hooks/task_guard.py start UNITY-220 --role S2
# S2 마지막 일: 구현 보고를 쓴 뒤
python ~/.claude/hooks/task_guard.py set UNITY-220 IMPLEMENTED --role S2

# S3 통과 판정 뒤 / 통합 착수·머지 뒤 / 브레인 최종
python ~/.claude/hooks/task_guard.py set UNITY-220 VERIFIED --role S3
python ~/.claude/hooks/task_guard.py set UNITY-220 INTEGRATION_READY --role integration
python ~/.claude/hooks/task_guard.py set UNITY-220 INTEGRATED --role integration
python ~/.claude/hooks/task_guard.py set UNITY-220 DONE --role brain
python ~/.claude/hooks/task_guard.py reset UNITY-220 --role brain   # 불채택·재시작
```

- 상태를 바꾸는 것은 **보고서를 쓴 다음**이다. 보고서 없이 상태만 올리지 않는다.
- `DENY` 가 나오면 이유에 기대 상태가 적혀 있다. 우회하지 말고 그 상태를 만드는 역할에 넘긴다.
- `gh pr merge` 는 PR 제목·브랜치에 작업 id 가 있으면 VERIFIED 이상이어야 통과한다. 막히면 S3 검증이 빠진 것이다.
- 명세에 front matter 를 쓴 뒤에는 **`status` 로 `depends_on` 이 그대로 보이는지 확인**한다. 문법 밖 입력(`-ID` 처럼 하이픈 뒤 공백 없음, 들여쓴 키)은 의존이 사라져 READY 가 된다. 이제 `status` 끝과 프롬프트에 `WARN <파일>:<줄> unparsed front matter line` 이 나오지만 판정은 그대로 READY 이므로 눈으로 확인하는 절차는 유지한다. front matter 안에 주석 줄(`# …`)을 쓰지 않는다 — 그것도 WARN 이 되어 모든 프롬프트에 붙는다.
- 머지 명령은 두 훅(G-task, G-merge)이 `gh`·`gh.exe`·따옴표로 감싼 전체 경로·플래그가 번호 앞·번호 생략 형태까지 본다(UNITY-216, 2026-09-17 실측). 작업 id 는 PR 제목이나 브랜치에 있으면 되고 소문자(`feat/unity-220`)도 잡는다. **여전히 못 보는 것**: `sh -c '…'`, 괄호로 감싼 호출, PR 번호를 셸 변수로 감춘 것(`$N`), 번호를 생략하면서 리다이렉트를 띄어 쓴 것(`> out.txt` 의 파일 이름을 PR 지정자로 읽는다). 그래서 머지는 계속 `gh pr merge <숫자> --merge --delete-branch --admin` 처럼 **숫자를 직접 적은 한 줄**로 한다.
- 상태 파일이 깨지면 CLI 가 `DENY` + `state file is corrupt: <경로>` + 복구 안내를 내고 exit 2 로 멈춘다(자동으로 지우거나 덮지 않는다. 그동안 훅은 열리고 프롬프트 보드도 나오지 않는다). `.git/task_state.json` 을 지우고 `Docs/Reviews/` 의 보고서를 근거로 각 역할이 다시 올린다. 동시 쓰기로 파일이 깨지는 경로는 UNITY-216 에서 없앴다(16개 동시 2,848 프로세스 손상 0).
- **여러 세션이 같은 순간에 전이하면 한쪽 기록이 조용히 사라질 수 있다**(잠금이 없다. 2개 동시에서는 0, 16개 동시에서 8%). 세션은 RUNNING 이라 믿는데 보드는 READY 인 경우이고, 다음 `set IMPLEMENTED` 가 `still READY` 로 거부되면서 드러난다. 그때는 `start` 를 다시 한다.
- **훅 파일은 Claude 가 고칠 수 없다.** 등록된 훅(`~/.claude/hooks/*.py`)을 쓰려 하면 분류기(Self-Modification)가 막는다. 훅을 고치는 라운드는 S2 가 스크래치패드 사본에서 구현·테스트 → S3 가 사본을 지문으로 확인해 검증 → **사용자가 복사해 설치** → 통합 세션이 홈 파일 지문과 실측을 확인하는 순서로 한다.
- `gh pr close <번호> --delete-branch` 는 지운 브랜치가 현재 브랜치면 워크트리를 로컬 `main` 으로 옮긴다. 워크트리가 `main` 을 잡으면 사용자가 메인 트리를 `main` 으로 되돌릴 수 없으니, **닫기 전에 다른 브랜치로 옮겨 둔다.**
- 칩 첫 줄 문구: "[S2 <모듈>] … 시작 전에 `task_guard.py start <id> --role S2` 를 실행하고 BLOCKED 면 멈춘다. 끝나면 보고서 뒤 `set <id> IMPLEMENTED`."
