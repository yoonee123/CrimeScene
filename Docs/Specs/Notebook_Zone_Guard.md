---
task: UNITY-252
role: S2
---
# 명세: 수첩 토글 — 구역 전환 때 닫기 · 허용 구역에서만 Tab

- 작성: `[브레인]` 세션, 2026-10-13. **상태: 확정**(⚠ 항목은 제안값)
- Jira **UNITY-252**
- 범위: 기존 **`Assets/Jeong/Scripts/NotebookToggle.cs`** 수정만. 김서연 `NotebookManager`(Assets/Sleepyeon)·씬·프리팹은 바꾸지 않는다
- 병렬: UNITY-97·250·251 과 파일이 겹치지 않는다

## 1. 왜 하나

1. **구역이 바뀔 때 수첩이 열려 있으면 새 플레이어가 막힌다.** `GameFlowManager.RequestZone` 이 `UIFocus.ReleaseAll()` 로 차단을 풀어도, 패널이 열린 채라 다음 프레임 `NotebookToggle.SyncFocus` 가 차단을 다시 잡는다. `Game_Flow_Manager.md` 9장 5번에 미결로 남아 있던 것이다(권고: 닫는다). UNITY-97 의 현장 시간 소진·현장 출구, UNITY-248 의 F9 로 **수첩을 연 채 전환되는 길이 실제로 생겼다**(S2 UNITY-97 보고)
2. **엔딩 영상 중에도 Tab 으로 수첩이 열린다**(S3 UNITY-249 F4). `NotebookToggle` 이 지금 구역을 보지 않는다

## 2. 동작

- **구역 전환 때 닫기**: `GameFlowManager.Instance` 가 있으면 `OnZoneChanged` 를 구독한다(`OnEnable`/`OnDisable`, 관리자가 늦게 깨어나면 `Update` 에서 지연 구독 — 다른 Jeong 스크립트와 같은 방식). 전환이 오면 패널이 열려 있을 때 **소리 없이 닫고**(`Start` 의 `closeOnStart` 와 같은 방식 — `notebookPanel.SetActive(false)`) 자기 차단을 푼다
- **허용 구역에서만 Tab**: `[SerializeField] GameZone[] allowedZones = { GameZone.Field, GameZone.Interrogation }` ⚠1. 관리자가 있고 `Current` 가 목록에 없으면 토글 키를 무시한다. 이미 열린 패널을 닫는 Tab 은 언제나 받는다(갇히지 않게)
- **관리자가 없는 씬**(팀원 연습 씬 등)은 지금 동작 그대로 — 어디서나 Tab
- 그 밖(입력창 중 무시, ESC 차단, `SyncFocus`)은 바꾸지 않는다

## 3. 통합 몫

- 코드만이라 씬 연결 없음(기존 컴포넌트에 필드 하나가 기본값으로 생긴다)
- **Play 확인**: ① 현장에서 수첩을 연 채 `검증: Interrogation 으로` → 수첩이 닫히고 심문실에서 바로 시선·이동이 된다 ② 엔딩·오프닝에서 Tab 무반응 ③ 현장·심문실에서 Tab 평소대로 ④ 콘솔 에러 0

## 4. 테스트

- 배치모드 컴파일 `error CS` 0, 2장을 시나리오 표로 옮겨 코드 위치를 적는다(보고서)

## 5. ⚠ 확인 필요

- **⚠1 허용 구역 Field·Interrogation** — 오프닝(사무실)에서도 수첩을 열게 할지는 사용자가 원하면 인스펙터에 `Opening` 을 더한다
