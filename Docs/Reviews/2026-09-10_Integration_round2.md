# [통합] 라운드 2 통합 보고서 — 감정 애니메이션 용의자 바인딩 + UIFocus + 기립 전이 (2026-09-10)

- 세션: `[통합] CrimeScene 라운드 2`, 메인 작업 트리, Unity 2022.3.62f3 + MCP (`CrimeScene@8d79f934fce3cecd`)
- 입력: `CLAUDE.md`, `Docs/Integration/Integration_2026-09-10.md` (docs-round2-spec 워크트리)
- 브랜치: `feat/round2-suspect-binding-uifocus` (origin/main `e982d3a` 에서 분기)
- 이 문서는 PR 에 포함하지 않는다 (Docs 는 브레인 세션 몫). 콘솔 원문 보존용.

## 1. 패치 적용 (2-2)

- `sharp-pascal-d7c8a2` 워크트리 diff 적용 → `ChatManager.cs`, `Inter_Manager.cs`, `PlayerController.cs`, `SuspectEntrance.cs` M 4개
- `UIFocus.cs` + `UIFocus.cs.meta` 복사 (guid `d5280d403a912f145a7fab17e011122e` 유지 확인)
- 다른 파일 변경 없음

## 2. 컴파일 (2-3)

- `refresh_unity`(force, compile request) → 콘솔 error 0. `UIFocus` 관련 경고 없음.
- 유일한 경고: `MCP-FOR-UNITY: [WebSocket] Unexpected receive error: WebSocket is not initialised` (MCP 패키지 자체, 프로젝트 코드와 무관)
- 도메인 확인: `UIFocus` 타입 로드, `SuspectEntrance.suspectId` 필드, `PlayerController.IsBlocked`, `ChatManager.BindSuspect` 존재

## 3. 인스펙터 연결 (2-4) — MCP `execute_code` + SerializedObject, 씬 YAML 직접 편집 없음

| 오브젝트 | 조상 오브젝트 | suspectId | chatManager | 조상 이름 일치 |
|---|---|---|---|---|
| `dancer07` | `InterragationRoom/INTERACTION/beautiful/dancer/dancer07` | `beautiful` | `GameManager/ChatManager` | 예 |
| `indian office woman` | `.../director/indian office woman` | `director` | 〃 | 예 |
| `Ch31_nonPBR` | `.../reporter/Ch31_nonPBR` | `reporter` | 〃 | 예 |
| `Male Standing Pose` | `.../screening/Male Standing Pose` | `screening` | 〃 | 예 |
| `Ch22_nonPBR` | `.../swan/Ch22_nonPBR` | `swan` | 〃 | 예 |

- `SuspectUI`·`InterUI` 의 `CanvasMouseController.playerController`: `Player (Office)` → `Player (Interrogation)`
- `ChatManager.suspectEntrance`: 비움 유지
- `SuspectManager.suspectEntrances[0..4]` = dancer07, indian office woman, Ch31_nonPBR, Male Standing Pose, Ch22_nonPBR (건드리지 않음)
- Play 진입 직후: `IsBlocked=False isUIActive=False UIFocus.Count=0 cursor=Locked` → 바로 이동 가능 (S3 B-5 순서 문제는 이번 구성에서 발생하지 않음)

### 씬 diff 크기에 대한 설명

`git diff --stat origin/main -- Assets/Main/Main_Scene.unity` 는 3,629줄이지만, origin/main 의 씬(병합 도구가 쓴 형식)과 Unity 가 저장한 형식의 차이가 대부분이다.

- `- target: {fileID: ..., guid: ..., type: 3}` 한 줄 → Unity 는 `type: 3}` 를 다음 줄로 줄바꿈 (1,133곳)
- `ItemSlotPrefab` 인스턴스 3개 블록(`&737457607`, `&742482604`, `&1971339082`)의 파일 내 위치 이동

줄바꿈을 정규화하고 정렬해 비교한 실제 내용 차이는 아래뿐이다.

