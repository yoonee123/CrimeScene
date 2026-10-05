---
role: integration
jira: UNITY-233
---
# 명세: seo 에셋 팩 URP 전환·정리

- 작성: `[브레인] CrimeScene` 세션, 2026-10-05. **상태: 확정.** 근거: 2026-10-05 사용자 지시("임포팅 잘 됐는지 확인하고 쓸 프리팹 빼고 정리")와 같은 날 브레인 실측
- Jira **UNITY-233**. 현장 배치(UNITY-213·97)의 **선행**이다
- 담당: 정서윤. **코드 변경 없음 — 전부 에디터·git 작업이라 통합 세션이 한다.** S2·S3 단계 없음
- **작업 보드 비대상이다**(2026-10-05 브레인 결정). front matter 에 `task:` 를 두지 않으므로 `task_guard` 가 이 명세를 건너뛴다. 보드는 S2→S3→통합 순서를 지키는 장치이고, **검증할 코드가 없는 에디터 작업에는 적용 대상이 아니다.** 상태 머신에 통합 전용 경로가 없어(`READY` 에서 나가는 길은 `start --role S2` 뿐) 억지로 올리면 UNITY-225 처럼 거짓 상태로 남는다. 진척은 Jira 로만 추적한다. G-task 도 `task:` 가 없는 작업은 보지 않으므로 **PR 제목에 `UNITY-233` 을 넣어도 머지가 막히지 않는다**
- 범위: `Assets/Assets/seo/`, `.gitignore`

---

## 1. 지금 들어온 것 (2026-10-05 실측)

실습재료지원 에셋 팩 6종이 `Assets/Assets/seo/` 에 있다. **11 GB, 파일 3,514개.** 기존 외부 팩(`Chair`·`Desk`·`Interiors_A`·`Office Room Furniture`)이 있는 자리와 같은 곳이다.

| 팩 | 용량 | 추출 상태 | 프리팹 | 재질 셰이더 |
|---|---|---|---|---|
| `1890s Bedroom Pack` | 4.6 G | 완료 | 190 | **Built-in Standard 126/126** |
| `OfficeAndPoliceStation` | 2.2 G | 완료(Built-in) | 222 | **Built-in 65/66** |
| `Police Department` | 1.3 G | 완료 | 148 | **Built-in 165/166** |
| `LeartesStudios/NewsRoom` | 1.2 G | **HDRP만** | 95 | **HDRP 121** |
| `G-Star/OldOfficeInterior` | 1.1 G | **안 됨 — 압축파일만** | **0** | — |
| `Crime Scene Forensics` | 388 M | 완료 | 70 | **Built-in Standard(Specular) 39/39** |

**임포트 자체는 정상이다.** `.meta` 누락이 0개라 Unity 가 3,514개 전부 임포트를 끝냈다.

**문제는 재질이다.** 이 프로젝트는 URP 14.0.12 인데 재질 516개 중 거의 전부가 Built-in 또는 HDRP 용이다. 그대로 배치하면 **분홍색(셰이더 없음)으로 나온다.** 기존 팩들은 Built-in 잔여가 팩당 0~2개뿐이라 누군가 이미 처리해 두었고, 이번 팩만 안 된 상태다.

## 2. 결정

1. **URP 버전을 임포트한다.** 네 팩에는 제작자가 만든 URP `.unitypackage` 가 들어 있다. **자동 변환보다 품질이 좋으므로 이쪽을 먼저 쓴다**
2. URP 버전이 없는 두 팩(`1890s Bedroom Pack`·`Crime Scene Forensics`)만 **Render Pipeline Converter** 로 Built-in → URP 변환한다
3. **HDRP·Built-In 변종은 지운다.** URP 프로젝트에서 영구히 쓸 일이 없다 (1.26 GB)
4. 샘플 씬·샘플 스크립트·`FPS Controller` 프리팹은 **묶어서 함께** 지운다 (3-3)
5. **팩을 골라 버리지 않는다.** 사용자가 여섯 팩 모두로 현장을 배치할 예정이다(2026-10-05 결정). 로컬에는 다 두고, **git 에만 쓰는 것을 올린다**(4장)

## 3. 작업 (통합, 에디터)

