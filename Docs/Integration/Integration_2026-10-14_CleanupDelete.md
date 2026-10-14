# 통합 지시: 프로젝트 정리 — 안 쓰는 정서윤 파일 둘 지우기 + 조사 도구 머지(256)

- 대상 브랜치:
  - **`feat/unity-256-project-audit`** PR **#455** (검증 head `05c2fb1ef4cbe8914c2d4bdcc752389857137a6a`) — `Assets/Jeong/Editor/ProjectAudit.cs`(+.meta) + S2 보고서(Claude 머지 — 사용자 채팅 승인)
  - → 지우기는 **`chore/cleanup-unused`**(이 세션이 `origin/main` 에서 만든다)
- 작성: `[브레인] 발표 마감 (10-14 인계)`, 2026-10-14
- 명세 `Specs/Project_Audit.md`, S2 보고서 `Reviews/2026-10-14_S2_ProjectAudit.md`(PR 브랜치), **S3 보고서 `Reviews/2026-10-14_S3_ProjectAudit.md` 4장 표가 기준**(도구의 '보류' 는 7일 기준이라 다시 돌리면 판정이 바뀐다 — S3 F2)
- Jira **UNITY-256**. 작업 보드: 착수 때 `INTEGRATION_READY`, 지우기 PR 머지 뒤 `INTEGRATED`
- 성격: 코드 PR 머지 + 에디터로 에셋 삭제 + 컴파일·Play 확인. 메인 트리에서, UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인
- **착수 조건**: ① 256 VERIFIED ② 원격 head 가 위 해시 ③ 메인 트리가 비어 있다 — **대화창·로그인 통합이 끝난 뒤, 관통 QA 전**(2026-10-14 결정). 브레인이 알린다

## 0. 사용자 결정 (2026-10-14)

정리 후보 가운데 **정서윤 후보 둘만** 지운다. 나머지(채연주 스크립트 4·씬 2, 김서연·한지호 씬, 메인 씬 `Helper_UI`·`BpmPanel_Old`, `Assets/example.unity`, 중복 아이콘 한 벌, `leave_Button` 5)는 **그대로 둔다.**

| 지울 것 | 근거(S3 4장) |
|---|---|
| `Assets/Jeong/Scripts/ZoneTriggerVolume.cs` (+ `.meta`) | guid 가 에셋 어디에도 없음, 타입 이름은 자기 파일뿐, 정적 진입점 0 |
| `Assets/Jeong/Seoyoon_Scene.unity` (+ `.meta`) | 빌드 목록 아님, `LoadScene` 문자열 0, 씬 guid 참조 0, 마지막 커밋 2026-08-01 |

## 편집 허용 파일

- 위 두 에셋의 **삭제** — 에디터(`AssetDatabase.DeleteAsset`)로. `.meta` 를 텍스트로 지우거나 손으로 `rm` 하지 않는다(에디터가 함께 지운다)
- `Docs/Reviews/2026-10-14_Integration_CleanupDelete.md` (보고서 — docs PR)

다른 파일은 바꾸지 않는다. 문서 7곳 갱신은 브레인 몫(보고서 문서 영향으로).

## 1. 순서

1. `[통합]` 선언 → 착수 조건 셋 → `task_guard.py set UNITY-256 INTEGRATION_READY --role integration`
2. 메인 트리 `main`·깨끗(MCP 줄 제외) → `git pull --ff-only origin main`
3. 범위 확인: `git diff --stat origin/main...origin/feat/unity-256-project-audit` 가 도구(+.meta)·S2 보고서뿐인지
4. **보관 확인 — 머지 전에**: 256 S2·S3 세션 보관을 브레인에 요청 → 회신 받고 진행. `git worktree list` 로 `feat/unity-256-project-audit` 를 잡은 워크트리가 없는지
5. 채팅에 검증 결과 보고 → **사용자 채팅 승인 뒤** `gh pr merge 455 --merge --delete-branch --admin` → `git pull --ff-only origin main`
6. `git switch -c chore/cleanup-unused` → 에디터 컴파일 에러 0 → 2장 → 3장 → 4장

