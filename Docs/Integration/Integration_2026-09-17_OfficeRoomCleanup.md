# 통합 지시: 오피스룸 프리팹 중복 정리(R)와 오프닝 활성 상태 확정(V)

- 대상 브랜치: `refactor/office-room-prefab`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 계획 항목 **R**·**V** (`Docs/Planning/Plan_Presentation_2026-10-27.md` 2-1, 3장 1주차). Jira **UNITY-210**(R), **UNITY-214**(V)
- 성격: **에디터 작업만 있는 통합 전용 라운드.** 코드 변경이 없어 S2·S3 단계가 없고 작업 보드에도 올리지 않는다(브레인 판단). 검증은 이 문서 4장의 에디터 확인 + 사용자의 머지 전 확인이 대신한다
- **머지는 사용자가 한다.** `Assets/Main/` 이 바뀌는 PR 은 `merge_deny` 대상이다. 통합 세션은 PR 까지 만들고 결과를 보고한다

## 편집 허용 파일

- `Assets/Main/Office Room .prefab` 과 그 `.meta` — **에디터로 이름 변경만**
- `Assets/Main/Prefabs/Office Room.prefab` 과 그 `.meta` — **에디터로 삭제** (2장 확인 통과 시)
- `Assets/Main/Main_Scene.unity` — **에디터로만.** 텍스트 편집 금지
- `Docs/Reviews/2026-09-17_Integration_OfficeRoomCleanup.md` (신규, 통합 보고서. 작업한 날짜로 파일명을 맞춘다)

**`Assets/Yeonju/` 는 건드리지 않는다**(1장 참조). `Packages/`·`ProjectSettings/` 변경이 생기면 커밋에 넣지 않는다.

---

## 1. 브레인이 확인한 사실 (2026-09-17, `origin/main` `5f4a349`)

사본은 계획서가 알던 2개가 아니라 **3개**다.

| 파일 | guid | 크기 | 마지막 커밋 | 참조하는 곳 |
|---|---|---|---|---|
| `Assets/Main/Office Room .prefab` (끝 공백) | `1eca7b5d122928f4ea1b28535794dd42` | 125 KB | 2026-08-24 yoonee123 | **`Assets/Main/Main_Scene.unity`** |
| `Assets/Main/Prefabs/Office Room.prefab` | `1dcc2550eebea314e9e83744db3c2dc2` | 95 KB | 2026-05-19 yoonee123 | **없음** |
| `Assets/Yeonju/Office Room.prefab` | `d59dd7a1f48eb8f4e8699a4776830ce9` | 125 KB | 2026-08-11 yeondu | `Assets/Yeonju/YJ_Test_Scene.unity` |

- 참조는 `Assets/` 아래 `.unity`·`.prefab` 에서 프리팹 guid 를 찾은 결과다(프리팹 인스턴스의 `m_SourcePrefab` 은 씬 파일에 guid 로 남으므로 이 질문에 한해 텍스트 확인이 유효하다). **2장에서 에디터로 다시 확인한다.**
- **정본은 첫 줄**이다. 메인 씬이 이미 이것을 쓰고 있으므로 guid 를 유지한 채 이름만 고친다.
- **Yeonju 사본은 이번에 지우지 않는다.** 채연주의 개인 테스트 씬이 참조하고 있어 지우면 그 씬이 깨진다. 계획서의 "Yeonju 사본 제거"는 브레인이 채연주에게 전달한다(테스트 씬을 정본으로 다시 연결한 뒤 본인이 지우는 것이 맞다). 통합 세션은 보고서에 이 사본이 남아 있다고만 적는다.
- 메인 씬의 이 프리팹 인스턴스에는 활성 상태 덮어쓰기가 **2개** 있다: 루트 `Office Room ` `m_IsActive = 0`, 자식 **`INTERACTION`** `m_IsActive = 0`. 그 밖의 덮어쓰기는 이름 1개와 루트 트랜스폼뿐이다.
- 프리팹 자체에서 비활성으로 저장된 오브젝트는 `PhoneUI_Panel` 하나다(전화 수신 전 숨김 — 의도된 상태로 보인다). 프리팹 안에 `MainCamera` 태그는 없다.

## 2. 작업 전 확인 (에디터)

1. 메인 트리가 `main` 이고 깨끗한지 확인 → `git pull --ff-only` → `git switch -c refactor/office-room-prefab`
2. MCP 로 **CrimeScene** 인스턴스 지정(`Docs/201_common.md` 7장). 콘솔 베이스라인(에러·경고 수)을 적어 둔다
3. `Assets/Main/Prefabs/Office Room.prefab` 을 참조하는 에셋이 **정말 없는지** 에디터로 확인한다(예: `manage_asset` 검색, 또는 Project 창의 Find References In Scene 은 열린 씬만 보므로 `Assets/` 전체 guid 검색을 함께 쓴다). **하나라도 있으면 삭제하지 말고 그 에셋을 보고서에 적고 3-2 를 건너뛴다**

## 3. 작업

### 3-1. 정본 이름에서 끝 공백 제거 (R)

