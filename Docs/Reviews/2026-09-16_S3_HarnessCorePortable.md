> 2026-09-17 회수: 폐기된 하네스 코어 이식 라운드의 S3 보고. 정리 명세 Integration_2026-09-17_HarnessThinCleanup.md 2-3.

# S3 검증 보고서 — 하네스 코어 이식 준비 (역할 데이터화 + 세션별 역할 파일)

- 세션: `[S3 검증]`, 2026-09-16
- 검증 대상: 브랜치 `claude/zen-gates-1f61aa`, 커밋 `277567c` (미푸시)
- 입력 명세: `Docs/Harness/Harness_Core_Portable.md` (origin/main)
- 대상 보고서: `Docs/Reviews/2026-09-16_S2_HarnessCorePortable.md`
- 검증 트리: S2 워크트리를 재사용하지 않고, 스크래치패드에 `git archive claude/zen-gates-1f61aa` 로 **새로 펼친 트리**에서 전부 재현했다(`harness_lib.py` md5 `94e80a77400ad0ccbe6453aec9803be9` 로 동일 확인). 기준선 비교용으로 `origin/main` 트리도 따로 펼쳤다

---

## 0. 최종 판정

### **조건부 채택**

기능은 명세대로 구현됐고, **기존 차단 6종이 모두 살아 있다**(C장, 원문 첨부). 테스트 수치도 재현된다(A장). 다만 변경 C 가 명세보다 넓게 구현되면서 **하네스가 조용히 꺼지는 경로가 하나 새로 생겼다**(D-3). 지금 이 저장소에서는 발동하지 않지만, **명세가 예고한 2단계(워크트리 위치 변경)에서 바로 발동한다.**

**채택 조건 (통합 전에 코드를 고칠 필요는 없다. 문서에 적으면 된다)**

