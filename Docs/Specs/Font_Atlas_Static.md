---
task: UNITY-225
role: integration
---
# 명세: 폰트 아틀라스 정적화 (TMP 에셋이 매번 바뀌는 문제)

- 작성: `[브레인] CrimeScene` 세션, 2026-09-23. **상태: 확정**(⚠ 항목은 통합이 실측 뒤 정한다). 근거: 2026-09-23 사용자 질문("폰트 수정사항이 왜 자꾸 생기나")과 그동안의 되돌리기 기록(2026-09-18 증거 획득 통합, 2026-09-23 초상화 통합)
- Jira **UNITY-225**. 관련: 없음
- 담당: 정서윤. **코드 변경 없음 — 전부 에디터 작업이라 통합 세션이 한다.** S2·S3 단계 없음
- 범위: `Assets/Jeong/Font/PRETENDARD-BLACK SDF.asset`, `Assets/etc/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`, `Assets/etc/TextMesh Pro/Resources/TMP Settings.asset`

---

## 1. 원인 (2026-09-23 조사)

| 에셋 | Atlas Population Mode | 지금 |
|---|---|---|
| `PRETENDARD-BLACK SDF` (본문 한글) | **Dynamic** | 아틀라스 4096×4096, 샘플링 30pt. 글리프 표가 이미 크게 불어 있다 |
| `LiberationSans SDF - Fallback` (TMP 기본 폴백) | **Dynamic** | 글리프 1개(계속 되돌려서) |
| `LiberationSans SDF` | Static | 250자 |
| `TMP Settings` | — | `m_fallbackFontAssets: []` (전역 폴백 목록은 비어 있다) |

Dynamic 은 **화면에 처음 나온 글자를 그때 아틀라스에 구워 에셋 파일에 쓴다.** 그래서 플레이만 해도 `.asset` 이 바뀌고, 사람마다 다른 글자가 쌓여 PR·머지에 섞이고 충돌한다. 지금까지는 통합이 매번 되돌려 왔다.

## 2. 결정

1. **두 에셋을 Static 으로 바꾼다.** 런타임에 아틀라스가 자라지 않으면 파일도 안 바뀐다
2. 바꾸기 전에 **필요한 글자를 미리 굽는다**: 한글 상용 2350자(KS X 1001) + ASCII + 문장부호·기호. Pretendard 는 한글 전체를 담고 있지만 11,172자를 다 구우면 아틀라스가 과하게 커진다 — 상용 2350자면 실제 대사·UI 는 사실상 다 덮는다
3. **⚠ 아틀라스 크기·샘플링 포인트는 통합이 실측해 정한다.** 지금 4096×4096·30pt 기준으로 2350자가 한 장에 들어가는지 보고, 남으면 그대로, 모자라면 포인트를 낮추거나 Multi Atlas Textures 를 켠다
4. **못 구운 글자는 네모로 나온다.** 이것이 Static 의 대가다. 그래서 4장의 재생성 절차를 문서에 남기고, 시연 전 점검 항목에 넣는다
5. 폴백 에셋도 Static 으로 둔다(어차피 한글이 없으므로 채워 봐야 소용없다)

## 3. 작업 (통합, 에디터)

1. **Pretendard**: `Window > TextMeshPro > Font Asset Creator` 로 `Pretendard-Black.otf` 를 다시 굽는다
   - Character Set: **Custom Range** 또는 **Characters from File** — 한글 상용 2350자 + `0-9 A-Z a-z` + 문장부호(`.,!?…"'()[]<>:;-—·/%~` 등)
   - Render Mode·샘플링 포인트는 지금 에셋과 같게(30pt, `m_AtlasRenderMode: 4165`). 아틀라스는 4096×4096 유지
   - **기존 에셋 위에 Save 해서 GUID 를 유지한다**(새 파일을 만들면 씬의 모든 텍스트 참조가 끊긴다)
   - 저장 뒤 인스펙터에서 **Atlas Population Mode = Static**
2. **폴백**: `LiberationSans SDF - Fallback` 도 Static 으로. 글리프는 지금 것 그대로 둔다
3. `TMP Settings` 의 기본 폰트·폴백 목록은 **바꾸지 않는다**(지금 비어 있고, 그대로 두는 것이 안전하다)
4. 씬·프리팹은 건드리지 않는다. 폰트 에셋 GUID 가 유지되므로 연결은 그대로다

## 4. 재생성 절차 (문서에 남길 것)

새 글자가 필요해지면(예: 새 UI 문구에 특수 기호) 이렇게 한다.

1. Font Asset Creator 에서 같은 설정으로 열고 Character Set 에 그 글자를 더해 다시 굽는다
2. 같은 에셋에 Save → Static 확인
3. 커밋은 **폰트 에셋 하나만** 담는다(다른 변경과 섞지 않는다)

## 5. 확인 (통합)

1. Play 로 심문 한 번(용의자 대사·UI 문구), 수첩 열기, 현장 이동까지 돈 뒤 **`git status` 에 폰트 에셋이 없다**
2. 화면에 네모(□)로 깨지는 글자가 없다 — 특히 용의자 대사, 증거 설명, 수첩 프로필
3. 콘솔에 TMP 경고(`Character with Unicode value ... was not found`)가 나오면 그 글자를 5-4 로 모아 다시 굽는다
4. 빌드 용량·메모리는 이번 범위에서 재지 않는다(발표용)

## 6. 경계 — 하지 않는 것

- 폰트 교체·디자인 변경(Pretendard Black 그대로)
- 다른 굵기(Regular/Bold) 추가
- `TMP Settings` 의 폴백 목록 구성
- 팀원 폴더의 폰트·머티리얼
