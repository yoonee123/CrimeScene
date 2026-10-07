# SUMMARY — 프로젝트 요약

> **제목**: CrimeScene (⚠ 확인 필요: 정식 제목. `ProjectSettings.productName` 은 아직 "My project")
> **한 줄 컨셉**: 미인대회 살인사건의 수사관이 되어 현장 5곳에서 증거를 모으고, AI 로 연기하는 용의자 5명을 심문해 긴장도를 끌어올려 진범의 자백을 받아낸다.

## 기본 정보

| 항목 | 내용 |
|---|---|
| 장르 | 1인칭 탐색 + 텍스트 심문 추리 |
| 인원 | 싱글 플레이 |
| 엔진 | Unity 2022.3.62f3 LTS, URP 14, 레거시 Input, TextMeshPro |
| 백엔드 | Node.js (Express 5) + Google Gemini + MySQL. 배포 `http://15.165.65.99:3000` (`206_server.md`) |
| 팀 | 4명, 1인 1폴더 (`201_common.md`) — 정서윤(심문·플레이어), 지호(용의자 선택·아이템), 슬립연(방 인벤토리·수첩·조력자), 연주(오디오·연출) |
| 저장소 | github.com/yoonee123/CrimeScene, `main` 보호 (소유자만 머지) |
| 시작일 | 2026-04-08 (첫 커밋) |

## 코어 루프 (Main_Scene 기준)

```
오프닝 독백 (사무실, 타자기 자막)  — `GameFlowManager` 의 Opening 구역. 저장된 `startZone` 은 아직 Interrogation
   ↓
전화벨 → M 키로 수신 → 조력자 대사 → 문 앞 [M] 안내 → 문 열기
   ↓
심문실 진입 → 심문석 트리거 [E] → 착석 연출
   ↓
용의자 선택 UI (DB 5명 + 심문 횟수) → 용의자가 걸어와 착석
   ↓
채팅 심문: 질문 입력 / 증거 첨부 → 서버(Gemini) 응답 → 감정 애니메이션 + BPM
   ↓
긴장도가 오를수록 비밀 누설 → 라운드 2회(라운드마다 다섯 명 각 질문 8회, 사이에 쉬는 시간) — 1라운드 뒤 언제든 지목(체포) → 엔딩 영상 2편
   ↓
닫기 버튼으로 심문 종료 → 용의자 퇴장·플레이어 기립 → 다른 용의자 재심문 (대화 기록은 용의자별 보관)
```

- **현장 증거 획득은 Main_Scene 에 들어갔다**(2026-09-18, UNITY-42·213): `Field` 구역(모의 배치, 방 5칸·큐브 23개)에서 E 키로 줍고, 획득 상태는 서버가 갖는다. 얻지 않은 증거는 심문에서 서버가 거절한다. 방별 인벤토리 UI 의 "얻은 것만" 필터와 수첩 증거 페이지는 팀원 몫(`204_rooms_notebook.md`, UNITY-46)
- 긴장도(tension)는 서버가 용의자별로 보관한다. 클라이언트는 응답에 실린 값을 표시만 한다

## 핵심 시스템 (요약)

- **용의자 5명**: `beautiful`(한미녀, 진범) · `director`(채원장) · `reporter`(정기자) · `screening`(장심사) · `swan`(김백조). 프롬프트·핵심 증거는 서버 상수 (`100_game_design.md` 3장)
- **긴장도**: 시작 10. 질문마다 Gemini 가 압박 점수 0~20 부여(최소 5, 날카로운 질문 15). 유효 증거 +20 / 무효 증거 −5. 100 도달 시 `caseResolved` (`100_game_design.md` 5장)
- **감정 6종** `normal / smirk / sad / nervous / angry / panic` → `Suspect.controller` 의 `EmotionIndex` 0~5
- **BPM**: 긴장도 → 65~160 bpm 곡선 (서버·클라이언트 동일 식), 하트 아이콘 박동
- **증거 23종**: DB `items` 테이블, 아이콘 `Resources/ItemIcons/<item_id>.png`, 5개 방에 배치 (`room_stay`·`room_keep`·`room_lodging`·`room_panel`·`room_press`, `100_game_design.md` 4장)

## 현재 구현 상태 (2026-09-09)

