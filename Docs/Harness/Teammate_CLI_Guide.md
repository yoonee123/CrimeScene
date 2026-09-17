# 팀원용 CLI 가이드 (Gemini CLI 기준)

구독 없이 AI CLI 로 CrimeScene 작업을 하기 위한 안내입니다. 설정 3개만 하면 됩니다.
작성 2026-09-15 / 대상: 한지호, 김서연, 채연주

---

## 0. 5분 요약

1. 저장소 루트에 `.geminiignore` 와 `GEMINI.md` 를 만든다 (3장에 내용 그대로 있음)
2. Gemini CLI 는 **구글 계정으로 로그인**한다. API 키는 쓰지 않는다
3. "프로젝트 파악해줘" 라고 하지 않는다. **파일 경로를 직접 준다**
4. 내 폴더(`Assets/<내이름>/`) 밖은 읽기만 한다
5. `.unity`, `.prefab`, `.meta` 는 열지 않는다
6. `main` 에 직접 커밋하지 않는다. 브랜치 → PR → 정서윤 머지

---

## 1. 왜 1메시지 만에 토큰이 끝나는가

도구 문제도 한도 문제도 아닙니다. **Unity 프로젝트를 통째로 읽히면 어떤 CLI 든 한 턴에 컨텍스트가 끝납니다.**

이 저장소 실측(2026-09-15):

| 항목 | 크기 |
|---|---|
| `Assets/Main/Main_Scene.unity` | **1.16 MB** — 텍스트 YAML, 대략 30만 토큰 |
| `Sleep_yeon_Scene.unity` / `SuspectSelect_Scene.unity` / `Login.unity` | 776 / 500 / 328 KB |
| `.prefab` 파일 | 301개 |
| `.meta` 파일 | 1,156개 |
| **실제 소스 전부** (`.cs` 32개 + `.md` + `.json`) | **17,434줄** |

메인 씬 하나가 프로젝트의 모든 소스 코드보다 훨씬 큽니다. "프로젝트 파악해줘" 한 마디면 CLI 가 파일 목록을 훑고 씬·프리팹 YAML 을 읽기 시작하는데, 그러면 정작 필요한 `.cs` 파일을 읽을 자리가 남지 않습니다.

`.gitignore` 에 `Library/`·`Temp/` 는 들어 있고 Gemini CLI 도 기본적으로 `.gitignore` 를 존중하지만, **씬·프리팹·meta 는 git 이 추적하는 파일이라 안 걸러집니다.** 여기가 구멍입니다.

---

## 2. 로그인 방식부터 확인

Gemini CLI 는 **구글 계정 OAuth 로그인** 쪽 무료 한도가 AI Studio API 키보다 훨씬 넉넉합니다. "한 번 물어봤는데 한도가 끝났다" 면 API 키로 붙어 있을 가능성이 큽니다.

- 환경변수 `GEMINI_API_KEY` 가 설정돼 있으면 지우고 다시 실행
- 처음 실행 시 브라우저가 열리면 구글 계정으로 로그인

그래도 한도가 모자라면 **Qwen Code CLI** 를 병행하세요. Gemini CLI 포크라 조작법이 거의 같고 아래 설정 파일도 그대로 통합니다(`GEMINI.md` 대신 `QWEN.md`).

학생이면 **GitHub Student Developer Pack** 으로 Copilot Pro 가 무료입니다. 확인해 볼 값어치가 있습니다.

---

## 3. 설정 파일 2개

### 3-1. `.geminiignore`

저장소 루트(`C:\Unity\Workspace\CrimeScene\.geminiignore`)에 만듭니다. `.gitignore` 와 같은 문법입니다.

```
# Unity 바이너리·중간 산출물
Library/
Temp/
Logs/
UIElementsSchema/
*.csproj
*.sln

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

이것만으로 CLI 가 읽을 수 있는 대상이 약 17,000줄로 줄어듭니다. 프로젝트 전체를 읽혀도 한 턴에 안 끝납니다.

### 3-2. `GEMINI.md`

같은 위치에 만듭니다. `CLAUDE.md` 는 세션 규칙이고 프로젝트 사실은 `Docs/201_common.md` 에 있습니다. 둘 다 가리킵니다.

```markdown
# GEMINI.md

이 프로젝트의 고정 사실(폴더 담당, 통합 씬, 코딩 규약)은 Docs/201_common.md 에,
서버 API 는 Docs/206_server.md 에 있다. 작업 규칙은 CLAUDE.md 와 같다.

