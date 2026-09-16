# [통합] 라운드 3 통합 보고서 — 기립 미끄러짐 수정 및 잔여 정리 (2026-09-11 수행)

- 세션: `[통합] CrimeScene 라운드 3`, 메인 작업 트리, Unity 2022.3.62f3 + MCP (`CrimeScene@8d79f934fce3cecd`)
- 입력: `CLAUDE.md`, `Docs/Integration/Integration_2026-09-10_round3.md`
- 브랜치: `fix/round3-standup-cleanup` (origin/main `5dbb098` = PR #61 머지 후 최신에서 분기. 명세의 `f17a2e0` 이후 문서 PR 만 추가됨)
- 이 문서는 PR 에 포함하지 않는다 (브레인 docs PR 몫). 콘솔 원문 보존용.

## 1. 준비·패치 (2-1, 2-2)

- 메인 트리는 `feat/round2-suspect-binding-uifocus` 에 있었고 추적 파일 변경 없음. 미추적 `Docs/Reviews/2026-09-10_Integration_round2.md` 는 origin/main 에 같은 파일이 있어 삭제 후 전환.
- `keen-franklin-417720` diff 적용 → `ChatManager.cs`, `Inter_Manager.cs`, `Inter_UI.cs`, `SuspectEntrance.cs` M 4개, +32/−15. 다른 파일 변경 없음.
- 씬·프리팹·컨트롤러 미변경. 에디터에서 씬을 저장하지 않음 (검증 종료 시 `Main_Scene` dirty=false 확인).

## 2. 컴파일 (2-3)

- `refresh_unity`(force, compile) → error 0. 경고는 MCP 패키지의 `[WebSocket] Unexpected receive error` 1건뿐.
- 도메인 확인: `SuspectEntrance.sitToStandStateName` 필드(기본값 "Sit to Stand", 5개 모델 모두), `Inter_Manager.OnDisable` 존재.

## 3. Play Mode 시나리오 (2-4)

구동 방식은 라운드 2 와 동일 (`Application.runInBackground=true`, 트리거 안 텔레포트, `StartInterrogation()`, `interrogate_Button.onClick.Invoke()`, `inputField.text`+`OnClickSend()`, `CloseButton.onClick.Invoke()`).

| # | 시나리오 | 결과 |
|---|---|---|
| 1 | swan 질문 1회 → 닫기, 0.1s 샘플링 | **통과. `isWalking=true` 첫 샘플 = 닫기 후 2.316s** (기대 ≥1.9s, 계산값 ≈2.27s). 그 전까지 이동량 0.000. 강제 전이·타임아웃 로그 없음 |
| 2 | 패널 직후 입력창 포커스·커서 → 종료 후 잠김·이동 가능 | 통과 (B-2 회귀 없음) |
| 3 | 질문 직후 닫기 → 응답 시각 | 응답 도착 닫기 후 0.192s. 감정 적용 시점(말풍선 연출 뒤)에는 기립 중이라 `착석 상태가 아니어서 감정 애니메이션(panic)을 건너뜁니다`. 종료 후 `bpmText` '69 bpm' 고정(변화 0회) |
| 4 | 종료 후 UIFocus.Count, 심문 중 Play 정지 | Count=0. 정지 시 `[Inter_Manager] 심문 진행 중 비활성화되어 조작 차단을 해제합니다.` 정확히 1회. error 0 |

### 시나리오 1 — 기립 샘플 (Ch22_nonPBR, 닫기 = t0)

```
[R3기립 0.03s] Sitting Idle(T) norm=17.92 isSitting=False isWalking=False moved=0.000 seated=True moving=True
[R3기립 0.23s] Sitting Idle(T) norm=17.98 isSitting=False isWalking=False moved=0.000 seated=True moving=True
[R3기립 0.32s] Sit to Stand norm=0.13 isSitting=False isWalking=False moved=0.000 seated=True moving=True
[R3기립 1.02s] Sit to Stand norm=0.44 isSitting=False isWalking=False moved=0.000 seated=True moving=True
[R3기립 1.92s] Sit to Stand norm=0.85 isSitting=False isWalking=False moved=0.000 seated=True moving=True
[R3기립 2.10s] Sit to Stand(T) norm=0.93 isSitting=False isWalking=False moved=0.000 seated=True moving=True
[R3기립 2.20s] Sit to Stand(T) norm=0.97 isSitting=False isWalking=False moved=0.000 seated=True moving=True
[R3기립 2.30s] Idle norm=0.03 isSitting=False isWalking=False moved=0.000 seated=True moving=True
[R3기립 FIRST isWalking=true] t=2.316s state=Idle(T) normTime=0.03 movedSoFar=0.051
[R3기립 2.40s] Idle(T) norm=0.04 isSitting=False isWalking=True moved=0.290 seated=False moving=True
[R3기립 2.60s] Walking norm=0.28 isSitting=False isWalking=True moved=0.891 seated=False moving=True
[R3기립 3.02s] Walking norm=0.69 isSitting=False isWalking=True moved=2.143 seated=False moving=True
[R3기립 5.00s] Walking norm=2.64 isSitting=False isWalking=True moved=8.099 seated=False moving=True
[R3기립 7.22s] Walking norm=4.79 isSitting=False isWalking=True moved=14.646 seated=False moving=True
[SuspectEntrance] 용의자 퇴장 완료, 상태 초기화
```

(0.1s 간격 전체 74줄 중 발췌. `moved` 는 좌석 기준 누적 이동 거리.) 라운드 2 에서는 0.26s 에 걷기가 시작돼 역재생 중 5.3 유닛을 미끄러졌다. 이번엔 `Sit to Stand` 가 끝나고 `Idle` 로 넘어간 뒤(2.3s) 걷기가 시작되며 그 전 이동량은 0 이다.

### 시나리오 2 — 커서·포커스 (모니터 `[R3검증]` 발췌)

```
[R3검증 24.9s] interrogating=True IsBlocked=True UIFocus=1 cursor=None/True selectUI=False mainPanel=False inputFocused=False ... bound=swan
[R3검증 30.8s] interrogating=True IsBlocked=True UIFocus=1 cursor=None/True selectUI=False mainPanel=True inputFocused=True bpmText='70 bpm' bound=swan
(닫기 후) isInterrogating=False IsBlocked=False isUIActive=False UIFocus.Count=0 cursor=Locked/False prompt=True bound=none
```

`Inter_UI` 의 커서 직접 조작 4줄을 지운 뒤에도 패널 표시 직후 커서 보임·입력창 포커스, 종료 후 커서 잠김·이동 가능. 커서 상태는 `PlayerController.Update` 가 `IsBlocked` 로만 맞춘다.

### 시나리오 3 — 응답 전 닫기 (director, 닫기 = t0)

```
[R3응답 REPLY ARRIVED] t=0.192s after close | bound=indian office woman seated=True moving=True IsTalking=False EmotionIndex=0 bpmText='69 bpm' (at close '69 bpm')
[R3응답 2.0s] bubbles=2 bound=indian office woman seated=True moving=True IsTalking=False emo=0 bpmText='69 bpm'
[R3응답 3.0s] bubbles=2 bound=indian office woman seated=False moving=True IsTalking=False emo=0 bpmText='69 bpm'
[ChatManager] 용의자가 착석 상태가 아니어서 감정 애니메이션(panic)을 건너뜁니다.
[R3응답 6.0s] bubbles=2 bound=indian office woman seated=False moving=True IsTalking=False emo=0 bpmText='69 bpm'
[ChatManager] 용의자 바인딩 해제: director
```

- 응답 말풍선은 0.19s 에 생겼지만 감정 적용은 말풍선 연출 뒤(약 4~5s)라 그 시점엔 기립·퇴장 중 → 새 가드가 건너뜀. `IsTalking/EmotionIndex` 변화 없음 (라운드 2 의 B-3 현상 해소).
- `[R3응답 BPM CHANGED]` 로그 0회 → 종료 후 도착한 응답이 BPM 코루틴을 다시 켜지 않음 (B-4 해소). `bpmPanel` 비활성 유지.
- 해제 후 `EmotionIndex` 0 으로 초기화됨 (라운드 2 관찰 잔존 문제 해소).

### 시나리오 4

```
[Inter_Manager] 심문 진행 중 비활성화되어 조작 차단을 해제합니다.   (Play 정지 시 1회)
```
정지 후 에디트 모드에서 `UIFocus.Count=0`, 씬 dirty=false.

### 콘솔 요약

- error 0. warning 은 기존 스크립트 정보성 로그(`[UI 수사 모드]`, `[인게임 모드]`, `[배치 완료]`, `▶ [심문하기 버튼 클릭]`, `🎉 착석 완료`, Jiho `[fire extinguisher] 아이콘을 찾을 수 없어 기본 상태 유지`) + 위 `[Inter_Manager]` 경고 1회. Jeong 변경분에서 나온 예상 외 warning 없음.
- `[SuspectEntrance] 용의자 퇴장 완료, 상태 초기화` 2회, `기립 전이가 없어` 0회, `기립 전이 대기 시간을 초과` 0회.

## 4. 관찰 사항 / 남은 문제

- **B-5 로드 순서 의존이 간헐적으로 나타남.** 1회차 Play 에서 `StartInterrogation` 호출 전 샘플(약 14s 시점)이 `IsBlocked=True isUIActive=True UIFocus=0 cursor=None/visible` 이었다 (`InterUI` 의 `CanvasMouseController.OnEnable` 이 넣은 `isUIActive=true` 가 남은 상태). 용의자 선택으로 `SuspectUI` 가 꺼지며 `OnDisable` 이 false 로 되돌린 뒤엔 정상. 2회차 Play(아무 조작 없이 1~5s 샘플)는 전부 `IsBlocked=False cursor=Locked`. 라운드 3 변경은 이 경로를 건드리지 않았고(`isUIActive` 대입은 Sleepyeon 스크립트와 `PlayerController.Start` 뿐), 명세 3장대로 Sleepyeon `CanvasMouseController` → `UIFocus` 이관으로 해소할 항목. 첫 진입 시 이동이 안 되는 현상이 재현되면 이 항목을 의심.
- 🟡 이월 b-2 (폴백 조건에서 `sitToStandStateName` 제외), b-6 (비활성 시 코루틴·플래그 정리) 그대로.
- Jiho `[fire extinguisher]` 아이콘 누락 경고 (Jiho 몫).
