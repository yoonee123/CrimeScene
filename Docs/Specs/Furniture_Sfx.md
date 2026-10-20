---
task: UNITY-272
role: S2
---
# 명세: 현장 가구 조작 소리 — 문 소리와 겹치지 않는 새 소리

- 작성: `[브레인] 발표 마감 (10-20 인계)`, 2026-10-20. **상태: 확정**(⚠ 항목은 제안값 — 사용자가 들어 보고 고른다)
- Jira **UNITY-272**
- 범위: **S2 는 새 음원 `Assets/Jeong/Audio/Sfx/*.wav`(+ `.meta`)와 S2 보고서만.** 원본 음원(`Assets/Yeonju/`·`Assets/Sleepyeon/`·`Assets/Assets/seo/`)·스크립트·씬·프리팹은 건드리지 않는다. 연결은 통합 몫(4장). 진행 방식은 착석 소리(`Specs/Sit_Sfx_Soft.md`, UNITY-269)와 같다

## 1. 왜 하나

관통 QA F4(`Reviews/2026-10-21_FullQA.md`)에서 사용자가 가구 '드르륵'(`3_SFX/의자 끄는 소리_649068.wav`)을 빼자고 했다 — "옷장 열 때 딸깍 소리하고 비슷한 소리… 아니면 사물 미는 소리". QA 수정 1단계(#574)에서 그 9칸(`Field.prefab` `FieldInteractable.sfx` — 캐리어 둘·선반 상자·대기실 상자 셋 등)을 `Sfx_Door_Short` 로 바꿨다. 3층 사용자: **"드르륵보다 낫지만 문 여닫기와 같아 어색 — 안 겹치는 소리였으면"**.

## 2. 확정 결정 (2026-10-20 브레인, 사용자 "저장소 안 음원으로 후보 2~3개")

| 항목 | 결정 |
|---|---|
| 재료 | **저장소 안 음원만**. 후보: `3_SFX/Footsteps.wav`(한 걸음 — 나무 '톡'), `3_SFX/열쇠 소리_387714.wav`·`Sfx_Key_Short`(짧은 금속 '딸깍'), `Sleepyeon/Sound/Paper Flip.wav`(천·종이 스침), `3_SFX/의자 끄는 소리_649068.wav` 의 아주 짧은 앞부분(긁힘이 아닌 '툭'), `seo/.../Sounds/Door.wav`(걸쇠 부분만). 외부 음원·내려받기·AI 생성 금지 |
| 성격 | **문 소리(`Sfx_Door_Short`)·착석 소리(`Sfx_Sit_Soft`)와 귀로 구분된다**. 캐리어 지퍼·상자 뚜껑·서랍처럼 '가볍게 열리는' 느낌. 길이 0.2~0.6초 ⚠, 피크 −14~−18 dBFS ⚠(다른 `Sfx_*_Short` 와 비슷한 크기), 앞 페이드 0.01~0.03초·끝 페이드 0.08~0.15초, 끝 딸깍 없음 |
| 후보 | **2~3개**를 만들어 사용자에게 파일로 보내 들려 드리고 고른다. 예: A 상자 뚜껑 '톡'(발소리 한 번 + 저역 통과) / B 가벼운 걸쇠 '틱'(열쇠·Door.wav 걸쇠, 문 소리보다 짧고 높게) / C 천 스침 '쓱'(Paper Flip 짧게 — 캐리어·가방). 비교용으로 지금 값 `Sfx_Door_Short` 도 함께 보내면 좋다 |
| 이름 | 고른 것 `Sfx_Furniture_Short.wav`. 사용자가 가구마다 다르게(예: 캐리어는 C, 상자는 A) 원하면 둘까지 `Sfx_Furniture_A.wav`·`Sfx_Furniture_B.wav` 로 두고 어느 칸에 무엇인지 보고서에 표로 |
| 원본 | 그대로 |

## 3. 할 일 (S2)

1. 후보 2~3개 → 사용자 청취 → 고른 것만 저장소에(나머지는 스크래치). 다듬는 도구는 저장소 밖 스크래치에서(파이썬·ffmpeg 등 있는 것)
2. 배치모드 임포트로 `.meta`(띄우기 전 C: 여유 확인). 브랜치 `feat/furniture-sfx`(origin/main 에서), 커밋 `[Design] 현장 가구 조작 소리`, PR `--base main`(제목·브랜치에 작업 id 없음). S2 보고서 `Docs/Reviews/2026-10-20_S2_FurnitureSfx.md`(재료·구간·필터·피크·사용자 선택, 칸 배분 표)

## 4. 통합 몫

- QA 수정 2단계(`Integration/Integration_2026-10-20_QAFix.md` 3장)에 함께: F4 9칸 `FieldInteractable.sfx` ← 새 음원(지금 `Sfx_Door_Short`). 칸 목록은 그 지시서 2장 F4 행·1단계 통합 보고서
- 3층: 사용자가 캐리어·선반 상자·대기실 상자를 다시 들어 본다

## 5. 테스트 (S2)

- 고른 파일이 1초 이하·피크가 2장 값 안·끝 딸깍 없음
- `git diff --stat origin/main` 이 새 WAV·`.meta`·S2 보고서뿐, 팀원 폴더 0

## 6. 문서 영향 (S2 보고서 끝에)

- 예상: `Specs/Sound_Hookup.md`·`205_audio_sequence.md` 의 가구 소리 칸(통합 보고서 PR 이 고친다)
