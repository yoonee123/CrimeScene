# 통합 지시: 잘린 효과음·누설 삐·채팅 효과음 연결 (UNITY-267·268)

- 대상 브랜치:
  - **`feat/sfx-trim`** PR **#558**(검증 head `af867c0f57c40eecee8b5c72a1d2167251ec616d`) — 새 WAV 다섯 `Assets/Jeong/Audio/Sfx/`(Door·Camera·Paper·Key·LeakBeep_Twice) + `.meta` + 폴더 `.meta` 둘 + S2 보고서
  - **`feat/chat-sfx`** PR **#559**(검증 head `a86b92983f493f8774a0e66dabad76c20730e7a1`) — `ChatManager.cs`(`sendClip`·`replyClip`)·WAV 둘(ChatSend·ChatReply)·`.meta`·S2 보고서
  - → 머지 뒤 배치는 **`feat/sfx-chat-scene`**(이 세션이 `origin/main` 에서 만든다)
- 작성: `[브레인] 발표 마감 (10-16 인계)`, 2026-10-20
- 성격: 작은 통합 — 코드 PR 둘 머지 + 비워 둔 칸 연결(에디터) + 2층·3층. 메인 트리에서, UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인(세션에 Unity 도구가 안 붙었으면 `http://127.0.0.1:8080/mcp` 에 JSON-RPC 직접 — 메모리 `unity-mcp-curl-fallback`). Unity 에디터는 사용자가 켜 둔다
- Jira 는 갱신하지 않는다(사용자 요청 때만)

## 0. 묶음 표

| 작업 id | PR | 브랜치 | 검증 head | 상태 | S3 보고 | 합류 |
|---|---|---|---|---|---|---|
| UNITY-267 효과음 자르기(+누설 삐 두 번) | #558 | `feat/sfx-trim` | `af867c0` | VERIFIED | `Reviews/2026-10-20_S3_SfxTrim_ChatSfx.md`(#563) | 이 통합 |
| UNITY-268 심문 채팅 효과음 | #559 | `feat/chat-sfx` | `a86b929` | VERIFIED | 같은 보고서 | 이 통합 |

## 1. 브레인 판단

- **끼익이 쓰이던 칸(방 문 닫힘 5·가구 열기 중 문·서랍·액자)은 `Sfx_Door_Short` 로 채운다** — 사용자가 끼익을 "아예 쓰지마" 로 뺐다. 3층에서 어색하면 그 칸만 비운다(값이라 이 자리에서). 명세 `Specs/Sfx_Trim.md` 2장 표의 1번(끼익)과 앞 지시서 11장의 `Sfx_Creak_Short` 는 이것으로 대체한다(S3 관찰 O1)
- 두 PR 은 같은 폴더 `.meta` 둘을 함께 추가한다 — 순서 무관·충돌 0(S3 확인). #558 → #559 순으로 머지
- S2·S3 세션은 이미 보관됐다. 재작업이 필요하면 브레인이 새 칩으로

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — 에디터로만. `ChatManager.sendClip`·`replyClip`, `Inter_UI.leakClip`, 오프닝 사무실 출구 `ZoneDoor.useClip`(씬 덮어쓰기)
- `Assets/Jeong/Prefabs/Field.prefab` — 에디터로만. 2장 표의 칸(팀원 방 가구·증거는 중첩 인스턴스 덮어쓰기)
- `Docs/Reviews/2026-10-20_Integration_SfxChat.md` + 정본 문서 반영(5장 `## 문서 영향` 의 파일 — `205_audio_sequence.md`·`202_interrogation.md`·`Specs/Sound_Hookup.md`). **`Planning/남은작업_2026-10-27.md` 는 고치지 않는다**(브레인 몫)

`.cs`·음원 파일·팀원 프리팹 원본·`Server/` 는 바꾸지 않는다.

## 2. 연결 — 비워 둔 칸(사운드 통합 보고 `Reviews/2026-10-16_Integration_SoundLeakReset.md` 2-3·2-5 표)

| 곳 | 칸 | 새 값(`Assets/Jeong/Audio/Sfx/`) |
|---|---|---|
| `RoomDoor` 다섯 (`Field.prefab`) | `openClip` / `closeClip` | `Sfx_Door_Short` / `Sfx_Door_Short` |
| `ZoneDoor` 현장 출구 (`Field.prefab`)·오프닝 사무실 출구 (`Main_Scene` 덮어쓰기) | `useClip` | `Sfx_Door_Short` |
| `EvidencePickup` 25 | `pickupClip` | `Sfx_Camera_Short` |
| `FieldInteractable` 문·서랍·액자(비운 37 중) | `openClip` / `closeClip`(닫을 수 있는 것) | `Sfx_Door_Short` / `Sfx_Door_Short` |
| `FieldInteractable` 금고 | `openClip` / `closeClip` | `Sfx_Key_Short` / `Sfx_Door_Short` |
| `FieldInteractable` 들여다보기·뒤지기(침대 밑·서류 더미 등 `None`) | `openClip` | `Sfx_Paper_Short` |
| `Inter_UI` (`Main_Scene`) | `leakClip` | `Sfx_LeakBeep_Twice`(`LeakAudio` 볼륨 0.5 그대로) |
| `ChatManager` (`Main_Scene`) | `sendClip` / `replyClip` | `Sfx_ChatSend_Short` / `Sfx_ChatReply_Short` |

