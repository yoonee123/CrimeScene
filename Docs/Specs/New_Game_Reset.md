---
task: UNITY-263
role: S2
integration_group: sound-leak
---
# 명세: 새 게임 시작 때 서버 상태 비우기 — 로그인·GUEST 뒤 초기화

- 작성: `[브레인]` 세션, 2026-10-16. **상태: 확정**(⚠ 항목은 제안값)
- Jira **UNITY-263**
- 범위: **S2 는 `Assets/Jeong/` 만** — 수정 `LoginSceneLoader.cs`·`GuestLogin.cs`, 신규 도우미 하나(4장). **`GameRestart.cs` 는 바꾸지 않는다**(리팩터링 금지 — 같은 순서를 도우미로 따로 둔다). 씬(`Login.unity` 는 한지호 폴더)·프리팹·팀원 폴더(`AuthManager` 포함)·`Server/` 는 건드리지 않는다
- 병렬: UNITY-261(사운드)·UNITY-262(누설 연출)와 파일이 겹치지 않는다. 같은 통합으로 묶는다(`integration_group: sound-leak`)

## 1. 왜 하나

흐름 플레이(2026-10-16, `Reviews/2026-10-16_FlowPlaythrough.md` F2): GUEST 로 새로 시작했는데 서버에 앞 플레이의 획득 기록(6개)이 남아 있어 짐 보관소에 주울 증거가 없었다. 서버 상태(획득 목록·라운드·질문 수·긴장도·대화·비밀·지목·감정)는 하나뿐(전역)이고, 지금은 게임 안 [처음부터 다시](`GameRestart`)만 비운다. 녹화·시연 직전에 깜빡하면 증거를 주운 채로 시작한다. 사용자 결정(2026-10-16): **새 게임을 시작할 때 서버도 비운다.**

## 2. 확정 결정 (2026-10-16)

| 항목 | 결정 |
|---|---|
| 언제 | **로그인 성공(`LoginSceneLoader` 가 토큰을 알아챈 뒤) · GUEST 버튼** 뒤, `Main_Scene` 을 부르기 **직전** |
| 무엇 | `GameRestart` 와 같은 두 API, 같은 순서 — 용의자 5명 `POST /api/reset-tension`(`{"suspect_id": …}`) → `POST /api/inventory/reset`. 씬 다시 부르기는 필요 없다(곧 `Main_Scene` 을 처음 부른다) |
| 기다리기 | 초기화가 끝난 뒤 씬을 부른다(메인 씬의 `RoundState`·`EvidenceState` 가 옛 상태를 받지 않게) |
| 실패하면 | **그래도 시작한다** ⚠ — 경고 로그 + 안내 한 줄을 잠깐 보이고 씬을 부른다(서버가 아예 죽었으면 게임도 어차피 안 된다. 일부만 실패해도 게임 안 [처음부터 다시]로 다시 비울 수 있다) |
| 진행 중 | 로그인·GUEST 버튼을 잠근다(연타·중복 로드 방지). 안내 문구 `새 사건을 준비하는 중…` ⚠ |
| 하지 않는 때 | 에디터에서 `Main_Scene` 을 바로 Play(로그인을 거치지 않음) — 지금처럼 비우지 않는다 |
| 서버 주소 | 인스펙터 `serverBaseUrl`(기본 `http://15.165.65.99:3000` — `GameRestart` 와 같은 값). 용의자 id 5개도 인스펙터(기본 `beautiful, director, reporter, screening, swan`) |

## 3. 알고 하는 것

- **서버 상태는 전역이다** — 로그인하면 **다른 사람이 같은 서버에서 하던 게임도 비워진다.** 팀원이 동시에 시험하면 서로 지운다(지금 [처음부터 다시]도 같다). 사용자별 분리(#485 `save_id`)는 게임 엔진에 아직 적용되지 않았다 — 발표 뒤
- 로그인 응답 대기(`delayAfterSuccess` 1초) 동안 초기화를 함께 돌려도 된다 — 순서·시간은 S2 판단, 보고서에

## 4. 구현

- 신규 `Assets/Jeong/Scripts/ServerGameReset.cs` — 정적 도우미 또는 작은 컴포넌트(S2 판단). 코루틴 하나: 용의자 5명 `reset-tension` → `inventory/reset`, 요청당 시간 제한(`GameRestart` 와 같은 10초 ⚠), 진행 콜백(`"용의자 초기화 3/5"` 등)·끝 콜백(성공 여부). `GameRestart` 의 요청 모양(`CreateJsonPost`·`success` 판정)을 그대로 따라 한다
- `GuestLogin`: 클릭 → 잠금·게스트 표시(지금 그대로) → **초기화** → 씬 로드. 선택 필드 `statusText`(TMP_Text — 비면 로그만)
- `LoginSceneLoader`: 토큰 감지 → **초기화**(환영 문구 대기와 함께) → 씬 로드. 선택 필드 `statusText`, 진행 중 `loginButton` 잠금
- 새 필드가 빈 지금 `Login.unity` 에서도 초기화는 돈다(기본값으로) — 안내 문구만 안 보인다

## 5. 하지 않을 것

- `GameRestart`·`AuthManager`(한지호)·서버 수정
- 로그인 실패 경로·회원가입·계정 찾기 변경

## 6. 통합 몫 (사운드·누설 연출 통합과 함께)

- 코드 머지. `Login.unity` 연결은 **선택** — `statusText` 를 로그인 화면의 상태 글자칸에 이을지 3층에서(이으면 `Login.unity` 는 한지호 폴더라 사용자 머지)
- 2층: 게임을 조금 진행해 서버에 획득·질문 기록을 남긴 뒤 로그인 화면으로 돌아와(에디터에서 `Login` 씬 Play) **GUEST** → `Main_Scene` 에서 `[EvidenceState] 획득 0개`·`/api/round` 1라운드 처음인지. 계정 로그인 경로는 사용자 계정이 필요하면 사용자에게 부탁(비밀번호를 넣지 않는다)
- 끝나면 서버를 처음 상태로

## 7. 테스트 (S2)

- 배치모드 컴파일 error CS 0
- 코드 경로: 성공·일부 실패·시간 초과·버튼 연타·씬이 빌드 목록에 없을 때(지금처럼 로드하지 않고 PlayerPrefs 도 그대로)
- `GameRestart` diff 0

## 8. 문서 영향 (S2 보고서 끝에)

`202_interrogation.md`(`LoginSceneLoader`·`GuestLogin` 행, 새 도우미 행), `206_server.md`(새 게임 시작 때 두 API 를 부른다 — 전역 상태 주의), `Planning/남은작업_2026-10-27.md`(F2 해소).

## 9. ⚠ 확인 필요

- ⚠1 실패해도 시작한다
- ⚠2 안내 문구 `새 사건을 준비하는 중…`
- ⚠3 요청당 10초
