# 명세: 하네스 코어 이식 준비 (역할 데이터화 + 세션별 역할 파일)

> **폐기 (2026-09-17).** 이 문서가 기술하는 역할 추적 훅은 제거됐다. 현행 하네스 정본은 `Harness_Thin.md`. 이 파일은 역사 기록으로만 남긴다.

- 작성: `[브레인] CrimeScene` 세션, 2026-09-16
- 담당: 정서윤 / 하네스 개편 **1단계**
- 범위: `.claude/hooks/`, `.claude/harness.json`, `.gitignore`. **게임 코드·문서는 건드리지 않는다**
- 목적: 훅 코드 한 벌이 여러 프로젝트를 섬길 수 있게 만든다. 4단계(유저 홈 승격)의 전제다

---

## 1. 배경

하네스가 `CrimeScene` 과 `Portfolio` 두 벌로 복사됐고 **이미 갈라졌다**(`harness_lib.py` 105줄 차이). 갈라진 이유가 둘이다.

**(1) 역할 정의가 코드에 있다.**

```python
# harness_lib.py:45
ROLES = ("brain", "s2", "s3", "integration")
ROLE_LABEL = {"brain": "브레인", "s2": "S2", "s3": "S3", "integration": "통합"}
```

Portfolio 는 역할이 `brain/doc/build/verify` 라서 **소스를 고쳤다.** 프로젝트마다 fork 가 강제된다.

**(2) Portfolio 쪽에 개선이 있는데 이쪽에 안 온다.**

Portfolio 는 역할 상태를 `roles/<세션ID>.json` 으로 세션마다 나눠 저장한다. CrimeScene 은 트리당 `.role` **하나**라 같은 트리를 쓰는 세션이 바뀌면 덮어쓴다.

> 다행히 **역할별 권한은 이미 데이터다.** `harness.json` 의 `role_prefixes`(선언 정규식)와 `roles`(`edit_allow`·`git` 권한)가 그것이다. 이번에 코드에서 빼낼 것은 **역할 키 목록과 한글 라벨뿐**이고, 사용처는 8곳이다.

Portfolio 는 다른 저장소라 cherry-pick 이 안 된다. **코드를 복사해 오지 말고 이 명세대로 구현한다.**

---

## 2. 변경 A — 역할 목록·라벨을 설정으로

### 2-1. `harness.json` 에 `role_labels` 추가

```json
"role_labels": { "brain": "브레인", "s2": "S2", "s3": "S3", "integration": "통합" }
```

### 2-2. 코드에서 상수를 걷어낸다

`ROLES`·`ROLE_LABEL` 을 **모듈 상수로 쓰지 않고 설정에서 읽는 함수**로 바꾼다.

```python
def cfg_roles(cfg):        # -> tuple, cfg["roles"] 의 키 순서
def cfg_role_label(cfg, role):   # -> str, 없으면 role 문자열 그대로
```

- **역할 목록의 정본은 `cfg["roles"]` 의 키다.** `role_labels` 는 표시용이고, 여기 없는 역할은 키를 그대로 보여 준다
- `role_prefixes` 에만 있고 `roles` 에 없는 키가 있으면 **설정 오류로 보고 로그에 남긴다**(차단하지 않는다)
- 기존 상수는 **설정이 비었을 때의 기본값**으로만 남긴다(`DEFAULT_ROLES`, `DEFAULT_ROLE_LABELS`). 하위 호환

### 2-3. 고칠 사용처 (전수)

| 파일·줄 | 지금 | 바꿀 것 |
|---|---|---|
| `harness_lib.py:393` | `role if role in ROLES` | `cfg_roles(cfg)` |
| `harness_lib.py:555` | `ROLE_LABEL.get(role, "미선언")` | `cfg_role_label` (미선언은 그대로) |
| `harness_lib.py:1936` | `ROLE_LABEL.get(r, r)` | `cfg_role_label` |
| `role.py:61` | `for role in lib.ROLES` | `lib.cfg_roles(cfg)` |
| `role.py:88·109·132` | `lib.ROLE_LABEL[role]` | `lib.cfg_role_label(cfg, role)` |
| `role.py:195` | `if cmd in lib.ROLES` | `lib.cfg_roles(cfg)` |

### 2-4. 역할 선언 안내 문구

`harness_lib.py` 의 R0 안내 문구에 역할 이름 4개가 박혀 있다(`역할: [브레인] / [S2 <모듈>] / …`). **설정에서 조립한다.**

```json
"role_declare_hint": { "brain": "역할: [브레인]", "s2": "역할: [S2 <모듈>]", "s3": "역할: [S3 검증]", "integration": "역할: [통합]" }
```

