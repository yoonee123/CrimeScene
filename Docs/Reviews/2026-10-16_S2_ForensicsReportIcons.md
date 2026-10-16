# S2 구현 보고: 감정서 2종 아이템 아이콘 — 시신 부검 소견서·스마트폰 포렌식 보고서 (UNITY-264)

- 작성: `[S2]` 세션, 2026-10-16
- 입력: `Docs/Specs/Forensics_Report_Icons.md` — origin/main `d19fdd1`(PR #535, 이 브랜치의 분기점)
- 브랜치: `feat/forensics-report-icons` (커밋 하나)
- 바꾼 파일
  - `Assets/Resources/ItemIcons/autopsy_report.png`·`phone_forensics.png` (신규, 1254×1254 RGB)
  - Unity 가 배치모드 임포트로 만든 `autopsy_report.png.meta`·`phone_forensics.png.meta` (손으로 쓰지 않음 — 임포트 설정은 기본값 그대로, Sprite 로 바꾸는 것은 통합 몫, 명세 4장)
  - 이 보고서
- 기존 아이콘·스크립트(`ItemSlot`·`ItemInventoryManager`)·씬·프리팹·`Server/`·DB: 바꾸지 않음. 운영 서버에는 읽기 요청(`GET /api/inventory`) 하나만 보냈다

## 1. 게임 속 이름 (⚠1 해소)

운영 서버 `GET http://15.165.65.99:3000/api/inventory` (2026-10-16, 25행) 의 `item_name`:

| item_id | item_name (DB) | desc_after (참고) | room_id |
|---|---|---|---|
| `autopsy_report` | **시신 부검 소견서** | 국과수에서 전달된 피해자의 1차 시신 부검 소견서입니다. | `room_forensics` |
| `phone_forensics` | **스마트폰 포렌식 보고서** | 피해자 및 관련자 휴대폰의 디지털 포렌식 복구 보고서입니다. | `room_forensics` |

두 그림의 문서 제목은 이 이름과 글자 그대로다(띄어쓰기 포함). 포렌식 보고서는 한 줄에 들어가지 않아 `스마트폰 포렌식` / `보고서` 두 줄로 나눴다.

## 2. 사용자 확정 (2026-10-16)

원본 두 장과 기존 아이콘(대출 계약서·입금증·지급 합의서) 옆 256·128 px 비교판을 채팅에 보였고, 사용자가 **"이대로 확정. 항목명·기관명·도장 문구 모두 지금대로 둬."** 로 확정했다. 고친 점 없음.

| 확정 항목 | 내용 |
|---|---|
| ⚠2 문서 안 글자 | **그럴듯한 항목명까지 넣는다** — 값은 전부 `○○`, 긴 글(소견)은 흐릿한 줄 |
| 머리글 기관명 | `국립과학수사연구원` (DB 설명 "국과수에서 전달된" 에 맞춤) |
| 도장 문구 | 부검 소견서 `1차 소견`(DB 설명 "1차 시신 부검 소견서"), 포렌식 보고서 `대외비`, 서명 칸 `○○○인` 사각 도장 |

## 3. 그림 내용

공통: `loan_contract.png` 의 나무 액자 + 어두운 바탕 + 낡은 종이 두 장(앞장 정면에 가깝게, 뒷장은 비스듬히 오른쪽 위로 비침) + 은색 클립 + 빨간 도장. 머리줄 `국립과학수사연구원`·`제 ○○○○-○○○○ 호`, 이중 선. 날짜 `○○○○. ○○. ○○.`, 서명 줄. 강조색으로 두 장을 구분한다 — 부검 소견서 적갈색, 포렌식 보고서 남색.

| | 시신 부검 소견서 (`autopsy_report`) | 스마트폰 포렌식 보고서 (`phone_forensics`) |
|---|---|---|
| 제목 | `시신 부검 소견서` 한 줄 (Pretendard Black, 약 88 px) | `스마트폰 포렌식` / `보고서` 두 줄 (약 88 px) |
| 표 | 사건번호·성명·성별/연령·부검 일시·부검의 (값 `○○`) | 증거번호·분석 대상(`휴대폰 ○대`)·분석 일시·분석관 (값 `○○`) |
| 아래 칸 | 인체도(빈 외곽선 전면·후면) + 소견(흐릿한 줄 6) + `위와 같이 소견합니다.` | 복구 결과 요약 — 휴대폰 그림 + 메시지·통화 기록·사진·영상·앱 사용 기록 `○○건` |
| 도장 | `1차 소견` (표 오른쪽 위) | `대외비` (표 오른쪽 위) |
| 뒷장 | 표 줄만 있는 기록지 (글자 없음) | 추출 데이터 출력물 — 흐릿한 줄 + 노란 형광펜 세 줄 (글자 없음) |

**사건 내용은 넣지 않았다**(명세 2장) — 사인·상처 표시·문자 내용·검색어·건수 없음. 인체도는 표시 없는 빈 외곽선이다.

**작게 줄였을 때**: 256 px 에서 두 제목 또렷, 128 px 에서도 제목은 대체로 읽힌다(기존 문서 아이콘들보다 제목이 크다). 나머지 글자는 128 px 에서 무늬로만 보인다.

## 4. 만든 방법 (명세 3장 1)

- Python 3 + Pillow 12.3 + numpy. 스크립트는 **저장소 밖**(세션 스크래치 `gen_icons.py`) — 다시 고칠 때를 위해 사본을 브레인 그룹 공유 노트 폴더(`side-session-notes/local_014c5c79-…/UNITY-264_gen_icons.py`)에 두었다. 실행: `python gen_icons.py <저장소 루트> <출력 폴더>` — 원본 두 장 + 256·128 미리보기 + 비교판을 만든다. 난수 씨앗 고정(264·2640)이라 같은 결과가 나온다
- **액자**: `Assets/Resources/ItemIcons/loan_contract.png` 를 읽어 안쪽 사각형(실측 x 90~1154, y 88~1157) 밖 픽셀만 덮어 쓴다(경계 1.2 px 흐림). 액자 안쪽 턱(그림자 진 벽)도 원본 그대로다
- **바탕**: `loan_contract` 바탕 실측색(약 RGB 56·41·28) 근처의 어두운 갈색에 얼룩·고운 결 노이즈, 비네팅, 액자 안쪽 그림자(위·왼쪽을 조금 더 길게)
- **종이**: 바랜 베이지(약 RGB 214·203·182)에 큰 얼룩·고운 결·가장자리 누렇게·물 얼룩 고리·왼쪽 위 빛. 가장자리 알파를 살짝 울퉁불퉁하게. 회전 뒤 넓은 그림자 + 접촉 그림자
- **글자·선**: 2배 크기 흰 판에 그려 줄인 뒤 종이에 곱한다(인쇄 느낌). 글꼴은 저장소의 `Assets/Jeong/Font/Pretendard-Black.otf`(제목·항목명·도장)·`Pretendard-Medium.otf`(나머지)
- **도장**: 마스크에 잉크 빠짐 노이즈를 곱하고 기울여 빨간색으로 곱한다. 클립은 선으로 그린 은색 경로 + 그림자
- 외부 이미지·외부 서비스 그림은 쓰지 않았다(저작권, 명세 2장). 액자만 저장소의 기존 아이콘에서 가져왔다

## 5. 검증 (명세 6장)

| 항목 | 결과 |
|---|---|
| 두 PNG 규격 | `autopsy_report.png` 1254×1254 RGB, `phone_forensics.png` 1254×1254 RGB (Pillow 로 확인). 파일 이름 = `item_id` |
| 배치모드 임포트 | `Unity.exe -batchmode -quit -nographics`(2022.3.62f3, 워크트리 첫 임포트 — Library 새로 만듦) → **종료 코드 0**, `Exiting batchmode successfully`, `error CS` 0건, Tundra build success. 두 PNG 모두 `Start importing …` 줄이 있고 `.meta` 두 개가 생겼다(guid `166f84c9…`·`562c6086…`, `textureType: 0`·`spriteMode: 0` — 기본값). 로그의 에러 줄은 `[Licensing::Module] Error: Access token is unavailable` 하나뿐(임포트와 무관) |
| 임포트 잡음 | Unity 가 `.vscode/settings.json`(한 줄)·`ProjectSettings/ShaderGraphSettings.asset`(줄바꿈만)을 건드렸다 → `git restore` 로 되돌렸고 커밋에 넣지 않았다 |
| `git diff --stat origin/main` | 두 PNG·두 `.meta`·이 보고서 — 5개 파일 (아래 커밋 뒤 브레인 보고에 수치) |

## 6. 통합 메모 (명세 4장 — 통합 몫, 바꾸지 않음)

- 이 PR 은 `Assets/Resources/` 를 바꾸므로 **사용자 직접 머지** 대상이다
- 두 `.meta` 는 배치모드 기본 임포트로 생겼다 — Texture Type 이 Sprite 가 아닐 수 있다. 통합이 에디터에서 `loan_contract.png.meta` 와 같게(`textureType: 8`·`spriteMode: 1`) 바꾼다. `Resources.Load<Sprite>` 는 Sprite 가 아니면 null 이라 경고가 그대로 남는다
- 2층: `Main_Scene` 로드 때 `[autopsy_report]`·`[phone_forensics]` 경고가 없는지, 감정서를 주운 뒤 아이템 칸 아이콘(끝나면 `/api/inventory/reset`)
- 3층: 아이템 칸에서 다른 아이콘과 어울리는지 — 원본은 사용자가 이미 확정했다(2장)

## 7. 열린 것

- 없음 (⚠1·⚠2 모두 2장에서 확정)

## 문서 영향

- `Docs/Planning/남은작업_2026-10-27.md` B 표 김서연 행 "감정서 아이콘 2개" — 통합 뒤 해소(UNITY-264 그림 PR 번호와 함께)
- 같은 문서 C "볼 것" 의 F3 (`ItemSlot` 감정서 아이콘 경고) — 통합 2층에서 경고가 사라지면 해소
- `Docs/203_suspect_items.md` — 아이콘 목록이 없다(20줄은 로드 경로만). 바꿀 것 없음
