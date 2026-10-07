# 통합 지시: 심문실 다시 짓기 — OfficeAndPoliceStation 취조실 (UNITY-242)

- 대상 브랜치: **`feat/unity-242-interrogation-room-ops`** — 선행 PR 없음. 이 지시서를 받은 통합 세션이 **`origin/main`** 에서 만든다
- 작성: `[브레인]` 세션, 2026-10-07
- 명세: `Docs/Specs/Interrogation_Room_OPS.md` (**전부 먼저 읽는다**). 계약은 `Docs/Specs/Interrogation_Room_Seo.md` 3장 + 이 명세 3장. 앞 제작 보고서 `Docs/Reviews/2026-10-07_Integration_InterrogationRoomBuild.md`(배율·콜라이더·조명 값의 출발점)
- **기준 그림**: `Docs/Specs/images/Interrogation_Room_OPS_Reference.webp` — 이 그림과 같게
- Jira **UNITY-242**. **작업 보드 비대상** — 전이 명령 없음
- 성격: **에디터 작업.** 코드 변경 없음. **메인 트리로 `cd` 해서 작업한다**
- 동시에 도는 작업: **UNITY-243 문 열림 S2**(워크트리, 코드만). 이 통합은 그 코드를 기다리지 않는다
- **사용자가 메인 트리에서 에디터를 직접 연다.** UnityMCP 가 안 붙으면 Start Session 을 요청한다

## 편집 허용 파일

- `Assets/Jeong/Prefabs/InterragationRoom.prefab` — **에디터로만**
- `Assets/Main/Main_Scene.unity` — **에디터로만**, 용의자 5명 시작 위치·플레이어 시작 위치 **값**이 필요할 때만
- `git add -f` 할 `Assets/Assets/seo/OfficeAndPoliceStation/` 의 **새로 쓰게 된 에셋만**(+ `.meta`)
- 예시 씬을 찾았을 때만: 임시 폴더 `Assets/Jeong/Scenes/Mockup/` (커밋하지 않고, 끝나면 에디터로 지운다)
- `Docs/Reviews/2026-10-07_Integration_InterrogationRoomOPS.md` (보고서 — docs PR)

`.cs`·`Server/`·팀원 폴더·다른 심문실 사본·seo 팩 원본은 바꾸지 않는다. **Police Department 에셋은 지우지도 `git rm --cached` 하지도 않는다**(명세 4-1).

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗 확인(`Packages/*` MCP 줄 제외) → `git pull --ff-only origin main` → `git switch -c feat/unity-242-interrogation-room-ops`
2. 2장(예시 씬 찾기) → 3장 짓기 → 4장 Play·사용자 확인 → 5장 git → PR(**사용자가 직접 머지**) → 보고서·정리

## 2. 예시 씬 찾기 (있으면 정답, 없으면 사진으로)

