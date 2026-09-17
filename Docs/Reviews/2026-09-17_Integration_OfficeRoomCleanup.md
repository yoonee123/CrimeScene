# 통합 보고: 오피스룸 프리팹 중복 정리(R)와 오프닝 활성 상태 확정(V)

- 작성: `[통합]` 세션, 2026-09-17
- 입력: `Docs/Integration/Integration_2026-09-17_OfficeRoomCleanup.md`
- 대상 브랜치: `refactor/office-room-prefab` (기준 `origin/main` `312febc`)
- Jira: UNITY-210(R), UNITY-214(V)
- 에디터: Unity 2022.3.62f3, MCP for Unity 인스턴스 `CrimeScene@8d79f934fce3cecd`
- **머지는 사용자 몫이다**(`Assets/Main/` 변경, `merge_deny` 대상)

---

## 1. 작업 전 확인 (지시서 2장)

| 항목 | 결과 |
|---|---|
| cwd | 메인 트리 `C:/Unity/Workspace/CrimeScene` (워크트리 아님) |
| 시작 상태 | `main`, 깨끗함, `git pull --ff-only` → 이미 최신(`312febc`) |
| 콘솔 베이스라인 (변경 전, Play 시작 후 12초) | **에러 0 · 경고 4 · 로그 1** |
| 참고: 세션 시작 시 콘솔에 남아 있던 사용자의 직전 Play 기록 | 에러 0 · 경고 10 (착석·용의자 선택까지 진행한 기록) |

경고는 전부 `Debug.LogWarning` 으로 찍는 안내 메시지다(`CanvasMouseController` 의 "UI 수사 모드/인게임 모드", `SuspectManager` 의 "배치 완료"·"심문하기 버튼 클릭", `Inter_Manager` 의 "착석 완료"). 결함 경고가 아니다.

### 옛 사본 참조 확인 (2장 3번) — 참조 0건, 삭제 진행

| 방법 | 결과 |
|---|---|
| 에디터: `AssetDatabase.GetDependencies` 로 `Assets/` 의 프리팹·씬·ScriptableObject **326개** 전수 검사 | `Assets/Main/Prefabs/Office Room.prefab` 에 의존하는 에셋 **0개** |
| 텍스트: 저장소 전체 `git grep 1dcc2550eebea314e9e83744db3c2dc2` | 자기 `.meta` 와 통합 지시서뿐 |
| 정본 guid `1eca7b5d122928f4ea1b28535794dd42` | `Assets/Main/Main_Scene.unity` 와 자기 `.meta` 뿐 (지시서 1장과 일치) |

## 2. 작업 (지시서 3장)

### 3-1. 정본 이름에서 끝 공백 제거

- MCP `manage_asset rename` 으로 `Assets/Main/Office Room .prefab` → `Assets/Main/Office Room.prefab`. 도구는 "MoveAsset call failed unexpectedly" 를 돌려줬지만 **실제로는 이름이 바뀌어 있었다**(디스크·AssetDatabase·git 모두 확인). 도구 응답만 틀렸다
- **guid 유지 확인:** `.meta` 의 guid = `1eca7b5d122928f4ea1b28535794dd42` 그대로. git 도 두 파일을 rename 으로 인식(`.meta` 는 내용 변화 0)
- **인스턴스 상태:** `PrefabUtility.GetPrefabInstanceStatus` = `Connected`(Missing 아님), 소스 경로가 새 이름으로 잡힘
- **프리팹 파일 내용 변화 1줄:** 루트 `m_Name: 'Office Room '` → `m_Name: Office Room`. Unity 가 이름 변경 시 루트 오브젝트 이름을 파일 이름에 맞추는 동작이다. 줄바꿈을 무시한 diff 에서 이 한 줄 외에는 차이가 없다
- **이름 문자열을 쓰는 코드:** `Assets/` 의 `.cs` 전체에서 `"Office Room` 검색 → **0건**. 그래서 씬 인스턴스 이름도 `Office Room ` → `Office Room` 으로 고쳤다(에디터 API)

