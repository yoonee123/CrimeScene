# S3 검증 보고: 조력자 대사 트리거가 프리팹 에셋을 고치지 않게 (PR #308)

- 작성: `[S3 검증]` 세션, 2026-10-06
- 대상: PR #308, 브랜치 `fix/helper-dialogue-asset-guard`, head `ec71e19`
- 기준: `origin/main` 의 `Docs/Specs/Helper_Dialogue_AssetGuard.md`(2장 조치, 4장 합격 기준)
- 작업 보드 비대상(Jira 이슈 없음)

## 판정: **통과**

| 등급 | 건수 |
|---|---|
| 차단 | 0 |
| 높음 | 0 |
| 낮음 | 0 |
| 정보 | 3 |

## 1. 확인 결과

### 1-1. 에셋 대상이면 아무것도 건드리지 않는다 — 충족

- `ShowUI`(121~137행)·`HideUI`(140~154행): null 검사 바로 뒤 `if (IsAsset(targetUI, fieldName)) return;`(124·143행). 그 아래 `SetActive`·`GetComponent/AddComponent<CanvasGroup>`·`alpha`·`blocksRaycasts`·`interactable` 는 모두 이 반환 뒤에 있어 에셋이면 하나도 실행되지 않는다
- `guideText.text` 쓰기 두 곳(85·92행): 조건이 `guideText != null && !IsAsset(guideText.gameObject, nameof(guideText))` 로 바뀌어 에셋이면 쓰지 않는다
- `ShowUI`·`HideUI` 의 호출부는 8곳(37·38·43·44·58·67·107·116행 — `Awake`·`Start`·`OnTriggerEnter`·`FinishDialogue`) 모두 새 시그니처로 바뀌었고, 에셋에 쓰는 다른 경로는 이 파일에 없다
- 판정 `target.scene.IsValid()`(159행): 프리팹 에셋은 씬이 없어 거짓, 씬 인스턴스·`DontDestroyOnLoad` 오브젝트는 참 — 명세 2-1 과 같다

### 1-2. 씬 오브젝트 경로는 diff 전과 같다 — 충족

줄 단위 근거:

- `IsAsset` 은 씬 오브젝트면 첫 줄(159행)에서 `false` 를 돌려주고 끝난다. HashSet 기록·로그·상태 변경이 없다(부작용 없음)
- 그러면 `ShowUI` 는 옛 코드와 같은 `SetActive(true)` → `CanvasGroup` 확보 → `alpha=1`·`blocksRaycasts=true`·`interactable=true` 순으로, `HideUI` 는 `CanvasGroup` 확보 → `alpha=0`·`false`·`false` 순으로 실행된다(diff 상 본문 줄은 변경 없음)
- `guideText.text` 대입은 조건이 `guideText != null` 에 `&& true` 가 붙은 것과 같아 옛 동작과 같다
- 나머지 diff 는 호출부에 `nameof(...)` 인자를 붙인 것뿐이다

### 1-3. 경고는 필드마다 한 번, `LogWarning` — 충족

- `warnedAssetFields.Add(fieldName)` 이 처음일 때만 `Debug.LogWarning`(161~164행). `Awake`·`Start`·`OnTriggerEnter`·코루틴 반복으로 같은 필드가 여러 번 들어와도 한 번이다
- 문구에 필드 이름, 대상 이름, "프리팹 에셋을 가리킨다 — 씬 오브젝트로 연결해야 보인다" 가 들어 있다. context 는 이 컴포넌트(`this`). `LogError` 아님
- 키는 인스턴스 필드라 트리거 컴포넌트마다 따로 센다(`Field.prefab` 5곳이면 컴포넌트마다 한 번씩 — 명세의 "필드마다"와 어긋나지 않음, 정보 I-2)

### 1-4. 직렬화·흐름 불변 — 충족

- public 필드 7개(`dialogueText`·`guideText`·`nextUI`·`playerObject`·`playerMovementScript`·`messages`·`messageTime`) 추가·삭제·이름 변경 없음. 추가된 것은 `private HashSet<string> warnedAssetFields` 하나 — `[SerializeField]` 없고 `HashSet` 은 Unity 직렬화 대상도 아니다
- `FreezePlayer`(168~226행)·`Time.timeScale`(61·110행)·커서 처리·트리거 판정(49·51행 `hasTriggered`·`CompareTag`·이름 검사)·`OnTriggerEnter` 분기(69행 `guideText != null`)·`ShowSequence`/`WaitAndFinish` 대기와 `FinishDialogue` 호출은 diff 에 없다. `guideText` 가 에셋이어도 대사 수 × `messageTime` 만큼 기다린 뒤 `FinishDialogue` 로 가는 흐름은 같다

