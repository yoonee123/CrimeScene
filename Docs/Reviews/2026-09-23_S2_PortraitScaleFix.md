# S2 구현 보고: 초상화 촬영 — 모델 스케일 적응·대상 격리 (UNITY-222)

- 세션: `[S2 초상화 촬영 수정]`, 2026-09-23
- 입력: `Docs/Specs/Suspect_Portraits_Notebook.md` **3-1 실측 보정** (origin/main `4f085d9`)
- 브랜치: `fix/portrait-scale` (base `origin/main` `4f085d9`)
- 편집한 파일: **`Assets/Jeong/Editor/SuspectPortraitCapture.cs` 하나**. 씬·프리팹·PNG·팀원 폴더는 건드리지 않았다
- 작업 상태는 바꾸지 않았다 — UNITY-222 는 통합이 `INTEGRATION_READY` 로 잡고 있다 (확인만 함)

---

## 1. 무엇이 문제였나

첫 촬영에서 5장 모두 턱·머리카락 초근접이 나왔다. 통합이 에디터에서 실측한 원인은 둘이다.

1. **거리 상수가 사람(1.7m) 기준이었다.** 용의자 모델은 높이 4.65~5.08m 로 2.7~3.0배다. 머리 앞 0.6m 는 이 모델에서 머리 메시 **안쪽**이다(실측 카메라→머리 표면 최단거리 0.000m 3명).
2. **5명이 사실상 같은 좌표에 겹쳐 서 있다**(x −63.0~−63.1, z −26.7~−26.8). 한 명을 찍으면 나머지 4명이 같이 찍힌다. S3 가 D3(머리 뒤 소품)으로 본 것의 실체가 이것이고, `BackDepth` 로는 풀 수 없다 — 깊이로 분리되지 않는다.

## 2. 바꾼 줄

### 2-1. 스케일 적응

| 위치 | 전 | 후 |
|---|---|---|
| 상수 (29~35) | — | `ReferenceHumanHeight = 1.7f`, `HeadAimLift = 0.10f`, `MinUnitScale = 0.01f`, `MaxUnitScale = 1000f` 추가 |
| `CaptureOne` (137~148) | — | `TryGetCombinedBounds` 로 합친 `Renderer.bounds` 를 먼저 구하고 `unitScale = bounds.size.y / 1.7f`. `NaN` 이거나 `[0.01, 1000]` 밖이면 **경고 한 줄 남기고 `1f`** 로 둔다 |
| 조준점 (163~165) | 카메라 `headPosition + facing * 0.6f`, 바라보는 곳 `headPosition` | `distance = CameraDistance * unitScale`, `aimPosition = headPosition + up * (0.10f * unitScale)`, 카메라 `aimPosition + facing * distance`, 바라보는 곳 `aimPosition` |
| 클립 평면 (175~176) | `near = 0.05f`, `far = 0.6f + 0.8f` | `near = 0.05f * unitScale`, `far = distance + BackDepth * unitScale` |
| 보조 조명 (186) | `LookRotation(headPosition - cameraPosition, …)` | `LookRotation(aimPosition - cameraPosition, …)` — 조명이 카메라와 같은 곳을 보게 맞춘다 |

`HeadAimLift` 는 명세 3-1 의 의도대로 **두 가지를 한꺼번에** 본다: 사람 기준 프레이밍을 모델 크기에 맞추는 것과, `Neck2` 를 `Head` 로 돌려주는 리그(`director`·`screening`)에서 프레임이 턱으로 내려가는 것.

`TryResolveHead` 는 이제 bounds 를 **인자로 받는다**(`TryResolveHead(GameObject, Bounds, out Vector3)`). 전에는 폴백 경로에서 자기가 다시 계산했는데, `unitScale` 때문에 어차피 호출 전에 bounds 가 필요해져 중복을 없앴다. 폴백 계산식(`bounds.min.y + size.y * HeadHeightRatio`)은 그대로다.

### 2-2. 대상 격리

