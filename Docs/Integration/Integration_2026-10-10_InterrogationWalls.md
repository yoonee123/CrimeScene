# 통합 지시: 심문실 벽 어둡게 — 전용 재질 복사본 (UNITY-247)

- 대상 브랜치: **`feat/unity-247-interrogation-walls`** — 선행 PR 없음. 이 지시서를 받은 통합 세션이 **`origin/main`** 에서 만든다
- 작성: `[브레인]` 세션 `[브레인] 심문실 라운드 이어서`, 2026-10-10
- 사용자 요청(2026-10-10): **"벽 재질 복사해서 어둡게 한번 해봐, 비교해보게"**
- Jira **UNITY-247**. **작업 보드 비대상**(코드 없음) — 전이 명령 없음
- 앞 작업: UNITY-246(`Reviews/2026-10-10_Integration_InterrogationMood.md`) — 조명·후처리로 어둡게 했지만 **흰 벽은 씬 환경광(Skybox)이 주로 밝혀** 조명만으로는 거의 어두워지지 않았다. 사용자는 시안 C 를 기준으로 고르고 얼굴만 밝힌 D2 로 확정했다 — **이번 작업은 그 위에서 벽만 바꾼다**
- 성격: **에디터 값 작업 + 시안 고르기.** 코드 변경 없음. 메인 트리로 `cd` 해서 작업한다. 사용자가 메인 트리에서 에디터를 연다. UnityMCP 가 세션에 안 붙으면 8080/mcp 직접 호출, **인스턴스가 CrimeScene 인지 매번 확인**

## 편집 허용 파일

- 새 폴더 `Assets/Jeong/Materials/InterrogationRoom/` — 벽 재질 복사본(+`.meta`). **고른 시안만 남기고 나머지는 지운다**(에디터로)
- `Assets/Jeong/Prefabs/InterragationRoom.prefab` — **에디터로만**. `Room_OPS` 아래 벽 렌더러의 재질을 복사본으로 바꾸는 오버라이드만
- `Docs/Reviews/2026-10-10_Integration_InterrogationWalls.md` (보고서 — docs PR)

**바꾸지 않는 것**: seo 팩 원본 재질·텍스처(`Assets/Assets/seo/…` — 다른 구역이 같이 쓴다), 씬 환경광·Lighting 설정(`Main_Scene`·`ProjectSettings/`), 조명·볼륨 값(UNITY-246 확정값), `.cs`, `Server/`(한지호 작업 중), 팀원 폴더.

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗(MCP 줄 제외) → `git pull --ff-only origin main` → `git switch -c feat/unity-247-interrogation-walls`
2. 심문실 벽에 쓰인 재질 확인(`Room_OPS` 아래 벽 렌더러 — 보고서 기록상 `Wall_Brick_Green`, 위 흰·아래 녹청이 한 재질인지 둘인지 에디터로 확인. 바닥·천장·문은 대상 아님)
3. 2장 시안 → 3장 사용자 고르기 → 4장 저장·확인 → 5장 git → 6장 보고서

## 2. 시안 (복사본 재질로, 프리팹 저장 전 Play 로 비교)

복사본 이름 `Wall_Brick_Green_Interrogation_<시안>.mat`. Base Map 색(Tint)으로 어둡게 하고, 필요하면 Smoothness 를 낮춘다(축축한 광택 줄이기).

| 시안 | 내용(제안 — 실제 값은 기록) |
|---|---|
| **지금** | UNITY-246 D2 그대로 |
| **W1 조금** | Base 색 약 0.65배(약간 누런 회색 쪽으로), Smoothness 약간 낮춤 |
| **W2 많이** | Base 색 약 0.45배 |
| **W3 칙칙하게** | W2 + 흰 부분이 바랜 회색으로 보이게 색을 누런 회녹 쪽으로 더(예: (0.42, 0.42, 0.38)) |

스크린샷 `Temp/Shots/InterrogationWalls/` — **시점 두 개**(들어설 때 전경, 앉은 시점 용의자 얼굴과 뒷벽) × 지금·W1·W2·W3 을 **이름표를 붙여 한 장으로** 묶어 보인다.

## 3. 사용자 고르기 — "이것만 봐 주세요"

1. **어느 시안인가**(지금 / W1 / W2 / W3, 섞어도 된다)
2. **앉은 시점에서 용의자가 벽에 묻히지 않는가**(얼굴·윤곽이 배경과 구분되는지)

조정 요청은 그 자리에서 값으로 보이고 고른 값만 적는다. "지금"을 고르면 복사본을 지우고 PR 없이 보고서만 쓴다.

## 4. 저장·확인

- 고른 복사본만 남기고 프리팹 벽 렌더러에 연결, 저장
- Play 확인: ① 들어설 때·앉은 시점(고른 시안과 같음) ② 용의자 윤곽 구분 ③ 같은 팩 벽을 쓰는 다른 구역(현장·사무실 등 — 있으면)이 그대로 ④ 콘솔 에러 0·분홍 재질 0

## 5. git

- 범위: 프리팹, 새 재질+`.meta`. 그 밖의 잡음(`.vscode/`·`ProjectSettings/`·`Packages/*`)은 담지 않는다
- 커밋 `[Design] 심문실 벽 어둡게 — 전용 재질 복사본 (UNITY-247)`, PR `--base main`, 본문 템플릿 형식
- **범위가 `Assets/Jeong/` 뿐이면** 채팅 보고 → 사용자 승인 → `gh pr merge <번호> --merge --delete-branch --admin`. 그 밖이 섞이면 사용자가 직접 머지
- 머지 뒤 `git switch main` → `git pull --ff-only origin main`

**차단을 만났을 때**: 분류기가 "명령이 복잡해 워크트리 안에 머무는지 확인할 수 없다" 며 묶은 명령을 막으면 하나씩 나눠 실행은 된다. 그 밖의 차단은 우회하지 말고 멈춰서 정확한 문구를 보고한다.

## 6. 보고서·정리

`Docs/Reviews/2026-10-10_Integration_InterrogationWalls.md` — 바꾼 렌더러 목록, 시안 값, 사용자 답, 저장 값, 4장 확인, 스크린샷 경로.

`## 문서 영향`: `202_interrogation.md` 4장(심문실 벽은 전용 재질 복사본 — 경로), `201_common.md` 외부 에셋 절(팩 재질을 고칠 때는 복사본을 `Assets/Jeong/` 에 둔다는 사례)이 있으면.

Jira 반영용: **UNITY-247** — 완료 전이는 브레인.

**정리**(지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인, 어긋나면 지우지 않고 보고, 손으로 지우지 않는다. 실패 시 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 결과를 붙여 사용자에게 수동 삭제 요청):

| 대상 | 조건 |
|---|---|
| 워크트리 `.claude/worktrees/gracious-allen-502d40` + 그 브랜치 | UNITY-246 통합 세션(보관됨, 2026-10-10) cwd 였다. **앱이 다시 배정했을 수 있다 — 이 세션의 cwd 이면 지우지 않는다** |
| 원격·로컬 `feat/unity-247-interrogation-walls` | 머지 때 |

**지우지 않는 것**: 이 세션의 cwd, `docs-interrogation-room`(브레인).
