# 브레인 인계 — 현장 라운드 (2026-10-06)

> **새 브레인 세션의 첫 입력은 이 문서다.** 앞 세션의 대화를 읽을 필요는 없다. 확정된 것과 열려 있는 것만 여기 있다.
>
> 역할 선언은 `[브레인]` 으로 시작한다. 규약 정본은 `~/.claude/CLAUDE.md`, 프로젝트 값은 저장소 `CLAUDE.md`.

---

## 0. 바로 할 일 (순서대로)

| # | 할 일 | 상태 |
|---|---|---|
| 1 | **김서연 `HelperDialogueTrigger.cs` 버그 수정** (S2) | 사용자가 "먼저 고치자" 로 지시. 1장 |
| 2 | **UNITY-237 통합** | 지시서 준비됨, S3 통과. 2장 |
| 3 | **현장 틀 2단계 지시서** 작성 | 3장 |
| 4 | UNITY-230(국과수 자동 감정) | 선행 UNITY-231 대기. 4장 |

**방 담당 배정은 사용자가 직접 한다**(2026-10-06 사용자 지시). 브레인은 배정하지 않는다. 팀원 공지문 초안은 5장에 있다.

## 1. 첫 라운드 — 김서연 스크립트 버그 (S2)

**이게 새 세션의 첫 작업이다.** 앞 세션에서는 권한이 없어 못 했다.

**무엇이 문제인가.** `Assets/Sleepyeon/SourceCode/HelperDialogueTrigger.cs` 의 `Show`·`Hide`(126·142행 부근)가 **프리팹 에셋을 직접 참조한 채** `AddComponent<CanvasGroup>()` 을 한다. 씬 인스턴스가 아니라 에셋을 고치는 것이라 Play 중에 디스크의 프리팹이 더럽혀진다.

실제로 2026-10-06 통합 작업 중 `Assets/Sleepyeon/Prefab/Door_M_open.prefab`(`CanvasGroup` 추가)과 `InterragationRoom.prefab`(`guideText` 참조 끊김)이 함께 저장됐다. `git restore` 로 되돌렸고 커밋되지 않았다.

**증상**: Play 만 해도 `git status` 에 김서연 프리팹이 뜨고, 남의 PR 에 섞일 수 있고, `guideText` 가 끊긴 채 커밋되면 조력자 안내가 **다른 사람 프로젝트에서만** 안 나온다(재현이 어려운 종류).

**고치는 방향**: `CanvasGroup` 을 프리팹에 **미리 붙여 두고** 런타임에는 `alpha` 만 조절한다. 또는 참조가 씬 오브젝트를 가리키게 하거나, `Instantiate` 한 인스턴스에만 `AddComponent` 한다.

**절차 (중요 — `CLAUDE.md` 3-1절)**

1. 팀원 폴더 편집은 **2026-10-06 부터 허용**됐다. `.claude/settings.json` 에서 팀원 폴더가 `deny` → `ask` 로 옮겨져 **편집할 때마다 사용자에게 묻는다**
2. **열리는 것은 스크립트뿐이다.** 홈 설정이 `.unity`·`.prefab`·`.meta` 텍스트 편집을 모든 경로에서 막는다. 그래서 `HelperDialogueTrigger.cs` 는 고칠 수 있지만 **프리팹은 못 만진다**
3. 고치기 전에 **김서연에게 알린다.** UNITY-227 에 코멘트 2건이 이미 올라가 있다(에셋 오염·트리거 위치). 거기에 "우리가 고치겠다" 를 덧붙인다
4. 고친 내용을 **UNITY-227 에 남긴다**
5. **범위를 넘지 않는다.** 이 결함만 고치고 나온다. `RoomInventoryManager` 의 커서 4줄이나 UNITY-46 은 건드리지 않는다
6. **머지는 사용자가 한다.** `guard.json` 의 `merge_deny` 에 팀원 폴더가 그대로 있다

## 2. UNITY-237 통합 (준비 완료)

- 지시서 **`Docs/Integration/Integration_2026-10-06_InteractionHardening.md`**
- PR **#296**, head **`3a2d79c`**, S3 판정 **통과**(차단 0 / 높음 0 / 낮음 0 / 정보 5)
- 보드 `UNITY-237 VERIFIED` → 통합이 `INTEGRATION_READY` → `INTEGRATED`, 그 뒤 브레인이 `DONE`
- **씬 작업이 없다.** 인스펙터 필드가 0개 추가돼 코드 PR 하나 머지하면 끝난다
- Play 핵심 둘: 막는 콜라이더를 먼저 붙인 가구에서 **거짓 경고 0개**, 트리거가 없을 때 `LogWarning` 한 줄(`LogError` 아님)
- **`Batching Static` 확인은 하지 않는다** — 에디터 Play 로 재현되지 않는다. UNITY-235 뒤 빌드로 한 번 본다