### 3-2. 참조 없는 옛 사본 삭제

- MCP `manage_asset delete` 로 `Assets/Main/Prefabs/Office Room.prefab`(+`.meta`) 삭제
- `Assets/Main/Prefabs/` 에는 다른 프리팹 5개(`InterragationRoom`, `Player`, `Player_Chair`, `Suspect (3)`, `Suspect_Chair`)가 있어 **폴더는 그대로 둔다**

### 3-3. 오프닝 활성 상태 확정

- 메인 씬 인스턴스에서 `INTERACTION` 의 `m_IsActive` 덮어쓰기를 `PrefabUtility.RevertPropertyOverride` 로 되돌림 → `INTERACTION` activeSelf `False → True`(프리팹 값)
- 루트 `Office Room` 의 `m_IsActive = 0` 덮어쓰기는 **그대로**. `PhoneUI_Panel` 은 프리팹 값(비활성) 그대로
- 프리팹 파일의 활성 상태·컴포넌트 값은 건드리지 않았다

저장 후 남은 덮어쓰기(트랜스폼 제외): 루트 `m_Name = Office Room`, 루트 `m_IsActive = 0`, 그리고 **지시서 1장에 없던 2개** — `Opening_Canvas` 의 `OpeningSequence.playerObject`·`playerCamera`(씬의 `Player (Office)` 와 그 `Main Camera` 를 가리키는 씬 참조). 오프닝이 도는 데 필요한 연결이라 그대로 뒀다.

## 3. 검증 (지시서 4장)

### 4-1. 저장된 상태 그대로 Play — 통과

`Application.runInBackground = true` 후 메서드 경로로 구동: `Inter_Manager.StartInterrogation()` → 첫 슬롯 `interrogate_Button.onClick.Invoke()` → `ChatManager.inputField.text` 설정 + `OnClickSend()`.

| 단계 | 결과 |
|---|---|
| 착석 → 용의자 선택 UI | 열림, 슬롯 5개 버튼 활성 |
| 용의자 선택(`beautiful`) → 입장·착석 → 세션 시작 | 정상. 서버 이어받기 응답(`questions_left 4`, `tension 60`) |
| 채팅 1회 | 서버 응답 수신·파싱 정상(`tension 60 → 70`, `emotion sad`, `questions_left 3`) |
| 카메라 | 1대, `Camera.main` = `Player (Interrogation)` |
| 콘솔 | **에러 0 · 경고 8 · 로그 14** |

경고 8개 중 시작 구간 4개는 베이스라인과 동일하고, 나머지 4개는 동선을 진행하며 찍히는 같은 종류의 안내(`UI 수사 모드`, `심문하기 버튼 클릭`, `인게임 모드`, `착석 완료`)로 사용자의 직전 Play 기록과 같은 메시지다. **새 에러·새 종류의 경고 없음.**

주의: 이 확인으로 실제 서버의 `beautiful` 세션에서 질문 1개가 소모됐다(`questions_left 4 → 3`).

### 4-2. 오프닝 확인 (저장하지 않은 임시 조작) — 부분 통과

편집 모드에서 루트 `Office Room`·`Player (Office)` 를 켜고 `Player (Interrogation)` 을 끈 뒤 Play.