### 1-5. diff 범위 — 충족

`git diff --stat origin/main...ec71e19`:

```
 .../Sleepyeon/SourceCode/HelperDialogueTrigger.cs  | 39 ++++++++++++------
 .../2026-10-06_S2_HelperDialogueAssetGuard.md      | 47 ++++++++++++++++++++++
 2 files changed, 74 insertions(+), 12 deletions(-)
```

코드는 한 파일, 나머지는 명세 5장이 요구한 S2 보고서다. `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 섞이지 않았다.

### 1-6. 배치모드 컴파일 — 충족(`error CS` 0, 2장)

### 1-7. S2 보고서 연결 표 ↔ 프리팹 텍스트 — 일치

`ec71e19` 의 프리팹 텍스트에서 `HelperDialogueTrigger`(스크립트 guid `5f4c96dd…`) 컴포넌트를 모두 찾아 대조했다. 씬은 보지 않았다(프리팹 인스턴스 내용은 씬 텍스트로 판단하지 않는다).

| 프리팹 | 컴포넌트 수 | `dialogueText` | `guideText` | `nextUI` | S2 표 |
|---|---|---|---|---|---|
| `Assets/Sleepyeon/Prefab/InterragationRoom.prefab` | 1 | `be263d7d…` = `interrogationUI.prefab` | `fcfee175…` = `Text (TMP).prefab` | `{fileID: 2557374763241467735}` — 같은 파일 안에 그 오브젝트 있음 | 일치 |
| `Assets/Sleepyeon/Prefab/Field.prefab` | 5 | 모두 `7198bf01…` = `InterragationRoom.prefab` | 모두 `fcfee175…` | 4곳 `{fileID: 0}`, 1곳(3365행) `01a2d030…` = `Door_M_open.prefab` | 일치 |
| `Assets/Jeong/Prefabs/Field.prefab` | 5 | 같음 | 같음 | 4곳 비어 있음, 1곳(3205행) `01a2d030…` | 일치("위의 복사본") |

## 2. 컴파일 결과

- 이 워크트리를 `ec71e19` 로 detach 한 뒤 `Unity.exe`(2022.3.62f3) `-batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, `Process.WaitForExit()` 로 프로세스 종료까지 대기(새 워크트리라 전체 임포트 포함)
- 종료 코드 **0**, `error CS` **0**건, `HelperDialogueTrigger.cs` 임포트 확인, `Csc … Assembly-CSharp.dll` 빌드·ILPostProcess 완료, `Exiting batchmode successfully now!`
- 배치모드가 바꾼 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 커밋하지 않았다
- Play 확인(명세 4장 마지막 항목)은 S3 범위가 아니다 — 통합(현장 틀 2단계)에서 한다

## 3. 정보

- **I-1** S2 표는 외부 에셋 일부를 guid 로만 적었다. 실제 파일: `be263d7d…` = `Assets/Sleepyeon/Prefab/interrogationUI.prefab`, `01a2d030…` = `Assets/Sleepyeon/Prefab/Door_M_open.prefab`. 김서연 전달 메모에 이름을 붙이면 찾기 쉽다
- **I-2** 경고 중복 방지는 컴포넌트 인스턴스 단위다. 현장에 트리거가 5개면 같은 필드 경고가 트리거마다 한 줄씩(최대 5줄) 나올 수 있다. 명세 4장 Play 확인("경고가 필드마다 한 줄씩")을 볼 때 이 점을 감안한다. 다만 각 트리거는 `Awake` 에서 `HideUI` 를 부르므로 `dialogueText`·`nextUI` 경고는 트리거 진입 전 시작 시점에 이미 나온다
- **I-3** `InterragationRoom.prefab` 의 `nextUI` 는 같은 프리팹 안 오브젝트라, 씬에 인스턴스로 놓이면 씬 오브젝트로 바뀌어 기존 경로(숨김·표시)를 그대로 탄다. 이번 수정은 이 경로에 영향이 없다. Play 확인 대상은 명세 4장 그대로(통합 단계)

## 4. 문서 영향

없음.
