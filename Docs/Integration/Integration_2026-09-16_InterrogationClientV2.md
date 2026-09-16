# 통합 명세: 심문 클라이언트 v2 연동 (409 해결)

- 대상 브랜치: `feat/interrogation-client-v2`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-16
- 입력: 명세 `Docs/Specs/Interrogation_Client_v2.md`, S2 보고서, S3 검증 보고서
- Jira: **UNITY-196**
- S3 판정: **조건부 채택** (조건 3건, 아래 4장)

## 편집 허용 파일

- `Assets/Jeong/Scripts/ChatManager.cs`
- `Assets/Jeong/Scripts/Inter_Manager.cs`
- `Assets/Jeong/Scripts/Inter_UI.cs`
- `Assets/Main/Main_Scene.unity` (에디터로만. 텍스트 편집 금지)
- `Docs/Reviews/2026-09-16_S2_InterrogationClientV2.md`
- `Docs/Reviews/2026-09-16_S3_InterrogationClientV2.md`
- `Docs/Reviews/2026-09-16_Integration_InterrogationClientV2.md` (신규, 통합 보고서)

## 0. 현재 상태 (2026-09-16 재개 시점)

**앞선 통합 세션이 1장을 마치고 멈췄다.** 브랜치 `feat/interrogation-client-v2` 가 원격에 올라가 있다(`a8c2344`, 커밋 4건, 1,109줄).

| 항목 | 상태 |
|---|---|
| S2 코드 회수 (`ChatManager`·`Inter_Manager`·`Inter_UI`) | **완료** |
| S2·S3 보고서 회수 | **완료** — S3 보고서 342줄 포함 |
| 원격 푸시 | **완료** |
| **씬 작업 (4장 C1·C2)** | **미완** — `Main_Scene.unity` 변경 0 |
| **Play Mode 검증 (4장 C3)** | **미완** |
| **PR 생성** | **미완** |

**따라서 1장은 건너뛴다.** `git fetch origin && git checkout feat/interrogation-client-v2` 로 시작해 **4장 C1 부터** 진행한다. 코드를 다시 cherry-pick 하지 않는다.

`git log --oneline origin/main..feat/interrogation-client-v2` 가 아래 4건이면 맞다.

```
a8c2344 [Docs] S3 검증 보고서 회수: 심문 클라이언트 v2
420e821 [Docs] 보고서 5-1 정정: chat_count 이중 기록 아님
d859e44 [Docs] S2 보고서에 인계 정보 추가
f779a68 [Feat] 심문 클라이언트 v2 세션 연동 (409 해결)
```

다르면 1장부터 확인한다.

---

## 1. 가져올 것 (2026-09-16 완료)

### 1-1. 코드 (커밋 3개)

브랜치 `claude/sharp-visvesvaraya-64c8d3` 에 있다. `origin/main` 기준으로 `feat/interrogation-client-v2` 를 만들고 cherry-pick 한다.

| 커밋 | 내용 |
|---|---|
| `dcf9a87` | `[Feat]` 심문 클라이언트 v2 세션 연동 |
| `5b9bfaa` | `[Docs]` S2 보고서 인계 정보 |
| `ccd791e` | `[Docs]` S2 보고서 5-1 정정 |

### 1-2. S3 보고서 — **커밋되지 않은 파일이다. 반드시 회수할 것**

`.claude/worktrees/zen-satoshi-3227a2/Docs/Reviews/2026-09-16_S3_InterrogationClientV2.md`

훅 G7 이 S3 의 `git commit` 을 막아 **디스크에만 있다.** 그 워크트리를 지우면 검증 기록이 사라진다. 이 파일을 통합 브랜치로 복사해 커밋한다.

## 2. 검증 결과 요약 (다시 하지 않아도 되는 것)

- 배치모드 컴파일 **error CS 0 / warning CS 0**, S3 가 별도 워크트리에서 독립 재현
- 명세 4-1·4-2·4-3·4-5·4-6·4-7 전부 준수. `/api/interrogation/end` 호출 **0 건**
- 편집 범위 위반 0, 코딩 규약 위반 0
- **`main` 콘솔 베이스라인: 에러 0 · 경고 0** ← 통합 후 이 값과 비교한다

## 3. 브레인 판단 (확정)

S2 가 명세와 다르게 간 2건은 **둘 다 채택한다.** 명세도 그에 맞게 고쳤다.

- **(a) 세션을 열 ID 로 `ChatManager.currentSuspectId` 사용** — `/api/chat` 이 보내는 값과 같아야 한다. 명세 4-2 정정 완료
- **(b) 질문 소진 잠금을 8번째 답변 직후로** — 명세 2장 규칙 3 과 정합적이고 9번째 409 경로가 안전망으로 남는다. 명세 8장 시나리오 3 정정 완료

**시나리오 3 은 "8번째 답변 직후 잠김" 이 정상이다.** 9번째를 기다리면 실패로 오판한다.

## 4. 채택 조건 3건 — 통합이 충족해야 한다

### C1. `Inter_UI` 안내 문구 `TMP_Text` 는 **필수 연결**

미연결이면 ① 안내가 용의자 말풍선 자리에 떠 명세 2장 규칙 4 위반, ② 8번째 응답 직후 잠금에서 **안내 없이 입력만 잠긴다.** S2 보고서는 "권장" 으로 적었으나 필수다.

