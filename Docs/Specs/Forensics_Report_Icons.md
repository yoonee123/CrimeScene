---
task: UNITY-264
role: S2
---
# 명세: 감정서 2종 아이템 아이콘 — 부검 소견서·포렌식 보고서

- 작성: `[브레인]` 세션, 2026-10-16. **상태: 확정**(⚠ 항목은 제안값 — 사용자가 그림을 보고 정한다)
- Jira **UNITY-264**
- 범위: **S2 는 `Assets/Resources/ItemIcons/` 에 새 PNG 두 장(+ Unity 가 만드는 `.meta`)과 S2 보고서만.** 기존 아이콘·스크립트(`ItemSlot`·`ItemInventoryManager` — 한지호)·씬·프리팹·`Server/`·DB 는 건드리지 않는다. `Assets/Resources/` 는 담당 폴더 표에 없는 공용 폴더라 이 명세가 그 두 파일만 연다

## 1. 왜 하나

흐름 플레이(2026-10-16, `Reviews/2026-10-16_FlowPlaythrough.md` F3): `Main_Scene` 을 불러올 때마다 `[autopsy_report] 아이콘을 찾을 수 없어 기본 상태 유지`·`[phone_forensics] …` 경고(`Assets/Jiho/Scripts/ItemSlot.cs:67`). 아이콘은 `ItemInventoryManager.cs:104` 가 `Resources.Load<Sprite>("ItemIcons/<item_id>")` 로 읽는데 두 감정서 그림만 없다 — 아이템 칸이 빈 채로 시연 영상에 나올 수 있다. 원래 김서연 몫이던 것을 우리가 만든다(사용자 결정 2026-10-16).

## 2. 확정 결정 (2026-10-16)

| 항목 | 결정 |
|---|---|
| 파일 | `Assets/Resources/ItemIcons/autopsy_report.png`·`phone_forensics.png` — 이름은 `item_id` 그대로(대소문자·밑줄) |
| 크기 | **1254×1254, RGB** — 기존 아이콘 대부분과 같게 |
| 모양 | 기존 아이콘과 **같은 느낌** — 정사각 **나무 액자** 안 어두운 바탕 위 **낡은 종이 문서**(예: `loan_contract.png` — 서류 여러 장·클립·도장 느낌, `victim_sp.png` — 같은 액자) |
| 문서 제목 | **게임 속 이름과 같게** — DB `items.name`(⚠ 문서상 `autopsy_report` = 시신 부검 소견서 / 부검 소견서, `phone_forensics` = 스마트폰 포렌식 보고서 / 포렌식 보고서 — `Specs/Forensics_Round2.md` 61·62줄, `100_game_design.md` 115줄). 운영 서버 **읽기 요청만**(`GET /api/inventory` 등)으로 실제 이름을 확인하고 보고서에 적는다 |
| 내용 | 제목 + 그럴듯한 서식(항목 칸·도장·서명 줄 정도). **사건 내용(사인·문자 내용 등)을 새로 지어 넣지 않는다** — 기획서·DB 설명과 어긋날 수 있다. 글자는 흐릿한 줄·`○○` 로 대신해도 된다 ⚠ |
| 만드는 법 | S2 판단 — 권장: Python(Pillow)으로 **기존 아이콘의 나무 액자를 잘라 와** 그 안에 종이 문서를 그린다. 글꼴은 저장소의 `Assets/Jeong/Font/Pretendard-*.otf`. 외부 이미지·외부 서비스에서 받은 그림은 쓰지 않는다(저작권) |

## 3. 할 일

1. 두 그림을 만든다 — 만든 스크립트는 **저장소 밖**(스크래치)에 두고, 보고서에 방법을 적는다
2. 아이템 칸 크기(작게 줄여 보임)에서 제목이 읽히는지 — 256 px·128 px 로 줄인 미리보기를 함께 만든다(저장소 밖)
3. **사용자에게 보인다** — 원본·줄인 미리보기를 채팅에 보이고(파일 보내기), 사용자가 고르거나 고칠 점을 말하면 반영한다. 사용자 확정 뒤에 커밋
4. 배치모드 컴파일·임포트(디스크 여유 먼저)로 `.meta` 를 만든다 — **`.meta` 를 손으로 쓰지 않는다**(deny). 임포트 설정(Sprite)은 통합이 에디터로 한다(4장)
5. 브랜치 `feat/forensics-report-icons` → 커밋 `[Design] 감정서 2종 아이템 아이콘` → PR `--base main`(PR 제목·브랜치에 작업 id 를 넣지 않는다)

## 4. 통합 몫 (사운드·누설·초기화 통합과 같은 세션 — `Integration/Integration_2026-10-16_SoundLeakReset.md` 8장)

- 그림 PR 머지 — `Assets/Resources/` 는 바인딩 4절의 Claude 머지 범위(`Assets/Jeong`·`Server`·`Docs`) 밖이라 **사용자 직접 머지**
- 두 그림 Import Settings: **Texture Type Sprite (2D and UI), Single** — 기존 `loan_contract.png.meta` 와 같게(`textureType: 8`·`spriteMode: 1`). 에디터로만
- 2층: `Main_Scene` 로드 때 두 경고가 없는지, 감정서를 주운 뒤 아이템 칸에 아이콘이 보이는지(실서버 획득은 끝나면 `/api/inventory/reset`)
- 3층: 아이템 칸에서 보이는 모습(다른 아이콘과 어울리는지)

## 5. 하지 않을 것

- 기존 아이콘 고치기·이름 바꾸기(`Item Image02.png`·`ltem lmage 01.png` 같은 이상한 이름도 그대로)
- `ItemSlot`·`ItemInventoryManager`·수첩 코드 수정
- DB 이름·설명 변경

## 6. 테스트 (S2)

- 두 PNG 가 1254×1254 RGB, 파일 이름 = `item_id`
- 배치모드 임포트에서 에러 0, `.meta` 두 개 생김
- `git diff --stat origin/main` 이 두 PNG·두 `.meta`·S2 보고서뿐

## 7. 문서 영향 (S2 보고서 끝에)

`Planning/남은작업_2026-10-27.md` B 표 김서연 "감정서 아이콘 2개"·C 의 F3 — 통합 뒤 해소로. `203_suspect_items.md` 아이콘 목록이 있으면 두 장 추가.

## 8. ⚠ 확인 필요

- ⚠1 문서 제목 — DB 이름 확인 뒤 그대로
- ⚠2 문서 안 글자를 흐릿하게 둘지 그럴듯한 항목명까지 넣을지 — 사용자가 그림을 보고