@CLAUDE.md

## CLI 세션 규칙

- 내 폴더(`Assets/<내이름>/`) 밖의 파일은 **읽기만** 한다. 고쳐야 할 것이 있으면 파일·줄·이유를 알려만 주고 직접 고치지 않는다.
- `.unity` / `.prefab` / `.meta` 는 열지 않는다. 씬 연결이 필요하면 "어떤 오브젝트에 무엇을 붙여야 하는지"를 글로 알려 준다.
- 서버 동작을 바꾸거나 DB 스키마를 제안하기 전에 `Server/` 아래 코드를 먼저 읽는다. 특히 `Server/lib/`, `Server/data/`, `Server/index.js`.
- `main` 에 직접 커밋하지 않는다. 브랜치를 만들고 PR 로 올린다. 머지는 정서윤이 한다.
- 일정·범위·담당을 바꾸는 판단은 하지 않는다. 그런 얘기가 나오면 정서윤에게 넘긴다.
```

`@CLAUDE.md` 가 동작하지 않는 버전이면 그 줄을 지우고, 대신 첫 지시에 "`Docs/201_common.md` 를 먼저 읽어" 라고 쓰면 됩니다.

---

## 4. 이렇게 말하세요

### 하지 말 것

| 나쁜 지시 | 왜 |
|---|---|
| "프로젝트 파악해줘" | 컨텍스트가 한 턴에 소진된다 |
| "이 기능 만들어줘" (경로 없이) | 엉뚱한 폴더를 고친다 |
| "씬에 연결해줘" | CLI 가 `.unity` 를 텍스트로 편집하면 씬이 깨진다 |
| "전체 코드 리뷰해줘" | 위와 같음 |

### 할 것

경로와 목표를 같이 줍니다.

```
Assets/Sleepyeon/SourceCode/RoomInventoryManager.cs 의 405~427행에
등장인물 이름이 하드코딩돼 있어. 박미녀 -> 한미녀, 하백조 -> 김백조,
홍기자 -> 정기자, 오원장 -> 채원장 으로 바꿔줘.
다른 파일은 건드리지 마.
```

```
Server/lib/state.js 와 Server/index.js 를 읽고,
심문 세션이 시작될 때 어떤 값이 초기화되는지 표로 정리해줘.
코드는 아직 고치지 마.
```

```
Docs/Planning/Plan_Presentation_2026-10-27.md 의 2-1 표에서 내 담당 항목만 뽑아서
이번 주에 뭘 해야 하는지 알려줘.
```

**요령**: "읽어 → 정리해 → (확인 후) 고쳐" 3단계로 나누면 한 번에 다 시키는 것보다 토큰도 적게 들고 결과도 정확합니다.

---

## 5. 폴더와 금지 사항

| 폴더 | 담당 |
|---|---|
| `Assets/Jeong/` | 정서윤 |
| `Assets/Jiho/` | 한지호 |
| `Assets/Sleepyeon/` | 김서연 |
| `Assets/Yeonju/` | 채연주 |
| `Assets/Main/` | 통합 전용 — **아무도 CLI 로 건드리지 않는다** |
| `Server/` | 정서윤 (읽기는 누구나) |
| `Docs/` | 읽기는 누구나, 쓰기는 정서윤 |

**절대 하지 말 것**

- `Assets/Main/Main_Scene.unity` 편집 — 통합 세션만 만집니다. 넷이 동시에 고치면 충돌로 씬이 날아갑니다
- `.prefab` 파일을 텍스트 편집기로 수정 — 반드시 Unity 에디터에서
- `Packages/manifest.json`, `ProjectSettings/` 수정 — 팀 전체에 영향
- `.env` 파일이나 `.pem` 키 파일 내용을 CLI 에 붙여넣기

---

## 6. 브랜치와 PR

기존 방식 그대로입니다. CLI 를 쓴다고 달라지지 않습니다.

```bash
git checkout -b feat/내작업이름
# 작업
git add <내가 고친 파일만>
git commit -m "[Feat] 한글 요약"
git push -u origin feat/내작업이름
```

- 커밋 첫 줄은 `[Feat]`, `[Fix]`, `[Refactor]`, `[Design]` 중 하나 + 한글 요약
- PR 본문은 `.github/pull_request_template.md` 형식을 따릅니다
- **PR 올리기 전에 `git diff --stat origin/main` 으로 남의 폴더 파일이 섞였는지 확인**하세요. 섞였으면 빼고 다시 올립니다
- 머지는 정서윤이 합니다

---

## 7. 실제 사례: 서버 코드를 안 읽고 쓴 DB 스키마

2026-09-15 에 팀원이 Gemini CLI 로 DB 스키마 초안을 만들었는데, `Server/` 를 읽지 못한 상태여서 아래를 전부 놓쳤습니다.

| 놓친 것 | 실제로 어디 있었나 |
|---|---|
| 증거 연관도 표가 이미 서버 상수로 존재 | `Server/data/suspects.js:179` `EVIDENCE_TIERS` |
| `sessions_used` 가 기존 `interrogation_log.chat_count` 와 중복 | `Server/index.js:104`, `:139` |
| `evidence_left` 가 기대와 다름 | `Server/lib/tension.js` `EVIDENCE_PER_SESSION`(1). 세션 시작 때 1, 세션 밖에서는 0 이 정상이다 (`Docs/206_server.md` 1장) |
| `items.item_id` 의 `fire extinguisher` 공백 때문에 외래키가 깨짐 | `Docs/Planning/Briefing_2026-09-15.md` 4장 2번 |

게다가 생성된 `.md` 파일 자체가 **22행에서 잘려** 있었습니다. 토큰이 떨어진 것입니다.

`Server/` 전체는 약 2,000줄이라 `.geminiignore` 만 있으면 통째로 읽힙니다. **서버를 건드리는 제안을 하기 전에 `Server/lib/`, `Server/data/`, `Server/index.js` 를 먼저 읽히세요.**

---

## 8. 담당자별 첫 지시 템플릿

첫 메시지로 그대로 붙여 넣으면 됩니다.

**한지호**
```
Docs/201_common.md 와 Docs/Planning/Briefing_2026-09-15.md 를 읽어.
내 담당은 Assets/Jiho/ 와 DB 쪽이야.
DB 작업을 제안하기 전에 Server/lib/, Server/data/, Server/index.js 를 먼저 읽고
이미 있는 값과 겹치지 않는지 확인해줘.
씬과 프리팹은 열지 마.
```

**김서연**
```
Docs/201_common.md 와 Docs/204_rooms_notebook.md 를 읽어. 내 담당은 Assets/Sleepyeon/ 이야.
수첩(NotebookManager)과 방별 인벤토리(RoomInventoryManager) 를 맡고 있어.
Assets/Sleepyeon/SourceCode/ 안의 .cs 파일만 고치고,
씬·프리팹은 열지 말고 필요한 연결은 글로 알려줘.
```

**채연주**
```
Docs/201_common.md 와 Docs/205_audio_sequence.md 를 읽어. 내 담당은 Assets/Yeonju/ 야.
오디오·오프닝 연출·엔딩 영상을 맡고 있어.
Assets/Yeonju/ 안의 .cs 파일만 고치고,
씬·프리팹·오디오 파일은 열지 마.
```

---

## 9. 훅은 여러분 쪽에 안 붙습니다

정서윤 쪽 Claude Code 에는 역할 경계를 강제하는 훅(`.claude/hooks/`)이 걸려 있지만, **Gemini CLI 에는 그런 장치가 없습니다.** 위 규칙은 강제되지 않는 약속입니다.

실질적인 방어선은 둘뿐입니다.

1. `.geminiignore` 로 씬·프리팹을 **아예 못 읽게** 만드는 것 (사고의 대부분이 씬 편집에서 납니다)
2. `main` 은 PR 로만 들어가고 머지는 정서윤이 하는 것

즉 CLI 가 실수해도 `main` 은 안전합니다. 다만 **내 작업 폴더의 파일을 CLI 가 잘못 고치는 것**은 막을 수 없으니, 작업 전에 브랜치를 만들어 두세요. 되돌릴 수 있습니다.

---

## 10. 체크리스트

작업 시작 전:

- [ ] `.geminiignore` 가 저장소 루트에 있다
- [ ] `GEMINI.md` 가 저장소 루트에 있다
- [ ] `GEMINI_API_KEY` 환경변수가 없다 (구글 계정 로그인 사용)
- [ ] 새 브랜치를 만들었다

PR 올리기 전:

- [ ] `git diff --stat origin/main` 으로 확인했고 내 폴더 파일만 있다
- [ ] `.unity` / `.prefab` / `.meta` 가 변경 목록에 없다
- [ ] Unity 에디터에서 콘솔 에러 없이 실행된다
- [ ] 커밋 메시지가 `[Feat] 한글 요약` 형식이다
