using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;
using UnityEngine.UI; //자동스크롤
using TMPro;

public class ChatManager : MonoBehaviour
{
    [Header("UI 연결")]
    public GameObject playerMessagePrefab;  // 수사관 말풍선 프리팹
    public GameObject aiMessagePrefab;      // 박미녀 말풍선 프리팹
    [Tooltip("선택: 시스템 알림 말풍선(가운데·작은 회색 글, 초상화 없음). 비어 있으면 aiMessagePrefab 을 쓴다")]
    public GameObject systemMessagePrefab;
    public Transform content;
    public TMP_InputField inputField;       // 유저 텍스트 입력창
    public ScrollRect scrollRect;           //최하단 스크롤로 자동

    // 🟢 [신규 추가] 아이템 첨부 상태 표시용 UI (선택사항 - 인스펙터에서 연결)
    [Header("아이템 첨부 연동")]
    public TextMeshProUGUI attachedItemText; // 예: "증거: 소화기" 표시용 텍스트 (증거 칩)

    // 메신저형 머리줄 (Docs/Specs/Chat_UI_Messenger.md 4-4). 모두 선택. 비어 있으면 아무것도 하지 않는다
    [Header("머리줄")]
    public Image headerAvatar;
    public TMP_Text headerName;
    [Tooltip("\"{라운드}라운드 · 남은 질문 {n}\"")]
    public TMP_Text headerSub;

    // 비밀 누설 연출 (Docs/Specs/Leak_Cue.md 3). 서버가 leaked 를 보낸 턴, 앉아 있는 용의자의 답 말풍선 뒤에 낸다
    [Header("비밀 누설")]
    [Tooltip("누설 턴에 답 말풍선 아래 남기는 안내 한 줄 (⚠ 확인 필요). 시스템 말풍선으로 낸다. 비우면 안내 없이 Inter_UI 연출만")]
    public string leakNoticeText = "— 무언가 숨기던 것을 흘린 것 같다 —";

    // 채팅 효과음 (Docs/Specs/Chat_Sfx.md 2). 둘 다 선택. 비면 소리 없음
    [Header("효과음")]
    [Tooltip("플레이어 질문 말풍선이 뜰 때 한 번. 비우면 소리 없음. 대화 복원에는 울리지 않는다")]
    [SerializeField] private AudioClip sendClip;
    [Tooltip("용의자 답이 말풍선에 채워질 때 한 번(서버 응답). 비우면 소리 없음. 대화 복원·증거 거절·통신 실패·타임아웃에는 울리지 않는다")]
    [SerializeField] private AudioClip replyClip;

    [Header("용의자 연동")]
    // 초기 바인딩 용도로만 쓴다. 비어 있으면 아무것도 하지 않는다 (씬 탐색 폴백 없음).
    // 실제 바인딩은 SuspectEntrance 가 입장할 때 BindSuspect(this) 로 알려 준다.
    public SuspectEntrance suspectEntrance;
    public Inter_UI interrogationUI;

