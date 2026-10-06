# 통합 보고: 현장 상호작용 코드 보강 2건 (UNITY-237)

- 작성: `[통합]` 세션, 2026-10-06
- 지시서: `Docs/Integration/Integration_2026-10-06_InteractionHardening.md`
- 대상: PR **#296** (`feat/interaction-hardening`, head `3a2d79c` = S3 판정 해시)
- **머지: `08fbb8c`** (사용자 채팅 승인 뒤 `gh pr merge 296 --merge --admin`, `--delete-branch` 없이). 원격 `feat/interaction-hardening` 삭제 완료
- 작업 보드: `UNITY-237 INTEGRATION_READY` → `INTEGRATED`

## 1. 범위

`git diff --stat origin/main...origin/feat/interaction-hardening`

```
Assets/Jeong/Scripts/EvidencePickup.cs             |  20 ++-
Assets/Jeong/Scripts/FieldInteractable.cs          |  26 +++-
Docs/Reviews/2026-10-06_S2_InteractionHardening.md | 137 +++++
3 files changed, 181 insertions(+), 2 deletions(-)
```

지시서 1장 2 와 같다. 씬·프리팹·머티리얼·서버 변경 없음.

## 2. 컴파일

머지 **전에** 메인 트리를 PR head(`3a2d79c`, detached)로 바꾸고 에디터 강제 리프레시 → `error CS` 0. 확인 뒤 `main` 으로 되돌려 머지했다.

## 3. Play 확인 (지시서 2장)

Main_Scene Play → `GameFlowManager.GoField()` 로 현장 진입(`Player (Field)`, `FieldPrompt` 존재). 백그라운드 에디터라 `Application.runInBackground = true`.

**임시 시험 가구는 `Field_Mock.prefab` 에 넣지 않고 Play 중 런타임에만 만들었다**(`CreatePrimitive` + `AddComponent`). 프리팹·씬을 저장하지 않으므로 Play 종료와 함께 사라졌다 — **지울 것이 남지 않는다.** 1번 조건은 `CreatePrimitive` 의 막는 `BoxCollider` 가 먼저, 트리거 `BoxCollider` 를 나중에 더해 만들었다(`GetComponents<Collider>()` 순서 `[isTrigger=false, isTrigger=true]` 확인).

| # | 확인 | 결과 |
|---|---|---|
| 1 | 막는 콜라이더 먼저 + 트리거 나중, `FieldInteractable` | **`isTrigger 가 아닙니다` 경고 0개.** 고른 콜라이더 `isTrigger=true`. 트리거를 플레이어 위로 옮기자 `playerInside=true`, 안내 `[E] 조사하기` 표시, 조작 동작(`조작, 드러낸 것 0개`), 다시 치우자 `playerInside=false`(이탈 감지) — **통과** |
| 2 | 막는 콜라이더만 | **`LogWarning` 1줄**(`T2_BlockOnly: 콜라이더가 isTrigger 가 아닙니다…`), `LogError` **0** — **통과** (브레인 판정 1 폴백) |
| 3 | 트리거 하나뿐 | 안내·조작이 전과 같이 동작 — **통과** (회귀 없음) |
| 4 | Batching Static | **확인하지 않음** (아래) |
| 5 | non-static 가구 윤곽선 | 세 가구 모두 윤곽선 1개 생성, 반경 안의 3번 가구에서 켜짐 — **통과** |
| 6 | 콘솔 | 시험 구간 **에러 0**, 경고 1(2번의 의도된 경고) |
| + | `EvidencePickup` 막는 콜라이더 먼저 + 트리거 | 고른 콜라이더 `isTrigger=true`, 경고 0 (지시서 밖 추가 확인) |

- **`E` 키 입력은 넣지 않았다.** 백그라운드 에디터에 키를 넣을 수 없다. `Update` 의 조건(`playerInside=true`, `PlayerController.IsBlocked=false`)이 맞는 것을 확인한 뒤 `Operate()` 를 리플렉션으로 불렀다. `GetKeyDown(E)` 줄은 diff 밖이다
- Play 뒤 `git status` 에 `Assets/Sleepyeon/Prefab/` 변경 없음

### 4번을 확인하지 않은 이유와 볼 때

에디터 Play 는 로드 때 꺼진 `Field` 루트의 Batching Static 을 배칭하지 않아 `isPartOfStaticBatch` 가 `Awake` 에서 `false` 로 읽힌다. 조치 전후가 똑같이 보이므로 Play 로는 판정할 수 없다(지시서 2장). **UNITY-235(현장 틀) 뒤 빌드(Player)에서 한 번 본다.** 그때까지 미확인으로 둔다. 4번 뒷부분("상호작용 정상")은 1·3번으로 확인된다.

## 4. 정리

- 보관 요청: 하지 않음(S2·S3 는 브레인 서브에이전트, 지시서 4장)
- **사용자 수동 삭제 요청 — 워크트리** (지우지 않았다)
  - 이번 라운드: `.claude/worktrees/agent-a507098351a249c4a` (S2, 로컬 `feat/interaction-hardening` — 머지됨), `.claude/worktrees/agent-ae966f7e093c53123` (S3, `docs/s3-interaction-hardening`)
  - 앞 라운드 이월: `.claude/worktrees/docs-forensics`, `.claude/worktrees/agent-af54c8e24ef9bd071`, `.claude/worktrees/docs-int-field`
  - `.claude/worktrees/docs-field` 는 브레인 사용 중이라 남김
- **사용자 수동 삭제 요청 — 원격 브랜치**: 머지된 `docs/*` 일괄 삭제(`git push origin --delete …`)가 auto 분류기 `[Git Destructive]` 로 거부됐다. 우회하지 않았다. 대상(전부 `origin/main` 에 머지됨, 브레인이 쓰는 `docs/handoff-field-round` 는 제외):
  `docs/dedupe-and-int` `docs/field-dims-confirmed` `docs/field-first-room` `docs/field-interaction-done` `docs/field-interaction-verdict` `docs/field-layout-fixed` `docs/field-ownership` `docs/field-practice-scenes` `docs/field-step1-decisions` `docs/field-step2-integration` `docs/forensics-db-answer` `docs/forensics-reports-field` `docs/hardening-decisions` `docs/hardening-spec` `docs/helper-dialogue-fix` `docs/jira-format` `docs/s3-interaction-hardening` `docs/teammate-folder-edit`

## 문서 영향

- `Specs/Evidence_Acquisition.md` 4-2: `EvidencePickup` 도 이제 첫 콜라이더가 아니라 **`isTrigger` 인 콜라이더를 골라 쓴다**(없으면 첫 콜라이더로 폴백 + 경고). 반영 여부는 브레인 판단
- 그 밖: 없음
