# S2 구현 보고: 현장 가구 조작 소리 — 문 소리와 겹치지 않는 새 소리

- 작성: `[S2 가구 소리]` 세션, 2026-10-20
- 작업: **UNITY-272**, 명세 `Docs/Specs/Furniture_Sfx.md`
- 브랜치 `feat/furniture-sfx`(origin/main `e8ed04e` 에서), PR #581
- 결과: **새 음원 하나** — `Assets/Jeong/Audio/Sfx/Sfx_Furniture_Short.wav`(+ `.meta`). 캐리어·상자·메이크업 상자 **모두 이 소리**(사용자 결정, 4장). 원본 음원(`Assets/Sleepyeon/`·`Assets/Yeonju/`·`Assets/Assets/seo/`)·스크립트·씬·프리팹 무변경

## 1. 결과

| 항목 | 값 |
|---|---|
| 파일 | `Assets/Jeong/Audio/Sfx/Sfx_Furniture_Short.wav` — WAV, PCM 16-bit, **모노**, 48 kHz, 31,242 바이트 |
| 길이 | **0.325초** |
| 재료 | `Assets/Sleepyeon/Sound/Paper Flip.wav`(44.1 kHz 16-bit 모노, 1.39초) — 종이를 넘기는 첫 스침 |
| 원본에서 쓴 구간 | **0.075~0.400초** — 시작 직후 '쓱' 부분. 0.58초 뒤의 두 번째 스침 전에 끊음 |
| 필터 | 120 Hz 고역 통과 + **3 kHz 저역 통과**(둘 다 4차 버터워스) — 종이의 바스락 고음을 깎아 천·가방 스침에 가깝게 |
| 페이드 | 앞 0.030초·끝 0.120초(반코사인) |
| 피크 | **−16.00 dBFS**(쓴 파일을 다시 읽어 잰 표본 피크) |
| 끝 딸깍 | 첫·마지막 표본 **0**, 마지막 10 ms 최대 −60.2 dBFS |
| 성격 | 문 소리(`Sfx_Door_Short` — 나무 문 '덜컥')·착석 소리(`Sfx_Sit_Soft` — 낮은 '털썩')와 다른 **마찰 계열**이라 귀로 구분된다 |

## 2. 만든 방법

- Python 3.12 + numpy, 표준 `wave` 로 쓰기(착석 소리 UNITY-269 와 같은 방법·같은 바이쿼드 필터). 스크립트·후보는 저장소 밖 스크래치(커밋하지 않음). 외부 음원·내려받기·AI 생성 없음
- 처리 순서: 구간 앞뒤 0.05초 여유 + 끝에 0.03초 0 을 덧대 필터 → 정확한 구간으로 자름 → 48 kHz 로 선형 보간 리샘플 → 페이드 → −16 dBFS 정규화 → 16-bit 반올림
- **크기 메모**: 명세 2장은 "−14~−18 dBFS ⚠(다른 `Sfx_*_Short` 와 비슷한 크기)"인데, 재 보니 같은 폴더의 `Sfx_Door_Short`·`Sfx_Key_Short`·`Sfx_Paper_Short` 는 피크 **−6 dBFS** 다. 명세 수치 범위의 가운데인 −16 을 따랐다. 게임에서 문 소리보다 작게 들리면 통합이 `AudioSource` 볼륨(또는 즉석 조정 값)으로 맞추거나 파일을 다시 만들면 된다. 후보 청취 때는 비교용 문 소리도 −16 으로 맞춰 같은 크기로 들려 드렸다
- **Unity 임포트 설정은 기본값**(같은 폴더 `Sfx_Door_Short.wav.meta` 와 guid 외 같음). `forceToMono: 0` 이라 `normalize: 1` 은 적용되지 않는다

## 3. 고르지 않은 후보(커밋하지 않음)

모두 모노 16-bit 48 kHz, 피크 −16 dBFS, 첫·끝 표본 0. 비교용으로 지금 값 `Sfx_Door_Short` 를 −16 으로 맞춘 사본도 함께 보냈다.

