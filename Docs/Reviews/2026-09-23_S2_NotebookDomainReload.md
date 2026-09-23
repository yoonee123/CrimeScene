# S2 구현 보고 — 수첩 용의자 탭, 도메인 리로드 뒤 목록 재조회 (UNITY-224 D-A)

- 날짜: 2026-09-23
- 세션: S2 (주제별 구현)
- 브랜치: `fix/notebook-domain-reload` (기준 `origin/main`)
- 편집한 파일: `Assets/Jeong/Scripts/SuspectNotebookTab.cs` 하나
- 씬·프리팹·팀원 폴더: 건드리지 않음

## 1. 증상

통합 세션이 에디터 Play 확인 중 찾은 경미 결함(D-A). 도메인 리로드(에디터 Play 진입)를 지나면 private `suspects` 가
**빈 리스트로 되살아나** `OnEnable` 의 "목록이 없으면 조회"(`suspects != null`) 조건을 빠져나가고, 용의자 탭이 빈 채로 열린다.
씬을 다시 불러오면 정상이고, 도메인 리로드가 없는 빌드에서는 나지 않는다.

## 2. 고른 방식과 이유

지시받은 두 안은 이랬다.

- **(A) `[System.NonSerialized]`** — 필드가 리로드 백업에서 되살아나지 않게 해 null 로 되돌린다.
- **(B) "목록 없음" 판정을 `suspects == null || suspects.Count == 0` 로** — 값이 어떻게 돌아오든 쓸 수 있는 목록이 아니면 재조회한다.

**(B) 를 골랐다.** 이유는 하나다 — **(B) 는 (A) 가 고치는 경우를 포함한다.**

- (A) 는 "빈 리스트가 Unity 직렬화 백업에서 왔다"는 원인 추정이 맞아야만 듣는다. 관찰된 것은 *증상*(리로드 뒤 빈 리스트)이지
  그 경로가 아니다. 추정이 빗나가면 — 다른 경로로 빈 리스트가 들어오면 — 증상이 그대로 남는다.
- (B) 는 값의 출처를 묻지 않는다. `suspects` 가 비어 있으면 어떤 이유에서든 "아직 없다"로 보고 다시 받는다.
  리로드 백업이 원인이었다면 그것도 덮는다.
- (A) 는 에디터 전용 함정만 막고, (B) 는 런타임에서 목록이 비는 다른 경우(아래 3절)도 같이 회복시킨다.

한쪽만 고르라는 지시라 (B) 만 넣었다. (A) 를 덧붙여도 동작은 같고 해는 없지만, (B) 가 이미 상위집합이라 중복이다.

### 서버가 정말 빈 목록을 준 경우와 구분되는가

**구분되지 않는다. 그리고 구분할 필요가 없다고 판단했다.**

(B) 를 넣으면 서버가 `suspects: []` 를 준 뒤에는 탭을 열 때마다 다시 조회한다. 무방한 이유:

1. 조회는 **탭을 열 때만** 일어난다(`OnEnable`). 매 프레임이 아니고, `fetchRoutine != null` 가드가 있어 겹치지 않는다.
   GET 한 번, 5행짜리 응답이다.
2. 빈 목록은 정상 상태가 아니다. DB 에는 용의자 5명이 늘 있고(`Docs/206_server.md`), 빈 응답은 DB·배포 이상이다.
   그 상태에서 캐시해 봐야 보여 줄 것이 없다 — 재조회는 **서버가 복구되면 탭을 다시 열었을 때 저절로 낫는다**는 쪽의 이득이 있다.
3. 기존 코드도 빈 목록을 "성공"으로 보관했지만 화면에는 아무것도 못 그렸다(`Show` 가 `Count == 0` 에서 조기 반환).
   즉 빈 목록을 붙들고 있어서 얻는 것이 원래 없었다.

## 3. 바꾼 줄

`Assets/Jeong/Scripts/SuspectNotebookTab.cs`, 9줄 추가 / 2줄 수정.

| 위치 | 바뀐 것 |
|---|---|
| 필드 `suspects` 위 (67행 부근) | 왜 null 만 보면 안 되는지 주석 한 줄 |
| 필드 `fetchRoutine` 아래 | `private bool HasSuspects => suspects != null && suspects.Count > 0;` 추가 |
| `OnEnable` (옛 96행) | `if (suspects != null)` → `if (HasSuspects)` |
| `OpenFor` 끝 (옛 137행) | `if (isActiveAndEnabled && suspects != null)` → `if (isActiveAndEnabled && HasSuspects)` |
| `FetchRoutine` 첫 줄 | `if (!HasSuspects) suspects = null;` 추가 |

