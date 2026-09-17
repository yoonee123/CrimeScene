# 통합 지시: 오프닝 음원 3종 재연결 (오피스룸 정본 프리팹)

- 대상 브랜치: `fix/opening-audio-relink`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 근거: 통합 보고 `Docs/Reviews/2026-09-17_Integration_OfficeRoomCleanup.md`(PR #168)의 "브레인 판단이 필요한 것" 1번. 브레인이 `origin/main`·PR #168 브랜치에서 사실을 다시 확인했다(1장)
- Jira: 신규 이슈(브레인이 PR #168 머지 뒤 만든다. 키가 나오면 PR 본문에 적는다)
- 성격: **에디터 작업만 있는 통합 전용 라운드.** 코드 변경이 없어 S2·S3 단계가 없고 작업 보드에 올리지 않는다(브레인 판단). 검증은 4장 + 사용자의 머지 전 확인
- **선행 조건: PR #168 이 `main` 에 머지돼 있어야 한다**(같은 프리팹을 만진다). 머지 전이면 시작하지 않는다
- **머지는 사용자가 한다**(`Assets/Main/` 변경 → `merge_deny`)

## 편집 허용 파일

- `Assets/Main/Office Room.prefab` — **에디터로만.** 음원 참조 3곳 외에는 바꾸지 않는다
- `Docs/Reviews/<작업한 날짜>_Integration_OpeningAudioRelink.md` (신규, 통합 보고서)

`Assets/Yeonju/` 는 건드리지 않는다(음원 파일은 **참조만** 한다. 옮기거나 다시 임포트하지 않는다). `Main_Scene.unity` 에 변경이 생기면 원인을 확인하고, 의도한 변경이 아니면 되돌린다.

---

## 1. 확인된 사실 (2026-09-17)

오프닝을 시연에 넣기로 확정했다(`Docs/Planning/Plan_Presentation_2026-10-27.md` 6-2). 그런데 정본 프리팹의 오프닝 소리 3종이 무음이다.

- 원인: 커밋 `a3e6900`(2026-08-31, 음원 폴더 구조화)에서 음원의 `.meta` 가 따라가지 않아 guid 가 새로 발급됐다. 프리팹은 옛 guid 를 들고 있어 clip 이 비어 있다
- 옛 guid 3개는 저장소의 어떤 `.meta` 에도 없다(`git grep` 0건)

| 용도 | 프리팹이 든 옛 guid (없는 파일) | 연결할 파일 | 새 guid |
|---|---|---|---|
| 타자기 효과음 | `2aa3f4c1…` | `Assets/Yeonju/Audio/4_UI/Typewriter.mp3` | `518360c12f9b3064da5c0260d5968569` |
| 전화벨 | `ed6abfc7…` | `Assets/Yeonju/Audio/3_SFX/Ringtone_Audio.wav` | `7130afdc489b472448a4c308d22fb27b` |
| 전화 수신음 | `0329c83c…` | `Assets/Yeonju/Audio/3_SFX/Accept_Audio.wav` | `dc27f2a25d835ed4bb87564d3288e151` |

- 어느 컴포넌트의 어느 필드인지는 에디터에서 확인한다(`OpeningSequence`·`PhoneTrigger` 의 AudioClip 필드 또는 `AudioSource.clip`. Missing 으로 보이는 곳이 3곳이어야 한다). **3곳이 아니면 멈추고 보고한다**
- `Assets/Yeonju/Office Room.prefab` 도 같은 상태지만 **이번 범위가 아니다**(사용자 결정: 그 사본은 그대로 둔다)

## 2. 작업 전 확인

1. 메인 트리가 `main` 이고 깨끗한지, PR #168 이 머지됐는지 확인 → `git pull --ff-only` → `git switch -c fix/opening-audio-relink`
2. MCP 로 CrimeScene 인스턴스 지정. 인스턴스가 0개면 사용자에게 에디터의 MCP Start Session 을 요청한다. 콘솔 베이스라인을 적어 둔다

## 3. 작업

- 프리팹 `Assets/Main/Office Room.prefab` 을 열어 Missing 인 AudioClip 참조 3곳에 1장 표의 파일을 연결하고 저장한다
- 볼륨·`trimStartTime`·타이밍 값은 바꾸지 않는다. 소리가 너무 크거나 어긋나 보여도 **고치지 말고 보고서에 적는다**(값 조정은 채연주 몫)
- 저장 뒤 `git diff` 가 그 3곳의 guid 변경뿐인지 확인한다. 직렬화 잡음이 섞이면 정규화 요령을 따른다

## 4. 검증 (Play Mode, 임시 조작은 저장하지 않는다)

1. 저장된 상태 그대로 Play → 심문실 동선 이상 없음, 콘솔이 베이스라인과 같음
2. 임시로 루트 `Office Room` 과 `Player (Office)` 를 켜고 `Player (Interrogation)` 을 끈 뒤 Play → 타자기 소리가 독백과 함께 나는지, 전화벨이 울리는지. `AudioSource.isPlaying`·`clip` 이름을 메서드 경로로 확인한다. 수신음은 `M` 키 뒤에 나므로 **사용자 확인 항목**으로 남긴다
3. 임시 조작을 되돌리고 `git status` 로 의도한 변경만 남았는지 확인

## 5. 커밋·PR

- 커밋 첫 줄: `[Fix] 오프닝 음원 3종 재연결 (오피스룸 정본 프리팹)`
- `gh pr create --base main`, 본문은 PR 템플릿 형식, `git diff --stat origin/main...HEAD` 범위 기재. 기대 범위: 프리팹 1개 + 통합 보고서
- **머지하지 않는다.** 사용자에게 PR 번호와 에디터 확인 항목(타자기·전화벨·`M` 뒤 수신음)을 보고한다. 사용자가 머지하면 메인 트리를 `main` 으로 되돌리고 `git pull --ff-only`

## 6. 통합 보고서 필수 항목

- 연결한 3곳(컴포넌트·필드 이름), diff 범위, 4장 결과와 콘솔 수치, 사용자 확인 항목
- `## 문서 영향` — 예상: `Docs/205_audio_sequence.md` 2장(음원 참조 상태)
- `## 정리` — 이 라운드의 브랜치. 그 밖에 남은 것: 빈 폴더 `.claude/worktrees/upbeat-shtern-0ba786`(세션 보관 뒤 사용자 수동 삭제)
