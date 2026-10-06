# 통합 지시: 숨겨진 증거 상호작용과 윤곽선 (UNITY-236)

- 대상 브랜치: **`feat/field-interaction`** (PR **#284**, head **`0bf9bec`** — S3 판정 해시)
- 작성: `[브레인] CrimeScene` 세션, 2026-10-06
- 명세: `Docs/Specs/Field_Interaction.md` (**먼저 전부 읽는다**). 보고서: `Reviews/2026-10-06_S2_FieldInteraction.md`, `Reviews/2026-10-06_S3_FieldInteraction.md`(**5장 Play 목록이 이 통합의 작업 지시다**)
- Jira **UNITY-236**. 작업 보드: 착수 `set UNITY-236 INTEGRATION_READY --role integration`, 머지 뒤 `set UNITY-236 INTEGRATED --role integration`
- 성격: **에디터 통합.** 서버 변경·배포 없음. 메인 트리에서 에디터를 연결한 채 진행한다
- 착수 조건: 보드 `UNITY-236 VERIFIED` **그리고** 0장 채택
- **사용자가 메인 트리에서 에디터를 직접 연다.** 2026-10-06 현재 UnityMCP 가 `ECONNREFUSED` 다. 붙지 않으면 사용자에게 Start Session 을 요청한다

## 0. 브레인 채택

- [x] **채택 (2026-10-06).** S3 판정 **통과** — 차단 0 / 높음 1 / 낮음 6 / 정보 7. `Library` 가 빈 워크트리에서 **실제 전체 컴파일**을 돌려 `error CS` 0 · `warning CS` 0 · `Shader error` 0 을 확인했고, Bee 로그의 `Csc` 실행과 생성된 어셈블리 안의 심볼까지 대조했다
- 높음 1건(정적 배칭)과 낮음 1건(`FieldPrompt` 겹침)은 **판정해 명세에 반영했다** — 아래 0-1

## 0-1. 브레인 판정 4건 (S3 보고서 7장에 대한 회신)

| # | S3 질문 | 판정 |
|---|---|---|
| ① | 높음-1(정적 배칭 윤곽선) 조치안 | **(c) 둘 다.** 단 **코드 한 줄은 후속 UNITY-237 로 뺀다** — S3 검증 뒤 나온 발견이라 이 PR 에 끼우지 않고, `Field_Mock` 이 전부 non-static 이라 오늘 터지지 않는다. **팀원 계약이 1차 방어**이고 명세 5-2·7장에 넣었다. 핵심은 Unity static 플래그가 체크박스가 따로라는 점 — **`Batching Static` 만 끄고 `Lightmap Static` 은 켜 둘 수 있다** |
| ② | 낮음-1(`FieldPrompt` A→B→B이탈) | **그대로 둔다.** 기능 손실이 없고 한 걸음 나갔다 들어오면 복구된다. **명세 4장의 "그 문제가 사라진다" 단언이 틀렸으므로 정정했다** — 남는 순서를 명시하고 판정을 적었다. 통합이 Play 에서 얼마나 거슬리는지만 본다(3장 C) |
| ③ | 문서 영향에 `Evidence_Acquisition.md` 4-2 추가 | **받아들인다.** 4장 `## 문서 영향` 에 4-2·4-3 둘 다 적는다 |
| ④ | 정보-5(개인 테스트 씬에는 안내가 안 뜬다)를 팀원 계약에 | **넣는다.** `Field_Interaction.md` 7장과 `Field_Structure.md` 5장 양쪽에 넣었다 — "고장이 아니다" 를 미리 알려 문의를 줄인다 |

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — **에디터로만** (2장)
- `Assets/Jeong/Materials/FieldOutline.mat` — **신규 생성**
- `Assets/Jeong/Resources/` — 위 머티리얼을 두는 자리 (없으면 폴더 생성)
- `Assets/Jeong/Prefabs/Field_Mock.prefab` — **에디터로만**, 3장의 임시 시험 가구용
- `Docs/Reviews/2026-10-06_Integration_FieldInteraction.md` (보고서 — 별도 docs PR)

`.cs`·셰이더·`Server/`·팀원 폴더는 바꾸지 않는다. **UNITY-237 의 한 줄을 여기서 미리 넣지 않는다.**

---

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗 확인 → `git pull --ff-only origin main` → 보드 `INTEGRATION_READY`
2. 범위 확인: `git diff --stat origin/main...origin/feat/field-interaction` 가 `Assets/Jeong/`·`Docs/Reviews/` 뿐인지(10 files / 982 insertions). `gh pr view 284 --json headRefOid` 가 `0bf9bec` 인지
3. **사용자 "머지" 승인 뒤** `gh pr merge 284 --merge --admin`(`--delete-branch` 금지 — 워크트리가 브랜치를 잡고 있다) → `git pull --ff-only` → 통합 브랜치 `feat/unity-236-scene` 을 `main` 에서 만든 뒤 원격 `feat/field-interaction` 삭제
4. 2장 씬 작업 → 3장 Play → 씬 커밋 → PR(**`Assets/Main` 포함이라 사용자가 직접 머지**)
5. 보고서·정리(4·5장)

## 2. 씬·에셋 작업 (세 건)

### 2-1. `FieldPrompt` 부착 — `[E]` 중복을 반드시 지운다

`Field/FieldUI` 에 `FieldPrompt` 를 붙이고 연결한다.

| 필드 | 연결 |
|---|---|
| `root` | `Field/FieldUI/EvidencePrompt` (지금 "[E] 조사하기" 를 띄우는 그 오브젝트) |
| `label` | 그 안의 `TMP_Text` |
| `keyHint` | 기본값 `"[E] "` 그대로 |

**`label` 의 고정 문구에서 `[E] ` 를 지운다.** 지금 텍스트가 `"[E] 조사하기"` 로 박혀 있는데 `FieldPrompt` 가 `keyHint + text` 를 쓰므로 그대로 두면 **"[E] [E] 조사하기"** 가 된다. 문구를 빈 문자열로 두면 된다 — 런타임에 채운다.

### 2-2. `FieldOutline.mat` 생성

- `Assets/Jeong/Materials/FieldOutline.mat`, 셰이더 **`CrimeScene/FieldOutline`**, 값은 기본값 유지(색 `#FFD24A`·두께 0.02 는 ⚠5 제안값)
- **`Assets/Jeong/Resources/` 에 `FieldOutline` 이라는 이름으로 둔다.** 코드가 `Resources.Load` 폴백을 갖고 있어, 그러면 가구마다 인스펙터에 꽂지 않아도 된다(S2 보고서 4-2)
- 안 만들어도 에러 없이 윤곽선만 없다 — 그 상태를 먼저 보면 **명세 테스트 #18 이 공짜로 확인된다**

### 2-3. 임시 시험 가구 하나 (Play 를 하려면 필요하다)

**가구가 아직 없어서 `FieldInteractable` 을 그냥은 시험할 수 없다.** `Field_Mock.prefab` 안에 임시로 하나 만든다.

- Cube 하나 → `FieldInteractable` 부착, `promptText` `"서랍 열기"`, `motion` `Move`, `targetLocalPosition` 로컬 z 로 0.4, `duration` 0.35
- 그 Cube 아래에 기존 증거 큐브 **하나**를 자식으로 옮기고 **인스펙터에서 끈다**. `revealTargets` 에 그 증거를 넣는다
- 윤곽선 확인용으로 **Batching Static 을 켠 Cube 를 하나 더** 만들어 둔다(0-1 ① 의 높음-1 을 실측하는 자리)
- **이 임시 오브젝트는 Play 확인이 끝나면 지운다.** 씬 PR 에 남기지 않는다 — 남기려면 보고서에 이유를 적는다

## 3. Play 확인 — S3 보고서 5장 순서대로

**S3 가 명세 8장 18개를 우선순위로 묶어 두었다. 그 순서를 따른다.** 아래는 요약이고 정본은 보고서 5장이다.

| 묶음 | 항목 | 핵심 |
|---|---|---|
| **A — 가장 먼저** | #16, #1, #3, #12 | 윤곽선이 **테두리만** 보이나(통째로 단색이면 셰이더 실패) / 숨긴 증거가 **안 켜지나** / 서랍을 열면 켜지나 / `promptUI` 폴백 + 에러 0 |
| **B — 명세 핵심** | #2·4·5·6·7·8·11 | 안내 문구, 획득, `openOnce`, `Rotate`, `None`, `IsBlocked`, 다시 하기 |
| **C — 겹침·재진입** | #9(두 순서로 나눠), #10 | **#9-ⓑ 가 낮음-1 재현 자리다**(A진입→B진입→B만 이탈). 얼마나 거슬리는지 적는다 / 반쯤 열린 가구가 남지 않나 |
| **D — 윤곽선** | #13·14·15·17·18 | 두 단계(멀리 꺼짐 → 방에 들어서면 켜짐 → 다가가면 안내), 조작한 가구는 안 켜짐, `DontSave`(저장 후 `git status` 에 윤곽선 자식이 없어야 한다), 머티리얼 미연결 |

**여기에 S3 가 코드에서 찾아 더한 6개를 반드시 포함한다** (보고서 5장 끝): 정적 배칭 실측, 구역 진입 시 트리거 안에서 스폰(낮음-2), 서브메시, `openOnce=false` 증거 윤곽선, `"[E] [E]"` 중복, 윤곽선 자식 레이어.

**#16 과 정적 배칭 실측이 이번 통합에서 가장 값지다** — 둘 다 코드로는 확인할 수 없고 화면으로만 알 수 있다.

## 4. 보고서

`Docs/Reviews/2026-10-06_Integration_FieldInteraction.md`

- 머지 해시(PR #284, 씬 PR 번호·사용자 머지 해시), `FieldPrompt` 를 붙인 경로와 `label` 문구를 어떻게 고쳤는지, `FieldOutline.mat` 을 둔 경로
- 3장 표 전체 결과(18개 + S3 추가 6개), 콘솔 에러·경고 수
- **정적 배칭 실측 결과** — 윤곽선이 실제로 깨지는지. 깨지면 UNITY-237 의 근거가 되고, 안 깨지면 그것도 기록한다
- **낮음-1 이 Play 에서 얼마나 거슬렸는지** — 판정을 바꿀 근거가 되면 적는다
- 임시 시험 가구를 지웠는지
- `## 문서 영향`: `202_interrogation.md` 스크립트 표(신규 2개 + 셰이더), `201_common.md` 3장(`FieldUI` 에 `FieldPrompt`), **`Specs/Evidence_Acquisition.md` 4-2·4-3**(`SyncPickups` 규칙이 바뀌었다 — 처음부터 꺼져 있던 증거는 켜지 않는다), `Specs/Field_Structure.md` 9장(폴백 해결됨), `SUMMARY.md` 한 줄

## 5. 정리

- **워크트리 3개가 이 라운드에 걸려 있다.** 세션 보관이 먼저다(브레인에 요청)
  - `.claude/worktrees/docs-forensics` — `feat/field-interaction` 을 잡고 있다(S2 작업 자리). `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 이 수정 상태로 남아 있다. **이 둘은 Unity 배치모드가 건드린 것이고 커밋하지 않는다** — 되돌릴지는 사용자에게 묻는다
  - `.claude/worktrees/agent-af54c8e24ef9bd071` — `docs/s3-field-interaction` 을 잡고 있다(머지 완료). 같은 두 파일이 남아 있을 수 있다
  - `.claude/worktrees/docs-field` — **브레인이 쓰는 중이니 남긴다**
- 원격 브랜치: `feat/field-interaction`(1장 3), `docs/s3-field-interaction`, `docs/field-difficulty-spec` 계열 머지분. **`--delete-branch` 는 쓰지 않는다**
- 통합 브랜치는 사용자 머지 뒤 `main` 복귀·`pull --ff-only`·로컬 삭제
- 브레인에 결과 전송

## 6. 이번 통합에서 하지 않는 것

- **UNITY-237**(정적 배칭 한 줄) — 코드라서 S2 몫이다. 여기서 미리 넣지 않는다
- 가구 실제 배치, 방 틀 구현 (UNITY-235, 사용자)
- 현장 제한 시간 (UNITY-97)
- `Field_Mock` 의 증거 23개를 5개로 줄이는 작업 — UNITY-235 에서 한다(`Field_Structure.md` 7장)
- UNITY-230(국과수 자동 감정)·UNITY-231(한지호 DB) — 별건
