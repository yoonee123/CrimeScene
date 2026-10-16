# 통합 보고: 사운드 · 비밀 누설 연출 · 새 게임 초기화 · 감정서 아이콘 · 가구 다시 닫기 · 로그인 입력 (UNITY-261~266)

- 작성: `[통합]` 세션, 2026-10-16
- 입력: `Docs/Integration/Integration_2026-10-16_SoundLeakReset.md`(#533 + 덧붙임 #535·#538·#542·#547·#549 — 8~10장 합류)
- 씬 브랜치: `feat/sound-leak-scene` → **PR #557** 사용자 직접 머지 `4f6257a`(커밋 `1bb78e6`)
- 작업 상태: UNITY-261·262·263·264·265·266 **INTEGRATED**
- 결과: 코드 PR 여섯 머지 + `Main_Scene`·`Field.prefab`·`Login.unity`·감정서 아이콘 `.meta` 둘 연결. 2층 15개 + 가구 닫기·로그인 입력 통과. 3층에서 사용자가 **긴 효과음 다섯과 누설 소리를 비우기로** 정했다(음원이 길고 반복 녹음 — 자르기는 UNITY-267, 채팅 효과음은 UNITY-268 로 브레인이 띄움)

## 1. 머지한 PR

| PR | 작업 | 머지 | 해시 |
|---|---|---|---|
| #516 | 262 비밀 누설 연출 (`ChatManager`·`Inter_UI`) | Claude (사용자 채팅 승인) | `feb14fb` |
| #526 | 263 새 게임 서버 초기화 (`ServerGameReset`·`LoginSceneLoader`·`GuestLogin`) | Claude (사용자 채팅 승인) | `f7280d1` |
| #517 | 261 사운드 붙이기 (`Assets/Yeonju/AudioManager.cs` 포함) | **사용자 직접** | `8758d2a` |
| #537 | 264 감정서 아이콘 (`Assets/Resources`) | **사용자 직접** | `4ff487e` |
| #546 | 266 로그인 입력 (`LoginInputFeedback`) | Claude (사용자 채팅 승인) | `dd3f42d` |
| #544 | 265 가구 다시 닫기 (`FieldInteractable`·`EvidencePickup`) | **사용자 직접**(아래) | `03d3b0d` |
| #557 | 씬 연결 (`Main_Scene`·`Field.prefab`·`Login.unity`·`.meta` 둘) | **사용자 직접** | `4f6257a` |

- **#544 는 훅이 막았다**: `차단(G-merge): PR 544 은 Claude 가 머지하지 않는 경로를 바꾼다: Assets/Yeonju/AudioManager.cs`. #544 는 #517 위에서 딴 브랜치라 #517 머지 뒤에도 GitHub 의 PR 파일 목록(`gh pr view --json files`)이 머지 전 15개 그대로였다(실제 `git diff origin/main...` 는 3개). 우회하지 않고 사용자 웹 머지로 돌렸다 → 아래 6장 관찰 O4
- 머지 직전 브레인에 "머지합니다" 한 줄(새 보관 규칙) — #516·#526, #544·#546
- `feat/field-furniture-close`·`feat/login-input-feedback` 은 S2 워크트리가 잡고 있어 `--delete-branch` 없이 머지하고 원격만 정리 때 지웠다

## 2. 연결한 칸

### 2-1. `@AudioSystem` (`Main_Scene`)

| 칸 | 전 | 후 |
|---|---|---|
| `AudioManager.ambienceSource` | 비어 있음 | `Ambience_Source` |
| `Ambience_Source.playOnAwake` | 켜짐(사무실 소리가 게임 내내) | 끔 |
| `AudioManager.bgmVolume` | 0(= 소스 볼륨 1) | **0.35** ⚠ |
| `AudioManager.ambienceVolume` | 0.4 | 0.4 ⚠ |

### 2-2. `GameAudio` (`GameManager`)

| 칸 | 값 |
|---|---|
| `openingBgm` | 비움 |
| `openingAmbience` | `2_Ambience/사무실환경음335715` |
| `fieldBgm` | `1_BGM/현장 조사 BGM (Crime Scene Investigation)` (3층: 그대로) |
| `fieldAmbience` | 비움 |
| `interrogationBgm` | **`1_BGM/조용한 단서`** (3층 사용자 확정 — 제안 `취조실 BGM` 이 긴박) |
| `interrogationAmbience` | `2_Ambience/취조실 시계소리187930` |
| `breakBgm` | `1_BGM/조용한 단서` (심문실과 같아져 쉬는 시간에도 곡이 이어진다 — 사용자에게 알림) |
| `breakAmbience` | 비움(시계 소리 유지) |
| `fadeSeconds` | 1.5 ⚠ |

### 2-3. 효과음

| 컴포넌트 (곳) | 칸 | 값 |
|---|---|---|
| `Inter_Manager` (`Main_Scene`) | `playerSitClip` | `3_SFX/의자 끄는 소리_649068` |
| `SuspectEntrance` 다섯 (`Main_Scene` — `InterragationRoom` 인스턴스 덮어쓰기) | `sitClip`·`standClip` | 의자 끄는 소리 |
| `RoomDoor` 다섯 (`Field.prefab`) | `openClip`·`closeClip` | **비움**(3층 — UNITY-267 대기) |
| `ZoneDoor` 현장 출구 (`Field.prefab`)·오프닝 사무실 출구 (`Main_Scene` 덮어쓰기 — 되돌려 없음) | `useClip` | **비움**(UNITY-267 대기) |
| `EvidencePickup` 25 (`Field.prefab`, 팀원 방은 덮어쓰기) | `pickupClip` | **비움**(UNITY-267 대기) |
| `FieldInteractable` 캐리어 둘·상자(짐 보관소) | `openClip`·`closeClip` | 의자 끄는 소리 |
| `FieldInteractable` 대기실 치우기 셋 | `openClip` | 의자 끄는 소리 (`closeClip`·`closePromptText` 없음 — 사라지는 가구) |
| `FieldInteractable` 나머지 37 | `openClip`·`closeClip` | **비움**(UNITY-267 대기) |

- 오프닝 출구는 `Office Room.prefab` 대신 `Main_Scene` 덮어쓰기로 넣었다가(프리팹을 열지 않아도 되고 씬 하나로 끝남), 3층 결정으로 비우면서 덮어쓰기를 되돌렸다 — `Office Room.prefab` 은 바뀌지 않았다
- 비우기 전에 넣었던 제안 배치(3층 전 2층에서 실제로 울린 값 — 잘린 음원을 다시 넣을 때 참고): 방 문 열림 `문 소리`·닫힘 `끼익`, 출구 `문 소리`, 줍기 `카메라 돌아가는 소리`, 가구 열기 문·서랍·액자 `끼익`·금고 `열쇠`·들여다보기·뒤지기 `종이 넘기는 소리`, 가구 닫기 `문 소리`

**칸 확인 표 (`Field.prefab`, 머지본)**

| 방 | 증거 | `pickupClip` 있음 | `FieldInteractable` | `openClip` 있음 | 닫을 수 있음(Move·Rotate) | `closeClip` 있음 | `closePromptText` |
|---|---|---|---|---|---|---|---|
| 짐 보관소 | 6 | 0 | 10 | 3 | 8 | 3 | 3 |
| 숙소 | 6 | 0 | 11 | 0 | 8 | 0 | 0 |
| 대기실 | 5 | 0 | 9 | 3 | 3(치우기) | 0 | 0 |
| 심사 사무실 | 3 | 0 | 6 | 0 | 6 | 0 | 0 |
| 프레스룸 | 3 | 0 | 7 | 0 | 2 | 0 | 2 |
| 복도 입구 탁자(감정서) | 2 | 0 | — | — | — | — | — |
| 합계 | **25** | 0 | **43** | 6 | 27 | 3 | 5 |

- 방마다 증거 수는 DB 수(짐 보관소 6·심사 사무실 3·프레스룸 3·숙소 6·대기실 5)와 같다. 가구 43 은 팀원 방 통합 보고(#548)와 같다
- `closePromptText` 다섯: 짐 보관소 캐리어 둘 `캐리어 되돌리기`, 상자 `상자 넣기`, 프레스룸 액자 `액자 되돌리기`, 서랍장 `서랍장 넣기`(S3 7장 표의 ● 다섯) ⚠

### 2-4. `UiClickSound` (`clickClip` = `4_UI/버튼 누르는 소리_677861`, `exclude` 비움)

| 곳 | 버튼 |
|---|---|
| `InterUI` | 27 |
| `RoundUI` (기록 화면·쉬는 시간) | 21 |
| `RoundUI/BreakPanel/Card/ForensicsList` (감정 목록 — 코드가 만드는 버튼) | 1(틀) |
| `GuideUI` | 3 |
| `Ending/EndingCanvas` | 1 |
| `Noteebook_Canvas` | 21 |
| `InterragationRoom/InterrogationTopUI` (기록·안내 버튼) | 2 |
| `Login.unity` `Canvas` | 13 |

- 수첩 닫기는 버튼이 아니라 Esc(`NotebookManager.OnGUI`)라 `exclude` 가 필요 없었다. 수첩 탭·상세 버튼의 자기 소리(`tabSwitchClip`·`detailPopupOpenClip`)는 `RoomInventoryManager.audioSource` 가 비어 지금 나지 않으므로 겹치지 않는다 — 나중에 그 소스를 연결하면 탭에서 두 번 난다(관찰 O3)

### 2-5. 누설 연출 (`Main_Scene`)

| 칸 | 값 |
|---|---|
| `Inter_UI.leakAudioSource` | `InterUI/LeakAudio`(새 오브젝트, AudioSource playOnAwake·loop 끔, spatialBlend 0, **볼륨 0.5** ⚠) |
| `Inter_UI.leakClip` | **비움** — 3층: "번쩍 두 번에 삐–삐 두 번만" → `Sfx_LeakBeep_Twice.wav`(UNITY-267 6번) 대기 |
| `Inter_UI.leakFlashTarget` | **`BpmPanel` 배경 Image** (안 B — 3층 사용자 확정) |
| `Inter_UI.leakFlashColor` | 기본값 `#EF5A52`(= `bpmDangerColor`) (안 B) |
| `leakFlashSeconds`·`leakFlashCount`·`leakHeartBeatScale`·`ChatManager.leakNoticeText` | 기본값 1.2·2·1.45·`— 무언가 숨기던 것을 흘린 것 같다 —` |

- `HideUI` 가 누설 소리를 직접 멈추므로(`Inter_UI.cs:165`) `InterUI` 아래 위치가 맞다

### 2-6. 로그인 화면 (`Assets/Jiho/Login.unity`)

| 칸 | 값 |
|---|---|
| `LoginBgm` (새 오브젝트) | AudioSource `1_BGM/시작장면`, playOnAwake·loop, 볼륨 0.35 ⚠ |
| `LoginSceneLoader.statusText`·`GuestLogin.statusText` | `Canvas/Status_Text` |
| `Canvas` | `UiClickSound`(위)·`LoginInputFeedback`(`fields` 비움 = 씬 입력칸 13 전부, `focusColor` #E8DCC6 알파 **0.12**) |

### 2-7. 감정서 아이콘 Import (`Assets/Resources/ItemIcons/`)

- `autopsy_report.png.meta`·`phone_forensics.png.meta`: Default·압축 → **Sprite (2D and UI)·Single·압축 없음**(플랫폼 Standalone·Android·WebGL 칸도 0), mip 끔·alphaIsTransparency·npot 없음 — `loan_contract.png.meta` 와 비교해 남은 차이는 `wrapW`·`applyGammaDecoding`·`cookieLightType`(2D 에서 쓰지 않는 칸)뿐

## 3. 2층 확인 (통합 혼자)

키·마우스를 넣을 수 없어 E 키·버튼은 같은 코드 경로를 메서드로 불렀다(`ZoneDoor.Go`·`RoomDoor.Open/Close`·`FieldInteractable.Operate/Close`·`EvidenceState.Acquire` 콜백의 `Sfx.Play`·`Button.onClick.Invoke`). 효과음은 `@AudioSystem/SFX_Source`·`Voice_Source` 의 재생 시작을 프레임마다 기록해 봤다. 2층은 비우기 결정 **전** 연결(2-3 의 제안 배치)로 했다.

| # | 확인 | 결과 |
|---|---|---|
| 1 | 오프닝 | `[GameAudio] Opening: BGM 끔 / 환경음 사무실환경음335715` 한 줄, 재생 중 사무실 소리 하나(0.4) — 통과 |
| 2 | 오프닝 → 현장 | 사무실 문 소리(SFX 시작), `[GameAudio] Field: BGM 현장 조사 BGM … / 환경음 끔`, BGM 0.35·사무실 소리 꺼짐 — 통과. 진입 안내 대사 전이라 `(시간 정지 중 …)` 은 안 붙음(F2 는 `unscaledDeltaTime` 으로 무관) |
| 3 | 방 문 | 짐 보관소 문 `Close()`·`Open()` 에 소리, `instant` 둘은 소리 없음 — 통과. 일찍 나가기는 같은 `Close()` 경로 |
| 4 | 증거 줍기 | 심사 사무실 `deposit`·숙소 `credit_card`(팀원 방 덮어쓰기) — 서버 획득 성공 콜백 뒤 줍기 소리 — 통과 |
| 5 | 가구 열기 | 금고 열쇠·숙소 서랍 끼익·캐리어 의자·대기실 가방 종이 — 각각 소리 — 통과 |
| 6 | 현장 → 심문실 | 출구 문 소리, `[GameAudio] Interrogation: BGM 취조실 BGM … / 환경음 취조실 시계소리…` — 통과 |
| 7 | 착석 | 플레이어 의자 앞 도착 때·용의자 도착 때 SFX 한 번씩, 돌려보내기 때 클릭(UI)+일어남(SFX) 동시, 순서 그대로 — 통과 |
| 8 | 쉬는 시간 → 2라운드 → final → 엔딩 | `RoundState.ApplyChatResponse` 로 흉내(쉬는 시간 진입의 서버 재조회는 Play 중에만 잠시 막음): 조용한 단서 → 취조실 BGM → 조용한 단서 → `Ending: BGM 끔 / 환경음 끔`, 크기 칸 0.35·0.4 유지 — 통과 |
| 9 | 다시 하기 | 서버 초기화가 전역이라 `GameRestart` 대신 씬만 다시 불러 확인: `[GameAudio]` 전환마다 한 줄씩, `GameAudio`·`AudioManager` 각 하나 — 통과 |
| 10 | 버튼 | 기록·기록 탭·기록 닫기·안내·안내 다음·안내 닫기 — 클릭마다 UI 소스 한 번 — 통과. `UiClickSound` 로그로 각 캔버스 붙은 수 확인(2-4) |
| 11 | 누설 | 안 A(흰색, 2층 준비값): 평온 정점 흰색·끝나면 규칙 색, 위험 구간(145 bpm) 정점 흰색으로 **보임**, 0.6초 간격 두 번 → 처음부터·끝나면 규칙 색, 안내 말풍선(채팅 위 회색 한 줄) — 통과. 3층에서 안 B 로 바꿈 |
| 12 | 새 게임 초기화 (사용자 승인 뒤) | 증거 하나·질문 하나(첫 질문 서버 500 — 재시도 성공) → `Login` GUEST(연타 5번 포함): `용의자 초기화 1/5 … 5/5 → 증거 목록 비우는 중 → 새 게임 서버 초기화 완료 → [GuestLogin] … 씬을 로드합니다` 0.12초, `[EvidenceState] 획득 0개`, 서버·게임 1라운드 남은 질문 40·한미녀 8 — 통과 |
| 13 | 초기화 실패 경로 | `serverReset.serverBaseUrl` = `http://127.0.0.1:1`(Play 중만): 약 2초 뒤 `/api/reset-tension 실패` 경고 + `서버 초기화에 실패해 그대로 시작합니다` + 로드, 연타 무시 — 통과 |
| 14 | 로그인 BGM | 로그인에서 `시작장면` 0.35, 메인 씬으로 넘어가면 꺼짐(겹침 없음) — 통과 |
| 15 | 콘솔 | 에러 0, 감정서 아이콘 경고 0(아이템 칸에 `시신 부검 소견서` 아이콘 보임) — 통과 |
| 265 | 가구 다시 닫기 | 짐 보관소 사물함(`shoulder_girdle`) 닫힌 트리거 자리에 서서: 연 뒤 **그 자리에서** `사물함 문 닫기`·닫으면 증거 숨김·다시 열면 보임·주운 뒤 닫기 `숨긴 것 0개`·다시 열어도 안 나옴, 닫기 소리. 숙소 서랍 열기→닫기→다시 열기(`insulin` 표시 맞음). 침대 밑(None) 한 번·연 뒤 안내 없음 — 통과 |
| 266 | 로그인 입력 | 붙이기 전: 메인 씬 현장(커서 `Locked`) → 정지 뒤 편집 모드에도 `Locked` 남음 → 로그인 Play 중 `Locked`, 아이디 칸 시작 포커스·캐럿 정상 깜빡임(0.6초) → 원인은 S2 5장(잠긴 커서 클릭이 선택을 풂) 쪽. 붙인 뒤: 같은 순서에서 첫 프레임 `None`·보임, 아이디 칸 칠함(0.12), 비밀번호·회원가입 칸으로 포커스 따라감, 돌아오면 아이디 칸 — 통과. Esc 없는 실제 클릭은 키·마우스를 넣을 수 없어 3층 몫(사용자 "괜찮다") |

- R-6(S3 265 — 방 시간이 끝나 복도로 옮겨진 뒤 그 방 가구를 점으로 가리킴)은 이번 2층에서 마주치지 않았다
- 서버 상태: #4·#12·265 시험으로 획득이 생겼고 #12 가 비웠다. 마지막 265 시험의 `shoulder_girdle` 1개는 다음 새 게임 시작(GUEST·로그인) 때 비워진다
- 스크린샷: 7장

## 4. 3층 — 사용자 답 · 확정값

| 항목 | 사용자 | 반영 |
|---|---|---|
| 문 여닫기·효과음 | "귀 너무 아파", "효과음이 계속 반복", "문 열고 닫을 때 왜 이렇게 길어" | 음원 자체가 길고 반복 녹음(아래 표) — 호출은 조작당 한 번(Play 로그). **"긴 효과음 다섯은 잘린 음원 올 때까지 비워 둬. 자르기는 브레인에"** → 다섯 음원 칸 전부 비움(파일 참조 0) |
| 누설 연출 | 안 A·안 B 를 본 뒤 **"B 안으로"**, "배경 번쩍일 때만 효과음 — 두 번 깜빡이면 삐–삐 두 번만" | 안 B 씬 저장, `leakClip` 비움(두 번 삐 음원 UNITY-267 6번 대기), 시연 볼륨 0.5 유지 |
| BGM | "배경음이 너무 긴박해. 현장은 그대로, 심문실은 잔잔하면서 긴장감" — 후보 1·2·3 들은 뒤 **"1번"** | `interrogationBgm` = `조용한 단서`(쉬는 시간 곡과 같음) |
| 채팅 효과음 | "플레이어가 채팅·AI 가 답할 때 말하는 듯한 효과음, 길이는 안 맞아도 돼" | 새 기능 → 브레인(UNITY-268) |
| 로그인 화면 | **"로그인 화면은 괜찮아"** | 지금 값 그대로(BGM 0.35·상태 글자·누름 표시 0.12). 계정 로그인 경로 실측은 이번에 하지 않음(S3 목업 시험으로 대신) |
| 나머지(구역별 크기·착석·버튼·감정서 아이콘 모습) | "3층은 도저히 못 보겠어 귀 아파서" | 제안값 그대로 — 효과음 잘린 음원 뒤 작은 통합에서 다시 들어 본다 |

**긴 음원 (0.5초 단위 RMS 로 본 것)**

| 음원 | 길이 | 내용 |
|---|---|---|
| `3_SFX/끼익 소리_383815` | 14.3초 | 피크 1.0, 약 12초 연속 삐걱 — "귀 아픔" 원인 |
| `3_SFX/카메라 돌아가는 소리_826896` | 55.7초 | 찰칵 여러 번 + 긴 필름 감기 |
| `4_UI/종이 넘기는 소리_248045` | 24.6초 | 넘김 반복 |
| `3_SFX/열쇠 소리_387714` | 10.3초 | 두 번 |
| `3_SFX/문 소리_369622` | 4.6초 | 두세 번 |
| `3_SFX/심박수_485804` | 7.0초 | 삐 0·1·2·3초 뒤 연속 |
| `3_SFX/의자 끄는 소리_649068`·`4_UI/버튼 누르는 소리_677861` | 1.5초·0.05초 | 문제없음 |

**사용자 확정값 (지시서 4장 3층 — 값만, 코드·새 파일 없음)**

| 파일 | 칸 | 전(2층 제안) | 후 |
|---|---|---|---|
| `Main_Scene.unity` | `GameAudio.interrogationBgm` | `취조실 BGM (Interrogation Room)` | `조용한 단서` |
| `Main_Scene.unity` | `Inter_UI.leakFlashTarget` | 비움(안 A) | `BpmPanel` 배경 Image(안 B) |
| `Main_Scene.unity` | `Inter_UI.leakFlashColor` | `#FFFFFF`(안 A) | `#EF5A52`(기본, 안 B) |
| `Main_Scene.unity` | `Inter_UI.leakClip` | `심박수_485804` | 비움 |
| `Main_Scene.unity` | `LeakAudio` 볼륨 | 1 | 0.5 |
| `Main_Scene.unity` | `Office Room` 출구 `ZoneDoor.useClip` 덮어쓰기 | `문 소리` | 되돌림(비움) |
| `Field.prefab` | `RoomDoor` 5 `openClip`·`closeClip` / 현장 출구 `useClip` / `EvidencePickup` 25 `pickupClip` / `FieldInteractable` 37 `openClip`·21 `closeClip` | 2-3 제안 배치 | 비움(직접 칸은 null, 중첩 인스턴스 덮어쓰기는 되돌림) |

- 씬 PR 은 3층 결정을 반영한 뒤 한 번에 커밋했다(검증된 커밋 뒤에 더한 '즉석 조정' 커밋이 따로 없다 — 바뀐 것은 이 통합이 처음 넣은 연결 값뿐)

## 5. 브레인에 넘긴 것 (코드·새 음원 — 이 통합은 만들지 않음)

| 요청 | 브레인 처리 |
|---|---|
| 긴 효과음 다섯 자르기(첫 한 번 + 크기 맞춤) | UNITY-267 `Specs/Sfx_Trim.md`(#554) — 새 파일 `Assets/Jeong/Audio/Sfx/Sfx_{Creak,Door,Camera,Paper,Key}_Short.wav`. 검증 뒤 같은 칸(2-3 표)에 다시 연결 |
| 누설 소리 "번쩍 두 번에 삐–삐 두 번" | UNITY-267 6번 `Sfx_LeakBeep_Twice.wav`(#555, 약 1.2초·정점 0.3·0.9초) — `Inter_UI.leakClip` 에 |
| 채팅 효과음(보낼 때·답할 때) | UNITY-268 `Specs/Chat_Sfx.md`(#556) — `ChatManager.sendClip`·`replyClip` + 짧은 음원 둘 |

## 6. 관찰

- **O1 에디터가 대기실 에셋을 '없음'으로 기억**: 착수 때 `Field.prefab` 의 `Room_room_stay` 가 `Missing Prefab with guid: e50359b…` 로 읽혔다(파일·`.meta` 는 있고 git 추적 중). seo 에셋 8개(`Rack.fbx`·`TrashCan.fbx`·`TrashCan.mat`·`phone_02.prefab`·`phone_02.fbx`·`Water_dispenser.prefab`·`.FBX`·재질 둘)도 같았다. `AssetDatabase.ImportAsset(…, ForceUpdate)` 로 고침 — 파일 변경 0, 현장·메인·로그인 의존 583개 재검사 0건. 다른 PC 에서 대기실이 비어 보이면 같은 방법(해당 에셋 Reimport)
- **O2 서버 질문 500**: #12 준비 중 첫 질문이 `HTTP/1.1 500 Internal Server Error`(약 8초), 바로 다시 보내자 성공(응답 18초). 한 번뿐이라 일시 오류로 보았다
- **O3 수첩 탭 소리**: `RoomInventoryManager.audioSource` 가 비어 탭·상세 버튼의 자기 소리가 나지 않는다 — 지금은 `UiClickSound` 클릭만. 나중에 그 소스를 연결하면 탭에서 두 번 난다(그때 `exclude` 에 탭 여섯·상세 열)
- **O4 머지 훅이 낡은 PR 파일 목록을 본다**: 쌓은 PR(#544 ← #517)은 아래 PR 이 머지돼도 GitHub 의 `files` 가 옛 목록이라 `git_guard` G-merge 가 `merge_deny` 경로로 막는다. 사용자 머지로 풀었다 — 하네스 쪽 참고(`git diff origin/main...` 기준이면 통과했을 것)
- **O5 감정 목록 버튼 소리 한계**: 감정 목록(`ForensicsList`)은 `RefreshView` 가 열 때마다 버튼을 지우고 새로 만든다. 그 상자에 붙인 `UiClickSound` 는 상자가 꺼졌다 켜질 때만 새 버튼에 붙어, 이미 켜진 채 다시 열면 새 버튼에 클릭 소리가 없을 수 있다(S2 4-8 한계). 시험하지 않음(감정 결과가 있는 2라운드 상태가 필요) — 필요하면 코드(만든 뒤 `UiClickSound` 재훑기)
- **O6 서버 상태가 밖에서 비워짐**: #4 에서 주운 4개가 #13 직전 메인 씬 진입 때 0개였다(이 세션은 그 사이 서버를 초기화하지 않았다 — 실패 경로는 서버에 닿지 않음). 같은 시각 다른 세션·사람이 초기화한 것으로 보인다. 녹화 때는 다른 사람이 같은 서버를 쓰지 않게
- **O7 씬 잡음**: 저장 때마다 URP 가 `InterragationRoom` 인스턴스 조명 셋에 `UniversalAdditionalLightData` 를 붙이고(`m_AddedComponents`), 스크롤바 둘 `m_Size` 소수점, `Login.unity` `Main Camera` 배경색이 바뀐다 — 덩어리 단위로 걸러 커밋했다. `wallet_01.mat` URP 버전 표시도 매번 restore

## 7. 스크린샷 (`Docs/Reviews/images/2026-10-16_SoundLeakReset/`)

| 파일 | 내용 |
|---|---|
| `11a_leak_before.png` | 누설 전(평온, 초록 67) |
| `11b_leak_peak_normal.png` | 안 A 평온 구간 정점(숫자·선 흰색) |
| `11c_leak_notice_bubble.png` | 누설 안내 말풍선 + 아이템 칸 감정서 아이콘 |
| `11d_danger_before.png` | 위험 구간(빨강 145) |
| `11e_leak_peak_danger.png` | 안 A 위험 구간 정점(흰색으로 보임) |
| `11f_planB_peak_normal.png` | 안 B 평온 구간 정점(판 배경 빨강) |
| `11g_planB_peak_danger.png` | 안 B 위험 구간 정점 — 판 전체가 빨강, 숫자·선이 배경에 묻힘(사용자가 이 모습을 본 뒤 B 를 골랐다) |
| `13a_login_status_resetting.png` | 로그인 상태 글자 `새 사건을 준비하는 중… (용의자 초기화 1/5)` |
| `13b_login_status_failed.png` | 실패 경로 뒤(씬 로드 직전) |
| `14a_login_before_component.png` | `LoginInputFeedback` 붙이기 전 |
| `14b_login_focus_paint.png` | 붙인 뒤 아이디 칸 누름 표시(0.12) |
| `14c_register_focus_paint.png` | 회원가입 칸 누름 표시 |

## 8. 정리 결과

지우기 직전 `git worktree list` 브랜치·커밋 안 된 파일·`list_sessions` cwd 를 다시 봤다(모두 맞음).

| 대상 | 결과 |
|---|---|
| 워크트리 `competent-mahavira-390732`(S2 261)·`epic-almeida-813e22`(S2 262)·`vigorous-boyd-4249f7`(S2 263)·`s2-forensics-icons`(S2 264)·`s3-forensics-icons`(S3 264)·`ec2-deploy-2026-10-16`·`brain-presentation-1014` | `git worktree remove` 로 제거 |
| `recursing-rhodes-8cfd48`·`upbeat-bell-1a97ea`·`frosty-torvalds-fc5c51`(S3 셋)·`gifted-lichterman-0b2922`(팀원 방 통합)·`modest-galileo-154da7`(대기실 슬림)·`mystifying-gould-6608d9`(흐름 플레이) | 이미 없음(보관 때 앱이 정리) |
| 원격 `feat/sound-leak-scene`·`feat/unity-261-sound`·`feat/forensics-report-icons`·`feat/field-furniture-close`·`feat/login-input-feedback`·`feat/field-room-panel`·`docs/team-rooms-report` | 삭제 |
| 로컬 머지된 브랜치 19개(위 워크트리의 `claude/*`·`worktree-*`, `feat/*`·`docs/*` 다섯) | `git branch -d` |
| **남김**: `brain-presentation-1015`(옛 브레인 — 보관 전)·`brain-presentation-1016`(지금 브레인)·`s2-furniture-close`·`s3-furniture-close`·`s2-login-input`·`s3-unity-266`(265·266 S2·S3 — 브레인 목록상 남김, 보관 뒤 다음 정리 목록으로)·`s2-sfx-trim`(UNITY-267 진행 중) | — |
| 이 세션 | 메인 트리(cwd) — 지울 것 없음 |

## 문서 영향

이 보고서 PR 에 함께 넣었다(`CLAUDE.md` 7절):

| 문서 | 바꾼 것 |
|---|---|
| `Docs/202_interrogation.md` | 1장 표 새 행 `GameAudio`(씬 값 — 심문실 BGM `조용한 단서`)·`Sfx`·`UiClickSound`(붙은 곳 8)·`ServerGameReset`·`LoginInputFeedback`. `ChatManager`(누설 동작·`OnLeak`·`leakNoticeText`, `systemMessagePrefab` 은 누설 안내에 쓰인다)·`Inter_UI`(`PlayLeakCue`·누설 칸·씬 값 안 B, `leakClip` 비움)·`LoginSceneLoader`·`GuestLogin`(초기화 뒤 로드·실패해도 로드·잠금·`serverReset`·`statusText`)·`RoomDoor`·`ZoneDoor`·`SuspectEntrance`·`Inter_Manager`·`EvidencePickup`(+`IsRequesting`)·`FieldInteractable`(다시 닫기·닫기 문구 다섯) 행에 소리 칸과 씬 값(비운 칸은 UNITY-267 대기). 2장 흐름도에 누설 한 줄, `PlayerController` 커서 문장에 `LoginInputFeedback` 예외 |
| `Docs/205_audio_sequence.md` | 1장 `AudioManager`: `bgmVolume`·`ambienceVolume`·`unscaledDeltaTime`·크기는 칸으로·남은 조기 반환·부르는 쪽 `GameAudio`·`Sfx`·`@AudioSystem` 씬 값·3-1절 최소 수정. 4장 L3(`ambienceSource` 미연결) 해소, 3장에 새로 쓰는 음원·로그인 BGM |
| `Docs/201_common.md` | 8장 새 행 다섯, `PlayerController` 커서 문장, `AudioManager` 부르는 쪽. 3장 `@AudioSystem` 행(연결 값)·소리 배치 행, 4.2 접점 표 `GameAudio`·`Sfx` → `AudioManager` |
| `Docs/206_server.md` | 2-4 표 `reset-tension`·`inventory/reset` 호출자 `GameRestart`·`ServerGameReset`, 117줄 "두 번째 플레이" → 로그인·GUEST 로 시작하면 자동으로 비워짐(에디터에서 `Main_Scene` 바로 Play 는 제외), 180줄 게스트는 초기화 두 API 만, 3장 전역 상태 주의 |
| `Docs/100_game_design.md` | 5장 8번·6장 — 누설 턴은 화면 연출(판 배경 빨강 두 번·안내 한 줄, 숫자는 클라이언트 곡선, 소리는 UNITY-267 대기). 다시 하기 항목에 새 게임 시작 때도 서버를 비운다 |
| `Docs/Specs/Sound_Hookup.md` | "2026-10-16 통합 반영" 메모 둘 — 1장(사무실 소리 게임 내내 → 고침), 8-1(`closeClip` 은 UNITY-265 로 생김, "들어서자마자" 전제 틀림·`unscaledDeltaTime` 으로 해결, 볼륨 문제 해결, 3층에서 바뀐 값) |
| `Docs/Specs/Leak_Cue.md` | 9장 뒤 "2026-10-16 통합 반영" 메모 — 안 B, ⚠4 는 두 번 삐 음원 대기(`leakClip` 비움), `LeakAudio` 0.5 |
| `Docs/Specs/Field_Interaction.md` | 5장 인스펙터 표 `openClip`·`closable`·`closePromptText`·`closeClip`(+`openOnce`·`promptAfterOpen`·`sfx` 보탬), 동작 2(닫힌 자리 트리거)·4(닫기)·5(지금 목표로)·6(닫힘 로그) |
| `Docs/Specs/Login_Reference.md` | 8장 하이라이트 줄 — UNITY-266 누를 때만 은은한 표시(#E8DCC6 알파 0.12) |
| `Docs/Planning/시연영상_대본.md` | 누설은 "누설 연출로" 알아본다(소리는 UNITY-267 뒤), 자막 제안 "재검토" 한 줄, 로그인·GUEST 자동 초기화 한 문장. F9 는 대사 뒤 주의는 이미 있음 |

**고치지 않은 것 (브레인 판단)**
- `Docs/SUMMARY.md` 69줄 "게스트로 바로 시작(계정 없이 바로 `Main_Scene`)" — 지금은 서버 초기화 뒤 로드. 사운드·누설 연출·가구 닫기 줄도 없다
- `Docs/Specs/New_Game_Reset.md`(`statusText` 연결됨)·`Docs/Specs/Login_Input_Feedback.md` 에 통합 결과 메모 없음
- `Docs/201_common.md` 4.1 서버 DTO 의 `ServerResponse` 필드 목록이 오래됨(`leaked`·`questions_left` 등) — 이번 변경만의 일이 아니다

- `Docs/Planning/남은작업_2026-10-27.md` 는 고치지 않았다(브레인 몫) — 해소된 것: A-6d·C 의 F2(새 게임 초기화), B 표 김서연 행 "감정서 아이콘 2개"·C 의 F3(아이콘 경고), UNITY-263 항목. 새로 생긴 것: UNITY-267(효과음 자르기 + 누설 두 번 삐)·268(채팅 효과음) 뒤 작은 통합, 녹화 때 같은 서버 다른 사용자 주의(O6)

## Jira

갱신하지 않았다(사용자 요청 때만). 대상 키: UNITY-261·262·263·264·265·266(모두 INTEGRATED). 후속 UNITY-267·268.
