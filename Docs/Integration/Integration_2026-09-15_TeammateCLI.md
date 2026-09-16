# 통합 명세: 팀원 CLI 설정 파일 커밋 (2026-09-15)

- 대상 브랜치: `docs/teammate-cli-config`
- 작성: `[브레인] CrimeScene` 세션
- 근거: `Docs/Harness/Teammate_CLI_Guide.md` 3장 (PR #102 로 머지됨)
- 목적: 팀원이 각자 만들면 빠뜨리는 사람이 생기므로, CLI 설정 파일 2개를 저장소에 커밋해 전원이 같은 설정을 쓰게 한다

## 편집 허용 파일

- `.geminiignore` (신규)
- `GEMINI.md` (신규)

위 두 개뿐이다. 다른 파일은 만들거나 고치지 않는다. 특히 `.gitignore`, `CLAUDE.md`, `Packages/`, `ProjectSettings/`, `Assets/` 는 이 작업 범위가 아니다.

## 배경

2026-09-15 에 팀원이 Gemini CLI 로 DB 스키마 초안을 만들었는데, `Server/` 코드를 읽지 못한 상태여서 이미 있는 값 4건을 놓쳤고 생성된 파일 자체가 22행에서 잘렸다. 원인은 한도가 아니라 **컨텍스트 낭비**다.

이 저장소 실측: `Assets/Main/Main_Scene.unity` 한 개가 1.16 MB(대략 30만 토큰)인데, 실제 소스 전부(`.cs` 32개 + `.md` + `.json`)는 17,434줄이다. `.gitignore` 가 `Library/`·`Temp/` 를 막아 주지만 씬·프리팹·meta 는 추적 파일이라 안 걸러진다.

## 작업

### 1. `.geminiignore` 생성 (저장소 루트)

아래 내용 그대로 만든다.

```
# Unity 바이너리·중간 산출물
Library/
Temp/
Logs/
UIElementsSchema/
*.csproj
*.sln

# 워크트리 (저장소 전체 사본이 들어 있어 그대로 두면 몇 배로 읽힌다)
.claude/worktrees/

# 씬·프리팹·메타 (텍스트지만 거대함. 필요하면 경로를 직접 지정해서 열 것)
*.unity
*.prefab
*.meta
*.asset
*.anim
*.controller
*.mat
*.shader
*.uss
*.uxml

# 에셋 원본
*.fbx
*.FBX
*.glb
*.png
*.jpg
*.jpeg
*.tga
*.psd
*.wav
*.mp3
*.ogg

# 잠금 파일
package-lock.json
```

### 2. `GEMINI.md` 생성 (저장소 루트)

아래 내용 그대로 만든다.

```markdown
# GEMINI.md

이 프로젝트의 고정 사실(폴더 담당, 핵심 클래스, 서버 API, 코딩 규약)은 CLAUDE.md 와 같다.

@CLAUDE.md

사용법과 예시는 `Docs/Harness/Teammate_CLI_Guide.md` 를 읽는다.

## CLI 세션 규칙

- 내 폴더(`Assets/<내이름>/`) 밖의 파일은 **읽기만** 한다. 고쳐야 할 것이 있으면 파일·줄·이유를 알려만 주고 직접 고치지 않는다.
- `.unity` / `.prefab` / `.meta` 는 열지 않는다. 씬 연결이 필요하면 "어떤 오브젝트에 무엇을 붙여야 하는지"를 글로 알려 준다.
- `Assets/Main/` 은 통합 전용이다. 누구도 CLI 로 건드리지 않는다.
- 서버 동작을 바꾸거나 DB 스키마를 제안하기 전에 `Server/` 아래 코드를 먼저 읽는다. 특히 `Server/lib/`, `Server/data/`, `Server/index.js`.
- `main` 에 직접 커밋하지 않는다. 브랜치를 만들고 PR 로 올린다. 머지는 정서윤이 한다.
- 일정·범위·담당을 바꾸는 판단은 하지 않는다. 그런 얘기가 나오면 정서윤에게 넘긴다.

## Qwen Code CLI 를 쓰는 경우

이 파일을 `QWEN.md` 로 복사해 쓴다. 내용은 같다.
```

### 3. 확인

커밋 전에 아래를 확인하고 결과를 보고한다.

1. 두 파일이 저장소 루트에 있고, `git status` 에 이 둘만 새로 잡히는가
2. `git check-ignore -v Assets/Main/Main_Scene.unity` 가 `.gitignore` 로는 잡히지 **않는지** (즉 `.geminiignore` 가 `.gitignore` 를 대체하는 게 아니라 별개 파일임을 확인 — `.geminiignore` 는 git 이 읽지 않는다)
3. `.geminiignore` 자체가 `.gitignore` 에 걸려 커밋에서 빠지지 않는가 (`git check-ignore -v .geminiignore GEMINI.md` 가 아무것도 출력하지 않아야 한다)

Unity 컴파일·Play Mode 검증은 **하지 않는다.** 두 파일 모두 Unity 가 읽지 않는 저장소 루트 파일이라 프로젝트에 영향이 없다.

## 커밋·PR

- 브랜치: `docs/teammate-cli-config` (`origin/main` 기준)
- 커밋 제목: `[Docs] 팀원 CLI 설정 파일 추가 (.geminiignore, GEMINI.md)`
- PR 제목 동일. 본문은 `.github/pull_request_template.md` 형식

**머지는 하지 않는다.** 이 PR 은 `Assets/Jeong/`·`Server/`·`Docs/`·`CLAUDE.md` 밖의 저장소 루트 파일을 건드리므로 `CLAUDE.md` 6-6 머지 규칙의 Claude 머지 범위 밖이다(훅 G6 도 막는다). PR 번호와 `git diff --stat origin/main` 결과를 보고하고 사용자가 직접 머지하게 한다.

## Jira

이 작업은 라운드 작업이 아니라 팀 운영 설정이므로 Jira 반영 대상이 아니다. 5단계를 건너뛴다.

## 주의

- `.gitignore` 를 고치지 않는다. `.geminiignore` 는 별개 파일이고 git 동작에 영향을 주지 않는다.
- `CLAUDE.md` 를 고치지 않는다. 팀원 CLI 규칙은 `GEMINI.md` 와 `Docs/Harness/Teammate_CLI_Guide.md` 에만 둔다.
- `@CLAUDE.md` 가 동작하지 않는 Gemini CLI 버전이 있을 수 있다. 그건 팀원이 첫 지시로 보완하면 되므로 이 작업에서 대응하지 않는다.
