# S3 검증: 부드러운 착석 소리(UNITY-269)·현장 가구 조작 소리(UNITY-272)

- 작성: `[S3 검증]` 세션, 2026-10-20
- 대상
  - **UNITY-269** — PR #570 `feat/sit-sfx-soft`, head `de388c8c9b9fb97c545f399584a43bdbf1e1f150`, 명세 `Docs/Specs/Sit_Sfx_Soft.md`
  - **UNITY-272** — PR #581 `feat/furniture-sfx`, head `c7482ed164eb1a717901c2f4705859a625277db1`, 명세 `Docs/Specs/Furniture_Sfx.md`
- 방법: `git fetch origin` 뒤 원격 브랜치 head 를 지시 해시와 대조(둘 다 일치). 각 브랜치의 WAV 를 `git show` 로 저장소 밖 스크래치에 꺼내 Python 3.12 + numpy 로 직접 다시 쟀다(S2 수치를 옮겨 적지 않음). 코드·브랜치 무변경
- **판정: 둘 다 통과(VERIFIED)**

## 1. UNITY-269 `Sfx_Sit_Soft.wav` (명세 5장)

| 항목 | 기준 | 측정 | 판정 |
|---|---|---|---|
| 형식 | — | RIFF/WAVE, 청크 `fmt `·`data` 둘뿐, PCM 16-bit **모노** 48 kHz, 9,000 표본 | — |
| 길이 | 1초 이하 | **0.1875초** | 통과 |
| 피크 | −18 dBFS ±1 dB | **−18.00 dBFS**(표본 피크) | 통과 |
| 끝 딸깍 | 없음 | 첫·마지막 표본 0, 마지막 10 ms 최대 −73.4 dBFS, 마지막 5 ms 표본 간 최대 변화 3.1e-5(1 LSB). 직류 −1.4e-5 | 통과 |
| 앞 | — | 처음 10 ms 최대 −51.1 dBFS(앞 딸깍 없음) | — |
| `.meta` | AudioImporter 정상 | `AudioImporter` serializedVersion 7, guid `58fc67f6ef62b9644bed6d380e29b57a`. 같은 폴더 `Sfx_Door_Short.wav.meta` 와 **guid 한 줄 외 동일**(기본 임포트 설정) | 통과 |
| guid 고유 | 충돌 없음 | `origin/main` 전체 0건, `origin/feat/furniture-sfx` 0건 — 이 브랜치의 `.meta` 와 S2 보고서에만 있음 | 통과 |
| 범위 | 새 WAV·`.meta`·S2 보고서뿐, `Assets/Yeonju` 0 | `git diff --name-status origin/main...origin/feat/sit-sfx-soft` — `A` 3개: `Assets/Jeong/Audio/Sfx/Sfx_Sit_Soft.wav`(18,044 B)·`.wav.meta`·`Docs/Reviews/2026-10-20_S2_SitSfxSoft.md`. 팀원 폴더·스크립트·씬·프리팹 0. 커밋 1개(`de388c8`) | 통과 |

## 2. UNITY-272 `Sfx_Furniture_Short.wav` (명세 5장)

