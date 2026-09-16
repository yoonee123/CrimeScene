# S2 보고서 — 하네스 코어 이식 준비 (역할 데이터화 + 세션별 역할 파일)

- 세션: `[S2 하네스코어]`, 2026-09-16
- 명세: `Docs/Harness/Harness_Core_Portable.md` (PR #112, `cd51894`)
- 워크트리: `.claude/worktrees/zen-gates-1f61aa`, 브랜치 `claude/zen-gates-1f61aa`
- 결과: **변경 A·B·C 모두 구현. 테스트 76개 전부 통과(기존 65 + 신규 11), 실패 0.** 수동 차단 확인 2건 모두 재현

---

## 1. 변경 파일

```
 .claude/harness.json                      |   7 ++
 .claude/hooks/harness_lib.py              | 200 +++++++++++++++++++++++-----
 .claude/hooks/role.py                     |  39 +++---
 .claude/hooks/session_rules.py            |   3 +
 .claude/hooks/tests/test_session_rules.py |  16 +--
 .gitignore                                |   1 +
 6 files changed, 210 insertions(+), 56 deletions(-)
 .claude/hooks/tests/test_harness_core.py  | 299 (신규)
```

게임 코드(`Assets/`)·서버(`Server/`)·문서(`Docs/`)는 건드리지 않았다. 문서는 이 보고서 하나뿐이다.

## 2. 변경 A — 역할 목록·라벨을 설정으로

- `ROLES`·`ROLE_LABEL` 상수 삭제. `DEFAULT_ROLES`·`DEFAULT_ROLE_LABELS` 로 이름을 바꿔 **설정이 비었을 때의 기본값**으로만 남겼다
- 새 함수 (`harness_lib.py`)
  - `cfg_roles(cfg)` — `cfg["roles"]` 의 키 순서를 그대로 돌려준다. 비어 있으면 `DEFAULT_ROLES`
  - `cfg_role_label(cfg, role)` — `role_labels` 에 없으면 역할 키를 그대로 돌려준다
  - `declare_hint(cfg)` — R0 안내 문구를 `role_declare_hint` 와 `"|".join(cfg_roles(cfg))` 로 조립한다. 설정에 없으면 `DEFAULT_DECLARE_HINT`
  - `cfg_config_errors(cfg)` — `role_prefixes` 에만 있고 `roles` 에 없는 키를 **차단하지 않고** 목록으로 돌려준다
- 명세 2-3 의 사용처 8곳을 모두 고쳤다. `_role_name(role)` 은 판정 컨텍스트(`_CTX["cfg"]`)의 설정에서 라벨을 읽는다(미선언은 그대로 `"미선언"`)
- **설정 오류 로그 위치**: 명세가 "로그에 남긴다" 까지만 정해 두어, 판정마다 반복되지 않게 **SessionStart 훅에서 세션당 한 번** `harness.log` 에 `ERROR ... CFG` 로 남긴다

### 명세에 없던 추가 수정 (같은 이유로 필요)

`_perm_advice(label, op)` 가 **한글 라벨 문자열**(`"브레인"`, `"S2"` …)로 조언을 고르고 있었다. 라벨을 설정으로 빼면 `role_labels` 를 바꾼 프로젝트에서 이 분기가 조용히 전부 "통합" 조언으로 떨어진다. 역할 **키**로 고르도록 바꾸고(`_perm_advice(role)`), `_perm_block` 도 라벨 대신 역할 키를 받아 안에서 라벨을 만들게 했다(호출 6곳). 겉으로 보이는 문구는 그대로다.

남은 라벨 의존은 없고, 역할별 조언 문구(`_decide_edit` 의 `hints`, `_perm_advice`)는 여전히 **코드에 있는 CrimeScene 문구**다. 4단계에서 설정으로 뺄 후보다(4절).

## 3. 변경 B — 역할 상태를 세션별 파일로

- `.claude/.role` (트리당 1개) → **`.claude/roles/<세션ID>.json`** (세션당 1개)
- `_safe_session_id()` 가 `[^A-Za-z0-9_-]` 를 `_` 로 바꾸고 빈 문자열은 `unknown` 으로 만든다. `../`·`/`·`\` 가 섞여도 `roles/` 밖으로 나가지 못한다
- 시그니처: `read_role_file(cwd, session_id=None)` / `write_role(cwd, role, session_id)` / `clear_role(cwd, session_id=None)`. `session_id` 를 주지 않으면 `.session` 에서 읽으므로 기존 호출이 그대로 동작한다
- 읽기 폴백: `roles/<id>.json` 이 없고 옛 `.claude/.role` 의 `session_id` 가 같으면 그것을 읽는다. 쓰기는 항상 새 경로. 마이그레이션 스크립트 없음
- 해제는 자기 세션 파일만 지운다. 같은 세션의 옛 `.role` 이 남아 있으면 그것도 같이 지운다(안 지우면 폴백으로 되살아난다)
- `write_role` 이 끝날 때 `roles/` 가 20개(`MAX_ROLE_FILES`)를 넘으면 수정 시각이 오래된 것부터 지운다
- `.gitignore` 에 `.claude/roles/` 추가. 기존 `.claude/.role` 줄은 그대로 뒀다
- `role.py status` 가 역할 파일 경로를 함께 보여 준다

## 4. 변경 C — 설정이 없으면 통과

`harness_enabled(cwd)` 가 참일 때만 검사한다. 거짓이면 `session_rules.py` 는 **즉시 exit 0(출력·로그 없음)**, `role.py` 의 `session-start`·`prompt` 도 아무것도 출력하지 않고 `.session` 도 만들지 않는다. `decide()` 에도 같은 관문을 둬 라이브러리로 직접 부를 때도 같다.

**명세와 다른 점(의도한 확장)**: 명세는 판정 기준을 `find_repo_root(cwd)` 아래의 `.claude/harness.json` 존재로 정했는데, 여기에 **그 트리의 메인 트리**(`main_tree_of`)도 함께 본다. 이유는 둘이다.

1. 워크트리는 브랜치 내용에 따라 `.claude/harness.json` 이 없을 수 있다. 그러면 하네스 저장소의 워크트리에서 훅이 통째로 꺼진다 — 명세 7장이 경고한 "반대로 아무것도 안 막힌다" 가 그대로 일어난다
2. 기존 테스트 픽스처가 정확히 그 모양이다(임시 저장소의 `.gitignore` 가 `.claude/` 를 무시해 워크트리에 설정이 없다). 메인 트리를 함께 보지 않으면 기존 테스트 65개 중 다수가 "차단이어야 하는데 통과" 로 깨진다

하네스가 없는 프로젝트는 메인 트리에도 설정이 없으므로 명세의 목적(4단계에서 무관한 프로젝트 5개를 R0 으로 막지 않기)은 그대로 달성된다. 신규 테스트 `test_08b` 가 이 경우를 고정한다.

## 5. `harness.json` 에 추가한 키 (최종 형태)

```json
  "role_labels": { "brain": "브레인", "s2": "S2", "s3": "S3", "integration": "통합" },
  "role_declare_hint": {
    "brain": "역할: [브레인]",
    "s2": "역할: [S2 <모듈>]",
    "s3": "역할: [S3 검증]",
    "integration": "역할: [통합]"
  },
```

`role_prefixes` 바로 위에 넣었다. 두 키 모두 없어도 동작한다(기본값). `role_declare_hint` 의 값에는 백틱을 넣지 않는다 — 문구를 조립할 때 감싼다.

## 6. 테스트

```
$ python -m unittest discover -s .claude/hooks/tests
............................................................................
Ran 76 tests in 73.2s

OK
```

- 기존 `test_session_rules.py` 65개 — 전부 통과
- 신규 `test_harness_core.py` 11개 — 명세 6장 1~8 (+ 안내 문구 조립, 설정 오류 보고, 워크트리 관문)

| 신규 테스트 | 명세 6장 |
|---|---|
| `test_01_cfg_roles_follows_config_key_order` | 1 |
| `test_02_label_falls_back_to_role_key` | 2 |
| `test_02b_declare_hint_is_built_from_config` | 2-4 |
| `test_02c_role_prefix_without_roles_entry_is_reported` | 2-2 |
| `test_03_new_role_works_without_code_change` | 3 |
| `test_04_two_sessions_hold_roles_independently` | 4 |
| `test_05_session_id_cannot_escape_roles_dir` | 5 |
| `test_06_old_role_file_read_only_when_session_matches` | 6 |
| `test_07_roles_dir_is_pruned_to_20` | 7 |
| `test_08_plain_repo_is_not_blocked` | 8 |
| `test_08b_worktree_of_harnessed_repo_stays_enabled` | 4장(위 4절) |

### 기존 테스트에서 고친 곳 (6줄)

깨진 것이 아니라 **변경 B 로 계약이 바뀐 자리**다.

1. `declare()` 도우미와 `clear_role(...)` 호출 5곳 — 세션 ID 를 넘기게 했다. 세션별 파일이므로 어느 세션을 해제할지 지정해야 한다
2. `read_role_file(self.wt_s2)` → `read_role_file(self.wt_s2, SID)` — 그 트리에는 `.session` 이 없어 폴백이 `unknown` 을 본다
3. `test_T17` 의 마지막 단언 — 옛 동작은 "다른 세션 ID 가 오면 덮어쓴다(`read_role(SID) is None`)" 였다. 명세 6장 4가 요구하는 새 동작("각자 역할을 갖는다")으로 바꿨다. **의도적으로 뒤집은 유일한 단언이다**
4. `test_T18` 에 `clear_role(self.wt_int, SID)` 한 줄 추가 — 원래 앞 테스트가 남긴 상태에 기대던 순서 의존을 없앴다(단언은 그대로)

## 7. 수동 확인 (명세 7장 2번) — 이 저장소, 이 워크트리

실제 훅 스크립트에 실제 훅 JSON 을 넣어 확인했다. 내 세션(s2)을 건드리지 않으려고 검증용 세션 ID(`manual-verify-0916`)로 돌렸다 — **세션별 역할 파일이 되어 가능해진 확인 방법이다.**

**(1) 미선언 상태에서 `Docs/` 편집 → R0 차단** (차단 메시지 원문)

> 차단(R0): 이 세션은 역할이 선언되지 않아 저장소 안 편집을 할 수 없다(`Docs/SUMMARY.md`). 역할 선언 방법: 첫 메시지를 `역할: [브레인]` / `역할: [S2 <모듈>]` / `역할: [S3 검증]` / `역할: [통합]` 으로 시작하거나, Bash 로 `python .claude/hooks/role.py <brain|s2|s3|integration>` 을 실행한다. 해제: HARNESS_DISABLE=1.

설정에서 조립한 문구가 **옛 하드코딩 문구와 글자까지 같다.**

**(2) 브레인 선언 뒤 `Assets/Jeong/` 편집 → R1 차단**

선언: `[하네스] 역할 선언: brain (브레인). 이 세션은 브레인 역할의 허용 범위 안에서만 편집·git 쓰기를 할 수 있다.`

> 차단(R1): 브레인 세션은 `Assets/Jeong/Scripts/Interrogation/InterrogationManager.cs` 을 편집할 수 없다. 허용 경로: Docs/\*\*, CLAUDE.md, .claude/settings.json, .claude/harness\*.json. 브레인은 Docs/ 와 CLAUDE.md, .claude 설정만 쓴다. 코드·씬 변경은 명세(Docs/Specs)로 S2 세션에 넘긴다(CLAUDE.md 2장). 해제: HARNESS_DISABLE=1.

**(3) `.claude/roles/` 에 파일이 생기고 `.claude/.role` 은 갱신되지 않는다**

```
$ ls .claude/roles/
df5b7055-0c2c-400d-b8d1-e25dba18cc8e.json   ← 이 세션(s2)
manual-verify-0916.json                      ← 위 확인용 세션(brain)
$ ls .claude/.role
ls: cannot access '.claude/.role': No such file or directory
```

같은 트리에서 **두 세션이 서로 다른 역할을 동시에** 들고 있다. 옛 구조에서는 뒤에 선언한 쪽이 앞을 덮어썼다.

### 덤으로 확인된 것 (작업 중 실제로 막힌 것들)

- 이 세션 시작 때 `UserPromptSubmit` 훅이 역할을 남기지 않아(`harness.log` 에 declare 줄 없음) 첫 저장소 편집이 **R0 으로 막혔다.** `CLAUDE.md` 7장의 수동 선언(`python .claude/hooks/role.py s2`)으로 복구했고, 그 선언이 **새 경로에 기록됐다**. 원인은 이 작업 범위 밖이라 손대지 않았다 — 하네스 자체가 아니라 첫 프롬프트에서 훅이 돌지 않은 쪽으로 보인다
- `.claude/.session` 과 `.claude/roles/<다른 세션>.json` 을 셸로 지우려다 **R1 으로 막혔다.** 역할 상태 파일은 어떤 역할의 `edit_allow` 에도 없다 → **한 세션이 다른 세션의 역할 파일을 쓰거나 지울 수 없다**(역할 사칭 방지). 의도한 성질로 보고 그대로 뒀다. 확인용 `manual-verify-0916.json` 은 지우지 못해 남아 있다(gitignore 대상이고 20개 넘으면 자동으로 지워진다)

## 8. 4단계(유저 홈 승격) 때 걸릴 것

1. **훅 옆 기본 설정(`CLAUDE_DIR/harness.json`)의 의미가 바뀐다.** 지금 `load_config` 는 훅 옆 설정을 기본으로 깔고 대상 트리 설정으로 덮어쓴다. 훅이 `~/.claude/hooks/` 로 가면 **CrimeScene 의 `owner_paths`·`ssh_allowed_hosts` 가 모든 프로젝트의 기본값**이 된다. `harness_enabled` 는 대상 트리만 보므로 차단되지는 않지만, 하네스를 쓰는 다른 프로젝트에서 엉뚱한 값이 섞인다. 4단계에서 **훅 옆 설정은 읽지 않거나, 프로젝트 없는 키만 남긴 뼈대로 바꿔야 한다**
2. **역할별 조언 문구가 아직 코드에 있다.** `_decide_edit` 의 `hints` 4줄과 `_perm_advice` 의 조언 4줄이 CrimeScene 문장이다(`Assets/Jeong`, `Docs/Specs`, `CLAUDE.md 6-6`). 역할 키로 고르므로 **모르는 역할이면 빈 문자열/통합 조언**이 나온다. `roles.<키>.advice` 같은 키로 설정에 빼는 것이 다음 후보다
3. **규칙 문구에 박힌 프로젝트 사실.** C2(`Assets/Jeong 밖`), C3(`Packages/ProjectSettings/UserSettings/Library`), G11(`crimescene-ec2`, IP)이 메시지 안에 있다. 판정은 이미 설정 기반이고 **문구만** 남았다
4. **`is_project_tree`(F12)는 `CLAUDE_PROJECT_DIR` 하나만 본다.** 사용자 홈 훅이 여러 프로젝트를 섬기면 "프로젝트 저장소" 판정은 세션마다 달라지는데, 지금 구조로도 동작한다(세션이 자기 프로젝트를 가리키므로). 다만 **한 세션이 다른 프로젝트 저장소를 건드릴 때 그 프로젝트의 하네스가 적용되지 않는다** — 현재도 같은 한계이고, 4단계에서 결정할 사안이다
5. **`settings.json` 이관.** 훅 등록을 `~/.claude/settings.json` 으로 올리면 저장소 `settings.json` 의 훅 항목과 **이중 등록**될 수 있다(같은 훅이 두 번 돌면 차단 메시지가 두 번 뜬다). 저장소 쪽에서 훅 항목을 뺄 시점을 4단계 명세에 적어야 한다
6. **옛 `.role` 폴백 삭제 시점.** 세션 ID 가 일치해야만 읽으므로 실질적으로는 이미 죽은 경로다. 4단계나 그 다음에 `OLD_ROLE_FILE` 관련 코드(3곳)를 지우면 된다

## 9. 다음 단계

- **통합 세션**: 이 브랜치(`claude/zen-gates-1f61aa`)를 가져가 푸시·PR. 훅이 바뀌었으므로 **메인 트리에 적용된 뒤 열리는 세션부터** 새 동작이다. 이미 열려 있는 세션은 옛 `.role` 폴백으로 버티다가 재시작 때 새 경로를 쓴다
- 검증(S3)이 필요하면 이 보고서와 `python -m unittest discover -s .claude/hooks/tests` 76개가 입력이다
