# 명세: 훅을 모든 프로젝트에 — 하네스 전용 저장소와 사용자 홈 설치

> **폐기 (2026-09-17).** 이 문서가 기술하는 역할 추적 훅은 제거됐다. 현행 하네스 정본은 `Harness_Thin.md`. 이 파일은 역사 기록으로만 남긴다.

- 작성: `[브레인] CrimeScene` 세션, 2026-09-16
- 하네스 개편 **4단계**. **1단계(`Harness_Core_Portable.md`) 머지 후 착수한다**
- 이 문서는 미리 써 둔 것이다. 착수 전에 ⚠ 확인 필요 항목을 사용자와 확정한다

---

## 1. 목적

규약 문서는 0단계에서 `~/.claude/CLAUDE.md` 로 올라가 모든 프로젝트가 읽는다. 그런데 **실제로 막아 주는 훅은 여전히 저장소마다 복사돼 있다.** CrimeScene 과 Portfolio 에 두 벌이 있고 이미 갈라졌다(`harness_lib.py` 105줄 차이). 한쪽의 개선이 다른 쪽에 가지 않는다.

**훅도 한 벌로 모든 프로젝트를 섬기게 한다.** 규약과 같은 층에 둔다.

## 2. 문서와 다른 점 — 코드는 버전 관리가 필요하다

0단계에서 규약 문서는 `~/.claude/CLAUDE.md` 를 정본으로 두고 버전 관리를 미뤘다(당시 결정 (a)). **훅에는 같은 방식을 쓰지 않는다.**

- 훅은 테스트 76개가 딸린 2,000줄 코드다. 이력 없이 고치면 회귀를 되돌릴 방법이 없다
- 훅이 잘못되면 **모든 프로젝트가 동시에** 막히거나 동시에 뚫린다
- 1단계에서 훅이 자기 자신을 고치자 바로 검증·재선언 문제가 생겼다. 개발 중인 훅이 설치된 훅과 같은 파일이면 안 된다

그래서 4단계는 당시 결정 **(c) 하네스 전용 저장소**로 간다. 규약 문서도 함께 옮긴다.

## 3. 목표 구조

```
C:\Unity\Workspace\ClaudeHarness\      ← 정본. git 저장소        ⚠ 이름·위치 확인 필요
  rules/CLAUDE.md                      ← 현 ~/.claude/CLAUDE.md
  hooks/harness_lib.py  role.py  session_rules.py
  hooks/tests/
  defaults/harness.defaults.json       ← 프로젝트와 무관한 기본값만
  install.py                           ← ~/.claude 로 설치

~/.claude/                             ← 설치 대상. 직접 고치지 않는다
  CLAUDE.md
  hooks/ ...
  harness.defaults.json
  settings.json                        ← 훅 등록 (install.py 가 추가)

<각 프로젝트>/
  CLAUDE.md                            ← 프로젝트 바인딩만
  .claude/harness.json                 ← 경로·역할 표. 이게 있어야 하네스가 켜진다
  .claude/roles/  harness.log          ← 상태 (gitignore)
                                       ← hooks/ 와 settings.json 의 훅 등록은 없어진다
```

**개발은 저장소에서, 적용은 `install.py` 로.** 저장소를 고쳐도 설치 전까지는 효력이 없다. 1단계에서 겪은 "훅이 자기 자신을 고치는 순간 그 세션이 새 훅에 걸리는" 문제가 구조적으로 사라진다.

**하네스 저장소에는 `harness.json` 을 두지 않는다.** 두면 개발 중인 훅이 아니라 **설치된 훅**이 그 저장소를 검사해, 규칙을 고치는 작업이 옛 규칙에 막힌다. 1인 도구 저장소이고 설치가 명시적이라 역할 분리는 관례로 지킨다.

---

## 4. 선결 과제 — 코드 변경

### H0. 통합 명세 경로 (핫픽스, 4단계와 별개로 먼저) ★