## 2. 지우기

- 지우기 직전에 한 번 더: 두 guid 를 `git grep` 으로 `Assets/` 전체(.unity·.prefab·.asset)에서 찾아 0 인지, `ProjectSettings/EditorBuildSettings.asset` 에 `Seoyoon_Scene` 이 없는지(읽기만)
- `AssetDatabase.DeleteAsset("Assets/Jeong/Scripts/ZoneTriggerVolume.cs")`, `AssetDatabase.DeleteAsset("Assets/Jeong/Seoyoon_Scene.unity")` → 에디터 컴파일 에러 0
- `git status` 가 두 파일 + 두 `.meta` 삭제뿐인지(다른 것이 바뀌었으면 그것은 담지 않는다)

## 3. 확인 (2층)

| # | 확인 | 기대 |
|---|---|---|
| 1 | 컴파일 | 에러 0, 경고에 `ZoneTriggerVolume` 관련 없음 |
| 2 | `Main_Scene` 열기 | Missing Script 0(전체 계층 검사) |
| 3 | Play — 오프닝 → 현장 → 심문실 한 번 | 구역 전환 정상, 콘솔 에러 0 |
| 4 | 조사 도구 메뉴 | `ProjectAudit` 메뉴가 뜨고 결과 파일이 `Temp/` 에 생긴다(돌리기만, 결과로 아무것도 하지 않는다) |

3층 없음(화면 변화 없음).

## 4. git

- 범위: 두 파일 + `.meta` 삭제뿐. `Packages/*`·`.vscode/`·`ProjectSettings/` 는 담지 않는다
- 커밋 `[Chore] 안 쓰는 ZoneTriggerVolume·Seoyoon_Scene 삭제`, PR `--base main`. **PR 제목·브랜치에 작업 id 를 넣지 않는다**
- `Assets/Jeong/` 만이므로 채팅 보고 → **사용자 승인** → `gh pr merge <번호> --merge --delete-branch --admin`
- 머지 뒤 `git switch main` → `git pull --ff-only origin main` → `task_guard.py set UNITY-256 INTEGRATED --role integration`

**차단**: 우회하지 말고 멈춰서 정확한 문구를 보고한다.

## 5. 보고서

`Docs/Reviews/2026-10-14_Integration_CleanupDelete.md` — 머지한 PR 번호·해시, 지운 파일, 3장 표.

`## 문서 영향`(S3 4장 표 그대로): `ZoneTriggerVolume` — `201_common.md:64`, `202_interrogation.md:28`, `205_audio_sequence.md:42`, `SUMMARY.md:63`, `Specs/Field_Flow_Timer.md:80`, `Specs/Field_Interaction.md:226`, `Specs/Game_Flow_Manager.md:57·108·111·144·177` / `Seoyoon_Scene` — `201_common.md:24`, `Specs/Interrogation_Client_v2.md:117`. 줄 번호는 조금 어긋날 수 있다. `Planning/남은작업_2026-10-27.md` A-6c.

Jira 반영용: **UNITY-256** — 완료 전이는 브레인.

## 6. 정리 (지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다 — 실패하면 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 목록을 붙여 사용자에게 수동 삭제 요청)

| 대상 | 조건 |
|---|---|
| 256 S2·S3 의 워크트리(보관 때 앱이 정리 — 남았으면 그때 이름 확인), 로컬 브랜치 `feat/unity-256-project-audit`·`docs/s3-project-audit` | 세션 보관 뒤 |
| 원격 `chore/cleanup-unused` | 머지 때 삭제 |

**지우지 않는 것**: 이 세션의 cwd, `brain-presentation-1014`(브레인), 아직 열린 다른 세션의 cwd.
