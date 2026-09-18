# S3 검증 보고: 증거 획득 PR #199 (UNITY-42)

- 세션: `[S3 검증]`, 2026-09-18. 워크트리 `cool-diffie-de8afc`, 브랜치 `docs/s3-evidence-acquisition`(= `origin/feat/evidence-acquisition`)
- 대상: PR #199 `feat/evidence-acquisition`, head **`867800b`** (`origin/main` `b9470da` 기준). 다른 커밋은 보지 않았다
- 입력: 명세 `Docs/Specs/Evidence_Acquisition.md`(origin/main, 확정), S2 보고서 `Docs/Reviews/2026-09-18_S2_EvidenceAcquisition.md`(그 브랜치)
- 편집한 것: 이 보고서 하나. `Server/`·`Assets/` 는 F8 변이 실험 뒤 전부 `git checkout -- Server/index.js Server/lib/state.js` 로 되돌렸고, 되돌린 뒤 `git status` 에 변경 없음을 확인했다(4장)

---

## 1. 의견

**조건부 통과.** 서버·클라이언트 모두 명세 3·4장을 지키고, 새 테스트 10개는 변이 5종 중 4종을 잡았다. 결함은 낮음 2건(D1 클라이언트 안내 UI 깜빡임, D2 테스트 공백)이고 둘 다 통합을 막는 것은 아니다. D1 은 통합의 Play Mode 확인 항목(5장)으로 넘기고, 고칠지는 브레인이 정한다.

## 2. 방법

| 단계 | 내용 | 결과 |
|---|---|---|
| 범위 | `git diff --stat origin/main...HEAD` | 9개 파일, +1377 / −12. `Server/index.js`, `Server/lib/state.js`, `Server/test/{api,state}.test.js`, `Assets/Jeong/Scripts/{ChatManager,EvidencePickup,EvidenceState,EvidenceToast}.cs`, `Docs/Reviews/2026-09-18_S2_EvidenceAcquisition.md` — 지시서의 허용 범위 안 |
| 서버 테스트 | `cd Server && npm ci && npm test` | **77 통과 / 0 실패** (S2 보고와 같음) |
| 코드 읽기 | 서버 diff 전문, 새 C# 3개 전문, `ChatManager` diff, 비교 대상 `Inter_Trigger`·`PlayerController.IsBlocked`·`RoomInventoryManager.AcquireItem` | 3장 |
| 변이 실험 | 서버 코드 5종 변이 → `npm test` → 즉시 되돌림 | 4장 |
| 스크래치 확인 | 테스트가 덮지 않는 순서(획득→제출→획득 초기화→재제출)를 스크래치 스크립트로 실서버 코드에 실행 | 3장 F1, D2 |
| 배치모드 컴파일 | `Unity.exe -batchmode -quit -nographics -projectPath <이 워크트리> -logFile Logs/s3_compile.log` | 3장 F9 |

## 3. 검증 항목 (명세 9-2, 지시서 F1~F9)

