# 브레인 인계 — 현장 라운드 둘째 (2026-10-06 마감)

> **새 브레인 세션의 첫 입력은 이 문서다.** 확정된 것과 열려 있는 것만 있다. 앞 인계서 `Handoff_2026-10-06_FieldRound.md` 의 6장(확정 결정)·8장(함정)은 그대로 유효하다 — 여기서는 그 뒤에 바뀐 것만 적는다.
>
> 역할 선언은 `[브레인]`. 사용자에게는 한국어로.

---

## 0. 바로 할 일 (순서대로)

| # | 할 일 | 상태 |
|---|---|---|
| 1 | **PR #316 사용자 머지 확인** — 현장 틀 2단계. 머지 전이면 사용자에게 에디터 확인·머지를 요청 | 사용자 머지 대기 |
| 2 | **UNITY-230 국과수 통합** — 통합 지시서를 새로 쓴다(EC2 배포 + Play) | S3 통과, 보드 VERIFIED |
| 3 | **PR #308 조력자 수정** — S3 판정 확인 → 통과면 사용자 머지 | S3 진행 중이었다 |
| 4 | 팀원 공지(사용자가 보낸다) | 1 뒤 |
| 5 | 정리 — 워크트리·원격 브랜치는 사용자 수동(6장) | |

## 1. 이번 세션에서 끝난 것

