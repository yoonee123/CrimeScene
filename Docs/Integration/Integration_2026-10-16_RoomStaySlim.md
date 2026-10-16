# 통합 지시: 대기실(채연주 #481)에서 쓰는 파일만 골라 새 PR

- 대상 브랜치: **`design/room-stay-from-481`**(이 세션이 `origin/main` 에서 만든다). 원본은 채연주 PR **#481**(`room_stay2`, head `4b97e3f`) — 1,083 파일·약 613 MB
- 작성: `[브레인] 발표 마감 (10-15 인계)`, 2026-10-16
- 요청: 사용자 "채연주가 올린 PR 도 시켜 봤자 못 고치니까 우리가 고치고, 빨리 팀원 현장 프리팹들 메인에 합치자. 그게 제일 급해"(2026-10-16). 팀원 폴더 편집은 바인딩 3-1(확인 후 편집) — 사용자가 채연주에게 알린다
- 성격: **git 작업만**(에디터 없음, 메인 트리 쓰지 않음 — 자기 워크트리에서). 앞선 예: #482 에서 `Login.unity` 만 뺀 #496
- 다음 단계: 이 PR 을 사용자가 머지하면 현장 합치기 통합(`Integration_2026-10-16_TeamRoomsIntoField.md`)이 대기실을 `Field.prefab` 에 넣는다

## 0. 알고 시작할 것

- #481 이 바꾼 파일은 거의 전부 `Assets/Yeonju/Assets/` 아래다(1,082 파일) — 안 쓰는 의료 팩(약 973), `.blend`·`.kra`·백업 `~`(105), 96 MB EXR 2장, 55 MB OBJ 등. 씬은 `Assets/Yeonju/Scenes/fieldpractice-room_stay.unity` 하나
- **씬의 증거 줍기 5개가 모두 `itemId: makeup_bag`** 이다(DB 대기실 증거는 `alimony`·`energy_drink`·`loan_contract`·`makeup_bag`·`training` — `Specs/Field_Structure.md` 6장). **이 세션에서는 고치지 않는다**(씬 텍스트 편집 금지) — 다음 통합이 에디터로 고친다. 오브젝트 이름으로 어느 것이 어느 증거인지 표로 보고만 한다
- 바인딩 3-1: 팀원 폴더 편집은 확인 후. 이번 PR 은 팀원 폴더(`Assets/Yeonju`)라 **머지는 사용자**

## 1. 순서

1. `git fetch origin pull/481/head:pr481` → `git switch -c design/room-stay-from-481 origin/main`
2. **쓰는 파일 목록 만들기(guid 닫힘)** — 저장소 밖 스크래치에서 스크립트로:
   - 시작: `pr481` 의 `Assets/Yeonju/Scenes/fieldpractice-room_stay.unity`
   - `git show pr481:<경로>` 로 텍스트 에셋(`.unity`·`.prefab`·`.mat`·`.asset`·`.controller`·`.anim`·`.overrideController`·`.shadergraph` 등)과 **모든 `.meta`**(fbx·텍스처 `.meta` 의 `externalObjects` 가 재질을 가리킨다)를 읽어 `guid: <32자>` 를 모으고, `pr481` 트리의 `.meta` 로 guid → 경로를 만든 뒤 따라간다(닫힐 때까지)
   - 그 가운데 **#481 이 새로 넣거나 바꾼 파일**(`git diff --name-only origin/main...pr481`)만 고른다 + 그 `.meta` + 새로 생긴 폴더의 폴더 `.meta`
   - `.blend`·`.kra`·이름 끝 `~`·`.bak` 류는 쓰여도 넣지 않는다(쓰이면 보고)
   - guid 가 `pr481`·`origin/main`·**로컬 seo 팩**(`C:/Unity/Workspace/CrimeScene/Assets/Assets/seo/` — git 무시 폴더, 읽기만) 어디에도 없으면 "빠진 참조" 로 보고
3. `git checkout pr481 --pathspec-from-file=<목록 파일>` (한 줄 명령) → `git status` 로 목록과 같은지
4. 크기 점검: 합계, 20 MB 넘는 파일 목록. **쓰이는 파일 중 50 MB 넘는 것이 있으면 넣기 전에 브레인에 묻는다**(EXR 96 MB 등 — 하늘·반사용이면 다른 방법을 정한다)
5. 커밋(`[Design] 채연주 #481 에서 쓰는 파일만 — 대기실 가구·증거`) → 푸시 → PR `--base main`(본문: 원본 #481 대비 파일 수·용량, 뺀 것 분류, 빠진 참조, 증거 5개 이름표 — 2장) → `git switch --detach`
6. 브레인 세션에 "PR 번호·파일 수·용량·빠진 참조 수·증거 표" 를 한 메시지로. **머지하지 않는다**(사용자 몫), #481 닫기도 사용자

## 2. 보고 (PR 본문 + 브레인 메시지, 별도 보고서 파일 없음)

| 항목 | 내용 |
|---|---|
| 넣은 것 | 파일 수·합계 용량·최상위 폴더별 |
| 뺀 것 | 분류별 수·용량(안 쓰는 팩, `.blend`·`.kra`·백업, 큰 원본 등) |
| 큰 파일 | 20 MB 넘는 것 |
| 빠진 참조 | guid·쓰는 곳 |
| 증거 5개 | 씬 오브젝트 이름 → 맞을 `itemId` 추정(다음 통합이 고친다) |

## 3. 금지

- 씬·프리팹·`.meta` 텍스트 편집(deny), 메인 트리 git 조작, 머지, `#481` 브랜치에 커밋
- 하네스·권한·분류기 차단 우회 — 멈추고 정확한 문구를 보고