문구는 `" / ".join(힌트)` 로 만들고, 뒤의 `python .claude/hooks/role.py <brain|s2|s3|integration>` 부분도 `"|".join(cfg_roles(cfg))` 로 조립한다. **설정에 없으면 기존 문구를 그대로 쓴다.**

---

## 3. 변경 B — 역할 상태를 세션별 파일로

### 3-1. 경로

`.claude/.role` (트리당 1개) → **`.claude/roles/<session_id>.json`** (세션당 1개)

`session_id` 는 지금 `.claude/.session` 에서 읽는 값과 같다. 파일명에 쓰기 전에 **경로 구분자·상위 이동을 막는 정규화**를 한다(`[^A-Za-z0-9_-]` 는 `_` 로 치환, 빈 문자열이면 `unknown`).

### 3-2. 함수 시그니처

```python
def read_role_file(cwd, session_id=None)   # session_id 가 없으면 .session 에서 읽는다
def write_role(cwd, role, session_id)
def clear_role(cwd, session_id=None)
```

`session_id` 를 넘기지 않는 기존 호출은 **그대로 동작해야 한다**(내부에서 `.session` 을 읽는다).

### 3-3. 읽기 폴백

`roles/<id>.json` 이 없고 **옛 `.claude/.role` 이 있으면 그것을 읽는다.** 단 거기 적힌 `session_id` 가 현재 세션과 같을 때만 유효로 본다. 새로 쓸 때는 항상 새 경로에 쓴다. 마이그레이션 스크립트는 만들지 않는다 — 옛 파일은 자연히 쓸모없어진다.

### 3-4. 정리

- `role.py` 의 역할 해제는 **자기 세션 파일만** 지운다
- `roles/` 안에 파일이 20개를 넘으면 가장 오래된 것부터 지운다(수정 시각 기준). 세션이 계속 쌓이는 것을 막는다
- `.gitignore` 에 `.claude/roles/` 추가. 기존 `.claude/.role` 줄은 남겨 둔다

---

## 4. 변경 C — 설정이 없으면 통과

**대상 트리에 `.claude/harness.json` 이 없으면 훅은 아무 검사도 하지 않고 통과한다**(exit 0, 출력 없음).

지금은 훅이 저장소 `settings.json` 으로만 등록돼 있어 이 상황이 생기지 않는다. 그러나 **4단계에서 훅을 사용자 홈으로 올리면 하네스가 없는 프로젝트 5개에 그대로 붙는다.** 그때 R0 이 모든 편집을 막는 사고를 지금 막아 둔다.

- 판정 기준은 **`find_repo_root(cwd)` 아래의 `.claude/harness.json` 존재 여부**다. 훅 옆의 기본 설정이 아니라 대상 트리 기준이다
- 통과할 때 `harness.log` 에 기록하지 않는다(로그가 무의미하게 쌓인다)

---

## 5. 하지 않는 것

- 사용자 홈으로 훅 이관 (4단계)
- 워크트리 위치 변경 (2단계)
- `Portfolio` 저장소 수정. 이 명세는 CrimeScene 만 바꾼다
- 역할 이름 변경. `brain/s2/s3/integration` 그대로 간다
- 게임 코드·`Docs/` 문서 수정

---

## 6. 테스트

`.claude/hooks/tests/` 에 추가한다. 기존 테스트는 전부 통과해야 한다.

1. `cfg_roles` 가 `harness.json` 의 `roles` 키 순서를 그대로 돌려준다
2. `role_labels` 에 없는 역할은 키 문자열이 그대로 표시된다
3. `roles` 에 역할을 하나 더한 임시 설정으로 그 역할을 선언할 수 있다 — **코드 수정 없이**
4. 서로 다른 `session_id` 두 개가 같은 트리에서 각자 역할을 갖는다. 한쪽 해제가 다른 쪽에 영향을 주지 않는다
5. `session_id` 에 `../` 나 `/` 가 섞여도 `roles/` 밖에 파일이 생기지 않는다
6. 옛 `.claude/.role` 만 있고 세션 ID 가 일치하면 읽힌다. 불일치하면 미선언으로 본다
7. `roles/` 파일이 20개를 넘으면 오래된 것이 지워진다
8. 대상 트리에 `harness.json` 이 없으면 편집·Bash 가 **차단되지 않는다**

실행: `python -m unittest discover -s .claude/hooks/tests`

---

## 7. 검증

1. 위 테스트 전부 통과 (기존 + 신규). 실패 0
2. 수동 확인 — 이 저장소에서 **훅이 여전히 동작하는지**. 최소한 아래 둘
   - 역할 미선언 상태에서 `Docs/` 편집 시도 → R0 차단
   - `python .claude/hooks/role.py brain` 후 `Assets/Jeong/` 편집 시도 → R1 차단
