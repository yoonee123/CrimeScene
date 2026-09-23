# S3 검증 보고: 수첩 용의자 목록 썸네일·요약 (UNITY-224)

- 세션 `[S3] 수첩 용의자 목록 검증`, 2026-09-23. 대상 **PR #252** `feat/notebook-suspect-list`, head `33ee545`
- 기준: `Docs/Specs/Suspect_Notebook_Layout.md` **3장**(`origin/main` = `44bbeae`, 요약 규칙은 2026-09-23 수정판 = 첫 마침표 뒤 나머지)
- S2 보고: `Docs/Reviews/2026-09-23_S2_NotebookSuspectList.md`(PR 브랜치 안)
- 이 세션은 워크트리라 에디터가 없다 — **배치모드 컴파일 + 코드 대조 + 씬 파일 확인**까지다. Play 확인(명세 5장)은 통합 몫

---

## 1. 판정

**통과 (채택 권고).** 명세 3장 다섯 항목이 모두 구현됐고, 요약 규칙은 경계값 18가지를 실제로 돌려 전부 명세와 일치했다. 컴파일 `error CS` 0 · `warning CS` 0.

결함 **1건(경미)** 과 참고 3건이 있다. 경미 1건은 콘솔 경고 한 줄이고 기능에 영향이 없으며 통합이 인스펙터를 연결하면 사라지므로, **이번 채택을 막지 않는다**고 본다(채택 판단은 브레인).

## 2. 변경 범위

```
git diff --stat origin/main...33ee545
 Assets/Jeong/Scripts/SuspectNotebookTab.cs        | 121 +++++++++++++++++--
 Docs/Reviews/2026-09-23_S2_NotebookSuspectList.md | 135 ++++++++++++++++++++++
 2 files changed, 247 insertions(+), 9 deletions(-)
```

담당 폴더(`Assets/Jeong/`)와 `Docs/Reviews/` 뿐이다. 씬·프리팹·팀원 폴더·`Packages`·`ProjectSettings` 는 손대지 않았다. `ApplyLabels` 가 `ApplyList` 로 바뀌었으나 **private 이고 저장소 어디에서도 밖에서 부르지 않는다**(`grep -rn "ApplyLabels" Assets --include=*.cs` 로 확인, 이 파일 밖 0건).

## 3. 컴파일

```
Unity.exe -batchmode -quit -nographics -projectPath <이 워크트리> -logFile <로그>
```

Unity **2022.3.62f3**. `Library` 가 없는 워크트리라 전체 임포트부터 돌았다(약 10분).

| 항목 | 결과 |
|---|---|
| `error CS` | **0** |
| `warning CS` | **0** |
| `Assembly-CSharp.dll` | **새로 컴파일됨** — `[716/672 2s] Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll` (캐시 히트 아님) |
| 종료 | `Exiting batchmode successfully now!` / `return code 0` |

