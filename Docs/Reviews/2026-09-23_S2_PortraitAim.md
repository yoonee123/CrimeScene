# S2 구현 보고: 초상화 조준점을 모델 top 기준으로 (UNITY-222)

- 세션: `[S2 초상화 조준점]`, 2026-09-23
- 입력: `Docs/Specs/Suspect_Portraits_Notebook.md` **3-2** (origin/main `a84c876`)
- 범위: `Assets/Jeong/Editor/SuspectPortraitCapture.cs` 한 파일. 씬·프리팹·PNG 는 건드리지 않았다
- 브랜치: `fix/portrait-aim`

## 1. 왜

재촬영 5장 중 `beautiful` 만 얼굴이 중앙 아래로 밀렸다. 옛 규칙 `aimY = headPos.y + 0.10 * unitScale` 는 **휴머노이드 Head 본의 높이**에 기대는데, 리그마다 그 본이 머리의 다른 자리에 있다(`director`·`screening` 은 `Neck2` 를 돌려주고, `beautiful` 은 본이 머리 위쪽에 있다). 그래서 같은 규칙이 리그마다 다른 프레임을 냈다.

통합이 조준점을 모델 top 기준으로 바꿔 다시 찍은 `beautiful.png` 가 저장소에 들어가 있지만 **도구에는 그 규칙이 없어 메뉴를 다시 눌러도 재현되지 않았다.** 이 커밋이 그 빚을 갚는다.

## 2. 바꾼 줄

| 줄 | 전 | 후 |
|---|---|---|
| 상수 25 | `HeadHeightRatio = 0.94f` (머리 본 없을 때 bounds 에서 눈높이로 볼 비율) | **삭제** — 높이는 top 기준 하나뿐이라 쓸 곳이 없다 |
| 상수 32 | `HeadAimLift = 0.10f` | **`AimFromTop = 0.12f`** — 모델 top 에서 내려온 조준 높이(사람 1.7 m 기준 m). 주석에 3-2 근거를 적었다 |
| 150~152 | `if (!TryResolveHead(...)) { 경고; return null; }` | **삭제** — 옛 `TryResolveHead` 는 bounds 대체 경로가 있어 언제나 `true` 였다(도달하지 않는 분기) |
| 160 | `aimPosition = headPosition + Vector3.up * (HeadAimLift * unitScale)` | **`aimPosition = ResolveAimPosition(id, subject, subjectBounds, unitScale)`** |
| 207 | — | 로그 한 줄 추가(조준 높이·모델 top·내림폭) |
| 294~311 | `bool TryResolveHead(GameObject, Bounds, out Vector3)` | **`Vector3 ResolveAimPosition(string, GameObject, Bounds, float)`** |

핵심 규칙:

```csharp
float aimY = bounds.max.y - AimFromTop * unitScale;   // 높이는 언제나 모델 top 기준

Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
if (head != null) return new Vector3(head.position.x, aimY, head.position.z);   // x·z 만 머리 본

Debug.LogWarning($"... 휴머노이드 Head 본이 없어 조준 x·z 를 bounds 중심으로 대체합니다(높이 규칙은 같습니다).");
return new Vector3(bounds.center.x, aimY, bounds.center.z);
```

**바꾼 것은 높이뿐이다.** x·z 는 지금처럼 머리 본을 쓴다(본이 없을 때만 bounds 중심으로 대체하고, 그때는 경고를 남긴다). 대체 경로에서도 `aimY` 가 같은 식이라 **두 경로의 높이 규칙이 하나**다(지시 4).

거리·near·far·`unitScale` 계산, 대상 격리, 보조 조명, 스프라이트 임포트는 손대지 않았다.

## 3. 새 로그 한 줄 (지시 5)

용의자마다 기존 배율 줄 바로 뒤에 붙는다:

```
[SuspectPortraitCapture] beautiful: 조준 높이 1.234 = 모델 top 1.566 - 0.12 × 배율 2.77 (0.332)
```

통합이 재촬영 때 이 줄의 `모델 top` 과 `조준 높이`를 4절 표와 맞춰 보면 규칙이 그대로 돌았는지 확인된다.

## 4. 다섯 리그의 기대 조준 높이

절대 top 좌표는 워크트리에 에디터가 없어 재지 못했다(배치모드 컴파일만 했다). 3-1·3-2 의 통합 실측값(배율, 옛 `(top − 조준점)/배율`)으로 **top 기준 내림폭**을 계산한 표다 — 새 조준 높이는 언제나 `모델 top − 내림폭`이다.