| | 결과 |
|---|---|
| UNITY-237 상호작용 보강 | **DONE.** PR #296 `08fbb8c`, 보고 #313, 문서 영향 #317 |
| 현장 틀 2단계 (UNITY-235) | **PR #316 — 사용자 머지 대기.** 방 5개·복도 36 m, 씬 `Field`·`Player (Field)` 교체, 샘플 5개, **연습 씬 5개** `Assets/Jeong/Scenes/FieldPractice/`. 보고서는 PR 안 `Docs/Reviews/2026-10-06_Integration_FieldStep2.md` |
| UNITY-230 국과수 | S2 PR **#312** `77bde17` → S3 **통과**(보드 VERIFIED). 통합 남음 |
| 조력자 결함 | 명세 `Specs/Helper_Dialogue_AssetGuard.md`(#306), S2 PR **#308** `ec71e19`, S3 검증 칩 진행 중. **보드·Jira 비대상**(사용자 지시) |
| 문서 | 2단계 문서 영향은 이 인계서와 같은 PR 로 반영(201_common 3장, SUMMARY, Field_Structure 5-0·5-1·⚠6) |

## 2. 이번 세션의 확정 결정 (뒤집지 말 것)

| 주제 | 결정 |
|---|---|
| **팀원 작업 방식** | 팀원은 프리팹이 아니라 **연습 씬에서 직접 플레이하며** 방을 꾸민다. `Room_<room_id>` 아래에만 넣는다. **프리팹 변환과 `seo/` `add -f` 는 통합이 한다**(팀원 폴더 편집이라 사용자 확인). `Field_Structure.md` 5-0 |
| 방 담당 | **구조가 다 갖춰진 뒤 사용자가 정한다.** 그때까지 연습 씬은 Jeong 폴더, 팀원은 `Save As` 로 자기 폴더에 옮겨 쓴다 |
| 국과수 DB (UNITY-231 답, 실서버 적용) | 컬럼 **`desc_r2`**·**`is_appraisable`**, `item_name_round2` 없음. 감정 대상 **7종**(`victim_sp` 제외) |
| 감정서 2종 | `autopsy_report`·`phone_forensics` 는 **현장에서 줍는 일반 아이템**(자동 지급 없음, F6 삭제). **아주 쉽게 얻게** 둔다. 현장 아이템 25개 |
| 감정서 놓을 자리 | **나중에 정한다**(사용자). 브레인 권고는 복도 시작점 근처 — 단 `room_id` 와 수첩 탭 문제가 따라온다 |
| 조력자 트리거 | 2단계에서 **옮기지 않았다.** 연결이 프리팹 에셋이라 대사창이 안 보이고(2단계 Play #6 **아니오**, 약 4초 멈춤만), 옮기면 방마다 멈춘다 |

## 3. 열려 있는 것

| 어디 | 내용 |
|---|---|
| 한지호 (사용자가 전달) | ① 감정서 2행 추가(`is_takeable = 1`, `is_appraisable = FALSE`, `room_id` 는 자리 결정 뒤) ② `fire_extinguisher` `desc_r2` 의 **'오원장' → '채원장'** ③ 아이템 창 `prePlacedSlots` 23 → 25, 아이콘 2개 |
| 김서연 (사용자가 전달) | `HelperDialogueTrigger` 세 필드를 **씬 UI 오브젝트로 재연결**, 트리거 5개를 방 안으로, `Assets/Sleepyeon/Prefab/Field.prefab` 정리. 전달문은 사용자가 이 세션에서 받아 갔다 |
| ⚠6 제한 시간 | 2단계 실측 **순회 70.4초 / 211 m**. 150초면 증거에 약 80초 — 10개 목표에 빠듯. 팀원 배치 뒤 다시 잰다 |
| 안내 거리 | 실측 약 0.95 m(추정 1.2 m). 판단 필요 없음, 기록만 |
| **메인 트리 `.claude/settings.json`** | 팀원 폴더 `deny` → `ask` 가 **로컬에만** 있고 `origin/main` 과 다르다(`CLAUDE.md` 3-1 은 이미 ask 로 적고 있다). 권한 설정이라 **사용자가 정한다** — PR 로 올릴지 물을 것 |
| Jira | UNITY-237 완료 전이, UNITY-235 틀 완료 반영, UNITY-230 진행 — **이번 세션에서 Jira 를 건드리지 않았다.** 다음 세션이 사용자 확인 뒤 반영 |
| 앞 인계서 7장 ⚠ | 그대로(⚠3 조명, ⚠4 미커밋 참조 검사, UNITY-46 수첩 필터 선행, `park_diary` 등급) |

## 4. UNITY-230 통합 지시서에 넣을 것

- PR **#312**, head **`77bde17`**, S3 보고서 `Docs/Reviews/2026-10-06_S3_Forensics.md`(S3 PR 안 — 번호 확인)
- **서버 배포**: `ssh crimescene-ec2`, `/home/ubuntu/CrimeScene`(sparse `Server`), 배포 뒤 `GET /api/round` 에 `forensics` 가 오는지, 상태 파일 v3 → v4. 재시작 뒤엔 로그인·suspects 까지 확인. sparse 클론을 바꾸기 전 `.env` 저장소 밖 백업(앞 사고)
- 씬 연결: `ForensicsReportPanel` 신규 — 배치는 S2 보고서의 통합 메모를 따른다
- Play: 감정 대상 3개만 줍고 1라운드 완주 → 쉬는 시간에 그 3개만 열린다. 감정서는 주웠을 때만 목록에
- 감정서 2행이 아직 DB 에 없으면 인벤토리에 안 나오는 것이 정상

## 5. 함정 (이번 세션)

- **칩에서 통합을 띄우면 워크트리가 생긴다.** 지시서·칩 첫 줄에 "메인 트리로 `cd` 해서 작업" 을 적어 두면 된다 — 이번 통합이 그렇게 정상 동작했다
- 명세가 진행 중 바뀌면 **돌고 있는 S2 에 직접 메시지**를 보낸다(`send_message`). 이번에 F6 을 그렇게 되돌렸다
- 2단계 Play 중 **김서연 프리팹이 두 번 더럽혀졌고** 통합이 복원했다. PR #308 머지 전까지 Play 뒤 `git status` 확인을 계속 지시한다
- 원격 `docs/*` 머지된 브랜치 삭제는 auto 분류기 `[Git Destructive]` 가 거부한다 → 사용자 수동

## 6. 정리 상태 (사용자 수동)

**워크트리** (커밋 안 된 파일 0 — 통합 확인): `.claude/worktrees/docs-field`, `docs-int-field`, `agent-a507098351a249c4a`, `agent-ae966f7e093c53123`. 그리고 이 세션의 **`docs-helper-fix`**(이 인계서 PR 이 머지되면 다 썼다).

**원격 브랜치**: 머지된 `docs/*` 목록은 `Reviews/2026-10-06_Integration_InteractionHardening.md` 4장. 이 세션이 만든 `docs/helper-dialogue-fix`·`docs/field-step2-integration`·`docs/forensics-db-answer`·`docs/forensics-reports-field`·`docs/field-practice-scenes`·`docs/unity-237-doc-impact`·`docs/handoff-2026-10-06-close` 도 머지 뒤 지울 것.

**세션**: 보관 완료 — 현장 틀 1단계 통합, 조력자 S2, 국과수 S2. 남은 것 — 이번 통합(`[통합] UNITY-237 상호작용 보강 · 현장 틀 2단계`, PR #316 머지 뒤 보관), 조력자 S3, 국과수 S3(산출물 푸시 확인 뒤 보관).

## 7. 보드

`UNITY-230 VERIFIED` · `UNITY-236 DONE` · `UNITY-237 DONE`. UNITY-235 는 보드 비대상.
