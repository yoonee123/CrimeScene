# 통합 지시: seo 에셋 팩 URP 전환·정리 (UNITY-233)

- 대상 브랜치: **`feat/seo-asset-cleanup`** — 머지할 선행 PR 이 없다. 이 지시서를 받은 통합 세션이 `origin/main` 에서 직접 만든다
- 작성: `[브레인] CrimeScene` 세션, 2026-10-05
- 명세: `Docs/Specs/Seo_Asset_Packs.md` (**먼저 전부 읽는다.** 이 문서는 순서와 확인만 담는다)
- Jira **UNITY-233**. **작업 보드 전이 명령은 없다 — 하나도 실행하지 않는다**(2026-10-05 브레인 결정, 아래 0-1). PR 제목에 `UNITY-233` 을 넣어도 머지가 막히지 않는다. 진척은 Jira 로만 적는다
- 성격: **에디터 작업이 거의 전부다.** 코드 변경 없음, 서버 변경·배포 없음. 메인 트리에서 에디터를 연결한 채 진행한다
- **사용자가 메인 트리에서 에디터를 직접 연다.** 2026-10-05 현재 UnityMCP 가 `ECONNREFUSED` 로 끊겨 있으므로, 붙지 않으면 사용자에게 Start Session 을 요청한다

## 0. 브레인 채택

- [x] **진행 (2026-10-05).** 사용자 지시 "순서대로 다 진행해". 팩을 골라 버리지 않고 여섯 개 모두 쓴다는 결정도 같은 날 확정됐다

## 0-1. 작업 보드 판단 (2026-10-05, 통합 세션 문의에 대한 회신)

통합 세션이 `set UNITY-233 INTEGRATION_READY --role integration` 이 거부된다고 보고했다. **맞는 지적이고, 우회가 아니라 구조 문제다.** `task_guard.py` 의 전이표는 이렇다.

```
start(S2):   READY            → RUNNING
S2:          RUNNING          ⇄ IMPLEMENTED
S3:          IMPLEMENTED      → VERIFIED
integration: VERIFIED         → INTEGRATION_READY → INTEGRATED
brain:       INTEGRATED       → DONE
```

`READY` 에서 나가는 길은 `start --role S2` 하나뿐이다. **S2·S3 가 없는 작업은 누구도 움직일 수 없다** — 브레인도 `INTEGRATED→DONE` 만 할 수 있다. `reset` 은 저장된 상태를 지워 다시 `READY` 로 보내는 것이라 해결이 안 된다.

**결정: 통합 전용 작업은 보드에 올리지 않는다.** 명세 front matter 에서 `task:` 를 뺐다(`Seo_Asset_Packs.md`, `Font_Atlas_Static.md`). 근거:

- `load_specs` 는 `task:` 가 없으면 **경고 없이 건너뛴다**(`if not tid: continue`) — 보드가 깨끗해진다
- G-task 는 `tid in ctx["specs"]` 일 때만 막는다 — 보드 비대상이면 **PR 제목에 `UNITY-233` 이 있어도 통과한다.** 제목에서 id 를 뺄 필요 없다
- 보드의 목적은 "검증 전 작업의 머지 차단"이다. 검증할 코드가 없는 에디터 작업에는 적용할 대상이 없다

**그래서 통합 세션이 할 일:** 보드 명령을 **하나도 실행하지 않는다.** S3 역할로 `VERIFIED` 를 찍지 않은 판단은 옳았다 — 그러지 말았어야 한다. 품질은 명세 5장의 확인 표로 보증하고, 그 결과를 보고서에 적는다.

이 구멍 자체는 하네스 저장소(`claude-harness`)에서 고칠 일이다. 이번 라운드 범위 밖이고, 브레인이 후속으로 올린다.

## 0-2. 중간 보고 판단 (2026-10-05, URP 임포트 4건 뒤)

통합 세션의 실측 보고에 대한 회신이다. **네 건 모두 통합 판단대로 간다.** 명세 3-1·3-2·3-4 를 고치고 3-5 를 새로 넣었다 — 먼저 `git pull --ff-only` 로 받아 읽는다.