## 3. 현장 틀 2단계 (지시서를 새로 써야 한다)

1단계는 끝났다(PR #302 사용자 머지 `c8628c2`). 명세는 **`Docs/Specs/Field_Structure.md`**, 도면은 **`Docs/Specs/Field_Layout.svg`**, 1단계 보고서는 `Docs/Reviews/2026-10-06_Integration_FieldFirstRoom.md`.

**2단계에 할 것**

1. 남은 방 네 개 틀 — 짐 보관소·숙소·심사 사무실·프레스룸
2. 씬의 `Field` 를 `Assets/Jeong/Prefabs/Field.prefab` 인스턴스로 **교체** + 씬 연결 재결선
   - `GameFlowManager` 의 Field 구역 `roots`·player(`Player_Field.prefab` 로)
   - `EvidenceToast.pickupRoot`·`label`
   - `FieldUI` 에 `FieldPrompt`(`root`·`label` = `EvidencePrompt`) + **`EvidencePrompt` 고정 문구 비우기**(안 비우면 "[E] [E] 조사하기")
3. 증거 23개를 **방당 샘플 1개(5개)로** 줄인다 — 명세 5-1. **트리거는 월드 1.5 m, 오브젝트 스케일 1**
4. `Assets/Sleepyeon/Prefab/Field.prefab` 삭제 요청(김서연 몫)

**지시서에 꼭 넣을 것**

- **머지는 사용자가 한다.** `add -f` 한 `Assets/Assets/seo/` 가 섞이고 그 폴더는 `CLAUDE.md` 4절 허용 목록 밖이다. 1단계 지시서에 "통합이 머지" 라고 적은 것이 틀렸다
- **모듈 피벗이 제각각이다** — `W_1x~3x` 오른쪽 끝, `W_6x`·`W_6x_Door` 가운데, `Floor_*` +X+Z 모서리. 1단계 보고서 3-3 표에 회전별 뻗는 방향까지 있다. **네 방을 세울 때 이게 제일 필요하다**
- 벽은 단면(두께 0.08)이라 복도와 방이 공유하는 벽은 **두 장을 등 맞대야** 한다
- `Assets/Main` 이 바뀌므로 씬 PR 은 **사용자 머지**

## 4. UNITY-230 국과수 자동 감정 (선행 대기)

- 명세 `Docs/Specs/Forensics_Round2.md`. 보드 `READY`
- **선행 UNITY-231(한지호 DB)이 "진행 중" 이다.** 2026-10-06 실서버 확인: 1라운드 설명 교체는 끝났지만 **신규 2행(`autopsy_report`·`phone_forensics`)이 없어 23행**이고, `desc_round2` 컬럼이 있는지는 API 로 확인할 수 없다
- **UNITY-231 에 질문 3건이 코멘트로 올라가 있고 답을 기다린다.** 1번(컬럼 유무)만 답하면 S2 를 띄울 수 있다
- 지금 상태의 위험: 설명이 1라운드판으로 **이미** 바뀌었는데 전환 로직이 없어 **국과수 결과를 끝까지 볼 수 없다.** 정보가 줄어든 채 멈춰 있다

## 5. 팀원에게 넘길 것 (방 담당 배정 뒤)

**에셋은 이미 드라이브에 올라갔다**(사용자, 2026-10-06). zip + `Docs/Teammate_Field_Assets.md`.

**치수가 확정됐으니 이제 넘길 수 있다.** 공지문 초안은 앞 세션에서 썼고 요점은 이렇다.

- 설치 경로 `Assets/Assets/seo/`(Assets 두 번), **`.meta` 를 지우지 말 것**
- 방 작업 규칙은 `Docs/Specs/Field_Structure.md` **5장**, 도면은 `Field_Layout.svg`
- 방 하나 = 자기 폴더의 프리팹 하나, 원점은 방 바닥 중앙, **바닥·벽·천장·문은 만들지 않는다**
- 방 내부 **12 × 8 × 3**(벽 두께 0.08 만큼 가장자리 여유)
- 증거는 방 한가운데 샘플 하나를 복제해 쓰고 `itemId` 를 **글자 하나까지** 맞춘다
- **단독 테스트에는 `Assets/Jeong/Prefabs/Player_Field.prefab`** 을 쓴다 — 공용 `Player.prefab` 은 키 4 m 라 문을 못 지나간다
- **조작할 가구는 `Batching Static` 을 끈다**(`Lightmap Static` 은 켜도 된다)
- 개인 테스트 씬에서는 "[E] …" 안내가 안 뜬다 — 고장이 아니다

**방 담당은 사용자가 직접 배정한다.** 참고로 Jira 상 채연주가 현장 담당이다(UNITY-5 맵 제작, UNITY-41 증거 3D 배치, 둘 다 "해야 할 일").

## 6. 확정된 결정 (뒤집지 말 것)

| 주제 | 결정 |
|---|---|
| 현장 치수 | 복도 **36 × 4**, 방 5개 **12 × 8 × 3**. 북쪽 3칸이 복도에 빈틈 없이 맞는다 |
| 문 | 통로 **0.95 × 2.3**(`W_6x_Door` 단문). 1단계는 문짝 없이 문틀만 |
| 천장 | `Floor_*` 를 y=3 에. 그 프리팹이 양면이라 아래에서 천장으로 보인다 |
| 틀 에셋 | **`OfficeAndPoliceStation` 하나로 통일.** 방 성격은 가구·텍스처로 낸다 |
| 현장 플레이어 | **실척** `Player_Field.prefab`(r 0.3 · h 1.8 · 눈높이 1.6 · near clip 0.05 · `moveSpeed` 3.0) |
| 난이도 | 현장 증거 23개 중 **약 10개만** 얻게 한다. 손잡이는 숨김 비율(권고 18숨김/5노출)과 **제한 시간(제안 150초)** |
| 숨기기 | `SetActive` 로 끈다. `FieldInteractable` 만 켠다. `EvidenceToast` 는 처음부터 꺼져 있던 증거를 켜지 않는다 |
| 윤곽선 | 인버티드 헐, 런타임 자동 생성, `hideFlags = DontSave`, 반경 4 m(트리거 1.5 보다 넓게) |
| 국과수 | 플레이어가 고르지 않는다. 쉬는 시간 진입 때 **획득한 것 중 감정 대상만** 자동 |
| 팀원 폴더 | **확인 후 편집 허용**(`CLAUDE.md` 3-1절). 스크립트만 열린다. 머지는 사용자 |
| `Assets/Assets/` | Claude 머지 허용 목록을 **넓히지 않는다.** 사용자 머지 |
| MCP manifest | `com.coplaydev.unity-mcp` 줄은 **커밋하지 않는다.** 없는 것이 맞는 상태 |
| 폰트 | TMP 에셋은 Static. 없는 문자 `─`·`〜`·`－` 는 쓰지 말 것 |

## 7. 열려 있는 ⚠ (판단이 남은 것)

| 어디 | 내용 |
|---|---|
| `Field_Structure.md` ⚠3 | 방당 Realtime 조명 몇 개까지 허용할지 — 첫 방에서 재고 정한다 |
| `Field_Structure.md` ⚠4 | **미커밋 참조 검사 수단.** 프리팹·씬이 참조하는데 git 에 없는 에셋을 찾아내는 것. 사람 규율로는 깨진다 |
| `Field_Structure.md` ⚠5 | 현장 제한 시간 — `100_game_design.md` 8장이 아직 "미정". 제안 150초 |
| `Field_Interaction.md` ⚠5 | 윤곽선 색·두께·반경. 두께가 **오브젝트 공간** 값이라 가구 크기가 제각각이면 머티리얼을 2~3개로 나누는 쪽이 편하다 |
| `Field_Interaction.md` 9-1 | `Inter_Trigger.cs:16` 에 같은 콜라이더 패턴이 남아 있다. **후속 티켓은 만들지 않기로 판정**했고 증상만 적어 뒀다 |
| `Forensics_Round2.md` ⚠1·3·4 | 부검 소견서 지급 조건, 감정서 `room_id`, 감정서를 심문에 낼 수 있게 할지 |
| `100_game_design.md` 4.4 | 다이어리(`park_diary`)가 `EVIDENCE_TIERS` 에 없어 항상 무관(−0.5). 서버 상수 한 줄 |
| UNITY-46 | 수첩이 **안 주운 증거까지 전부 보여 준다**(김서연 코드). 난이도 10개 결정으로 **선택이 아니라 선행**이 됐다 |

## 8. 함정 (앞 세션에서 실제로 당한 것)

- **칩을 워크트리 격리 없이 띄우면** 브레인 워크트리를 공유해 서로의 작업을 커밋에 담는다. 2026-10-06 에 실제로 S2 의 작업 중 파일이 docs 커밋에 들어갔다. **`isolation: "worktree"` 를 쓰고, `git add -A` 대신 경로를 하나하나 적는다**
- **G-main 훅은 세션 cwd 를 본다.** 메인 트리에 cwd 가 있으면 `git commit` 이 막힌다. **별도 Bash 호출로 워크트리에 `cd` 한 뒤** 다음 호출에서 커밋한다
- **배치모드 Unity 가 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 을 건드린다.** 커밋하지 않는다
- **프리팹 파일에서 `PrefabInstance:` 를 세면 안 된다.** `m_PrefabInstance:` 라는 일반 필드가 오브젝트마다 있어 수백 개로 잡힌다. 중첩 프리팹은 **`m_SourcePrefab`** 으로 센다
- **같은 문자열을 두 번 넣는 사고.** 문서에 절을 삽입할 때 중복이 생겼고 S3 가 잡았다. 넣기 전에 `grep -c` 로 세고, 넣은 뒤에도 센다
- **통합 전용 작업은 보드에 올리지 않는다.** `task_guard` 의 상태 머신에 S2·S3 없는 경로가 없어 `READY` 에서 못 나간다. 명세 front matter 에서 `task:` 를 빼고 `jira:` 로 적는다(`Seo_Asset_Packs.md`·`Field_Structure.md` 가 그 예)
- **`tar` 에 `C:/...` 를 주면 원격 호스트로 해석해 실패한다.** 상대 경로와 `-C` 로 우회한다

## 9. 정리 상태

**워크트리 4개**가 남아 있다.

| 경로 | 비고 |
|---|---|
| `.claude/worktrees/docs-field` | 앞 브레인 세션이 쓴 것. **새 세션은 자기 워크트리를 따로 만들고 이것을 정리 목록에 넣는다** |
| `.claude/worktrees/docs-int-field` | 1단계 통합 세션 것, 깨끗함 |
| `.claude/worktrees/agent-a507098351a249c4a` | S2(UNITY-237). 배치모드 잡파일 2개 |
| `.claude/worktrees/agent-ae966f7e093c53123` | S3(UNITY-237). 같음 |

아래 둘은 git 이 삭제를 거부하니 **사용자가 탐색기에서 폴더째** 지운다. 메인 트리는 `main`(`c8628c2`) 이고 남은 변경은 `Packages` 의 MCP 줄뿐 — 그건 그대로 둔다.

원격에 팀원 브랜치가 10개 넘게 남아 있으나 **우리 라운드와 무관**하다. 손대지 않는다.

## 10. 보드·Jira 한눈에

**작업 보드**(`task_guard.py status`): `UNITY-230 READY` · `UNITY-236 DONE` · `UNITY-237 VERIFIED`

| 키 | 담당 | 상태 | 메모 |
|---|---|---|---|
| UNITY-235 | 정서윤 | 해야 할 일 | **1단계 완료**, 2단계 남음. 보드 비대상 |
| UNITY-237 | 정서윤 | 해야 할 일 | 보드는 VERIFIED. **통합만 남았다** |
| UNITY-230 | 정서윤 | 해야 할 일 | UNITY-231 답 대기 |
| UNITY-231 | 한지호 | 진행 중 | 질문 3건 코멘트, 답 대기 |
| UNITY-227 | 김서연 | 완료 | **코멘트 2건이 미해결**(에셋 오염·트리거 위치). 1장 |
| UNITY-46 | 한지호 | 해야 할 일 | 담당이 한지호인데 코드는 김서연 파일. 7장 |
| UNITY-97 | 정서윤 | 해야 할 일 | 제한 시간·구역 전환. 아직 비어 있다 |
| UNITY-194 | 정서윤 | 해야 할 일 | `EVIDENCE_TIERS` 확정. `park_diary` 누락 포함 |

서식·필드 관례는 **`Docs/Jira_Ticket_Format.md`** 에 있다. 이슈 타입 이름이 한글이라 `issuetype = Epic` 으로는 조회가 비어 나온다 — `"에픽"` 으로 찾는다.