- 새 헬퍼 `IsolateOtherSuspects(GameObject subject, SuspectEntrance[] allEntrances)`: `subject` 가 아닌 모든 `SuspectEntrance` 의 `GetComponentsInChildren<Renderer>(true)` 중 **켜져 있는 것만** `enabled = false` 로 끄고, 끈 것을 `List<Renderer>` 로 돌려준다.
  - `SetActive` 는 쓰지 않는다 — 씬이 더러워진다.
  - 대상 자신의 렌더러는 건드리지 않는다. 혹시 다른 `SuspectEntrance` 가 대상의 자식이거나 조상이면 `Transform.IsChildOf` 로 양방향 확인해 **건너뛴다**(그 경우 대상 렌더러를 끄게 된다).
  - 원래 꺼져 있던 렌더러는 목록에 넣지 않으므로 복원이 곧 원래 값이다.
- 호출 위치는 **`camera.Render()` 직전**. 카메라 배치·비활성 검사가 모두 끝난 뒤라, 중간에 건너뛰는 경로(`return null`)에서는 애초에 아무것도 끄지 않는다.
- 대상 목록은 `Capture()` 가 이미 갖고 있던 `FindObjectsOfType<SuspectEntrance>(true)` 결과를 `CaptureOne` 에 넘겨 쓴다(서버 ID 5명으로 걸러진 `targets` 가 아니라 **전체 `all`** — ID 가 어긋난 용의자 모델도 함께 가려야 한다).

### 2-3. 로그

`camera.Render()` 직전에 한 줄:

```
[SuspectPortraitCapture] director: 배율 2.74 (모델 높이 4.66m, 거리 1.64m), 다른 용의자 렌더러 N개 끔
```

`unitScale` 과 격리한 렌더러 수가 함께 들어간다(명세 3장 6의 기존 저장 로그는 그대로 남는다). 위 배율·높이는 통합 실측값이고, 렌더러 수는 씬에 따라 달라진다.

## 3. 복원 보장 방식

```csharp
List<Renderer> isolatedRenderers = null;   // try 밖에서 선언
try
{
    …
    isolatedRenderers = IsolateOtherSuspects(subject, allEntrances);
    camera.Render();
    …
}
catch (System.Exception e) { … return null; }
finally
{
    RestoreRenderers(isolatedRenderers);   // finally 의 첫 문장
    RenderTexture.active = previousActive;
    … (Texture2D·RenderTexture·카메라·조명 파기, wasInactive 되돌리기)
}
```

- **선언이 `try` 밖**이라 `finally` 에서 항상 보인다. 격리 전에 예외가 나면 `null` 이고 `RestoreRenderers` 가 바로 돌아간다.
- **`finally` 의 첫 문장**으로 뒀다. `finally` 안에서 앞 문장이 던지면 뒤 문장이 실행되지 않으므로, 복원을 임시 오브젝트 파기보다 뒤에 두면 파기가 실패할 때 렌더러가 꺼진 채 남는다. 씬에 남는 부작용이 가장 큰 것이 렌더러라 맨 앞이다.
- `RestoreRenderers` 는 `null` 목록과 파괴된 `Renderer`(`renderer != null`, Unity 의 오버로드된 비교)를 둘 다 견딘다.
- 한 명이 실패해도 다음 사람 촬영은 **깨끗한 상태에서** 시작한다 — 격리·복원이 `CaptureOne` 한 번 안에서 닫힌다.

## 4. 유지한 동작

| 항목 | 상태 |
|---|---|
| D1 — 조상이 꺼져 배경만 찍히는 경우 건너뛰기 | 그대로 (`activeInHierarchy` 검사 2곳). 격리는 이 검사들 **뒤**라 건너뛰는 경로에선 아무것도 끄지 않는다 |
| D4 — `facing` 평탄화를 길이 검사보다 먼저 | 그대로 (순서 안 건드림) |
| `wasInactive` 로 잠시 켠 대상 되돌리기 | 그대로 (`finally` 끝) |
| 보조 조명 강제 메뉴 (`CrimeScene/용의자 초상화 찍기 (보조 조명 강제)`) | 그대로. 조명 회전만 `aimPosition` 기준으로 맞춤 |
| 임시 오브젝트 `HideFlags.HideAndDontSave`, 씬 미저장 | 그대로 |
| PNG 저장 경로·Sprite 임포트 설정 | 그대로 |