- 이미 값이 있는 칸(캐리어 둘·상자·대기실 치우기 셋 — 의자 끄는 소리)은 그대로
- 다 넣은 뒤 **빈 칸 확인 표**(사운드 통합 보고서의 표와 같은 꼴 — 방별 `pickupClip`·`openClip`·`closeClip` 있음 수)를 보고서에

## 3. 순서

1. `[통합]` 선언 → 착수 조건(267·268 VERIFIED, 원격 head 가 위 해시, 메인 트리 `main`·깨끗(MCP 줄 제외)) → `python ~/.claude/hooks/task_guard.py set UNITY-267 INTEGRATION_READY --role integration`(268 도 한 줄)
2. `git pull --ff-only origin main` → 범위 확인(`git diff --stat origin/main...origin/feat/sfx-trim`·`…/feat/chat-sfx`) → 채팅에 보고 → **사용자 채팅 승인**(PR 마다) → `gh pr merge 558 --merge --admin`·`gh pr merge 559 --merge --admin`(브랜치를 잡은 워크트리가 있으면 `--delete-branch` 없이, 원격 브랜치는 뒤에 따로) → pull
3. `git switch -c feat/sfx-chat-scene` → 에디터 컴파일 에러 0 → 2장 연결 → 4장 확인
4. 커밋 `[Design] 잘린 효과음·누설 삐·채팅 효과음 연결`(잡음은 걸러 `git apply --cached`), PR `--base main`(제목·브랜치에 작업 id 없음) — `Assets/Main` 이라 **사용자 직접 머지**
5. 머지 뒤 `git switch main` → pull → `task_guard.py set UNITY-267 INTEGRATED --role integration`(268 도) → 보고서 docs PR(정본 문서 반영 포함, 바로 머지) → 6장 정리

## 4. 확인

**2층(통합 혼자)** — 메서드·검증 메뉴로 가도 된다. 실서버 획득은 끝나면 `/api/inventory/reset`, `/use` 금지
| # | 확인 | 기대 |
|---|---|---|
| 1 | 방 문 열림·닫힘, 출구 문 | 짧은 문 소리 한 번 |
| 2 | 증거 줍기 | 찰칵 한 번 |
| 3 | 서랍·문 열기·닫기, 금고, 침대 밑 | 문 소리 / 열쇠 / 종이 한 번 |
| 4 | 누설 — `Inter_UI.PlayLeakCue()` | 판 배경 빨강 두 번 + 삐 두 번이 맞물림, 1.2초 뒤 조용 |
| 5 | 질문 보내기 → 답 | 보낼 때 타닥 · 답이 뜰 때 타자기 한 번씩. 대화 복원(용의자 바꿨다 돌아오기)엔 소리 없음 |
| 6 | 콘솔 | 에러 0 |

**3층(사용자 — "이것만 들어 주세요", 3개)**: ① 문 소리가 문·서랍·액자 모두에 어울리는지(끼익 대신) ② 누설 번쩍 + 삐 두 번 ③ 채팅 보낼 때·답할 때 소리. 크기·칸은 그 자리에서 고쳐 보고서 "사용자 확정값" 표에.

## 5. 보고서

`Docs/Reviews/2026-10-20_Integration_SfxChat.md` — 머지한 PR·해시, 2장 칸 표와 빈 칸 확인 표, 2층 표, 3층 답·확정값. `## 문서 영향` 대로 정본 문서(`205_audio_sequence.md` 효과음 — 잘린 판 `Assets/Jeong/Audio/Sfx/`·끼익 안 씀, `202_interrogation.md` `ChatManager` 행 소리 칸, `Specs/Sound_Hookup.md` 4장 표 음원 이름)까지 같은 PR 에서 고친다.

## 6. 정리 (지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다 — 실패하면 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 목록을 붙여 사용자에게 수동 삭제 요청)

| 대상 | 조건 |
|---|---|
| 워크트리 `s2-sfx-trim`·`s3-sfx-chat`·`s2-furniture-close`·`s3-furniture-close`·`s2-login-input`·`s3-unity-266`·`brain-presentation-1015`(모두 세션 보관됨) | 그때 그 폴더를 cwd 로 쓰는 열린 세션이 없을 때 |
| 원격 `feat/sfx-trim`·`feat/chat-sfx`·`feat/sfx-chat-scene`, 로컬 브랜치 중 머지된 것(`worktree-s3-sfx-chat` 등) | 머지 뒤 |

**지우지 않는 것**: 이 세션의 cwd, 지금 브레인 워크트리 `brain-presentation-1016`, 열린 다른 세션의 cwd.

**차단**: 우회하지 말고 멈춰서 정확한 문구를 보고한다.