| 영역 | 상태 |
|---|---|
| 심문 진입·착석·용의자 입장·채팅·감정·BPM | 동작 (Main_Scene) |
| 심문 종료·재진입, 용의자 전환 시 대화 보관 | 동작 (Main_Scene, PR #55 머지 2026-09-09) |
| 용의자 선택 UI, 아이템 인벤토리 슬롯 | 동작 (Main_Scene, DB 연동) |
| **수첩 (Tab 키 토글)** | **동작 (Main_Scene, PR #87·#88 머지 2026-09-14).** 2026-09-23(UNITY-222·224): **용의자 탭** 추가 — 왼쪽 초상화·설명 카드, 오른쪽 스크롤 목록(썸네일·요약). 선택 창 슬롯에도 같은 초상화가 들어간다. **기록 화면에 "처음부터 다시" 버튼**(UNITY-223, 용의자 5명 + 증거 목록 초기화 후 씬 재로드). TMP 폰트는 Static 으로 고정해 아틀라스가 더 이상 커밋에 섞이지 않는다(UNITY-225) |
| 방별 증거 인벤토리·조력자·문 | 동작 (Sleep_yeon_Scene / 프리팹), Main 미통합 |
| **로그인·회원가입 화면** | **동작 (`Assets/Jiho/Login.unity`, PR #75 머지 2026-09-13). 실제 계정 로그인 → `Main_Scene` 로드까지 확인(2026-09-18, `LoginSceneLoader`).** DB `users` 테이블은 있다(RDS). 회원가입 라벨 가림·Tab 이동은 해소(2026-09-23, PR #229). 남은 것: DDL 을 저장소에 넣기(UNITY-6) |
| **심문 엔진 v2 서버** | **배포 완료 (2026-09-11). 세션 2회·질문 8회·증거 등급·비밀 누설.** 증거 제출은 **세션당 1회**(2026-09-17 배포, PR #162) |
| **심문 클라이언트 v2 연동** | **완료 (PR #118, 2026-09-16).** 남은 질문·증거 수 표시, 질문 소진·세션 소진·증거 거절 안내와 입력 잠금. 409 가 더 이상 통신 에러로 뜨지 않는다. Play Mode 시나리오 1·3·4·5·6 통과 |
| 오디오 매니저·오프닝·전화 | Main_Scene 에 정본 프리팹 `Assets/Main/Office Room.prefab` 으로 들어가 있고 **루트만 비활성**으로 저장돼 있다(PR #168, 2026-09-17). 루트와 `Player (Office)` 를 켜면 독백 → 전화기 안내까지 돈다. **시연 포함 확정.** 음원 3종은 다시 연결했다(UNITY-218, PR #174). 남은 것(연주): 수신음 재생 경로 없음, 전화벨 23초 비루프, 전화 수신 뒤 조력자 대사·문 안내 연출 없음(`205_audio_sequence.md` 2장) |
| **게임 흐름 관리자** (구역 전환, 로그인 → 메인 씬 로드) | **씬 연결 완료 (PR #182 머지 2026-09-18, UNITY-206·208).** `GameManager` 에 `GameFlowManager`, 구역 2개(Interrogation·Opening), `startZone = Interrogation`. 전환 경로는 Play 중 검증 메뉴뿐(`ZoneTriggerVolume` 미배치, Field·Ending 구역 없음). 로그인 성공 → `Main_Scene` 로드 동작(`LoginSceneLoader`). 빌드 씬 목록은 `Login`(0)·`Main_Scene`(1) |
| 증거 제시 → DB `is_used_in_int` 갱신 | **미연결** (호출부 없음, S3 M3) |
| 현장 증거 숨기기 | **서랍·액자·침대 밑에 숨긴 증거를 조작해서 찾는다** (2026-10-06, UNITY-236). 조작할 수 있는 가구는 **윤곽선**으로 표시되고, 가까이 가면 안내가 뜬다. 목표는 23개 중 약 10개만 얻게 하는 것(`Specs/Field_Structure.md` 6-1) |
| 심문 아이템 창 | **현장에서 획득한 증거만 보인다** (2026-09-23, UNITY-226). 얻지 않은 증거는 목록에서 숨고, 그래도 제출하면 서버가 `NOT_ACQUIRED` 로 막는다 |
| 체포(`/api/accuse`) | **최소 지목 연결됨** (2026-09-18, UNITY-221 — 쉬는 시간 화면에서 용의자 선택 → 결과 문구 → `RequestEnding`). 엔딩 구역·영상 없음(채연주), 정식 지목 UI 는 한지호 UNITY-71 |
| **심문 라운드제** | **동작** (2026-09-18, UNITY-221, 서버 `fd94d66` 배포 + 씬 PR #225). 다섯 명 × 8회 → 쉬는 시간(기록 열람) → 2라운드. 한 용의자 8회 전엔 다른 용의자 불가, 8회 뒤 용의자만 퇴장·"일어나기" 버튼, 선택 창 회색 처리 |
| **국과수 자동 감정** | **동작** (2026-10-07, UNITY-230·240, 서버 PR #312·#326 배포 `675491f` + 씬 PR #332 `4c48659`). 1라운드가 끝나면 서버가 현장에서 주운 감정 대상(DB `is_appraisable`)을 감정하고, 쉬는 시간 화면에 알림 한 줄·단서 목록·보고서 전문 창이 뜬다. 감정된 아이템은 설명만 2라운드 문구로 바뀐다(이름 그대로). DB 열 이름 변경(`desc_round1`·`desc_round2`)에 서버가 별칭으로 맞췄다 |
| **착석·입장 움직임 보강** | **동작** (2026-10-07, UNITY-239, 코드 PR #323 `c7cc13f` + 씬 PR #335 `fcdae06`). 플레이어는 거리에 비례한 속도로 의자 쪽으로 몸을 돌리며 걸어가 앉고, 일어나면 처음 눈높이로 돌아온다. 용의자는 끝까지 돌아 의자 방향으로 의자 가운데에 앉고, 채팅창은 앉기 애니메이션이 끝난 뒤 열린다. 심문실 플레이어 시작 위치를 심문실 안으로 옮겼다(`202_interrogation.md` 1·2장) |
| **심문실 겉모습** | **seo `OfficeAndPoliceStation` 취조실로 다시 지음** (2026-10-07, UNITY-242, PR #357 — 같은 날 UNITY-238 시안 A(`Police Department`, PR #340)를 교체). 스토어 사진 기준: 위 흰·아래 짙은 녹청 벽돌 벽, 큰 관찰창과 어두운 관찰실, 맞붙인 검은 책상 2개와 검은 나무 의자, 매단 형광등·서랍장, 서쪽 철문과 초록 비상구 표지. 용의자는 그 문 너머 복도에서 들어온다(문 열림은 UNITY-243 진행 중). 조명은 프리팹 안 실시간 조명으로 더 어둡고 차갑게, 심문 흐름·기준점·코드는 그대로다(`202_interrogation.md` 4장, `Specs/Interrogation_Room_OPS.md`) |
| **대기 용의자 숨김** | **동작** (2026-10-07, UNITY-241, PR #345). 복도에 대기 중인 용의자는 보이지 않다가, 고르면 나타나 걸어 들어오고 퇴장 끝에 다시 숨는다(`202_interrogation.md` 1장 SuspectEntrance) |
| 엔딩 | **영상 2편(체포 성공·오인체포)으로 확정** (2026-09-15). 제작 UNITY-204, 재생 화면 UNITY-205 |
| **현장 조사** | **틀 완료 (PR #316, 2026-10-06, UNITY-235)** — 복도 + 방 5개(12 × 8 × 3), 실척 플레이어, 방당 증거 샘플 1개. 팀원은 `Assets/Jeong/Scenes/FieldPractice/` 연습 씬에서 방을 꾸민다(`Specs/Field_Structure.md` 5-0). 이전: 모의 배치·증거 획득 (PR #199·#202, 2026-09-18, UNITY-42·213) — `Field` 구역에 기본 도형 방 5칸·증거 큐브 23개, 트리거 안 E 키로 획득, 서버 `is_acquired`·`acquire`/`reset` API, 심문 `NOT_ACQUIRED` 거절. 진입은 아직 검증 메뉴뿐. 남은 것: 타이머·종료 전환(UNITY-97), 오프닝→현장 전환, 맵·증거 3D 에셋(채연주), 슬롯·수첩 필터(한지호·김서연) |
| 현장 타이머 | 미구현. **타이머는 현장 전용.** 제한 시간 수치는 설계서에 없어 확인 대기(UNITY-97) |
| 감정 애니메이션이 선택한 용의자가 아닌 모델에 적용될 수 있음, 커서 잠금 3중 덮어쓰기 | **미해결** (S3 H1·H2, 다음 라운드 명세 대상) |

## 기술적 핵심 결정

- **씬은 두 개로 고정한다**(2026-09-15 확정) — `Assets/Jiho/Login.unity`(타이틀·로그인)와 `Assets/Main/Main_Scene.unity`. 오프닝·현장·심문·엔딩은 전부 `Main_Scene` 안의 루트 오브젝트를 켜고 끄는 방식이고 **씬 전환을 새로 만들지 않는다**. 구역마다 프리팹 루트 하나를 두고 작업은 그 프리팹 안에서 한다 (`Planning/Plan_Presentation_2026-10-27.md` 1-1). 팀원 씬은 개인 테스트용 (`201_common.md` 3장)
- 서버 통신은 각 매니저가 `UnityWebRequest` + `JsonUtility` 로 직접 호출. DTO 는 서버 JSON 키와 같은 snake_case
- 용의자 성격·증거 판정·긴장도는 **전부 서버**에 있다. 클라이언트는 표시·연출만 담당
- 매니저 간 참조는 인스펙터 연결 + `FindObjectOfType` 폴백. 네임스페이스·asmdef 없음
- 문서 체계·세션 운영은 해커톤 프로젝트(뜻밖의난관)와 동일 (`CLAUDE.md`)

## 문서 맵

- 기획: `100_game_design.md`
- 기술: `201_common.md` / `202_interrogation.md` / `203_suspect_items.md` / `204_rooms_notebook.md` / `205_audio_sequence.md` / `206_server.md` / `207_suspect_prompt_rules.md`
- 일정·범위: `Planning/`
- 세션: `Specs/`(모듈 명세) · `Integration/`(통합 지시) · `Reviews/`(검증 보고) · `Handoff/`(인계)
- 하네스: 정본은 하네스 저장소(`github.com/yoonee123/claude-harness`, 로컬 `C:/Unity/Workspace/claude-harness` — 규약 `home/CLAUDE.md`, 훅 `home/hooks/`, 문서 `Docs/Harness/`). `~/.claude/` 는 그 설치본이다. 이 저장소에는 값(`CLAUDE.md`·`.claude/`)과 팀원 CLI 가이드(`Harness/Teammate_CLI_Guide.md`), 안내문 `Harness/README.md` 만 있다
- 폴더 구조 설명: `README.md`