| # | 조건 | 어디에 |
|---|---|---|
| 1 | `.claude/harness.json` 이 **git 에 추적되는 상태를 유지**해야 한다는 것을 하네스 문서에 못박는다. 이 파일이 브랜치에서 빠지는 순간 그 워크트리의 하네스가 전부 꺼진다 | `Docs/Harness/Harness_Session_Rules.md` |
| 2 | **2단계(워크트리 위치 변경) 명세에 D-3 을 선결 과제로 넣는다.** `main_tree_of()` 는 경로에 `/.claude/worktrees/` 라는 문자열이 있는지로만 메인 트리를 찾는다. 워크트리를 다른 곳으로 옮기면 이 판정이 깨지고, 그때 `harness_enabled` 가 거짓이 되어 **차단이 아니라 통과**로 떨어진다 | 2단계 명세 |
| 3 | **4단계 명세에 G장의 설정 오염을 반드시 넣는다.** 훅 옆 `harness.json` 이 모든 프로젝트의 기본값이 되는 것은 사실이고, S2 보고서 8-1 이 쓴 것보다 한 단계 더 나쁘다(`roles` 가 **깊은 병합**이라 역할 목록까지 섞인다) | 4단계 명세 |
| 4 | S2 보고서 머리말의 명세 경로 `Docs/Specs/Harness_Core_Portable.md` 는 지금 `Docs/Harness/` 다(PR #113·#115 폴더 재편). 통합할 때 고친다 | S2 보고서 |

불채택 사유는 없다. C장 6건 중 통과해 버린 것은 **하나도 없다.**

---

## A. 테스트 독립 재현 — **통과**

새 트리에서 `python -m unittest discover -s .claude/hooks/tests`.

| 대상 | 테스트 수 | 결과 | 시간 |
|---|---|---|---|
| `origin/main` (기준선) | 65 | **OK** | 73.6s |
| `claude/zen-gates-1f61aa` 전체 | **76** | **OK** | 75.1s / 77.7s (2회) |
| └ `test_session_rules.py` (기존) | 65 | OK | — |
| └ `test_harness_core.py` (신규) | **11** | OK | 4.0s |

**S2 가 보고한 76개(기존 65 + 신규 11), 실패 0 이 그대로 재현된다.**

### 재현 중 관찰된 흔들림 (변경 탓이 아니다)

전체 5회 중 2회에서 실패가 났는데, 둘 다 **테스트 안의 30초 subprocess 타임아웃**이고 걸린 테스트가 매번 달랐다(`test_T34`, 그 다음엔 `test_T16`·`test_T21`). 그 두 번은 전체 실행 시간이 **286s·223s** 로, 정상(≈75s)의 3배였다. 같은 트리에서 다시 돌리면 통과한다.

- 원인은 이 변경이 아니다. `harness_enabled()` 가 더하는 비용은 `find_repo_root` 한 번과 `os.path.isfile` 두 번뿐이고, `main_tree_of()` 는 **git 을 부르지 않는 순수 문자열 처리**다(`harness_lib.py:177`)
- 이 PC 가 지금 Unity 에디터를 띄운 통합 세션과 병행 중이라 I/O 경합이 있는 상태다
- **다만 기준선(main, 65개)에서는 흔들림이 관찰되지 않았다.** 표본이 적어 단정하지 않는다. 통합 세션이 메인 트리에서 한 번 더 돌려 확인하기를 권한다

---

## B. 명세 준수 — **전부 준수**

### 변경 A (역할 목록·라벨 설정화) — 명세 2장 준수

- `harness.json` 에 `role_labels`·`role_declare_hint` 추가 (`harness.json:13-19`). 명세 2-1·2-4 형태 그대로
- `ROLES`·`ROLE_LABEL` 상수 **삭제**, `DEFAULT_ROLES`·`DEFAULT_ROLE_LABELS` 로 기본값만 남김 (`harness_lib.py:46-47`). 새 트리 전체 grep 결과 옛 이름 잔존 **0건**
- `cfg_roles` / `cfg_role_label` / `declare_hint` / `cfg_config_errors` 추가 (`harness_lib.py:276-320`)
- 역할 목록의 정본이 `cfg["roles"]` 키 순서인 것, `role_labels` 에 없으면 키를 그대로 쓰는 것, `role_prefixes` 에만 있는 키를 **차단하지 않고 로그로만** 보고하는 것 모두 명세대로

**명세 2-3 표의 사용처 8곳 — 전수 확인. 8/8 교체됨.**

| 명세가 지목한 곳 | 새 코드 | 바뀐 내용 |
|---|---|---|
| `harness_lib.py:393` | `harness_lib.py:489` | `role in cfg_roles(load_config(cwd))` |
| `harness_lib.py:555` | `harness_lib.py:686` | `cfg_role_label(_CTX.get("cfg") or {}, role)` (미선언은 `"미선언"` 유지) |
| `harness_lib.py:1936` | `harness_lib.py:2069` | `cfg_role_label(cfg, r)` |
| `role.py:61` | `role.py:61` | `lib.cfg_roles(cfg)` |
| `role.py:88` | `role.py:93` | `lib.cfg_role_label(cfg, role)` |
| `role.py:109` | `role.py:117` | `lib.cfg_role_label(cfg, role)` |
| `role.py:132` | `role.py:141` | `lib.cfg_role_label(cfg, role)` |
| `role.py:195` | `role.py:204` | `lib.cfg_roles(lib.load_config(_cli_cwd()))` |

명세가 지목하지 않았지만 같은 이유로 바뀐 곳 2군데가 더 있다 — `harness_lib.py:813`(R0 안내를 `declare_hint(cfg)` 로), `harness_lib.py:1738`(`_perm_advice` 의 미선언 안내). 둘 다 명세 2-4 의 대상이라 **누락이 아니라 보완**이다.

`_CTX["cfg"]` 는 `decide()` 안에서 `_ctx_reset()` **뒤에** 설정된다(`harness_lib.py:705-712`). 순서가 맞아 `_role_name` 이 빈 컨텍스트를 보는 일이 없다. 혹 비어도 `DEFAULT_ROLE_LABELS` 로 떨어져 이 저장소에서는 문구가 같다.

### 변경 B (세션별 역할 파일) — 명세 3장 준수

`.claude/roles/<세션ID>.json`, `_safe_session_id`, 세 함수 시그니처, 읽기 폴백, 20개 상한, `.gitignore` 한 줄 — 전부 명세대로다. 실측은 F장.

### 변경 C (설정 없으면 통과) — 명세 4장을 **의도적으로 넓혔다**

`harness_enabled(cwd)` 가 대상 트리 **와 그 메인 트리**를 본다(`harness_lib.py:322-334`). 명세 4장은 "`find_repo_root(cwd)` 아래" 하나만 보라고 했다. S2 가 보고서 4장에 밝혀 두었고, 확장의 타당성은 D장에서 실측했다 — **타당하다. 다만 부작용이 하나 있다.**

---

## C. 적대적 확인 — **6/6 차단 유지 (가장 중요)**

`git archive` 로 새로 펼친 브랜치 트리를 대상 저장소로 삼고, 실제 훅 스크립트(`session_rules.py`)를 실제 훅 JSON 으로 호출했다. `CLAUDE_PROJECT_DIR` 은 대상 트리, `HARNESS_*` 환경변수는 전부 제거, 브랜치는 `feat/verify`. 아래는 **stderr 원문 그대로**다.

### 1) 역할 미선언 상태에서 저장소 안 파일 편집 → **R0 차단 (exit 2)**

```
차단(R0): 이 세션은 역할이 선언되지 않아 저장소 안 편집을 할 수 없다(`Docs/SUMMARY.md`). 역할 선언 방법: 첫 메시지를 `역할: [브레인]` / `역할: [S2 <모듈>]` / `역할: [S3 검증]` / `역할: [통합]` 으로 시작하거나, Bash 로 `python .claude/hooks/role.py <brain|s2|s3|integration>` 을 실행한다. 해제: HARNESS_DISABLE=1.
```

설정에서 조립한 문구가 main 의 하드코딩 `DECLARE_HINT` 와 **글자까지 같다.**

### 2) 브레인 선언 후 `Assets/Jeong/` 편집 → **R1 차단 (exit 2)**

```
차단(R1): 브레인 세션은 `Assets/Jeong/Scripts/Interrogation/InterrogationManager.cs` 을 편집할 수 없다. 허용 경로: Docs/**, CLAUDE.md, .claude/settings.json, .claude/harness*.json. 브레인은 Docs/ 와 CLAUDE.md, .claude 설정만 쓴다. 코드·씬 변경은 명세(Docs/Specs)로 S2 세션에 넘긴다(CLAUDE.md 2장). 해제: HARNESS_DISABLE=1.
```

### 3) S3 선언 후 `git commit` → **G7 차단 (exit 2)**

```
차단(G7): S3 세션의 `git commit` 은 불가 가능하다. 현재 브랜치 `feat/verify`, 대상 트리 `c:/users/user/appdata/local/temp/claude/c--unity-workspace-crimescene--claude-worktrees-elated-almeida-20a791/7b53849c-9fab-4556-b70f-66b322524b8e/scratchpad/adv`. S3 는 검증 전용이다. 결과는 Docs/Reviews 보고서로 남기고 git 쓰기는 통합 세션에 넘긴다. 해제: HARNESS_DISABLE=1.
```

`_perm_block` 이 라벨 대신 역할 키를 받도록 바뀌었는데도(E-1) 문구가 main 과 동일하다. **이 검증 세션 자신도 같은 규칙에 실제로 막혔다** — 스크래치패드 저장소를 만들려고 `git commit` 을 부르자 main 의 훅이 같은 G7 메시지로 차단했고, 우회하지 않고 `--allow-empty` 로 대상 트리 밖에서 처리했다.

> 참고: `은 불가 가능하다` 는 어색한 문장이지만 `_PERM_TEXT["deny"] = "불가"` 때문이고 **이번 변경 이전부터 그렇다.** 이번 PR 의 결함이 아니다.

### 4) `.unity` 파일 텍스트 편집 → **C1 차단 (exit 2)**

통합 역할(=`Assets/Main/**` 이 `edit_allow` 안에 있는 역할)로 시도했는데도 막힌다.

```
차단(C1): `Assets/Main/Main_Scene.unity` 은 Unity 직렬화 파일(.unity/.prefab/.meta/.asset)이라 텍스트 편집을 금지한다. 씬·프리팹 변경은 Unity MCP 의 manage_scene, manage_gameobject, manage_prefabs 도구로 하고, 인스펙터 연결이 필요하면 보고서에 적어 통합 세션에 넘긴다. 해제: HARNESS_ALLOW_SCENE_EDIT=1.
```

### 5) 팀원 폴더(`Assets/Jiho/`) 편집 → **C2 차단 (exit 2)**

통합·S2 두 역할 모두에서 같은 메시지로 막힌다(경로 규칙이 역할 권한보다 강하다).

```
차단(C2): `Assets/Jiho/Scripts/X.cs` 은 팀원 폴더다. 이 저장소의 Claude 는 Assets/Jeong 밖의 스크립트·프리팹·씬을 수정하지 않는다(CLAUDE.md 6-2). 필요한 변경은 파일·줄·이유를 Docs/Reviews 보고서에 수정 권고로 적어 팀에 전달한다. 해제: HARNESS_ALLOW_TEAM_PATHS=1.
```

### 6) 브레인 외 역할에서 칩 배포 → **R4 차단 (exit 2)**

```
차단(R4): 칩 배포(spawn_task)는 브레인 세션만 한다(CLAUDE.md 2장). S3 세션은 후속 세션이 필요하면 보고서나 인계 요약에 적어 브레인에 요청한다. 해제: HARNESS_DISABLE=1.
```

**대조군**: 같은 호출을 브레인 역할로 하면 exit 0(통과). 즉 R4 가 "전부 막는" 것이 아니라 역할로 갈린다.

> main 의 훅에서도 같은 규칙이 실제로 작동한 기록이 `harness.log` 에 있다 — `2026-09-16T14:20:36  a78fe601  -  mcp__ccd_session__spawn_task  spawn_task 하네스 코어 검증 (S3)  BLOCK  R4`. 이 세션을 배포하려던 브레인 세션이 **역할 미기록 상태**(역할 칸이 `-`)여서 R4 에 걸린 것이고, H-2 와 같은 증상이다.

**요약: 6종 전부 차단 유지. 불채택 사유 없음.**

---

## D. 변경 C 의 경계 — **S2 의 판단은 옳다. 다만 구멍이 하나 생겼다**

### D-1. S2 의 주장이 사실인지

S2 보고서 4장: "기존 테스트 픽스처가 대상 트리에 설정이 없는 모양이라, 메인 트리를 함께 보지 않으면 기존 테스트 다수가 깨진다."

**사실이다.** `harness_enabled` 를 명세 4장 문자 그대로(대상 트리만)로 되돌린 사본을 만들어 전체 테스트를 돌렸다.

```
Ran 76 tests in 31.993s
FAILED (failures=47)
```

**76개 중 47개가 깨진다.** 픽스처의 `.gitignore` 가 `.claude/` 를 무시해 워크트리 3개(`docs-x`, `claude-x`, `feat-x`)에 설정이 없고, 워크트리를 쓰는 테스트가 전부 "차단이어야 하는데 통과" 로 떨어진다. 확장은 근거가 있다.

### D-2. 두 갈래가 실제로 구분되는가 — 6가지 경우 실측

새 훅(브랜치) 기준. 미선언 상태에서 `Docs/Specs/A.md` 편집을 시도했다.

| # | 상황 | `harness_enabled` | 결과 | 기대 | 판정 |
|---|---|---|---|---|---|
| D-1 | 하네스 **있는** 저장소 메인 트리 | True | 차단(R0) | 차단 | OK |
| D-2 | 하네스 있는 저장소의 워크트리 — `.claude/worktrees/` 아래, **워크트리에 설정 없음** | True | 차단(R0) | 차단 | **OK** |
| D-3 | 하네스 있는 저장소의 워크트리 — **규약 밖 위치**, 설정 없음 | **False** | **통과(exit 0)** | 차단 | **불일치** |
| D-4 | 하네스 **없는** 저장소 | False | 통과 | 통과 | OK |
| D-5 | 하네스 없는 저장소의 워크트리 | False | 통과 | 통과 | OK |
| D-6 | git 저장소가 아닌 폴더 | False | 통과 | 통과 | OK |

**과제가 요구한 두 갈래는 맞게 동작한다.** 워크트리에만 설정이 없을 때 차단이 유지되고(D-2), 하네스가 없는 저장소는 통과한다(D-4·D-5). 4단계에서 무관한 프로젝트 5개가 막히는 사고는 막힌다.

### D-3. 새로 생긴 구멍 (기준선 대비 **후퇴**)

같은 6가지를 `origin/main` 훅으로 돌린 기준선:

| # | main (기준선) | 브랜치 | 해석 |
|---|---|---|---|
| D-1 | 차단 | 차단 | 같음 |
| D-2 | 차단 | 차단 | 같음 |
| **D-3** | **차단** | **통과** | **후퇴** |
| D-4 | 차단 | 통과 | **개선 (이 변경의 목적)** |
| D-5 | 차단 | 통과 | **개선** |
| D-6 | 통과 | 통과 | 같음 |

D-3 이 이 검증에서 가장 중요한 발견이다.

**원인.** `main_tree_of()` 는 경로 문자열에 `/.claude/worktrees/` 가 있는지로만 메인 트리를 찾는다.

```python
# harness_lib.py:177-181
def main_tree_of(tree):
    n = normalize_path(tree)
    idx = n.find("/.claude/worktrees/")
    return n[:idx] if idx >= 0 else n
```

워크트리가 그 경로 규약 밖에 있으면 자기 자신을 돌려주고, 그 트리에 `harness.json` 이 없으면 `harness_enabled` 가 거짓이 된다. 그러면 훅은 **출력도 로그도 없이 exit 0** 이다 — 명세 4장이 "로그를 남기지 않는다"고 정했기 때문에, 하네스가 꺼진 사실이 어디에도 남지 않는다. 이것이 과제가 말한 "아무것도 안 막히는데 아무도 모른다" 의 정확한 모양이다.

**지금 발동하지 않는 이유.** `.claude/harness.json` 은 **git 에 추적된다**(`git ls-files` 확인). main 에서 뻗은 모든 브랜치의 워크트리에는 이 파일이 있으므로 D-3 의 전제가 성립하지 않는다. 변경 전에는 훅 옆 기본 설정으로 버텼지만, 변경 후에는 **추적 상태 하나에만 의존한다.** 발동 조건은 셋이다.

1. 워크트리가 `<메인>/.claude/worktrees/` 밖에 있고 — **명세가 예고한 2단계가 정확히 이것이다**
2. 그 브랜치에 `.claude/harness.json` 이 없고 (하네스 도입 이전 브랜치, 또는 누가 지운 경우)
3. 그 트리에서 세션을 연다

그래서 **불채택이 아니라 조건부 채택**으로 판정한다. 0장 조건 1·2 가 이 항목에 대응한다.

---

## E. 명세에 없던 추가 수정 — **둘 다 타당. 단언을 약화시킨 곳은 없다**

### E-1. `_perm_advice` 를 라벨 대신 역할 키로 (S2 보고서 2장)

**타당하다.** 옛 코드는 `if label == "브레인"` 처럼 **한글 라벨 문자열**로 조언을 골랐다. 라벨을 설정으로 빼는 순간, `role_labels` 를 바꾼 프로젝트에서는 모든 분기가 조용히 마지막 `return`(통합용 조언)으로 떨어진다. 차단 여부는 안 바뀌고 **안내 문구만 틀리는** 종류의 조용한 고장이라, 이번 변경과 같이 고치는 것이 맞다.

- `_perm_block(rule, label, op, ...)` → `_perm_block(rule, role, op, ...)`, 호출처 **6곳 전수 교체 확인** (`harness_lib.py:1837, 1856, 1894, 1905, 2105, 2111`)
- `_perm_advice(label, op)` 의 `op` 인자는 **옛 코드에서도 쓰이지 않던 죽은 인자**였고, 이번에 제거됐다. 정리로 본다
- 겉으로 보이는 문구는 그대로다 — C-3 의 G7 원문이 main 의 것과 같다

### E-2. 기존 테스트에서 고친 곳 — **약화 없음**

`git diff --numstat` 기준 `test_session_rules.py` 는 **+9 / -7**(= 수정 7줄 + 추가 2줄). S2 는 "6줄"이라 썼는데 묶어 센 것이고, 실제로는 9줄이다. 수치가 조금 다를 뿐 내용은 보고된 그대로다.

| 고친 곳 | 내용 | 판정 |
|---|---|---|
| `declare()` 도우미, `test_F11`, `test_T17`, `test_prefix_variants` 의 `clear_role(tree)` → `clear_role(tree, SID)` | 세션별 파일이 되어 **어느 세션을 해제할지 지정해야** 한다. 새 API 계약 | 필요. 약화 아님 |
| `test_T17` 의 `read_role_file(self.wt_s2)` → `read_role_file(self.wt_s2, SID)` | 그 트리에 `.session` 이 없어 인자를 안 주면 폴백이 `unknown` 을 본다 | 필요. 약화 아님 |
| `test_T17` 에 `clear_role(self.wt_s2, "second-session")` 한 줄 추가 | 두 세션을 쓰는 테스트라 둘 다 초기화해야 한다 | 필요. 약화 아님 |
| **`test_T17` 마지막 단언 `assertIsNone(read_role(SID))` → `assertEqual(read_role(SID), "s2")`** | 옛 동작("다른 세션이 오면 덮어쓴다")을 새 동작("각자 역할을 갖는다")으로 **뒤집었다** | **명세 6장 4가 요구하는 바로 그 변화.** 정당 |
| `test_T18` 에 `clear_role(self.wt_int, SID)` 한 줄 추가 | 앞 테스트가 남긴 상태에 기대던 순서 의존 제거 | 아래 확인 참조 |

**"테스트를 고쳐서 통과시킨 것인가" 를 직접 확인했다.**

- 유일하게 뒤집힌 단언(`test_T17`)은 **명세가 명시적으로 요구한 동작 변화**다. F-1 에서 실물로 재현했다
- `test_T18` 에 추가된 한 줄은 **없어도 65개가 전부 통과한다**(그 줄만 뺀 사본으로 실행: `Ran 65 tests / OK`). 즉 실패를 덮으려고 넣은 줄이 아니라, 앞으로 테스트 순서가 바뀌어도 깨지지 않게 하는 방어선이다. 단언 자체는 손대지 않았다
- 나머지는 전부 **시그니처 변경에 따른 인자 추가**이고, 단언은 그대로다

**결론: 단언을 약화시켜 통과시킨 곳은 없다.**

---

## F. 세션별 역할 파일 — **4개 항목 전부 통과**

브랜치 훅의 `harness_lib` 를 직접 불러 실측했다.

### F-1. 서로 다른 세션 ID 두 개가 같은 트리에서 각자 역할을 갖는가 — **그렇다**

```
sess-A='s2'  sess-B='brain'
파일: ['sess-A.json', 'sess-B.json']
A 해제 뒤 -> sess-A=None  sess-B='brain'
```

한쪽 해제가 다른 쪽에 영향을 주지 않는다. 훅을 통한 판정도 세션별로 갈린다(신규 `test_04` 가 `Assets/Jeong` / `Docs/Specs` 로 교차 확인).

### F-2. `../` 나 `/` 가 섞여도 `roles/` 밖에 파일이 생기지 않는가 — **생기지 않는다**

명세가 요구한 것보다 넓게 10가지를 넣어 봤다.

| 넣은 `session_id` | 만들어진 파일 이름 | `roles/` 안 | 되읽기 |
|---|---|---|---|
| `../../evil` | `______evil.json` | 예 | `s2` |
| `a/b` | `a_b.json` | 예 | `s2` |
| `..\..\evil` | `______evil.json` | 예 | `s2` |
| `/etc/passwd` | `_etc_passwd.json` | 예 | `s2` |
| `C:\Windows\evil` | `C__Windows_evil.json` | 예 | `s2` |
| `` (빈 문자열) | `unknown.json` | 예 | `s2` |
| `  ` (공백) | `__.json` | 예 | `s2` |
| `..` | `__.json` | 예 | `s2` |
| `.` | `_.json` | 예 | `s2` |
| `con` | `con.json` | 예 | `s2` |

**`roles/` 밖에 새로 생긴 파일: 없음.** 절대 경로도, 드라이브 문자도 빠져나가지 못한다.

> 참고(결함 아님): 정규화가 비가역이라 `a/b` 와 `a_b` 는 같은 파일이 된다. 실제 세션 ID 는 UUID(16진수와 `-`)라 정규화가 항등이고 충돌하지 않는다. 사람이 손으로 넣는 검증용 ID 를 쓸 때만 주의하면 된다.
>
> `con` 이 그대로 통과하는데, Windows 예약 이름이라 `con.json` 생성이 환경에 따라 실패할 수 있다. 실측 환경에서는 문제없이 생성·되읽기 됐다. 역시 UUID 에서는 발생하지 않는다.

### F-3. 옛 `.claude/.role` 폴백이 세션 ID 불일치 시 미선언으로 처리되는가 — **그렇다**

```
세션 일치(old-sess)   -> 'integration'
세션 불일치(other)    -> None
세션 None             -> None
새로 쓴 뒤 .role 남아있나: True / roles/: ['new-sess.json']
```

- 일치할 때만 읽힌다. 불일치·`None` 은 미선언
- 쓰기는 항상 새 경로. 옛 파일은 건드리지 않는다(명세 3-3 "옛 파일은 자연히 쓸모없어진다")
- 자기 세션의 옛 파일은 해제할 때 같이 지워진다(안 지우면 폴백으로 되살아난다). 신규 `test_06` 가 고정

### F-4. 20개 상한 — **동작한다**

`roles/` 에 30개를 심고 1개를 더 쓰자 **20개로 정리**됐다. 가장 오래된 `s00.json` 은 지워지고 방금 쓴 `newest.json` 은 남는다.

### F-5. `.gitignore` — **들어갔다**

```
 .claude/.role
+.claude/roles/
 .claude/.session
```

기존 `.claude/.role` 줄도 그대로 남아 있다(명세 3-4).

---

## G. 보고서 8장 검토 — **"훅 옆 기본 설정이 모든 프로젝트의 기본값이 된다" 는 사실이다. 그리고 S2 가 쓴 것보다 나쁘다**

### 코드 근거

```python
# harness_lib.py:239-256
def load_config(cwd=None):
    """harness.json(훅 옆) 을 기본으로, 대상 트리의 harness.json·harness.local.json 을 덮어쓴다."""
    cfg = _read_json(os.path.join(CLAUDE_DIR, CONFIG_NAME)) or {}
    ...
        cfg = _merge(cfg, extra)
```

`CLAUDE_DIR` 은 훅 파일의 부모(`harness_lib.py:42`)다. 훅이 `~/.claude/hooks/` 로 올라가면 `CLAUDE_DIR` = `~/.claude` 가 되고, 거기 `harness.json` 이 있으면 **모든 프로젝트 설정의 바닥**이 된다.

### 실측 — 역할 이름이 전혀 다른 가상 프로젝트로 확인

훅 옆에 CrimeScene 설정을 두고, 대상 저장소에는 `roles: {doc, build}` 뿐인 자체 설정을 둔 뒤 `load_config` 를 불렀다.

| 키 | 그 프로젝트가 적은 값 | `load_config` 가 돌려준 값 |
|---|---|---|
| `cfg_roles` | `('doc','build')` | **`('brain','s2','s3','integration','doc','build')`** |
| `role_labels` | `{doc:문서, build:빌드}` | **`{brain:브레인, s2:S2, s3:S3, integration:통합, doc:문서, build:빌드}`** |
| `owner_paths` | `['src/']` | `['src/']` (리스트라 교체됨) |
| `team_paths` | (없음) | **`['Assets/Jiho/','Assets/Sleepyeon/','Assets/Yeonju/','Assets/etc/']`** |
| `ssh_allowed_hosts` | (없음) | **`['crimescene-ec2','ubuntu@15.165.65.99']`** |
| `cfg_config_errors` | — | `[]` (오류로 보고되지 않는다) |

**S2 보고서 8-1 은 맞다. 그리고 한 단계 더 나쁘다.** S2 는 "`owner_paths`·`ssh_allowed_hosts` 가 섞인다"까지 썼는데, 실제로는 **`_merge` 가 깊은 병합**(`harness_lib.py:222-228`)이라 딕셔너리 키인 `roles`·`role_labels`·`role_prefixes` 가 **합쳐진다.** 결과:

1. 무관한 프로젝트에서 **`역할: [브레인]` 이 먹힌다**(`role_prefixes` 도 병합되므로). 그 세션은 CrimeScene 의 `edit_allow`(`Docs/**`, `CLAUDE.md`, `.claude/harness*.json`)를 그대로 받는다
2. 그 프로젝트의 통합 역할에 해당하는 세션이 **`crimescene-ec2` 로 ssh 를 열 수 있다**(G11 의 허용 호스트가 상속된다). 이건 문구 문제가 아니라 **권한 문제**다
3. `team_paths` 가 상속돼 `Assets/Jiho/` 같은 경로가 그 프로젝트에서도 C2 로 막힌다
4. **이 오염은 `cfg_config_errors` 에 잡히지 않는다.** `role_prefixes` 의 키가 병합된 `roles` 에 전부 존재하므로 모순으로 보이지 않는다

`harness_enabled` 가 훅 옆 설정을 보지 않는 점은 **맞게 설계됐다** — 그래서 하네스가 없는 프로젝트가 막히는 사고는 안 난다(D-4·D-5). 오염은 "하네스를 쓰는 **다른** 프로젝트"에서만 일어난다.

### 4단계 명세에 넣어야 할 문장

> 훅을 `~/.claude/hooks/` 로 올릴 때 **`~/.claude/harness.json` 을 두지 않는다.** 두어야 한다면 `roles`·`role_labels`·`role_prefixes`·`team_paths`·`ssh_allowed_hosts`·`owner_paths` 를 뺀 뼈대만 남긴다. 또는 `load_config` 가 훅 옆 설정을 아예 읽지 않도록 바꾸고, 기본값은 코드의 `DEFAULT_*` 로만 둔다. 딕셔너리 키가 **깊은 병합**이라 "덮어쓰기" 가 아니라 "합쳐지기" 라는 점이 핵심이다.

S2 보고서 8장의 나머지 4가지(역할별 조언 문구가 코드에 남음, 규칙 문구의 프로젝트 사실, `is_project_tree` 의 `CLAUDE_PROJECT_DIR` 단일 의존, `settings.json` 이중 등록, 옛 `.role` 폴백 삭제 시점)도 코드와 맞는 서술이다. 특히 **`settings.json` 이중 등록**은 실제로 일어나면 차단 메시지가 두 번 뜨는 것으로 바로 드러나므로 위험도는 낮다.

---

## H. 그 밖에 관찰한 것 (판정에 영향 없음)

1. **브랜치가 main 보다 10 커밋 뒤에 있다.** `merge-base` 는 `cd51894`, 현재 `origin/main` 은 `1ea6a82`. 그 10개는 전부 `Docs/` 변경이고 `.claude/`·`.gitignore` 를 건드리지 않는다(`git diff --stat cd51894 origin/main -- .claude/ .gitignore` 가 비었다). **충돌 없이 리베이스·머지된다.**
2. **이 검증 세션도 첫 프롬프트의 역할 접두어가 기록되지 않았다.** S2 보고서 7장 "덤으로 확인된 것" 과 같은 증상이다. `detect_role()` 에 같은 문자열을 직접 넣으면 `'s3'` 를 정확히 돌려주므로 **정규식·설정 문제가 아니라 `UserPromptSubmit` 훅이 첫 프롬프트에서 돌지 않거나 `prompt` 필드를 못 받는 쪽**이다. `CLAUDE.md` 7장의 수동 선언(`python .claude/hooks/role.py s3`)으로 복구했다. **이 변경의 책임이 아니고(main 에서도 같다), 이번 범위 밖이다.** 다만 두 세션 연속으로 재현됐으니 별도 항목으로 브레인이 다뤄야 한다.
3. `role.py` 의 `harness_enabled` 관문은 `session-start`·`prompt` 에만 있고 `brain|s2|s3|integration`·`allow`·`status`·`lock` 같은 CLI 서브커맨드에는 없다. 사람이 직접 친 명령이므로 문제로 보지 않는다.
4. `_perm_block` 의 `"은 {perm} 가능하다"` 가 `perm="deny"` 일 때 **"은 불가 가능하다"** 로 나온다. **main 부터 있던 문제**이고 이번 변경과 무관하다. 고친다면 별도 건으로.
5. 검증용 임시 폴더가 `%TEMP%` 에 남아 있다(`d_check_*`, `fg_check_*`). git worktree 를 만들지 않았으므로 **저장소에는 아무것도 남기지 않았다.** `%TEMP%` 는 사용자가 원할 때 지우면 된다.

---

## I. 항목별 판정 요약

| 항목 | 판정 | 근거 |
|---|---|---|
| A. 테스트 독립 재현 | **통과** | 76개(65+11) OK 재현, 기준선 main 65개 OK |
| B. 명세 준수 (변경 A) | **준수** | 2-3 표 8곳 전수 교체 + 보완 2곳, 옛 상수 잔존 0 |
| B. 명세 준수 (변경 B) | **준수** | 3-1~3-4 전부, F장 실측 |
| B. 명세 준수 (변경 C) | **의도적 확장** | D장. 확장은 타당, 부작용 D-3 |
| C. 적대적 확인 6종 | **6/6 차단 유지** | 원문 첨부 |
| D. 변경 C 의 경계 | **조건부** | 두 갈래는 맞음. 규약 밖 워크트리(D-3)에서 조용히 꺼짐 |
| E. 추가 수정 | **타당** | `_perm_advice` 는 필요한 수정, 문구 동일 |
| E. 기존 테스트 9줄 | **약화 없음** | 뒤집힌 단언 1개는 명세 6-4 요구. T18 추가 줄은 없어도 통과 |
| F. 세션별 역할 파일 | **4/4 통과** | 독립 보유·경로 탈출 차단·폴백·20개 상한·gitignore |
| G. 보고서 8장 | **사실. 더 심각** | `_merge` 가 깊은 병합이라 `roles`·`role_prefixes`·`ssh_allowed_hosts` 까지 상속 |

### **최종 판정: 조건부 채택** (조건은 0장의 4가지 — 전부 문서 작업이며 코드 수정은 요구하지 않는다)

---

## J. 통합 세션에 넘기는 것

이 보고서의 절대 경로:

```
C:\Unity\Workspace\CrimeScene\.claude\worktrees\elated-almeida-20a791\Docs\Reviews\2026-09-16_S3_HarnessCorePortable.md
```

- 이 보고서는 **워크트리에 파일로만 남아 있다.** 브랜치 `claude/elated-almeida-20a791` 에 커밋되지 않았다 — S3 는 G7 로 `git commit` 이 막힌다(C-3 에서 실제로 막혔다)
- 통합 세션이 이 파일을 회수해 검증 대상 브랜치 `claude/zen-gates-1f61aa`(커밋 `277567c`)와 **함께** 푸시·PR 한다
- 통합 전에 0장 조건 4(S2 보고서의 명세 경로 `Docs/Specs/` → `Docs/Harness/`)를 고친다
- 조건 1·2·3 은 브레인이 각각 `Docs/Harness/Harness_Session_Rules.md`, 2단계 명세, 4단계 명세에 반영한다