### C2. 기존 `InterUI/InterPanel/NoticeBox` 를 **재사용하지 않는다**

그 오브젝트(id 30756)와 자식 TMP 는 **지호의 `ItemInventoryManager` 가 이미 소유**한다(`noticeBoxObject`, `noticeText`). 겹쳐 연결하면 서로 덮어쓰고 `HideNotice()` 가 잠금 사유까지 지운다.

**`InterPanel` 아래에 새 `TMP_Text` 를 만들어 연결한다.** 필요한 개수와 필드명은 S2 보고서 3장 표를 따른다. 새 오브젝트 이름은 기존과 구분되게 짓는다(예: `SessionInfoText`, `SessionNoticeText`).

### C3. Play Mode 시나리오

명세 8장의 **1·3·5·6** 을 에디터에서 실행한다. 2·4·7 은 S3 가 정적으로 확인했다.

서버를 먼저 초기화한다. **`suspect_id` 가 필수이고 전체 초기화 API 는 없으므로 5명에게 각각 보낸다** — `beautiful`, `director`, `reporter`, `screening`, `swan`.

| # | 확인 |
|---|---|
| 1 | 심문석 → 용의자 선택 → 착석 → 질문 1회 정상 응답, 남은 질문 7 표시 |
| 3 | **질문 8회 소진 → 8번째 답변 직후 안내 + 입력 잠금. 통신 에러 문구가 아닐 것** ← 핵심 |
| 5 | 같은 용의자 세션 2회 소진 후 재선택 → "더 이상 심문할 수 없습니다" 안내, 입력 잠금 |
| 6 | 같은 증거 재제출 → "이미 제시한 증거입니다" 안내, **남은 질문 수가 줄지 않을 것** |

Play Mode 후 `read_console` 로 에러·경고를 세어 **베이스라인 0/0 과 비교**한다.

## 5. 이월 (이번에 고치지 않는다)

S3 관찰 3건. 전부 복구 경로가 있어 발표 범위에서 위험이 낮다. **통합 보고서에 적어 두고 다음 정리 라운드로 넘긴다.**

- **D1**: `BeginSession` 중복 가드가 대상 ID 를 보지 않아, 요청 처리 중 다른 용의자가 착석하면 그 세션이 안 열린다 (심문을 다시 열면 복구)
- **D2**: 재오픈 시 서버 응답 전까지 입력이 잠깐 열려 있다 (409 로 수습)
- **D3**: 증거 거절 시 `ClearSelectedItem()` 이 대기 중 새로 첨부한 증거를 지운다 (명세 4-6 이 요구한 동작)

## 6. 커밋·PR

- 브랜치 `feat/interrogation-client-v2` (`origin/main` 기준)
- 씬 변경과 보고서는 별도 커밋으로 나눈다
- PR 제목 `[Feat] 심문 클라이언트 v2 세션 연동 (409 해결)`
- **PR 본문의 변경 범위는 실측값을 쓴다.** S2 보고서 1장의 `3 files/+537` 은 틀렸다. 실제는 4 files/+767/−3 이고, 씬·S3 보고서가 더해지면 또 달라진다. `git diff --stat origin/main` 을 그대로 붙인다
- 이 PR 은 `Assets/Main/Main_Scene.unity` 를 포함하므로 **Claude 머지 범위 밖이다**(`CLAUDE.md` 8-4). 검증 결과를 보고하고 **사용자가 직접 머지**한다

## 7. Jira (워크플로 5단계)

머지 후 Jira 세션에 전달한다.

- **UNITY-196** → 완료. 근거: 이 통합 보고서 경로
- UNITY-196 은 계획 v6 에서 2주차였으나 앞당겨 처리됐다. 스프린트 336 으로 옮길지는 **사용자 확인 후** 결정한다(브레인이 묻는다)

## 8. 문서 영향 (워크플로 6단계)

통합 보고서 끝에 `## 문서 영향` 절을 적는다. 예상되는 것:

- `Docs/206_server.md` 7장 알려진 문제 **B**(클라이언트가 409 를 통신 에러로 표시) → 해결 표시
- `Docs/201_common.md` 3장 통합 씬 구성 → `InterUI` 아래 새 `TMP_Text` 추가 반영
- `Docs/SUMMARY.md` 구현 현황 → "심문 클라이언트 v2 연동 진행 중" → 완료
- `Docs/202_interrogation.md` → `ChatManager`·`Inter_UI`·`Inter_Manager` 의 새 public API

실제로 무엇이 달라졌는지 확인해서 적는다. 없으면 "없음". **문서 갱신 자체는 브레인이 한다.**

## 9. 정리

- 워크트리 `.claude/worktrees/sharp-visvesvaraya-64c8d3`, `.claude/worktrees/zen-satoshi-3227a2`, `.claude/worktrees/s3-verify-64c8d3` — S3 보고서를 회수한 뒤 정리한다. Unity `Library` 장경로로 `git worktree remove` 가 실패하면 사용자에게 수동 삭제를 요청하고 보고서에 적는다
- 로컬 브랜치 `feat/interrogation-client-v2`(S2 가 만든 빈 브랜치), `claude/sharp-visvesvaraya-64c8d3`, 그리고 머지된 `docs/*` 브랜치들 정리