| 항목 | 기준 | 측정 | 판정 |
|---|---|---|---|
| 형식 | — | RIFF/WAVE, 청크 `fmt `·`data` 둘뿐, PCM 16-bit **모노** 48 kHz, 15,599 표본 | — |
| 길이 | 1초 이하(2장 ⚠ 0.2~0.6초) | **0.3250초** | 통과 |
| 피크 | 2장 −14~−18 dBFS 안 | **−16.00 dBFS** | 통과 |
| 끝 딸깍 | 없음 | 첫·마지막 표본 0, 마지막 10 ms 최대 −60.2 dBFS, 마지막 5 ms 표본 간 최대 변화 3.1e-5. 직류 5.3e-7 | 통과 |
| 앞 | — | 처음 10 ms 최대 −63.9 dBFS | — |
| `.meta` | AudioImporter 정상 | `AudioImporter` serializedVersion 7, guid `35866b5d1f453624ea7b6d8de7a55a47`. `Sfx_Door_Short.wav.meta` 와 guid 한 줄 외 동일 | 통과 |
| guid 고유 | 충돌 없음 | `origin/main` 0건, `origin/feat/sit-sfx-soft` 0건 — 이 브랜치의 `.meta` 와 S2 보고서에만 있음 | 통과 |
| 범위 | 새 WAV·`.meta`·S2 보고서뿐, 팀원 폴더 0 | `A` 3개: `Assets/Jeong/Audio/Sfx/Sfx_Furniture_Short.wav`(31,242 B)·`.wav.meta`·`Docs/Reviews/2026-10-20_S2_FurnitureSfx.md`. 팀원 폴더·스크립트·씬·프리팹 0. 커밋 2개(`e323600` 음원, `c7482ed` 보고서) | 통과 |

## 3. 두 PR 사이

- 바뀐 파일이 겹치지 않는다(파일 이름·guid 모두 다름)
- `git merge-tree --write-tree origin/feat/sit-sfx-soft origin/feat/furniture-sfx` — 충돌 없이 트리 생성(종료 0). 각 브랜치와 `origin/main` 의 merge-tree 도 종료 0
- 머지 순서 무관

## 4. 관찰 (판정에 영향 없음)

- **크기 차이(272 S2 메모 확인)**: 같은 폴더의 `Sfx_Door_Short` 는 피크 **−6.00 dBFS**(96 kHz 모노, 0.54초)로 다시 쟀다. 새 `Sfx_Furniture_Short`(−16)·`Sfx_Sit_Soft`(−18)는 그보다 10~12 dB 작다. 둘 다 명세 2장 값 안이라 통과로 본다. 게임에서 작게 들리면 3층에서 사용자가 판단할 몫(통합 즉석 조정 대상 여부는 통합·브레인 판단)
- **269 페이드**: 앞 0.010초·끝 0.080초로 명세 2장 ⚠ 제안(앞 0.02~0.05·끝 0.1~0.2초)보다 짧다. 저역 통과 1.2 kHz·0.8배 낮춤·재료(발소리)도 제안과 다르다. 모두 ⚠ 제안값이고 S2 보고서 4장에 사용자 선택(D)으로 남아 있으며, 5장 합격 기준(길이·피크·딸깍)은 충족한다. 측정상 끝 딸깍·앞 딸깍은 없다
- **`normalize: 1`**: 두 `.meta` 모두 기본값 `normalize: 1`·`forceToMono: 0`. 파일이 이미 모노이므로 강제 모노 변환이 없어 파일 크기가 그대로 간다(기존 `Sfx_*_Short` 와 같은 설정)
- **배치모드 임포트는 다시 돌리지 않았다** — 명세 5장 항목이 아니고, `.meta` 가 기존 정상 `.meta` 와 guid 외 바이트 단위로 같으며, 두 S2 가 각자 워크트리에서 배치 임포트 오류 0·종료 0 을 보고했다. 실제 에디터 임포트는 통합 2단계에서 확인된다
- 연결(`Inter_Manager.playerSitClip`·`SuspectEntrance` `sitClip`·`standClip`, F4 9칸·F15 `openClip`·`closeClip`)은 통합 몫이라 이 검증 범위 밖

## 5. 남은 프로세스

- `~/.claude/tools/find_worktree_procs.ps1 -Path <이 워크트리>`: **후보 0** — 이 워크트리를 잡은 프로세스 없음(메인 트리의 Unity·MCP 7개는 NOTE 로만 나옴). 이 세션은 배치 Unity 를 띄우지 않았다

## 6. 문서 영향

없음(검증 보고만. 정본 문서 반영은 S2 보고서 6장대로 통합 보고서 PR 몫)