```
>   suspectId: beautiful / director / reporter / screening / swan   (5줄)
>   chatManager: {fileID: 1189414659}                              (5줄)
<   playerController: {fileID: 8194340999964819492}  ->  > {fileID: 1919491113}   (2줄)
<   m_Size: 0.99999994 -> 1,  m_TextStyleHashCode: 0 -> -1183493901,  Scrollbar m_Value: 1 -> 0   (Unity 재직렬화 노이즈)
```

## 4. `Suspect.controller` 기립 전이 (2-5) — MCP `execute_code` + AnimatorController API

| 항목 | 값 |
|---|---|
| 새 상태 `Sit to Stand` | Motion `Stand to Sit` (Assets/Jeong/Animation/Stand to Sit.fbx), Speed −1, Write Defaults true (기존과 동일) |
| `Sitting Idle → Sit to Stand` | 조건 `isSitting IfNot`, Has Exit Time false, Duration 0.25 |
| `Sit to Stand → Idle` | Has Exit Time true, Exit Time 0.9, Duration 0.25, 조건 없음 |

기존 전이(Idle→Walking, Idle/Walking→Stand to Sit, Stand to Sit→Sitting Idle)와 `UpperBodyTalk` 레이어(상태 2개)는 변경 없음.

### 기립 전이 관찰 로그 (Ch22_nonPBR, 닫기 직후부터)

```
[R2기립 0.01s] Sitting Idle(transition) normTime=25.79 isSitting=False isWalking=False pos=(-47.81, 0.47, -24.96) moved=0.000
[R2기립 0.26s] Sit to Stand normTime=0.11 isSitting=False isWalking=False pos=(-47.81, 0.47, -24.96) moved=0.000
[R2기립 2.02s] Sit to Stand(transition) normTime=0.90 isSitting=False isWalking=True pos=(-53.04, 0.47, -25.58) moved=5.275
[R2기립 2.27s] Idle normTime=0.03 isSitting=False isWalking=True pos=(-53.79, 0.47, -25.67) moved=0.753
[R2기립 2.52s] Walking normTime=0.25 isSitting=False isWalking=True pos=(-54.54, 0.47, -25.75) moved=0.750
[R2기립 5.38s] Walking(transition) normTime=3.06 isSitting=False isWalking=False pos=(-63.06, 0.47, -26.76) moved=8.576
[R2기립 5.63s] Idle normTime=0.03 isSitting=False isWalking=False pos=(-63.06, 0.47, -26.76) moved=0.000
```

### 품질 소견

- 전이 자체는 정상: `Sitting Idle → Sit to Stand(역재생 약 1.75초) → Idle → Walking`. 4회 퇴장 모두 `기립 전이가 없어 Idle 상태로 강제 전이` 로그 없음, `기립 전이 대기 시간 초과` 경고 없음.
- **미끄러짐 있음.** `SuspectEntrance.WaitForStandUp` 은 `IsInSittingState()`(Sitting Idle / Stand to Sit 만 검사) 가 false 가 되는 즉시 반환하므로, `Sit to Stand` 로 전이가 끝나는 0.26초 시점에 이동이 시작된다. 역재생 클립이 끝나는 2.0초까지 약 1.75초 동안 일어나는 자세로 5.3 유닛을 미끄러져 간다.
- 원인은 클립이 아니라 코드의 상태 판정이다. 라운드 3 에서 `IsInSittingState()` 에 `Sit to Stand` 상태 이름(직렬화 필드 `sitToStandStateName` 추가)을 포함시키면 클립이 끝난 뒤 걷기 시작한다 (1~3줄). 이번 라운드는 코드 수정 금지라 하지 않았다.
- 역재생 자체의 품질(발 위치, 관절 흐름)은 MCP 로는 판정할 수 없다. 사용자가 에디터에서 눈으로 확인 후 나쁘면 (b) Mixamo `Sit to Stand` 클립 교체.

## 5. Play Mode 시나리오 (2-6)

