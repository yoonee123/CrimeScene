---
task: UNITY-269
role: S2
---
# 명세: 부드러운 착석 소리 — 심문실 의자 앉기·일어나기

- 작성: `[브레인]` 세션, 2026-10-20. **상태: 확정**(⚠ 항목은 제안값 — 사용자가 들어 보고 고른다)
- Jira **UNITY-269**
- 범위: **S2 는 새 음원 `Assets/Jeong/Audio/Sfx/*.wav`(+ `.meta`)와 S2 보고서만.** 원본(`Assets/Yeonju/Audio/` — 채연주)·스크립트·씬·프리팹은 건드리지 않는다. 연결은 통합 몫(4장)

## 1. 왜 하나

효과음 통합(UNITY-267·268, `Integration/Integration_2026-10-20_SfxChat.md`) 3층에서 사용자: 착석 의자 소리(`3_SFX/의자 끄는 소리_649068.wav`, 1.52초, 스테레오 48 kHz)가 **"너무 크고 앉는 애니메이션에 비해 너무 거칠어"** → 세 칸(`Inter_Manager.playerSitClip`, `SuspectEntrance` 다섯 `sitClip`·`standClip`)을 비웠다(사용자 확정, 씬 PR #566). "부드러운 착석 소리는 브레인에 넘겨". 칸에는 크기 값이 없다(`Sfx.Play` 음량 1) — 크기는 파일에 넣는다. 저장소의 다른 음원에 의자·천 소리는 없다.

## 2. 확정 결정 (2026-10-20 브레인)

| 항목 | 결정 |
|---|---|
| 재료 | 저장소 안 음원만 — 주로 `의자 끄는 소리_649068.wav`. 필요하면 `3_SFX/Footsteps.wav` 의 발소리 한 번(가벼운 '툭')도 후보. 외부 음원·내려받기 금지 |
| 다듬기 ⚠ | 원본의 짧은 구간(0.3~0.6초)만, **피크 −18 dBFS 안팎**(지금보다 훨씬 작게), 저역 통과(고음 거친 소리 줄이기 — 2~3 kHz 근처), 앞 페이드 0.02~0.05초·끝 페이드 0.1~0.2초, 모노 가능 |
| 후보 | **2~3개를 만들어 사용자에게 들려 드리고 고른다**(UNITY-267 때처럼 파일 보내기). 예: A 의자 짧게+부드럽게 / B 더 작고 더 짧게 / C 발소리 '툭' |
| 이름 | 고른 것 `Sfx_Sit_Soft.wav`. 일어나기를 다르게 원하면 `Sfx_Stand_Soft.wav` 도(사용자 선택 — 같은 소리로 써도 된다) |
| 원본 | 그대로 |

## 3. 할 일 (S2)

1. 후보 2~3개 → 사용자 청취 → 고른 것만 저장소에(나머지는 스크래치)
2. 배치모드 임포트로 `.meta`(띄우기 전 C: 여유 확인). 브랜치 `feat/sit-sfx-soft`(origin/main 에서), 커밋 `[Design] 부드러운 착석 소리`, PR `--base main`(제목·브랜치에 작업 id 없음). S2 보고서 `Docs/Reviews/2026-10-20_S2_SitSfxSoft.md`(재료·구간·필터·피크·사용자 선택)

## 4. 통합 몫

- 관통 QA(2026-10-21) 뒤 버그 수정 통합에 함께: `Inter_Manager.playerSitClip`, `SuspectEntrance` 다섯 `sitClip`(·`standClip`) ← 새 음원(`Main_Scene` 의 `InterragationRoom` 인스턴스 덮어쓰기). ~~현장 캐리어·상자 밀기의 의자 끄는 소리는 그대로(사용자)~~ → 2026-10-20 관통 QA F4 로 `Sfx_Door_Short` 로 바뀌었다(#574, 브레인 판단·사용자 요청) → UNITY-272(씬 PR #591)부터 `Sfx_Furniture_Short`. 착석·일어남 11칸은 #591 에서 `Sfx_Sit_Soft` 로 채웠다
- 3층: 사용자가 심문실에서 앉기·일어나기를 다시 들어 본다

## 5. 테스트 (S2)

- 고른 파일이 1초 이하·피크가 2장 값 ±1 dB·끝 딸깍 없음
- `git diff --stat origin/main` 이 새 WAV·`.meta`·S2 보고서뿐, `Assets/Yeonju` 0

## 6. 문서 영향 (S2 보고서 끝에)

`205_audio_sequence.md` 효과음(착석은 `Assets/Jeong/Audio/Sfx/Sfx_Sit_Soft`).
