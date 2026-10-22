# 통합 지시: 발표 빌드 (발표 모드 켠 값·16:9 고정·빌드에서 5분 시연 확인)

- 대상 브랜치: **`feat/presentation-build`** — 이 세션이 `origin/main` 에서 만든다. 코드 없이 씬·플레이어 설정 값만
- 작성: `[브레인] 발표 마감 (10-20 인계)`, 2026-10-22
- 사용자 결정(2026-10-22): **"발표 빌드는 `Main_Scene` 의 `DemoSkip.demoMode` 를 켠 값으로 빌드하자(코드 변경 없이)"**. 발표 때는 빌드로 직접 5분 플레이한다 — 대본 `Planning/발표_라이브시연_5분.md`. 해상도 16:9 고정(결정 기록 10-13)
- 성격: 메인 트리에서, UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인(세션에 Unity 도구가 안 붙었으면 `http://127.0.0.1:8080/mcp` 에 JSON-RPC 직접 — 메모리 `unity-mcp-curl-fallback`. 에디터가 꺼져 있으면 사용자에게 켜 달라고 한다). **빌드 프리즈 — 코드는 바꾸지 않는다**
- Jira 는 갱신하지 않는다(사용자 요청 때만)

## 0. 묶음 표

| 작업 | PR | 브랜치 | 검증 head | 상태 | S3 보고 | 합류 |
|---|---|---|---|---|---|---|
| 발표 빌드 값(코드 없음) | 이 통합 PR | `feat/presentation-build` | — | 이 통합 | — (값만) | 이 통합 |

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — 에디터로만. `GameManager` 의 `DemoSkip.demoMode` 켬, `showHint` 끔(그대로 꺼져 있으면 그대로)
- `ProjectSettings/ProjectSettings.asset` — 에디터(Player Settings)로만. 2장 표의 값
- 빌드 결과물은 **저장소 밖** `C:/Unity/Builds/CrimeScene_Presentation_1027/`(없으면 만든다) — 커밋하지 않는다
- `Docs/Reviews/2026-10-22_Integration_PresentationBuild.md` + 정본 반영(`201_common.md` 빌드·실행 방법 한 절, `Specs/Demo_Skip.md` "발표 빌드는 demoMode 켠 값"). **`Planning/*` 는 고치지 않는다**(브레인 몫)

## 1. 브레인 판단

- 발표 모드를 켠 값은 **main 에 그대로 남긴다** — 발표용 프로젝트라 따로 되돌리지 않는다. 서버 쪽 키(심문실 F9·F8·F10·F11)는 서버 `DEMO_MODE=1` 일 때만 동작하므로, 서버 발표 모드를 끄면 오프닝·현장 F9 만 남는다. 발표 뒤 되돌릴지는 체크리스트 D 에 적는다(브레인)
- 실서버 발표 모드는 **켜진 채**(2026-10-20 14:53~) 둔다 — 끄지 않는다

## 2. 값

| 곳 | 값 |
|---|---|
| `Main_Scene` `GameManager` `DemoSkip.demoMode` | 끔 → **켬** |
| `DemoSkip.showHint` | 끔(확인만) |
| Player › Resolution | Fullscreen Mode **Fullscreen Window**, Default 1920×1080, Supported Aspect Ratios **16:9 만** 켬 — 지금 값을 먼저 기록하고 다른 것만 바꾼다 |
| Player › Other › **Allow downloads over HTTP** | 서버가 `http://15.165.65.99:3000` 이다. 빌드에서 HTTP 가 막히면 모든 API 가 실패한다 — **Always allowed** 인지 확인(아니면 바꾼다) |
| Build Settings | 씬 0 `Assets/Jiho/Login.unity`, 1 `Assets/Main/Main_Scene.unity`(지금 값 확인), Windows x86_64, **Development Build 끔** |

## 3. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗(MCP 두 줄·`wallet_01.mat`·`ProjectSettings.asset` 줄 끝 잡음은 원래 것 — 커밋하지 않는다) → `git pull --ff-only origin main` → `git switch -c feat/presentation-build`
2. 에디터 컴파일 에러 0 → 2장 값 → 씬 저장
3. **빌드** → 2장 경로. 빌드 로그 에러 0, 크기 기록
4. **빌드로 확인(2층)** — 빌드 exe 를 띄워(사용자가 띄워도 된다) `Planning/발표_라이브시연_5분.md` 2장 줄기를 처음부터 끝까지: GUEST → 오프닝 F9 → 현장 안내 → 짐 보관소 셋 → F9 → 장심사 Q1·F10·Q2 → F9 → 감정 보고서 → 2라운드 → 한미녀 F11·유리 조각 Q3 → F9 → 한미녀 지목 → 성공 영상(건너뛰기 구간 확인) → 로그인 화면. 볼 것: 16:9 전체 화면, 글자 잘림 없음, 영상 재생·소리, 모든 API 성공, F9~F11. 빌드 로그(`%USERPROFILE%/AppData/LocalLow/<회사>/<제품>/Player.log`)의 에러 수. 걸린 시간을 재서 보고서에(목표 5분)
5. **3층(사용자)** — 같은 빌드로 사용자가 직접 한 번: 발표 PC 에서의 느낌(속도·소리·글자 크기). 3개 안팎만 묻는다
6. 실서버는 확인이 끝나면 **새 게임(GUEST)으로 초기화**해 둔다(다른 사람이 쓰는 중인지 먼저 묻는다)
7. 커밋 `[Design] 발표 빌드 — 발표 모드 켬·16:9 고정`(잡음은 걸러 `git apply --cached`), PR `--base main` — `Assets/Main`·`ProjectSettings` 라 **사용자 직접 머지**
8. 사용자 머지 뒤 `git switch main` → pull → 보고서 docs PR(정본 반영, 브레인이 머지) → 브레인에 한 줄(빌드 경로·크기·시연 시간·에러 수)

## 4. 문서 영향 (보고서 끝 `## 문서 영향`)

- 예상: `201_common.md`(발표 빌드 만드는 법·경로·설정), `Specs/Demo_Skip.md`(발표 빌드는 `demoMode` 켬)