구동 방식: `Application.runInBackground=true` 런타임 설정, 플레이어를 트리거 안으로 텔레포트, `Inter_Manager.StartInterrogation()`, 슬롯 `interrogate_Button.onClick.Invoke()`, `ChatManager.inputField.text` + `OnClickSend()`, `CloseButton.onClick.Invoke()`.
상태 모니터(`[R2검증 …]`)가 상태 문자열이 바뀔 때만 로그. 각 모델 표기: `(M 이동중 | S 착석 | - 대기) talk=IsTalking emo=EmotionIndex`.

| # | 시나리오 | 결과 |
|---|---|---|
| 1 | E → swan → 질문 1회 | 통과 |
| 2 | 닫기 → 퇴장 → E → director → 질문 1회 | 통과 |
| 3 | 심문 중 / 종료 후 조작·커서·UIFocus | 통과 |
| 4 | 질문 직후 닫기 → 응답 도착 시 바인딩 없음 | 실제 순서로는 2회 모두 응답이 퇴장 완료보다 먼저 도착해 경로 미진입. **대체 재현**(질문 직후 `BindSuspect(null)`)으로 통과 |
| 5 | 관찰값 | `FindObjectsOfType<SuspectEntrance>().Length = 5` (includeInactive 도 5), error 0, Jeong 스크립트 발 신규 warning 0 |

### 시나리오 1 — swan (Ch22_nonPBR)

```
▶ [심문하기 버튼 클릭] 대상 용의자: 김백조 (ID: swan)
[ChatManager] 용의자 전환: beautiful -> swan (복원된 기록 0건)
[ChatManager] 용의자 바인딩: 없음 -> swan (Ch22_nonPBR)
[R2검증 26.5s] interrogating=True IsBlocked=True UIFocus=1 cursor=Locked/False selectUI=False mainPanel=False ... bound=swan current=swan bubbles=0 | indian_office_woman(- talk=0 emo=0) Ch31_nonPBR(- talk=0 emo=0) dancer07(- talk=0 emo=0) Ch22_nonPBR(M talk=0 emo=0) Male_Standing_Pose(- talk=0 emo=0)
[R2검증 32.3s] ... mainPanel=True ... Ch22_nonPBR(S talk=0 emo=0) ...
[R2검증 58.9s] ... bubbles=1 ...          (질문 전송)
[R2검증 59.1s] ... bubbles=2 ...          (응답 말풍선)
[용의자 상태] 긴장도: 50/100 | 감정: sad | 거짓말: False | 사건 해결: False
[R2검증 63.5s] ... bound=swan current=swan bubbles=2 | indian_office_woman(- talk=0 emo=0) Ch31_nonPBR(- talk=0 emo=0) dancer07(- talk=0 emo=0) Ch22_nonPBR(S talk=1 emo=2) Male_Standing_Pose(- talk=0 emo=0)
[R2검증 67.5s] ... Ch22_nonPBR(S talk=0 emo=2) ...   (IsTalking 자동 해제)
```

Ch22_nonPBR 만 `IsTalking=1, EmotionIndex=2(sad)`, 상체 레이어 가중치 1. 나머지 4 모델 0/0 유지. `바인딩된 용의자(...)와 현재 심문 ID(...)가 달라` 경고 없음.

### 시나리오 2 — director (indian office woman)

```
[ChatManager] 용의자 바인딩 해제: swan
[SuspectEntrance] 용의자 퇴장 완료, 상태 초기화
[R2검증 120.3s] interrogating=False IsBlocked=False UIFocus=0 cursor=Locked/False ... prompt=True bound=none ...
▶ [심문하기 버튼 클릭] 대상 용의자: 채원장 (ID: director)
[ChatManager] 용의자 전환: swan -> director (복원된 기록 0건)
[ChatManager] 용의자 바인딩: 없음 -> director (indian office woman)
[용의자 상태] 긴장도: 100/100 | 감정: panic | 거짓말: True | 사건 해결: True
[R2검증 174.8s] ... bound=director current=director bubbles=2 | indian_office_woman(S talk=1 emo=5) Ch31_nonPBR(- talk=0 emo=0) dancer07(- talk=0 emo=0) Ch22_nonPBR(- talk=0 emo=2) Male_Standing_Pose(- talk=0 emo=0)
```

