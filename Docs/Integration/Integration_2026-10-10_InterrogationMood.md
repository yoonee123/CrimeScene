# 통합 지시: 심문실 분위기 — 더 어둡고 칙칙하게 (UNITY-246)

- 대상 브랜치: **`feat/unity-246-interrogation-mood`** — 선행 PR 없음. 이 지시서를 받은 통합 세션이 **`origin/main`** 에서 만든다
- 작성: `[브레인]` 세션 `[브레인] 심문실 라운드 이어서`, 2026-10-10
- 사용자 요청(2026-10-10): **"심문실 전체적으로 더 어둡고 칙칙하게"**
- Jira **UNITY-246**. **작업 보드 비대상**(코드 없음, UNITY-238·242 와 같음) — 전이 명령 없음
- 성격: **에디터 값 작업 + 시안 고르기.** 코드(`.cs`) 변경 없음. 메인 트리로 `cd` 해서 작업한다. 사용자가 메인 트리에서 에디터를 연다. UnityMCP 가 세션에 안 붙으면 8080/mcp 직접 호출, **인스턴스가 CrimeScene 인지 매번 확인**
- 지금 값: `Docs/Reviews/2026-10-07_Integration_InterrogationRoomOPS.md` 4장(`Lights_OPS` 6개 — 키 스폿 80, 필 1.5, 복도 4, `Face_Key` 11·`Face_Fill` 2·`Face_Rim` 7, 색은 모두 푸른 기). 구조는 `Docs/202_interrogation.md` 4장
- **지금 후처리는 꺼져 있다**(2026-10-07 확인 — 그때 씬에 덧붙인 조명·효과가 후처리 꺼짐으로 효과가 없었다). "칙칙하게"(채도 빼기)는 조명만으로는 한계가 있다

## 편집 허용 파일

- `Assets/Jeong/Prefabs/InterragationRoom.prefab` — **에디터로만**. `Lights_OPS` 값, 필요하면 루트 아래 `Volume`(Global) 하나 추가
- `Assets/Jeong/Settings/InterrogationMood_Volume.asset`(새 볼륨 프로필, 폴더가 없으면 만든다) — 시안 B·C 를 고를 때만
- `Assets/Main/Main_Scene.unity` — **에디터로만**, 시안 B·C 를 고를 때 **심문실 플레이어 카메라(`Player (Interrogation)/Main Camera`)의 Post Processing 켜기 한 칸만**. 그 밖의 씬 값은 바꾸지 않는다
- `Docs/Reviews/2026-10-10_Integration_InterrogationMood.md` (보고서 — docs PR)

`.cs`·`Server/`·팀원 폴더·seo 팩 원본(재질 포함)·`ProjectSettings/`·`Packages/` 는 바꾸지 않는다. **URP 에셋·렌더러 설정을 바꿔야 후처리가 켜진다면 바꾸지 말고 멈춰서 브레인에 보고한다**(다른 구역 화면에도 영향).

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗(MCP 줄 제외) → `git pull --ff-only origin main` → `git switch -c feat/unity-246-interrogation-mood`
2. 2장 시안 셋 → 3장 사용자 고르기 → 4장 저장·확인 → 5장 git → 6장 보고서·정리

## 2. 시안 셋 (Play 중 런타임 값으로 — 저장하지 않는다)

| 시안 | 내용(제안 — 보고 어울리게 조정해도 된다, 실제 값은 기록) |
|---|---|
| **A 조명만** | `Lights_OPS` 세기 약 0.6배, 색을 푸른 기에서 **회녹·누런 회색 쪽으로 채도 낮게**(예: (0.78, 0.80, 0.74)). `Face_*` 는 앉은 시점에서 얼굴이 알아보일 만큼만 덜 낮춘다 |
| **B 조명 + 후처리** | A + 심문실 루트 아래 Global `Volume`(심문실 루트가 꺼지면 같이 꺼진다): Color Adjustments 채도 약 −35·Post Exposure 약 −0.4, Vignette 약 0.3. 카메라 Post Processing 켬 |
| **C 더 강하게** | B 보다 한 단계: 채도 약 −55, Post Exposure 약 −0.7, Vignette 약 0.4, 필 조명 더 낮춤. 얼굴은 여전히 보여야 한다 |

