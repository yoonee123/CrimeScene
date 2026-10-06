# 통합 지시: 현장 상호작용 코드 보강 2건 (UNITY-237)

- 대상 브랜치: **`feat/interaction-hardening`** (PR **#296**, head **`3a2d79c`** — S3 판정 해시)
- 작성: `[브레인] CrimeScene` 세션, 2026-10-06
- 명세: `Docs/Specs/Field_Interaction_Hardening.md`. 보고서: `Reviews/2026-10-06_S2_InteractionHardening.md`, `Reviews/2026-10-06_S3_InteractionHardening.md`(**5장 Play 목록**)
- Jira **UNITY-237**. 작업 보드: 착수 `set UNITY-237 INTEGRATION_READY --role integration`, 머지 뒤 `set UNITY-237 INTEGRATED --role integration`
- 성격: **코드 PR 하나 머지하면 끝난다.** 씬·프리팹·머티리얼 작업 **없음**, 서버 변경·배포 없음
- 착수 조건: 보드 `UNITY-237 VERIFIED` **그리고** 0장 채택

## 0. 브레인 채택

- [x] **채택 (2026-10-06).** S3 판정 **통과** — **차단 0 / 높음 0 / 낮음 0 / 정보 5.** 명세와 어긋난 곳 없음
- 컴파일 증거가 확실하다: `Library` 가 빈 워크트리에서 전체 컴파일(약 23분), `error CS` 0 · `warning CS` 0 · `Shader error` 0. Bee 로그의 `Csc` 줄에 **`[CacheHit]` 꼬리표가 없어** 캐시 재사용이 아님까지 확인했다(같은 로그의 패키지 어셈블리에는 붙어 있다)
- 브레인 판정 2건이 판정대로 구현됐다 — 트리거 없을 때 첫 콜라이더 폴백, `isPartOfStaticBatch` 한계 기록

## 0-1. 이 통합이 유난히 가벼운 이유

**인스펙터 필드가 0개 추가됐다.** 그래서 씬에서 다시 연결할 것도, 머티리얼을 만들 것도 없다. 변경은 `Assets/Jeong/Scripts/` 2개 파일의 작은 수정뿐이다(3 files, +181/−2 — 보고서 포함).

diff 헝크가 **파일당 2개뿐**이다(`Awake` 의 대입 한 줄 + 새 메서드 하나). `OnTriggerEnter/Exit`·`IsPlayerInsideTrigger`·`IsBlocked`·`EvidenceState.Acquire`·`FieldPrompt` 는 전부 diff 밖이라 회귀 위험이 낮다.

## 편집 허용 파일

- `Docs/Reviews/2026-10-06_Integration_InteractionHardening.md` (보고서 — docs PR)

**그 밖에는 아무것도 바꾸지 않는다.** 코드·씬·프리팹·머티리얼·서버 전부 그대로다.

---

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗 확인 → `git pull --ff-only origin main` → 보드 `INTEGRATION_READY`
2. 범위 확인: `git diff --stat origin/main...origin/feat/interaction-hardening` 가 `Assets/Jeong/Scripts/` 2개 + `Docs/Reviews/` 1개인지. `gh pr view 296 --json headRefOid` 가 `3a2d79c` 인지
3. **사용자 "머지" 승인 뒤** `gh pr merge 296 --merge --admin`(`--delete-branch` 금지 — 워크트리가 브랜치를 잡고 있다) → `git pull --ff-only` → 원격 `feat/interaction-hardening` 삭제
4. 2장 Play 확인
5. 보고서·정리(3·4장)

**씬 PR 이 없다.** 머지 뒤 바로 Play 로 간다.

## 2. Play 확인 (S3 보고서 5장)

임시 시험 가구가 필요하다. UNITY-236 통합에서 만들었다 지웠으므로 **다시 만든다**(`Field_Mock.prefab` 안, 끝나면 지운다).

| # | 확인 | 기대 |
|---|---|---|
| 1 | **막는 콜라이더를 먼저 붙이고** 트리거를 나중에 더한 Cube — `FieldInteractable` 부착 | **`isTrigger 가 아닙니다` 경고가 0개.** 안내가 뜨고 `E` 가 먹는다. **이게 이번 통합의 핵심 확인이다** (N-1 해소) |
| 2 | 막는 콜라이더만 붙인 Cube(트리거 없음) | `LogWarning` 이 **한 줄**. `LogError`("콜라이더가 없습니다")가 **아니어야 한다** — 브레인 판정 1 의 확인점 |
| 3 | 트리거 하나뿐인 평범한 Cube | 전과 똑같이 동작(회귀 없음) |
| 5 | non-static 가구 | 윤곽선이 전과 같이 나온다 |
| 6 | 콘솔 | 에러 0 |

**4번(`Batching Static`)은 확인하지 않는다.** 에디터 Play 로 재현되지 않는다 — `Field` 루트가 로드 때 꺼져 있어 `isPartOfStaticBatch` 가 `Awake` 에서 `false` 로 읽히고 **조치 전후가 똑같이 보인다.** Play 에서 윤곽선이 그대로 나오는 것은 **결함이 아니다.**

- 보려면 빌드(Player)나 `StaticBatchingUtility.Combine` 을 직접 부르는 임시 코드가 필요하다. **지금 하지 않는다** — 팀원 계약이 1차 방어이고 이 코드는 안전망이다
- **UNITY-235(현장 틀) 뒤에 빌드로 한 번** 보는 것이 가장 값싸다. 그때까지 미확인으로 남겨도 된다. 보고서에 그렇게 적는다
- 4번 뒷부분("상호작용 정상")은 `highlight` 를 끈 가구로 2·3번과 같은 자리에서 확인된다

## 3. 보고서

`Docs/Reviews/2026-10-06_Integration_InteractionHardening.md`

- 머지 해시(PR #296), 2장 표 결과(1·2·3·5·6), 콘솔 에러·경고 수
- **1번과 2번의 경고 개수를 숫자로 적는다** — 이 통합의 요점이다
- 4번을 왜 확인하지 않았는지와 **언제 볼지**(UNITY-235 뒤 빌드)
- 임시 시험 가구를 지웠는지
- `## 문서 영향`: 없으면 "없음". 있을 만한 것은 `Specs/Evidence_Acquisition.md` 4-2(`EvidencePickup` 도 트리거를 골라 쓴다) 한 줄뿐이다 — 브레인이 판단한다

## 4. 정리

- **보관 요청은 하지 않아도 된다.** 이 라운드의 S2·S3 는 별도 세션이 아니라 브레인 세션의 서브에이전트였고 이미 종료됐다(UNITY-236 때와 같다). 다만 `--delete-branch` 는 쓰지 않는다 — 워크트리가 로컬 브랜치를 잡고 있다
- 워크트리 둘이 이 라운드에 걸려 있다. **지우지 말고 경로를 모아 사용자에게 넘긴다**
  - `.claude/worktrees/agent-a507098351a249c4a` (S2)
  - `.claude/worktrees/agent-ae966f7e093c53123` (S3, `docs/s3-interaction-hardening`)
- 앞 라운드에서 넘어온 것도 같이 적어 준다: `.claude/worktrees/docs-forensics`, `.claude/worktrees/agent-af54c8e24ef9bd071`, `.claude/worktrees/docs-int-field`
- `.claude/worktrees/docs-field` 는 **브레인이 쓰는 중이니 남긴다**
- 원격 브랜치: `feat/interaction-hardening`(1장 3), 머지된 `docs/*`
- 브레인에 결과 전송

## 5. 이번 통합에서 하지 않는 것

- 씬·프리팹·머티리얼 작업 (할 것이 없다)
- `Batching Static` 실측 (2장)
- `Inter_Trigger.cs` 의 같은 패턴 — 후속 티켓을 만들지 않기로 판정했다(`Field_Interaction.md` 9-1)
- UNITY-235(현장 틀)·UNITY-230(국과수 자동 감정) — 별건