    [Header("서버")]
    [SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000";
    [Tooltip("채팅 요청(/api/chat) 타임아웃(초). 넘으면 통신 실패로 처리해 돌려보내기 탈출구(명세 4-5 5)가 동작한다. 0 이하면 타임아웃 없음")]
    [SerializeField] private int chatRequestTimeoutSeconds = 45;
    private const string ChatEndpoint = "/api/chat";
    private const string ResetTensionEndpoint = "/api/reset-tension";
    private const string StartSessionEndpoint = "/api/interrogation/start";
    private const string SuspectsEndpoint = "/api/suspects";

    // Resources 아래 초상화 폴더. <폴더>/<suspect_id> 로 찾는다 (수첩 SuspectNotebookTab 과 같은 경로)
    private const string PortraitResourceFolder = "SuspectPortraits";

    // 서버가 초기화 시 되돌리는 긴장도 값 (Server/index.js /api/reset-tension 과 동일)
    private const int DefaultTension = 10;

    // 서버가 거절했을 때 보여 줄 안내 문구. 용의자 대사가 아니므로 대화 기록에 남기지 않는다.
    private const string NoQuestionsMessage = "더 물어볼 수 없습니다.";
    // 라운드제 (Docs/Specs/Interrogation_Rounds.md 4-2). 용의자 질문이 0 일 때 phase 별 잠금 문구
    private const string RoundQuestionsUsedMessage = "이번 라운드에 이 용의자에게 할 질문을 모두 썼습니다. 다른 용의자를 심문하세요.";
    private const string BreakMessage = "쉬는 시간입니다. 심문을 닫고 대화 기록을 정리하세요.";
    private const string FinalMessage = "심문이 모두 끝났습니다. 진범을 지목하세요.";
    // 4-5 3: 8회째 답을 받은 뒤 자동 돌려보내기 안내
    private const string InterrogationDoneMessage = "심문을 마쳤습니다. 용의자를 돌려보냅니다.";
    private const string NoEvidenceLeftMessage = "지금은 증거를 더 제시할 수 없습니다.";
    private const string ItemAlreadyUsedMessage = "이미 제시한 증거입니다.";
    private const string NotAcquiredMessage = "아직 확보하지 못한 증거입니다.";
    private const string NetworkErrorMessage = "미안해요. 지금은 대답할 수 없을거 같아요.";
    // 채팅 요청 타임아웃 안내 (S3 F1). 용의자 대사가 아니므로 시스템 안내로 보여 준다
    private const string ChatTimeoutMessage = "서버 응답이 없습니다. 다시 질문하거나 돌려보낼 수 있습니다.";

    // 감정 애니메이션을 적용할 용의자. BindSuspect 로만 바뀐다.
    private SuspectEntrance boundSuspect;

    // boundSuspect 의 Animator 캐시. BindSuspect 안에서만 갱신한다.
    private Animator suspectAnimator;
    private bool isProcessing = false; // 중복 전송 방지 플래그

    // 현재 바인딩된 용의자 (없으면 null). 읽기 전용.
    public SuspectEntrance BoundSuspect => boundSuspect;

    // 말하기 상태 해제 코루틴 핸들 (문자열 StopCoroutine 은 IEnumerator 코루틴을 멈추지 못하므로 핸들로 관리)
    private Coroutine talkingResetRoutine;

    // 현재 응답을 기다리는 "음. . ." 말풍선. ResetConversation 시 함께 제거된다.
    private GameObject pendingBubble;

    // 🟣 [신규 추가] 현재 심문 중인 용의자 ID
    public string currentSuspectId = "beautiful";

    // ---------------------------------------------------------------
    // 심문 세션 상태 (심문 엔진 v2)
    // 남은 질문·증거는 서버 응답 값을 그대로 보관한다. 클라이언트가 따로 세지 않는다.
    // -1 은 "아직 서버에서 받지 못함" 을 뜻한다.
    // ---------------------------------------------------------------
    private int questionsLeft = -1;
    private int evidenceLeft = -1;

    // 입력 잠금 상태. Inter_UI 의 잠금과 같이 움직인다.
    // 엔터 전송 스크립트(InputFieldEnterSubmit)는 버튼의 interactable 을 보지 않고 onClick 을 그대로 부르므로
    // OnClickSend 에서 이 값으로 한 번 더 막는다.
    private bool inputLocked;
    private string inputLockReason = "";

    // 세션 시작 요청 코루틴 핸들. null 이 아니면 요청이 진행 중이다 (중복 요청 방지)
    private Coroutine beginSessionRoutine;

    // 서버가 알려 준 남은 질문·증거 수. 받기 전에는 -1
    public int QuestionsLeft => questionsLeft;
    public int EvidenceLeft => evidenceLeft;

    // 입력이 잠겨 있는지 (남은 질문 소진, 쉬는 시간 등)
    public bool IsInputLocked => inputLocked;

    // 채팅 응답을 기다리는 중인지
    public bool IsProcessing => isProcessing;

    /// <summary>
    /// 마지막 서버 요청(채팅·심문 시작)이 통신 실패였는지. 성공·409 응답을 받으면 false.
    /// 서버 장애 때 돌려보내기 막기를 풀어 시연 중 갇히지 않게 하는 탈출구에 쓴다 (명세 4-5 5).
    /// </summary>
    public bool LastRequestFailed { get; private set; }

    // 시스템 안내 말풍선 (안내 영역이 없을 때 대체). 연속 안내가 쌓이지 않게 하나를 다시 쓴다
    private GameObject systemNoticeBubble;

    // suspect_id → 초상화. 없는 것도 null 로 넣어 두어 Resources.Load 를 반복하지 않는다
    private readonly Dictionary<string, Sprite> portraitCache = new Dictionary<string, Sprite>();

    // suspect_id → 표시 이름. GET /api/suspects 의 name (용의자 선택 창·수첩 용의자 탭과 같은 출처). 머리줄 이름칸이 있을 때만 받는다
    private readonly Dictionary<string, string> suspectNames = new Dictionary<string, string>();
    private Coroutine fetchNamesRoutine;

    // 증거 칩 버튼. attachedItemText 자신이나 바로 위 부모의 Button. 없으면 null (옛 화면)
    private Button attachedItemChip;

    // ---------------------------------------------------------------
    // 로컬 대화 기록 (세션 내 메모리에만 보관. 씬 재시작 시 유지하지 않음)
    // ---------------------------------------------------------------
    private class ChatHistoryEntry
    {
        public bool isPlayer;
        public string text;

        public ChatHistoryEntry(bool isPlayer, string text)
        {
            this.isPlayer = isPlayer;
            this.text = text;
        }
    }

    private readonly Dictionary<string, List<ChatHistoryEntry>> historyBySuspect
        = new Dictionary<string, List<ChatHistoryEntry>>();

    // caseResolved 이벤트를 용의자별로 1회만 발행하기 위한 집합
    private readonly HashSet<string> resolvedSuspects = new HashSet<string>();

    // ---------------------------------------------------------------
    // 이벤트 (UI 연출은 구독 측 책임. 여기서는 발행과 Debug.Log 만 한다)
    // ---------------------------------------------------------------
    // (suspect_id, 응답). 파싱에 성공한 모든 응답에서 발행. 화면 표시 여부와 무관.
    public event System.Action<string, ServerResponse> OnResponseReceived;

    // (suspect_id). caseResolved 가 처음 true 가 된 응답에서 용의자별 1회.
    public event System.Action<string> OnCaseResolved;

    // (suspect_id, item_id, evidenceValid). is_item 요청의 응답에서만.
    public event System.Action<string, string, bool> OnEvidenceJudged;

    // (suspect_id). 서버 긴장도 초기화 성공 후 로컬 정리까지 끝난 뒤 발행. 디버그 전용 (ResetTension).
    public event System.Action<string> OnTensionReset;

    // (suspect_id). 누설 연출을 낸 턴에만 (앉아 있는 지금 용의자의 답, Docs/Specs/Leak_Cue.md 3).
    // 늦게 온 다른 용의자의 누설까지 보려면 OnResponseReceived 의 data.leaked 를 본다.
    public event System.Action<string> OnLeak;

    // 다른 스크립트에서 호출하여 현재 용의자를 변경한다.
    // 다른 ID 로 바뀌면 화면 말풍선을 비우고 새 용의자의 로컬 기록을 복원한다. 같은 ID 면 아무것도 하지 않는다.
    // 대화 기록은 전송/수신 시점에 이미 용의자별로 저장되므로 전환 시 별도 스냅샷은 필요 없다.
    public void SetCurrentSuspect(string suspectId)
    {
        if (string.IsNullOrEmpty(suspectId)) return;
        if (suspectId == currentSuspectId) return;

        string previousId = currentSuspectId;
        currentSuspectId = suspectId;

        ResetConversation();
        RestoreConversation(currentSuspectId);

        // 이전 용의자의 남은 질문·증거 표시와 입력 잠금을 지운다. 새 값은 BeginSession 응답에서 받는다.
        questionsLeft = -1;
        evidenceLeft = -1;
        ApplyInputLock(false, "");
        EnsureInterrogationUI();
        if (interrogationUI != null) interrogationUI.UpdateSessionInfo(questionsLeft, evidenceLeft);
        RefreshHeader();
        FetchSuspectNamesIfNeeded();

        Debug.Log($"<color=cyan>[ChatManager]</color> 용의자 전환: {previousId} -> {currentSuspectId} (복원된 기록 {GetHistoryCount(currentSuspectId)}건)");
    }

    // 화면 말풍선 제거 + 첨부 해제 + 대기 말풍선 정리. 로컬 기록은 지우지 않는다.
    public void ResetConversation()
    {
        pendingBubble = null;
        ClearSelectedItem();
        DestroyAllBubbles();
    }

    // 해당 용의자의 로컬 기록 삭제. null 이면 전체 삭제.
    // caseResolved 1회 발행 플래그도 함께 초기화한다 (서버 tension 리셋 후 다시 심문하는 경우를 위해).
    public void ClearHistory(string suspectId)
    {
        if (suspectId == null)
        {
            historyBySuspect.Clear();
            resolvedSuspects.Clear();
            Debug.Log("<color=cyan>[ChatManager]</color> 전체 대화 기록 삭제");
            return;
        }

        historyBySuspect.Remove(suspectId);
        resolvedSuspects.Remove(suspectId);
        Debug.Log($"<color=cyan>[ChatManager]</color> 대화 기록 삭제: {suspectId}");
    }

    // 🟢 [신규 추가] 현재 첨부된 아이템 상태 저장 변수
    private string selectedItemId = "";
    private string selectedItemName = "";
    private bool hasSelectedItem = false;

    // 백엔드로 보낼 요청 데이터 구조
    [System.Serializable]
    public class ChatRequestPayload
    {
        public string message;
        public bool is_item;
        public string item_id;
        public string suspect_id;
    }

    // 서버 응답 구조 매핑
    [System.Serializable]
    public class ServerResponse
    {
        public string suspect_id;
        public string response;
        public string emotion; // "normal", "smirk", "sad", "nervous", "angry", "panic"
        public int tension;
        public int tensionDelta;
        public int bpm;
        public bool evidenceValid;
        public bool deceptive;
        public bool caseResolved;
        public bool isRetried;

        // 심문 엔진 v2 추가 필드 (JsonUtility 는 없는 키를 기본값으로 둔다)
        public int questions_left;
        public int evidence_left;
        public bool session_active;
        public bool evidenceRejected;
        public string rejectReason;   // "NOT_ACQUIRED" | "ITEM_ALREADY_USED" | "NO_EVIDENCE_LEFT"
        public int pressure;
        public int evidenceDelta;
        public bool leaked;

        // 라운드제 추가 필드 (Docs/Specs/Interrogation_Rounds.md 3-4)
        public int round;
        public string phase;          // "interrogating" | "break" | "final"
        public int round_questions_left;
        public bool round_ended;
    }

    // 긴장도 초기화 요청 (POST /api/reset-tension). ChatRequestPayload 와 분리해 둔다.
    [System.Serializable]
    private class ResetTensionPayload
    {
        public string suspect_id;
    }

    // 긴장도 초기화 응답. tensions 필드는 객체라 JsonUtility 로 파싱하지 않는다.
    [System.Serializable]
    private class ResetTensionResponse
    {
        public bool success;
        public string message;
    }

    // 세션 시작 요청 (POST /api/interrogation/start)
    [System.Serializable]
    private class StartSessionPayload
    {
        public string suspect_id;
    }

    // 세션 상태 응답. /api/interrogation/start 와 /api/reset-tension 이 같은 모양(summarizeState)을 돌려준다.
    [System.Serializable]
    private class InterrogationStateResponse
    {
        public bool success;
        public bool resumed;
        public string message;
        public string suspect_id;
        public int sessions_used;
        public int sessions_left;
        public bool session_active;
        public int questions_left;
        public int evidence_left;
        public int tension;
        public int bpm;
        public int round;
        public string phase;
        public string locked_suspect_id;
    }

    // 에러 응답. 서버의 전역 에러 핸들러가 status 와 함께 code·message 를 그대로 내려준다.
    [System.Serializable]
    private class ApiErrorResponse
    {
        public bool success;
        public string code;      // "NO_QUESTIONS_LEFT" | "SUSPECT_LOCKED" | ...
        public string message;
        public string phase;     // NO_QUESTIONS_LEFT·SUSPECT_LOCKED 의 extra
        public int round;
        public string locked_suspect_id;
        public int questions_left;
    }

    // 용의자 목록 (GET /api/suspects). 머리줄 표시 이름만 쓴다
    [System.Serializable]
    private class SuspectNameRow
    {
        public string suspect_id;
        public string name;
    }

    [System.Serializable]
    private class SuspectNamesResponse
    {
        public bool success;
        public List<SuspectNameRow> suspects;
    }

    private void Awake()
    {
        // 인스펙터에 초기 바인딩 대상이 있을 때만 바인딩한다. 씬에서 임의의 SuspectEntrance 를 찾지 않는다.
        if (suspectEntrance != null)
        {
            BindSuspect(suspectEntrance);
        }

        WireAttachedItemChip();
        ClearSelectedItem(); // 초기화
        if (interrogationUI == null) interrogationUI = FindObjectOfType<Inter_UI>();
    }

    private void Start()
    {
        RefreshHeader();
        FetchSuspectNamesIfNeeded();
    }

    private void OnDisable()
    {
        // 꺼지면 코루틴이 멈추므로 핸들을 지워 다음에 다시 받을 수 있게 한다
        fetchNamesRoutine = null;
    }

    // 감정 애니메이션을 적용할 용의자를 지정한다. null 이면 바인딩 해제.
    // 같은 SuspectEntrance 를 다시 넘기면 아무것도 하지 않는다.
    // 바인딩이 바뀔 때 이전 애니메이터의 IsTalking 을 false 로 내리고 EmotionIndex 를 0 으로 되돌리며, 진행 중인 ResetTalkingState 코루틴을 멈춘다.
    // 입장 시 SuspectEntrance.TriggerWalkToChair 가, 퇴장 완료 시 SuspectEntrance.LeaveChairRoutine 이 호출한다.
    public void BindSuspect(SuspectEntrance entrance)
    {
        if (entrance == boundSuspect) return;

        // 이전 용의자의 말하기 상태 정리
        if (talkingResetRoutine != null)
        {
            StopCoroutine(talkingResetRoutine);
            talkingResetRoutine = null;
        }
        if (suspectAnimator != null)
        {
            suspectAnimator.SetBool("IsTalking", false);
            suspectAnimator.SetFloat("EmotionIndex", 0f);
        }

        string previousName = boundSuspect != null ? boundSuspect.SuspectId : "없음";

        boundSuspect = entrance;
        suspectAnimator = entrance != null ? entrance.GetComponent<Animator>() : null;

        if (entrance == null)
        {
            Debug.Log($"<color=cyan>[ChatManager]</color> 용의자 바인딩 해제: {previousName}");
            return;
        }

        if (suspectAnimator == null)
        {
            // 바인딩은 유지하되 애니메이션은 건너뛴다. 경고는 바인딩 시 1회만 남긴다.
            Debug.LogWarning($"[ChatManager] 바인딩된 용의자 '{entrance.SuspectId}' ({entrance.gameObject.name}) 에 Animator 가 없어 감정 애니메이션을 건너뜁니다.");
        }

        Debug.Log($"<color=cyan>[ChatManager]</color> 용의자 바인딩: {previousName} -> {entrance.SuspectId} ({entrance.gameObject.name})");
    }

    // 🕵️‍♂️ [1] 텍스트 전송 버튼 연결 함수
    public void OnClickSend()
    {
        if (isProcessing) return;

        // 서버가 더 받지 않는 상태. 요청을 보내지 않고 안내만 다시 보여 준다.
        if (inputLocked)
        {
            ShowGuidance(null, string.IsNullOrEmpty(inputLockReason) ? NoQuestionsMessage : inputLockReason, true);
            return;
        }

        if (inputField == null) return;

        string userText = inputField.text.Trim();
        if (string.IsNullOrEmpty(userText)) return;

        string displayMessage = "";
        string promptForLLM = "";
        ChatRequestPayload payload;

        // 🟡 [기능 변경] 첨부된 아이템이 있는지에 따라 전송 payload 및 말풍선 분기
        if (hasSelectedItem)
        {
            // 1. 아이템이 첨부된 경우 (물증 제시 + 유저 추리 조합)
            displayMessage = $"[증거 제시: {selectedItemName}]\n\"{userText}\"";
            promptForLLM = $"[시스템: 플레이어가 '{selectedItemName}'(ID: {selectedItemId}) 증거를 제시하며 다음과 같이 말했습니다.]\n{userText}";

            payload = new ChatRequestPayload
            {
                message = promptForLLM,
                is_item = true,
                item_id = selectedItemId
            };
        }
        else
        {
            // 2. 일반 텍스트 대화인 경우
            displayMessage = userText;
            promptForLLM = userText;

            payload = new ChatRequestPayload
            {
                message = promptForLLM,
                is_item = false,
                item_id = ""
            };
        }

        // 🟣 [신규 추가] 현재 활성 용의자 ID를 payload에 포함
        payload.suspect_id = currentSuspectId;

        // 플레이어 말풍선 생성 및 입력창 초기화. 화면에 표시한 문구 그대로 로컬 기록에 남긴다.
        CreateMessage(playerMessagePrefab, displayMessage);
        Sfx.Play(sendClip);
        AppendHistory(currentSuspectId, true, displayMessage);
        inputField.text = "";

        // 서버 전송 코루틴 시작
        StartCoroutine(SendRequestWithHumanDelay(payload));

        // 🟢 [신규 추가] 전송 후 첨부되었던 아이템 상태 초기화
        ClearSelectedItem();
    }

    // 🟢 [신규 추가] 유니티 Button OnClick 이벤트 등록 전용 (인자 1개)
    // 아이템 버튼 클릭 시 즉시 전송하지 않고 "첨부(선택)" 상태로 만듭니다.
    public void OnClickSelectItemByName(string itemName)
    {
        string defaultItemId = itemName.Replace(" ", "_").ToLower();
        SelectItemForAttack(itemName, defaultItemId);
    }

    // 🟢 [신규 추가] 아이템 선택/해제 토글 로직
    public void SelectItemForAttack(string itemName, string itemId)
    {
        // 이미 같은 아이템이 선택되어 있으면 클릭 시 선택 해제
        if (hasSelectedItem && selectedItemId == itemId)
        {
            ClearSelectedItem();
            Debug.Log($"<color=yellow>[아이템 해제]</color> {itemName} 첨부 취소");
            return;
        }

        // 아이템 선택(첨부)
        selectedItemName = itemName;
        selectedItemId = itemId;
        hasSelectedItem = true;

        if (attachedItemText != null)
        {
            attachedItemText.gameObject.SetActive(true);
            attachedItemText.text = $"증거: {itemName}";
        }
        SetAttachedItemChipVisible(true);

        Debug.Log($"<color=cyan>[아이템 첨부]</color> {itemName} (ID: {itemId}) 선택됨");
    }

    // 🟢 [신규 추가] 첨부된 아이템 선택 해제 헬퍼 함수
    public void ClearSelectedItem()
    {
        selectedItemName = "";
        selectedItemId = "";
        hasSelectedItem = false;

        if (attachedItemText != null)
        {
            attachedItemText.text = "";
            attachedItemText.gameObject.SetActive(false);
        }
        SetAttachedItemChipVisible(false);

        // 인벤토리 슬롯의 선택 표시·안내 상자도 함께 푼다 — 남아 있으면 다음 슬롯이 "중복 선택 불가" 가 된다 (QA_Fix_Flow_Ending.md 5장)
        ItemSlot.ClearSelection();
    }

    // 증거 칩: attachedItemText 자신이나 바로 위 부모에 Button 이 있으면 누를 때 첨부를 푼다 (명세 4-5).
    // 더 위로는 찾지 않는다 — 옛 화면(부모 NoticeBox 에 Button 없음)에서 상관없는 버튼에 붙지 않게
    private void WireAttachedItemChip()
    {
        if (attachedItemChip != null || attachedItemText == null) return;

        attachedItemChip = attachedItemText.GetComponent<Button>();
        if (attachedItemChip == null && attachedItemText.transform.parent != null)
        {
            attachedItemChip = attachedItemText.transform.parent.GetComponent<Button>();
        }
        if (attachedItemChip != null) attachedItemChip.onClick.AddListener(ClearSelectedItem);
    }

    // 칩 버튼이 문구의 부모이면 문구와 함께 켜고 끈다 — 첨부가 없을 때 빈 알약이 남지 않게.
    // 문구 자신이 버튼이면 위에서 문구와 함께 이미 켜고 껐다
    private void SetAttachedItemChipVisible(bool visible)
    {
        if (attachedItemChip == null || attachedItemText == null || attachedItemChip.gameObject == attachedItemText.gameObject) return;
        if (attachedItemChip.gameObject.activeSelf != visible) attachedItemChip.gameObject.SetActive(visible);
    }

    // 🌐 [2] 서버 통신 처리 메인 코루틴 (공통 처리)
    private IEnumerator SendRequestWithHumanDelay(ChatRequestPayload payload)
    {
        isProcessing = true;

        yield return new WaitForSeconds(0.5f);

        // 대기 중 용의자가 바뀌었으면 대기 말풍선을 화면에 만들지 않는다.
        GameObject bubble = null;
        if (payload.suspect_id == currentSuspectId)
        {
            bubble = CreateMessage(aiMessagePrefab, "음. . .", LoadPortrait(payload.suspect_id));
            pendingBubble = bubble;
        }

        string url = serverBaseUrl.TrimEnd('/') + ChatEndpoint;

        // JSON 직렬화
        string json = JsonUtility.ToJson(payload);
        Debug.Log($"[심문 요청] suspect_id={payload.suspect_id} | is_item={payload.is_item} | item_id={payload.item_id} | message={payload.message}");
        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(json);

        UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(jsonToSend);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        // 응답이 오지 않으면 심문석에 갇히지 않도록 타임아웃을 둔다 (S3 F1). 타임아웃은 통신 실패(LastRequestFailed)로 처리된다
        if (chatRequestTimeoutSeconds > 0) request.timeout = chatRequestTimeoutSeconds;

        float timer = 0f;
        bool textChangedToDelay = false;

        var asyncOperation = request.SendWebRequest();

        while (!asyncOperation.isDone)
        {
            timer += Time.deltaTime;

            // 용의자가 바뀌어 말풍선이 파괴됐으면 UpdateBubbleText 의 null 검사로 건너뛴다.
            if (timer > 4f && !textChangedToDelay)
            {
                textChangedToDelay = true;
                UpdateBubbleText(bubble, "그거는요 . . .");
            }
            yield return null;
        }

        // 응답 처리 중 예외가 나도 isProcessing 이 true 로 남지 않도록 finally 로 해제한다.
        try
        {
            LastRequestFailed = request.result != UnityWebRequest.Result.Success && request.responseCode != 409;

            if (request.result == UnityWebRequest.Result.Success)
            {
                string jsonResponse = request.downloadHandler.text;
                Debug.Log($"[심문 서버 응답 원문] {jsonResponse}");
                HandleServerResponse(jsonResponse, bubble, payload);
            }
            else if (request.responseCode == 409)
            {
                // 서버가 세션·질문 부족으로 거절한 경우. 통신 에러가 아니므로 안내 문구로 구분해 보여 준다.
                // (4xx 에서도 downloadHandler 에 본문이 들어 있다)
                HandleChatRejected(request.downloadHandler.text, bubble, payload);
            }
            else if (IsTimedOut(request, timer))
            {
                Debug.LogError($"<color=red><b>[통신 에러]</b></color> 채팅 응답 타임아웃({chatRequestTimeoutSeconds}초): {request.error}");

                // LastRequestFailed 가 true 이므로 돌려보내기 탈출구(Inter_Manager.IsDismissBlocked)가 열린다.
                // 용의자 대사가 아니므로 대기 말풍선을 지우고 시스템 안내로 보여 준다.
                DestroyBubble(bubble);
                if (payload.suspect_id == currentSuspectId) ShowSystemNotice(ChatTimeoutMessage);
            }
            else
            {
                Debug.LogError($"<color=red><b>[통신 에러]</b></color> Node.js 서버 연결 실패: {request.error}");

                // 통신 실패 안내는 용의자의 대사가 아니므로 로컬 기록에는 남기지 않는다.
                if (payload.suspect_id == currentSuspectId)
                {
                    ShowOrUpdateAiBubble(bubble, NetworkErrorMessage);
                }
            }
        }
        finally
        {
            if (pendingBubble == bubble) pendingBubble = null;
            request.Dispose();
            isProcessing = false;
        }
    }

    // 채팅 요청이 타임아웃으로 끝났는지. UnityWebRequest 는 타임아웃을 ConnectionError("Request timeout")로 돌려준다
    private bool IsTimedOut(UnityWebRequest request, float elapsed)
    {
        if (chatRequestTimeoutSeconds <= 0 || request.result != UnityWebRequest.Result.ConnectionError) return false;
        if (!string.IsNullOrEmpty(request.error) && request.error.IndexOf("timeout", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return elapsed >= chatRequestTimeoutSeconds - 0.5f;
    }

    // 🎯 [3] 서버 응답 파싱 및 애니메이션/UI 적용 함수
    private void HandleServerResponse(string jsonResponse, GameObject bubbleToUpdate, ChatRequestPayload payload)
    {
        ServerResponse data;
        try
        {
            data = JsonUtility.FromJson<ServerResponse>(jsonResponse);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"<color=red><b>[파싱 에러]</b></color> JSON 처리 중 오류: {e.Message}");
            return;
        }

        if (data == null)
        {
            Debug.LogError("<color=red><b>[파싱 에러]</b></color> 응답이 비어 있습니다.");
            return;
        }

        // 기록 키는 요청 시점의 용의자 ID 를 쓴다 (서버가 별칭을 정규화해 다른 문자열을 돌려줄 수 있음).
        string requestSuspectId = payload.suspect_id;

        // 증거 거절 (200 응답). 서버가 Gemini 를 부르지 않았고 질문도 소비하지 않았다.
        // 용의자 대사가 아니므로 말풍선·기록·감정 애니메이션을 만들지 않는다.
        if (data.evidenceRejected)
        {
            // NOT_ACQUIRED(현장에서 얻지 않은 증거, Docs/Specs/Evidence_Acquisition.md 4-4)도 같은 흐름: 안내창만, 말풍선 없음, 첨부 해제
            string rejectMessage = data.rejectReason == "NOT_ACQUIRED" ? NotAcquiredMessage
                : data.rejectReason == "ITEM_ALREADY_USED" ? ItemAlreadyUsedMessage
                : NoEvidenceLeftMessage;
            Debug.Log($"<color=#FF9900><b>[증거 거절]</b></color> suspect_id={requestSuspectId} | item_id={payload.item_id} | reason={data.rejectReason}");

            // 남은 질문 수는 줄지 않았다. 서버가 준 값을 그대로 반영한다.
            ApplySessionCounters(requestSuspectId, data.questions_left, data.evidence_left);
            RoundState.Instance?.ApplyChatResponse(requestSuspectId, data.questions_left, false, data.round, data.phase, data.round_questions_left);
            ClearSelectedItem();

            if (requestSuspectId == currentSuspectId)
            {
                ShowGuidance(bubbleToUpdate, rejectMessage, false);
            }
            else
            {
                DestroyBubble(bubbleToUpdate);
            }

            RaiseResponseReceived(requestSuspectId, data);
            return;
        }

        string replyText = data.response;
        string emotionTag = string.IsNullOrEmpty(data.emotion) ? "normal" : data.emotion;
        int tensionValue = data.tension;
        Debug.Log($"[심문 응답 파싱] suspect_id={data.suspect_id} | tension={tensionValue} | delta={data.tensionDelta} | bpm={data.bpm}");

        // 1. 보낸 시점의 용의자 기록에 저장 (화면 표시 여부와 무관)
        AppendHistory(requestSuspectId, false, replyText);

        // 2. 현재 용의자의 응답일 때만 화면·애니메이션·BPM 갱신
        bool leakShown = false;
        if (requestSuspectId == currentSuspectId)
        {
            ShowOrUpdateAiBubble(bubbleToUpdate, replyText);
            // 답 소리는 여기서만 — ShowOrUpdateAiBubble 은 실패 문구·안내에도 쓰인다
            Sfx.Play(replyClip);
            ApplySuspectEmotion(emotionTag);

            // 심문 패널이 보일 때만 BPM 을 갱신한다. 심문 종료 후 도착한 응답이 BPM 코루틴을 다시 켜지 않도록 한다.
            if (interrogationUI == null) interrogationUI = FindObjectOfType<Inter_UI>();
            if (interrogationUI != null && interrogationUI.mainPanel != null && interrogationUI.mainPanel.activeInHierarchy)
            {
                interrogationUI.UpdateBPM(tensionValue);
            }

            // 비밀 누설: 답 말풍선 뒤에 연출과 안내 한 줄 (Docs/Specs/Leak_Cue.md 3). 앉아 있는 용의자의 답일 때만
            if (data.leaked && IsSeatedSuspect(requestSuspectId))
            {
                if (interrogationUI != null) interrogationUI.PlayLeakCue();
                ShowLeakNotice();
                leakShown = true;
            }
        }
        else
        {
            Debug.Log($"<color=#AAAAAA>[대답 보류]</color> {requestSuspectId} 의 응답이 도착했지만 현재 용의자({currentSuspectId})가 아니어서 기록에만 저장");
        }

        // 3. 서버가 내려준 남은 질문·증거를 그대로 반영한다. 클라이언트가 따로 세지 않는다.
        ApplySessionCounters(requestSuspectId, data.questions_left, data.evidence_left);

        // 라운드 상태를 요청 없이 반영한다 (RoundState 가 없으면 건너뜀). 이벤트 발행 전에 해야 구독자가 새 값을 본다.
        RoundState.Instance?.ApplyChatResponse(requestSuspectId, data.questions_left, true, data.round, data.phase, data.round_questions_left);

        // 이 용의자의 이번 라운드 질문을 다 썼다. 답은 위에서 평소대로 보여 줬고, 입력을 잠근다 (명세 4-2 3, 4-5 3).
        // 쉬는 시간 화면은 여기서 띄우지 않는다 — 마지막 답을 읽을 수 있어야 한다. 돌려보내기는 Inter_Manager 가 한다.
        if (requestSuspectId == currentSuspectId && data.questions_left <= 0)
        {
            string lockMessage = InterrogationDoneMessage;
            if (data.round_ended) lockMessage += "\n" + PhaseLockMessage(data.phase);
            ShowGuidance(null, lockMessage, true);
        }

        // 4. 디버그 로그
        Debug.Log($"<color=#00FF00><b>[대답 수신]</b></color> {replyText}");
        Debug.Log($"<color=#FF9900><b>[용의자 상태]</b></color> 긴장도: {tensionValue}/100 | 감정: {emotionTag} | 거짓말: {data.deceptive} | 사건 해결: {data.caseResolved}");

        // 5. 이벤트 발행. 구독자 예외는 각각 격리해 다른 이벤트 발행을 막지 않는다.
        RaiseResponseReceived(requestSuspectId, data);

        if (leakShown)
        {
            Debug.Log($"<color=#FF5A52><b>[비밀 누설]</b></color> suspect_id={requestSuspectId}");
            RaiseLeak(requestSuspectId);
        }

        if (payload.is_item)
        {
            Debug.Log($"<color=#00BFFF>[증거 판정]</color> item_id={payload.item_id} | evidenceValid={data.evidenceValid}");
            RaiseEvidenceJudged(requestSuspectId, payload.item_id, data.evidenceValid);
        }

        if (data.caseResolved && resolvedSuspects.Add(requestSuspectId))
        {
            Debug.Log($"<color=#FF00FF><b>[사건 해결]</b></color> suspect_id={requestSuspectId}");
            RaiseCaseResolved(requestSuspectId);
        }
    }

    private void RaiseResponseReceived(string suspectId, ServerResponse data)
    {
        try { OnResponseReceived?.Invoke(suspectId, data); }
        catch (System.Exception e) { Debug.LogException(e, this); }
    }

    private void RaiseEvidenceJudged(string suspectId, string itemId, bool evidenceValid)
    {
        try { OnEvidenceJudged?.Invoke(suspectId, itemId, evidenceValid); }
        catch (System.Exception e) { Debug.LogException(e, this); }
    }

    private void RaiseCaseResolved(string suspectId)
    {
        try { OnCaseResolved?.Invoke(suspectId); }
        catch (System.Exception e) { Debug.LogException(e, this); }
    }

    private void RaiseTensionReset(string suspectId)
    {
        try { OnTensionReset?.Invoke(suspectId); }
        catch (System.Exception e) { Debug.LogException(e, this); }
    }

    private void RaiseLeak(string suspectId)
    {
        try { OnLeak?.Invoke(suspectId); }
        catch (System.Exception e) { Debug.LogException(e, this); }
    }

    // 이 용의자가 지금 심문석에 앉아 있는지. 바인딩된 용의자가 착석 상태이고 지금 용의자가 이 ID 일 때 (DemoSkip.SeatedSuspectId 와 같은 판단).
    // 바인딩의 SuspectId 는 보지 않는다 — 채팅이 보내는 ID(currentSuspectId)와 다를 수 있다 (Inter_Manager.BeginInterrogationSession)
    private bool IsSeatedSuspect(string suspectId)
    {
        return suspectId == currentSuspectId && boundSuspect != null && boundSuspect.IsSeated;
    }

    // 누설 안내 한 줄. 안내 칸(Inter_UI.ShowNotice)은 다음 안내에 덮이고 몇 초 뒤 지워지므로 대화 흐름에 남도록 새 시스템 말풍선으로 낸다.
    // systemNoticeBubble 로 두지 않는다 — 다음 시스템 안내가 이 줄을 고쳐 쓰지 않게.
    // 로컬 기록에는 넣지 않는다 — 기록은 수사관·용의자 말만 담고 복원 때 그 둘로 다시 그린다
    private void ShowLeakNotice()
    {
        if (string.IsNullOrEmpty(leakNoticeText)) return;
        CreateMessage(systemMessagePrefab != null ? systemMessagePrefab : aiMessagePrefab, leakNoticeText);
    }

    // ---------------------------------------------------------------
    // 심문 세션 (심문 엔진 v2)
    // ---------------------------------------------------------------

    /// <summary>
    /// 착석한 용의자의 상태를 받는다 (POST /api/interrogation/start).
    /// 라운드제 이후 서버는 아무것도 소비·충전하지 않고 상태만 돌려준다 (남은 질문·BPM 표시용).
    /// 다른 용의자가 잠겨 있으면 409 SUSPECT_LOCKED 로 입력을 잠근다 (명세 4-5 6).
    /// 용의자가 심문석에 착석한 시점(Inter_Manager.SetSuspectArrived)에 호출한다.
    /// SetCurrentSuspect 에서 부르면 같은 ID 조기 반환 때문에 진범을 첫 번째로 고를 때 호출되지 않는다.
    /// </summary>
    public void BeginSession(string suspectId)
    {
        if (string.IsNullOrEmpty(suspectId))
        {
            Debug.LogWarning("[ChatManager] 용의자 ID 가 비어 있어 심문 세션을 시작하지 않습니다.");
            return;
        }

        if (beginSessionRoutine != null)
        {
            Debug.Log("<color=#AAAAAA>[ChatManager]</color> 심문 세션 시작 요청이 이미 진행 중입니다.");
            return;
        }

        // 이전 심문에서 걸어 둔 잠금을 푼다. 서버 응답을 받으면 다시 판단한다.
        ApplyInputLock(false, "");
        beginSessionRoutine = StartCoroutine(BeginSessionRoutine(suspectId));
    }

    // 요청 시점의 용의자 ID(targetId)를 보관해 두고, 응답이 왔을 때 현재 용의자와 같을 때만 화면을 갱신한다.
    private IEnumerator BeginSessionRoutine(string targetId)
    {
        string url = serverBaseUrl.TrimEnd('/') + StartSessionEndpoint;

        StartSessionPayload payload = new StartSessionPayload { suspect_id = targetId };
        string json = JsonUtility.ToJson(payload);
        Debug.Log($"[심문 세션 시작 요청] suspect_id={targetId}");
        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(json);

        UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(jsonToSend);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.timeout = 10;

        // 응답 처리 중 예외가 나도 핸들이 남지 않도록 finally 로 정리한다.
        try
        {
            yield return request.SendWebRequest();

            LastRequestFailed = request.result != UnityWebRequest.Result.Success && request.responseCode != 409;

            if (request.result == UnityWebRequest.Result.Success)
            {
                InterrogationStateResponse data = null;
                try
                {
                    data = JsonUtility.FromJson<InterrogationStateResponse>(request.downloadHandler.text);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[ChatManager] 심문 세션 응답 파싱 실패: {e.Message}");
                }

                if (data == null || !data.success)
                {
                    Debug.LogWarning($"[ChatManager] 심문 세션 시작 실패: {request.downloadHandler.text}");
                    yield break;
                }

                Debug.Log($"<color=cyan>[ChatManager]</color> 심문 시작: {targetId} | {data.round}라운드 {data.phase} | 심문한 라운드 {data.sessions_used} | 남은 질문 {data.questions_left} | 남은 증거 {data.evidence_left}");

                ApplySessionCounters(targetId, data.questions_left, data.evidence_left);
                RoundState.Instance?.Refresh();

                if (targetId == currentSuspectId)
                {
                    EnsureInterrogationUI();
                    if (interrogationUI != null && interrogationUI.mainPanel != null && interrogationUI.mainPanel.activeInHierarchy)
                    {
                        interrogationUI.UpdateBPM(data.tension);
                    }

                    // 이번 라운드 질문이 이미 0 이거나 쉬는 시간·종료면 물어볼 수 없다. 돌려보내기는 막히지 않는다.
                    if (data.questions_left <= 0 || (!string.IsNullOrEmpty(data.phase) && data.phase != "interrogating"))
                    {
                        ApplyInputLock(true, PhaseLockMessage(data.phase));
                    }
                }
            }
            else if (request.responseCode == 409)
            {
                ApiErrorResponse error = ParseApiError(request.downloadHandler.text);
                string code = error != null ? error.code : "";
                Debug.LogWarning($"[ChatManager] 심문 세션 시작 거절 ({code}): {request.downloadHandler.text}");

                if (targetId == currentSuspectId)
                {
                    // SUSPECT_LOCKED: 다른 용의자의 심문이 끝나지 않았다. 서버 문구가 "<이름>의 심문을 먼저 마쳐야 합니다." 다.
                    // 이 용의자는 잠긴 사람이 아니므로 돌려보낼 수 있다. 심문 UI 는 열린 채로 두고 입력만 잠근다.
                    string message = (error == null || string.IsNullOrEmpty(error.message)) ? NoQuestionsMessage : error.message;
                    ApplyInputLock(true, message);
                }
                RoundState.Instance?.Refresh();
            }
            else
            {
                // 통신 실패·기타 오류. 잠그지 않는다. 질문을 보내면 /api/chat 의 409 처리가 안내한다.
                Debug.LogError($"<color=red><b>[통신 에러]</b></color> 심문 세션 시작 실패 ({request.responseCode}): {request.error} | {request.downloadHandler.text}");
            }
        }
        finally
        {
            request.Dispose();
            beginSessionRoutine = null;
        }
    }

    // /api/chat 이 409 로 거절한 경우. 통신 에러가 아니므로 안내 문구로 구분해 보여 준다.
    private void HandleChatRejected(string body, GameObject bubble, ChatRequestPayload payload)
    {
        ApiErrorResponse error = ParseApiError(body);
        string code = error != null ? error.code : "";
        Debug.LogWarning($"[심문 거절] code={code} | {body}");

        if (payload.suspect_id != currentSuspectId) return;

        if (error == null)
        {
            // 본문을 해석하지 못하면 기존 통신 에러 문구로 떨어진다.
            ShowOrUpdateAiBubble(bubble, NetworkErrorMessage);
            return;
        }

        RoundState.Instance?.Refresh();

        if (code == "NO_QUESTIONS_LEFT")
        {
            // 이번 라운드 질문이 없거나 쉬는 시간·종료. 표시를 0 으로 맞추고 phase 별 문구로 입력을 잠근다.
            ApplySessionCounters(payload.suspect_id, 0, evidenceLeft < 0 ? 0 : evidenceLeft);
            ShowGuidance(bubble, PhaseLockMessage(error.phase), true);
            return;
        }

        if (code == "SUSPECT_LOCKED")
        {
            // 다른 용의자의 심문이 끝나지 않았다. 서버 문구("<이름>의 심문을 먼저 마쳐야 합니다.")로 잠근다.
            ShowGuidance(bubble, string.IsNullOrEmpty(error.message) ? NoQuestionsMessage : error.message, true);
            return;
        }

        // 그 밖의 거절 사유는 서버 문구를 그대로 보여 준다.
        ShowGuidance(bubble, string.IsNullOrEmpty(error.message) ? NoQuestionsMessage : error.message, false);
    }

    // 용의자 질문이 0 일 때의 잠금 문구 (명세 4-2 2). phase 가 비어 있으면 interrogating 으로 본다.
    private static string PhaseLockMessage(string phase)
    {
        switch (phase)
        {
            case "break": return BreakMessage;
            case "final": return FinalMessage;
            default: return RoundQuestionsUsedMessage;
        }
    }

    /// <summary>
    /// 용의자 대사가 아닌 시스템 문구 한 줄을 채팅창에 보여 준다. 입력을 잠그지 않는다.
    /// 안내 영역이 있으면 거기에(새 문구가 이전 것을 덮는다), 없으면 시스템 말풍선 하나를 다시 써서 연속으로 쌓이지 않게 한다.
    /// </summary>
    public void ShowSystemNotice(string message)
    {
        EnsureInterrogationUI();
        if (interrogationUI != null && interrogationUI.ShowNotice(message)) return;

        if (systemNoticeBubble != null && content != null && systemNoticeBubble.transform.parent == content
            && systemNoticeBubble.transform.GetSiblingIndex() == content.childCount - 1)
        {
            UpdateBubbleText(systemNoticeBubble, message);
            return;
        }
        systemNoticeBubble = CreateMessage(systemMessagePrefab != null ? systemMessagePrefab : aiMessagePrefab, message);
    }

    // 4xx 본문을 ApiErrorResponse 로 해석한다. 해석하지 못하면 null.
    private ApiErrorResponse ParseApiError(string body)
    {
        if (string.IsNullOrEmpty(body)) return null;

        try
        {
            ApiErrorResponse parsed = JsonUtility.FromJson<ApiErrorResponse>(body);
            if (parsed == null || string.IsNullOrEmpty(parsed.code)) return null;
            return parsed;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[ChatManager] 에러 응답 파싱 실패: {e.Message}");
            return null;
        }
    }

    // 서버가 알려 준 남은 질문·증거를 보관하고 표시한다. 다른 용의자의 응답은 무시한다.
    private void ApplySessionCounters(string suspectId, int questionsLeftValue, int evidenceLeftValue)
    {
        if (suspectId != currentSuspectId) return;

        questionsLeft = questionsLeftValue;
        evidenceLeft = evidenceLeftValue;

        EnsureInterrogationUI();
        if (interrogationUI != null) interrogationUI.UpdateSessionInfo(questionsLeft, evidenceLeft);
        RefreshHeader();
    }

    // ---------------------------------------------------------------
    // 머리줄 (Docs/Specs/Chat_UI_Messenger.md 4-4)
    // ---------------------------------------------------------------

    // 지금 용의자의 초상화·이름과 "{라운드}라운드 · 남은 질문 {n}". 비어 있는 필드는 건너뛴다.
    // 처음 고른 용의자가 기본값(currentSuspectId)과 같으면 SetCurrentSuspect 가 일찍 돌아오므로 ApplySessionCounters 에서도 부른다
    private void RefreshHeader()
    {
        if (headerAvatar != null)
        {
            Sprite portrait = LoadPortrait(currentSuspectId);
            if (portrait != null) headerAvatar.sprite = portrait;
            headerAvatar.enabled = portrait != null;
        }

        if (headerName != null) headerName.text = DisplayNameOf(currentSuspectId);
        if (headerSub != null) headerSub.text = HeaderSubText();
    }

    // 라운드는 RoundState, 남은 질문은 서버가 준 값(questionsLeft). 모르는 쪽은 빼고 쓴다
    private string HeaderSubText()
    {
        RoundState round = RoundState.Instance;
        string roundPart = round != null ? $"{round.Round}라운드" : "";
        string questionPart = questionsLeft >= 0 ? $"남은 질문 {questionsLeft}" : "";

        if (roundPart.Length > 0 && questionPart.Length > 0) return roundPart + " · " + questionPart;
        return roundPart + questionPart;
    }

    // 표시 이름. 서버 목록을 아직 못 받았거나 목록에 없으면 suspect_id 를 임시로 쓴다 (명세 4-4)
    private string DisplayNameOf(string suspectId)
    {
        if (string.IsNullOrEmpty(suspectId)) return "";
        return suspectNames.TryGetValue(suspectId, out string displayName) && !string.IsNullOrEmpty(displayName) ? displayName : suspectId;
    }

    // 머리줄 이름칸이 있고 이름을 아직 못 받았을 때만 한 번 받는다. 실패하면 다음 용의자 전환 때 다시 시도한다
    private void FetchSuspectNamesIfNeeded()
    {
        if (headerName == null || suspectNames.Count > 0 || fetchNamesRoutine != null || !isActiveAndEnabled) return;
        fetchNamesRoutine = StartCoroutine(FetchSuspectNamesRoutine());
    }

    private IEnumerator FetchSuspectNamesRoutine()
    {
        string url = serverBaseUrl.TrimEnd('/') + SuspectsEndpoint;
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 10;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                SuspectNamesResponse data = null;
                try { data = JsonUtility.FromJson<SuspectNamesResponse>(request.downloadHandler.text); }
                catch (System.Exception e) { Debug.LogWarning($"[ChatManager] 용의자 목록 해석 실패: {e.Message}"); }

                if (data != null && data.success && data.suspects != null)
                {
                    foreach (SuspectNameRow row in data.suspects)
                    {
                        if (row != null && !string.IsNullOrEmpty(row.suspect_id)) suspectNames[row.suspect_id] = row.name;
                    }
                }
            }
            else
            {
                Debug.LogWarning($"[ChatManager] 용의자 이름 조회 실패 (머리줄은 suspect_id 로 표시): {request.error}");
            }
        }

        fetchNamesRoutine = null;
        RefreshHeader();
    }