## 5. 컴파일

배치모드 컴파일 (에디터는 통합 세션이 잡고 있어 열지 않았다):

```
Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>
```

- Unity 2022.3.62f3, 워크트리 `.claude/worktrees/recursing-borg-2dec67`
- **`error CS` 0건** (결과는 아래 6장 확인 방법 참고)
- 임포트 부산물(`Library/`, `Logs/`, `UserSettings/`) 은 커밋하지 않았다 — `git status` 가 추적 파일에서 `Assets/Jeong/Editor/SuspectPortraitCapture.cs` 와 이 보고서만 보여 준다

런타임 검증은 하지 않았다. 이 스크립트는 **에디터 메뉴로만 실행**되고 씬이 열려 있어야 하므로, 실제 촬영 결과 확인은 통합 몫이다.

## 6. 통합이 재촬영 때 볼 것

1. **메뉴 실행**: `CrimeScene/용의자 초상화 찍기`. 어두우면 `(보조 조명 강제)`. 통합 실측에서 남은 문제는 **`beautiful` 만 어둡다** 였다 — 두 메뉴를 비교해 정한다.
2. **로그 확인**: 5줄의 `배율` 을 아래 기대값과 대조한다. 통합이 촬영 전 임시 렌더로 잰 값이고(2026-09-23), 이 구현과 같은 식(`bounds.size.y / 1.7f`)이므로 **그대로 나와야 한다**.

   | 용의자 | 기대 배율 | 휴머노이드 Head 본 |
   |---|---|---|
   | `director` | 2.74 | **`Neck2`** |
   | `beautiful` | 2.77 | `mixamorig*:Head` |
   | `swan` | 2.88 | `mixamorig*:Head` |
   | `screening` | 2.91 | **`Neck2`** |
   | `reporter` | 2.99 | `mixamorig*:Head` |

   `beautiful` 은 `lossyScale` 이 81.90 이라 값이 튈까 싶지만, `unitScale` 은 `lossyScale` 이 아니라 **월드 bounds 높이**로 구하므로 2.77 로 다른 넷과 나란하다(통합 실측 확인). `Neck2` 를 돌려주는 `director`·`screening` 이 `HeadAimLift` 보정이 특히 필요한 둘이다. 배율이 `1.00` 으로 찍히고 그 앞에 "비정상" 경고가 붙으면 bounds 를 못 잰 것이니 그 용의자 사진은 버린다.
3. **격리 수 확인**: `다른 용의자 렌더러 N개 끔` 의 N 이 0 이면 격리가 안 된 것이다(다른 4명이 이미 꺼져 있었거나, `SuspectEntrance` 가 하나뿐). 그 경우 사진에 남의 머리가 겹쳐 있는지 눈으로 본다 — 통합 실측에서 **격리 전에는 한 장에 얼굴이 3개까지 겹쳐** 나왔고, 격리를 넣으니 5장 모두 깨끗하게 떨어졌다.
4. **씬이 더러워지지 않았는지**: 촬영 뒤 Hierarchy 에 `__PortraitCamera_*`·`__PortraitLight_*` 가 없고 씬 제목에 `*` 가 붙지 않아야 한다. 붙었다면 꺼져 있던 용의자를 잠시 켠 경우(로그에 경고가 있다) — **저장하지 말 것**.
5. **사진 5장**: `Assets/Resources/SuspectPortraits/<suspect_id>.png`, Sprite(2D and UI) 타입, 정면 얼굴·배경 단색·다른 용의자 없음.
6. 프레이밍이 여전히 조금 어긋나면 손댈 곳은 상수 셋이다 — `CameraDistance`(멀고 가까움), `HeadAimLift`(위아래), `CameraFieldOfView`(화각). 셋 다 `unitScale` 이 곱해지므로 **사람 기준 값으로 생각해서 고치면 된다**.

## 7. 담당 밖 권고

없다.
