# 브레인 세션 인계 요약 (2026-09-09)

- 작성: `[브레인] CrimeScene 세션 오케스트레이션` (오염되어 아카이브)
- 대상: 새 `[브레인] CrimeScene` 세션. **이 문서와 `CLAUDE.md` 만 읽고 시작한다.** 이전 세션 대화는 가져오지 않는다.
- 브레인의 역할은 오케스트레이션과 기획뿐이다 (`CLAUDE.md` 2장). 코드·씬은 읽기만 한다.

---

## 1. 확정된 사실

| # | 사실 |
|---|---|
| 1 | 팀 협업 흐름: 브랜치 → PR → 소유자(정서윤, yoonee123)가 테스트 후 머지. `main` 은 Ruleset 으로 소유자만 갱신 가능. Claude 는 머지하지 않는다. 머지 시 "bypass rules" 체크박스를 켜야 한다 (Restrict updates 규칙 때문, 정상). |
| 2 | gh CLI 설치·로그인 완료 (`C:\Program Files\GitHub CLI\gh.exe`, 새 터미널에서는 `gh`). PR 본문은 팀 형식 (`.github/pull_request_template.md`). |
| 3 | 세션 구성: `[브레인]`(기획·명세·배포·검토) / `[S2 <모듈>]`(워크트리 구현) / `[S3 검증]`(리뷰·컴파일) / `[통합]`(메인 트리 적용·씬 연결·MCP 검증·PR). 통합 세션은 `CrimeScene 통합 세션` 이 이미 있다. |
| 4 | 라운드 1 (심문 종료·복귀 + 채팅 용의자 전환) 완료. PR #55 (`feat/interrogation-exit-flow`, main 과 병합 완료, 사용자 확인 완료) 와 PR #56 (`docs/git-workflow`, 규칙·템플릿) 이 머지 대기. |
| 5 | 채택 결정: ESC 로 심문 종료하지 않음(닫기 버튼만), 심문 종료 시 대화 초기화하지 않음(같은 용의자 재진입 시 이어짐). |
| 6 | S3 검증 세션(`claude/happy-morse-6ee506`)의 코드 변경은 불채택. 보고서 `Docs/Reviews/2026-09-08_S3_main_review.md` 는 다음 라운드 입력. |
| 7 | 문서 체계는 해커톤 프로젝트(`C:\Unity\Workspace\260905Hackathon\Docs`) 와 동일하게 가기로 확정: `README.md`(인덱스·읽는 순서·변경 이력) / `SUMMARY.md` / `100_game_design.md` / `201_common.md` / `202~206`(폴더 담당별) / `Specs/` / `Reviews/`. |

## 2. 미완료 작업 (우선순위순)

1. **Docs 폴더 정리** — 사용자가 요청했고 README·SUMMARY 초안까지 썼으나 파일이 유실됨. 코드·서버·Main_Scene 을 역분석해 README / SUMMARY / 100 / 201~206 을 작성하고 `docs/project-docs` 브랜치 PR 로 올린다. 코드에 없는 기획(엔딩·체포·타이머)은 ⚠ 확인 필요 로 표시. 캐릭터 명칭이 서버(한미녀·정기자·채원장·김백조)와 슬립연 코드(박미녀·홍기자·오원장·하백조)에서 다르다 → ⚠.
2. **라운드 2 명세** (S3 보고서 기반, Jeong 폴더 범위):
   - H1: `ChatManager` 가 `FindObjectOfType<SuspectEntrance>()` 로 임의 용의자 애니메이터를 캐시 → 선택된 `SuspectEntrance` 를 바인딩하는 API (`SuspectManager` 호출부 1줄은 지호 몫, 팀 전달).
   - H2: `PlayerController.isUIActive` 를 여러 스크립트가 덮어써 커서 잠금이 실행 순서에 의존 → 단일 소유 구조. Sleepyeon 폴더 수정이 동반되므로 팀 합의 후.
   - `Suspect.controller` 에 `Sitting Idle → Idle` 전이 추가 (애니메이션 에셋, 통합 세션).
3. **팀 전달 사항** (남의 폴더·서버, 브레인이 수정하지 않음): 서버 `keyItems` 가 DB `item_id` 와 거의 매칭되지 않음(H3, 치명적), `/api/suspects` ORDER BY 없음(H5), `PostUseItem` 호출부 없음(M3, 지호 — `ChatManager.OnEvidenceJudged` 구독 제안), `MouseInteractor1.cs` 클래스명 불일치(M4, 슬립연), 빌드 씬 목록에 존재하지 않는 SampleScene(M5, 통합), 서버 주소 하드코딩 4곳(M7).
4. 이전 S2·S3 브랜치 `claude/*` 3개는 통합 후 삭제 가능.

## 3. 새 세션 첫 메시지 (그대로 붙여 넣기)

```
역할: [브레인] CrimeScene 오케스트레이션 세션. 기획·명세·세션 배포·검토만 한다. 코드·씬은 읽기만 하고 수정·병합·커밋하지 않는다 (CLAUDE.md 2장·6-6).
먼저 C:\Unity\Workspace\CrimeScene\CLAUDE.md 와 Docs\Specs\Brain_Handoff_2026-09-09.md 를 읽는다.
첫 작업은 인계 요약 2절의 1번 "Docs 폴더 정리"다. 해커톤 프로젝트 Docs 체계를 그대로 따라 README / SUMMARY / 100 / 201~206 을 쓰고 docs/project-docs 브랜치 PR 로 올린다.
```
