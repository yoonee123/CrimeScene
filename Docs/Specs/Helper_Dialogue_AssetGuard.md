---
role: S2
---
# 명세: 조력자 대사 트리거가 프리팹 에셋을 고치지 않게 한다

- 작성: `[브레인]` 세션, 2026-10-06. **상태: 확정.** 근거: `Handoff/Handoff_2026-10-06_FieldRound.md` 1장, 2026-10-06 통합 중 실측(김서연 프리팹 2개가 Play 중 저장됨)
- Jira: **새 이슈 없음**(사용자 지시, 2026-10-06). 그래서 작업 보드 비대상이다 — `task:` 를 적지 않는다. 김서연 알림·UNITY-227 코멘트는 사용자가 따로 한다
- 대상 파일: **`Assets/Sleepyeon/SourceCode/HelperDialogueTrigger.cs` 하나.** 김서연 폴더다 — `CLAUDE.md` 3-1절(확인 후 편집)에 따라 편집마다 사용자 확인을 받는다
- 씬·프리팹·`.meta`·서버 변경 없음. 머지는 **사용자**(`guard.json` 의 `merge_deny` 에 팀원 폴더)

---

## 1. 무엇이 문제인가

이 컴포넌트의 참조 필드가 **씬 오브젝트가 아니라 프리팹 에셋**을 가리킨다. 2026-10-06 `origin/main` 기준 텍스트로 확인한 연결(외부 guid = 다른 에셋 파일):

| 프리팹 | `dialogueText` | `guideText` | `nextUI` |
|---|---|---|---|
| `Assets/Sleepyeon/Prefab/InterragationRoom.prefab` | 외부 에셋(`be263d7d…`) | 외부 에셋 `Text (TMP).prefab`(`fcfee175…`) | 같은 프리팹 안(정상) |
| `Assets/Sleepyeon/Prefab/Field.prefab`(5곳) | 외부 에셋 `InterragationRoom.prefab` 의 자식(`7198bf01…`) | 외부 에셋 `Text (TMP).prefab` | 대부분 비어 있음, 1곳 외부 에셋(`01a2d030…`) |
| `Assets/Jeong/Prefabs/Field.prefab`(위의 복사본) | 같음 | 같음 | 같음 |

그 상태에서 `ShowUI`·`HideUI`(120~151행)가 `AddComponent<CanvasGroup>()`·`SetActive`·`alpha` 를, `ShowSequence`(84~92행)가 `guideText.text` 를 **에셋에 직접** 쓴다. Play 중 에셋이 더럽혀지고 에디터가 저장하면 디스크의 프리팹이 바뀐다. 2026-10-06 에 `Door_M_open.prefab`(`CanvasGroup` 추가)과 `InterragationRoom.prefab`(`guideText` 참조 끊김)이 이렇게 저장됐다(되돌림, 커밋 안 됨).

**덧붙여**: 에셋은 화면에 그려지지 않으므로 지금 이 연결로는 **대사창이 원래 보이지 않는다.** 그건 연결(프리팹) 문제라 이 작업의 범위가 아니다 — 3장.

## 2. 조치 — 스크립트만, 에셋이면 손대지 않는다

1. **씬 오브젝트 판정 도우미**를 하나 둔다: `GameObject` 의 `scene.IsValid()` 가 거짓이면 에셋으로 본다(프리팹 에셋은 씬이 없다. `DontDestroyOnLoad` 오브젝트는 유효하다)
2. `ShowUI`·`HideUI` 는 대상이 **에셋이면 아무것도 하지 않고 돌아간다** — `SetActive`·`AddComponent`·`CanvasGroup` 값 변경 전부. 대상이 씬 오브젝트면 **지금 동작을 한 줄도 바꾸지 않는다**(런타임 `AddComponent` 를 씬 인스턴스에 하는 것은 저장되지 않으므로 그대로 둔다)
3. `guideText.text` 를 쓰는 두 자리(85·92행)도 `guideText.gameObject` 가 에셋이면 쓰지 않는다. `OnTriggerEnter` 의 분기(68행 `guideText != null`)는 **바꾸지 않는다** — 대사 순서·대기 시간·`FinishDialogue` 흐름이 지금과 같아야 한다
4. 에셋을 만나면 **`Debug.LogWarning` 을 필드마다 한 번만** 낸다(같은 필드로 반복 호출돼도 한 번). 문구에 필드 이름과 "프리팹 에셋을 가리킨다 — 씬 오브젝트로 연결해야 보인다" 는 뜻을 담는다. `LogError` 가 아니다
5. 판정은 `Awake` 에서 한 번 계산해 캐시해도 되고 호출마다 해도 된다(S2 판단). 단 `playerObject` 처럼 런타임에 채워지는 필드는 대상이 아니다

**바꾸지 않는 것**: `FreezePlayer`, `Time.timeScale`, 커서 처리, 트리거 판정(`CompareTag`·이름 검사), 인스펙터 필드(추가·삭제·이름 변경 금지 — 직렬화가 깨진다), 다른 파일. `RoomInventoryManager` 커서 4줄과 UNITY-46 은 건드리지 않는다.

## 3. 보고서에 적을 것 (김서연에게 넘길 연결 문제)

S2 는 고치지 않고 **보고서에 표로** 남긴다: 1장 표의 각 필드를 씬 쪽 UI 오브젝트로 다시 연결해야 대사창이 실제로 보인다는 것. 어느 씬 오브젝트가 맞는지는 김서연 판단이다. 브레인이 이 표를 김서연 전달 메모로 쓴다.

## 4. 합격 기준

- 배치모드 컴파일 `error CS` 0(`CLAUDE.md` 6장)
- diff 가 `HelperDialogueTrigger.cs` 한 파일뿐이고, 씬 오브젝트 경로의 동작이 바뀌지 않았음을 diff 로 설명할 수 있다
- 배치모드가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 커밋하지 않는다
- **Play 확인은 통합(현장 틀 2단계)에서 한다**: Play → 조력자 트리거 진입 → 종료 뒤 `git status` 에 `Assets/Sleepyeon/Prefab/` 이 뜨지 않고, 경고가 필드마다 한 줄씩만 나온다

## 5. 산출물

- 브랜치 `fix/helper-dialogue-asset-guard`, 커밋 첫 줄 `[Fix] 조력자 대사 트리거가 프리팹 에셋을 고치지 않게`, PR(`--base main`). **머지하지 않는다**
- 보고서 `Docs/Reviews/2026-10-06_S2_HelperDialogueAssetGuard.md` — 변경 요약, 컴파일 결과, 3장 연결 표
