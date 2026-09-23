# S2 구현 보고: 수첩 용의자 목록 썸네일·요약 (UNITY-224)

- 세션 `[S2] 수첩 용의자 탭`, 2026-09-23. 명세: `Docs/Specs/Suspect_Notebook_Layout.md` **3장만**
- 브랜치 `feat/notebook-suspect-list` (base `origin/main` = `44bbeae`)
- 바꾼 파일은 `Assets/Jeong/Scripts/SuspectNotebookTab.cs` 하나뿐이다. 씬·프리팹·팀원 폴더는 건드리지 않았다
- **2·4·5장(배치·씬 작업·Play 확인)은 통합 몫이다.** 이 세션은 워크트리라 에디터가 없어 컴파일까지만 했다

---

## 1. 바꾼 줄

`Assets/Jeong/Scripts/SuspectNotebookTab.cs`, `+112 / -9`.

| 자리 | 내용 |
|---|---|
| 필드 | `suspectButtonIcons` (`Image[]`), `subtitleTexts` (`TMP_Text[]`) 추가. 둘 다 선택 — 비워 두면 그 처리를 건너뛴다 |
| 필드 | 상수 `SummaryMaxLength = 24`, 플래그 `lengthWarned` 추가 |
| `ApplyLabels()` → `ApplyList()` | 이름을 바꾸고, 이름·썸네일·요약 셋을 부르는 자리로 삼았다. 호출부 2곳(`FetchRoutine`, `ApplyPendingOrSelection`)도 같이 바꿨다 |
| `ApplyRowLabels()` | 기존 `ApplyLabels()` 본문 그대로. 동작 변화 없음 |
| `ApplyRowIcons()` | 새로 추가. 줄 썸네일 |
| `ApplyRowSubtitles()` | 새로 추가. 줄 한 줄 요약 |
| `RowSummary(string)` | 새로 추가. `static`, 순수 함수. 요약 규칙(3장) |
| `WarnOnLengthMismatch()` | 새로 추가. 세션당 한 번만 경고 |
| 주석 | `[Header]` 2개를 `용의자 목록`·`상세` 로 바꿨다(옛 이름 `왼쪽 용의자 목록`·`오른쪽 상세` 는 새 배치에서 좌우가 뒤집혀 인스펙터에서 통합을 헷갈리게 한다). 클래스 XML 주석·`Show()` 주석의 "왼쪽/오른쪽" 표현도 같은 이유로 고쳤다. **문구뿐이고 동작은 그대로다** |

**바꾸지 않은 것**(명세 3-5): 서버 조회(`FetchRoutine`), 선택 유지(`selectedIndex`), `OpenFor`, `Refresh`, 실패 안내(`SetEmptyMessage`), `Show()`, `WireButtons()`, 초상화 캐시(`LoadPortrait`).

## 2. 썸네일 (명세 3-2)

큰 초상화와 **같은 함수** `LoadPortrait(suspect_id)` 를 쓴다 — 그래서 `portraitCache` 도 저절로 공유된다. `Resources.Load<Sprite>("<portraitResourceFolder>/<id>")` 가 null 이면 **그 `Image` 만** `enabled = false` 로 끈다(`GameObject` 는 끄지 않는다 — 큰 초상화 `portraitImage` 와 같은 규칙, 줄 레이아웃이 무너지지 않게).

캐시가 null 도 기억하므로 초상화가 없는 용의자여도 `Resources.Load` 는 한 번만 돈다. "초상화 없음" 로그도 `LoadPortrait` 안이라 큰 초상화·썸네일을 합쳐 용의자당 한 줄이다.

## 3. 요약 자르기 — 실제 구현

**⚠ 규칙이 바뀌었다.** 명세 3-3 은 "profile 의 첫 문장" 이었으나, **2026-09-23 브레인 지시로 "첫 마침표 뒤 나머지" 로 바꿨다**(명세도 브레인이 같은 내용으로 고친다). 서버 `profile` 이 전부 `나이·성별. 신분` 꼴이라 첫 문장이 늘 `26세 여성` 이 되어 목록에서 쓸모가 없었기 때문이다. 자르기 한도도 20자 → **24자**.