director 모델만 재생. 기립 강제 전이 로그 없음. (Ch22_nonPBR 의 `EmotionIndex=2` 는 해제 후에도 남지만 상체 레이어 가중치 0 이라 보이지 않음 — 7절.)

### 시나리오 3 — 조작 차단·커서·UIFocus

| 시점 | IsBlocked | isUIActive | UIFocus.Count | Cursor |
|---|---|---|---|---|
| Play 진입 직후 | False | False | 0 | Locked / hidden |
| 착석 연출~선택 UI~심문 패널 | True | (미사용) | 1 | None / visible |
| 종료 후 (4회 모두) | False | False | 0 | Locked / hidden, 안내 UI 재표시 |

### 시나리오 4 — 응답 전 닫기

실제 순서 시도 1 (director, 2번째 질문 직후 닫기):

```
[R2검증 197.7s] ... bound=director ... bubbles=3 | indian_office_woman(M ...)     (닫기 직후, 퇴장 이동 시작)
[R2검증 197.9s] ... bubbles=4 ...                                                   (응답 0.2초 만에 도착)
[R2검증 202.7s] ... bound=director ... indian_office_woman(M talk=1 emo=5) ...    (퇴장 중 모델에 적용 = S3 B-3, 가중치 0)
[R2검증 203.9s] ... bound=none ...                                                 (퇴장 완료 후 해제)
```

실제 순서 시도 2 (reporter): 응답이 약 4초에 도착, 퇴장 완료(약 6초) 전. 동일하게 미진입.

대체 재현 (screening, 질문 전송 직후 `ChatManager.BindSuspect(null)` 호출 = 퇴장 완료 시와 같은 해제):

```
[ChatManager] 용의자 바인딩: 없음 -> screening (Male Standing Pose)
[ChatManager] 용의자 바인딩 해제: screening
[용의자 상태] 긴장도: 25/100 | 감정: smirk | 거짓말: False | 사건 해결: False
[ChatManager] 바인딩된 용의자가 없어 감정 애니메이션(smirk)을 건너뜁니다.
MaleStandingPose seated=True IsTalking=False EmotionIndex=0 upperW=1     (애니메이션 미적용)
```

에러 없음. 이후 정상 닫기 → 퇴장 완료.

### 시나리오 5 — 관찰값 / 콘솔 요약

- `FindObjectsOfType<SuspectEntrance>().Length = 5`
- error: 0
- warning 21건 전부 기존 스크립트의 정보성 로그: `[UI 수사 모드]…`, `[인게임 모드]…`(CanvasMouseController), `[배치 완료]…`, `▶ [심문하기 버튼 클릭]…`(SuspectManager), `🎉 … 심문 UI를 오픈합니다`(Inter_Manager 기존), `[fire extinguisher] 아이콘을 찾을 수 없어 기본 상태 유지`(Jiho ItemInventoryManager, 아이콘 누락). Jeong 변경분에서 나온 warning 없음.
- `[SuspectEntrance] 용의자 퇴장 완료, 상태 초기화` 4회, `기립 전이가 없어` 0회, `기립 전이 대기 시간을 초과` 0회.

## 6. 커밋·PR (2-7)

- 세션 보고에 PR 번호 기재.

## 7. 남은 문제 / 이월

- (신규 관찰) 바인딩 해제 시 이전 모델의 `EmotionIndex` 가 초기화되지 않고 남는다 (가중치 0 이라 무해). 다음 바인딩 시 새 값으로 덮이므로 기능 문제는 아님. 라운드 3 에서 `BindSuspect` 해제 경로에 `EmotionIndex=0` 리셋을 넣을지 검토.
- (신규 관찰) 기립 역재생 중 이동 시작 → `WaitForStandUp` 상태 판정에 `Sit to Stand` 포함 필요 (4절).
- 스펙 5장 이월 B-2~B-7 그대로. B-3 는 시나리오 4 시도 1 에서 실제로 관찰됨 (퇴장 중 모델에 IsTalking/EmotionIndex 적용, 가중치 0).
- Jiho `[fire extinguisher]` 아이콘 누락 경고 (Jiho 몫).