    // 용의자 초상화. 용의자별로 한 번만 읽는다 (수첩 SuspectNotebookTab 과 같은 경로·같은 방식)
    private Sprite LoadPortrait(string suspectId)
    {
        if (string.IsNullOrEmpty(suspectId)) return null;
        if (portraitCache.TryGetValue(suspectId, out Sprite cached)) return cached;

        Sprite sprite = Resources.Load<Sprite>($"{PortraitResourceFolder}/{suspectId}");
        if (sprite == null) Debug.Log($"[ChatManager] 초상화 없음: Resources/{PortraitResourceFolder}/{suspectId}. 초상화 동그라미를 숨깁니다.");
        portraitCache[suspectId] = sprite;
        return sprite;
    }

    // 입력 잠금을 Inter_UI 와 함께 갱신한다.
    private void ApplyInputLock(bool locked, string reason)
    {
        inputLocked = locked;
        inputLockReason = locked ? reason : "";

        EnsureInterrogationUI();
        if (interrogationUI != null) interrogationUI.SetInputLocked(locked, reason);
    }

    // 용의자 대사가 아닌 안내 문구를 보여 준다. 로컬 대화 기록에는 남기지 않는다.
    // Inter_UI 에 안내 영역(noticeText)이 연결돼 있지 않으면 말풍선으로 대체한다.
    private void ShowGuidance(GameObject bubble, string message, bool lockInput)
    {
        EnsureInterrogationUI();
        bool hasNoticeArea = interrogationUI != null && interrogationUI.HasNoticeTarget;

        if (lockInput)
        {
            ApplyInputLock(true, message);
        }
        else if (hasNoticeArea)
        {
            interrogationUI.ShowNotice(message);
        }

        if (hasNoticeArea)
        {
            DestroyBubble(bubble);
        }
        else
        {
            ShowOrUpdateAiBubble(bubble, message);
        }
    }