| # | 항목 | 결과 | 근거 |
|---|---|---|---|
| F1 | `POST /api/chat` 거절 우선순위 `NOT_ACQUIRED → ITEM_ALREADY_USED → NO_EVIDENCE_LEFT` | **통과** | `Server/index.js:207-208` — 조건 `!acquired \|\| evidence_left<=0 \|\| reused`, 사유는 `!acquired ? NOT_ACQUIRED : reused ? ITEM_ALREADY_USED : NO_EVIDENCE_LEFT` 순. 거절 분기는 `:210` 에서 `return res.json` 하므로 `:234` 이후의 Gemini 호출·상태 갱신에 닿지 않는다. 응답의 `tension`·`questions_left`·`evidence_left` 는 `:215,222,223` 에서 읽기 전용 `state` 를 그대로 돌려준다. 테스트 `chat: 미획득 증거는 NOT_ACQUIRED 거절 …`(generate 0회, `store.get` 깊은 비교 불변, 질문·증거 수 불변)과 `chat: 거절 우선순위 …`(횟수 소진 상태에서 세 사유 순서). 스크래치로 획득 초기화 뒤 재제출도 `NOT_ACQUIRED`·상태 불변·Gemini 미호출 확인(D2 참고) |
| F2 | `GET /api/inventory` `is_acquired`·`acquired_count`, `acquire` 400/404/409/멱등, `reset` 이 용의자·지목을 안 건드림, `store.reset(suspectId)` 가 획득 유지 | **통과** | inventory `index.js:441-452`(기존 필드 spread 유지, 대소문자 무시 비교). acquire `:455-474` — 빈 문자열·null·공백 400(`:459`), DB 없음 404(`:463`), `Number(is_takeable)==0` 409(`:464`), 이미 있으면 `store.acquire` 를 부르지 않고 `already:true`(`:470-471`), DB 표기를 정본으로 저장(`:469`). reset `:478-484` 는 `store.resetAcquired()` 만 호출. `state.js:189-197` `reset(id)` 는 `...current` 뒤 `accusation`·`suspects[id]` 만 덮으므로 `acquired_item_ids` 유지. 테스트: `inventory/acquire: 400 … 멱등`, `inventory/reset: …`(DB 쿼리 수 불변·용의자 상태 깊은 비교), `reset(suspectId) 는 획득 목록을 건드리지 않는다` |
| F3 | 상태 파일 호환 | **통과** | `state.js:54-56` `normalizeRoot` — 배열 아니면 `[]`, 문자열만, 빈 문자열 제거, `Set` 으로 중복 제거. 테스트 `normalizeRoot: …` 가 필드 삭제·손상 배열·문자열 값 셋을 덮는다. 저장 뒤 재로드는 `acquire: 멱등, 저장 후 새 저장소로 복원` 이 `flush()` 후 새 저장소로 확인. `acquire`·`resetAcquired` 는 기존 `commit`(`:108-117`)을 타므로 저장 실패 시 메모리 불변 |
| F4 | `EvidencePickup` | **통과 (D1 참고)** | `IsBlocked`: `EvidencePickup.cs:98-99` 가 `PlayerController.IsBlocked`(`PlayerController.cs:27`, `isUIActive \|\| UIFocus.IsAnyOpen`)면 반환. 컨트롤러 없으면 통과(명세 4-2 그대로). 재진입: `:57` `OnEnable` 에서 `IsPlayerInsideTrigger`(`:195-204`, `Inter_Trigger.cs:92-101` 과 같은 `ClosestPoint` 판정). 중복 E: `:88` `requesting` 검사, `:108` 세팅, 콜백 `:111` 해제. 성공 뒤: `:116-117` `promptUI` 숨김·`hideWhenAcquired` 면 자기 비활성. `OnDisable` `:64` 는 `playerInside` 였을 때만 공유 `promptUI` 를 끈다(S2 보고 4장과 일치). 단, `ApplyAcquiredState` 의 else 분기 `:167` 은 `playerInside` 와 무관하게 `SetPromptVisible(playerInside)` 를 부르므로 공유 `promptUI` 를 **다른** 증거가 끌 수 있다 → D1 |
| F5 | `EvidenceState` | **통과** | `OnAcquired`: `EvidenceState.cs:277` `newlyAcquired = !data.already`, `:296-299` 에서만 `RaiseAcquired`·브리지. `Refresh` 겹침: `:156-160` 진행 중이면 `refreshQueued`, `:242-246` 끝난 뒤 한 번 더. 재시도: `:235-240` 첫 실패(`!IsReady`)에 `retryScheduled` 로 1회만, `:249-257` 5초 뒤 `IsReady` 아니면 `Refresh`. 브리지: `:413-425` `FindObjectOfType<RoomInventoryManager>(true)` null 이면 반환, 호출은 try/catch. `RoomInventoryManager.AcquireItem`(`Assets/Sleepyeon/SourceCode/RoomInventoryManager.cs:218-225`)은 빈 문자열·중복을 스스로 거르고 `RefreshAllRooms` 만 부른다. `Instance` 중복: `:102-107` 두 번째는 경고 후 `enabled=false`(`Start` 가 돌지 않아 `Refresh` 도 없음), `:113` `OnDestroy` 는 자기일 때만 null. 이벤트 발행은 `GetInvocationList` 스냅샷 + 구독자별 try/catch(`:389-409`)라 핸들러 안에서 구독 해제해도 안전 |
| F6 | `EvidenceToast` | **통과** | `pickupRoot` 폴백: `EvidenceToast.cs:156-158` null 이면 `FindObjectsOfType<EvidencePickup>(true)`. `hideWhenAcquired=false` 인 증거: `:164` `shouldBeActive = !(acquired && HideWhenAcquired)` 라 끄지 않는다. 겹침: `:113-117` 진행 중 코루틴 정지 후 `:119-124` 새로 시작. `OnDisable` 에서 코루틴 정지·구독 해제(`:42-50`). 참고: 미획득 증거를 누가 어떤 이유로 꺼 두었든 `OnChanged` 때 켠다(`:165-167`) — 명세 4-3 "획득 여부에 맞춰 활성/비활성" 그대로이며 결함은 아니다 |
| F7 | `ChatManager` 기존 거절 경로 불변 | **통과** | diff 전문은 아래. 바뀐 것은 상수 1줄, DTO 주석 1줄, 문구 선택식 3줄. `rejectReason` 이 `ITEM_ALREADY_USED` 면 이전과 같은 `ItemAlreadyUsedMessage`, 그 외(`NO_EVIDENCE_LEFT` 포함)는 이전과 같은 `NoEvidenceLeftMessage`. 그 뒤 `ApplySessionCounters`·`ClearSelectedItem`·`ShowGuidance`·`RaiseResponseReceived`(`ChatManager.cs:538-551`)는 손대지 않았다 |
| F8 | 새 테스트 10개 실효성 | **통과 (D2 참고)** | 변이 5종 중 4종에서 최소 1개씩 실패(4장). 살아남은 1종(`NOT_ACQUIRED`↔`ITEM_ALREADY_USED` 순서 교환)은 테스트 공백 → D2 |
| F9 | 배치모드 컴파일 독립 재현 | **통과** | 종료 코드 0, `error CS` 0, `Assembly-CSharp.dll` 빌드 성공. 상세 4-2 |