후처리가 켜지지 않으면(URP 쪽 설정이 막고 있으면) B·C 는 만들지 말고 A 만 보이며 그 사실을 사용자와 브레인에 알린다.

스크린샷 `Temp/Shots/InterrogationMood/` — **시점 두 개**(들어설 때 전경, 앉은 시점 용의자 얼굴) × **지금·A·B·C** 를 **이름표를 붙여 한 장으로** 묶어 사용자에게 보인다.

## 3. 사용자 고르기 — "이것만 봐 주세요"

1. **어느 시안인가**(지금 / A / B / C, 섞어도 된다)
2. **앉은 시점에서 얼굴이 충분히 보이는가**
3. (B·C 를 고르면) 다른 구역으로 갔다 와도 그쪽 화면이 바뀌지 않았는가 — 통합이 먼저 확인하고 보여 준다

조정 요청은 그 자리에서 값으로 보이고 고른 값만 적는다.

## 4. 저장·확인

- 고른 값을 프리팹(필요하면 볼륨 프로필·카메라 한 칸)에 저장
- Play 확인: ① 들어설 때·앉은 시점 스크린샷(고른 시안과 같음) ② 용의자 얼굴 보임 ③ 구역 전환(현장·사무실) 뒤 그쪽 화면 그대로(볼륨이 새지 않음) ④ 심박수 판·채팅 UI 가 후처리로 어두워지지 않았는지(Screen Space Overlay 면 영향 없음 — 확인만) ⑤ 콘솔 에러 0

## 5. git

- 범위: 프리팹, (B·C) 볼륨 프로필+`.meta`, (B·C) `Main_Scene` 카메라 한 칸. 씬 잡음은 hunk 단위로 뺀다. `Packages/*`·`.vscode/`·`ProjectSettings/` 는 담지 않는다
- 커밋 `[Design] 심문실 분위기 — 더 어둡고 칙칙하게 (UNITY-246)`, PR `--base main`, 본문 템플릿 형식
- **`Assets/Jeong/` 만이면** 채팅 보고 → 사용자 승인 → `gh pr merge <번호> --merge --delete-branch --admin`. **`Main_Scene` 이 섞이면 사용자가 에디터에서 확인하고 직접 머지한다**(`merge_deny`)
- 머지 뒤 `git switch main` → `git pull --ff-only origin main`

**차단을 만났을 때**: 분류기가 "명령이 복잡해 워크트리 안에 머무는지 확인할 수 없다" 며 묶은 명령을 막으면 하나씩 나눠 실행은 된다. 그 밖의 차단은 우회하지 말고 멈춰서 정확한 문구를 보고한다. **`Server/` 는 건드리지 않는다**(한지호 작업 중).

## 6. 보고서·정리

`Docs/Reviews/2026-10-10_Integration_InterrogationMood.md` — 시안 셋의 실제 값, 사용자 답, 저장한 값(전 → 후 표), 4장 확인, 스크린샷 경로.

`## 문서 영향`: `202_interrogation.md` 4장 `Lights_OPS` 설명(값 위치를 이 보고서로), (B·C) 볼륨·카메라 후처리 사실, `201_common.md` 통합 씬 구성(심문실 카메라 후처리 켬이면).

Jira 반영용: **UNITY-246** — 완료 전이는 브레인.

**정리**(지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인, 어긋나면 지우지 않고 보고, 손으로 지우지 않는다. 실패 시 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 결과를 붙여 사용자에게 수동 삭제 요청):

| 대상 | 조건 |
|---|---|
| 워크트리 `.claude/worktrees/gracious-allen-502d40` + 로컬 브랜치 `claude/gracious-allen-502d40` | 지난 통합 세션(보관됨, 2026-10-10) |
| 옛 라운드 로컬 `claude/*` 브랜치 30여 개 | **사용자 승인(2026-10-10)**. 워크트리에 걸린 것은 빼고 `git branch -d`(머지 안 됐다고 거부되면 지우지 말고 목록 보고) |
| 원격 `feat/unity-246-interrogation-mood` | 머지 때 삭제 |

**지우지 않는 것**: 이 세션의 cwd, `docs-interrogation-room`(브레인).
