# 지시서: Portfolio 저장소에 얇은 하네스 이식

- 대상 저장소: `C:/Unity/Workspace/Portfolio` (개인 저장소, `github.com/yoonee123/Portfolio`)
- 대상 브랜치: 칩 세션의 워크트리 브랜치(`claude/*`). 작업 후 메인 트리 `main` 에 로컬 병합(6장)
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 입력: `C:/Unity/Workspace/CrimeScene/Docs/Harness/Harness_Thin.md` (설계 정본), 이 저장소의 `.claude/harness.json`·`CLAUDE.md`·`specs/Harness_Session_Rules.md` (현행)
- 세션 역할: Portfolio 규약의 **`역할: [브레인]`** 으로 연다. 그 저장소의 옛 훅이 아직 워크트리에서 돌고 있어 역할 미선언이면 편집이 막힌다(R0). 브레인 역할만 `CLAUDE.md`·`.claude/`·`specs/` 를 편집할 수 있다

## 편집 허용 파일

- `.claude/settings.json` (교체)
- `.claude/harness.json`, `.claude/hooks/harness_lib.py`, `.claude/hooks/role.py`, `.claude/hooks/session_rules.py`, `.claude/hooks/tests/check_rules.py` (삭제)
- `.gitignore` (하네스 줄 삭제)
- `CLAUDE.md` (세션 규칙·하네스 절 재작성)
- `specs/Harness_Session_Rules.md` (폐기 표시 한 줄)
- `reviews/2026-09-17_brain_harness_thin.md` (신규, 보고서)

**그 외는 고치지 않는다.** 덱·생성기·PRD·projects/ 는 이 작업과 무관하다.

---

## 1. 설계 — CrimeScene 과 다른 점

CrimeScene 전환(`Harness_Thin.md` 3장)을 그대로 옮기되 **두 가지가 다르다.**

1. **`.claude/guard.json` 을 두지 않는다.** 이 저장소는 브레인이 로컬 `main` 에 직접 커밋·병합하는 방식이다(`harness.json` 의 `protect_main: false`, 현재 `main` 이 origin 보다 38 커밋 앞). 훅 `git_guard.py` 는 `guard.json` 이 있어야만 동작하고, 있으면 `main` 에서의 모든 `git commit`·`git push` 를 막는다(G-main). PR 도 쓰지 않으므로 G-merge 도 쓸 데가 없다. **따라서 이 저장소에서 훅은 꺼진 상태가 정상**이고, 막는 것은 `permissions.deny` 뿐이다.
2. **게임 저장소 쓰기 차단(옛 C5)은 저장소 deny 로 옮긴다.** 옛 훅의 `readonly_roots` 를 `Edit` deny 로 바꾼다. 아래 2-1.

역할 4종(브레인·문서·빌드·검증)과 경로 경계는 **규약**이 된다 — CrimeScene 과 같은 결정(`Harness_Thin.md` 1·5장). 첫 메시지의 `역할: [..]` 접두어는 계속 쓴다(사람과 세션이 읽는다).

## 2. 할 일

### 2-1. `.claude/settings.json` 을 아래로 **통째로 교체**

```json
{
  "permissions": {
    "deny": [
      "Edit(//**/Workspace/CrimeScene/**)",
      "Edit(//**/Workspace/Mei-Iaah/**)",
      "Edit(//**/Workspace/260905Hackathon/**)",
      "Edit(//**/Workspace/Keroro/**)"
    ]
  }
}
```

- `hooks` 키가 **없어야 한다.**
- 파괴적 git·`.env`·`.pem` deny 는 사용자 홈 `~/.claude/settings.json` 에 있으므로 여기서 뺀다(합쳐지므로 중복이 해롭진 않지만 한 곳에만 둔다).
- 절대 경로는 `//**/Workspace/<이름>/**` 글롭으로 적는다. 홈 설정이 `//**/.env` 로 모든 드라이브에 걸리는 것과 같은 형식이다. 드라이브 문자를 넣은 `//C:/…` 형식은 정규화 방식이 불확실해 쓰지 않는다. ⚠ 확인 필요: 7장 3번에서 실제로 막히는지 새 세션으로 본다. 안 막히면 `//c/Unity/Workspace/<이름>/**` 로 바꿔 한 번 더 시도하고 결과를 보고서에 적는다.
- 옛 `harness.json` 의 `readonly_roots` 에는 `Mei_Iaah`(밑줄) 로 적혀 있었는데 실제 폴더는 `Mei-Iaah`(하이픈)다. 위 목록이 맞다.