### F7 `git diff origin/main -- Assets/Jeong/Scripts/ChatManager.cs` 전문

```diff
diff --git a/Assets/Jeong/Scripts/ChatManager.cs b/Assets/Jeong/Scripts/ChatManager.cs
index 5da14bb..43785c9 100644
--- a/Assets/Jeong/Scripts/ChatManager.cs
+++ b/Assets/Jeong/Scripts/ChatManager.cs
@@ -39,6 +39,7 @@ public class ChatManager : MonoBehaviour
     private const string NoSessionsMessage = "이 용의자는 더 이상 심문할 수 없습니다.";
     private const string NoEvidenceLeftMessage = "지금은 증거를 더 제시할 수 없습니다.";
     private const string ItemAlreadyUsedMessage = "이미 제시한 증거입니다.";
+    private const string NotAcquiredMessage = "아직 확보하지 못한 증거입니다.";
     private const string NetworkErrorMessage = "미안해요. 지금은 대답할 수 없을거 같아요.";
 
     // 감정 애니메이션을 적용할 용의자. BindSuspect 로만 바뀐다.
@@ -204,7 +205,7 @@ public class ChatManager : MonoBehaviour
         public int evidence_left;
         public bool session_active;
         public bool evidenceRejected;
-        public string rejectReason;   // "NO_EVIDENCE_LEFT" | "ITEM_ALREADY_USED"
+        public string rejectReason;   // "NOT_ACQUIRED" | "ITEM_ALREADY_USED" | "NO_EVIDENCE_LEFT"
         public int pressure;
         public int evidenceDelta;
         public bool leaked;
@@ -527,7 +528,10 @@ public class ChatManager : MonoBehaviour
         // 용의자 대사가 아니므로 말풍선·기록·감정 애니메이션을 만들지 않는다.
         if (data.evidenceRejected)
         {
-            string rejectMessage = data.rejectReason == "ITEM_ALREADY_USED" ? ItemAlreadyUsedMessage : NoEvidenceLeftMessage;
+            // NOT_ACQUIRED(현장에서 얻지 않은 증거, Docs/Specs/Evidence_Acquisition.md 4-4)도 같은 흐름: 안내창만, 말풍선 없음, 첨부 해제
+            string rejectMessage = data.rejectReason == "NOT_ACQUIRED" ? NotAcquiredMessage
+                : data.rejectReason == "ITEM_ALREADY_USED" ? ItemAlreadyUsedMessage
+                : NoEvidenceLeftMessage;
             Debug.Log($"<color=#FF9900><b>[증거 거절]</b></color> suspect_id={requestSuspectId} | item_id={payload.item_id} | reason={data.rejectReason}");
 
             // 남은 질문 수는 줄지 않았다. 서버가 준 값을 그대로 반영한다.
```