임포트 부산물 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`(줄바꿈만) 은 `git checkout --` 로 원복해 작업 트리를 깨끗이 두었다.

## 4. 명세 3장 대조

| 명세 | 구현 | 판정 |
|---|---|---|
| 3-1 `suspectButtonIcons`(`Image[]`, 선택) 추가, 버튼과 같은 순서 | `SuspectNotebookTab.cs:29` | ✅ |
| 3-2 스프라이트 주입, 없으면 그 `Image` 를 끈다 | `ApplyRowIcons()` `:272-292`. `sprite` 주입 후 `enabled = true`, null 이면 `enabled = false`(`GameObject` 는 끄지 않는다 — 큰 초상화 `Show()` `:232-244` 와 같은 규칙) | ✅ |
| 3-2 **큰 초상화와 같은 캐시** | 같은 `LoadPortrait()` `:375-385` 를 부른다 → `portraitCache` `:77` 공유. 없는 것도 null 로 캐시하므로 `Resources.Load` 와 "초상화 없음" 로그는 용의자당 1회 | ✅ |
| 3-3 `subtitleTexts`(`TMP_Text[]`, 선택) 추가 | `:31`, `ApplyRowSubtitles()` `:295-307` | ✅ |
| 3-3 요약 규칙 | `RowSummary()` `:314-331`. 아래 5절에서 경계값으로 확인 | ✅ |
| 3-4 길이 불일치 시 경고 한 줄 + 있는 만큼만 | `WarnOnLengthMismatch()` `:334-352`, 각 루프가 `i >= suspects.Count`·`[i] == null` 을 먼저 거른다. 경고는 `lengthWarned` 로 한 번만 | ⚠ D1(6절) |
| 3-5 **그 밖의 동작 무변경** | 7절 | ✅ |

## 5. 요약 규칙 경계값 — 실제로 돌려 본 결과

`RowSummary()` 는 `static` 순수 함수라 본문을 그대로 떼어 .NET(`Add-Type`)에서 컴파일해 돌렸다. 같은 `IndexOfAny`·`Substring`·`Trim` 이므로 Unity 의 동작과 같다.

| 들어온 값 | 나온 값 | 길이 | 명세 |
|---|---|---|---|
| `26세 여성. 미인대회 참가자(경기 진)` | `미인대회 참가자(경기 진)` | 14 | ① ✅ |
| `26세 여성.작년 미인대회 진 출신 스태프`(마침표 뒤 공백 없음) | `작년 미인대회 진 출신 스태프` | 16 | ① ✅ |
| `마침표가 전혀 없는 프로필` | `마침표가 전혀 없는 프로필` | 14 | ② ✅ |
| `26세 여성.` (마침표가 **맨 끝**) | `26세 여성.` (전체, 마침표 포함) | 7 | ② ✅ |
| `26세 여성.   ` (마침표 뒤가 공백뿐) | `26세 여성.` | 7 | ② ✅ |
| `.미인대회 참가자` (마침표가 **맨 앞**) | `미인대회 참가자` | 8 | ① ✅ |
| `.` (마침표 하나뿐) | `.` | 1 | ② ✅ |
| `26세 여성. 기자. 비스패치 소속` (**마침표 여러 개**) | `기자. 비스패치 소속` | 11 | ① **첫** 마침표만 ✅ |
| `26세 여성\n미인대회 참가자` (**줄바꿈만**) | `미인대회 참가자` | 8 | ① ✅ |
| `26세 여성\n` (줄바꿈이 맨 끝) | `26세 여성` | 6 | ② ✅(앞선 `Trim()` 이 떨군다) |
| `26세 여성\r\n미인대회` (CRLF) | `미인대회` | 4 | ① ✅ |
| `가`×24 (**정확히 24자**) | `가`×24, `…` **없음** | 24 | ③ ✅ |
| `가`×25 | `가`×24 + `…` | 25 | ③ ✅ |
| `26세 여성. ` + `나`×24 (뒤가 정확히 24자) | `나`×24 | 24 | ①③ ✅ |
| `26세 여성. ` + `나`×25 | `나`×24 + `…` | 25 | ①③ ✅ |
| `""` · `"   "` · `null` | `""` → **`TMP_Text` 를 건드리지 않는다** | 0 | 3-3 "비어 있으면 건드리지 않는다" ✅ |

현재 서버 값 5줄(S2 보고 3절)은 모두 24자 이하라 이번 데이터에서 잘림이 없다는 S2 주장도 규칙상 맞다(장심사가 정확히 24자 → `…` 안 붙음이 위 표의 12번째 줄과 같다).

## 6. 결함

### D1 (경미) 선택 필드를 비워 둔 상태에서도 길이 불일치 경고가 뜬다

- **파일·줄**: `Assets/Jeong/Scripts/SuspectNotebookTab.cs:343-348`
- **내용**: 가드가 `배열 != null` 이다. 그러나 **Unity 는 직렬화된 배열 필드를 null 로 주지 않는다 — 인스펙터에서 비워 두면 길이 0 의 빈 배열**이다. 그래서 "안 쓰는 선택 필드"가 "길이가 0이라 불일치" 로 잡힌다. S2 보고 4절의 "null 배열은 건너뛴다" 는 에디터에서는 성립하지 않는다
- **재현**: 현재 `origin/main` 의 `Assets/Main/Main_Scene.unity:5492` 에 `suspectButtons` 5개, `suspectButtonLabels` 5개가 연결돼 있고 새 필드 둘은 YAML 에 없다(= 빈 배열). 이 상태로 Play → 수첩 `용의자` 탭을 처음 열면 콘솔에 한 줄:
  ```
  [SuspectNotebookTab] 목록 배열 길이가 버튼 5 개와 다릅니다: suspectButtonIcons 0, subtitleTexts 0. 있는 만큼만 채웁니다.
  ```
- **영향**: 경고 한 줄뿐이다. 예외 없음(길이 0 루프는 돌지 않는다), 채우기·선택·상세 표시 모두 정상. `Debug.LogWarning` 이라 명세 5-5 "콘솔 에러 0" 도 깨지 않는다. **통합이 명세 4-3 대로 둘을 5개씩 연결하면 사라진다**
- **권고(브레인 판단)**: 고친다면 `Length > 0 && Length != buttonCount` 한 조건이다. 이번 라운드에서 굳이 고치지 않아도 통합 직후 경고가 없어지므로, 그대로 채택해도 무방하다고 본다

### 참고 (결함 아님)

- **I1** `:329-330` 24자 컷은 C# `string.Length`(UTF-16) 기준이라 이모지·서러게이트 쌍이 24번째에 걸리면 쪼개질 수 있다. 현재 서버 `profile` 에는 없다(S2 도 같은 내용을 적었다)
- **I2** 서버가 5명보다 적게 주면(`i >= suspects.Count` 로 건너뜀) 남는 줄은 씬의 자리표시 이름·요약·썸네일이 그대로 보인다. 명세 3-4 "있는 만큼만" 대로이므로 규격 위반은 아니다. 줄 수(5)와 서버 용의자 수(5)가 같은 한 드러나지 않는다
- **I3** `profile` 이 비면 `subtitleTexts[i]` 를 건드리지 않아 씬 자리표시 글자가 남는다. 명세 3-3 문구 그대로다 — 통합은 요약 `TMP` 의 기본 글자를 **빈 문자열**로 두는 편이 안전하다

## 7. 그 밖의 동작 무변경 확인 (명세 3-5)

`origin/main...33ee545` 전체 diff 를 줄 단위로 훑었다. 기능에 닿는 변경은 **`ApplyLabels()` → `ApplyList()` 이름 바꿈과 호출부 2곳**뿐이다.

| 대상 | 확인 |
|---|---|
| 서버 조회 `FetchRoutine()` `:150-184` | URL·timeout·JSON 해석·실패 로그 그대로. 성공 뒤 호출이 `ApplyLabels()` → `ApplyList()` 로만 바뀜 |
| 선택 유지 `selectedIndex` `:71`, `Show()` `:219-245` | 손대지 않음. 탭을 닫았다 열면 `OnEnable` → `ApplyPendingOrSelection()` → `Show(selectedIndex)` 경로 동일 |
| `OpenFor()` `:119-138` | 한 줄도 바뀌지 않음 |
| `Refresh()` `:141-148`, `OnDisable()` `:105-112`, `WireButtons()` `:354-365` | 바뀌지 않음 |
| 실패 안내 `SetEmptyMessage()` `:367-373` | 바뀌지 않음. 실패 시 `ApplyList()` 를 부르지 않는 흐름도 그대로 |
| `LoadPortrait()` `:375-385` | 바뀌지 않음. 썸네일이 같은 함수를 쓰게 된 것뿐 |
| 옛 `ApplyLabels()` 본문 | `ApplyRowLabels()` `:259-269` 로 그대로 옮겨짐. `suspects == null` 가드는 `ApplyList()` `:250` 로, `labels == null` 가드는 `:261` 로 나뉘었을 뿐 동치 |
| 주석·`[Header]` 문구 | 좌우 표현만 바뀜(`왼쪽 용의자 목록`→`용의자 목록` 등). 동작 무관 |

## 8. 회귀 확인

| 상황 | 결과 |
|---|---|
| **인스펙터 배열이 전부 비어 있을 때**(통합 배치 전, 지금 `main` 씬 상태) | 예외 없음. `suspectButtonIcons`·`subtitleTexts` 가 빈 배열이라 두 루프가 돌지 않고, 이름·상세·선택 유지는 예전 그대로 동작한다. 콘솔에 D1 경고 한 줄 |
| `suspectButtons` 까지 비어 있을 때 | `WarnOnLengthMismatch()` 가 `buttonCount == 0` 으로 조용히 빠지고, `WireButtons()` 도 아무것도 하지 않는다. 예외 없음 |
| **`Resources` 에 사진이 없을 때** | `LoadPortrait()` 가 null → 그 `Image` 만 `enabled = false`, `Debug.Log`(에러 아님) 한 줄. 큰 초상화와 같은 규칙. 캐시 덕에 용의자당 한 번만 |
| 현재 리소스 실측 | `Assets/Resources/SuspectPortraits/` 에 `beautiful`·`director`·`reporter`·`screening`·`swan` 5장이 있고 `.meta` 가 모두 `textureType: 8`(Sprite)·`spriteMode: 1` 이라 **`Resources.Load<Sprite>` 가 성공한다** — 썸네일 5줄이 모두 뜰 것으로 본다 |
| 서버 실패 후 | `ApplyList()` 를 부르지 않으므로 목록 줄은 씬 상태 그대로 + 안내 문구. 예전과 같다 |

## 9. 통합 확인 항목 (명세 4·5장)

1. **`suspectButtonIcons` 에는 썸네일 전용 자식 `Image` 만 연결한다**(S2 보고 6절 지적). 줄 배경 `Image` 를 넣으면 초상화가 없을 때 배경이 사라진다
2. 1번의 연장 — 그 `Image` 가 줄 `Button` 의 **`Target Graphic` 이거나 유일한 Raycast Target 이면 `enabled = false` 때 클릭이 안 먹을 수 있다.** 썸네일은 `Raycast Target` 을 끄고, 클릭 판정은 줄 배경이 맡게 한다
3. 네 배열(`suspectButtons`·`suspectButtonLabels`·`suspectButtonIcons`·`subtitleTexts`)의 **같은 인덱스가 같은 줄**인지 위에서 아래로 훑어 확인. 순서는 서버 `/api/suspects` 순서(`beautiful`·`director`·`reporter`·`screening`·`swan`)
4. 네 배열을 **모두 5개씩** 맞춘다. 하나라도 길이가 다르면 D1 형태의 경고가 뜬다(경고 문구가 어느 배열인지 알려 준다)
5. 요약 `TMP` 의 기본 글자는 **빈 문자열**로 둔다(I3)
6. Play 확인은 명세 5장 그대로. 특히 5-3(다른 줄 선택 → 왼쪽 갱신, 닫았다 열면 마지막 사람 유지)과 5-4(방 탭 5개 무변경)
7. 콘솔에서 확인할 것: `error` 0, `[SuspectNotebookTab] 목록 배열 길이가…` 경고가 없을 것(있으면 4번 미완), `초상화 없음` 로그가 없을 것

## 10. 이 세션이 하지 않은 것

- 코드 수정(S3 역할). D1 은 지적만 한다
- 씬 배치·Play 확인(명세 2·4·5장, 통합 몫)
- 채택 판단 — 브레인 몫
