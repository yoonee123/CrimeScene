# 하네스 문서는 하네스 저장소로 옮겼다 (2026-09-17)

세션 하네스의 **문서·규약·훅의 정본**은 2026-09-17 에 전용 저장소로 옮겼다(UNITY-217).

- 저장소: `github.com/yoonee123/claude-harness` (비공개), 로컬 `C:/Unity/Workspace/claude-harness`
- 규약 정본 `home/CLAUDE.md`, 훅 정본 `home/hooks/`. 사용자 홈 `~/.claude/` 는 그 저장소의 `install.ps1` 이 넣는 **설치본**이다
- 들여온 커밋 `8f1d7e6`(이 폴더의 원본을 바이트 그대로), 머지 커밋 `b9879d3`(PR #1)·`bcc976e`(PR #2, S3 지적 반영)

## 옮긴 파일

전부 하네스 저장소의 같은 상대 경로 `Docs/Harness/` 에 있다.

| 파일 | 내용 |
|---|---|
| `Harness_Thin.md` | 하네스 설계 정본 (원칙·deny·훅·구멍) |
| `Harness_Guide.md` | 하네스 사용법 (5분, 명령 치트시트) |
| `Harness_HowTo_2026-09-17.pdf` | 사용 설명서 (사용자용) |
| `Harness_Overview_2026-09-17.pdf` | 규약 한눈에 보기 |
| `make_harness_howto_pdf.py`, `make_harness_overview_pdf.py` | 위 PDF 두 개의 생성기 |
| `Harness_Session_Rules.md`, `Harness_Core_Portable.md`, `Harness_UserScope_Hooks.md` | 옛 하네스 명세 (폐기된 역할 훅 시기의 기록) |

이 저장소에서의 이력은 지워지지 않았다 — `git log -- Docs/Harness/` 로 볼 수 있다.

## 이 폴더에 남는 것

- `Teammate_CLI_Guide.md` — 팀원용 CLI 가이드
- 이 안내문

## 이 프로젝트의 값은 계속 이 저장소에 있다

담당 폴더·역할별 편집 경로·머지 범위는 저장소 `CLAUDE.md`, 훅이 읽는 값은 `.claude/guard.json`, 프로젝트 deny 는 `.claude/settings.json`. 옮긴 것은 **규칙과 그 문서**이고 값은 옮기지 않았다.

## 팀원에게

하네스 저장소는 비공개라 팀원은 읽을 수 없다. 팀원이 읽을 문서는 `Teammate_CLI_Guide.md` 와 저장소 `CLAUDE.md` 다.

## 옛 경로가 남아 있는 문서

`Docs/Reviews/`·`Docs/Integration/`·`Docs/Handoff/` 와 `Docs/Specs/Task_Guard*.md` 의 경위 서술에 나오는 `Docs/Harness/Harness_*.md` 는 **시점 기록이라 고치지 않았다.** 하네스 저장소의 같은 상대 경로로 읽으면 된다.