## 4. 변이 실험·컴파일

### 4-1. 변이 (F8)

각 변이는 `perl -pi` 로 한 줄만 바꾸고 `npm test` 뒤 `git checkout -- Server/index.js Server/lib/state.js` 로 되돌렸다. 매번 되돌린 뒤 `git status --short` 에 두 파일이 없음을 확인했고, 마지막에 다시 77 통과를 확인했다.

| # | 변이 | 위치 | 결과 | 떨어진 테스트 |
|---|---|---|---|---|
| M1 | 사유 순서를 `NO_EVIDENCE_LEFT` 최우선으로 | `index.js:208` | **잡힘** 75/2 | `chat: 거절 우선순위 …`, `chat: 증거 등급 반영 …` |
| M1b | `NOT_ACQUIRED` 와 `ITEM_ALREADY_USED` 순서 교환 | `index.js:208` | **살아남음** 77/0 | 없음 → D2 |
| M2 | `acquire` 멱등 검사 삭제 | `state.js:215` | **잡힘** 76/1 | `acquire: 멱등, 저장 후 새 저장소로 복원 …` |
| M3 | `is_acquired` 를 항상 1 | `index.js:450` | **잡힘** 75/2 | `inventory: 항목마다 is_acquired …`, `inventory/reset: …` |
| M4 | 거절 조건에서 `!acquired` 삭제 | `index.js:207` | **잡힘** 76/1 | `chat: 미획득 증거는 NOT_ACQUIRED 거절 …` |

### 4-2. 배치모드 컴파일 (F9)