### 3-1. URP `.unitypackage` 임포트 4건

작은 것부터 한다. 하나씩 임포트하고 그때마다 콘솔을 본다.

| 순서 | 파일 | 크기 |
|---|---|---|
| 1 | `seo/Police Department/Packages/URP.unitypackage` | 90 M |
| 2 | `seo/OfficeAndPoliceStation/URP/OfficeAndPoliceStation_URP.unitypackage` | 161 M |
| 3 | `seo/G-Star/OldOfficeInterior/OldOfficeInterior_URP.unitypackage` | 345 M |
| 4 | `seo/LeartesStudios/NewsRoom/URP/URP_NewsRoom.unitypackage` | 384 M |

**⚠ 어디에 풀리는지 보고 진행한다.** `.unitypackage` 는 자기 안에 경로를 들고 있어 `Assets/Assets/seo/` 밖(예: `Assets/G-Star/`)에 새 폴더로 풀릴 수 있다. **풀린 자리를 보고서에 적는다.** 엉뚱한 곳에 풀렸으면 그대로 두지 말고 에디터에서 옮긴다(에디터로 옮기면 참조가 따라온다).

3번(`G-Star`)이 제일 중요하다 — 이걸 임포트해야 비로소 프리팹이 생긴다. 지금은 0개다.

4번을 임포트한 뒤 `seo/LeartesStudios/NewsRoom/HDRP/`(409 M, 추출본)를 지운다. 같은 모델의 HDRP 판이라 중복이다.

### 3-2. Render Pipeline Converter

`Window > Rendering > Render Pipeline Converter` → **Built-in to URP** → `Material Upgrade` 만 켠다.

- 대상: `1890s Bedroom Pack`(126개), `Crime Scene Forensics`(39개)
- 3-1 에서 URP 로 바꾼 팩은 **다시 돌리지 않는다**(이미 URP 재질이다)
- `Rendering Settings`·`Animation Clip` 변환은 켜지 않는다 — 프로젝트 전역 설정을 건드린다

### 3-3. 삭제 — 지금 지워도 되는 것

**압축파일 변종 4개 (1.26 GB)**

- `seo/LeartesStudios/NewsRoom/Built-In/Built-In_NewsRoom.unitypackage` (384 M)
- `seo/G-Star/OldOfficeInterior/OldOfficeInterior_HDRP.unitypackage` (345 M)
- `seo/G-Star/OldOfficeInterior/OldOfficeInterior_BuldIn.unitypackage` (345 M)
- `seo/OfficeAndPoliceStation/HDRP/OfficeAndPoliceStation_HDRP.unitypackage` (182 M)

**샘플 씬 9개**

```
1890s Bedroom Pack/Scenes/Demo.unity
Crime Scene Forensics/Sample Scene/Sample Scene.unity
LeartesStudios/NewsRoom/HDRP/Scene/HDRP_NewsRoom.unity
LeartesStudios/NewsRoom/HDRP/Scene/HDRP_Overview.unity
OfficeAndPoliceStation/Scenes/OfficePack_Example.unity
OfficeAndPoliceStation/Scenes/Showcase.unity
Police Department/Scenes/Overview.unity
Police Department/Scenes/Overview 2.unity
Police Department/Scenes/Police Department.unity
```

**샘플 스크립트 4개와 그것을 쓰는 프리팹** — 반드시 **함께** 지운다

- `OfficeAndPoliceStation/Scripts/` 전체(`AutoSnap.cs`·`LightFlicker.cs`·`LightOptimize.cs`·`SimplePlayerController.cs`)
- `OfficeAndPoliceStation/Prefabs/FPS Controller/`

**근거 (2026-10-05 guid 대조):** `AutoSnap`·`LightFlicker` 는 참조하는 프리팹·씬이 0개, `LightOptimize` 는 그 팩 샘플 씬 1개만, `SimplePlayerController` 는 `FPS Controller` 프리팹 1개만 참조한다. 위 셋을 함께 지우면 **Missing Script 가 생기지 않는다.** 하나만 지우면 생긴다

