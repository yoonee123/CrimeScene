# 통합 지시: 심문실 겉모습 교체 제작 — 시안 A + 얼굴 조명 (UNITY-238)

- 대상 브랜치: **`feat/unity-238-interrogation-room`** — 선행 PR 없음. 이 지시서를 받은 통합 세션이 **`origin/main`** 에서 직접 만든다
- 작성: `[브레인]` 세션, 2026-10-07
- 명세: `Docs/Specs/Interrogation_Room_Seo.md` (**2장 결정 #5~#7, 3장 계약, 4장, 6장 전부를 먼저 읽는다**). 시안 보고서: `Docs/Reviews/2026-10-07_Integration_InterrogationRoomMockups.md`
- Jira **UNITY-238**. **작업 보드 비대상**(통합 전용, 명세 front matter 에 `task:` 없음) — 전이 명령 없음
- 성격: **에디터 작업.** 코드·서버 변경 없음. **프리팹과 씬이 바뀐다.** **메인 트리로 `cd` 해서 작업한다**
- **사용자가 메인 트리에서 에디터를 직접 연다.** UnityMCP 가 안 붙으면 Start Session 을 요청한다

## 0. 사용자 결정 (2026-10-07)

- **시안 A** 로 만든다
- **용의자 얼굴이 너무 안 보인다 → 조명을 손본다**(명세 6-2)
- **앉은 눈높이 3.5 그대로** — `sittingCameraHeight` 를 바꾸지 않는다

## 편집 허용 파일

- `Assets/Jeong/Prefabs/InterragationRoom.prefab` — **에디터로만**
- `Assets/Main/Main_Scene.unity` — **에디터로만**, 명세 ⚠2(씬 덧붙임 4개 삭제)와, 필요하면 `Player (Interrogation)` 시작 위치 값 한 줄
- `git add -f` 로 올릴 `Assets/Assets/seo/` 의 **새로 쓰게 된 에셋만**(+ `.meta`)
- 임시 씬 `Assets/Jeong/Scenes/Mockup/` — 제작이 끝나면 **에디터로 지운다**(`AssetDatabase.DeleteAsset`, 커밋된 적 없는 파일)
- `Docs/Reviews/2026-10-07_Integration_InterrogationRoomBuild.md` (보고서 — docs PR)

`.cs`·`Server/`·팀원 폴더·다른 심문실 사본(`Assets/Sleepyeon/Prefab/InterragationRoom.prefab`·`Assets/Main/Prefabs/InterragationRoom.prefab`)은 바꾸지 않는다.

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗 확인(`Packages/*` MCP 줄, 임시 씬 `Assets/Jeong/Scenes/Mockup/` untracked 는 있어도 된다) → `git pull --ff-only origin main` → `git switch -c feat/unity-238-interrogation-room`
2. 2장 제작 → 3장 조명 → 4장 씬 정리 → 5장 Play·사용자 확인 → 6장 git → PR(**사용자가 직접 머지**) → 보고서·정리

## 2. 제작 (`InterragationRoom.prefab` 안)

1. 프리팹 모드로 연다. 루트 아래 **배율 부모 `Room_Seo`**(스케일 **2.6**)를 만든다. **`INTERACTION` 은 그 아래로 넣지 않는다**(명세 4-1)
2. 임시 씬의 `Mockup_A` 구성을 `Room_Seo` 아래로 옮겨 온다 — 벽·바닥·천장·문·관찰창·관찰실·복도·책상 `TableA`·용의자 의자/플레이어 의자 `ChairA` 시각물·매단 등·삼각대 카메라·소품. seo 프리팹은 **인스턴스로** 둔다(원본 수정 금지)
   - 의자 시각물은 명세 3장대로 **기존 `Suspect_Chair`·`Player_Chair` 의 자식**으로 붙이는 것이 원칙이다. 배율 때문에 `Room_Seo` 아래에 두는 편이 낫다면 그렇게 하고 **기존 의자 오브젝트·기준점은 그대로**(지우지 않는다) — 어떻게 했는지 보고서에 적는다
3. 옛 메시 삭제(명세 4-3 목록). 의자 두 개는 `MeshRenderer` 만 끈다. **`Player_Chair` 박스 콜라이더는 남기고, seo 플레이어 의자에는 콜라이더를 달지 않는다**(명세 6-3 — ApproachPos 와 겹쳐 다시 낀다)
4. **콜라이더**: 벽은 모듈 것을 쓰되 없으면 박스 콜라이더. **새 책상에 박스 콜라이더.** 바닥 콜라이더 확인(플레이어가 떨어지지 않게)
5. 방 모양이 바뀌므로 `INTERACTION` 기준점을 새 책상·의자에 맞춰 **옮긴다(지우지 않는다)**
   - `SittingPivot`: 용의자 의자 **좌판 가운데**, Y 회전은 플레이어 쪽을 보게(`alignToChairRotation` 이 이 회전을 따른다)
   - `SeatPos`: 플레이어 의자 위, 용의자를 보게
   - `ApproachPos`: **바닥 높이(플레이어 루트 Y 와 같게)·Y 회전만**, 주변에 캡슐(지름 1.6)이 지나갈 폭
   - `InterrogationTrigger`: 플레이어 의자 앞에서 `[E]` 가 뜨는 자리
6. 용의자 입장 경로: 시작 위치 로컬 (−22.52, −1.67) → `SittingPivot` 직선이 서쪽 문 구멍을 지나는지(시안에서 방 껍데기를 Z −0.52 옮겨 맞췄다). 기준점을 옮겼으면 다시 잰다
7. 매단 등: 앉은 시점(높이 3.5)에서 **얼굴·상체를 가리지 않게** 높이·위치를 조정(명세 6-1)

## 3. 얼굴 조명 (명세 6-2)

- 목표: **앉은 시점에서 용의자 얼굴 표정이 또렷이 보인다.** 방 전체는 어두운 취조실 분위기 유지
- 키 라이트(얼굴을 향한 스폿) + 약한 필 라이트, 필요하면 뒤쪽 윤곽 빛. 조명은 전부 `InterragationRoom` 루트 아래, **실시간**
- 용의자 5명 각각 앉혀 앉은 시점 스크린샷(`Temp/Shots/InterrogationBuild/face_<id>.png`)
- 시안 A 의 매단 등 불빛(`CeilingLampA_On` 은 빛이 없어 Unity Light 를 따로 단 것)과 겹쳐 과노출되지 않게

## 4. 씬 정리 (`Main_Scene`)

- 명세 ⚠2 결정: 심문실 인스턴스의 씬 덧붙임 **`Plane001 (1)`·`Point Light`·`Spot Light`·`Spot Light (1)` 을 자식 `Global Volume` 까지 함께 지운다**(후처리가 꺼져 있어 효과 없음)
- `INTERACTION` 아래 용의자 5명 덧붙임과 삭제 1건(`m_RemovedGameObjects`)은 **그대로**
- 씬에 기준점 위치 오버라이드가 생기지 않았는지(프리팹 값이 이기도록) 확인
- 플레이어 시작 위치 (−41.50, 0.41, −18.50) Y270 이 새 방 안·바닥 위인지. 벽에 걸리거나 공중이면 값으로 옮기고 보고서에 전/후

## 5. Play 확인 (명세 6-4 합격 조건 1~9)

`GameFlowManager` 로 심문실 구역에 들어가 확인한다. 키 입력 자동화가 안 되면 메서드 직접 호출로 하고 그렇게 했다고 적는다. **실서버 `/use` 는 부르지 않는다.** 채팅은 확인에 필요한 만큼만.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 진입 → `[E]` → 착석 → 선택 → 용의자 입장·착석 → 채팅 → 퇴장, **5명 모두** | 벽·책상 관통 없음 |
| 2 | 앉은 시점 | 시안 A_1 과 같은 방, 얼굴 밝음 |
| 3 | 쉬는 시간·2라운드·지목 화면 | 그대로 |
| 4 | 다른 구역으로 전환 | 새 조명·메시가 꺼진다 |
| 5 | 콘솔·분홍 | 에러 0, 분홍 0 |
| 6 | 끝난 뒤 `git status` | `Assets/Sleepyeon/Prefab/` 없음 |
| 7 | 일어선 뒤 | 자유롭게 걸어 나간다 |
| 8 | 얼굴 | 5명 모두 표정이 또렷, 등이 얼굴·상체를 안 가림 |
| 9 | 콜라이더·시작점 | 책상·벽 통과 불가, 시작점→트리거 막힘 없음 |

**3층 — 사용자에게 "이것만 봐 주세요"(3개)**: ① 앉은 시점 얼굴 밝기(5명 스크린샷 또는 Play) ② 방 전체 분위기(들어설 때) ③ 매단 등 위치. 조정 요청은 **조명·등 위치 값만** 그 자리에서 고친다(이 지시서가 정한 제작 범위 안). 그 밖의 요청은 모아서 브레인에 넘긴다.

## 6. git

- `AssetDatabase.GetDependencies` 로 `InterragationRoom.prefab` 의존을 뽑고, `Assets/Assets/seo/` 중 **git 에 아직 없는 것만** `.meta` 와 함께 `git add -f`(옛 커밋 3038a9d 등으로 이미 68개가 들어가 있다 — 새로 느는 것만). 재질·텍스처·메시까지 의존이 빠지지 않게
- `git diff --stat origin/main` 범위: `Assets/Jeong/Prefabs/InterragationRoom.prefab`, `Assets/Main/Main_Scene.unity`, `Assets/Assets/seo/`(새로 쓴 것), 보고서. **임시 씬은 들어가지 않는다**
- 배치모드·에디터가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`·`Packages/*` 는 담지 않는다
- 씬 잡음(스크롤바 `m_Value` 등)은 hunk 단위로 뺀다
- PR 제목 `[Design] 심문실 겉모습 교체 — seo 취조실 시안 A (UNITY-238)`. **`Assets/Main`·`Assets/Assets/seo/` 가 섞이므로 사용자가 에디터에서 확인하고 직접 머지한다**

**차단을 만났을 때**: 분류기가 "명령이 복잡해 워크트리 안에 머무는지 확인할 수 없다"는 이유로 `&&` 로 묶은 git 명령을 막으면, **같은 명령을 하나씩 따로 실행하는 것은 된다**(같은 일을 단순한 꼴로). 그 밖의 차단(권한 거부·deny·훅)은 다른 꼴로 바꾸지 말고 멈춰서 차단 문구를 보고한다.

## 7. 보고서

`Docs/Reviews/2026-10-07_Integration_InterrogationRoomBuild.md`

- 2장: 옮겨 온 구성, 의자 시각물을 어디 붙였는지, 지운 옛 메시, 콜라이더, 기준점 전/후(로컬·월드)
- 3장: 조명 구성(종류·위치·세기·색), 얼굴 스크린샷 경로 5장
- 4장: 지운 씬 덧붙임, 시작 위치 전/후(옮겼으면)
- 5장 표 전부, 사용자 3층 답
- `git add -f` 한 seo 파일 수와 목록 요약
- `## 문서 영향`: 예상 — `202_interrogation.md` 4장 프리팹 구조(`Room_Seo` 배율 2.6, 기준점 위치), `201_common.md` 통합 씬 구성(심문실 조명이 프리팹 안, 씬 덧붙임 삭제), `Specs/Interrogation_Room_Seo.md` ⚠3 값, `SUMMARY.md` 한 줄, `202_interrogation.md` 79행 사본 경고는 그대로
- Jira 반영용: **UNITY-238** — 상태 전이는 브레인이 판단

## 8. 정리

- 이 라운드는 칩 세션이 시안 촬영 통합 하나다. 그 세션 보관은 머지 전에 브레인에 요청
- 임시 씬 삭제(편집 허용 파일), 메인 트리는 PR 뒤 `main` 으로 되돌린다(머지는 사용자)
- 브레인에 결과 전송

## 9. 하지 않는 것

- 코드·카메라·착석 수치(`sittingCameraHeight` 포함), 용의자 모델·애니메이션, UI
- 후처리 켜기, 라이트맵 굽기, 성능 최적화
- 다른 심문실 사본 정리, 현장·오프닝 구역