| 항목 | 값 |
|---|---|
| 명령 | `"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -nographics -projectPath <이 워크트리> -logFile <이 워크트리>\Logs\s3_compile.log` |
| 종료 코드 | 0. 로그에 `Tundra build success`(`Assembly-CSharp.dll` 생성), `Batchmode quit successfully invoked - shutting down!`, `Exiting batchmode successfully now!` |
| `error CS` | **0** (`grep -c "error CS"`) |
| `warning CS` | 0 |
| 에디터가 바꾼 것 | `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 수정 → `git checkout --` 로 되돌림. 새 스크립트 3개의 `.meta` 가 untracked 로 생김 → 이 세션은 `.meta` 를 지우거나 커밋하지 않는다(7장). S2 보고 3장과 같은 현상 |

## 5. 결함

| # | 심각도 | 파일:줄 | 내용 | 의견 |
|---|---|---|---|---|
| D1 | 낮음 | `Assets/Jeong/Scripts/EvidencePickup.cs:167` (같은 경로 `:156`) | `ApplyAcquiredState` 의 "미획득" 분기가 `SetPromptVisible(playerInside)` 를 호출한다. `OnChanged` 는 구독한 **모든** 증거에 오므로, 플레이어가 증거 A 의 트리거 안에 있을 때 다른 증거 B(`playerInside=false`)가 공유 `promptUI` 를 끈다. 핸들러 순서가 구독 순서라 A 가 먼저 구독됐으면 안내가 꺼진 채 남고, 트리거를 나갔다 들어와야 돌아온다. 같은 일이 `EvidenceToast.SyncPickups` 가 증거를 다시 켤 때(`OnEnable` → `:58`)도 난다. `OnDisable`(`:64`)은 이 함정을 피했는데 이 두 곳은 놓쳤다 | 실제로 드러나는 때는 플레이어가 트리거 안에 서 있는 동안 `Refresh`·`ResetAll`·초기화 동기화가 일어날 때뿐이라(획득 직후의 `OnChanged` 는 어차피 안내를 끄는 게 맞다) 낮음. 고친다면 `:156`·`:167` 을 `if (playerInside) SetPromptVisible(true)` 로(끄는 쪽은 `OnTriggerExit`·`OnDisable`·획득 분기가 이미 맡는다). 통합의 Play Mode 항목으로도 넘긴다(6장 3번) |
| D2 | 낮음 | `Server/test/api.test.js` `chat: 거절 우선순위 …` | `NOT_ACQUIRED` 가 `ITEM_ALREADY_USED` 보다 앞이라는 것을 테스트가 구분하지 못한다(M1b 생존). 두 조건이 동시에 참인 상황은 "획득 → 제출 → `POST /api/inventory/reset` → 같은 증거 재제출"뿐인데 테스트에 없다. 코드는 그 순서에서 `NOT_ACQUIRED` 를 돌려준다(스크래치로 확인: 사유 `NOT_ACQUIRED`, 고정 문구, `questions_left` 불변, 용의자 상태 깊은 비교 동일, Gemini 미호출) | 코드 결함이 아니라 테스트 공백. 다음에 `api.test.js` 를 만질 때 위 순서 한 건을 추가하면 M1b 도 잡힌다 |

결함 없음으로 본 것(참고): `NO_QUESTIONS_LEFT` 409(`index.js:194`)가 증거 거절보다 앞선다 — 기존 순서이고 명세가 "한 조건 추가"라고만 적었으므로 그대로 둔 것이 맞다. `IsPlayerInsideTrigger` 의 `ClosestPoint` 는 볼록 콜라이더 전제인데 `Inter_Trigger` 와 같은 전제이고 주석에 적혀 있다. 클라이언트 안내 문구("아직 확보하지 못한 증거입니다.")와 서버 고정 문구("그 증거는 아직 확보하지 못했습니다.")가 다른데 명세 4-4 가 클라이언트 상수를 따로 정했으므로 의도된 것이다. `EvidenceItem` 은 최상위 public 클래스인데 `Assets/` 전체에 같은 이름이 없다.

## 6. 통합 세션이 Play Mode·실서버에서 볼 것

1. 실서버 배포 뒤 `curl <서버>/api/inventory` 에 `is_acquired`·`acquired_count` 가 붙는지, 기존 `ItemInventoryManager`(한지호)가 여전히 23개를 채우는지(필드 추가만이라 깨지지 않아야 한다)
2. `curl -X POST <서버>/api/inventory/acquire -d '{"item_id":"dress"}'` 두 번 → 두 번째 `already:true`. 실제 DB 의 `item_id` 대소문자 표기가 응답 `item_id` 로 돌아오는지
3. **D1 확인**: 큐브 A 트리거 안에 서서 안내가 보이는 상태에서 `curl -X POST <서버>/api/inventory/reset` 뒤 Field 를 나갔다 재진입(또는 `EvidenceState.Refresh()`) → 안내가 꺼지면 D1 재현. 판정은 브레인
4. 심문에서 얻지 않은 증거 제출 → 안내창 "아직 확보하지 못한 증거입니다.", 말풍선 없음, 첨부 해제, 질문 수 불변(콘솔 `[증거 거절] … reason=NOT_ACQUIRED`)
5. 획득 → 제출 → `inventory/reset` → 같은 증거 재제출이 안내창 `NOT_ACQUIRED` 로 나오는지(D2 의 실측)
6. `.meta` 3개는 에디터가 만들어 커밋한다(S2 도 이 세션도 커밋하지 않았다)

## 7. 이 세션의 git 상태

- 편집·커밋: 이 보고서만
- 되돌림: F8 변이 5회 모두 `git checkout -- Server/index.js Server/lib/state.js` (4-1)
- 커밋하지 않은 것: 배치모드 컴파일이 만든 untracked `Assets/Jeong/Scripts/{EvidencePickup,EvidenceState,EvidenceToast}.cs.meta` 와 에디터가 만든 설정 변경(4-2 에 목록). 이 세션은 `.meta` 를 커밋하지 않고, 워크트리 정리 때 함께 지워진다