```csharp
private static string RowSummary(string profile)
{
    if (string.IsNullOrEmpty(profile)) return "";
    string text = profile.Trim();
    if (text.Length == 0) return "";

    int cut = text.IndexOfAny(new[] { '.', '\n', '\r' });
    if (cut >= 0)
    {
        string rest = text.Substring(cut + 1).Trim();
        if (rest.Length > 0) text = rest;
    }

    if (text.Length <= SummaryMaxLength) return text;
    return text.Substring(0, SummaryMaxLength) + "…";
}
```

| 들어온 값 | 나가는 값 | 왜 |
|---|---|---|
| `26세 여성. 미인대회 참가자(경기 진)` | `미인대회 참가자(경기 진)` | 첫 마침표 **뒤**. 앞뒤 공백은 `Trim()` 으로 떨군다 |
| `26세 여성.작년 미인대회 …` (마침표 뒤 공백 없음) | `작년 미인대회 …` | 공백 여부를 보지 않고 첫 `.` 뒤부터 |
| 마침표·줄바꿈이 없다 | `profile` 전체 | 브레인 규칙 2 |
| 마침표가 맨 끝이라 뒤가 빈다 | `profile` 전체(마침표 포함) | 브레인 규칙 3. 빈 줄을 두느니 전체를 보여 준다 |
| 위 결과가 24자 초과 | 앞 24자 + `…` | 브레인 규칙 4. 자르기는 이 단계에만 남았다 |
| 24자 이하 | 그대로. `…` 를 붙이지 않는다 | 자를 것이 없는데 말줄임표만 붙으면 거짓말이 된다 |
| `null` · 빈 문자열 · 공백뿐 | `""` → **`TMP_Text` 를 건드리지 않는다** | 명세 3-3 "비어 있으면 건드리지 않는다". 씬의 자리표시 글자가 그대로 남는다 |

줄바꿈도 마침표와 같은 구분자로 본다(`\n`·`\r` 중 먼저 나오는 것). 글자 수는 C# `string.Length`(UTF-16 단위)로 센다 — 한글은 한 글자 = 1 이지만 이모지는 2 로 셀 수 있다. 서버 `profile` 에 이모지가 없어 이번엔 문제가 되지 않는다.

**현재 서버 값으로 실제 나올 요약** (`/api/suspects`, 2026-09-23 조회):

| id | 이름 | `profile` | 나올 요약 | 길이 |
|---|---|---|---|---|
| `beautiful` | 한미녀 | 26세 여성. 미인대회 참가자(경기 진) | **미인대회 참가자(경기 진)** | 14 |
| `director` | 채원장 | 45세 여성. 일인자 미용실 원장, 장심사와 이혼관계 | **일인자 미용실 원장, 장심사와 이혼관계** | 21 |
| `reporter` | 정기자 | 34세 남성. 비스패치 기자 | **비스패치 기자** | 7 |
| `screening` | 장심사 | 50세 남성. 미인대회 심사위원, '뽀얀트리' 리조트 대표 | **미인대회 심사위원, '뽀얀트리' 리조트 대표** | 24 |
| `swan` | 김백조 | 26세 여성.작년 미인대회 '진' 출신 스태프 | **작년 미인대회 '진' 출신 스태프** | 18 |

다섯 줄 모두 24자 이하라 **이번 데이터에서는 잘림이 없다**(장심사가 정확히 24자). 프로필이 길어지면 그때부터 `…` 가 붙는다.

## 4. 배열 길이 경고 (명세 3-4)

기준은 `suspectButtons.Length` 다. 세 배열(`suspectButtonLabels`·`suspectButtonIcons`·`subtitleTexts`) 중 **연결된 것**만 검사하고(null 배열은 "안 쓴다"는 뜻이라 건너뛴다), 다른 것이 있으면 한 줄로 모아 경고한다.

```
[SuspectNotebookTab] 목록 배열 길이가 버튼 5 개와 다릅니다: suspectButtonIcons 3, subtitleTexts 4. 있는 만큼만 채웁니다.
```

- `lengthWarned` 로 **세션당 한 번만** 찍는다. `ApplyList()` 는 탭을 열 때마다 불리므로 안 그러면 콘솔이 같은 줄로 덮인다
- 채우기는 경고와 무관하게 "있는 만큼만" 돈다 — 각 루프가 `i >= suspects.Count` 와 `[i] == null` 을 먼저 거른다. 배열이 길어도 짧아도 예외가 나지 않는다
- `suspectButtons` 자체가 비어 있으면(0개) 비교 기준이 없으므로 경고하지 않는다