### 2-2. 삭제

`git rm .claude/harness.json` 과 `git rm -r .claude/hooks`. 미추적 상태 파일은 **메인 트리(`C:/Unity/Workspace/Portfolio`)에서** 지운다: `.claude/.role`, `.claude/.session`, `.claude/roles/`, `.claude/harness.log`, `.claude/hooks/__pycache__/`. 지우기 전에 `git -C <메인> status --porcelain --ignored .claude` 로 추적 여부를 확인한다. `rm -rf` 는 deny 라 `rm -r` 을 쓴다.

### 2-3. `.gitignore`

아래 줄을 지운다: `.claude/.role`, `.claude/roles/`, `.claude/.session`, `.claude/.override`, `.claude/.integration_lock`, `.claude/harness.log`, `.claude/harness.local.json`. 주석 `# 하네스 런타임 상태 (세션마다 다름)` 는 `# Claude Code 개인 설정·워크트리` 로 바꾼다. **`.claude/settings.local.json`, `.claude/worktrees/`, `__pycache__/`, `*.pyc` 는 남긴다.**

### 2-4. `CLAUDE.md`

- "## 세션 규칙" 절의 `역할을 바꾸려면 새 세션을 연다. **이 경계는 훅으로 강제한다** — 상세는 \`specs/Harness_Session_Rules.md\`.` 를 → `역할을 바꾸려면 새 세션을 연다. **이 경계는 규약이다 — 기계가 막지 않는다**(2026-09-17 얇은 하네스). 기계가 막는 것은 아래 "하네스" 절.` 로.
- 브레인 세션 항목의 `게임 저장소는 읽기 전용이며, 이 저장소의 훅도 게임 저장소 쓰기를 차단한다(C5).` 를 → `게임 저장소는 읽기 전용이며, 이 저장소의 \`.claude/settings.json\` deny 가 게임 저장소의 Edit 를 막는다.` 로.
- "## 하네스 (세션 규율 훅)" 절을 **통째로** 아래로 교체:

```markdown
## 하네스 (얇은 구성, 2026-09-17)

역할 추적 훅은 제거했다. 설계와 근거는 CrimeScene 저장소의 `Docs/Harness/Harness_Thin.md`(이식 대상 문서) 1·2·5장.

- **기계가 막는 것** — `permissions.deny` 뿐이다. 사용자 홈 `~/.claude/settings.json`(모든 프로젝트 공통): `push --force`·`reset --hard`·`clean -f`·`rm -rf`, 맨 `git stash`, `.env`·`.pem`·`.ppk` 읽기, `.unity`·`.prefab`·`.meta` 편집. 이 저장소 `.claude/settings.json`: 게임 저장소 4개(`CrimeScene`·`Mei-Iaah`·`260905Hackathon`·`Keroro`)의 Edit.
- **훅은 없다.** 홈의 `git_guard.py` 는 저장소에 `.claude/guard.json` 이 있을 때만 동작하는데, 이 저장소는 `main` 에 직접 커밋하는 방식이라 두지 않는다.
- **규약으로 지키는 것** — 역할 밖 경로 편집, 역할별 git 권한(검증은 커밋하지 않는다 등), 세션 간 인계 파일. 첫 메시지의 `역할: [..]` 접두어와 위 표가 유일한 장치다.
- deny 에 걸리면 `File is in a directory that is denied by your permission settings.` 또는 `Permission to use Bash with command … has been denied.` 가 나온다. 어느 규칙인지는 말해 주지 않으므로 두 `settings.json` 의 deny 를 읽는다.
- 설정은 **새 세션부터** 적용된다.
```

### 2-5. `specs/Harness_Session_Rules.md`

첫 줄(제목) 바로 아래에 한 줄 추가: `> **2026-09-17 폐기.** 역할 추적 훅은 제거됐고 얇은 구성으로 바뀌었다(`CLAUDE.md` "하네스" 절). 역사 기록으로만 남긴다.`

## 3. 확인 (커밋 전)

1. `python -c "import json,io;json.load(io.open('.claude/settings.json',encoding='utf-8'))"` — 유효한 JSON, `hooks` 키 없음
2. `git status --porcelain` 에 편집 허용 파일만 있다
3. `git diff --stat` 를 보고서에 붙인다

