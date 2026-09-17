# 통합 지시: EC2 디스크 정리 (사용률 98%)

- 대상 브랜치: `docs/ec2-disk-cleanup-report` (저장소에 남는 것은 보고서뿐이다. 서버 코드·설정은 바꾸지 않는다)
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 근거: `Docs/Reviews/2026-09-17_Integration_EvidencePerSession.md` — 배포 때 EC2 디스크 사용률 98%, 여유 181MB. `Docs/206_server.md` 7장 알려진 문제 I
- Jira: **UNITY-219**
- 성격: **서버 운영 작업.** 코드 변경이 없어 S2·S3 단계가 없고 작업 보드에 올리지 않는다(브레인 판단). 에디터·메인 트리가 필요 없다 — 자기 워크트리에서 한다. **메인 트리 `C:/Unity/Workspace/CrimeScene` 에서는 git 을 조작하지 않는다**(다른 통합 세션이 쓸 수 있다)
- 접속: `ssh crimescene-ec2` (저장소 `.claude/settings.json` 의 allow 에 있다. 앱 위치 `/home/ubuntu/CrimeScene`, pm2 앱 `crime-server`, 확인은 서버 안에서 `curl localhost:3000`). `.pem`·`.env` 는 읽지 않는다

## 편집 허용 파일

- `Docs/Reviews/<작업한 날짜>_Integration_EC2DiskCleanup.md` (신규, 보고서 — docs PR. 브랜치·제목에 작업 id 를 넣지 않는다)

저장소의 다른 파일은 바꾸지 않는다.

---

## 1. 원칙

1. **조사 → 보고 → 승인 → 삭제.** 2장 조사 결과와 "무엇을 지우면 얼마가 비는지"를 사용자에게 채팅으로 보고하고, 사용자가 채팅에서 승인한 항목만 지운다. 승인은 이 작업 한 번에만 유효하다
2. **절대 건드리지 않는 것**
   - MySQL 데이터(`/var/lib/mysql` 등)와 DB 자체 — 조회도 하지 않는다
   - `/home/ubuntu/CrimeScene/Server/.env`, `Server/data/interrogation_state.json`(심문 상태·지목 기록)
   - 실행 중인 `node_modules`(`/home/ubuntu/CrimeScene/Server/node_modules`), `.git`
   - 시스템 패키지 제거(`apt remove`·`autoremove`), 커널 삭제, 스왑·파티션·볼륨 크기 변경, 재부팅, 서비스 설정 변경
3. `rm -rf` 를 쓰지 않는다. 지울 때는 **대상을 하나씩 전체 경로로** 적고, 와일드카드는 파일 이름 패턴이 뚜렷한 로그(`*.log.1`, `*.gz`)에만 쓴다. `sudo` 가 필요한 삭제는 승인 목록에 "sudo 필요"라고 따로 표시해 승인을 받는다
4. 서비스는 멈추지 않는다. `pm2 restart` 도 필요할 때만, 승인을 받고 한다

## 2. 조사 (읽기 전용 — 승인 없이 해도 된다)

```
df -h /                                   # 전체 사용률
sudo du -xh / --max-depth=2 2>/dev/null | sort -rh | head -30
du -sh ~/.pm2/logs ~/.npm ~/.cache /home/ubuntu/CrimeScene /home/ubuntu/CrimeScene/.git 2>/dev/null
ls -lhS ~/.pm2/logs | head
journalctl --disk-usage
du -sh /var/cache/apt /var/log /var/lib/snapd 2>/dev/null
ls -la /home/ubuntu                       # 옛 복사본·압축 파일·다른 프로젝트 폴더가 있는지
pm2 list
```

`sudo du` 가 권한에서 막히면 `sudo` 없이 되는 범위만 조사하고 그렇게 보고한다. 조사 중 **비밀 값이 든 파일의 내용은 출력하지 않는다**(크기와 경로만 본다).

## 3. 정리 후보 (안전한 순서. 실제 목록은 조사 결과로 정한다)

| # | 대상 | 방법 | 위험 |
|---|---|---|---|
| 1 | pm2 로그 | `pm2 flush` (로그 파일을 비운다. 앱은 계속 돈다) | 과거 로그가 사라진다. 필요하면 먼저 `tail -200` 을 보고서에 남긴다 |
| 2 | npm 캐시 | `npm cache clean --force` | 없음(다음 `npm ci` 가 조금 느려진다) |
| 3 | apt 캐시 | `sudo apt-get clean` | 없음 |
| 4 | journal | `sudo journalctl --vacuum-size=100M` | 오래된 시스템 로그가 사라진다 |
| 5 | 회전된 로그 | `/var/log/*.gz`, `/var/log/*.1` 을 경로로 확인한 뒤 삭제 | 낮음 |
| 6 | 홈의 옛 복사본·압축 파일·쓰지 않는 폴더 | **사용자에게 하나씩 물어본다.** 무엇인지 모르는 것은 지우지 않는다 | 사용자 판단 |
| 7 | snap 옛 리비전 | 조사만 하고 보고한다. 이번에 지우지 않는다 | — |

재발 방지(로그 회전)는 **제안만** 한다: `pm2 install pm2-logrotate` 는 서버에 모듈을 설치하는 일이라 이번 범위 밖이다. 필요성과 설정값을 보고서에 적는다.

## 4. 확인

- `df -h /` — 정리 전후 수치. **목표: 여유 2GB 이상 또는 사용률 85% 이하.** 못 미치면 남은 큰 항목을 보고하고 멈춘다(볼륨 증설은 사용자가 AWS 콘솔에서 판단한다)
- `pm2 list` 에서 `crime-server` 가 `online`, 재시작 횟수가 작업 전과 같은지
- `curl -s localhost:3000/api/interrogation/state/swan` 이 200 으로 답하는지(상태를 바꾸는 요청은 보내지 않는다)

## 5. 보고

- 보고서: 조사 결과(큰 항목 표), 사용자가 승인한 항목, 실행한 명령과 결과, 정리 전후 `df`, 서비스 확인, 남은 위험과 로그 회전 제안
- `## 문서 영향` — `Docs/206_server.md` 7장 알려진 문제 I(해소 여부와 수치), 6장 실행·배포(로그 회전을 넣게 되면)
- docs PR 은 문서 전용이므로 생성 직후 머지해도 된다(머지 전에 다른 브랜치로 옮긴다. 자기 워크트리에 걸린 브랜치면 `--delete-branch` 를 쓰지 않는다)
- Jira 는 브레인이 한다. 보고서에 "UNITY-219 완료 전이 필요" 또는 "미완 — 사유"를 적고 결과를 브레인에 보낸다
