# 통합 지시: EC2 서버 클론을 `Server/` 만 꺼내 놓게 바꾼다 (디스크 96% 후속)

> **⚠ 이 지시서의 3장 명령에는 결함이 있었다 (2026-09-17 사고). 3장의 두 단계 명령을 다시 쓰지 말 것.**
> `git sparse-checkout init --cone` 을 먼저 실행하면 콘이 "루트 파일만"이 되어 `Server/` 가 잠깐 콘 밖으로 나간다. git(2.34 이후)의 cone 모드는 콘 밖으로 나간 추적 디렉터리에 **ignore 된 파일만 남아 있으면 그 디렉터리를 통째로 지운다.** 그 결과 서버의 `Server/.env`, `Server/data/interrogation_state.json`, `Server/node_modules` 가 사라졌다(추적 파일은 다음 `set Server` 가 되살렸다). 1장 2번의 "셋 다 `Server/` 안이라 이 작업의 대상이 아니다"라는 브레인의 판단이 틀렸다.
> **올바른 절차**: ① 먼저 `.env` 와 `Server/data` 를 저장소 밖(`~/backup-<날짜>/`)에 복사한다 ② `git sparse-checkout set --cone Server` **한 줄**로 한다(`init` 을 따로 먼저 하지 않는다). 디스크 목표(여유 2.2G·68%)는 달성됐고 복구는 같은 통합 세션이 진행한다. 경과는 통합 보고서 참조.

- 대상 브랜치: `docs/ec2-sparse-checkout-report` (저장소에 남는 것은 보고서뿐이다)
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 근거: `Docs/Reviews/2026-09-17_Integration_EC2DiskCleanup.md` — apt 캐시 정리 뒤에도 여유 301MB·사용률 96%. 원인은 로그가 아니라 서버 클론의 `Assets/` 1.9G + `.git` 1.3G (볼륨 6.8G 의 절반)
- **브레인 판정: 후속 안 A 채택.** 서버는 Unity 에셋이 필요 없다. 작업 트리에서 `Server/` 밖을 빼면 약 1.9G 가 빈다. B(재클론)·C(EBS 증설)는 A 로 목표에 못 미칠 때만 다시 판단한다. D(snap·커널 헤더)는 하지 않는다
- Jira: **UNITY-219** (미완 상태에서 이어 간다)
- 성격: 서버 운영 작업. 코드 변경 없음, 작업 보드에 올리지 않는다. 에디터·메인 트리 불필요 — **메인 트리 `C:/Unity/Workspace/CrimeScene` 에서는 git 을 조작하지 않는다**
- 접속: `ssh crimescene-ec2`, 앱 `/home/ubuntu/CrimeScene`, pm2 `crime-server`

## 편집 허용 파일

- `Docs/Reviews/<작업한 날짜>_Integration_EC2SparseCheckout.md` (신규, 보고서 — docs PR. 브랜치·제목에 작업 id 를 넣지 않는다)

저장소의 다른 파일과 서버 코드는 바꾸지 않는다.

---

## 1. 원칙

1. **조사 → 보고 → 사용자 채팅 승인 → 실행.** 2장 결과를 보고하고 승인을 받은 뒤 3장을 한다
2. **절대 잃으면 안 되는 것**: `/home/ubuntu/CrimeScene/Server/.env`, `/home/ubuntu/CrimeScene/Server/data/interrogation_state.json`, `Server/node_modules`(실행 중). 셋 다 `Server/` 안이라 이 작업의 대상이 아니지만, **실행 전에 크기·수정 시각을 기록하고 실행 뒤에 같은지 확인한다.** 내용은 출력하지 않는다(`.env` 는 읽지 않는다)
3. `rm` 으로 작업 트리를 직접 지우지 않는다. git 이 빼게 한다. `rm -rf`·`git clean`·`git reset --hard` 금지
4. 서비스는 멈추지 않는다. `pm2 restart` 는 하지 않는다(코드가 바뀌지 않는다). MySQL·시스템 패키지·볼륨은 건드리지 않는다

