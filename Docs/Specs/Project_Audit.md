---
task: UNITY-256
role: S2
---
# 명세: 프로젝트 정리 조사 — 안 쓰는 스크립트·씬·메인 씬 오브젝트, 성능 점검

- 작성: `[브레인]` 세션, 2026-10-14. **상태: 확정**
- Jira **UNITY-256**
- 범위: **조사만 한다. 아무것도 지우거나 고치지 않는다.** 산출은 감사 도구(에디터 전용 스크립트) `Assets/Jeong/Editor/ProjectAudit.cs` 와 보고서 `Docs/Reviews/2026-10-14_S2_ProjectAudit.md`
- 팀원 폴더(`Assets/Jiho`·`Sleepyeon`·`Yeonju`)·`Assets/Main`·seo 팩은 **읽기만**
- 병렬: 다른 작업과 파일이 겹치지 않는다(새 에디터 스크립트 하나)

## 1. 왜 하나

사용자 요청(2026-10-14): "팀원 폴더고 내 폴더고 상관없이 안 쓰는 폴더나 오브젝트들 다 정리하고 싶다" + 최적화. 지우는 일은 되돌리기 어렵고 팀원이 지금 방을 꾸미는 중이라 **두 단계**로 한다.
1. **이 작업 — 조사**: 후보 목록과 근거·위험도
2. 나중 — 사용자가 고른 것만 지우기. 통합들이 끝난 뒤, 관통 QA 전에 한 번에. 팀원 폴더는 그 팀원에게 알린 뒤(바인딩 3-1), 담당자별 PR

## 2. 확정 결정 (2026-10-14 사용자)

- 조사 범위: **① 안 쓰는 스크립트·씬 ② 메인 씬의 안 쓰는 오브젝트 ③ 성능 점검**. 안 쓰는 에셋 파일(그림·소리·모델) 전수 조사는 **범위 밖**(사용자가 고르지 않음)
- 지우는 시점: 통합들이 끝난 뒤, 관통 QA 전

## 3. 감사 도구 `ProjectAudit` (에디터 전용)

- `Assets/Jeong/Editor/ProjectAudit.cs`, 메뉴 `Tools/CrimeScene/Project Audit` + 배치모드 진입점 `ProjectAudit.RunBatch`(`-executeMethod`). 결과를 보고서 표에 넣을 수 있게 Markdown(또는 CSV)으로 `Temp/ProjectAudit/` 에 쓴다
- **씬·프리팹 내용을 텍스트로 판단하지 않는다**(규약 5장 — 프리팹 인스턴스 속 컴포넌트는 씬 파일에 안 보인다). 반드시 `AssetDatabase`·`EditorSceneManager.OpenScene` 으로 연다
- 읽기만 한다: 씬을 열어도 **저장하지 않는다**(`OpenScene` 후 변경 0, 끝나면 닫기)

### 3-1. 스크립트

- 대상: `Assets/` 아래 프로젝트 스크립트(`.cs`). 서드파티(`Assets/Assets/seo/`, `Assets/etc/`, TextMeshPro 등)는 **따로 묶어 개수만**
- 쓰임 판정(셋 중 하나라도면 "쓰임"):
  - **빌드 경로**: 빌드 씬(`EditorBuildSettings` — `Login`·`Main_Scene`)과 `Resources/` 아래 에셋의 `GetDependencies(…, recursive: true)` 에 그 스크립트가 들어 있다
  - **코드 참조**: 다른 스크립트가 그 타입 이름을 쓴다(단어 경계 검색 — `AddComponent<T>`·`FindObjectOfType<T>`·`GetComponent<T>`·필드 타입 등). 자기 파일 안은 빼고
  - **에디터 전용**: `Editor/` 폴더·`UnityEditor` 전용
- 결과 분류: **A 빌드에서 쓰임** / **B 빌드 밖에서만 쓰임**(테스트 씬·연습 씬·안 쓰는 프리팹에만 붙음 — 어디에 붙었는지 적기) / **C 어디에도 안 붙고 코드 참조도 없음**(후보) / **D 중복 의심**(같은 역할 — 문서에 이미 적힌 `AudioSystem`↔`AudioManager`, `PhoneSequence`↔`PhoneTrigger`, `ConsoleToUI`, `Stopwatch` 등)
- 각 줄: 경로·담당(폴더로)·분류·근거(빌드 경로 참조 수, 코드 참조 파일, 붙은 곳)