### `FetchRoutine` 의 한 줄을 넣은 이유 (실패 안내 보존)

지시 4번대로 **실패 안내 동작은 그대로 두어야** 한다. 그런데 판정만 `HasSuspects` 로 바꾸면 이런 구멍이 생긴다.

> 리로드로 빈 리스트가 남은 채 탭을 연다 → 재조회가 돈다 → 조회가 **실패**한다 →
> `FetchRoutine` 끝의 `if (suspects == null)` 은 **거짓**(빈 리스트가 아직 들어 있으므로) →
> `LoadFailedMessage` 안내가 뜨지 않고 빈 탭만 남는다.

그래서 조회를 시작하기 전에 쓸 수 없는 목록을 버린다. 이렇게 하면 실패 판정이 **처음 조회 때와 완전히 같아진다**:
실패 → `suspects == null` → 안내 표시. 서버가 빈 목록을 정상 응답으로 주는 경우도 종전처럼 안내 없이 빈 탭이다(바뀌지 않음).

### 바꾸지 않은 것

- `Refresh()` — 그대로. `suspects = null` 후 재조회이므로 새 판정과 어긋나지 않는다.
- `OpenFor()` 의 나머지 흐름, 실패 안내 문구·표시 조건, `ApplyList`/`Show`/`ApplyPendingOrSelection` 내부, 인스펙터 필드.
- `ApplyPendingOrSelection`·`ApplyList` 의 `suspects == null` 가드는 그대로 두었다. 둘 다 `HasSuspects` 가 참일 때만
  불리거나(OnEnable·OpenFor), 조회 성공 직후에 불린다. `Show` 는 이미 `Count == 0` 을 조기 반환한다.

### 딸려 오는 개선 하나

종전에는 빈 리스트 상태에서 `ApplyPendingOrSelection` 이 불려 `pendingSuspectId` 를 **소비만 하고 버렸다**
(목록이 없으니 찾지 못한다). 이제는 그 경로로 가지 않고 조회가 끝난 뒤에 소비하므로, `OpenFor(id)` 로 연 요청이
리로드 직후에도 살아남는다(명세 5-5 의 의도대로).

## 4. 검증

- 배치모드 컴파일: `Unity.exe -batchmode -quit -nographics -projectPath <워크트리>` → **종료 코드 0, `error CS` 0건**.
  로그에서 `Csc ... Assembly-CSharp.dll` 이 실제로 돈 것을 확인했다(변경 파일이 그 어셈블리다).
- 임포트 부산물 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 원복했다.
  최종 변경 범위는 `Assets/Jeong/Scripts/SuspectNotebookTab.cs` 한 파일뿐(`git diff --stat origin/main`).
- 에디터·Play 확인은 하지 않았다 — 통합 세션이 에디터를 쓰고 있어 열지 않았다(칩 지시).

## 5. 통합이 Play 로 확인할 것

씬·인스펙터 변경은 없다. 스크립트 한 파일이므로 브랜치만 받으면 된다.

1. **본 결함 재현 경로**: 에디터에서 씬을 연 뒤 **Play 진입**(도메인 리로드) → 수첩 열기 → 용의자 탭.
   → 5줄 목록과 상세(초상화·이름·프로필·관계)가 **채워져 있어야** 한다. 종전에는 여기서 빈 탭이었다.
2. **되돌이 확인**: 탭을 닫았다 다시 열고, 다른 탭으로 갔다 돌아온다.
   → 매번 정상이고, 콘솔에 조회 실패/해석 실패 경고가 새로 늘지 않아야 한다.
   (탭을 열 때마다 조회가 도는 것이 아니다 — 목록이 채워져 있으면 재조회하지 않는다.)
3. **선택 유지**: 3번 용의자를 고른 뒤 탭을 나갔다 돌아오면 3번이 그대로 보여야 한다(명세 5-3).
4. **실패 안내**: 서버를 끊거나 `serverBaseUrl` 을 잘못된 값으로 두고 탭을 연다.
   → "용의자 정보를 불러오지 못했습니다." 안내가 종전과 같이 떠야 한다. **Play 진입 뒤에도 같아야 한다**(3절의 구멍).
5. 콘솔 에러 0건.