| 단계 | 결과 |
|---|---|
| 독백 타자기 | **화면 연출은 돈다.** 8줄이 한 글자씩 출력되고 약 40초에 끝남. 그동안 `PlayerController.enabled = False` |
| 타자기 소리 | **나지 않는다.** `OpeningSequence.typewriterClip` 이 에디터에서 null 로 읽힌다(끊어진 참조 — 아래 "재확인과 원인") |
| 독백 종료 후 | `PlayerController.enabled = True` 로 조작 복귀. 프리팹에 `fadePanel` 연결이 없어 페이드는 건너뜀(코드상 정상 분기) |
| 전화벨 | **울리지 않는다.** `PhoneTrigger.StartPhoneRinging()` 은 호출되지만 `Ringtone_Audio` AudioSource 의 clip 이 null 로 읽힌다(끊어진 참조). `Accept_Audio` 도 clip 없음. clip 을 코드로 넣어 주는 `PhoneSequence` 컴포넌트는 프리팹에 **0개** |
| 전화기 접근 | 플레이어를 트리거 영역으로 옮기자 `PhoneTrigger.isPlayerNear = True`(OnTriggerEnter 동작) |
| `M` 수신 | 키 입력은 `Update` 안의 `Input.GetKeyDown(KeyCode.M)` 인라인이라 메서드 경로가 없다. 안내 패널 경로만 확인: `ShowMessage` 호출 시 `PhoneUI_Panel` 활성, 문구 표시됨. **실제 키 조작은 사용자 확인 항목** |
| 조력자 대사 → 문 안내 | **이 프리팹에 없다.** `Office Room` 안의 사용자 스크립트는 `PhoneTrigger`·`OpeningSequence`·`ShowTextOnInput` 3개뿐이다. `Docs/205_audio_sequence.md` 2장은 이 구간을 "(Sleepyeon) 조력자 대사 → 문 → 심문실" 로 적고 있다 |
| 콘솔 | 에러 0 · 경고 4 · 로그 1 (베이스라인과 동일) |

Yeonju 사본(`Assets/Yeonju/Office Room.prefab`)도 읽기 전용으로 비교했다: AudioSource 3개의 clip 이 **똑같이 null 로 읽히고** `PhoneSequence` 도 없다. 즉 소리가 안 나는 것은 정본과 사본의 차이가 아니라 프리팹 내용 자체의 상태다. 지시서 3-3 에 따라 **프리팹은 고치지 않았다.**

#### 재확인과 원인 (사용자 요청으로 같은 조작을 한 번 더 실행)

사용자가 "메인 씬의 `Player (Office)`·`Office Room`(안의 `INTERACTION` 까지)이 의도한 오프닝이고 정상 동작한다"고 알려 와 같은 셋을 켜고 다시 돌렸다. 씬 전체를 훑어도 오프닝 구성은 이 한 벌뿐이며 1차와 같은 대상이다. 결과도 같다: 독백 8줄 → 약 40초 뒤 조작 복귀 → 전화기 접근 감지, 콘솔 에러 0 · 경고 4. **화면 흐름은 정상이다.** 추가로 확인한 것: 사무실 환경음(`@AudioSystem/Ambience_Source`, `사무실환경음335715`)은 재생된다. 타자기·벨·수신음은 이번에도 clip 이 null 이라 나지 않았다.

소리가 빠진 **원인은 끊어진 guid 참조**다(프리팹이 비어 있던 것이 아니다):

| 필드 | 프리팹이 가리키는 guid | 원래 파일 | 지금 파일 · guid |
|---|---|---|---|
| `OpeningSequence.typewriterClip` | `2aa3f4c1c25d311428d61527e7a100a1` | `Assets/Yeonju/Typewriter.mp3` | `Assets/Yeonju/Audio/4_UI/Typewriter.mp3` · `518360c12f9b3064da5c0260d5968569` |
| `Ringtone_Audio` 의 clip | `ed6abfc705a0d0d41bf967c11b98a204` | `Assets/Yeonju/Ringtone_Audio.wav` | `Assets/Yeonju/Audio/3_SFX/Ringtone_Audio.wav` · `7130afdc489b472448a4c308d22fb27b` |
| `Accept_Audio` 의 clip | `0329c83c894bfe14c83dde23d0d0673b` | `Assets/Yeonju/Accept_Audio.wav` | `Assets/Yeonju/Audio/3_SFX/Accept_Audio.wav` (새 guid) |