| id | 배율 `unitScale` | 모델 높이 (= 1.7 × 배율) | **새 내림폭 `0.12 × 배율`** | 옛 내림폭 `k × 배율` (k = 3-2 실측) | 조준점 이동 (새 − 옛) |
|---|---|---|---|---|---|
| director | 2.74 | 4.66 m | **0.329 m** | 0.340 m (k 0.124) | **+0.011 m** (위, 거의 없음) |
| beautiful | 2.77 | 4.71 m | **0.332 m** | 0.177 m (k 0.064) | **−0.155 m** (아래) |
| swan | 2.88 | 4.90 m | **0.346 m** | 0.302 m (k 0.105) | **−0.043 m** (아래) |
| screening | 2.91 | 4.95 m | **0.349 m** | 0.396 m (k 0.136) | **+0.047 m** (위) |
| reporter | 2.99 | 5.08 m | **0.359 m** | 0.347 m (k 0.116) | **−0.012 m** (아래, 거의 없음) |

읽는 법: 조준점이 **아래로** 가면 카메라가 더 낮은 곳을 보므로 얼굴이 프레임에서 **위로** 올라온다.

- 잘 나온 넷은 1.1~4.7 cm 만 움직인다(모델 높이의 0.2~1.0 %). 3-2 가 "거의 움직이지 않는다" 고 적은 것과 맞는다
- `beautiful` 만 15.5 cm(모델 높이의 3.3 %) 아래로 간다 — 중앙 아래로 밀렸던 얼굴이 이만큼 올라온다. 이 한 장이 이번 수정의 대상이다

## 5. 검증

| 항목 | 결과 |
|---|---|
| 배치모드 컴파일 (`Unity.exe -batchmode -quit -nographics`, 2022.3.62f3) | 종료 코드 0, 로그 `error CS` **0건**. `Assembly-CSharp-Editor.dll` 정상 빌드 |
| 임포트 부산물 | `.vscode/settings.json` 이 배치 실행으로 바뀌어 **원복**. 커밋 대상은 `.cs` 한 파일뿐 |
| 미사용 심볼 | `HeadAimLift`·`HeadHeightRatio`·`TryResolveHead` 잔존 참조 0건 (grep) |
| 런타임 촬영 | **못 했다** — 워크트리에 에디터가 없고, 에디터는 통합 세션이 쓰고 있어 열지 않았다 |

## 6. 통합이 재촬영으로 확인할 것

1. 메뉴 **`CrimeScene/용의자 초상화 찍기 (보조 조명 강제)`** 를 눌러 5장을 다시 찍는다(3-1 결론대로 보조 조명 강제)
2. 콘솔의 새 로그 줄에서 **`모델 top`·`조준 높이`·내림폭**을 읽어 4절 표와 맞는지 본다. 배율은 3-1 재촬영 실측(2.74~2.99)과 같아야 한다
3. **`beautiful.png` 가 저장소에 있는 사진과 사실상 같은 프레임인지** 확인한다 — 이게 이번 수정의 성공 기준이다(통합이 임시 렌더로 따로 찍었던 그 구도가 도구로 재현돼야 한다)
4. 나머지 넷(`director`·`reporter`·`swan`·`screening`)이 1~5 cm 안에서만 움직였는지 — 눈에 띄게 달라졌으면 실측 `k` 값이나 top 이 그새 바뀐 것이니 알려 달라
5. 어떤 용의자에서 `휴머노이드 Head 본이 없어 …` 경고가 나오면 그 리그는 x·z 가 bounds 중심으로 대체된 것이다. 얼굴이 좌우로 치우칠 수 있으니 보고해 달라
6. 씬은 저장하지 않는다(도구가 임시 오브젝트만 만들었다 지운다). PNG·`.meta` 커밋은 통합 몫이다

## 7. 남긴 것 / 경계

- 명세 3-2 는 이 커밋으로 반영됐다. 문서의 "미반영 — S2 후속" 표시를 걷는 것은 **브레인** 몫이다(S2 는 `Docs/Specs/` 를 고치지 않는다)
- 작업 보드는 건드리지 않았다(UNITY-222 는 통합이 잡고 있다)
- `AimFromTop = 0.12f` 는 통합이 0.10/0.12/0.14 를 비교해 고른 값이다. 다시 조정할 일이 생기면 상수 한 줄만 고치면 된다