**⚠ 삭제는 에디터의 Project 창에서 한다.** 탐색기로 지우면 `.meta` 가 남거나 역참조가 끊긴다. `.unitypackage` 는 에디터가 에셋으로 보지 않으므로 탐색기로 지워도 된다

### 3-4. URP 임포트가 끝난 뒤 지울 것

3-1 이 끝나고 재질 확인(5장)까지 통과하면 지운다.

- URP `.unitypackage` 4개 (980 M) — 임포트가 끝나면 설치 파일은 필요 없다
- `seo/LeartesStudios/NewsRoom/HDRP/` (409 M)
- `seo/OfficeAndPoliceStation/HDRP/` 폴더가 비면 폴더째

## 4. git

### 4-1. 지금 상태

- **`*.unitypackage` 는 이미 `.gitignore` 75~76 행에 있다.** 압축파일 2.2 GB 는 애초에 커밋되지 않는다. 추적 중인 `.unitypackage` 도 0개다
- 그래도 남는 커밋 대상이 **8.3 GB** 다. 저장소 `.git` 이 현재 1.3 GB 이므로 그대로 올리면 팀원 전원이 9 GB 넘게 클론한다
- 100 MB 넘는 파일은 전부 `.unitypackage` 라, 그 밖에 GitHub 하드 상한(100 MB)에 걸리는 파일은 **없다**(최대 65 M, `Elevator_MaskMap.tga`). 즉 푸시가 막히지는 않고, 느려지고 커진다
- Git LFS 는 설정돼 있지 않다(`.gitattributes` 없음). 무료 대역폭 1 GB/월로는 8.3 GB 를 감당하지 못하므로 **도입하지 않는다**

### 4-2. 이번 PR 에 담을 것

```
.gitignore              ← /Assets/Assets/seo/ 추가
```

`Assets/Assets/seo/` 를 통째로 ignore 한다. 11 GB 가 실수로 올라가는 것을 막는 것이 이번 PR 의 목적이다.

### 4-3. 다음 단계 (이번 통합에서 하지 않는다)

현장 배치가 끝난 뒤, 씬이 실제로 참조하는 에셋만 `git add -f` 로 올린다.

1. 에디터에서 `Main_Scene` 의 배치된 오브젝트를 모두 선택 → `Edit > Select Dependencies`
2. 그 목록의 파일과 각 `.meta` 를 `git add -f` 로 담는다 (`.meta` 를 빠뜨리면 팀원 쪽에서 guid 가 새로 생겨 참조가 끊긴다)
3. 프리팹은 **메시·재질·텍스처가 같이 가야** 한다. 프리팹만 올리면 빈 껍데기가 된다

## 5. 확인 (통합)

| # | 확인 | 기대 |
|---|---|---|
| 1 | 3-1 임포트마다 콘솔 | 에러 0. 셰이더 컴파일 경고는 적어 두되 통과 |
| 2 | 여섯 팩에서 프리팹을 하나씩 빈 씬에 놓아 본다 | **분홍색이 없다.** 팩당 최소 3개는 본다 |
| 3 | `G-Star` 프리팹 수 | 0개 → 1개 이상 |
| 4 | 3-3 삭제 후 콘솔·Project 창 | Missing Script·Missing Prefab 경고 0 |
| 5 | `Main_Scene` 을 열어 본다 | 기존 씬에 영향 없음. 콘솔 에러 0 |
| 6 | `git status` | `Assets/Assets/seo/` 가 뜨지 않는다. `.gitignore` 만 변경으로 잡힌다 |
| 7 | 용량 | `du -sh Assets/Assets/seo` 가 11 G → 8 G 안쪽 |

## 6. 경계 — 하지 않는 것

- **팩을 골라 버리기** (여섯 팩 모두 쓴다 — 2-5)
- 현장 배치 자체 (UNITY-213·97)
- 쓰는 에셋만 추려 커밋하기 (4-3, 배치 후)
- 텍스처 해상도 낮추기 — 임포트 설정(Max Size)을 바꿔도 원본 파일 용량은 그대로라 git 에 도움이 되지 않는다
- Git LFS 도입 (4-1)
- 기존 팩(`Chair`·`Desk`·`Interiors_A`·`Office Room Furniture`)과 `Assets/Assets/Resources/` 손대기
