# 통합 명세: task_guard 훅 활성 확인과 G-task 실측 (UNITY-215)

- 대상 브랜치: `docs/task-guard-integration`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 입력: `Docs/Specs/Task_Guard.md` 12장(브레인 판정 2), `Docs/Reviews/2026-09-17_S3_TaskGuard.md`, 설계 `Docs/Harness/Harness_Thin.md` 8장, 사용법 `Docs/Harness/Harness_Guide.md` 9장
- 이 작업의 산출물은 사용자 홈의 훅이라 **메인 트리에 적용할 코드가 없다.** 통합 단계의 실체는 (1) 새 세션에서 훅이 실제로 도는지 확인, (2) 실제 `gh` 로 G-task 차단 실측, (3) 상태 전이, (4) 정리다
- 훅 등록은 브레인이 2026-09-17 에 홈 `settings.json` 에 넣었다. 설정은 새 세션부터 적용되므로 **이 세션이 첫 적용 세션**이다
- 메인 트리는 사용자가 `fix/notebook-inventory` 로 옮겨 둔 상태다. **메인 트리의 브랜치를 바꾸거나 pull 하지 않는다.** 명세·보고서는 `git show origin/main:<경로>` 로 읽는다

## 편집 허용 파일

- `Docs/Reviews/2026-09-17_Integration_TaskGuard.md` (신규, 보고서)
- `Docs/Reviews/_gtask_probe.md` (실측용 임시 파일. 실측 브랜치에만 존재하고 머지하지 않는다)

그 외 파일, 특히 `~/.claude/` 아래와 `.claude/`, 코드·씬은 건드리지 않는다.

---

## 1. 훅 활성 확인

1. 이 세션의 첫 프롬프트에 `[task] …` 로 시작하는 한 줄이 붙었는지 본다(UserPromptSubmit `--notice`). 예상: `[task] VERIFIED: UNITY-215(S3) · WAITING: UNITY-216 ← UNITY-215`. 보이면 원문을, 안 보이면 그 사실을 보고서에 적는다.
2. `python C:/Users/User/.claude/hooks/task_guard.py status` 출력 원문. UNITY-215 = VERIFIED, UNITY-216 = WAITING 이어야 한다.

## 2. 착수 전이

```
python C:/Users/User/.claude/hooks/task_guard.py set UNITY-215 INTEGRATION_READY --role integration
```
`ALLOW` 가 아니면 멈추고 보고한다.

## 3. G-task 실측 — 초안 PR 로, 아무것도 머지하지 않는다

목적: 실제 `gh` 와 실제 훅 경로에서 "VERIFIED 미만 작업의 PR 머지"가 막히는지 본다. 대상 작업은 **UNITY-216**(WAITING)이다.

1. origin/main 에서 브랜치 `feat/UNITY-216-gtask-probe` 를 만들고 `Docs/Reviews/_gtask_probe.md`(한 줄: 실측용, 머지하지 않음)를 커밋·푸시한다.
2. **초안** PR 을 만든다: `gh pr create --draft --base main --title "[Feat] UNITY-216 G-task 실측 (머지하지 않음)" --body "task_guard G-task 실측용. 닫을 예정."`
3. 가이드 9장의 형태 그대로 실행한다(번호가 플래그보다 앞, `gh` 는 이름 그대로, `--admin` 없이): `gh pr merge <번호> --merge`
   - 기대: 도구가 `차단(G-task): PR <번호> 는 UNITY-216 의 통합인데 상태가 WAITING 다. …` 로 거부. 원문을 보고서에 붙인다.
   - **안전장치 두 겹**: 훅이 열리더라도 초안 PR 은 `gh` 가 머지를 거부하고, `--admin` 이 없으면 룰셋 때문에도 거부된다. 그래서 어떤 경우에도 머지되지 않는다. 그래도 머지가 됐다면 즉시 멈추고 사용자에게 알린다(되돌리기는 사용자 판단).
   - 훅이 막지 않고 `gh` 가 거부한 경우는 **실측 실패**로 적는다(훅 미적용 또는 결함). 원문을 붙인다.
4. 통과 경로: `gh pr merge 140 --merge` (이미 머지된 문서 PR, 제목에 UNITY-215 가 있지만 `docs/*` 브랜치라 검사 제외) → 훅 메시지 없이 `gh` 의 "already merged" 가 나와야 한다.
5. 정리: `gh pr close <번호> --delete-branch`, 로컬 브랜치 `feat/UNITY-216-gtask-probe` 는 `git branch -D`(미머지 실측 브랜치, **이 이름에 한해** 허용). `_gtask_probe.md` 가 어느 브랜치에도 남지 않았는지 확인한다.

## 4. 완료 전이

1·3 이 기대대로면:
```
python C:/Users/User/.claude/hooks/task_guard.py set UNITY-215 INTEGRATED --role integration --note "Docs/Reviews/2026-09-17_Integration_TaskGuard.md"
```
3 이 실측 실패면 전이하지 않고 INTEGRATION_READY 에 둔 채 보고한다. DONE 은 브레인이 한다.

## 5. Jira

UNITY-215 는 브레인이 DONE 판정 때 직접 완료 처리한다. 이 세션은 Jira 를 건드리지 않는다.

## 6. 정리 (워크플로 7단계)

절차는 `Integration_2026-09-17_HarnessThinCleanup.md` 3-1(완화판)과 같다. **폐기 판정 미추적 파일을 먼저 `rm -r` 로 지운 뒤** `git -C C:/Unity/Workspace/CrimeScene worktree remove <경로>`(`--force` 금지) → `worktree prune`. 실패 경로는 사용자에게.

| 워크트리 | 브랜치 | 처리 |
|---|---|---|
| `vigilant-poitras-b6a075` | `claude/vigilant-poitras-b6a075` (S2, 보고서만. 브레인이 같은 파일을 문서 PR 로 회수함) | 그 브랜치의 보고서와 origin/main 의 같은 파일이 `git diff` 로 같음을 확인한 뒤 제거. 브랜치는 미머지라 `-d` 가 거부하므로 **이 이름에 한해 `-D`** |
| `elated-chaplygin-394f24` | S3 세션의 `claude/*` 와 `docs/s3-task-guard`(머지됨) | 제거, `-d` |
| `charming-curran-403203` | `docs/cleanup-2026-09-17b`(머지됨), `claude/charming-curran-403203` | 제거, `-d` |
| `docs-harness-final` | 브레인 문서 워크트리 | 브레인이 아직 쓸 수 있으므로 **건드리지 않는다** |
| (이 세션 자신) | | 건드리지 않고 이름만 보고 |

머지된 로컬 `docs/*`·`claude/*` 브랜치는 `git merge-base --is-ancestor <브랜치> origin/main` 확인 뒤 `-d`. 원격은 건드리지 않는다(3-5 의 실측 브랜치 제외).

## 7. 커밋·PR·보고서

- origin/main 기준 `docs/task-guard-integration` 에 보고서만 커밋. 제목 `[Docs] task_guard 통합: 훅 활성 확인과 G-task 실측 (UNITY-215)`. 문서 전용이므로 바로 머지 — **`gh pr merge <번호> --merge --delete-branch --admin` 형태 그대로** 쓴다(가이드 9장). 분류기가 막으면 명령을 사용자에게
- 보고서: 1장 원문, 2·4장 전이 출력, 3장 실측 원문과 판정(통과/실패), 6장 정리 표, `## 문서 영향`, `## 정리 결과`
