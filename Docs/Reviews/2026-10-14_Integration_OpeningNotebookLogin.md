# 통합 보고: 오프닝 전화(UNITY-253)·수첩 필터(UNITY-46)·볼륨(UNITY-254)

- 일자: 2026-10-14
- 세션: `[통합] 오프닝 전화·수첩 필터·로그인 화면`
- 입력: `Docs/Integration/Integration_2026-10-14_OpeningNotebookLogin.md`(PR #436, 순서 변경·독백 덧붙임 #447)
- 결과: **세 작업 모두 INTEGRATED.** 코드 PR 셋과 씬 PR 하나 머지. **로그인 화면(지시서 2-3)은 보류**(사용자 새 기준 그림 2026-10-14, 브레인 지시)

## 1. 머지한 PR

| PR | 내용 | 검증 head | 머지 커밋 | 머지한 사람 |
|---|---|---|---|---|
| #433 | `Assets/Yeonju/PhoneTrigger.cs` 오프닝 전화(253) | `ffdc736` | `fd385b4` | 사용자(팀원 폴더) |
| #434 | `Assets/Jeong/Scripts/VolumeSettings.cs`·`VolumeSlider.cs`(254) | `b69c736` | `add5be9` | 사용자 — 지시서상 이 세션이 승인 뒤 머지할 몫이었으나, 사용자가 셋을 한꺼번에 직접 머지했다 |
| #435 | `Assets/Sleepyeon/SourceCode/RoomInventoryManager.cs` 수첩 필터(46) | `f58d8e5` | `f43b406` | 사용자(팀원 폴더) |
| **#456** | 씬·프리팹 배치 `[Design] 오프닝 전화 연결·독백 줄이기·쉬는 시간 소리 버튼`(커밋 `de2590e`) | — | **`d0cafd5`** | 사용자(`Assets/Main/`) |

- 착수 조건: 셋 다 VERIFIED, 원격 head = S3 보고서 값, 메인 트리 `main`(`db840c5`)·Packages MCP 줄만 변경, `FieldExitDoor`(`startLocked: 0`) 존재, C: 여유 약 119 GB, 에디터 인스턴스 `CrimeScene@8d79f934fce3cecd`
- 범위: 각 PR 은 지정 파일(+`.meta`)과 S2 보고서뿐, `git merge-tree` 충돌 없음
- 보관: 253·46·254 의 S2·S3 세션은 브레인이 미리 보관(세션 목록에서 확인), 세 브랜치를 잡은 워크트리 없음
- #456 범위: `Assets/Main/Main_Scene.unity` **+1291(추가만)**, `Assets/Main/Office Room.prefab` +33 −12

## 2. 실제 배치

### 2-1. 오프닝 (`Assets/Main/Office Room.prefab`)

| 대상 | 값 |
|---|---|
| `INTERACTION/Phone_System` `PhoneTrigger.acceptAudioSource` | `INTERACTION/Phone_System/Accept_Audio` |
| `PhoneTrigger.onCallFinished` | `INTERACTION/FieldExitDoor` → `ZoneDoor.Unlock`(인자 없음, Runtime Only) |
| `INTERACTION/FieldExitDoor` `ZoneDoor.startLocked` | `false` → **`true`** |
| 문 오브젝트 활성 | `Office Room/INTERACTION` 아래 처음부터 켜짐 — `Office Room` 과 함께 켜진다(S2 통합 메모 3번 조건 충족) |
| `PhoneTrigger` 새 필드 | 코드 기본값이 그대로 직렬화: `answerKey` E, `callLines` 4줄, `lineSeconds` 2.5, `doorGuide` "[안내] 사무실 문으로 나가 현장으로 출발하세요." |
| `INTERACTION/Opening_Canvas` `OpeningSequence.monologueLines` | 8줄 → 4줄(지시서 2-1 문구 그대로, 원래 2번째 줄의 `..` 은 `.` 하나로) |
| `OpeningSequence.typingSpeed` | 지시값 0.05 → **사용자 확정 0.1**(원래 값, 4장) |

- `Main_Scene` 의 `Office Room` 인스턴스는 `playerObject`·`playerCamera`·위치·`m_IsActive` 만 덮어쓰므로 위 값은 프리팹이 정본이다
- 안내 문구의 키는 `PhoneTrigger` 가 `answerKey` 로 만들어 "E키" 로 나온다

### 2-2. 수첩 — 코드만, 씬 연결 없음

### 2-3. 로그인 화면 (`Assets/Jiho/Login.unity`) — **보류(사용자 새 기준 그림 2026-10-14)**

- 브레인 지시를 받기 전에 어제 시안(`Specs/images/Login_Screen_Mockup.svg`)대로 이미 꾸며 저장했었다: Canvas Scaler 1920×1080·Match 0.5, 배경, 폴리스 라인 두 줄, 제목·부제, 로그인·회원가입·계정 찾기 카드, 오른쪽 위 `VolumeControl`, 외곽선을 끈 글꼴 머티리얼 사본(씬 안). `AuthManager` 참조 30개는 모두 그대로였다
- 지시에 따라 **`git restore` 로 되돌리고 커밋하지 않았다.** 에디터에서 Canvas Scaler 가 원래 값(Constant Pixel Size)이고 자식이 원래 4개인 것을 확인했다. #456 에 `Login.unity` 없음
- 그 과정에서 알게 된 것(새 로그인 명세에 참고):
  - `AuthManager` 는 시작할 때 `statusText` 를 비우지 않는다 — 지금 씬 값 "Text" 가 화면 밖(822×463 캔버스에서 y −373)에 있어 안 보일 뿐이다. 배치를 옮기면 처음부터 "Text" 가 보이므로 씬 값을 비워야 한다
  - Tab 이동은 `FindSelectableOnDown/Up`(화면 배치 기준)이라 입력칸을 위→아래로 쌓아야 순서가 맞는다
  - 버튼 OnClick 은 모두 코드가 붙인다(인스펙터 연결 0)
  - 공용 글꼴 머티리얼 `Pretendard-Black 2 SDF Material` 은 `_OutlineWidth 0.2`(어두운 외곽선)라 큰 글자에 테두리가 보인다. 공용이라 고치지 않았다
  - 비밀번호 칸이 `contentType = Standard` 라 가려지지 않는다

### 2-4. 쉬는 시간 화면 (`Main_Scene` `RoundUI/BreakPanel`)

- `BreakPanel/VolumeControl`(오른쪽 위 앵커, 480×240, 그래픽 없음) — `VolumeSlider` 를 여기에 붙임
  - `SoundButton`: 원(68×68, `#1f2937` + 외곽 `#4b5563`), 스피커 아이콘(`Icon_Body` 사각형 + `Icon_Cone` "◀" + `Icon_Wave` ")")
  - `VolumePopup`: 판(배경 `Image` Raycast Target 켬, 처음엔 꺼 둠) > `Label` "소리" · `Slider`(트랙 `#374151`, 채움 `#c81e1e`, 흰 손잡이) · `Percent`
- 판 폭은 S2 6-2 의 396 대신 **380**(오른쪽 여백 24): 396 이면 판을 열 때 `SuspectTab_4`(오른쪽 끝 x=1500) 와 17px 겹친다. 380 이면 16px 떨어지고 `ForensicsList`(위 끝 260px)와도 안 겹친다
- 형제 순서: 늘 보이는 쉬는 시간 UI 뒤, `AccusePanel`·`RestartConfirmPanel`·`ForensicsReportPanel`(전체 화면 모달) 앞 — 모달이 판을 덮는다
- 인스펙터 `OnClick`·`OnValueChanged` 칸은 비움, 소리 버튼·슬라이더 Navigation None

### 씬 잡음 처리

`Main_Scene.unity` 는 저장 뒤 기존 블록 28개가 바뀌어 있었다. 이번 작업과 무관한 것이라 커밋에서 뺐다 — HEAD 에 새 블록 53개와 `BreakPanel` `m_Children` 한 줄만 더한 정리본을 `git apply --cached` 로 담았다.

| 잡음 | 원인 |
|---|---|
| TMP `m_TextStyleHashCode` 0 → 값 (16곳) | TMP 재직렬화 |
| `RoundUI`·`BpmPanel` `m_AdditionalShaderChannelsFlag` 0 → 25, `RoundUI` `m_PlaneDistance` 100 → 1 | 앞은 TMP, 뒤는 이 세션이 스크린샷용으로 잠깐 바꾼 값을 못 되돌림 |
| `LogText` RectTransform, 스크롤바 `m_Value`·`m_Size` | 레이아웃 재계산 |
| `SuspectEntrance.hideWhileIdle: 1` 추가 (5곳) | 최근 PR 이 더한 필드가 재직렬화로 들어옴 |
| `InterUI/BpmPanel/Label` `m_fontColor32` | 재직렬화 동기화 |
| 심문실 프리팹 인스턴스에 `UniversalAdditionalLightData` 3개(`m_AddedComponents`) | 스크린샷 카메라가 렌더할 때 URP 가 조명에 자동 추가 |

커밋 뒤 메인 트리의 작업 파일은 커밋 버전으로 되돌렸다.

## 3. 2층 확인 (통합 혼자)

키·마우스를 넣을 수 없어 E 키·클릭은 **그 키가 부르는 같은 코드 경로**를 리플렉션으로 불렀다(`PhoneTrigger.Update` 의 E 분기 그대로 — `hasAnswered`·벨 정지·수신음·`BeginCall`, `ZoneDoor.Go`, 버튼은 `onClick.Invoke`). Play 는 `EditorApplication.update` 시나리오로 돌리고 `Application.runInBackground = true`(런타임만).

| # | 확인 | 결과 |
|---|---|---|
| 1 | 오프닝 독백 | **통과.** 4줄 모두 표시. 지시서 표의 기대 "4번째 줄 → '용의자는 5명'" 은 2-1(독백 4줄로 줄이기, PR #447)과 맞지 않는 옛 기대다 — 새 독백에는 용의자 줄이 없고, "용의자 다섯 명" 은 반장 대사 4번째 줄에 있다 |
| 1' | 오프닝 길이 | typingSpeed 0.05 에서 장면 시작 → 벨 **12.2초**(옛 8줄·0.1 은 약 35초). 확정값 0.1 이면 계산상 약 17초 |
| 2 | 벨 | **통과.** 울린 지 65초 뒤에도 `isPlaying = true`, `loop = true` |
| 3 | 받기 전 사무실 문 | **통과.** 플레이어를 문 트리거 안으로 옮김(`playerInside = true`) → `IsLocked = true`, 안내 안 뜸 |
| 4 | 전화 받기 | **통과.** 벨 멈춤, 수신음(`Accept_Audio`) 재생, 대사 4줄이 0 / 2.50 / 5.00 / 7.50초, 10.01초에 문 안내 + `onCallFinished` → 문 `IsLocked = false`, `현장으로 출발 [E]` 표시 → `Go()` → Field. 현장에서 `phonePanel` 꺼짐(문 안내 자막이 남지 않음, S3 N2) |
| 5 | 수첩 — 다시 하기 직후 | **통과.** `GameRestart.RestartGame()` → 서버 획득 0, 방 탭 5개 모두 빈칸 6칸 |
| 6 | 수첩 — 증거 하나 | **통과.** 다른 탭(`room_panel`)을 연 채 수첩을 닫고 `EvidenceState.Acquire("dress")`(E 와 같은 경로) → 3초 동안 수첩 `audioSource` 재생 없음 → 다시 열면 `room_panel` 그대로, `room_keep` 에 그 증거 1개 + 빈칸 5개. 탭 유지의 근거는 Play 로그(`currentSelectedRoomId = room_panel`)다 — 다시 연 순간의 스크린샷은 같은 프레임에 탭을 바꿔 짐 보관소 화면으로 찍혀서 넣지 않았다 |
| 6' | 짐 보관소 6개(명세 ③) | **통과.** 나머지 5개를 수첩을 연 채 획득 → `room_keep` 6개·빈칸 0 |
| 6'' | 다시 하기(명세 ⑤) | **통과.** 다시 빈칸만, 서버 획득 0 |
| 7 | 수첩 — 쉬는 시간 감정 뒤 2라운드 설명 | **미확인.** 감정은 1라운드 심문이 끝나야 서버가 한다. 녹화용 `/api/demo/end-round` 는 서버에서 꺼져 있어 2층에서 재현하지 않았다. 코드 경로는 S3 판정(줄 단위 추적)에 따른다 |
| 8 | 로그인 화면 | **보류(2-3).** 되돌리기 전 시안대로의 1920×1080·1280×720 렌더는 확인했었다 |
| 9 | 로그인 동작 | 패널 오가기(회원가입·계정 찾기·탭 둘·뒤로) 정상. 빈 칸 로그인 → 빨간 "아이디와 비밀번호를 입력해주세요.". 성공 경로는 실제 계정 없이 클릭 뒤 테스트 토큰을 넣어 → `Main_Scene` 단독 로드(2026-09-17 통합 관례). 이때는 새 배치 화면이었으나, 되돌린 지금도 오브젝트·참조가 같아 동작은 같다 |
| 10 | 볼륨 | **통과.** 50% → `VolumeSettings.Volume`·`AudioListener.volume`·`PlayerPrefs MasterVolume` 0.5, 메인 씬에서도 0.5, Play 를 껐다 켜도 50%(저장값·슬라이더·"50%"), 쉬는 시간 슬라이더도 0.5·"50%", 쉬는 시간 화면을 닫으면 판도 닫힘. **판 밖 클릭으로 닫힘(S3 F2 ①~④)은 마우스 입력을 넣을 수 없어 미확인** — S3 PlayMode T17 에 따른다 |
| 11 | 콘솔 | **에러 0.** 경고는 이번 작업과 무관한 기존 것뿐(아래 5장) |

- 테스트 흔적 정리: 테스트 토큰(`AuthToken` = "test")과 `MasterVolume` 은 지워 원래대로(키 없음) 돌렸다. 수첩 확인 때 쓴 `AuthToken` 은 사용자가 직접 로그인해 저장된 것이라 그대로 두었다
- 서버 상태: 수첩 확인 전 이 계정에는 이전 플레이의 `makeup_bag` 1개가 획득돼 있었다. 확인 끝에 다시 하기로 획득 0 이 됐고, `makeup_bag` 은 되살리지 않았다
- 실서버 `/use` 는 부르지 않았다

### 스크린샷 (`Docs/Reviews/images/2026-10-14_OpeningNotebookLogin/`)

| 파일 | 내용 |
|---|---|
| `p_opening_monologue.jpg` | 독백 첫 줄 |
| `p_door_locked_ringing.jpg` | 벨이 울리는 동안 문 앞 — 안내 없음 |
| `p_call_line1.jpg` | 반장 대사 첫 줄 |
| `p_door_unlocked.jpg` | 문 안내 + `현장으로 출발 [E]` |
| `p_field_after_door.jpg` | 문을 지난 현장 — 자막 없음 |
| `p_break_volume.jpg` | Play 중 쉬는 시간 화면, 소리 판 50% |
| `break_popup_1920x1080.jpg` | 에디터 렌더(1920×1080) — 판과 용의자 탭·감정 목록 간격 |
| `n_notebook_after_restart.jpg` | 다시 하기 직후 수첩 |
| `n_notebook_one_item.jpg` | 짐 보관소 탭 — 주운 증거 1개 |
| `n_notebook_keep_all.jpg` | 짐 보관소 6개 |
| `n_notebook_after_restart2.jpg` | 다시 하기 뒤 다시 빈칸 |

## 4. 3층 — 사용자 확인

사용자가 Play 로 오프닝 전체를 보았다(첫 번째는 로그인 없이 메인 씬에서 시작 — 서버와 무관한 화면·소리·대사 확인에는 영향 없음).

- 독백 4줄 문구, 반장 대사 4줄·2.5초, 전화 → 문 → 현장 흐름: **그대로**
- 속도: "너무 빠르다. 속도만 줄이자" → 독백 글자 속도를 원래 값 0.1 로(선택지 중 사용자 선택)
- 로그인 화면 느낌: 2-3 보류로 묻지 않음
- 볼륨 슬라이더 감(선택): 이번엔 보지 않음

### 사용자 확정값

| 파일 | 값 | 지시 | 확정 |
|---|---|---|---|
| `Assets/Main/Office Room.prefab` | `OpeningSequence.typingSpeed` | 0.05 | **0.1** |
| 〃 | `OpeningSequence.monologueLines` 4줄 | ⚠ 제안 | **그대로 확정** |
| 〃 | `PhoneTrigger.callLines` 4줄·`lineSeconds` 2.5 | ⚠ 제안 | **그대로 확정** |

- 확정값은 씬 커밋(`de2590e`) 전에 넣었다. 검증된 코드 커밋 뒤에 더한 별도 커밋이 아니다(씬 배치 커밋 자체에 포함)

## 5. 발견·정보

1. **조력자 대사 트리거 연결 끊김(기존, 이번 범위 밖)**: 현장 진입 때 `[HelperDialogueTrigger] room_keep/lodging/stay/panel/press_Trigger: 'dialogueText' 가 프리팹 에셋(InterragationRoom)을 가리킨다 — 씬 오브젝트로 연결해야 보인다` 경고 6줄(`room_stay` 는 `nextUI` 도 `Door_M_open` 에셋). 지금 상태로는 조력자 대사가 안 보인다 — 남은작업 "조력자 트리거 배치(5-3 ③)" 와 같은 일로 보인다. 브레인 판단
2. 253 S3 지적: 받는 키 E 는 사용자 확정이지만 `PhoneTrigger.cs` 툴팁에 "제안값" 문구가 남아 있다 — 코드라 이번엔 그대로 두었다(채연주 정리 몫)
3. 시나리오에서 남은 짐 보관소 5개를 **동시에** 획득했을 때, 수첩은 6개를 보였지만 그 순간 `EvidenceState.AcquiredIds` 는 4였다(새로 받은 목록이 늦게 와 덮은 것으로 보임). 실제 플레이는 하나씩 줍기 때문에 재현되기 어렵고, 다시 하기 뒤에는 0 으로 맞았다. 정보만
4. 2-3 로그인 메모는 2-3 절 참조

## 문서 영향

머지(#433·#434·#435·#456)로 사실이 달라진 문서. 로그인 화면은 보류라 로그인 관련 항목(`203_suspect_items.md` L7 Canvas Scaler 해소)은 **아직 해당 없음**.

- `Docs/100_game_design.md` 조작 표(196줄 근처) `| M | 전화 받기, 문 열기 |` — 전화 받기는 **E 확정**(S3 N1). 문 열기(`DoorController`, M)는 무관
- `Docs/205_audio_sequence.md`
  - 1장 `PhoneTrigger` 행: E 수신 → 벨 정지·수신음 → 반장 대사 `callLines`(2.5초) → 문 안내 유지, public `onCallFinished`
  - 1장 `AudioManager` 근처: "전체 볼륨은 `VolumeSettings`(`AudioListener.volume`, `PlayerPrefs MasterVolume`)가 모든 `AudioSource` 위에 곱한다"
  - 2장 흐름도: `E → 수신음 → 반장 대사 4줄 → 문 안내 → onCallFinished → 사무실 문 ZoneDoor.Unlock → 현장`
  - 2장 ⚠ 셋(수신음 경로 없음·벨 `loop = false`·수신 뒤 연출 없음): **해소**
  - 체크리스트 `M → 벨 정지·수신 자막 3초` → 위 흐름
  - 4장 L1 "`PhoneTrigger.cs` 는 BOM 이중" — 지금은 BOM 하나
  - 오프닝 독백: 4줄·글자 0.1초(사용자 확정), 줄 사이 1.5초(코드 상수)
- `Docs/202_interrogation.md` 스크립트 표: `VolumeSettings`(정적, 전체 볼륨, 시작 때 자동 적용, 씬 연결 없음)·`VolumeSlider`(소리 버튼·판, 인스펙터 `slider`·`percentLabel`·`toggleButton`·`popup`·`closeOnOutsideClick`) 두 줄
- `Docs/201_common.md` 3장 통합 씬 구성: `Office Room/INTERACTION/FieldExitDoor` `startLocked = true` + `PhoneTrigger.onCallFinished` → `Unlock`, `RoundUI/BreakPanel/VolumeControl`
- `Docs/204_rooms_notebook.md` 1장 `RoomInventoryManager` 행(`is_acquired == 1` 만 슬롯·나머지 빈칸·`EvidenceState.OnChanged` 마다 다시 받음·열린 탭 유지), 2장 `:27` 해소·"무수정" 문구, 데이터 소스는 자기 `GET /api/inventory` 의 `is_acquired`. "다시 하기는 씬 재시작으로 비워진다"(S3 I1)
- `Docs/Specs/Evidence_Acquisition.md` `:170`(처방 이행)·`:171`(데이터 소스 권고와 실제 구현 차이)
- `Docs/Specs/Field_Structure.md` 6-1 `:240` "수첩이 안 주운 것까지 보여 준다" — 해소
- `Docs/Specs/Field_Flow_Timer.md` 81줄 "오프닝 출구 잠금 … 밖에서 읽을 수 없다" → `PhoneTrigger.onCallFinished` 로 해결, 오프닝 출구 `startLocked = true`
- `Docs/Specs/Game_Flow_Manager.md` 19줄 "`PhoneTrigger` 의 `M` 수신도 아무에게 알리지 않으며" — 지금은 `onCallFinished` 가 알린다(배경 서술이라 고칠지는 브레인 판단)
- `Docs/SUMMARY.md` 23줄(전화 흐름: E 수신 → 반장 대사 → 문 안내 → `현장으로 출발 [E]`), 36줄(수첩 방 탭은 얻은 것만, UNITY-46)
- `Docs/Planning/남은작업_2026-10-27.md` — 수첩 필터(`:39`) 완료, "전화 받은 뒤 텍스트가 없어 흐름이 끊긴다"·"시작 독백 줄이기(5-3 ②)" 완료, 쉬는 시간 소리 조절 완료, **로그인 화면 새 디자인은 보류 → UNITY-257 로**, 조력자 트리거(5-3 ③)에 5장 1번 경고 덧붙임

Jira: **UNITY-253·46·254** 완료 전이와 팀원 티켓 댓글(채연주·김서연·한지호 — 한지호는 로그인 보류로 해당 없음)은 브레인.

## 정리 (7장)

지우기 직전에 `git worktree list`·열린 세션 목록·커밋 안 된 파일을 다시 확인했다.

| 대상 | 결과 |
|---|---|
| `sad-diffie-d5cebd`(현장 묶음 통합, 세션 보관됨, detached, 미커밋 없음) | **지움**(`git worktree remove`) |
| `inspiring-elion-07bb17`(253 S3) | **지우지 않음** — 앱이 `[S3] UNITY-257 로그인 화면 검증`(실행 중) 세션의 cwd 로 다시 배정했고, 커밋 안 된 `Docs/Reviews/2026-10-14_S3_LoginReference.md` 가 있다 |
| `practical-ramanujan-e8b66a`·`sleepy-euclid-46b775` | **지우지 않음** — 각각 `[S2] 프로젝트 정리 조사 (UNITY-256)`·`[S2] UNITY-257 로그인 화면 새 기준 그림` 의 cwd |
| `xenodochial-meitner-e1c2cc` | 이 세션의 cwd — 다음 라운드 정리 목록에 |
| `brain-presentation-1013`·`brain-presentation-1014` | 브레인 몫 |
| 로컬 브랜치 `feat/opening-login-scene`·`feat/unity-253-opening-phone`·`feat/unity-254-volume`·`feat/unity-46-notebook-filter` | **삭제**(`git branch -d`, 모두 main 에 머지됨) |
| 같은 이름의 원격 브랜치 넷 | **삭제**(사용자가 GitHub 에서 머지할 때 남아 있었음) |
| 이 세션 임시 폴더 | 보류된 로그인 작업본(`Login.unity.held`)·렌더 6장 — 새 로그인 명세에 쓸 일이 있으면 브레인이 요청 |