`_iter_integration_specs`(`harness_lib.py:858`)가 **`Docs/Specs/Integration_*.md`** 를 찾는다. 2026-09-16 폴더 재편(PR #113)으로 통합 명세는 **`Docs/Integration/`** 으로 옮겨졌다. 브레인이 문서를 옮기면서 훅의 하드코딩을 놓쳤다.

| 규칙 | 지금 상태 |
|---|---|
| **R3** | 통합 세션이 `Docs/**` 밖을 Edit/Write 로 편집하면 명세를 못 찾아 **전부 차단** |
| **G8** | 통합 세션이 `Assets/`·`Server/` 를 커밋하면 **차단** |

닫힌 방향(차단)으로 틀렸으므로 보안 구멍은 아니다. 그러나 **다음 코드 통합(UNITY-211 서버 등)이 전부 막힌다.**

**4단계를 기다리지 않고 1단계 머지 직후 작은 S2 로 고친다.**

- `harness.json` 에 `integration_spec_dirs: ["Docs/Integration", "Docs/Specs"]` 를 두고 앞에서부터 찾는다. 기본값도 같다(`Docs/Specs` 는 옛 브랜치 호환)
- 차단 메시지의 `Docs/Specs/Integration_*.md` 문구를 설정값으로 조립
- 테스트: 새 경로에서 찾기, 옛 경로 호환, 둘 다 없을 때 차단

**교훈**: 문서 경로를 바꾸는 작업은 훅이 그 경로를 읽는지 먼저 grep 한다. 4단계에서 경로 하드코딩을 전부 설정으로 빼는 이유다.

### A. 설정 오염 — 훅 옆 설정이 모든 프로젝트 기본값이 된다

`load_config`(`harness_lib.py`)는 **훅 옆 `harness.json` 을 기본으로 깔고** 대상 트리 설정으로 덮어쓴다. `_merge`(227행)는 **재귀 병합**이다.

```python
def _merge(base, override):
    if isinstance(base, dict) and isinstance(override, dict):
        out = dict(base)
        for k, v in override.items():
            out[k] = _merge(base.get(k), v) if k in base else v
```

훅이 `~/.claude/hooks/` 로 가면 훅 옆 설정은 `~/.claude/harness.json` 이다. 거기 CrimeScene 설정이 있으면 **Portfolio 의 역할 목록에 `brain/s2/s3/integration` 이 합쳐진다**(Portfolio 는 `brain/doc/build/verify`). 경로 규칙도 섞인다.

- 훅 옆에는 **`harness.defaults.json` 만** 둔다. 이름을 달리해 프로젝트 설정과 헷갈리지 않게 한다
- 기본값 파일에 **프로젝트 키가 있으면 무시하고 설정 오류로 기록한다.** 프로젝트 키: `roles`, `role_prefixes`, `role_labels`, `role_declare_hint`, `owner_paths`, `team_paths`, `project_config_paths`, `shared_paths`, `ssh_allowed_hosts`, `ssh_roles`, `integration_spec_dirs`, `protected_commit_paths`
- **`roles` 와 `role_*` 는 병합하지 않고 교체한다.** 프로젝트가 역할을 정의하면 그게 전부다

### B. 워크트리 판정 — 경로 문자열 의존 (D-3)

`main_tree_of`(182행)는 경로에 `/.claude/worktrees/` 가 있는지만 본다. 밖에 만든 워크트리는 메인 트리를 못 찾고 `harness_enabled` 가 거짓이 되어 **경고 없이 통과**한다(`Harness_Core_Portable.md` 9-2).

사용자 홈 훅은 모든 프로젝트에서 도므로, 워크트리를 어디에 두는 프로젝트가 생길지 모른다.

- `git rev-parse --path-format=absolute --git-common-dir` 로 공통 git 디렉터리를 구하고, 그 부모를 메인 트리로 본다
- git 호출이 실패하면 지금의 문자열 방식으로 되돌아간다
- 결과를 호출 동안 캐시한다(훅 1회 실행 안에서 같은 트리를 여러 번 판정한다)

### C. 프로젝트 전용 문자열 — 29곳

1단계 코드(`277567c`) 기준 `harness_lib.py` 에 프로젝트에 묶인 문자열이 **29곳** 있다. 종류별로 처리한다.

| 종류 | 예 | 처리 |
|---|---|---|
| **경로** | `Docs/Specs`(858·886·2016), G8 의 `["Assets/", "Server/"]`(2006) | 설정 키로 뺀다 (`integration_spec_dirs`, `protected_commit_paths`) |
| **호스트** | `DEFAULT_SSH_ALLOWED_HOSTS = ["crimescene-ec2", "ubuntu@15.165.65.99"]`(2022), G11 메시지(2074) | 기본값을 **빈 목록**으로. 값은 CrimeScene `harness.json` 에만 |
| **역할 설명** | R1 안내의 `"brain": "브레인은 Docs/ 와 CLAUDE.md…"`(835~837) | `harness.json` 의 `role_hint` 로 뺀다. 없으면 허용 경로 목록만 보여 준다 |
| **규약 장 번호** | `CLAUDE.md 6-6`·`6-1`·`6-2`·`2장` (639·731·785·797·1740·1745·1834·1845·1892·1992·1998·2067·2088·2135·2142) | **이미 틀렸다.** 규약이 재편돼 `6-6` 은 없다. 장 번호를 빼고 **규칙 번호(G3·G7 등)와 `~/.claude/CLAUDE.md` 의 장 제목**만 남긴다 |
| **프로젝트 이름** | 모듈 설명·`project_main_root` 주석의 "CrimeScene"(2·23·190) | 일반 문구로 |

**규약 장 번호는 코드에 넣지 않는다.** 문서가 바뀔 때마다 코드가 틀린다. 오늘 두 번 확인됐다(장 번호, 경로).

### D. 이중 등록 방지 — 전환 가드

사용자 홈 `settings.json` 과 저장소 `settings.json` 에 훅이 둘 다 등록돼 있으면 **같은 판정이 두 번 돈다**(차단 메시지 2번, 로그 2줄).

- **사용자 홈 훅은 대상 저장소에 `.claude/hooks/session_rules.py` 가 있으면 아무것도 하지 않고 통과한다.** 저장소 훅에 맡긴다
- 저장소가 자기 훅을 지우는 순간 사용자 홈 훅이 자동으로 넘겨받는다. **공백도 이중 실행도 없다**
- 모든 프로젝트 이관이 끝나면 가드를 지운다(⚠ 확인 필요: 시점)

### E. `CLAUDE_PROJECT_DIR` 의존

훅 등록 명령이 `${CLAUDE_PROJECT_DIR}/.claude/hooks/…` 다. 사용자 홈에서는 **`~/.claude/hooks/…` 절대 경로**로 등록한다. 상태 파일(`roles/`, `harness.log`, `.integration_lock`)은 지금처럼 **대상 저장소 루트**에 쓴다 — 로그가 프로젝트별로 남아야 브레인이 회고할 수 있다.

### F. 테스트

기존 76개를 하네스 저장소로 옮기고 아래를 더한다.

1. 기본값 파일에 `roles` 가 있어도 무시된다 (A)
2. 프로젝트가 역할 3개만 정의하면 정확히 3개다 — 기본값과 합쳐지지 않는다 (A)
3. `.claude/worktrees/` 밖에 만든 워크트리에서도 하네스가 켜진다 (B)
4. `harness.json` 없는 저장소·일반 폴더에서 모든 편집이 통과한다
5. 저장소에 훅이 있으면 사용자 홈 훅이 통과한다 (D)
6. 통합 명세를 `Docs/Integration/` 에서 찾는다 (H0)
7. `ssh_allowed_hosts` 를 정의하지 않은 프로젝트에서 `ssh` 는 전부 차단된다 (C — 기본값 빈 목록)

---

## 5. 이관 순서

**순서가 바뀌면 공백(아무것도 안 막힘)이나 이중 실행이 생긴다.**

| # | 할 일 | 누가 | 이 시점의 상태 |
|---|---|---|---|
| 0 | H0 핫픽스 (1단계 머지 직후) | S2 → S3 → 통합 | CrimeScene 저장소 훅이 새 경로를 찾는다 |
| 1 | 하네스 저장소 생성, 1단계+H0 반영본 코드 이관 | 사용자(저장소 생성) → S2 | 아직 아무 데도 설치 안 됨 |
| 2 | 선결 과제 A~F 구현, 테스트 | S2 | 〃 |
| 3 | 검증 | S3 | 〃 |
| 4 | `install.py` 로 `~/.claude` 설치 | **사용자** | 사용자 홈 훅 등록됨. **전환 가드 때문에 CrimeScene·Portfolio 는 여전히 저장소 훅이 판정** |
| 5 | 하네스 없는 프로젝트(Coin-Dozer 등)에서 편집이 막히지 않는지 확인 | 사용자 | 사용자 홈 훅이 통과시켜야 정상 |
| 6 | CrimeScene: `.claude/hooks/` 삭제 + `settings.json` 훅 항목 제거 PR | 통합 → 사용자 머지 | **머지되는 순간 사용자 홈 훅이 넘겨받는다** |
| 7 | CrimeScene 메인 트리·워크트리에서 차단 재현 (R0·R1·C1·G3·G7·R4) | 통합 | 하나라도 통과하면 6번 되돌린다 |
| 8 | Portfolio: 같은 절차. **`harness.json` 에 `roles`·`role_labels`·`role_declare_hint` 를 반드시 넣는다** | **Portfolio 세션** | Portfolio 는 역할이 다르다. 안 넣으면 기본값 역할로 판정돼 모든 선언이 실패한다 |
| 9 | 전환 가드 제거 | S2 | 모든 프로젝트가 사용자 홈 훅만 쓴다 |

## 6. 롤백

| 상황 | 방법 | 범위 |
|---|---|---|
| 한 세션에서 급히 | 셸에서 `HARNESS_DISABLE=1` | 그 셸 |
| 사용자 홈 훅이 모든 프로젝트를 막음 | `~/.claude/settings.json` 에서 훅 항목 삭제 | 전 프로젝트 해제 |
| 특정 프로젝트만 문제 | 그 저장소의 5-6 PR 을 되돌림 → 전환 가드가 다시 저장소 훅에 맡긴다 | 그 프로젝트 |
| 설치본이 잘못됨 | 하네스 저장소에서 이전 커밋으로 `install.py` 재실행 | 전 프로젝트 |

**`install.py` 는 설치 전 `~/.claude` 의 기존 파일을 `~/.claude/harness-backup-<시각>/` 에 복사해 둔다.**

## 7. 하지 않는 것

- 규칙의 의미 변경 (R·C·G 각 규칙이 무엇을 막는지는 그대로)
- 다른 도구(Gemini CLI 등)에서 훅 적용 — `AGENTS.md`·도구 중립 훅은 UNITY-198 의 나머지로 남긴다
- 7단계 정리 판정 완화 (별도 과제, 8장)
- 칩 세션 역할 미기록 조사 (별도 과제, 8장)

## 8. 같이 기록해 두는 후속 과제 (4단계 범위 밖)

- **7단계 정리 판정이 너무 엄격하다.** 워크트리 배치모드 컴파일 부산물(`.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset`)로 "변경 없음" 이 항상 깨지고, 통합이 cherry-pick 이라 S2 브랜치는 조상 기준 항상 "미머지"다. **S2·S3 워크트리가 자동 정리되는 경우가 없다.** 판정을 `git cherry`(패치 동등) 기준으로 바꾸고 알려진 부산물 목록은 무시한다
- **칩으로 시작한 세션에서 `UserPromptSubmit` 훅이 역할을 기록하지 않은 사례 2회.** 원인 미확인
- **S3 테스트의 subprocess 30초 타임아웃 간헐 실패.** 부하 시 재발하면 조정

## 9. ⚠ 확인 필요 (착수 전 사용자와 확정)

1. 하네스 저장소 **이름·위치** (제안: `C:\Unity\Workspace\ClaudeHarness`)
2. 하네스 저장소를 **GitHub 에 올릴지** (올리면 다른 PC 에서 `install.py` 한 번으로 같은 하네스)
3. `install.py` 방식 — **복사**(제안, Windows 심볼릭 링크는 개발자 모드·관리자 권한 필요) 또는 링크
4. Portfolio 이관 **시점** (CrimeScene 7번 확인 후 제안)
5. 전환 가드 **제거 시점**
6. 규약 문서를 하네스 저장소 `rules/` 로 옮기는 것에 동의하는지 (0단계 결정 (a) → (c) 전환)