| 후보 | 재료·구간 | 처리 | 길이 |
|---|---|---|---|
| A 상자 뚜껑 '톡' | `Yeonju/Audio/3_SFX/Footsteps.wav` 오른쪽 1.090~1.290초(앞 −68·뒤 −59 dB 로 깨끗한 걸음 — 착석 소리와 다른 걸음, 낮추지 않음) | 150 Hz 고역 + 3.5 kHz 저역, 페이드 0.01/0.10 | 0.200초 |
| B 걸쇠 '틱' | `Yeonju/Audio/3_SFX/열쇠 소리_387714.wav` 6.200~6.420초(앞뒤가 조용한 금속 한 번) | 400 Hz 고역 + 7 kHz 저역, 페이드 0.01/0.10 | 0.220초 |
| **C 천 스침 '쓱'(채택)** | 1장 | 1장 | 0.325초 |

## 4. 사용자 확정 (2026-10-20, 이 세션 채팅)

- 브레인 덧붙임(2026-10-20): 새 소리는 F4 9칸에 더해 대기실 **MakeupChest(F15)** 의 `openClip`·`closeClip` 에도 들어간다 → 사용자에게 "상자 뚜껑 열고 닫기에도 어울리는지" 함께 여쭘
- 사용자: **"캐리어 상자 다 C"** → C = `Sfx_Furniture_Short.wav`, 캐리어·상자 모두. 메이크업 상자도 상자이므로 같은 C 로 둔다(열기·닫기 같은 파일). `Sfx_Furniture_A/B` 는 만들지 않았다

### 칸 배분 (통합 몫)

| 칸 | 지금 | 새 값 |
|---|---|---|
| F4 9칸 `FieldInteractable.sfx`(캐리어 둘·선반 상자·대기실 상자 셋 등 — 목록은 `Integration/Integration_2026-10-20_QAFix.md` 2장 F4 행·1단계 통합 보고서) | `Sfx_Door_Short` | `Sfx_Furniture_Short` |
| 대기실 MakeupChest(F15) `FieldInteractable.openClip` | (지시서 기준) | `Sfx_Furniture_Short` |
| 대기실 MakeupChest(F15) `FieldInteractable.closeClip` | (지시서 기준) | `Sfx_Furniture_Short` |

## 5. 테스트 (명세 5장)

| 항목 | 결과 |
|---|---|
| 1초 이하 | 0.325초 — 충족 |
| 피크가 2장 값(−14~−18 dBFS) 안 | −16.00 dBFS — 충족 |
| 끝 딸깍 없음 | 마지막 표본 0, 끝 0.12초 반코사인 페이드 — 충족 |
| 배치모드 임포트 에러 0, `.meta` | Unity 2022.3.62f3 `-batchmode -quit -nographics`(이 워크트리, Library 새로 만듦, foreground) — `Tundra build success`, `error CS` 0, `Start importing Assets/Jeong/Audio/Sfx/Sfx_Furniture_Short.wav using Guid(35866b5d1f453624ea7b6d8de7a55a47)`, `Exiting batchmode successfully now!`, 종료 코드 0. 임포트 부산물(`.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`·seo `wallet_01.mat`)은 `git restore` |
| `git diff --stat origin/main` 이 새 WAV·`.meta`·S2 보고서뿐, 팀원 폴더 0 | 3 파일, 모두 추가. 팀원 폴더·스크립트·씬·프리팹 0 |

## 6. 문서 영향

- `Docs/Specs/Sound_Hookup.md`·`Docs/205_audio_sequence.md` 의 가구 소리 칸 — 현장 가구(F4 9칸)와 대기실 메이크업 상자 열기·닫기는 `Assets/Jeong/Audio/Sfx/Sfx_Furniture_Short`(천 스침 '쓱', 0.33초, −16 dBFS)를 쓴다. 문 소리는 문에만. **통합이 칸을 채운 뒤에** 통합 보고서 PR 이 반영

## 7. 남은 프로세스

- `find_worktree_procs.ps1 -Path <이 워크트리>`: **후보 0** — 이 워크트리를 잡은 프로세스 없음(메인 트리의 Unity·MCP 7개는 NOTE 로만 나옴). 배치 Unity 는 정상 종료