- PC 에서 원본 패키지를 찾는다: 이름에 `Office`·`Police`·`Interrogation` 이 든 `.unitypackage`(예: 사용자 다운로드 폴더, `%AppData%\Unity\Asset Store-5.x\`). **찾기만 하고 프로젝트에 통째로 임포트하지 않는다** — 팩 에셋 guid 를 덮어써 지금 재질(URP 변환분)이 되돌아갈 수 있다
- 찾았으면 사용자에게 알리고, 패키지 안의 **예시 씬 파일만** 꺼내(`.unitypackage` 는 tar.gz — 저장소 밖 임시 폴더에 풀어 `OfficePack_Example` 의 `asset` 만) 임시 폴더 `Assets/Jeong/Scenes/Mockup/` 에 넣어 연다. 취조실 배치(벽·문·창·가구·등의 프리팹과 위치)를 읽어 3장에 그대로 옮긴다
- 못 찾으면 그렇게 보고하고 사진을 기준으로 짓는다
- 이 단계에 30분 넘게 걸리면 멈추고 사진으로 간다

## 3. 짓기 (`InterragationRoom.prefab`, 명세 4장)

1. 프리팹 모드. `Room_Seo` 의 Police Department 시안 A 시각물과 `Lights_Seo` 를 걷어 내고 배율 2.6 부모 아래 `OfficeAndPoliceStation` 프리팹 인스턴스로 다시 짓는다. 이름(`Room_Seo` 유지 / `Room_OPS`)은 보고서에 적는다
2. 사진의 구성(명세 2장): 위 흰 타일·아래 짙은 청록 벽, 큰 관찰창과 너머 어두운 관찰실, 뒷벽 철문과 비상구 표지, 가운데 검은 책상, 마주 보는 검은 나무 의자, 매단 형광등, 낮은 서랍장, 책상 위 서류
3. **문 위치는 용의자 경로로 정한다**(명세 3장): 시작 위치 → `SittingPivot` 직선이 문 구멍 가운데를 지나게. 필요하면 용의자 5명 시작 위치를 `Main_Scene` 에서 값으로 옮긴다(전/후 기록). 문까지 거리를 확보한다(문이 다 열리기 전에 닿지 않게 — 용의자 `moveSpeed` 3 기준, 문에서 시작 위치까지 **6 이상** 제안)
4. 문은 팩 프리팹 그대로(애니메이터 포함), **닫힌 상태**로. `InterrogationDoor` 는 붙이지 않는다(UNITY-243 통합 몫). 문 뒤 복도 바닥·벽은 있어야 한다(문이 열리면 보인다)
5. 기준점: `SittingPivot`(새 용의자 의자 좌판 가운데, Y 는 플레이어 쪽), `SeatPos`, `ApproachPos`(바닥 높이·Y 회전만, 주변 폭), `InterrogationTrigger` — **옮기되 지우지 않는다**
6. 콜라이더: 책상·벽·바닥 박스. 새 의자 시각물에는 달지 않는다(옛 `Player_Chair` 박스만)
7. 조명(실시간, 루트 아래): 사진처럼 어둡고 차갑게. **앉은 시점에서 얼굴 또렷** — 앞 제작의 얼굴 조명 값(`Face_Key` 16·`Face_Fill` 3, 등 아래 넓게)에서 출발
8. 의자 좌판 높이로 배율 2.6 이 맞는지 확인(이 팩 `Chair_wooden` 좌판 × 2.6 ≈ 앉은 용의자 허벅지 아래). 크게 다르면 보고하고 맞는 값으로

## 4. Play 확인 (명세 5장)

키 입력 자동화가 안 되면 메서드 직접 호출로 하고 그렇게 했다고 적는다. 실서버 `/use` 금지, 채팅은 필요한 만큼만.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 들어설 때·전경 | 기준 사진과 같은 구성(나란히 비교 스크린샷 — **사진마다 이름표를 붙여 한 장으로 묶는다**) |
| 2 | 앉은 시점 | 얼굴 또렷, 등이 얼굴·상체를 안 가림 |
| 3 | 5명 입장·착석·퇴장 | 문 구멍으로 드나듦(문짝 관통은 이 단계에서 정상) |
| 4 | 일어선 뒤·콜라이더·시작점 | 끼지 않음, 통과 불가, 트리거까지 막힘 없음 |
| 5 | 구역 전환·쉬는 시간 | 꺼짐 / 그대로(실서버 질문 소진이 필요하면 생략하고 적는다) |
| 6 | 콘솔·분홍·git status | 에러 0, 분홍 0, `Assets/Sleepyeon/Prefab/` 없음 |

**사용자 3층 — "이것만 봐 주세요"(3개)**: ① 사진과 비슷한가(들어설 때) ② 앉은 시점 얼굴 ③ 전체 밝기. 조정은 조명·배치 **값만** 그 자리에서. 그 밖의 요청은 모아서 브레인에.

## 5. git

- `AssetDatabase.GetDependencies` 로 프리팹 의존을 뽑아 `Assets/Assets/seo/OfficeAndPoliceStation/` 중 git 에 없는 것만 `.meta` 와 함께 `git add -f`(이미 67개 추적 중). 큰 커밋이면 `http.postBuffer` 요령(앞 제작 보고서)
- 범위: 프리팹, (값을 바꿨으면) `Main_Scene`, 새 OPS 에셋, 보고서. 임시 씬·`.vscode/`·`ProjectSettings/`·`Packages/*` 는 담지 않는다. 씬 잡음은 hunk 단위로 뺀다
- PR 제목 `[Design] 심문실 다시 짓기 — OfficeAndPoliceStation 취조실 (UNITY-242)`. **사용자가 에디터에서 확인하고 직접 머지한다**

**차단을 만났을 때**: 분류기가 "명령이 복잡해 워크트리 안에 머무는지 확인할 수 없다" 며 `&&` 로 묶은 명령을 막으면 하나씩 나눠 실행하는 것은 된다. 그 밖의 차단은 멈추고 보고.

## 6. 보고서

`Docs/Reviews/2026-10-07_Integration_InterrogationRoomOPS.md` — 예시 씬 찾았는지, 쓴 프리팹 목록, 문 위치와 용의자 경로(시작 위치 전/후), 기준점 전/후, 조명 값, 4장 표, 사용자 답, 비교 스크린샷 경로, `git add -f` 수.
`## 문서 영향`: `202_interrogation.md` 4장 프리팹 구조, `201_common.md` 심문실·외부 에셋 절, `Specs/Interrogation_Room_Seo.md` 머리에 "UNITY-242 로 교체됨", `SUMMARY.md` 심문실 줄.
Jira 반영용: **UNITY-242** — 상태 전이는 브레인.

## 7. 정리

- 이 통합 세션의 보관은 브레인이 한다(요청). 임시 씬을 썼으면 에디터로 지운다
- 메인 트리는 PR 뒤 `main` 으로 되돌린다(머지는 사용자)
- 브레인에 결과 전송. **다음은 UNITY-243 문 열림의 미리보기·통합이 이 새 방 위에서 돈다**
