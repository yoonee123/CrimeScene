# 통합 명세: 심문 종료·복귀 + 채팅 용의자 전환 (2026-09-09)

- 작성: 브레인 세션 `[브레인] CrimeScene 세션 오케스트레이션`
- 대상 세션: `[브레인] CrimeScene 통합` (메인 작업 트리 `C:\Unity\Workspace\CrimeScene` 에서 진행, 워크트리 아님)
- 규칙: `CLAUDE.md` 4단계 "통합". 아래 확정 사항만 입력으로 쓴다. 원 명세는 `Docs/Specs/Interrogation_Flow.md`.

---

## 1. 확정 사항

| # | 사실 |
|---|---|
| 1 | 채택 구현: **S2-A** 워크트리 `.claude/worktrees/intelligent-vaughan-8a37d1` (Inter_Manager, Inter_Trigger, Inter_UI, SuspectEntrance) + **S2-B** 워크트리 `.claude/worktrees/nostalgic-aryabhata-dc817a` (ChatManager). 둘 다 미커밋 상태, 브랜치 베이스 30d7fa3. |
| 2 | 두 패치는 main(5b02a2e) 에 `git apply` 로 충돌 없이 적용되고, 합친 상태의 Unity 2022.3.62f3 배치모드 컴파일이 error 0, warning 0 으로 통과했다 (2026-09-09 검증). |
| 3 | **S3 검증 세션(워크트리 `happy-morse-6ee506`)의 코드 변경은 채택하지 않는다.** 같은 6개 파일을 다른 설계로 고친 것이라 S2 와 충돌한다. 보고서 `Docs/Reviews/2026-09-08_S3_main_review.md` (a)~(c)절만 참고한다. (d)(e)절의 수정 내역은 무시. |
| 4 | 심문 종료 후 같은 용의자로 재진입하면 이전 말풍선이 그대로 남는다(대화 이어짐). 이 동작을 유지한다. `OnInterrogationEnded` 에서 `ChatManager.ResetConversation()` 을 **호출하지 않는다.** |
| 5 | ESC 로 심문 종료하는 기능(`Inter_Manager.endWithEscapeKey`)은 인스펙터에서 **false** 로 둔다. 채팅 입력창 ESC 와 겹치기 때문. 종료는 닫기 버튼으로만. |
| 6 | S3 보고서의 H1(감정 애니메이션이 임의의 SuspectEntrance 에 적용됨), H2(커서 잠금 충돌)는 이번 통합 범위 밖. 다음 라운드 명세로 넘긴다. |

## 2. 작업 순서

1. 패치 적용 (메인 트리에서):
   ```bash
   git -C .claude/worktrees/intelligent-vaughan-8a37d1 diff -- Assets/Jeong/Scripts | git apply
   git -C .claude/worktrees/nostalgic-aryabhata-dc817a diff -- Assets/Jeong/Scripts | git apply
   git status --short   # Assets/Jeong/Scripts 5개 파일만 M 이어야 함
   ```
2. Unity 에디터에서 CrimeScene 을 열고 MCP 연결 확인 (`mcpforunity://instances` 에 CrimeScene 이 보여야 함, `set_active_instance`). `refresh_unity` → `read_console` 로 컴파일 에러 0 확인.
3. Main_Scene 인스펙터 연결 (`Assets/Main/Main_Scene.unity`):
   - `InterUI` 오브젝트 → `Inter_UI.interrogationManager` ← `InterrogationManager`
   - `InterPanel` 에 닫기 `Button` 추가 → OnClick → `InterUI` 의 `Inter_UI.OnClickClose`
   - `InterrogationManager` → `Inter_Manager.endWithEscapeKey` = false
   - `ChatManager` 의 `content` 아래에 말풍선 외 오브젝트가 없는지 확인 (`ResetConversation` 이 자식을 전부 지움)
   - `ChatManager.serverBaseUrl` 이 `http://15.165.65.99:3000` 인지 확인 (새 직렬화 필드, 기본값 자동)
4. Play Mode 확인 (MCP `manage_editor` + `read_console`):
   - 트리거 E → 착석 → 용의자 선택 → 착석 → 심문 패널 → 닫기 → 용의자 원위치, 플레이어 기립, 커서 잠김, 안내 UI 재표시 → E 로 재진입. "이미 이동 중이거나 도착" 경고가 없어야 함.
   - 용의자 선택 UI 만 열린 상태에서 닫기 경로가 없으므로, 이 경우는 이번 범위에서 미지원(ESC 비활성). 필요하면 선택 UI 에도 닫기 버튼을 두는 것을 다음 라운드로.
   - 용의자 A 에게 2회 질문 → B 선택 → 말풍선 비워짐 → A 재선택 → 4개 복원.
   - 응답 대기 중 전환 시 콘솔에 `[대답 보류]`.
5. 이상 없으면 커밋. 메시지 예: `[Feat] 심문 종료·복귀 흐름 및 채팅 용의자 전환 구현`. 씬 변경(Main_Scene.unity)도 같은 커밋에 포함. 워크트리 3개는 통합 후 `git worktree remove` 로 정리.

## 3. 다음 라운드로 넘길 것 (이번에 하지 않음)

- S3 H1: ChatManager 가 선택된 SuspectEntrance 의 Animator 를 바인딩하도록 API 추가 (SuspectManager 호출부 1줄은 Jiho 몫).
- S3 H2: `isUIActive` 단일 소유 구조(UIFocus 류). Sleepyeon 폴더 수정 동반.
- Suspect.controller 에 `Sitting Idle → Idle` 전이 추가 (기립 폴백 대체).
- Jiho: ItemSlot 선택 상태 리셋 + `PostUseItem` 호출 (`ChatManager.OnEvidenceJudged` 구독). Server: keyItems 를 DB item_id 와 일치시키기(H3), `/api/suspects` ORDER BY(H5).
- CLAUDE.md 6-2 Main_Scene 스크립트 목록 보정 (S3 보고서 (a)절 표 참고).