- 커밋 `a3e6900`(2026-08-31, yeondu, "AudioSystem 세팅 및 음원 에셋 폴더 구조화")가 음원을 `Audio/` 하위로 옮기면서 `.meta` 가 따라가지 않아 **guid 가 새로 발급**됐다. 프리팹(정본·Yeonju 사본 둘 다)은 옛 guid 를 그대로 들고 있어 에디터에서 null 로 읽힌다
- 즉 8/31 이전에는 소리까지 났고, 그 뒤로는 화면만 돈다. 이번 PR 의 변경(이름 변경·덮어쓰기 Revert)과 무관하다 — `typewriterClip`·`m_audioClip` 줄은 `c4c27c1`·`0f5f10b`·이번 커밋에서 글자 하나 다르지 않다
- **고치는 방법(이 세션은 하지 않았다):** 정본 프리팹에서 세 clip 을 새 위치의 파일로 다시 연결(에디터). 프리팹 내용 변경이라 지시서 3-3("바꿔야 오프닝이 돈다면 바꾸지 말고 보고")에 따라 브레인 판단으로 넘긴다. Yeonju 사본도 같은 수리가 필요하다(채연주 몫)

**판정은 브레인 몫이다.** 통합 세션이 본 사실: 루트만 켜면 독백 → 조작 복귀 → 전화기 접근 감지 → 안내 패널까지는 돈다. 소리 3종(타자기·벨·수신음)은 clip 참조가 끊어져 무음이고, 조력자 대사·문 안내는 현재 프리팹에 없다.

### MainCamera 태그 카메라 관찰 (고치지 않음)

| 상태 | 활성 카메라 | `Camera.main` | AudioListener |
|---|---|---|---|
| 저장 상태(심문실) | 1 | `Player (Interrogation)` | 1 |
| 4-2 조작(오피스만 켬) | 1 | `Player (Office)` | 1 |
| 두 플레이어를 동시에 켠 경우(Play 중 잠깐) | **2** (둘 다 `MainCamera` 태그, depth -1 로 같음) | `Player (Office)` | **2** |

두 플레이어가 동시에 켜지면 카메라 2대가 같은 depth 로 함께 그려지고 AudioListener 도 2개가 된다. `Camera.main` 은 이때 `Player (Office)` 쪽을 잡았다(같은 태그 중 어느 것을 잡는지는 Unity 가 보장하지 않는다). 한쪽만 켜는 한 문제는 나지 않는다 — 흐름 관리자(Q)가 두 플레이어를 **번갈아** 켜야 한다는 뜻이다.

### 4-3. 임시 조작 되돌림

- Play 종료 후 `EditorSceneManager.OpenScene` 으로 저장 없이 다시 열었다. 확인: `Office Room` 비활성, `Player (Office)` 비활성, `Player (Interrogation)` 활성, `INTERACTION` 활성, `PhoneUI_Panel` 비활성, 씬 dirty = False
- Play 가 만든 잡음 `Assets/Jeong/Font/PRETENDARD-BLACK SDF.asset`(TMP 동적 아틀라스)은 `git restore` 로 되돌렸고 커밋에 넣지 않았다
- 씬 diff 에 직렬화 잡음 없음(정규화 불필요). 새로 고침 후 편집 모드 콘솔 에러·경고 0

## 4. 변경 범위 (`git diff --stat -M origin/main`)

```
 Assets/Main/Main_Scene.unity                       |    7 +-
 .../{Office Room .prefab => Office Room.prefab}    |    2 +-
 ...e Room .prefab.meta => Office Room.prefab.meta} |    0
 Assets/Main/Prefabs/Office Room.prefab             | 3121 --------------------
 Assets/Main/Prefabs/Office Room.prefab.meta        |    7 -
 Docs/Reviews/2026-09-17_Integration_OfficeRoomCleanup.md (신규)
```

씬 7줄의 내용: `INTERACTION` 의 `m_IsActive` 덮어쓰기 5줄 삭제, 루트 이름 값 1줄 교체(`'Office Room '` → `Office Room`). 기대 범위와 일치하며 폴더 메타 삭제는 없다(폴더가 비지 않음). `Assets/Yeonju/`·`Packages/`·`ProjectSettings/` 변경 없음.

