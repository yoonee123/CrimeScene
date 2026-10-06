# S2 구현 보고: 조력자 대사 트리거가 프리팹 에셋을 고치지 않게

- 작성: `[S2 HelperDialogue]` 세션, 2026-10-06
- 입력: `Docs/Specs/Helper_Dialogue_AssetGuard.md`(PR #306)
- 브랜치: `fix/helper-dialogue-asset-guard`(기준 `origin/main` `b53b02b`)
- 작업 보드 비대상(Jira 이슈 없음)

## 1. 변경 요약

대상은 `Assets/Sleepyeon/SourceCode/HelperDialogueTrigger.cs` 한 파일이다(`git diff --stat origin/main`: 이 파일 + 이 보고서).

| 명세 | 조치 |
|---|---|
| 2-1 판정 도우미 | `IsAsset(GameObject target, string fieldName)` 추가 — `target.scene.IsValid()` 가 거짓이면 에셋으로 본다. 호출마다 판정한다(캐시 없음) |
| 2-2 `ShowUI`·`HideUI` | 두 메서드에 `string fieldName` 인자를 더하고, null 검사 바로 뒤에 `if (IsAsset(targetUI, fieldName)) return;` 한 줄. 그 아래 `SetActive`·`AddComponent`·`CanvasGroup` 값 변경은 한 줄도 바뀌지 않았다 |
| 2-3 `guideText.text` | 두 자리(옛 85·92행)의 조건을 `guideText != null && !IsAsset(guideText.gameObject, nameof(guideText))` 로. `OnTriggerEnter` 의 분기(`guideText != null`)는 그대로 — 대사 순서·`WaitForSecondsRealtime`·`FinishDialogue` 흐름은 같다 |
| 2-4 경고 | `HashSet<string> warnedAssetFields` 로 필드 이름당 `Debug.LogWarning` 한 번. 문구: `'<필드>' 가 프리팹 에셋(<이름>)을 가리킨다 — 씬 오브젝트로 연결해야 보인다. 에셋은 고치지 않고 건너뛴다.` context 는 이 컴포넌트 |
| 2-5 | `playerObject` 는 판정 대상이 아니다(손대지 않음) |

**씬 오브젝트 경로가 바뀌지 않았다는 근거(diff 로)**: 씬 오브젝트면 `IsAsset` 이 첫 줄에서 `false` 를 돌려주고 부작용이 없다(경고·HashSet 기록 없음). 그러면 `ShowUI`·`HideUI` 의 나머지 본문과 `guideText.text` 대입은 옛 코드와 같은 순서로 실행된다. 나머지 diff 는 호출부에 `nameof(...)` 인자를 붙인 것뿐이다.

**바꾸지 않은 것**: 인스펙터 필드(추가·삭제·이름 변경 없음, private 필드 하나만 추가 — 직렬화 대상 아님), `FreezePlayer`, `Time.timeScale`, 커서 처리, 트리거 판정, 다른 파일. `RoomInventoryManager`·UNITY-46 손대지 않음.

## 2. 컴파일 결과

- `Unity.exe`(2022.3.62f3) `-batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, 프로세스 종료까지 대기(`Wait-Process`)
- 종료 코드 0, `error CS` **0**건, `Assembly-CSharp.dll` 생성, `Exiting batchmode successfully now!`
- 배치모드가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 커밋하지 않았다
- Play 확인은 명세 4장대로 통합(현장 틀 2단계)에서 한다: Play → 조력자 트리거 진입 → 종료 뒤 `git status` 에 `Assets/Sleepyeon/Prefab/` 이 뜨지 않고, 경고가 필드마다 한 줄씩만

## 3. 김서연에게 넘길 연결 문제 (고치지 않음)

아래 필드가 **프리팹 에셋**을 가리켜 이번 수정 뒤에는 Play 중 아무 일도 하지 않고 경고만 낸다. 대사창이 실제로 보이려면 각 필드를 **씬 쪽 UI 오브젝트**로 다시 연결해야 한다. 어느 씬 오브젝트가 맞는지는 김서연 판단이다. (연결 값은 명세 1장의 2026-10-06 `origin/main` 텍스트 확인을 옮긴 것이다 — 이 세션은 프리팹을 다시 열어 보지 않았다.)

| 프리팹 | 필드 | 지금 연결(에셋) | 해야 할 일 |
|---|---|---|---|
| `Assets/Sleepyeon/Prefab/InterragationRoom.prefab` | `dialogueText` | 외부 에셋(`be263d7d…`) | 씬의 조력자 대사창 패널로 다시 연결 |
| 〃 | `guideText` | 외부 에셋 `Text (TMP).prefab`(`fcfee175…`) | 씬의 대사 TMP 로 다시 연결 |
| 〃 | `nextUI` | 같은 프리팹 안(정상) | 없음 |
| `Assets/Sleepyeon/Prefab/Field.prefab`(5곳) | `dialogueText` | 외부 에셋 `InterragationRoom.prefab` 의 자식(`7198bf01…`) | 씬의 대사창 패널로 다시 연결 |
| 〃 | `guideText` | 외부 에셋 `Text (TMP).prefab` | 씬의 대사 TMP 로 다시 연결 |
| 〃 | `nextUI` | 대부분 비어 있음, 1곳 외부 에셋(`01a2d030…`) | 외부 에셋 1곳을 씬의 `[M]` 안내 UI 로 다시 연결(비어 있는 곳은 의도 확인) |
| `Assets/Jeong/Prefabs/Field.prefab`(위의 복사본) | 위와 같음 | 위와 같음 | 원본을 고친 뒤 복사본을 맞출지 통합·브레인이 정한다 |

## 4. 문서 영향

없음.