- 에디터에서 `Assets/Main/Office Room .prefab` → `Assets/Main/Office Room.prefab` 로 **이름 변경**(MCP `manage_asset` 의 move/rename 또는 Project 창). 셸의 `git mv`·`mv` 를 쓰지 않는다 — `.meta` 가 따라가야 guid 가 유지된다
- 결과 확인: `.meta` 의 guid 가 `1eca7b5d122928f4ea1b28535794dd42` 그대로인지, `Main_Scene` 의 인스턴스가 Missing 이 아닌지
- 씬 안 인스턴스 이름 `Office Room `(끝 공백)도 `Office Room` 으로 고친다. **이 이름을 문자열로 찾는 코드가 있는지 먼저 확인한다**(`GameObject.Find("Office Room` 검색). 있으면 고치지 말고 파일·줄을 보고서에 적는다

### 3-2. 참조 없는 옛 사본 삭제 (R)

- 2장 3번을 통과했으면 `Assets/Main/Prefabs/Office Room.prefab` 을 에디터에서 삭제한다
- `Assets/Main/Prefabs/` 가 비게 되면 폴더와 `.meta` 도 함께 지운다. 다른 파일이 있으면 둔다

### 3-3. 오프닝 활성 상태 확정 (V)

목표 상태: **루트 `Office Room` 은 비활성으로 저장, 그 안은 켜기만 하면 오프닝이 도는 상태.** 흐름 관리자(항목 Q, UNITY-206)가 나중에 루트만 켜고 끈다.

- 메인 씬의 인스턴스에서 **`INTERACTION` 의 `m_IsActive` 덮어쓰기를 되돌린다**(Revert — 프리팹 값은 활성이다). 루트의 비활성 덮어쓰기는 **그대로 둔다**
- `PhoneUI_Panel` 은 프리팹 값(비활성) 그대로 둔다
- 프리팹 파일 자체의 내용은 바꾸지 않는다. 바꿔야 오프닝이 돈다면 바꾸지 말고 4장 결과와 함께 보고한다

## 4. 검증 (Play Mode)

1. 저장된 상태 그대로 Play → **심문실 동선이 이전과 같은지**(착석·용의자 선택·채팅 1회). 콘솔 에러·경고가 베이스라인과 같은지
2. **오프닝 확인(저장하지 않는 임시 조작)**: Play 전에 루트 `Office Room` 과 `Player (Office)` 를 켜고 `Player (Interrogation)` 을 끈 뒤 Play → 독백 타자기 → 전화벨 → `M` 수신 → 조력자 대사 → 문 안내까지 도는지 본다. 키 입력은 백그라운드 에디터에 주입되지 않으므로 메서드 경로로 확인하고, 실제 키 조작은 **사용자 확인 항목**으로 보고서에 남긴다
   - `Docs/205_audio_sequence.md` 2장은 "`MainCamera` 태그 카메라 2개 문제를 먼저 정리"해야 한다고 적고 있다. 2번 조작에서 이 문제가 실제로 나는지(카메라가 둘 다 켜지는지, `Camera.main` 이 어느 쪽을 잡는지) **관찰만 하고 고치지 않는다.** 고치는 일은 흐름 관리자(Q) 명세의 몫이다
3. 확인이 끝나면 **임시 조작을 되돌리고**(씬 Revert 또는 저장 없이 닫고 다시 열기) `git status` 로 의도한 변경만 남았는지 본다. 씬 diff 에 직렬화 잡음이 섞이면 정규화 요령(`crimescene-session-workflow` 기록)을 따른다

## 5. 커밋·PR

- 커밋 첫 줄: `[Refactor] 오피스룸 프리팹 정본 정리와 오프닝 활성 상태 확정`. 본문에 파일별 요약과 4장 결과
- `gh pr create --base main`, 본문은 `.github/pull_request_template.md` 형식. `git diff --stat origin/main` 범위를 적는다. 기대 범위: 프리팹 이름 변경 1쌍, 삭제 1쌍(+폴더 메타), `Main_Scene.unity`, 통합 보고서
- **머지하지 않는다.** 사용자에게 PR 번호와 "에디터에서 확인할 것"(오프닝 키 조작, 심문실 동선)을 보고한다. 사용자가 머지하면 메인 트리를 `main` 으로 되돌리고 `git pull --ff-only`

## 6. Jira (머지 뒤)

Jira 세션(없으면 보고서에 적어 브레인에 전달): **UNITY-210** 완료 — 단 "Yeonju 사본은 채연주 몫으로 남음"을 댓글로. **UNITY-214** 완료(4장 2번이 통과했을 때만. 오프닝이 돌지 않으면 "진행 중"으로 두고 사유를 적는다).

## 7. 통합 보고서 필수 항목

- 2장 3번 참조 확인 결과, 3-1 의 guid 유지 확인, 4장 결과(콘솔 수치 포함), 사용자 확인 항목
- `## 문서 영향` — 예상: `Docs/201_common.md` 3장 표의 `Office Room ` 프리팹 행(이름·`INTERACTION` 상태), `Docs/205_audio_sequence.md` 2장(메인 씬 상태, 카메라 관찰 결과), `Docs/SUMMARY.md` 오프닝 행, 계획서 1-1 의 정본 경로 설명
- `## 정리` — 이 라운드와 함께 치울 것:
  - 워크트리 `goofy-lewin-09e5e5`, `upbeat-shtern-0ba786`(둘 다 detached. 해당 세션이 보관된 뒤에 제거. 커밋되지 않은 파일이 있으면 지우지 말고 보고)
  - 머지된 로컬 브랜치, 브레인 문서 워크트리 `docs-game-round` 는 **브레인이 쓰는 중이므로 제외**
  - 빈 폴더 `.claude/worktrees/relaxed-pike-f4555e` 는 사용자 수동 삭제 대상으로 다시 안내
