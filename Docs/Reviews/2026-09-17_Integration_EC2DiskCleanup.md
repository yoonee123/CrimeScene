# 통합 보고: EC2 디스크 정리 (UNITY-219)

- 작성: `[통합]` 세션(워크트리 `focused-hodgkin-ebdc0e`), 2026-09-17
- 입력: `Docs/Integration/Integration_2026-09-17_EC2DiskCleanup.md`
- 결과 요약: **여유 181MB → 301MB, 사용률 98% → 96%. 목표(여유 2GB 이상 또는 85% 이하) 미달 — 지시서 4장대로 남은 큰 항목을 보고하고 멈췄다.** 서비스는 작업 내내 online, 재시작 횟수 변화 없음
- Jira: **UNITY-219 미완 — 사유: 안전 후보를 전부 지워도 약 190MB 뿐이라 목표에 닿을 수 없다. 디스크를 채운 것은 로그가 아니라 서버 클론의 Unity 에셋(1.9G)과 `.git`(1.3G)이다. 다음 조치는 범위 판단이 필요해 브레인에 넘긴다(4장)**
- 서버 코드·설정·`.git`·`.env`·`Server/data`·MySQL 은 건드리지 않았다. 메인 트리에서 git 을 조작하지 않았다

---

## 1. 조사 결과 (읽기 전용, `ssh crimescene-ec2`)

정리 전 `df -h /`: `/dev/root 6.8G 중 6.6G 사용, 여유 181M, 98%`. `sudo -n du` 는 동작했다.

| 경로 | 크기 | 비고 |
|---|---|---|
| `/home/ubuntu/CrimeScene/Assets` | **1.9G** | 서버 실행에 쓰이지 않는 Unity 에셋 체크아웃 (`Jeong` 929M, `Assets/Assets` 587M, `Yeonju` 202M, `Sleepyeon` 92M, `Resources` 55M) |
| `/home/ubuntu/CrimeScene/.git` | **1.3G** | pack 5개 1.20GiB. 지시서상 변경 금지 |
| `/usr` | 2.4G | 시스템 (`/usr/lib` 1.4G). 범위 밖 |
| `/var/lib/snapd` | 430M | `cache` 277M, `seed` 124M, `snaps` 29M. 비활성 옛 리비전 3개: `core22_2437` 74M, `snapd_27710` 51M, `amazon-ssm-agent_13009` 29M — **조사만** |
| `/usr/src` | 341M | 커널 헤더 2세대(`7.0.0-1009`, `7.0.0-1012`). 실행 커널 `7.0.0-1009-aws`. 커널 관련이라 금지 |
| `/var/lib/apt` | 197M | 패키지 목록. 지시서 후보에 없음 |
| `/var/log` | 168M | 그중 `journal` 148M(`journalctl --disk-usage` 147.2M). 회전된 로그(`btmp.1` 1.9M, `syslog.1` 1.6M, `auth.log.1` 790K, `*.gz` 6개)는 합쳐 약 5M |
| `/var/cache/apt` | 121M | **정리함** |
| `Server/node_modules` | 53M | 실행 중. 금지 |
| `/var/cache/fwupd` | 24M | |
| `~/.npm` / `/root/.npm` | 16M / 17M | |
| `~/.pm2/logs` | **148K** | `crime-server-error.log` 80K, `crime-server-out.log` 55K. 디스크 부족의 원인이 아니다 |
| `~/.cache` | 4K | |

홈 디렉터리: 점 파일과 `CrimeScene/` 외에 `index.js`(18,859바이트, 2026-08-28) 하나. 옛 복사본 폴더·압축 파일은 없다.

## 2. 승인과 실행

채팅에서 항목별로 물었고 사용자가 승인한 것만 실행했다.

| # | 항목 | 예상 | 사용자 결정 | 실행 |
|---|---|---|---|---|
| 1 | `pm2 flush` | 0.1M | 통합이 건너뛰기를 권함(효과 없음, 9/14 에러 로그 보존) | 안 함 |
| 2 | `npm cache clean --force` | 16M | 미승인 | 안 함 |
| 3 | `sudo apt-get clean` (sudo) | 121M | **승인** | **실행** — exit 0, `/var/cache/apt` 121M → 12K |
| 4 | `sudo journalctl --vacuum-size=100M` (sudo) | 47M | 미승인 | 안 함 |
| 5 | `/var/log` 회전된 로그 (sudo) | 5M | 미승인 | 안 함 |
| 6 | `/home/ubuntu/index.js` | 0 | **"실효가 없는 파일이면 지워라"** (조건부 승인) | **실행** — 아래 확인 뒤 `rm /home/ubuntu/index.js`, exit 0 |
| 7 | snap 옛 리비전 | — | 조사만(지시서) | 안 함 |