    // 대기 말풍선을 제거한다. Destroy 는 프레임 끝에 실행되므로 먼저 비활성화한다.
    private void DestroyBubble(GameObject bubble)
    {
        if (bubble == null) return;

        if (pendingBubble == bubble) pendingBubble = null;
        bubble.SetActive(false);
        Destroy(bubble);
    }

    private void EnsureInterrogationUI()
    {
        if (interrogationUI == null) interrogationUI = FindObjectOfType<Inter_UI>();
    }

    // ---------------------------------------------------------------
    // 긴장도 초기화 (디버그 전용)
    // ---------------------------------------------------------------
    // 현재 용의자의 서버 긴장도를 10 으로 초기화하고 로컬 대화(말풍선·기록·caseResolved 플래그)를 비운다.
    // 심문 패널의 "긴장도 초기화" 버튼 OnClick 에 연결한다.
    // 릴리스 빌드에서는 경고 로그만 남기고 반환. 응답 대기 중(isProcessing)이거나 이미 초기화 중이면 로그만 남기고 반환.
    public void ResetTension()
    {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
        Debug.LogWarning("[ChatManager] 긴장도 초기화는 디버그 전용입니다.");
        return;
#else
        // currentSuspectId 가 비어 있으면 서버가 전체 용의자 초기화로 해석하므로 보내지 않는다.
        if (string.IsNullOrEmpty(currentSuspectId))
        {
            Debug.LogWarning("[ChatManager] 현재 용의자 ID 가 비어 있어 긴장도 초기화를 보내지 않습니다.");
            return;
        }

        // 늦게 도착한 채팅 응답이 옛 긴장도로 BPM 을 덮지 않도록 응답 대기 중에는 거부한다.
        if (isProcessing)
        {
            Debug.Log("<color=#AAAAAA>[ChatManager]</color> 응답 대기 중이라 긴장도 초기화를 건너뜁니다.");
            return;
        }

        if (resetTensionRoutine != null)
        {
            Debug.Log("<color=#AAAAAA>[ChatManager]</color> 긴장도 초기화가 이미 진행 중입니다.");
            return;
        }

        resetTensionRoutine = StartCoroutine(ResetTensionRoutine(currentSuspectId));
#endif
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // 긴장도 초기화 요청 코루틴 핸들. null 이 아니면 초기화가 진행 중이다 (중복 요청 방지).
    // 릴리스 빌드에서는 ResetTension 이 요청을 보내지 않으므로 핸들과 코루틴을 함께 제외한다.
    private Coroutine resetTensionRoutine;

    // 요청 시점의 용의자 ID(targetId)를 보관해 두고, 응답이 왔을 때 현재 용의자와 같을 때만 화면을 갱신한다.
    private IEnumerator ResetTensionRoutine(string targetId)
    {
        string url = serverBaseUrl.TrimEnd('/') + ResetTensionEndpoint;

        ResetTensionPayload payload = new ResetTensionPayload { suspect_id = targetId };
        string json = JsonUtility.ToJson(payload);
        Debug.Log($"[긴장도 초기화 요청] suspect_id={targetId}");
        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(json);

        UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(jsonToSend);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.timeout = 10;

        // 응답 처리 중 예외가 나도 핸들이 남지 않도록 finally 로 정리한다.
        try
        {
            yield return request.SendWebRequest();

            ResetTensionResponse data = null;
            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    data = JsonUtility.FromJson<ResetTensionResponse>(request.downloadHandler.text);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[ChatManager] 긴장도 초기화 응답 파싱 실패: {e.Message}");
                }
            }

            if (data == null || !data.success)
            {
                // 서버 실패(비 2xx, 네트워크, success=false): 로컬 상태를 바꾸지 않는다.
                Debug.LogWarning($"[ChatManager] 긴장도 초기화 실패 ({request.responseCode}): {request.error}");
                yield break;
            }

            // 서버 초기화 성공. 요청한 용의자의 로컬 기록을 지운다.
            ClearHistory(targetId);

            if (targetId == currentSuspectId)
            {
                // 화면 말풍선·첨부·대기 말풍선 정리 후 BPM 을 초기 긴장도 값으로 되돌린다.
                ResetConversation();

                if (interrogationUI == null) interrogationUI = FindObjectOfType<Inter_UI>();
                if (interrogationUI != null && interrogationUI.mainPanel != null && interrogationUI.mainPanel.activeInHierarchy)
                {
                    interrogationUI.UpdateBPM(DefaultTension);
                }
            }
            else
            {
                // 요청 중 용의자가 바뀌었으면 기록만 지우고 화면은 건드리지 않는다.
                Debug.Log($"<color=#AAAAAA>[ChatManager]</color> 초기화 요청 중 용의자가 {targetId} 에서 {currentSuspectId} 로 바뀌어 기록만 삭제");
            }

            Debug.Log($"<color=cyan>[ChatManager]</color> 긴장도 초기화: {targetId} -> {DefaultTension}");
            RaiseTensionReset(targetId);
        }
        finally
        {
            request.Dispose();
            resetTensionRoutine = null;
        }
    }