## 5. 컴파일

```
Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>
```

Unity 2022.3.62f3. **`error CS` 0건, `warning CS` 0건**, `Exiting batchmode successfully now!` / `return code 0`.

두 번 돌렸다 — 처음 것은 이 워크트리에 `Library` 가 없어 에셋 전체를 새로 임포트하느라 오래 걸렸고, 규칙이 바뀐 뒤(3장) 고친 소스로 **한 번 더** 돌려 `Assembly-CSharp.dll` 이 새로 컴파일된 것을 로그에서 확인했다(`Csc … Assembly-CSharp.dll`). 마지막 로그 기준이 위 결과다.

임포트 부산물은 `git status` 로 확인해 커밋에 넣지 않았다.

## 6. 통합이 연결할 필드 (명세 4-3)

`Suspects_Page` 의 `SuspectNotebookTab` 인스펙터. **목록 4개는 위에서 아래 같은 순서**로 넣는다(서버 `/api/suspects` 순서 = 위 3장 표의 id 순서: `beautiful`, `director`, `reporter`, `screening`, `swan`).

| 헤더 | 필드 | 타입 | 필수 | 무엇을 넣나 |
|---|---|---|---|---|
| 수첩 | `notebookManager` | `NotebookManager` | 선택 | 비우면 부모에서 찾는다 |
| 수첩 | `tabIndex` | `int` | 선택 | `-1` 이면 `tabPages` 에서 자기 위치를 찾는다 |
| 용의자 목록 | `suspectButtons` | `Button[5]` | **필수** | 오른쪽 목록 줄의 `Button`. 클릭 → `Show(i)` |
| 용의자 목록 | `suspectButtonLabels` | `TMP_Text[5]` | 선택 | 줄의 **이름** |
| 용의자 목록 | **`suspectButtonIcons`** | **`Image[5]`** | 선택 | **줄의 썸네일 (이번에 추가)** |
| 용의자 목록 | **`subtitleTexts`** | **`TMP_Text[5]`** | 선택 | **줄의 한 줄 요약 (이번에 추가)** |
| 상세 | `portraitImage` | `Image` | 선택 | 왼쪽 페이지 상단 중앙의 큰 초상화 |
| 상세 | `nameText` | `TMP_Text` | 선택 | 왼쪽 카드의 이름 |
| 상세 | `profileText` | `TMP_Text` | 선택 | 왼쪽 카드의 프로필 |
| 상세 | `relationsText` | `TMP_Text` | 선택 | 왼쪽 카드의 관계 |
| 상세 | `emptyText` | `TMP_Text` | 선택 | 서버 실패 안내 |
| 서버 / 리소스 | `serverBaseUrl` | `string` | 기본값 | `http://15.165.65.99:3000` |
| 서버 / 리소스 | `portraitResourceFolder` | `string` | 기본값 | `SuspectPortraits` — 큰 초상화와 썸네일이 **같은 폴더**를 본다 |

주의할 것 둘.

1. **`suspectButtonIcons` 에 줄의 배경 `Image` 를 넣지 말 것.** 초상화가 없으면 이 컴포넌트가 그 `Image` 를 끄므로, 배경을 넣으면 배경이 사라진다. 썸네일 전용 자식 `Image` 를 가리켜야 한다
2. 목록 줄을 방 탭에서 복제하면 슬롯에 `Image` 가 여러 개(배경·아이콘·선택 표시) 딸려 온다. 넷 배열이 **같은 줄끼리 같은 인덱스**인지 인스펙터에서 위에서 아래로 훑어 확인할 것

## 7. 이 세션이 하지 않은 것

- 씬 배치 전부(명세 2·4장) — 탭 버튼 교체, 초상화 위치, 설명 카드, 오른쪽 스크롤 목록
- Play 확인(명세 5장) — 워크트리에 에디터가 없다
- 선택된 줄 강조(명세 4-4, ⚠ 다음 라운드). 스크립트에도 그 자리는 없다 — 넣는다면 `Show(int)` 에 한 줄이 붙는다
- 프로필 문구 다듬기(명세 6장 경계)
