# S3 검증 보고: 감정서 2종 아이템 아이콘 — 시신 부검 소견서·스마트폰 포렌식 보고서 (UNITY-264)

- 작성: `[S3]` 세션, 2026-10-16
- 대상: PR #537 `feat/forensics-report-icons`. **검증 head `ebc342b49550ac0d417043a1bd53416561918bf3`**(검증 시작 때와 보고서 쓰기 직전 두 번 `gh pr view 537 --json headRefOid` 로 확인, 둘 다 같음). 커밋 하나, 분기점 `d19fdd1`(#535)
- 입력: 명세 `Docs/Specs/Forensics_Report_Icons.md`(origin/main #535), S2 보고서 `Docs/Reviews/2026-10-16_S2_ForensicsReportIcons.md`(PR 브랜치). 참고 `Assets/Jiho/Scripts/ItemInventoryManager.cs`·`ItemSlot.cs`(읽기만), 지시서 `Integration_2026-10-16_SoundLeakReset.md` 8장, 운영 서버 `GET /api/inventory`(읽기 하나)
- 방법: ① git 으로 범위·충돌·guid·줄바꿈 ② PR 의 PNG 두 장을 저장소 밖 스크래치로 꺼내 Pillow 로 규격·PNG 청크·액자 영역 대조 ③ **S2 생성 스크립트(공유 노트 폴더 사본)를 스크래치에서 다시 돌려 PR 그림과 바이트 대조** ④ 그림을 직접 열어 보고 128·64 px 로 줄여 봄, 그린 글자 85자를 글꼴 글리프와 대조 ⑤ 로드 경로는 코드로. 워크트리 `Assets/` 에는 아무것도 두지 않았다
- 판정 대상이 아닌 것: 모양 취향 — 사용자가 시안을 보고 "이대로 확정"(S2 보고서 2장)

## 판정: **통과**

PR 은 PNG 두 장·`.meta` 두 개·S2 보고서뿐이고 최신 main 과 충돌하지 않는다. 두 그림은 1254×1254 RGB, 이름은 `item_id` 그대로다. `.meta` guid 는 저장소의 다른 파일과 겹치지 않는다. 문서 제목은 운영 DB 이름과 글자 그대로이고(`시신 부검 소견서`, `스마트폰 포렌식` / `보고서` 두 줄), 사건 내용은 들어 있지 않다. 글자 깨짐(□)도 없고 128 px 에서 제목이 읽힌다. `Resources.Load<Sprite>("ItemIcons/<item_id>")` 경로와 이름이 맞으므로 통합이 Sprite 로 바꾸면 `ItemSlot.cs:67` 경고가 사라진다. **PR 의 두 PNG 는 S2 스크립트를 다시 돌린 결과와 sha256 이 같다.** 입력은 저장소의 `loan_contract.png`(액자)·Pretendard 글꼴·고정 난수뿐이므로 S2 의 저작권 설명이 그림과 맞다.

결함은 없다. 통합 주의는 4장(Sprite 전환은 지시서대로 필수, 압축은 `loan_contract` 와 같게 None 권장)에 적었다.

## 1. 확인 표

| # | 볼 것 | 결과 | 근거 |
|---|---|---|---|
| ① | 범위 | **통과** | `git diff --stat origin/main...origin/feat/forensics-report-icons` = `autopsy_report.png`(2,224,112 B)·`autopsy_report.png.meta`(+127)·`phone_forensics.png`(2,218,620 B)·`phone_forensics.png.meta`(+127)·S2 보고서(+83) — **5 파일, 모두 추가(A)**. 기존 아이콘·스크립트·씬·프리팹·`Server/`·팀원 폴더 0 |
| ① | main 과 충돌 | **통과** | `git merge-tree --write-tree` — main `c0f6598`(#536) 과 트리 `216ba56…`, 보고서 쓰기 직전 main `585ef0c`(#538) 과 트리 `01c422f…`, **둘 다 충돌 0**. 분기점 뒤 main 변경 중 `Resources/ItemIcons`·S2 보고서 경로를 건드린 것 없음 |
| ② | 파일 이름 | **통과** | `Assets/Resources/ItemIcons/autopsy_report.png`·`phone_forensics.png` — 운영 DB `item_id`(아래 ③)와 대소문자·밑줄까지 같음 |
| ② | 규격 | **통과** | Pillow: 둘 다 `(1254, 1254) RGB`. PNG 청크는 `IHDR`·`IDAT`×34·`IEND` 뿐(텍스트·ICC·EXIF 없음) |
| ② | `.meta` guid | **통과** | `166f84c977101144abd5137b392df2fa`(autopsy)·`562c6086c4e681b4780ce4fcbd3214d5`(phone). `git grep` 으로 origin/main 전체에서 0건, PR 브랜치에서는 각자 `.meta` 1건씩. 줄바꿈 LF 127줄·CR 0(기존 `.meta` 와 같은 `i/lf`) |
| ② | `textureType` | 기본값(결함 아님) | 둘 다 `textureType: 0`·`spriteMode: 0`·`nPOTScale: 1`·`enableMipMap: 1`·`textureCompression: 1`. 배치모드 기본 임포트 그대로 — Sprite 전환은 통합 몫(지시서 8장, 4장 참고) |
| ③ | 제목 = DB 이름 | **통과** | `GET http://15.165.65.99:3000/api/inventory` → 200, 25행. `autopsy_report` 의 `item_name` 코드포인트 `시신 부검 소견서`(U+C2DC U+C2E0 ␠ U+BD80 U+AC80 ␠ U+C18C U+ACAC U+C11C), `phone_forensics` 는 `스마트폰 포렌식 보고서`. S2 스크립트의 제목 문자열 `"시신 부검 소견서"`, `"스마트폰 포렌식"` + `"보고서"`(두 줄)와 대조해 같음. 그림에서도 같은 글자로 보임. 두 행 `is_acquired: 0`(읽기만 했고 상태를 바꾸지 않음) |
| ③ | 사건 내용 없음 | **통과** | 그림과 스크립트의 문자열 전체를 봄. 값은 전부 `○○`, 소견은 흐릿한 줄 6개, 인체도는 **표시 없는 빈 외곽선**(전면·후면), 포렌식 요약은 분류명(메시지·통화 기록·사진·영상·앱 사용 기록)에 `○○건`, 분석 대상 `휴대폰 ○대`. 사인·상처·문자 내용·검색어·건수 없음. 도장 `1차 소견` 은 DB 설명 "1차 시신 부검 소견서" 에서 왔고, 두 감정서는 `is_appraisable` 거짓이라(`206_server.md` 217줄) 2라운드에도 설명이 안 바뀐다. 그래서 도장과 설명이 어긋날 때가 없다. `대외비`·`국립과학수사연구원`(DB 설명 "국과수에서 전달된")은 사용자가 확정한 문구 |
| ③ | 글자 깨짐(□) | **통과** | 그린 문자열 39개(85자: 한글·`○`·`■`·`·`·숫자·기호)를 Pretendard-Black·Medium 각각에서 그려, 없는 코드포인트(U+0378 등)가 그리는 .notdef 모양과 비교 → **둘 다 누락 0**. 원본 그림에서도 상자 글자 없음(`■` 은 남색 칠한 네모 글머리로 의도된 것) |
| ③ | 128 px 가독성 | **통과** | LANCZOS 128 px: `시신 부검 소견서`·`스마트폰 포렌식 / 보고서` 둘 다 읽힘. 비교한 `loan_contract` 의 제목(`대출 계약서`)보다 크다. 64 px 에서도 제목 윤곽은 보이고 나머지는 무늬 |
| ④ | 로드 경로 | **통과** | 아이콘을 읽는 곳은 저장소 전체에서 `ItemInventoryManager.cs:104` 한 곳(`grep ItemIcons *.cs`) — `Resources.Load<Sprite>($"ItemIcons/{data.item_id}")`, `data.item_id` 는 위 서버 응답의 `item_id`. `Assets/Resources/ItemIcons/<id>.png` 와 맞는다. 두 번째 Resources 폴더 `Assets/Assets/Resources/ItemIcons/` 에는 같은 이름이 없어 겹치지 않음. 서버 응답 순서에서 두 감정서는 1·19번째라 25칸(`prePlacedSlots`) 안에서 바인딩된다 |
| ④ | 경고가 사라지나 | **Sprite 로 바꾸면 사라짐**(지금 `.meta` 로는 남음) | `ItemSlot.Setup`(`ItemSlot.cs:58~69`): `icon != null` 이면 스프라이트를 넣고, null 일 때만 `:67` 경고. 지금 `.meta` 는 `textureType: 0`(Default)이라 Sprite 하위 에셋이 없어 `Resources.Load<Sprite>` 가 null → **머지만 하면 경고는 그대로**. 통합이 `textureType: 8`·`spriteMode: 1`(Single)로 바꾸면 텍스처 이름의 Sprite 하나가 생겨 non-null → `:62~63` 경로로 가고 경고 없음. 기존 아이콘 25개도 전부 `8`/`1` |
| ⑤ | 저작권·출처 | **통과** | **S2 스크립트 재실행 = PR 그림(바이트 단위)**: 공유 노트 폴더의 `UNITY-264_gen_icons.py` 를 다 읽음. 외부 입력은 `loan_contract.png`·`deposit.png`·`alimony.png`(비교판용)·`Pretendard-Black/Medium.otf` 뿐이고 네트워크·외부 파일 없음. 스크래치에서 `python gen_icons.py <S3 워크트리> <스크래치>` → `autopsy_report.png` sha256 `99adfdff…bbb9a`, `phone_forensics.png` `82117a1c…3552a`. PR blob 과 sha256 이 같고 git blob 도 같음(`b148a32…`·`4293f81…`). **액자 대조**: 안쪽 사각형(x 90~1154, y 88~1157)에서 4 px 이상 떨어진 액자 영역은 `loan_contract.png` 와 **픽셀 100% 일치(최대 차 0)**, 안쪽은 평균 차 57(새로 그림) |

## 2. 결함

없음.

## 3. 그림 확인 메모

- 원본(1254 px): 나무 액자, 어두운 바탕, 앞장·뒷장 종이, 은색 클립, 빨간 도장. 부검 소견서는 적갈색 선·`1차 소견` 도장, 포렌식 보고서는 남색 선·`대외비` 도장. 두 장 다 머리글 `국립과학수사연구원`·`제 ○○○○-○○○○ 호`, 끝에 날짜 `○○○○. ○○. ○○.`·서명 줄·`○○○인` 사각 도장. S2 보고서 3장 표와 같음
- 머리글 옆 동그란 표식은 원 두 개와 선으로 그린 일반 도형이다(`emblem()`). 실제 기관 로고를 베끼지 않았다
- 확인에 쓴 파일(저장소 밖): 세션 스크래치 `pr537/`(PR 그림)·`regen/`(재실행 결과)·`preview/`(128·64 px, 비교판 `sheet_128_64.png`)·`tools/`(`check.py`·`check2.py`·`glyphs.py`)

## 4. 통합 주의 (지시서 8장 보충)

- **Sprite 전환은 필수다.** 4장 ④ 대로 지금 `.meta`(Default)를 머지만 하면 `Resources.Load<Sprite>` 가 null 이라 경고 둘이 그대로 남는다. 지시서대로 에디터에서 `Sprite (2D and UI)`·`Single` 로 바꾼 `.meta` 를 씬 PR 에 담는다
- **"`loan_contract` 와 같게" 라면 압축도 본다.** `loan_contract.png.meta` 는 `textureCompression: 0`(None)·`enableMipMap: 0`·`nPOTScale: 0`·`alphaIsTransparency: 1` 이다. 새 `.meta` 는 `1`(Normal)·`1`·`1`·`0` 이다. Texture Type 을 Sprite 로 바꿀 때 밉맵·NPOT·알파는 보통 같이 바뀌지만 압축은 그대로 남을 수 있다. 머지 전 `.meta` diff 로 확인한다. 기존 아이콘 25개는 압축 None 14개·Normal 11개로 섞여 있어서 결함은 아니다. 다만 글자가 많은 문서 그림이라 None(= `loan_contract`)을 권한다. Normal 이면 블록 압축 대상이 되는데 1254 는 4의 배수가 아니다. 그래서 Unity 가 압축 대신 다른 형식으로 바꾸고 경고를 낼 수 있다. Inspector 의 형식 표시와 콘솔을 본다. 3층에서 흐림을 보고 정해도 된다
- 2층·3층은 지시서 8장 그대로다(경고 0, 주운 뒤 아이템 칸 아이콘, 끝나면 `/api/inventory/reset`)

## 5. 관찰 (결함 아님)

- **O1** — 액자를 가져온 `loan_contract.png`(기존 팀 아이콘)에는 C2PA 청크(`caBX`)가 있다. 내용은 생성 도구 `gpt-image`(OpenAI), `digitalSourceType: trainedAlgorithmicMedia` 이고 `victim_sp.png` 에도 같은 청크가 있다. 기존 아이콘들이 이미 그렇게 만들어졌다는 뜻이다. 이 PR 이 새 외부 출처를 들여온 것은 아니다. 명세가 "기존 아이콘의 나무 액자를 잘라 와" 를 권했고 그대로 했다. 새 PNG 는 Pillow 가 다시 저장해서 그 메타데이터가 없다(①)
- **O2** — 검증 중 하네스 deny 하나에 걸렸다. `.meta` 줄바꿈을 보려고 `git show <PR>:…autopsy_report.png.meta > <스크래치>/pr537/autopsy_report.png.meta` 를 했는데 "Permission to use Bash with command git show origin/feat/forensics-report-icons:Assets/Resources/ItemIcons/autopsy_report.png.meta > C:/…/scratchpad/pr537/autopsy_report.png.meta has been denied." 로 막혔다(`.meta` 쓰기 리다이렉트 deny, `phone_forensics` 도 같음). `.meta` 파일은 쓰지 않았다. 줄바꿈 수는 `git show … | python`(표준입력으로 읽기만)으로 셌다

## 6. 문서 영향

- 이 검증으로 사실이 달라진 문서는 없다. S2 보고서 끝의 `## 문서 영향`(`Planning/남은작업_2026-10-27.md` B 표 김서연 행·C 의 F3 은 통합 뒤 해소, `203_suspect_items.md` 는 바꿀 것 없음)은 그대로 유효하다