### 3-2. 씬

- 모든 `.unity`: 빌드 목록 여부, 담당, 마지막 커밋 날짜·사람(`git log -1`), 그 씬에만 쓰이는 스크립트 수
- 용도 메모: 연습 씬(`Assets/Jeong/Scenes/FieldPractice/` 와 팀원이 옮겨 쓰는 사본)은 **팀원 방 작업이 끝날 때까지 필요** — 후보여도 "보류" 로 표시

### 3-3. 메인 씬 오브젝트 (`Assets/Main/Main_Scene.unity` 를 배치모드로 연다)

- **꺼진 채 저장된 오브젝트**(`activeSelf == false`, 루트부터) 중:
  - `GameFlowManager.zones` 의 roots·player 인 것 → 쓰임(구역 전환이 켠다)
  - 씬 안 어떤 컴포넌트의 직렬화 참조(`SerializedObject` 의 ObjectReference 전부 — UnityEvent 대상 포함)가 그 오브젝트나 그 자식을 가리키면 → 쓰임(코드가 켤 수 있다)
  - 둘 다 아니면 → **후보**(경로·자식 수·붙은 스크립트)
- **Missing Script** 컴포넌트, **꺼진 컴포넌트**(enabled=false) 목록
- 같은 종류가 여럿: `EventSystem`·`AudioListener`·`Camera(MainCamera 태그)`·`GameFlowManager` 등 — 개수와 경로
- 프리팹 인스턴스 루트는 프리팹 이름도 같이(팀원 프리팹이면 담당 표시)

### 3-4. 성능 점검 (정적 — 실행 중 측정은 관통 QA 때)

- **텍스처**(빌드 경로에 들어가는 것): 파일 크기·해상도·최대 크기·압축·밉맵·Read/Write. 표시: 4096 이상, 비압축, 10 MB 넘는 파일, 2의 거듭제곱 아님 — 크기순 상위 30
- **오디오**: 길이·크기·Load Type·압축 — 큰 순 상위 15, 긴 배경음이 Decompress On Load 이면 표시
- **메시**: 정점 수 상위 20(빌드 경로)
- **메인 씬**: 실시간 조명 수·그림자 켠 조명 수(종류별), 반사 프로브, `Canvas` 수(Overlay/Camera/World), 카메라 수, 후처리 Volume 수, Static 이 꺼진 정적으로 보이는 큰 메시(참고)
- **빌드 크기 추정**: 빌드 경로 에셋 크기 합(종류별)
- 각 항목에 **권장 조치 한 줄**(예: "최대 크기 2048 로", "Compressed In Memory") — 고치지는 않는다

## 4. 보고서 `Docs/Reviews/2026-10-14_S2_ProjectAudit.md`

1. 요약: 후보 수(담당자별), 성능 주의 상위 5
2. 3-1~3-4 표(담당자별로 묶기)
3. **위험도**: 확실(근거 셋 다 0) / 확인 필요(코드에서 문자열로 부를 수 있음·리플렉션·`Resources.Load` 이름·씬 이름 문자열 등) / 보류(연습 씬·진행 중 작업)
4. 지우기 단계에 넘길 것: 담당자별 PR 묶음 제안, 팀원에게 알릴 목록, 메인 씬 오브젝트는 통합(에디터)이 지운다는 점
5. 도구 사용법(다시 돌리는 명령) — 지우기 직전에 최신 main 으로 다시 돌린다

## 5. 테스트

- 배치모드 실행 전에 **`Get-PSDrive C` 로 여유 공간 확인**(10 GB 미만이면 멈추고 보고 — 2026-10-14 디스크 사고). 첫 임포트가 약 3.5 GB
- `Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -executeMethod ProjectAudit.RunBatch -logFile <로그>` → 종료 코드 0, `error CS` 0, 결과 파일 생성
- **실행 뒤 `git status` 가 깨끗한지**(씬·프리팹·`.meta` 가 바뀌지 않았는지 — 바뀌었으면 도구가 저장한 것이므로 결함)
- 표본 검증: 후보 C 중 3개를 골라 코드 검색으로 정말 참조가 없는지 손으로 확인해 보고서에 적는다
