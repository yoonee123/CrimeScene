# 통합 보고: 발표 빌드 (발표 모드 켬·16:9 고정·빌드로 5분 시연 확인)

- 작성: `[통합]` 세션, 2026-10-22
- 입력: `Integration/Integration_2026-10-22_PresentationBuild.md`
- 결과: PR #603 `[Design] 발표 빌드 — 발표 모드 켬·16:9 고정` — 사용자가 직접 머지(2026-10-22 09:57 KST, 머지 커밋 `f9f67b3`). 작업 id 없음(값 통합), 작업 상태 전이 없음

## 1. 착수

| 항목 | 값 |
|---|---|
| 메인 트리 | `main` `af33c6a` → `git pull --ff-only` `a0257c3` → `feat/presentation-build`. 원래 잡음 셋(MCP 두 줄·`wallet_01.mat`·`ProjectSettings.asset` 줄 끝)만 있음 |
| 에디터 | 세션 시작 때 Unity 가 꺼져 있어 사용자에게 요청 → UnityMCP 인스턴스 `CrimeScene@8d79f934fce3cecd` 지정. 컴파일 에러 0 |

## 2. 값 (지시서 2장)

| 곳 | 전 | 후 | 비고 |
|---|---|---|---|
| `Main_Scene` `GameManager` `DemoSkip.demoMode` | 끔 | **켬** | 에디터(`SerializedObject`)로 바꾸고 씬 저장 |
| `DemoSkip.showHint` | 끔 | 끔 | 확인만 |
| Fullscreen Mode | Fullscreen Window | 그대로 | |
| Default Is Native Resolution | 켬 | **끔** | 켜 두면 기본 해상도가 쓰이지 않는다 |
| Default Screen Width × Height | 1024×768 | **1920×1080** | |
| Supported Aspect Ratios | 전부 켬(읽은 값) | 바꾸지 않음 | Unity 2022.3 Standalone 에서는 직렬화되지 않는 항목(`ProjectSettings.asset` 에 줄이 없고 `SetAspectRatio` 가 저장되지 않음). 16:9 고정은 1920×1080·네이티브 끔으로 한다 |
| Allow downloads over HTTP | Always allowed | 그대로 | |
| Build Settings | 0 `Assets/Jiho/Login.unity` · 1 `Assets/Main/Main_Scene.unity`, StandaloneWindows64, Development 끔 | 그대로 | |

커밋 `f61c51c` 은 두 파일 8줄뿐이다(`demoMode` 한 줄 + 해상도 세 줄). 씬 저장 때 생긴 잡음(스크롤바 `m_Size`·`m_Value`, 프리팹 인스턴스의 URP `UniversalAdditionalLightData` 셋)은 hunk 를 골라 `git apply --cached` 로 뺐다.

## 3. 빌드

| 항목 | 값 |
|---|---|
| 경로 | `C:/Unity/Builds/CrimeScene_Presentation_1027/CrimeScene.exe`(저장소 밖, 커밋 안 함) |
| 결과 | `Build Finished, Result: Success.` — 에디터 로그 `error CS`·빌드 에러 0 |
| 크기 | 폴더 전체 **1,763.6 MB**(텍스처 1.5 GB 89%, 메시 151 MB, 소리 20 MB) |
| 실행 로그 | `%USERPROFILE%/AppData/LocalLow/DefaultCompany/My project/Player.log`(회사·제품 이름이 기본값 `DefaultCompany`·`My project` 그대로) |
| 빌드 뒤 잡음 | `Assets/etc/Settings/URP-Balanced·HighFidelity·Performant.asset`(셰이더 사전 필터 값), `ProjectSettings/BurstAotSettings_StandaloneWindows.json`·`CommonBurstAotSettings.json` — 커밋하지 않고 `git restore` |

## 4. 빌드로 확인 (2층)

사용자 선택으로 통합이 화면 조작(computer use)으로 빌드를 돌리고 사용자가 화면을 함께 봤다. 줄기는 `Planning/발표_라이브시연_5분.md` 2장.

