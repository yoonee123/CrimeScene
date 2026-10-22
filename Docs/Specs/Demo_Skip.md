---
task: UNITY-248
role: S2
---
# 명세: 시연 영상 녹화 도구 (F8·F9·F10·F11)

- 작성: `[브레인]` 세션, 2026-10-13. **상태: 확정**(⚠ 항목은 제안값)
- Jira **UNITY-248**
- 범위: **서버 `Server/`**(발표 모드 전용 API 셋) + **클라이언트 `Assets/Jeong/Scripts/DemoSkip.cs`**(신규 하나). 씬·프리팹·팀원 폴더·다른 스크립트는 바꾸지 않는다(부착은 통합 몫)
- **`Server/` 동결 해제**: 한지호가 서버 작업을 마쳤다(사용자, 2026-10-13)
- 함께 보는 문서: 시연 대본 `Docs/Planning/시연영상_대본.md`

## 1. 왜 하나

발표는 **시연 영상(약 10분, 로그인 → 엔딩)**으로 한다. 사용자가 원하는 장면(대본):
- 현장 한 곳 조사 → 심문으로
- 용의자 3명에게 **긴장도 낮을 때 / 높을 때** 질문해 답이 달라지는 것
- 국과수 감정
- 같은 3명이 **패닉일 때** 질문 → 지목 → 성공·실패 엔딩

그런데 지금 규칙으로는 녹화가 안 된다:
- **한 용의자에게 첫 질문을 하면 그 사람 질문(8회)을 다 쓰기 전에 다른 용의자로 못 바꾼다**(잠금, 206_server R10)
- 1라운드를 끝내려면 다섯 명 질문 40회를 다 써야 쉬는 시간·국과수가 나온다
- 긴장도를 85·100 으로 올리려면 질문을 여러 번 해야 한다

## 2. 키 (발표 모드일 때만)

| 키 | 하는 일 | 서버 |
|---|---|---|
| **F8** | **지금 용의자 끝내기** — 앉아 있는(또는 잠긴) 용의자의 이번 라운드 남은 질문을 0 으로, 잠금 해제, 평소 돌려보내기 경로로 내보냄 → 다음 용의자를 고를 수 있다. 그걸로 다섯 명이 모두 0 이 되면 평소처럼 라운드가 끝난다 | `POST /api/demo/finish-suspect` |
| **F9** | **지금 단계 끝내기** — **오프닝이면 현장으로**(`GameFlowManager.GoField()`, 서버 호출 없음, 2026-10-20 UNITY-270 F19), 현장이면 현장 끝 → 심문실(`GameFlowManager.GoInterrogation()`, 현장 타이머가 있으면 그 종료 경로와 같게). 심문 1라운드면 라운드 끝 → **쉬는 시간 + 국과수 감정**, 2라운드면 → **final(지목)**. 용의자가 앉아 있으면 먼저 내보낸다 | `POST /api/demo/end-round` |
| **F10** | 앉아 있는 용의자 **긴장도 = 85**(⚠1) — '불안' 밴드, 비밀이 샐 확률 약 60% | `POST /api/demo/tension` |
| **F11** | 앉아 있는 용의자 **긴장도 = 100**(⚠1) — '극도 불안(패닉)', 샐 확률 80% | `POST /api/demo/tension` |

- 그 밖의 단계(쉬는 시간·final 등 — 오프닝은 2026-10-20 부터 F9 → 현장)에서는 해당 키가 아무것도 안 함(로그 한 줄)
- F10·F11 은 용의자가 **앉아 있을 때만**. 결과 긴장도로 `Inter_UI.UpdateBPM(tension)` — 심전도 판이 바로 바뀐다
- 라운드가 바뀌면 `RoundState.Instance.Refresh()` → `OnPhaseChanged` → `RoundBreakPanel` 이 평소처럼 쉬는 시간(또는 final) 화면을 연다. **평소 마지막 질문으로 라운드가 끝났을 때와 화면이 같아야 한다**
- 남은 질문 표시·용의자 선택 창 회색 처리 등은 평소 질문 응답 뒤 갱신하는 것과 같은 경로로 갱신(그 경로를 찾아 그대로 부른다)
- 연타 방지: 요청이 진행 중이면 다음 키 무시. 실패는 경고 로그 한 줄, 게임은 멈추지 않는다

## 3. 서버 — `/api/demo/*`

- **환경변수 `DEMO_MODE` 가 `1` 일 때만 라우트를 등록**한다(아니면 404). 기동 로그 `[demo] 발표 모드 켜짐`
- 다른 게임 API 와 같이 인증 없음
- **기존 엔드포인트·상태 규칙은 바꾸지 않는다.** 라운드 종료(R3)·감정·잠금 해제 로직은 기존 코드를 재사용한다. 함수로 묶여 있지 않으면 **동작을 바꾸지 않는 범위에서** 공용 함수로 빼서 `/api/chat` 과 함께 쓴다(리팩터링 범위를 보고서에 적는다)
- 대화 기록·비밀 누설 기록은 건드리지 않는다