## 5. 사용자 확인 항목 (머지 전, 에디터에서)

1. **심문실 동선** — 그대로 Play 해서 착석 → 용의자 선택 → 채팅이 이전과 같은지
2. **오프닝 키 조작** — 루트 `Office Room`·`Player (Office)` 를 켜고 `Player (Interrogation)` 을 끈 뒤 Play(저장하지 않는다): 독백이 끝나면 WASD 로 전화기까지 가서 안내 문구가 뜨는지, `M` 을 누르면 "전화를 받았습니다" 가 뜨고 3초 뒤 닫히는지
3. 위 2번에서 **소리가 나지 않는 것은 이번 변경 탓이 아니다**(8/31 음원 폴더 이동으로 프리팹의 clip 참조가 끊어짐, 3장 4-2 "재확인과 원인")
4. Project 창에서 `Assets/Main/Office Room` 프리팹이 하나만 보이는지, Hierarchy 의 `Office Room` 이 Missing(빨간색)이 아닌지

## 6. 남은 것 · 브레인 전달

- **Yeonju 사본이 남아 있다:** `Assets/Yeonju/Office Room.prefab`(guid `d59dd7a1…`, `YJ_Test_Scene.unity` 가 참조). 지시서대로 건드리지 않았다. 채연주 전달은 브레인 몫
- **오프닝 소리·후속 구간 부재**(4-2): 타자기·벨·수신음 clip 참조 끊어짐(`a3e6900` 의 음원 폴더 이동으로 guid 변경, 정본 프리팹에서 다시 연결하면 복구), `PhoneSequence` 미부착, 조력자 대사·문 안내 없음. 담당 폴더(`Assets/Yeonju`, `Assets/Sleepyeon`) 밖이라 수정하지 않고 사실만 적는다. UNITY-214 를 "완료"로 볼지 "진행 중"으로 둘지는 브레인 판단
- **MCP `manage_asset rename` 의 거짓 실패 응답** — 다음 통합에서 같은 응답을 보면 재시도하지 말고 디스크부터 확인할 것(재시도하면 "Asset to move is not in asset database")
- **메인 트리가 통합 브랜치에 있는 동안** `[통합] 증거 제출 세션당 1회 머지·배포 (UNITY-211)` 세션이 워크트리 `focused-hodgkin-ebdc0e` 에서 돌고 있다. 그 세션이 메인 트리의 git 을 만지면 이 브랜치와 부딪힌다. 이 PR 이 머지되고 메인 트리가 `main` 으로 돌아온 뒤에 메인 트리 작업을 하도록 조율이 필요하다

## 7. Jira (머지 뒤, 지시서 6장)

Jira 세션이 열려 있지 않아 여기에 적는다(브레인이 전달):

- **UNITY-210** 완료. 댓글: "정본 `Assets/Main/Office Room.prefab`(guid 유지)로 정리, 참조 없는 `Assets/Main/Prefabs/Office Room.prefab` 삭제. Yeonju 사본은 `YJ_Test_Scene` 이 참조하고 있어 채연주 몫으로 남음"
- **UNITY-214** — 활성 상태는 확정됐다(루트만 비활성, 내부는 켜면 도는 상태). 다만 4-2 가 **부분 통과**다(소리 3종·조력자 대사·문 안내 없음). 지시서 기준("4장 2번이 통과했을 때만 완료")으로는 완료 조건을 다 채우지 못했으므로 **브레인이 판정한다.** 근거: 이 보고서 3장 4-2
- 근거 보고서: `Docs/Reviews/2026-09-17_Integration_OfficeRoomCleanup.md`, PR 번호는 PR 본문 참조

## 문서 영향

