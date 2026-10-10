# 통합 보고: 플레이어 낙하 방어 (UNITY-245)

- 작성: `[통합]` 세션 `[통합] 심박수 UI(244)·낙하 방어(245)`, 2026-10-10
- 입력: `Docs/Integration/Integration_2026-10-10_PlayerFallGuard.md`
- 작업 보드: `INTEGRATION_READY` → `INTEGRATED`

## 1. 머지한 PR

| PR | 내용 | 머지 | 머지한 사람 |
|---|---|---|---|
| #375 | `Assets/Jeong/Scripts/PlayerController.cs`(+34)·S2 보고서(+80). S3 통과 head `5b12045` | `bc53e7a` | 통합 세션(사용자 채팅 승인) |

범위: `git diff --stat origin/main...origin/fix/unity-245-player-fall-guard` = 2파일 +114, 충돌 없음. 머지 전 S2·S3 세션은 브레인이 보관(G-wt 해소 확인). 씬·프리팹 변경 없음 — 세 플레이어(`Player (Field)`·`Player (Interrogation)`·`Player (Office)`) 모두 코드 기본값 `maxFallSpeed` 20·`fallResetDepth` 10.

## 2. 확인 (메인 트리 `5b12045` detach, 에디터 Play, 씬 저장 없음)

메서드 직접 호출·런타임 조작(`CharacterController` 끄고 위치 옮긴 뒤 켬, `cc.Move` 로 걷기 흉내, `Inter_Manager.StartInterrogation`, StandUp 버튼 `onClick.Invoke`, `GameFlowManager.GoField/GoInterrogation`). 실서버 `/use` 호출 없음. 0.5초 간격 기록: 메인 트리 `Temp/Shots/FallGuard/log.txt`.

| # | 확인 | 결과 |
|---|---|---|
| 1 | 서 있는 자리(−41.50, 0.41, −18.50)에서 y −30 으로 | 통과. **0.33초** 뒤 원래 자리로, 경고 1줄 |
| 2 | 걷기 흉내(3m/s, 네 모서리·문간 등 7곳)·벽에 막히기 | 통과. 위치 튐 없음, y 0.41~0.49, 경고 없음 |
| 3 | `StartInterrogation` → 착석 → StandUp | 통과. 착석 연출 중(CC 꺼짐) 되돌림 없음, 기립 뒤 (−47.85, 0.49, −19.95) 접지 |
| 4 | 심문실 → 현장(`GoField`) → 심문실(`GoInterrogation`), 각 구역에서 y −30 | 통과. 현장 (184.00, 0.08, 0.00), 심문실 (−47.85, 0.49, −19.95) — 각 구역 자기 자리로 0.33초 안에. 현장 진입 때 `hasGroundedPosition` false → 다음 접지 프레임에 새로 기억 |
| 5 | 콘솔 | 에러 0. 낙하 경고는 1·1b·4번 시험에서만(그 밖의 경고는 팀원 스크립트의 기존 로그) |
| 6 | 아무 입력 없이 120초 | 위치 고정(−47.85, 0.49, −19.95), 경고 0 — 앞서 본 낙하는 다시 나오지 않음 |

⚠ 값(`maxFallSpeed` 20·`fallResetDepth` 10): 1번에서 1~2초 안에 돌아왔으므로 바꾸지 않았다. 실제 자유낙하(아래 1b)에서는 10m 를 떨어지는 데 약 1.4초.

### S3 참고 사항 — 실제 씬 값

- **① 기억한 위치 아래에 바닥이 없을 때 — 재현됨.** 1b 시험: 바닥이 없는 방 밖(−30, 0.41, −18.5)으로 순간이동하면, 그 직후 한 프레임 동안 이전 `cc.isGrounded`(참) 값이 남아 그 지점이 마지막 접지 위치로 기억됐다. 그 뒤 **약 1.38초마다** 되돌림·경고가 반복됐다(14초 동안 10번, 방 안으로 옮기자 멈춤). 무한 낙하는 아니다. **브레인 판단: 채택, 재작업 없음** — 바닥 없는 곳으로의 순간이동은 게임 흐름에 없다(착석·구역 전환은 바닥 있는 자리). 후속 후보로 기록
- **② approachPoint 가 기억 위치보다 10 이상 낮을 때 — 해당 없음.** `approachPoint` y 0.40, 착석 전 기억 위치 y 0.49 → 차이 0.09

## 3. 정리

| 대상 | 결과 |
|---|---|
| 워크트리 `objective-shtern-e92bed` | 제거. 앱이 이 폴더를 UNITY-245 S2 에 다시 배정했었다(지시서 4장의 "UNITY-243 통합 세션 cwd" 는 작성 시점 기준). 직전 확인: detached `5b12045`, 커밋 안 된 파일 없음, 열린 세션 없음 |
| 워크트리 `peaceful-torvalds-22aa7c`(UNITY-245 S3) | 제거. 직전 확인: detached `8e8f102`, 커밋 안 된 파일 없음, 열린 세션 없음 |
| 로컬 브랜치 `claude/lucid-jepsen-714671`(243)·`claude/peaceful-torvalds-22aa7c`(245 S3)·`claude/blissful-edison-a832b8`(245 S2) | 삭제(`-d`) |
| 로컬·원격 `fix/unity-245-player-fall-guard` | 로컬은 없었음. 원격은 #375 머지 때 삭제 |

남긴 것: 이 세션 cwd `gracious-allen-502d40`, `docs-interrogation-room`(브레인). 로컬 `claude/*` 브랜치 30여 개(옛 라운드의 세션 브랜치, 모두 머지된 docs 커밋을 가리킴)는 이번 정리 범위 밖이라 그대로 두었다 — 지울지는 브레인 판단. 메인 트리는 `main`(`bc53e7a`), `git status` 는 MCP 줄(`Packages/manifest.json`·`packages-lock.json`)뿐.

## 문서 영향

- `Docs/202_interrogation.md` — `PlayerController` 기술에 낙하 안전망 한 줄: 아래쪽 속도 상한 `maxFallSpeed` 20, 마지막 접지 위치보다 `fallResetDepth` 10 아래로 내려가면 그 위치로 되돌림(경고 로그), 조작이 막힌 동안 낙하 속도 초기화, 다시 켜질 때(구역 전환) 기억 지움
- `Docs/201_common.md` 8장 `PlayerController` 행 — 같은 한 줄
- `Docs/Specs/Player_Fall_Guard.md` — 통합 완료(#375 `bc53e7a`). ⚠ 값 20·10 은 통합 확인에서 기대대로 동작(1~2초 안 복귀). 확정 여부는 브레인. 관찰: 바닥 없는 곳으로 순간이동하면 1.4초 주기 되돌림 반복(후속 후보)

Jira 반영용: **UNITY-245** — 완료 전이는 브레인.