## 2. 조사 (읽기 전용 — 승인 없이 해도 된다)

```
cd /home/ubuntu/CrimeScene
df -h /
git status --short | head -20            # 서버에서 고친 추적 파일이 있는지 (있으면 멈추고 보고)
git status --short --ignored | grep -v node_modules | head -20
git rev-parse --abbrev-ref HEAD && git log --oneline -1
git config --get core.sparseCheckout; git sparse-checkout list 2>/dev/null
ls -la                                   # Server/ 밖에 추적 안 된 파일·폴더가 있는지
git ls-files --others --exclude-standard | grep -v '^Server/' | head
stat -c '%n %s %y' Server/.env Server/data/interrogation_state.json
du -sh Assets .git Server Server/node_modules 2>/dev/null
pm2 describe crime-server | grep -E 'script path|exec cwd|status|restarts'
```

**멈추는 조건**: `Server/` 밖에 추적 안 된 파일이 있다(sparse 전환 때 남거나 헷갈린다 — 무엇인지 보고), 추적 파일에 서버 로컬 수정이 있다, pm2 의 script path·cwd 가 `Server/` 밖을 가리킨다.

## 3. 실행 (승인 뒤)

```
cd /home/ubuntu/CrimeScene
git sparse-checkout init --cone
git sparse-checkout set Server
git status                                # "You are in a sparse checkout" 와 깨끗함
ls                                        # Server 와 루트 파일들만 남는다 (cone 모드는 루트 파일을 유지한다)
```

- 루트의 파일(`CLAUDE.md`, `.gitignore` 등)은 cone 모드에서 남는다. 용량이 작아 그대로 둔다
- 실패하거나 예상과 다르면 **`git sparse-checkout disable`** 로 되돌리고 보고한다(되돌리면 `Assets/` 가 다시 풀리므로 여유 공간을 먼저 본다 — 공간이 모자라면 되돌리지 말고 상태를 그대로 보고한다)
- `.git` 1.3G 는 이번에 건드리지 않는다. `git gc` 는 하지 않는다(임시 공간이 모자랄 수 있다)

## 4. 확인

- `df -h /` 전후. **목표: 여유 2GB 이상 또는 사용률 85% 이하**
- 1장 2번의 세 항목이 크기·수정 시각 그대로인지(상태 파일은 서비스가 쓰므로 시각이 바뀌었으면 크기와 JSON 으로 열리는지만 본다 — `python3 -c "import json;json.load(open(...))"` 로 확인하고 내용은 출력하지 않는다)
- `pm2 list` — `crime-server` online, 재시작 횟수 작업 전과 같음
- `curl -s localhost:3000/api/interrogation/state/swan` 200 (상태를 바꾸는 요청은 보내지 않는다)
- **배포 절차가 그대로 도는지**: `git fetch` 만 해 보고(병합하지 않는다) 에러가 없는지. 다음 배포의 `git pull` 은 sparse 상태에서 `Server/` 만 갱신한다

## 5. 보고

- 보고서: 조사 결과, 승인 내용, 실행 명령과 출력, 전후 `df`, 서비스 확인, 되돌리는 방법
- `## 문서 영향` — `Docs/206_server.md` 6장 실행·배포(서버 클론은 sparse-checkout 으로 `Server/` 만 꺼내 놓는다, 되돌리는 명령, 새 서버를 만들 때의 클론 방법), 7장 알려진 문제 I(해소 여부와 수치)
- 목표에 못 미치면 B·C 중 무엇이 필요한지 수치와 함께 적는다
- docs PR 은 문서 전용이므로 생성 직후 머지해도 된다(머지 전에 다른 브랜치로 옮긴다. 자기 워크트리에 걸린 브랜치면 `--delete-branch` 를 쓰지 않는다)
- Jira 는 브레인이 한다. 결과를 브레인에 보낸다