3. `.claude/roles/` 에 파일이 생기고 `.claude/.role` 은 더 이상 갱신되지 않는지

**주의**: 이 작업은 훅 자신을 고친다. 잘못되면 그 세션부터 모든 편집이 막히거나, 반대로 아무것도 안 막힌다. **2번 수동 확인을 반드시 하고 결과를 보고서에 적는다.**

---

## 8. 보고

`Docs/Reviews/2026-09-16_S2_HarnessCorePortable.md`

- 변경 파일과 `git diff --stat`
- 테스트 결과 (기존 몇 개 + 신규 몇 개, 전부 통과)
- 7장 2번 수동 확인 결과 (차단 메시지 원문)
- `harness.json` 에 추가한 키의 최종 형태
- 4단계(유저 홈 승격) 때 걸릴 것으로 보이는 것이 있으면 적는다

---

## 9. 검증 결과와 채택 조건 (2026-09-16)

S2 구현(`claude/zen-gates-1f61aa`, `277567c`) → S3 **조건부 채택**. 테스트 76개(기존 65 + 신규 11) 독립 재현, **기존 차단 6종(R0·R1·G7·C1·C2·R4) 전부 유지.** 불채택 사유 없음.

### 9-1. 변경 C 는 명세보다 넓게 구현됐고, 그게 맞다

명세 4장은 "대상 트리에 `harness.json` 이 없으면 통과"였다. 그대로 구현하면 **테스트 76개 중 47개가 깨진다** — 워크트리는 `.gitignore` 된 `.claude/` 를 갖고 있지 않은 경우가 있기 때문이다. S2 는 "워크트리면 **메인 트리의 설정도 본다**"로 넓혔고, S3 가 근거를 확인했다.

| 경우 | 동작 |
|---|---|
| 하네스 있는 저장소의 워크트리, 워크트리에만 설정 없음 | **차단 유지** |
| 하네스 없는 저장소 / 그 워크트리 / git 저장소 아닌 폴더 | 통과 |

### 9-2. 후퇴 하나 — 워크트리 위치 (D-3) ★

`main_tree_of()` 는 **경로에 `/.claude/worktrees/` 라는 문자열이 있는지로만** 메인 트리를 찾는다. 워크트리를 그 밖으로 옮기면 메인 트리를 못 찾고, `harness_enabled` 가 거짓이 되어 **차단이 아니라 통과**로 떨어진다. 경고도 없다.

- 지금은 발동하지 않는다. 칩 워크트리는 Claude Code 가 `.claude/worktrees/` 에 만들고, 2단계에서 위치 이동을 채택하지 않았다(`Integration/Integration_2026-09-16_Cleanup.md` 5장)
- **워크트리를 `.claude/worktrees/` 밖에 만들지 않는다.** 브레인의 수동 워크트리도 마찬가지다
- 위치를 바꿔야 할 일이 생기면 **먼저 `main_tree_of()` 를 `git worktree list --porcelain` 기반으로 바꾼다.** 순서가 바뀌면 하네스가 조용히 꺼진다

### 9-3. `harness.json` 은 git 추적 상태를 유지한다

변경 C 이후 하네스 활성 여부가 이 파일의 존재로 결정된다. **이 파일이 브랜치에서 빠지거나 `.gitignore` 되는 순간 그 트리의 하네스가 전부 꺼진다.** 통합 시 `Harness_Session_Rules.md` 에 못박는다.

### 9-4. 4단계(사용자 홈 승격) 선결 과제

S2 보고서 8장 5건 중 S3 가 코드로 확인한 가장 중요한 것:

> 훅이 `~/.claude/hooks/` 로 가면 **훅 옆 `harness.json` 이 모든 프로젝트의 기본값**이 된다. `load_config` 가 훅 옆 설정을 깔고 대상 트리 설정으로 덮어쓰는데, **`roles` 가 깊은 병합**이라 CrimeScene 의 역할·경로가 다른 프로젝트의 역할 목록에까지 섞인다.

4단계 명세는 **훅 옆 설정을 읽지 않거나, 프로젝트 무관 키만 남긴 뼈대로 바꾸는 것**을 첫 항목으로 둔다. 나머지 4건(저장소 `settings.json` 과 이중 등록 등)도 같은 명세에 옮긴다.

### 9-5. 관찰

- 테스트 5회 실행 중 2회가 **subprocess 30초 타임아웃**으로 실패(매번 다른 테스트, 전체 실행 시간이 정상의 3배). 코드 결함이 아니라 부하 문제로 판단. 반복되면 타임아웃 조정을 다음 라운드에서 본다
- 칩으로 시작한 세션에서 `UserPromptSubmit` 훅이 역할을 기록하지 않은 사례가 2회 있다(S2 하네스코어, 브레인). 원인 미확인. 후속 과제