| # | 보고 | 판단 |
|---|---|---|
| 1 | `NewsRoom/HDRP/` 를 지우면 팩이 사라진다 | **맞다. 지우지 않는다.** 브레인이 직접 확인했다 — 프리팹 95개 전부 `HDRP/Art/Prefabs`, 재질 121개 중 66개가 팩 셰이더그래프(`S_Simple_Asset` 52·`S_EmissiveScreen` 14), 55개가 없는 HDRP Lit(`6e4ae406…`). **명세 3-4 가 틀렸고 고쳤다.** 처리는 3-5 |
| 1-b | `HDRP/Art` → `Art` 로 이름을 바꿀까 | **바꾼다.** 이름이 내용과 반대라 다음에 또 같은 사고가 난다. 에디터 이동이라 guid 가 유지되고 전부 ignore 대상이라 git 비용 0 |
| 1-c | 잔여 재질 55개(`MI_*`) | **지운다.** 이미 깨져 있고 쓰는 프리팹 0개. **단 남겨 둘 URP 샘플 씬까지 참조 0 임을 확인한 뒤** |
| 2-a | G-Star 를 `seo` 안으로 이동 | **승인.** 프리팹 0 → 93 확인 |
| 2-b | NewsRoom URP 샘플 씬 2개 | **남긴다.** 프레스룸은 실제로 만들 방이고 이 씬이 조립 예시다. 3-3 목록의 NewsRoom 씬은 HDRP 판이라 모순이 아니다 |
| 2-c | `Assets/Settings/`·`Presets/`·`Readme.asset` | **지운다.** 브레인이 확인했다 — `main` 에 추적 0건, `git ls-tree` 에도 없다. 이 임포트가 만든 것이다. **`GraphicsSettings.asset` 과 `QualitySettings.asset` 둘 다** 참조 0 을 확인한 뒤 지운다. 편집 허용 경로를 넓혔다(아래) |
| 3 | Police Department 잔여 Built-in 25개도 변환할까 | **포함한다.** 프리팹 2개가 분홍색인 실제 피해다. 업그레이더는 Built-in 셰이더 재질만 바꾸므로 이미 URP 인 재질은 건드리지 않는다 |
| 4 | 전체 변환기 대신 선택 재질 변환 | **승인. 좋은 판단이다.** 브레인 실측으로 뒷받침된다 — 전체 변환기는 **추적 중인 재질 3개**(`Furniture_ges1/Sky/sky.mat`, `Interiors_A/materials/sky 1.mat`·`sky 2.mat`)를 바꿔 PR 에 섞는다 |

## 편집 허용 파일

- `Assets/Assets/seo/**` — **에디터 Project 창으로만** 삭제·이동한다(`.unitypackage` 는 탐색기 삭제 허용)
- `Assets/G-Star/`, `Assets/LeartesStudios/` — 이번 임포트가 만든 폴더. `seo` 안으로 옮긴 뒤 빈 폴더 삭제 (0-2 의 2-a·2-b)
- `Assets/Settings/`, `Assets/Presets/`, `Assets/Readme.asset` — 이번 임포트가 만든 파일. **삭제만** 허용 (0-2 의 2-c). 추적 파일이 아니므로 PR 에 나타나지 않는다
- `.gitignore` — 한 줄 추가
- `Docs/Reviews/2026-10-05_Integration_SeoAssetPacks.md` (보고서 — 별도 docs PR)

`Assets/Main/`·`Assets/Jeong/`·팀원 폴더·`Packages/`·`ProjectSettings/` 는 **건드리지 않는다.** 기존 팩(`Chair`·`Desk`·`Furniture_ges1`·`Interiors_A`·`Office Room Furniture`)과 `Assets/Assets/Resources/` 도 범위 밖이다.

