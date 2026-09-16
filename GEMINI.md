# GEMINI.md

이 프로젝트의 고정 사실(폴더 담당, 통합 씬, 코딩 규약)은 Docs/201_common.md 에,
서버 API 는 Docs/206_server.md 에 있다. 작업 규칙은 CLAUDE.md 와 같다.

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