| 장면 | 결과 |
|---|---|
| 로그인 → GUEST | ✅ 16:9(이 PC 모니터 16:10 — 위아래 검은 띠), 글자 잘림 없음 |
| 오프닝 → F9 | ✅ 현장으로 |
| 현장 안내 대사 | ✅ 대사 끝까지 기다림 |
| 짐 보관소 | △ 타이머 02:00 표시 ✅, **소화기만 주움**(「소화기」 확보). 캐리어·유리 조각·휴대폰은 화면 조작의 마우스 시점 맞추기가 거칠어 시간 안에 못 했다 — 게임 결함이 아니라 조작 도구 한계. 대본 3장대로 F9 |
| F9 → 심문실 | ✅ 심문 안내 창 → 의자 E → 용의자 선택 창 |
| 장심사 Q1·F10·Q2 | ✅ Q1 답, F10 → 긴장도 85(bpm 140), Q2 에서 **누설**("무언가 숨기던 것을 흘린 것 같다") |
| F9 → 쉬는 시간·국과수 | ✅ 기록 창에 소화기 감정 표시 |
| 2라운드 한미녀 F11·Q3 | ✅ F11 → 긴장도 100(bpm 145), Q3 답(유리 조각이 없어 증거 제시 없이 질문만) |
| F9 → 지목 → 한미녀 | ✅ `[RoundBreakPanel] 지목 beautiful -> 정답` |
| 성공 영상 | ✅ 재생·소리, 건너뛰기 구간 적용(`영상 구간 건너뛰기 3.45s -> 6.35s`) |
| 영상 끝 | ✅ 로그인 화면 |

- **걸린 시간: 약 8분**(09:47:38 GUEST ~ 09:55:35 로그인 화면). 화면 조작의 지연(현장에서 시점 맞추기 약 2분, Claude 창이 게임 위를 덮어 클릭이 막힌 일 두 번)이 들어 있다. 사람이 대본대로 하면 5분 안팎으로 보인다 — 실측은 아니다
- **Player.log**: 106줄, `Exception` 0, 에러 0. API 응답 `success:true` 5건·`success:false` 0. 경고 1건 — `First video frame not zero: 2 (0.080000s). Result may be out of sync`(엔딩 영상 음원 첫 프레임이 0.08초 늦음, 재생 화면·소리에 문제는 보이지 않았다)
- 확인 중 일: 게임 창을 앞으로 가져오려고 `open_application` 을 부르자 빌드가 **하나 더 실행**됐다(로그인 화면, 서버 호출 없음) — 바로 닫았다

## 5. 3층 (사용자)

같은 빌드를 함께 본 사용자에게 셋을 물었다.

| 항목 | 답 |
|---|---|
| 소리(배경음·영상 소리) | 괜찮음 |
| 글자 크기(채팅·안내·타이머) | 괜찮음 |
| 속도(AI 답 시간·장면 전환) | 괜찮음 |

## 6. 실서버

- 확인 전: pm2 `crime-server` online(가동 42시간 — 10-20 발표 모드 기동 그대로), 로그에 `[demo]` 줄 — 발표 모드 켜짐. **끄지 않았다**
- 사용자에게 "다른 사람이 쓰는 중인지" 물어 "아무도 안 씀" 을 받은 뒤 확인했다
- 확인 뒤 GUEST 로 새 게임 시작 → 서버 로그 `[reset]` 다섯 명·`[inventory] 획득 목록 초기화` → 빌드 종료. 실서버는 새 게임 상태

## 7. 정리

- 머지 뒤 메인 트리: 씬·빌드 잡음 `git restore` → `git switch main` → `git pull --ff-only`(`f9f67b3`) → 에디터 `AssetDatabase.Refresh`, `Main_Scene` dirty 아님·1920×1080 확인
- 로컬 `feat/presentation-build` 삭제. 원격 `feat/presentation-build` 은 사용자가 브랜치를 남긴 채 머지해 이 보고서 브랜치에서 지웠다
- 작업 트리는 원래 잡음 셋만(MCP 두 줄·`wallet_01.mat`)

## 문서 영향

- `201_common.md` 1-1 **발표 빌드 만드는 법** 새 절 — 발표 모드·해상도·HTTP·빌드 경로·Player.log·빌드 뒤 잡음 (이 PR 에서 고침)
- `Specs/Demo_Skip.md` 7장 ⚠2·6장 — "발표 빌드는 `demoMode` 켠 값, main 에 그대로" (이 PR 에서 고침)
- `Planning/발표_라이브시연_5분.md` — 고치지 않음(브레인 몫). 참고: 1장 3번 "16:9 전체 화면" 은 16:10 모니터에서 띠가 생긴다는 점, 3장 "F9 가 안 먹는다" 는 빌드가 발표 모드로 빌드됐다(이 PR)는 점을 브레인이 반영할지 정한다
- `Planning/남은작업_2026-10-27.md` — 브레인 몫(발표 빌드 완료)