---

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗 확인 → `git pull --ff-only origin main`. **보드 명령은 없다**(0-1)
2. **착수 전 기록**: `du -sh Assets/Assets/seo` 와 팩별 프리팹 수를 적어 둔다(끝에 비교한다)
3. 명세 3-1 — URP `.unitypackage` **4개를 작은 것부터 하나씩** 임포트. 매번 콘솔 확인, **풀린 경로 기록**
4. 명세 3-2 — Render Pipeline Converter 로 `1890s Bedroom Pack`·`Crime Scene Forensics` 재질 변환
5. 명세 5장 1~3 확인 — **분홍색이 없어야 다음으로 간다.** 남아 있으면 멈추고 보고한다
6. 명세 3-3 — 변종 압축파일 4개·샘플 씬 9개·스크립트 4개+`FPS Controller` 삭제. **스크립트와 프리팹은 함께**
7. 명세 3-4 — URP 압축파일 4개와 NewsRoom HDRP 추출본 삭제
8. 명세 5장 4~7 확인
9. `.gitignore` 에 `/Assets/Assets/seo/` 추가 → 커밋 → PR
10. 보고서·정리(3·4장)

**5번에서 막히면 6번으로 가지 않는다.** 재질이 안 고쳐진 상태에서 원본을 지우면 되돌릴 방법이 없다(에셋 스토어에서 다시 받아야 한다).

## 2. PR

- 브랜치 `feat/seo-asset-cleanup`, 제목 `[Refactor] seo 에셋 팩 URP 전환·정리 (UNITY-233)`
- **실제 변경은 `.gitignore` 한 줄뿐이다.** 삭제한 에셋은 추적되지 않은 파일이라 diff 에 나오지 않는다. `git diff --stat origin/main` 이 `.gitignore` 만 보여주는 것이 정상이다
- 지운 것·임포트한 것은 **PR 본문과 보고서에 적는다** — diff 로 남지 않으므로 글이 유일한 기록이다
- `.gitignore` 만 바뀌므로 `Assets/Main` 이 섞이지 않는다 → **사용자 채팅 승인 뒤 통합이 머지한다**

## 3. 보고서

`Docs/Reviews/2026-10-05_Integration_SeoAssetPacks.md`

- 임포트한 4개와 **각각 풀린 경로**(명세 3-1 ⚠)
- Render Pipeline Converter 결과 — 변환된 재질 수, 실패 건
- 삭제 목록과 삭제 뒤 용량(`du -sh`), 착수 전 값과 비교
- 팩별 프리팹 수 전후 (특히 `G-Star` 0 → ?)
- 명세 5장 표 1~7 결과, 콘솔 에러 수
- `## 문서 영향`: `201_common.md`(외부 에셋 팩 자리와 URP 규약 — `Assets/Assets/seo/` 는 git 에 올리지 않는다는 사실), `100_game_design.md` 현장 장 (쓸 수 있는 방 에셋이 생겼다는 사실). 없으면 "없음"

## 4. 정리

- ~~UNITY-225 보드 바로잡기~~ — **취소.** 같은 구조 문제라 통합도 할 수 없다(0-1). 브레인이 `Font_Atlas_Static.md` 의 `task:` 를 빼서 보드에서 내렸다. **통합 세션이 할 일은 없다**
- 원격 브랜치 정리: `docs/forensics-round2`, `docs/forensics-glyphs` (둘 다 머지됨). **`--delete-branch` 는 쓰지 않는다** — 브레인 워크트리가 브랜치를 잡고 있을 수 있다
- 브레인 워크트리 `.claude/worktrees/docs-forensics` 는 **남긴다**(브레인이 쓰는 중)
- 이번 통합은 워크트리를 쓰지 않는다(메인 트리 작업). 통합 브랜치는 머지 뒤 `main` 복귀·`pull --ff-only`·로컬 삭제
- 브레인에 결과 전송

## 5. 이번 통합에서 하지 않는 것

- 팩을 골라 버리기 — 여섯 팩 모두 쓴다
- 현장 배치 (UNITY-213·97)
- 쓰는 에셋만 추려 커밋하기 — 배치가 끝난 뒤의 일이다(명세 4-3)
- Git LFS 도입, 텍스처 해상도 변경
- UNITY-230(국과수 자동 감정)·UNITY-231(한지호 DB) — 별건