| 엔드포인트 | 입력 | 동작 | 응답 |
|---|---|---|---|
| `POST /api/demo/finish-suspect` | `{suspect_id}` | `phase == interrogating` 이 아니면 409 `ROUND_NOT_INTERROGATING`. 그 용의자 `questions_left = 0`·`session_active = false`·잠금 해제. 다섯 명 모두 0 이면 R3 전환(1R → `break`+감정, 2R → `final`) — 1라운드 마지막이 될 수 있으면 평소처럼 감정 대상 목록을 쓰기 큐 밖에서 미리 읽는다 | `GET /api/round` 모양 + `round_ended` |
| `POST /api/demo/end-round` | — | 409 조건 같음. 다섯 명 `questions_left = 0`·`session_active = false`·잠금 해제 → R3 전환 | `GET /api/round` 모양 + `round_ended: true` |
| `POST /api/demo/tension` | `{suspect_id, tension}` | `phase == interrogating` 일 때만(아니면 409). 그 용의자 `tension` 을 0~100 으로 잘라 대입. `session_start_tension`(바닥)·질문 수는 그대로 | `{success, suspect_id, tension, bpm}` (bpm 은 기존 곡선 함수) |

- 없는 `suspect_id` 는 400(기존 에러 형식)
- 테스트(`node --test`): ① `DEMO_MODE` 없으면 세 라우트 404 ② finish-suspect → 그 용의자만 0·잠금 해제, 다른 용의자에게 질문 가능 ③ finish-suspect 로 다섯 번째가 0 이 되면 1R → `break`+감정 ④ end-round 1R → `break`+감정(획득한 감정 대상만) ⑤ end-round 2R → `final`, 감정 없음 ⑥ `break` 에서 세 라우트 → 409 ⑦ tension → 값 대입·bpm 응답, 다음 `/api/chat` 의 누설 주사위가 새 긴장도로 굴러감(가짜 random 주입으로) ⑧ 이후 `/api/round/next` 정상 ⑨ 기존 테스트 전부 통과

## 4. 클라이언트 — 신규 `DemoSkip`

- `Assets/Jeong/Scripts/DemoSkip.cs`, 항상 켜진 `GameManager` 에 붙인다(통합)
- 인스펙터: `public bool demoMode = false`(⚠2), 키 4개 `KeyCode`(기본 F8·F9·F10·F11), `public int highTension = 85`, `public int panicTension = 100`(⚠1), `public bool showHint = false`(⚠3 — 켜면 화면 구석에 "발표 모드 · F8 용의자 끝 · F9 단계 끝 · F10 긴장↑ · F11 패닉")
- `demoMode` 가 꺼져 있으면 `Update` 에서 바로 return
- 지금 앉은/잠긴 용의자 id 는 기존 스크립트(`Inter_Manager`·`ChatManager`·`RoundState.LockedSuspectId` 등)에서 읽는다. 공개된 값이 없으면 **만들지 말고** 보고서에 적고, 읽을 수 있는 다른 공개 값으로 대신한다
- 서버 주소·요청 방식은 `RoundState` 가 쓰는 것과 같은 방식(같은 기본 URL 설정)
- 다른 스크립트(팀원 폴더 포함)는 고치지 않는다

## 5. 테스트

- 서버: 3장 테스트
- 클라이언트: `Assets/Jeong` 에 테스트 어셈블리가 없다 — 배치모드 컴파일 `error CS` 0, 2장 표를 시나리오로 옮겨 코드 위치 표시

## 6. 통합 확인 (통합 몫)

- 로컬 또는 EC2 서버를 `DEMO_MODE=1` 로(EC2 면 녹화가 끝나면 끈다), `GameManager` 에 `DemoSkip` 부착(`demoMode` 는 녹화 때만 켬 — 2026-10-22 부터는 발표 빌드를 위해 켠 채 둔다, 7장 ⚠2)
- Play: 대본 순서대로 — 1R 용의자 A 질문 → F10 → 질문 → F8 → 용의자 B 선택 가능 / F9 → 쉬는 시간·국과수 / 2R → F11 → 질문 → F9 → 지목 / 현장에서 F9 → 심문실 / `demoMode` 끄면 키 무반응 / 콘솔 에러 0
- 확인 뒤 서버 상태를 다시 하기로 되돌린다

## 7. ⚠ 확인 필요

- **⚠1 85·100** — 대본의 '높을 때'·'패닉'. 녹화하며 바꿀 수 있게 인스펙터 값
- **⚠2 `demoMode` 켜는 방법** — 인스펙터 체크(녹화 때만). 실행 인자(`-demo`)도 원하면 통합 때 사용자에게 묻는다
  - **발표 빌드는 `demoMode` 를 켠 값으로 빌드한다**(사용자 결정 2026-10-22, PR #603 — 코드 변경 없이 `Main_Scene` `GameManager` 의 인스펙터 값). 켠 값은 main 에 그대로 둔다. `showHint` 는 끔. 빌드 설정은 `201_common.md` 1-1
- **⚠3 안내 글자** — 기본 끔(영상에 안 나오게)
