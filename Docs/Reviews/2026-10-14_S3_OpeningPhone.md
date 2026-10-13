# S3 검증 보고: 오프닝 전화 연출 — 벨 반복·수신음·통화 대사·문 열림 신호 (UNITY-253, PR #433)

- 작성: `[S3]` 세션, 2026-10-14
- 대상: PR #433 `feat/unity-253-opening-phone`, **검증한 head `ffdc7361e30c43a0b223aebb67e07f84901d8c8e`** (merge-base `bc51b89`. 그 뒤 main(`08730e4`)의 변경은 `Assets/Yeonju/`·`Office Room.prefab` 에 닿지 않고, `git merge-tree` 충돌 없음)
- 기준: 명세 `Docs/Specs/Opening_Phone.md`(origin/main), `Docs/205_audio_sequence.md` 2장, `Docs/Specs/Field_Flow_Timer.md` 4장·`Assets/Jeong/Scripts/ZoneDoor.cs`(PR #418 브랜치 `feat/unity-97-field-flow` — 아직 main 에 없음), S2 보고 `Docs/Reviews/2026-10-13_S2_OpeningPhone.md`(PR 브랜치)
- 방법: 워크트리에서 PR head 를 detached 로 체크아웃해 읽고 배치모드로 컴파일했다(메인 트리는 건드리지 않음). 키 입력·소리·UnityEvent 연결은 에디터가 없어 실행하지 않았다 — 통합 Play 확인 몫(7장, S2 보고서 4장 8번)

## 판정: **통과**

막는 결함 없음. 명세 2장 1~7 이 모두 코드에 있고, `onCallFinished` 는 구조상 한 번만 나간다. 발견 둘은 경미·정보다(표기 하나, 통합 확인 때 볼 것 하나).

## 1. 근거

| 항목 | 결과 |
|---|---|
| 배치모드 컴파일 (Unity 2022.3.62f3, Library 없는 첫 임포트, 프로세스 종료까지 대기) | **스크립트 컴파일 성공, `error CS` 0건**. Bee `Csc` 가 `Assembly-CSharp.dll` 을 컴파일했고(`Library/Bee/.../Assembly-CSharp.rsp` 에 `Assets/Yeonju/PhoneTrigger.cs` 포함, `Assets/Yeonju` 에 asmdef 없음) `*** Tundra build success`. 결과 `Library/ScriptAssemblies/Assembly-CSharp.dll` 메타데이터에 새 멤버 9개(`onCallFinished`·`acceptAudioSource`·`callLines`·`lineSeconds`·`doorGuide`·`answerKey`·`BeginCall`·`UpdateCall`·`FinishCall`)가 들어 있다. 로그에 `warning CS` 줄 없음. **다만 에디터는 컴파일이 끝난 뒤 에셋 임포트 중에 C 드라이브 여유 공간 부족(남은 0.45 GB)으로 `Failed to write the asset file` 이 이어지다 네이티브 크래시(종료 코드 139)로 끝나, `Exiting batchmode successfully` 는 찍히지 않았다** — 컴파일과 무관한 환경 문제다(9장). 추적 파일 변경 0 |
| 변경 범위 `git diff --stat origin/main...HEAD` | **2 파일** — `Assets/Yeonju/PhoneTrigger.cs`(+106 −9), `Docs/Reviews/2026-10-13_S2_OpeningPhone.md`(+88). **다른 스크립트·프리팹·씬·`.meta` 0**. GitHub 의 PR 파일 목록도 같은 둘 |
| 3-1 "범위를 넘지 않는다" | diff 의 지운 줄 9줄은 모두 명세가 바꾸라고 한 곳이다 — `StartPhoneRinging` 본문(1번), 받은 뒤 `Update` 조기 반환(6번), 안내 문구 `M키`·`KeyCode.M`(2·7번), "전화를 받았습니다" + `Invoke(HideMessage, 3)`(4번 "그 자리"). `OnTriggerEnter`/`OnTriggerExit`·`Start`·`ShowMessage`·`HideMessage`·이동 판정은 한 글자도 바뀌지 않았다. 리팩터링·정리 없음 |
| 인코딩 | 저장소 blob 기준 **고치기 전·후 모두 UTF-8 BOM 하나(`EF BB BF` 다음 바로 `using`), 줄 끝 LF(CR 0), 마지막 줄 `}` 뒤 줄바꿈 없음** — 같다(`core.autocrlf=true` 라 Windows 작업 트리에서는 CRLF). `iconv -f UTF-8` 통과, 한글 깨짐 없음. diff 에 바뀌지 않은 줄이 통째로 바뀐 hunk 없음 |
| 문구 | `callLines` 4줄과 `doorGuide` 가 명세 3장·2장 4번 문구와 **글자 단위로 같다**(스크립트로 대조). 안내 자막 폰트 `Assets/Jeong/Font/PRETENDARD-BLACK SDF.asset`(`phoneText` 가 쓰는 폰트)에 대사·안내의 글자 123종이 **모두 있다**(`—` U+2014, `혜` 포함) — 네모 글자 없음 |
| 기존 직렬화 값과의 관계 | `Assets/Main/Office Room.prefab` 의 `PhoneTrigger`(fileID `7866805762728544748`)에는 `phonePanel`·`phoneText`·`ringtoneAudioSource` 셋만 저장돼 있고, `Main_Scene.unity` 에 이 컴포넌트를 덮어쓰는 항목이 0이다(PR head 와 최신 origin/main 둘 다). 그래서 새 필드는 코드 기본값(E·대사 4줄·2.5·문 안내)으로 들어온다. `Office Room.prefab` 은 중첩 프리팹이 없어(`m_SourcePrefab` 0) 프리팹 텍스트 판단이 유효하다 |

## 2. 명세 2장 대조

줄 번호는 PR head 의 `Assets/Yeonju/PhoneTrigger.cs`.

| # | 명세 | 코드 | 확인 |
|---|---|---|---|
| 1 | 벨 반복 — `StartPhoneRinging()` 에서 `loop = true` 후 재생, 받으면 멈춤 | `loop = true` 72, 재생 중이 아닐 때만 `Play()` 74–77. 받는 순간 재생 중이면 `Stop()` 131–134 | ✅ |
| 2 | 받는 키 `[SerializeField] KeyCode answerKey = KeyCode.E`, 안내 문구의 키 이름도 이 값 | 필드 13, 입력 `Input.GetKeyDown(answerKey)` 126, 안내 `$"…{answerKey}키를 눌러…"` 122 → `KeyCode.E.ToString()` = `E` 라 "E키를 눌러" | ✅ |
| 3 | 수신음 `public AudioSource acceptAudioSource`, 받는 순간 `Play()`, 비어 있으면 건너뜀 | 필드 17, `null` 확인 후 `Play()` 137–140 | ✅ |
| 4 | 통화 대사 `callLines`(⚠2)·`lineSeconds = 2.5f`(⚠2), `phonePanel`/`phoneText` 에 한 줄씩 → 마지막 뒤 `doorGuide` 를 띄우고 그대로 둔다. 조작은 막지 않는다 | 필드 19–34. 받는 프레임에 첫 줄(`BeginCall` 148–161) → `UpdateCall` 이 `lineSeconds` 마다 다음 줄(165–183) → 4줄 뒤 `FinishCall` 이 `doorGuide`(186–193). 패널을 끄는 코드가 받은 뒤에는 없다(`HideMessage` 호출처 0). 플레이어·커서를 건드리는 줄 없음. 대사가 비면 바로 문 안내(158–160) | ✅ |
| 5 | `UnityEvent onCallFinished`, 문 안내를 띄우는 순간 **한 번** `Invoke()`. `ZoneDoor` 를 참조하지 않는다 | 필드 38, 호출 192. `ZoneDoor` 참조 0 — 추가 `using` 은 `UnityEngine.Events` 하나 | ✅ (3장) |
| 6 | 트리거 밖으로 나가도 받은 뒤의 대사·안내는 계속. 받기 전에만 패널을 끈다 — 그대로 | 받은 뒤 `Update` 는 `isPlayerNear` 를 보지 않고 `UpdateCall()` 만(108–112). `OnTriggerExit` 98 `!hasAnswered` 조건 그대로 | ✅ |
| 7 | 그 밖(트리거 판정·이동 시 안내)은 그대로, "M키" 만 2번 키 이름으로 | 81–103·118–120 변경 없음, 문구는 122 의 키 이름만 | ✅ |

## 3. `onCallFinished` 가 정확히 한 번인가

- **한 번만 들어가는 길.** `BeginCall` 은 `!hasAnswered` 분기 안에서 `hasAnswered = true` 직후에만 불린다(128·142) — 받기는 한 번. `FinishCall` 은 첫 줄 `if (callFinished) return; callFinished = true;`(188–189) 뒤에 `Invoke` 하고, `UpdateCall` 도 첫 줄에서 `callFinished` 면 돌아간다(167). 그래서 대사 수가 0이든 4든, `lineSeconds` 가 0 이하여도 신호는 한 번이다
- **꺼졌다 켜져도.** `PhoneTrigger` 에 `OnEnable`/`OnDisable` 이 없고 진행 상태(`hasAnswered`·`callLineIndex`·`callLineTimer`·`callFinished`)는 인스턴스 필드라 꺼져도 남는다. 꺼진 동안은 `Update` 가 돌지 않아 멈췄다가 다시 켜지면 그 자리부터 이어지고 신호는 그때 한 번 나간다(S2 판단 1 — 코루틴이었다면 꺼질 때 죽어 신호가 영영 오지 않는다). `Start` 는 처음 켜질 때 한 번뿐이라 재진입 때 패널을 다시 끄지도 않는다
- **트리거 밖으로 나가도.** 위 2장 6번 — 받은 뒤의 진행은 `isPlayerNear` 와 무관하다
- **다시 하기.** `GameRestart` 는 `SceneManager.LoadScene` 으로 씬을 다시 불러온다(`Assets/Jeong/Scripts/GameRestart.cs:239·245`) — 새 인스턴스라 한 판에 한 번이다. `ZoneDoor` 도 같은 이유로 초기값(`startLocked`)으로 돌아간다(`Field_Flow_Timer.md` 4장)
- **`ZoneDoor.Unlock()` 이 `Awake` 뒤인가(명세 2장 5번, S2 판단 4).** PR #418 의 `ZoneDoor` 는 `Awake` 에서 `IsLocked = startLocked`, `Unlock()` 은 `IsLocked = false` 만 하고 다시 잠그지 않는다. `Unlock` 은 `PhoneTrigger.Update` 안에서만 나가므로 `Office Room` 이 켜져 있어야 하고, 받은 뒤 최소 `callLines.Length × lineSeconds`(기본 10초) 뒤다. 같은 `SetActive` 로 함께 켜진 오브젝트의 `Awake` 는 어느 `Update` 보다 먼저 끝나므로, **문이 `Office Room` 과 함께 켜져 있기만 하면** 순서가 맞다. S2 보고서 4장 3번의 조건(문만 따로 늦게 켜지 말 것)이 정확하다

## 4. 브레인이 받아들인 S2 판단 7건 — 명세 2장을 해치는가

| S2 판단 | 명세 2장에 미치는 영향 |
|---|---|
| 1. `Update` 누적 시간으로 대사 진행 | 해치지 않는다. 오히려 "꺼졌다 켜져도 한 번"을 보장한다(3장). `Time.timeScale = 0` 동안 멈추는 것은 코루틴 `WaitForSeconds` 와 같다 |
| 2. `StartPhoneRinging` 의 받은 뒤 가드 | 해치지 않는다. 받은 뒤 다시 불리면 반복 벨을 멈출 곳이 없어지는 구멍을 막는다. 정상 흐름에서는 `OpeningSequence` 가 한 번만 부른다(`OpeningSequence.cs:145`, 호출처 이 하나뿐) |
| 3. 이미 재생 중에도 `loop` 맞춤 | 해치지 않는다. 1번 "받을 때까지 반복"을 더 넓게 지킨다 |
| 4. Unlock 시점 근거 | 맞다(3장 마지막 항목) |
| 5. 받기 전 조건은 그대로 | 해치지 않는다(7번 "그 밖은 바꾸지 않는다"). 다만 벨이 울리기 전에 받으면 2번 가드 때문에 벨이 아예 울리지 않고 대사·신호는 정상으로 나간다 — 독백 동안 `OpeningSequence` 가 플레이어 스크립트를 모두 꺼 두므로(`OpeningSequence.cs:47–63`) 플레이어가 처음부터 트리거 안에 놓이지 않는 한 생기지 않는다. 통합 Play ①② 가 잡는다 |
| 6. 안 쓰는 `HideMessage()` 남김 | 해치지 않는다. 미사용 private 메서드는 C# 컴파일 경고 대상이 아니다(분석기 IDE0051 만) — 컴파일 결과 1장 |
| 7. ⚠ 값 그대로 | 해치지 않는다. 값은 명세와 같다(1장 문구 대조). 표기 하나는 N1 |

## 5. 발견

| # | 심각도 | 위치 | 내용 · 재현 | 조치 |
|---|---|---|---|---|
| N1 | 경미 (동작 무관) | `Assets/Yeonju/PhoneTrigger.cs:12` 툴팁, S2 보고서 3장 7번·4장 9번·**6장 마지막 문장**·7장 첫 항목 | 받는 키 E 는 명세 2장 2번·6장에서 **사용자 확정(2026-10-13)** 인데, 툴팁은 "⚠ 확인 필요", S2 보고서는 "키는 통합 때 사용자 확인을 받는 제안값"·"(⚠1 확정 시)" 로 적었다. 값(E)은 맞다 | 코드 재작업 불요. **6장 단락을 채연주 티켓에 남길 때 마지막 문장을 "받는 키 E 는 사용자 확정, 대사 문구·속도만 통합 때 확인하는 제안값입니다" 로 고쳐 남긴다**(브레인). 툴팁은 다음에 채연주 폴더를 손볼 때 정리 후보 |
| N2 | 정보 | `PhoneTrigger.cs:186–202` | 문 안내는 끄는 코드가 없어 `Office Room` 이 꺼질 때 함께 사라진다(`phonePanel` 은 프리팹 내부 오브젝트 — fileID `3989017036134607335` 가 같은 프리팹 안에 있음). 검증 메뉴·데모 도구로 오프닝에 **다시 들어오면** 문 안내가 그대로 다시 보인다(문도 이미 풀려 있어 흐름은 맞다). 정상 흐름(다시 하기 = 씬 재로딩)에서는 해당 없음 | 통합 Play ④ 때 문으로 나간 뒤 현장 화면에 안내가 남지 않는지만 본다 |

## 6. S2 보고서 6장 "채연주에게 남길 단락" 사실 대조

| 단락의 말 | 사실 |
|---|---|
| 벨 23초 뒤 끊김·수신음 없음·받은 뒤 설명 없음 | `205_audio_sequence.md` 2장 ⚠ 셋과 같다 ✅ |
| ① `loop = true`, 받으면 멈춤, 받은 뒤엔 다시 안 울림 | 72·131–134·67 ✅ |
| ② M → E, 인스펙터에서 바꿀 수 있고 안내 문구도 이 키 | `[SerializeField]` 13·122·126 ✅ |
| ③ `acceptAudioSource` 로 받는 순간 수신음 | 137–140 ✅ (인스펙터 연결은 통합 몫 — 연결 전에는 건너뛴다) |
| ④ 대사 4줄 2.5초씩, 마지막에 문 안내를 남김 | ✅ 문구까지 명세와 같다 |
| ⑤ `onCallFinished` 한 번, 통합이 인스펙터로 문 잠금 해제를 잇는다 | 192·188–189 ✅ |
| 트리거 판정·이동 시 안내 조건 그대로, 인코딩(UTF-8 BOM·CRLF) 그대로 | ✅ (저장소 blob 은 LF, Windows 작업 트리에서 CRLF — 둘 다 전과 같다) |
| `HideMessage()` 남김 | ✅ |
| **"대사 문구·속도·키는 … 제안값"** | ❌ **키는 사용자 확정**이다 — N1. 남길 때 고친다 |

## 7. 통합에 넘길 것

S2 보고서 4장 통합 메모 1~9 가 명세 4장과 맞다. 통합 지시 `Docs/Integration/Integration_2026-10-14_OpeningNotebookLogin.md` 가 이미 담은 것(착수 조건 ④ 사무실 문에 `ZoneDoor` 가 있을 것 — PR #418 선행, 2장 "문이 `Office Room` 과 함께 켜져 있는지")은 3장 근거로 맞다. 이 검증에서 더할 것은 아래뿐이다.

1. Play ④ 에서 문으로 나간 뒤 현장 화면에 문 안내 자막이 남지 않는지 본다(N2)
2. 이 PR 은 `ZoneDoor` 를 참조하지 않으므로 PR #418 과 머지 순서가 바뀌어도 컴파일은 된다. 순서가 필요한 것은 인스펙터 연결뿐이다
3. 3층(사용자): 대사 문구·속도(2.5초)만. 받는 키 E 는 확정이라 다시 묻지 않는다

## 8. 문서 영향

S2 보고서 7장 목록이 맞다. 덧붙일 것: `100_game_design.md` 조작 표의 전화 받기 E 는 "⚠1 확정 시" 가 아니라 **확정**이므로 통합 뒤 바로 반영한다(N1).

## 9. 환경 메모 — C 드라이브 여유 공간

- 검증 중 C 드라이브 여유가 **0.45 GB** 까지 떨어졌다(2026-10-14 새벽). 이 워크트리의 배치모드 임포트가 만든 `Library/` 가 약 3.5 GB 이고, 임포트는 공간 부족으로 중간에 멈췄다
- 이 상태에서는 다른 워크트리의 배치모드 컴파일과 메인 트리 에디터의 임포트·저장도 실패할 수 있다. **통합 착수 전에 공간을 확보해야 한다**
- 이 워크트리(`inspiring-elion-07bb17`)의 `Library/` 는 생성물이라 지워도 되지만, `rm -rf` 는 막혀 있어 이 세션은 지우지 않았다(차단 우회 금지). 세션 보관 뒤 7단계 정리에서 워크트리째 지워지면 함께 사라진다 — 그 전에 공간이 필요하면 사용자가 지운다