**`index.js` 가 실효 없는 파일이라고 판단한 근거** (내용은 출력하지 않았다):
- pm2 의 `crime-server` 는 `script path /home/ubuntu/CrimeScene/Server/server.js`, `exec cwd /home/ubuntu/CrimeScene/Server` — 홈의 파일을 쓰지 않는다
- `~/.pm2/dump.pm2` 와 crontab 에 `/home/ubuntu/index.js` 참조 0건
- 옆에 `node_modules` 가 없어 단독 실행이 불가능하다
- 399줄로, 현재 `Server/index.js`(516줄)의 옛 판으로 보인다. 현행 코드는 저장소에 있다

## 3. 확인

| 항목 | 작업 전 | 작업 후 |
|---|---|---|
| `df -h /` | 6.6G 사용 / 여유 **181M** / **98%** | 6.4G 사용 / 여유 **301M** / **96%** |
| `pm2 list` `crime-server` | online, ↺ 4, pid 302393 | online, ↺ **4**, pid **302393** (동일) |
| `curl -s localhost:3000/api/interrogation/state/swan` | 200 | **200** |

상태를 바꾸는 요청은 보내지 않았다. `pm2 restart` 도 하지 않았다.

## 4. 남은 위험과 제안 (판단은 브레인·사용자)

**여유 301MB 는 여전히 위험하다.** `npm ci` 한 번(node_modules 53M + 캐시)이나 `git pull` 의 큰 에셋 변경이면 다시 가득 찬다. 디스크가 차면 `interrogation_state.json` 쓰기가 실패할 수 있다.

미승인으로 남은 안전 후보(#2·#4·#5)를 모두 해도 약 70MB 다. 목표에 닿으려면 아래 중 하나가 필요하다 — 모두 이번 지시서 범위 밖이다.

| 안 | 확보량 | 필요한 것 |
|---|---|---|
| A. 서버 클론에서 `Assets/` 제외 (sparse-checkout 으로 `Server/` 만 체크아웃) | **약 1.9G** | `.git` 설정 변경 — 이번 지시서의 금지 항목. 배포 절차(`Docs/206_server.md` 6장)도 바뀐다 |
| B. 서버 클론을 얕은·부분 클론으로 다시 만들기 (`--depth 1 --filter=blob:none --sparse`) | 최대 약 3G | 재클론, `.env`·`Server/data` 보존 절차, 서비스 잠시 중단 |
| C. EBS 볼륨 증설 (6.8G → 16G 등) | 증설분 | 사용자가 AWS 콘솔에서 판단. 볼륨·파티션 변경은 지시서 금지 항목 |
| D. snap 캐시·옛 리비전, 헌 커널 헤더(`1012` 는 실행 커널이 아님) | 약 150~450M | 시스템 패키지 작업 — 금지 항목 |

**로그 회전 제안.** pm2 로그는 현재 148K 다. 디스크 문제의 원인이 아니므로 `pm2 install pm2-logrotate` 의 **시급성은 낮다.** 넣는다면 `max_size 10M`, `retain 5`, `compress true` 정도면 충분하다. journal 은 `/etc/systemd/journald.conf` 의 `SystemMaxUse=100M` 으로 상한을 둘 수 있으나 서비스 설정 변경이라 이번 범위 밖이다.

## 문서 영향

- `Docs/206_server.md` 7장 알려진 문제 I — **해소되지 않음.** 수치를 "여유 301MB, 96% (2026-09-17 apt 캐시 정리 후)"로 고치고, 원인이 로그가 아니라 서버 클론의 `Assets/`(1.9G)·`.git`(1.3G)임을 적는다
- `Docs/206_server.md` 6장 실행·배포 — 이번에는 바뀐 것 없음. 4장의 A·B 안을 채택하면 배포 절차가 바뀐다
- 홈의 `/home/ubuntu/index.js` 를 언급하는 문서가 있으면 삭제됐음을 반영한다(통합 세션은 확인하지 않았다)

## 정리 결과

- 이 라운드에서 만든 워크트리·코드 브랜치 없음. 보고서 브랜치 `docs/ec2-disk-cleanup-report` 는 통합 세션 자신의 워크트리에 걸려 있어 머지 후 원격만 지우고, 로컬 브랜치는 다음 라운드 정리 목록으로 넘긴다