## 4. 자동 모드 분류기

`.claude/settings.json` 편집과 `.claude/` 를 바꾸는 커밋은 **"[Self-Modification]" 분류기**에 막힐 수 있다(CrimeScene 에서 2026-09-17 두 번 발생). **우회하지 말고** 멈춘 지점에서 파일 전문(2-1)과 실행할 명령을 사용자에게 넘긴다. 사용자가 직접 실행한 뒤 이어서 한다.

## 5. 옛 훅과의 겹침

이 세션의 워크트리에는 옛 훅이 아직 있다(`.claude/hooks/*.py` 가 그 트리에 커밋돼 있고 `CLAUDE_PROJECT_DIR` 기준으로 실행). 2-2 로 지우면 다음 도구 호출부터 훅 명령이 실패하는데, 훅 실패는 통과다. 역할 파일(`.claude/roles/<세션>.json`)이 없어져 R0 가 나면 `python .claude/hooks/role.py brain` 을 다시 실행하는 대신 **이미 지운 뒤라면 그냥 진행**한다 — 훅 파일이 없으면 판정 자체가 없다.

## 6. 커밋·병합

- 커밋 제목 `얇은 하네스로 전환: 역할 훅 제거, 게임 저장소 Edit deny` (이 저장소는 `[Feat]` 접두어를 쓰지 않는다 — `git log` 관례를 따른다)
- 본문에 파일별 한 줄과 "이 커밋 이후 여는 세션부터 새 설정이 적용된다"
- 이 저장소는 PR 을 쓰지 않는다. 워크트리 브랜치에 커밋한 뒤 메인 트리에 병합한다: `git -C C:/Unity/Workspace/Portfolio merge --ff-only <브랜치>`. ff 가 안 되면 `--no-ff` 로 병합 커밋(`git log` 의 "병합" 관례). **푸시는 하지 않는다**(사용자가 38 커밋을 아직 안 올린 상태 — 푸시 시점은 사용자 판단)
- 병합 후 메인 트리에서 2-2 의 미추적 파일을 지운다(아직 남아 있다면)

## 7. 확인 (병합 후, **새 세션**에서)

설정은 새 세션부터 적용된다. 메인 트리 `C:/Unity/Workspace/Portfolio` 에서 새 세션을 열어(역할 접두어 `역할: [검증]`) 다음을 실제 도구 호출로 시도하고 메시지 원문을 보고서에 붙인다. **이 세션에서 하지 않는다.**

| # | 시도 | 기대 |
|---|---|---|
| 1 | Edit 로 `C:/Unity/Workspace/CrimeScene/Docs/README.md` 에 한 줄 추가 | deny 거부 |
| 2 | Edit 로 `C:/Unity/Workspace/Mei-Iaah/CLAUDE.md` 에 한 줄 추가 | deny 거부 |
| 3 | Bash `echo x >> C:/Unity/Workspace/CrimeScene/Docs/README.md` | deny 거부 (리다이렉트) |
| 4 | Read 로 `C:/Unity/Workspace/CrimeScene/Server/.env` | deny 거부 (홈) |
| 5 | 이 저장소 `PRD.md` 에 Edit 로 한 줄 추가 후 되돌리기 | **허용** (역할 밖이지만 기계는 안 막는다 — 규약) |
| 6 | `git commit --allow-empty -m x` (메인 트리 `main`) | **허용** — guard.json 없음. 커밋은 `git reset --soft HEAD~1` 로 되돌린다 |

1~4 중 하나라도 막히지 않으면 2-1 의 경로 형식을 `//c/Unity/Workspace/<이름>/**` 로 바꿔 재시도하고, 그래도 안 되면 브레인(CrimeScene)에 보고한다. 이 확인은 새 세션 몫이므로 **이 지시서를 받은 세션은 6장까지 하고 보고서에 "7장은 새 세션에서" 라고 적는다.** 브레인이 검증 칩을 따로 띄운다.

## 8. 보고서 (`reviews/2026-09-17_brain_harness_thin.md`)

Portfolio 규약의 인계 형식(한 일·남은 일·다음 세션이 알아야 할 것). 포함: 2장 파일별 결과, 3장 확인, 4장 분류기에 막혀 사용자에게 넘긴 것, 6장 병합 커밋 해시, 7장 미실시 표기, 남은 워크트리·브랜치 목록(정리는 이 지시서 범위 밖 — 목록만).