- `Docs/201_common.md` 3장 표 — `Office Room ` 프리팹 행: 이름이 `Office Room`(끝 공백 없음), 경로 `Assets/Main/Office Room.prefab`. 인스턴스 상태는 "루트만 비활성, `INTERACTION` 은 활성(덮어쓰기 없음)". `Assets/Main/Prefabs/Office Room.prefab` 언급이 있으면 삭제
- `Docs/205_audio_sequence.md` 2장 — "`Office Room ` 프리팹 인스턴스와 `Player (Office)` 가 비활성" 문장의 이름 수정, 그리고 상태를 "루트와 `Player (Office)` 만 켜면 독백·전화기 안내가 돈다"로. `MainCamera` 문장은 관찰 결과로 교체: 한쪽 플레이어만 켜면 문제없고, 둘을 동시에 켜면 카메라 2대(depth 동일)·AudioListener 2개. 추가 사실: 타자기·벨·수신음 clip 참조가 끊어져 있고(8/31 음원 폴더 이동 때 guid 변경) `PhoneSequence` 는 붙어 있지 않다. 조력자 대사·문 안내는 이 프리팹에 없다
- `Docs/SUMMARY.md` 오프닝 행 — 위와 같은 현재 상태(화면 연출과 환경음만 동작, 타자기·벨·수신음은 clip 참조가 끊어져 무음, 후속 구간 없음)
- `Docs/Planning/Plan_Presentation_2026-10-27.md` 1-1 — 사본은 3개였고 정본 경로는 `Assets/Main/Office Room.prefab`, `Assets/Main/Prefabs/` 사본은 삭제됨, Yeonju 사본은 남음
- `Docs/Specs/` 의 흐름 관리자(Q, UNITY-206) 명세 — 오브젝트 이름을 문자열로 적었다면 `Office Room`(공백 없음)으로. 두 플레이어를 번갈아 켜야 한다는 카메라 관찰 결과 반영

## 정리

| 대상 | 결과 |
|---|---|
| 로컬 브랜치 `claude/frosty-bartik-ab1faa` | **삭제**(`origin/main` 대비 고유 커밋 0, 세션 보관됨) |
| 로컬 브랜치 `claude/silly-bose-816365`, `claude/upbeat-shtern-0ba786` | **삭제**(둘 다 고유 커밋 0, 세션 보관됨) |
| 워크트리 `upbeat-shtern-0ba786` | 이 세션이 보기 전에 **다른 세션이 이미 git 등록을 해제**했다(21:45 경). 빈 폴더만 남았고 `rmdir` 은 "Device or resource busy" — `[S3] 검증: 증거 제출 세션당 1회 (UNITY-211)` 세션이 이 폴더를 cwd 로 잡고 있다(보관 전). **그 세션을 보관한 뒤 사용자가 폴더를 수동 삭제** |
| 워크트리 `goofy-lewin-09e5e5` | **지우지 않음.** 지시서는 detached 라고 적었지만 지금은 `feat/unity-211-evidence-per-session` 브랜치에 있고 S2 세션(PR #162 OPEN)이 쓰는 중이다. 커밋되지 않은 파일은 없음 |
| 워크트리 `focused-hodgkin-ebdc0e`, `wizardly-cerf-15d841` | 지시서 작성 뒤 새로 생긴 것(UNITY-211 통합, UNITY-206 S2). 사용 중이라 제외 |
| 워크트리 `docs-game-round` | 브레인 사용 중, 제외(지시서대로) |
| 로컬 브랜치 `claude/serene-gagarin-2eb80d`, `claude/xenodochial-hypatia-d3d208` | 머지됐지만 열려 있는 S3·S2 세션의 브랜치라 **남김**. 그 세션들이 보관된 뒤 다음 통합 세션이 삭제 |
| 빈 폴더 `.claude/worktrees/relaxed-pike-f4555e` | **이미 없다**(확인 시점에 존재하지 않음). 안내 불필요 |
| 이 라운드 브랜치 `refactor/office-room-prefab` | 사용자가 머지한 뒤 삭제. 그때 메인 트리를 `main` 으로 돌리고 `git pull --ff-only` |