#endif

    // 🎭 [4] 감정 문자열 -> Blend Tree Float 변환 및 애니메이터 전달
    // 바인딩된 용의자(BoundSuspect)의 Animator 에만 적용한다.
    private void ApplySuspectEmotion(string emotion)
    {
        if (boundSuspect == null)
        {
            Debug.Log($"<color=#AAAAAA>[ChatManager]</color> 바인딩된 용의자가 없어 감정 애니메이션({emotion})을 건너뜁니다.");
            return;
        }

        // 바인딩된 모델과 현재 심문 ID 가 다르면 경고만 남기고 바인딩은 유지한다 (해제는 퇴장 시에만).
        if (boundSuspect.SuspectId != currentSuspectId)
        {
            Debug.LogWarning($"[ChatManager] 바인딩된 용의자({boundSuspect.SuspectId})와 현재 심문 ID({currentSuspectId})가 달라 감정 애니메이션({emotion})을 건너뜁니다.");
            return;
        }

        // 입장·퇴장 중에는 상체 대화 레이어 가중치가 0 이라 보이지 않으므로 착석 상태에서만 적용한다.
        if (!boundSuspect.IsSeated)
        {
            Debug.Log($"<color=#AAAAAA>[ChatManager]</color> 용의자가 착석 상태가 아니어서 감정 애니메이션({emotion})을 건너뜁니다.");
            return;
        }

        // Animator 가 없는 경우는 BindSuspect 에서 이미 경고했으므로 조용히 건너뛴다.
        if (suspectAnimator == null) return;

        float emotionIndex = 0.0f;

        switch (emotion.ToLower())
        {
            case "normal": emotionIndex = 0.0f; break;
            case "smirk": emotionIndex = 1.0f; break;
            case "sad": emotionIndex = 2.0f; break;
            case "nervous": emotionIndex = 3.0f; break;
            case "angry": emotionIndex = 4.0f; break;
            case "panic": emotionIndex = 5.0f; break;
            default: emotionIndex = 0.0f; break;
        }

        // 말하기 상태 ON & 감정 설정
        suspectAnimator.SetBool("IsTalking", true);
        suspectAnimator.SetFloat("EmotionIndex", emotionIndex);

        if (talkingResetRoutine != null)
        {
            StopCoroutine(talkingResetRoutine);
        }
        talkingResetRoutine = StartCoroutine(ResetTalkingState(4.0f));
    }

    private IEnumerator ResetTalkingState(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (suspectAnimator != null)
        {
            suspectAnimator.SetBool("IsTalking", false);
        }
        talkingResetRoutine = null;
    }

    // 📝 [5] 말풍선 텍스트 변경 헬퍼 함수
    // 프리팹 루트에 ChatBubble 이 있으면 그것으로 본문만 바꾸고(폭도 다시 맞춘다), 없으면 옛 프리팹처럼 첫 글자칸에 넣는다
    private void UpdateBubbleText(GameObject bubble, string text)
    {
        if (bubble != null)
        {
            ChatBubble chatBubble = bubble.GetComponent<ChatBubble>();
            if (chatBubble != null)
            {
                chatBubble.SetText(text);
                AutoScrollToBottom();
                return;
            }

            TextMeshProUGUI tmp = bubble.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = text;
                AutoScrollToBottom();
            }
        }
    }

    // 대기 말풍선이 살아 있으면 갱신하고, 전환으로 파괴됐거나 만들지 않았으면 새로 만든다.
    // 부르는 곳은 모두 지금 용의자의 화면일 때만 부르므로 지금 용의자의 초상화를 붙인다
    private void ShowOrUpdateAiBubble(GameObject bubble, string text)
    {
        if (bubble != null)
        {
            UpdateBubbleText(bubble, text);
        }
        else
        {
            CreateMessage(aiMessagePrefab, text, LoadPortrait(currentSuspectId));
        }
    }

    // 📝 [6] 말풍선 생성 헬퍼 함수
    // 프리팹 루트에 ChatBubble 이 있으면 그것으로 글·초상화를 넣는다 (명세 4-1). 없으면 옛 프리팹처럼 첫 글자칸에 넣는다
    private GameObject CreateMessage(GameObject prefab, string message, Sprite avatarSprite = null)
    {
        if (prefab == null || content == null) return null;

        GameObject newMessage = Instantiate(prefab, content);
        ChatBubble chatBubble = newMessage.GetComponent<ChatBubble>();
        if (chatBubble != null)
        {
            chatBubble.Set(message, avatarSprite);
        }
        else
        {
            TextMeshProUGUI tmp = newMessage.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = message;
            }
        }
        AutoScrollToBottom();

        return newMessage;
    }

    // content 의 자식(말풍선)을 모두 제거한다.
    // Destroy 는 프레임 끝에 실행되므로, 같은 프레임에 복원되는 말풍선과 겹쳐 보이지 않도록 먼저 비활성화한다.
    private void DestroyAllBubbles()
    {
        if (content == null) return;

        for (int i = content.childCount - 1; i >= 0; i--)
        {
            GameObject child = content.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }

    // 로컬 기록을 말풍선으로 다시 그린다.
    private void RestoreConversation(string suspectId)
    {
        List<ChatHistoryEntry> history;
        if (!historyBySuspect.TryGetValue(suspectId, out history)) return;

        Sprite portrait = LoadPortrait(suspectId);
        for (int i = 0; i < history.Count; i++)
        {
            ChatHistoryEntry entry = history[i];
            if (entry.isPlayer) CreateMessage(playerMessagePrefab, entry.text);
            else CreateMessage(aiMessagePrefab, entry.text, portrait);
        }
    }

    private void AppendHistory(string suspectId, bool isPlayer, string text)
    {
        if (string.IsNullOrEmpty(suspectId)) return;

        List<ChatHistoryEntry> history;
        if (!historyBySuspect.TryGetValue(suspectId, out history))
        {
            history = new List<ChatHistoryEntry>();
            historyBySuspect[suspectId] = history;
        }
        history.Add(new ChatHistoryEntry(isPlayer, text));
    }

    private int GetHistoryCount(string suspectId)
    {
        List<ChatHistoryEntry> history;
        return historyBySuspect.TryGetValue(suspectId, out history) ? history.Count : 0;
    }

    // [추가] 자동 스크롤 트리거 함수
    private void AutoScrollToBottom()
    {
        if (scrollRect != null)
        {
            StartCoroutine(ScrollToBottomCoroutine());
        }
    }

    // [추가] Canvas 레이아웃 갱신 후 맨 아래로 스크롤하는 코루틴
    // (UI 레이아웃 계산이 1프레임 뒤에 완료되기 때문에 WaitForEndOfFrame이 필수입니다)
    private IEnumerator ScrollToBottomCoroutine()
    {
        yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 0f; // 0f = 최하단
        }
    }
}
