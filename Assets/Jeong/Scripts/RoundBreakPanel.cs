using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// 쉬는 시간·대화 기록 화면 + 최소 지목 화면 (Docs/Specs/Interrogation_Rounds.md 4-3·4-4)
/// + "처음부터 다시 하기" 버튼과 확인 화면 (Docs/Specs/Game_Restart_Button.md 4장)
/// + 국과수 감정 알림 한 줄과 새로 열린 단서 목록 (Docs/Specs/Forensics_Round2.md 5-2). 플레이어가 고르는 것은 없다 — 버튼은 늘지 않는다.
/// 오브젝트는 통합이 만들고 이 스크립트는 참조만 받는다. 버튼 OnClick 은 이 스크립트가 Awake 에서 붙인다 (인스펙터 OnClick 에 따로 넣지 않는다).
/// 이 컴포넌트는 항상 켜져 있는 오브젝트(심문실 구역 Canvas 아래)에 붙이고, panel 은 그 자식으로 둔다 — panel 에 붙이면 닫힌 동안 L 키·상시 표시가 돌지 않는다.
/// 긴장도·심박수·누설 여부는 표시하지 않는다. 진범 ID 는 클라이언트에 두지 않는다 (정답은 /api/accuse 응답으로만 안다).
/// </summary>
public class RoundBreakPanel : MonoBehaviour
{
    private const int SuspectCount = 5;

    [Header("화면")]
    [Tooltip("화면 루트. 처음엔 꺼져 있다")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [Tooltip("용의자 탭 버튼 5개. suspectIds 와 같은 순서")]
    [SerializeField] private Button[] suspectButtons = new Button[SuspectCount];
    [Tooltip("서버 suspect_id 5개")]
    [SerializeField] private string[] suspectIds = { "beautiful", "director", "reporter", "screening", "swan" };
    [Tooltip("표시 이름 5개 (선택). 비어 있으면 탭 버튼 글자, 그것도 없으면 suspect_id")]
    [SerializeField] private string[] suspectNames = new string[SuspectCount];
    [Tooltip("기록 본문 (ScrollRect 안)")]
    [SerializeField] private TMP_Text logText;
    [Tooltip("기록 스크롤 (선택). 탭을 바꾸면 맨 위로 올린다")]
    [SerializeField] private ScrollRect logScrollRect;
    [Tooltip("\"2라운드 시작\". 쉬는 시간에만 보인다")]
    [SerializeField] private Button nextRoundButton;
    [Tooltip("\"지목하기\". 지목 가능할 때만 보인다")]
    [SerializeField] private Button accuseButton;
    [SerializeField] private Button closeButton;
    [Tooltip("통신 실패 등 안내 한 줄 (선택)")]
    [SerializeField] private TMP_Text statusText;

    [Header("상시 표시 (필수)")]
    [Tooltip("화면 밖 상시 표시. 심문 중 '1라운드 · 남은 질문 32', 쉬는 시간 '쉬는 시간 · L 기록', 종료 '심문 종료 · L 지목'")]
    [SerializeField] private TMP_Text hudText;

    [Header("입력")]
    [Tooltip("⚠ 확인 필요(제안 L): 기록 화면을 여닫는 키")]
    [SerializeField] private KeyCode openKey = KeyCode.L;

    [Header("연동 (비어 있으면 FindObjectOfType 으로 보완)")]
    [SerializeField] private Inter_Manager interManager;
    [SerializeField] private ChatManager chatManager;
    [SerializeField] private NotebookToggle notebookToggle;

    [Header("최소 지목 (4-4)")]
    [Tooltip("지목 화면. 쉬는 시간 화면 위에 겹쳐 연다")]
    [SerializeField] private GameObject accusePanel;
    [Tooltip("용의자 5명. suspectIds 와 같은 순서")]
    [SerializeField] private Button[] accuseSuspectButtons = new Button[SuspectCount];
    [SerializeField] private TMP_Text accuseConfirmText;
    [SerializeField] private Button accuseConfirmButton;
    [SerializeField] private Button accuseCancelButton;
    [SerializeField] private TMP_Text accuseResultText;
    [Tooltip("결과 문구를 보여 준 뒤 엔딩으로 넘어가기까지의 시간(초)")]
    [SerializeField] private float accuseResultDelay = 2f;
    [Tooltip("한지호 지목 UI(UNITY-71)로 바꿔 끼울 때 켠다. 켜면 '지목하기' 가 최소 지목 화면 대신 onAccuseRequested 를 부른다")]
    [SerializeField] private bool useExternalAccuseUI = false;
    [SerializeField] private UnityEvent onAccuseRequested = new UnityEvent();

    [Header("처음부터 다시 하기 (Game_Restart_Button.md 4장)")]
    [Tooltip("\"처음부터 다시\". 라운드·단계와 무관하게 항상 보인다")]
    [SerializeField] private Button restartButton;
    [Tooltip("확인 화면. 처음엔 꺼져 있다")]
    [SerializeField] private GameObject restartConfirmPanel;
    [SerializeField] private TMP_Text restartConfirmText;
    [SerializeField] private Button restartConfirmButton;
    [SerializeField] private Button restartCancelButton;
    [Tooltip("진행 문구 (선택). 비면 위의 statusText 를 쓴다")]
    [SerializeField] private TMP_Text restartStatusText;
    [Tooltip("비어 있으면 씬에서 찾는다")]
    [SerializeField] private GameRestart gameRestart;

    [Header("국과수 감정 (Forensics_Round2.md 5-2)")]
    [Tooltip("알림 한 줄. 감정이 끝난 뒤에만 보인다")]
    [SerializeField] private TMP_Text forensicsNoticeText;
    [Tooltip("단서 목록 줄을 담을 부모 (VerticalLayoutGroup 권장)")]
    [SerializeField] private Transform forensicsListRoot;
    [Tooltip("회색 배경을 가진 목록 칸(보통 forensicsListRoot 의 부모 쪽). 그린 줄이 없으면 숨긴다(감정 전 포함). 비어 있으면 forensicsListRoot 를 쓴다")]
    [SerializeField] private GameObject forensicsListBox;
    [Tooltip("단서 한 줄 템플릿. 자식 TMP_Text 에 '이름 — 요약' 이 들어간다. 씬에서 꺼 둔다(복제해서 쓴다)")]
    [SerializeField] private Button forensicsEntryTemplate;
    [Tooltip("보고서 전문 보기. 비어 있으면 씬에서 찾는다")]
    [SerializeField] private ForensicsReportPanel forensicsReportPanel;
    [Tooltip("감정서 (현장에서 줍는 일반 아이템, 감정 대상 아님). 주웠으면 목록 맨 앞에 붙여 전문을 다시 볼 수 있게 한다")]
    [SerializeField] private string[] forensicsReportItemIds = { "autopsy_report", "phone_forensics" };
    [Tooltip("목록 한 줄 요약의 최대 글자 수")]
    [SerializeField] private int forensicsSummaryLength = 32;

    [Header("서버")]
    [SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000";
    private const string HistoryEndpoint = "/api/interrogation/history/";
    private const string AccuseEndpoint = "/api/accuse";

    private const string LoadingMessage = "기록을 불러오는 중입니다...";
    private const string EmptyLogMessage = "아직 나눈 대화가 없습니다.";
    private const string LoadFailedMessage = "기록을 불러오지 못했습니다. 탭을 다시 눌러 주세요.";
    private const string NetworkFailedMessage = "서버에 연결하지 못했습니다. 다시 시도하세요.";
    private const string AccusePromptMessage = "진범으로 지목할 용의자를 고르세요.";
    private const string RoundNotFinishedMessage = "1라운드를 마친 뒤 지목할 수 있습니다.";
    private const string RestartConfirmMessage = "심문 기록과 주운 증거가 모두 사라집니다. 처음부터 다시 시작할까요?";
    private const string RestartFailedMessage = "초기화에 실패했습니다. 서버 연결을 확인하고 다시 시도하세요.";
    private const string ForensicsSentMessage = "수상한 아이템들을 국과수 검증에 맡겼습니다.";
    private const string ForensicsNothingMessage = "국과수에 보낼 만한 증거를 확보하지 못했습니다.";

    /// <summary>화면이 열려 있는지</summary>
    public bool IsOpen => panel != null && panel.activeSelf;

    private RoundState subscribedRoundState;
    private ChatManager subscribedChatManager;
    private bool pendingAutoOpen;
    private string lastInterrogatedId;
    private int currentTab = -1;
    private int historyRequestToken;
    private int selectedAccuseIndex = -1;
    private bool accuseInFlight;
    private bool accuseFinished;
    private bool nextRoundInFlight;
    private bool restartInFlight;
    private GameRestart subscribedRestart;
    private bool warnedMissingHud;
    private EvidenceState subscribedEvidence;
    private readonly List<GameObject> forensicsEntries = new List<GameObject>();

    // ---------------------------------------------------------------
    // 서버 DTO
    // ---------------------------------------------------------------
    [System.Serializable]
    private class HistoryTurn
    {
        public int round;      // 옛 기록은 null -> 0
        public string role;    // "player" | "suspect"
        public string text;
        public string item_id; // 플레이어 증거 줄만
    }

    [System.Serializable]
    private class HistoryResponse
    {
        public bool success;
        public string suspect_id;
        public List<HistoryTurn> turns;
    }

    [System.Serializable]
    private class AccusePayload
    {
        public string suspect_id;
    }

    [System.Serializable]
    private class AccuseResponse
    {
        public bool success;
        public string code;      // 409 일 때
        public string message;
        public string suspect_id;
        public bool isKiller;    // 200, 409 ALREADY_ACCUSED
        public string ending;
    }

    // ---------------------------------------------------------------
    // 수명
    // ---------------------------------------------------------------

    private void Awake()
    {
        if (panel == gameObject)
        {
            Debug.LogWarning("[RoundBreakPanel] panel 이 이 컴포넌트와 같은 오브젝트입니다. 닫힌 동안 L 키·상시 표시가 동작하지 않으니 컴포넌트를 항상 켜진 부모로 옮기세요.", this);
        }

        for (int i = 0; i < suspectButtons.Length; i++)
        {
            int index = i;
            if (suspectButtons[i] != null) suspectButtons[i].onClick.AddListener(() => ShowTab(index));
        }
        for (int i = 0; i < accuseSuspectButtons.Length; i++)
        {
            int index = i;
            if (accuseSuspectButtons[i] != null) accuseSuspectButtons[i].onClick.AddListener(() => OnClickAccuseSuspect(index));
        }
        if (nextRoundButton != null) nextRoundButton.onClick.AddListener(OnClickNextRound);
        if (accuseButton != null) accuseButton.onClick.AddListener(OnClickAccuse);
        if (closeButton != null) closeButton.onClick.AddListener(OnClickClose);
        if (accuseConfirmButton != null) accuseConfirmButton.onClick.AddListener(OnClickAccuseConfirm);
        if (accuseCancelButton != null) accuseCancelButton.onClick.AddListener(OnClickAccuseCancel);
        if (restartButton != null) restartButton.onClick.AddListener(OnClickRestart);
        if (restartConfirmButton != null) restartConfirmButton.onClick.AddListener(OnClickRestartConfirm);
        if (restartCancelButton != null) restartCancelButton.onClick.AddListener(OnClickRestartCancel);

        if (panel != null) panel.SetActive(false);
        if (accusePanel != null) accusePanel.SetActive(false);
        if (restartConfirmPanel != null) restartConfirmPanel.SetActive(false);
        if (forensicsEntryTemplate != null) forensicsEntryTemplate.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (interManager == null) interManager = FindObjectOfType<Inter_Manager>();
        if (chatManager == null) chatManager = FindObjectOfType<ChatManager>();
        if (notebookToggle == null) notebookToggle = FindObjectOfType<NotebookToggle>();
        if (forensicsReportPanel == null) forensicsReportPanel = FindObjectOfType<ForensicsReportPanel>(true);
        if (hudText == null) WarnMissingHudOnce();
        EnsureSubscribed();
        EnsureRestartSubscribed();
    }

    private void OnDisable()
    {
        // 구역 전환 등으로 꺼지면 화면을 닫고 조작 차단을 푼다 (Inter_Manager 에 알리지 않는다 — 그쪽도 꺼지는 중이다)
        if (panel != null && panel.activeSelf) panel.SetActive(false);
        if (accusePanel != null) accusePanel.SetActive(false);
        if (restartConfirmPanel != null) restartConfirmPanel.SetActive(false);
        if (forensicsReportPanel != null && forensicsReportPanel.IsOpen) forensicsReportPanel.Close();
        UIFocus.Release(this);
    }

    private void OnDestroy()
    {
        if (subscribedRoundState != null)
        {
            subscribedRoundState.OnChanged -= HandleRoundChanged;
            subscribedRoundState.OnPhaseChanged -= HandlePhaseChanged;
        }
        if (subscribedChatManager != null) subscribedChatManager.OnResponseReceived -= HandleChatResponse;
        if (subscribedEvidence != null) subscribedEvidence.OnChanged -= HandleEvidenceChanged;
        if (subscribedRestart != null)
        {
            subscribedRestart.OnProgress -= HandleRestartProgress;
            subscribedRestart.OnFinished -= HandleRestartFinished;
            subscribedRestart = null;
        }
        UIFocus.Release(this);
    }

    private void Update()
    {
        EnsureSubscribed();

        if (Input.GetKeyDown(openKey) && !IsTypingInInputField())
        {
            if (IsOpen)
            {
                if (!accuseInFlight && !nextRoundInFlight && !restartInFlight) Close();
            }
            else if (CanOpenByKey())
            {
                Open();
            }
        }

        // 자동 열림: 쉬는 시간·종료가 되면, 앉아 있던 용의자가 퇴장한 뒤 연다 (좌석 대기라면 Inter_Manager 가 먼저 연다)
        if (pendingAutoOpen)
        {
            if (IsOpen) pendingAutoOpen = false;
            else if (CanAutoOpen())
            {
                pendingAutoOpen = false;
                Open();
            }
        }

        UpdateHud();
    }

    private void EnsureSubscribed()
    {
        RoundState round = RoundState.Instance;
        if (round != null && round != subscribedRoundState)
        {
            if (subscribedRoundState != null)
            {
                subscribedRoundState.OnChanged -= HandleRoundChanged;
                subscribedRoundState.OnPhaseChanged -= HandlePhaseChanged;
            }
            round.OnChanged += HandleRoundChanged;
            round.OnPhaseChanged += HandlePhaseChanged;
            subscribedRoundState = round;
        }

        // 감정 단서의 이름·요약은 EvidenceState 캐시에서 온다. 감정 뒤 다시 받으면 목록을 새로 그린다
        EvidenceState evidence = EvidenceState.Instance;
        if (evidence != null && evidence != subscribedEvidence)
        {
            if (subscribedEvidence != null) subscribedEvidence.OnChanged -= HandleEvidenceChanged;
            evidence.OnChanged += HandleEvidenceChanged;
            subscribedEvidence = evidence;
        }

        if (chatManager != null && chatManager != subscribedChatManager)
        {
            if (subscribedChatManager != null) subscribedChatManager.OnResponseReceived -= HandleChatResponse;
            chatManager.OnResponseReceived += HandleChatResponse;
            subscribedChatManager = chatManager;
        }
    }

    // ---------------------------------------------------------------
    // 열기·닫기
    // ---------------------------------------------------------------

    /// <summary>쉬는 시간·기록 화면을 연다. 첫 탭은 마지막으로 심문한 용의자, 없으면 첫 번째</summary>
    public void Open()
    {
        if (panel == null)
        {
            Debug.LogWarning("[RoundBreakPanel] panel 이 연결되지 않아 열 수 없습니다.", this);
            return;
        }
        if (IsOpen) return;

        panel.SetActive(true);
        if (accusePanel != null) accusePanel.SetActive(false);
        if (restartConfirmPanel != null) restartConfirmPanel.SetActive(false);
        SetStatus("");
        SetRestartStatus("");
        UIFocus.Acquire(this);

        RoundState.Instance?.Refresh();
        RefreshView();

        int first = IndexOf(lastInterrogatedId);
        ShowTab(first >= 0 ? first : 0);

        if (interManager != null) interManager.NotifyBreakPanelOpened();
    }

    /// <summary>화면을 닫는다. 좌석 대기 중이면 Inter_Manager 가 선택 UI 로 돌아간다</summary>
    public void Close()
    {
        if (panel == null || !panel.activeSelf) return;
        if (accuseInFlight || restartInFlight) return;

        panel.SetActive(false);
        if (accusePanel != null) accusePanel.SetActive(false);
        if (restartConfirmPanel != null) restartConfirmPanel.SetActive(false);
        if (forensicsReportPanel != null && forensicsReportPanel.IsOpen) forensicsReportPanel.Close();
        UIFocus.Release(this);

        if (interManager != null) interManager.NotifyBreakPanelClosed();
    }

    // 닫기 버튼. "2라운드 시작"·초기화 요청 중에는 닫지 않는다 — 응답 전에 닫으면 phase 가 아직 Break 라 선택 UI 로 돌아가지 못한다 (S3 F2)
    private void OnClickClose()
    {
        if (nextRoundInFlight || restartInFlight) return;
        Close();
    }

    // L 키: 용의자가 앉아 있거나 입장·퇴장 중, 착석·기립 연출 중, 수첩이 열려 있으면 무시한다.
    // Inter_Manager 는 심문 내내 UIFocus 를 쥐고 있으므로 IsAnyOpen 이 아니라 Inter_Manager 상태로 판단한다.
    private bool CanOpenByKey()
    {
        if (!IsInInterrogationZone()) return false;
        if (notebookToggle != null && notebookToggle.IsOpen) return false;
        if (interManager != null && interManager.IsInterrogating && !interManager.IsSeatWaiting) return false;
        return true;
    }

    private bool CanAutoOpen()
    {
        if (!IsInInterrogationZone()) return false;
        if (interManager == null) return true;
        if (!interManager.IsInterrogating) return true;   // 서 있으면 바로 연다
        return interManager.IsSeatWaiting;                // 앉아 있던 용의자가 퇴장한 뒤
    }

    private static bool IsInInterrogationZone()
    {
        GameFlowManager flow = GameFlowManager.Instance;
        return flow == null || flow.Current == GameZone.None || flow.Current == GameZone.Interrogation;
    }

    // ---------------------------------------------------------------
    // 라운드 상태 반영
    // ---------------------------------------------------------------

    private void HandleRoundChanged()
    {
        if (IsOpen) RefreshView();
    }

    private void HandlePhaseChanged(RoundPhase phase)
    {
        if (phase == RoundPhase.Break || phase == RoundPhase.Final) pendingAutoOpen = true;
        if (IsOpen && currentTab >= 0) ShowTab(currentTab); // 라운드 전환 뒤엔 기록을 새로 받는다
    }

    private void HandleEvidenceChanged()
    {
        if (IsOpen) RefreshForensicsView();
    }

    private void HandleChatResponse(string suspectId, ChatManager.ServerResponse data)
    {
        if (data != null && !data.evidenceRejected && !string.IsNullOrEmpty(suspectId)) lastInterrogatedId = suspectId;
    }

    private void RefreshView()
    {
        RoundState round = RoundState.Instance;
        bool ready = round != null && round.IsReady;

        if (titleText != null)
        {
            if (!ready) titleText.text = "대화 기록";
            else if (round.Phase == RoundPhase.Break) titleText.text = $"{round.Round}라운드 종료 — 쉬는 시간";
            else if (round.Phase == RoundPhase.Final) titleText.text = "심문 종료";
            else titleText.text = $"{round.Round}라운드 진행 중";
        }

        if (nextRoundButton != null)
        {
            nextRoundButton.gameObject.SetActive(ready && round.Phase == RoundPhase.Break);
            nextRoundButton.interactable = !nextRoundInFlight;
        }
        if (accuseButton != null) accuseButton.gameObject.SetActive(ready && round.CanAccuse);

        // "처음부터 다시" 는 라운드·단계와 무관하게 늘 보인다 (4-6). 초기화 중에만 눌리지 않는다
        if (restartButton != null) restartButton.interactable = !restartInFlight;

        RefreshForensicsView();
    }

    // ---------------------------------------------------------------
    // 국과수 감정 (Forensics_Round2.md 5-2)
    // ---------------------------------------------------------------

    // 감정이 끝났으면 알림 한 줄과 단서 목록(감정서 + 새로 열린 증거)을 그린다. 감정 전에는 둘 다 숨긴다
    private void RefreshForensicsView()
    {
        RoundState round = RoundState.Instance;
        bool done = round != null && round.IsReady && round.ForensicsDone;

        if (forensicsNoticeText != null)
        {
            forensicsNoticeText.text = !done ? "" : round.NewForensicsItemIds.Count > 0 ? ForensicsSentMessage : ForensicsNothingMessage;
            forensicsNoticeText.gameObject.SetActive(done);
        }

        ClearForensicsEntries();
        if (done && forensicsListRoot != null && forensicsEntryTemplate != null)
        {
            List<string> ids = new List<string>();
            EvidenceState evidence = EvidenceState.Instance;
            if (forensicsReportItemIds != null)
            {
                foreach (string id in forensicsReportItemIds)
                {
                    // 감정서는 자동 지급이 아니다 (2026-10-06 결정, 옛 F6 삭제). 현장에서 주운 것만
                    if (!string.IsNullOrEmpty(id) && evidence != null && evidence.IsAcquired(id)) AddUnique(ids, id);
                }
            }
            foreach (string id in round.NewForensicsItemIds) AddUnique(ids, id);

            foreach (string id in ids) CreateForensicsEntry(id);
        }

        // 그린 줄이 없으면(감정 전·감정 0건) 빈 회색 칸을 남기지 않는다
        GameObject box = forensicsListBox != null ? forensicsListBox : forensicsListRoot != null ? forensicsListRoot.gameObject : null;
        bool visible = forensicsEntries.Count > 0;
        if (box != null && box.activeSelf != visible) box.SetActive(visible);
    }

    private void CreateForensicsEntry(string itemId)
    {
        Button entry = Instantiate(forensicsEntryTemplate, forensicsListRoot);
        entry.gameObject.name = $"Forensics_{itemId}";
        entry.gameObject.SetActive(true);
        entry.onClick.RemoveAllListeners();
        entry.onClick.AddListener(() => OpenForensicsReport(itemId));

        TMP_Text label = entry.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.text = FormatForensicsEntry(itemId);
        forensicsEntries.Add(entry.gameObject);
    }

    // "이름 — 본문 첫 줄 요약". 본문은 서버 desc_after(감정 완료 행은 2라운드 값)
    private string FormatForensicsEntry(string itemId)
    {
        EvidenceState evidence = EvidenceState.Instance;
        if (evidence == null || !evidence.TryGetItem(itemId, out EvidenceItem item) || item == null) return itemId;

        string name = string.IsNullOrEmpty(item.item_name) ? itemId : item.item_name;
        string summary = SummaryOf(item.desc_after, forensicsSummaryLength);
        return string.IsNullOrEmpty(summary) ? name : $"{name} — {summary}";
    }

    // 비어 있지 않은 첫 줄을 max 글자로 자른다 (구분선처럼 글자 없이 기호만 반복되는 줄은 건너뛴다)
    private static string SummaryOf(string text, int max)
    {
        if (string.IsNullOrEmpty(text)) return "";
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || IsRuleLine(line)) continue;
            if (max > 0 && line.Length > max) line = line.Substring(0, max).TrimEnd() + "…";
            return line;
        }
        return "";
    }

    private static bool IsRuleLine(string line)
    {
        foreach (char c in line)
        {
            if (char.IsLetterOrDigit(c)) return false;
        }
        return true;
    }

    private void OpenForensicsReport(string itemId)
    {
        if (forensicsReportPanel == null) forensicsReportPanel = FindObjectOfType<ForensicsReportPanel>(true);
        if (forensicsReportPanel == null)
        {
            Debug.LogWarning("[RoundBreakPanel] ForensicsReportPanel 이 없어 보고서를 열 수 없습니다.", this);
            return;
        }
        forensicsReportPanel.Show(itemId);
    }

    private void ClearForensicsEntries()
    {
        foreach (GameObject entry in forensicsEntries)
        {
            if (entry != null) Destroy(entry);
        }
        forensicsEntries.Clear();
    }

    private static void AddUnique(List<string> ids, string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        foreach (string existing in ids)
        {
            if (string.Equals(existing, id, System.StringComparison.OrdinalIgnoreCase)) return;
        }
        ids.Add(id);
    }

    private void UpdateHud()
    {
        if (hudText == null) return;

        RoundState round = RoundState.Instance;
        bool visible = round != null && round.IsReady && IsInInterrogationZone();
        if (hudText.gameObject.activeSelf != visible) hudText.gameObject.SetActive(visible);
        if (!visible) return;

        string text;
        string key = openKey.ToString();
        if (round.Phase == RoundPhase.Break)
        {
            text = $"쉬는 시간 · {key} 기록";
        }
        else if (round.Phase == RoundPhase.Final)
        {
            text = $"심문 종료 · {key} 지목";
        }
        else if (!string.IsNullOrEmpty(round.LockedSuspectId))
        {
            int left = round.QuestionsLeft(round.LockedSuspectId);
            text = $"{round.Round}라운드 · {NameOf(round.LockedSuspectId)} 심문 중 · 남은 질문 {Mathf.Max(0, left)}";
        }
        else if (interManager != null && interManager.IsSeatWaiting)
        {
            text = $"{round.Round}라운드 · 남은 질문 {round.RoundQuestionsLeft} · 다음 용의자를 고르세요";
        }
        else
        {
            text = $"{round.Round}라운드 · 남은 질문 {round.RoundQuestionsLeft}";
        }

        if (hudText.text != text) hudText.text = text;
    }

    // ---------------------------------------------------------------
    // 기록 탭
    // ---------------------------------------------------------------

    /// <summary>용의자 탭. 누를 때마다 GET /api/interrogation/history/:id 로 새로 받는다</summary>
    public void ShowTab(int index)
    {
        if (index < 0 || index >= suspectIds.Length || string.IsNullOrEmpty(suspectIds[index])) return;

        currentTab = index;
        for (int i = 0; i < suspectButtons.Length; i++)
        {
            if (suspectButtons[i] != null) suspectButtons[i].interactable = i != index;
        }

        if (logText != null) logText.text = LoadingMessage;
        if (isActiveAndEnabled) StartCoroutine(FetchHistoryRoutine(suspectIds[index], ++historyRequestToken));
    }

    private IEnumerator FetchHistoryRoutine(string suspectId, int token)
    {
        string url = serverBaseUrl.TrimEnd('/') + HistoryEndpoint + UnityWebRequest.EscapeURL(suspectId);
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 10;
            yield return request.SendWebRequest();

            // 그사이 다른 탭을 눌렀으면 버린다
            if (token != historyRequestToken) yield break;

            HistoryResponse data = null;
            if (request.result == UnityWebRequest.Result.Success)
            {
                data = ParseJson<HistoryResponse>(request.downloadHandler.text);
            }
            else
            {
                Debug.LogWarning($"[RoundBreakPanel] 기록 조회 실패 ({suspectId}): {request.error}");
            }

            if (logText == null) yield break;
            logText.text = data != null && data.success ? FormatHistory(suspectId, data.turns) : LoadFailedMessage;
            if (logScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                logScrollRect.verticalNormalizedPosition = 1f;
            }
        }
    }

    // 라운드별 머리글 "— 1라운드 —", 줄마다 "나: …" / "<이름>: …", 증거 줄은 "나: [증거] <item_name>"
    private string FormatHistory(string suspectId, List<HistoryTurn> turns)
    {
        if (turns == null || turns.Count == 0) return EmptyLogMessage;

        string suspectName = NameOf(suspectId);
        StringBuilder sb = new StringBuilder();
        int header = int.MinValue;

        foreach (HistoryTurn turn in turns)
        {
            if (turn == null) continue;
            if (turn.round != header)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(turn.round > 0 ? $"— {turn.round}라운드 —" : "— 이전 기록 —").Append('\n');
                header = turn.round;
            }

            if (turn.role == "player")
            {
                if (!string.IsNullOrEmpty(turn.item_id))
                {
                    sb.Append("나: [증거] ").Append(ItemNameOf(turn.item_id)).Append('\n');
                    string spoken = SpokenPartOfEvidenceTurn(turn.text);
                    if (!string.IsNullOrEmpty(spoken)) sb.Append("나: ").Append(spoken).Append('\n');
                }
                else
                {
                    sb.Append("나: ").Append(turn.text).Append('\n');
                }
            }
            else
            {
                sb.Append(suspectName).Append(": ").Append(turn.text).Append('\n');
            }
        }
        return sb.ToString().TrimEnd('\n');
    }

    // 증거 줄의 서버 기록은 "[증거 제시: id] [시스템: ...]\n<플레이어 말>" 모양이다 (ChatManager 가 보내는 문구). 마지막 줄만 플레이어 말로 본다
    private static string SpokenPartOfEvidenceTurn(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        int newline = text.LastIndexOf('\n');
        return newline >= 0 ? text.Substring(newline + 1).Trim() : "";
    }

    private static string ItemNameOf(string itemId)
    {
        EvidenceState evidence = EvidenceState.Instance;
        if (evidence != null && evidence.TryGetItem(itemId, out EvidenceItem item) && item != null && !string.IsNullOrEmpty(item.item_name))
        {
            return item.item_name;
        }
        return itemId;
    }

    private int IndexOf(string suspectId)
    {
        if (string.IsNullOrEmpty(suspectId)) return -1;
        for (int i = 0; i < suspectIds.Length; i++)
        {
            if (suspectIds[i] == suspectId) return i;
        }
        return -1;
    }

    private string NameOf(string suspectId)
    {
        int index = IndexOf(suspectId);
        if (index < 0) return suspectId;
        if (suspectNames != null && index < suspectNames.Length && !string.IsNullOrEmpty(suspectNames[index])) return suspectNames[index];
        if (index < suspectButtons.Length && suspectButtons[index] != null)
        {
            TMP_Text label = suspectButtons[index].GetComponentInChildren<TMP_Text>(true);
            if (label != null && !string.IsNullOrEmpty(label.text)) return label.text;
        }
        return suspectId;
    }

    // ---------------------------------------------------------------
    // 다음 라운드
    // ---------------------------------------------------------------

    private void OnClickNextRound()
    {
        RoundState round = RoundState.Instance;
        if (round == null || nextRoundInFlight || restartInFlight) return;

        nextRoundInFlight = true;
        if (closeButton != null) closeButton.interactable = false; // 요청 중에는 닫지 않는다 (S3 F2)
        RefreshView();
        SetStatus("");
        round.RequestNextRound(ok =>
        {
            nextRoundInFlight = false;
            if (closeButton != null) closeButton.interactable = true;
            if (ok)
            {
                Close();
            }
            else
            {
                RefreshView();
                SetStatus(NetworkFailedMessage);
            }
        });
    }

    // ---------------------------------------------------------------
    // 최소 지목 (4-4)
    // ---------------------------------------------------------------

    private void OnClickAccuse()
    {
        if (restartInFlight) return;

        if (useExternalAccuseUI)
        {
            onAccuseRequested?.Invoke();
            return;
        }
        OpenAccusePanel();
    }

    private void OpenAccusePanel()
    {
        if (accusePanel == null)
        {
            Debug.LogWarning("[RoundBreakPanel] accusePanel 이 연결되지 않아 지목 화면을 열 수 없습니다.", this);
            return;
        }

        selectedAccuseIndex = -1;
        accuseFinished = false;
        accusePanel.SetActive(true);
        if (accuseConfirmText != null) accuseConfirmText.text = AccusePromptMessage;
        if (accuseResultText != null) accuseResultText.text = "";
        if (accuseConfirmButton != null) accuseConfirmButton.gameObject.SetActive(false);
        SetAccuseInteractable(true);
    }

    private void OnClickAccuseSuspect(int index)
    {
        if (accuseInFlight || accuseFinished) return;
        if (index < 0 || index >= suspectIds.Length) return;

        selectedAccuseIndex = index;
        if (accuseConfirmText != null) accuseConfirmText.text = $"{NameOf(suspectIds[index])}을(를) 진범으로 지목합니까? 되돌릴 수 없습니다.";
        if (accuseResultText != null) accuseResultText.text = "";
        if (accuseConfirmButton != null) accuseConfirmButton.gameObject.SetActive(true);
    }

    private void OnClickAccuseConfirm()
    {
        if (accuseInFlight || accuseFinished || selectedAccuseIndex < 0) return;

        accuseInFlight = true;
        SetAccuseInteractable(false);
        StartCoroutine(AccuseRoutine(suspectIds[selectedAccuseIndex]));
    }

    private void OnClickAccuseCancel()
    {
        if (accuseInFlight || accuseFinished) return;
        selectedAccuseIndex = -1;
        if (accusePanel != null) accusePanel.SetActive(false);
    }

    private IEnumerator AccuseRoutine(string suspectId)
    {
        string url = serverBaseUrl.TrimEnd('/') + AccuseEndpoint;
        byte[] body = new UTF8Encoding().GetBytes(JsonUtility.ToJson(new AccusePayload { suspect_id = suspectId }));

        bool resolved = false;
        bool isKiller = false;
        string failMessage = null;

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 10;
            yield return request.SendWebRequest();

            AccuseResponse data = request.downloadHandler != null ? ParseJson<AccuseResponse>(request.downloadHandler.text) : null;

            if (request.result == UnityWebRequest.Result.Success && data != null && data.success)
            {
                resolved = true;
                isKiller = data.isKiller;
            }
            else if (request.responseCode == 409 && data != null && data.code == "ALREADY_ACCUSED")
            {
                // 이미 지목한 판을 다시 열었을 때: 그때의 결과로 같은 처리
                resolved = true;
                isKiller = data.isKiller;
            }
            else if (request.responseCode == 409 && data != null && data.code == "ROUND_NOT_FINISHED")
            {
                failMessage = RoundNotFinishedMessage;
            }
            else if (request.responseCode >= 400 && request.responseCode < 500 && data != null && !string.IsNullOrEmpty(data.message))
            {
                failMessage = data.message;
            }
            else
            {
                Debug.LogWarning($"[RoundBreakPanel] 지목 요청 실패: {request.error}");
                failMessage = NetworkFailedMessage;
            }
        }

        RoundState.Instance?.Refresh();

        if (!resolved)
        {
            if (accuseResultText != null) accuseResultText.text = failMessage;
            accuseInFlight = false;
            SetAccuseInteractable(true);
            yield break;
        }

        accuseFinished = true;
        accuseInFlight = false;
        if (accuseResultText != null) accuseResultText.text = isKiller ? "체포 성공" : "오인 체포";
        Debug.Log($"[RoundBreakPanel] 지목 {suspectId} -> {(isKiller ? "정답" : "오답")}");

        yield return new WaitForSeconds(accuseResultDelay);

        // Ending 구역이 아직 없으면 RequestZone 이 경고만 하고 결과 문구가 남는다 (이번 범위에서는 그걸로 충분하다)
        GameFlowManager flow = GameFlowManager.Instance;
        if (flow != null) flow.RequestEnding(isKiller);

        // 엔딩으로 넘어가지 못해 화면이 남아 있으면 닫을 수는 있게 한다 (다시 지목하면 ALREADY_ACCUSED 로 같은 결과)
        if (closeButton != null) closeButton.interactable = true;
    }

    private void SetAccuseInteractable(bool interactable)
    {
        for (int i = 0; i < accuseSuspectButtons.Length; i++)
        {
            if (accuseSuspectButtons[i] != null) accuseSuspectButtons[i].interactable = interactable;
        }
        if (accuseConfirmButton != null) accuseConfirmButton.interactable = interactable;
        if (accuseCancelButton != null) accuseCancelButton.interactable = interactable;
        if (closeButton != null) closeButton.interactable = interactable;
    }

    // ---------------------------------------------------------------
    // 처음부터 다시 하기 (Game_Restart_Button.md 4장)
    // ---------------------------------------------------------------

    private void EnsureRestartSubscribed()
    {
        if (gameRestart == null) gameRestart = FindObjectOfType<GameRestart>(true);
        if (gameRestart == subscribedRestart) return;

        if (subscribedRestart != null)
        {
            subscribedRestart.OnProgress -= HandleRestartProgress;
            subscribedRestart.OnFinished -= HandleRestartFinished;
        }
        if (gameRestart != null)
        {
            gameRestart.OnProgress += HandleRestartProgress;
            gameRestart.OnFinished += HandleRestartFinished;
        }
        subscribedRestart = gameRestart;
    }

    // "처음부터 다시": 확인 화면을 연다. 지목 화면이 열려 있으면 먼저 닫는다
    private void OnClickRestart()
    {
        if (restartInFlight || accuseInFlight || nextRoundInFlight) return;
        if (restartConfirmPanel == null)
        {
            Debug.LogWarning("[RoundBreakPanel] restartConfirmPanel 이 연결되지 않아 확인 화면을 열 수 없습니다.", this);
            return;
        }

        if (accusePanel != null && accusePanel.activeSelf)
        {
            selectedAccuseIndex = -1;
            accusePanel.SetActive(false);
        }

        if (restartConfirmText != null) restartConfirmText.text = RestartConfirmMessage;
        SetRestartStatus("");
        restartConfirmPanel.SetActive(true);
    }

    // "다시 시작": 실제 초기화. 끝날 때까지 두 버튼·닫기·L 키를 막는다
    private void OnClickRestartConfirm()
    {
        // nextRoundInFlight: "2라운드 시작" 응답을 기다리는 중에는 시작하지 않는다.
        // /api/round/next 와 /api/reset-tension 이 동시에 나가면 도착 순서에 따라 초기화 뒤 서버가 round 2 로 남는다.
        if (restartInFlight || nextRoundInFlight) return;

        EnsureRestartSubscribed();
        if (gameRestart == null)
        {
            Debug.LogWarning("[RoundBreakPanel] 씬에 GameRestart 가 없어 초기화할 수 없습니다.", this);
            SetRestartStatus(RestartFailedMessage);
            return;
        }
        if (gameRestart.IsRunning) return;

        restartInFlight = true;
        SetRestartInteractable(false);
        SetRestartStatus("");
        gameRestart.RestartGame();   // 실패는 OnFinished(false) 로 돌아온다
    }

    private void OnClickRestartCancel()
    {
        if (restartInFlight) return;
        if (restartConfirmPanel != null) restartConfirmPanel.SetActive(false);
        SetRestartStatus("");
    }

    private void HandleRestartProgress(string message)
    {
        SetRestartStatus(message);
    }

    private void HandleRestartFinished(bool ok)
    {
        restartInFlight = false;
        SetRestartInteractable(true);

        if (ok)
        {
            // 성공하면 곧바로 씬이 다시 불리므로 정리할 것이 없다.
            // reloadSceneOnSuccess 를 꺼 둔 경우에만 확인 화면을 닫아 준다.
            if (restartConfirmPanel != null) restartConfirmPanel.SetActive(false);
            return;
        }

        SetRestartStatus(RestartFailedMessage);
    }

    // 초기화 중에는 서버 상태를 바꾸는 버튼을 모두 잠근다 ("2라운드 시작" 요청 중과 같은 방식)
    private void SetRestartInteractable(bool interactable)
    {
        if (restartButton != null) restartButton.interactable = interactable;
        if (restartConfirmButton != null) restartConfirmButton.interactable = interactable;
        if (restartCancelButton != null) restartCancelButton.interactable = interactable;
        if (closeButton != null) closeButton.interactable = interactable;
        if (nextRoundButton != null) nextRoundButton.interactable = interactable && !nextRoundInFlight;
        if (accuseButton != null) accuseButton.interactable = interactable;
    }

    private void SetRestartStatus(string message)
    {
        if (restartStatusText == null)
        {
            SetStatus(message);
            return;
        }
        restartStatusText.text = message ?? "";
        restartStatusText.gameObject.SetActive(!string.IsNullOrEmpty(restartStatusText.text));
    }

    // ---------------------------------------------------------------
    // 도우미
    // ---------------------------------------------------------------

    private void SetStatus(string message)
    {
        if (statusText == null)
        {
            if (!string.IsNullOrEmpty(message)) Debug.LogWarning($"[RoundBreakPanel] {message}");
            return;
        }
        statusText.text = message ?? "";
        statusText.gameObject.SetActive(!string.IsNullOrEmpty(statusText.text));
    }

    private void WarnMissingHudOnce()
    {
        if (warnedMissingHud) return;
        warnedMissingHud = true;
        Debug.LogWarning("[RoundBreakPanel] hudText 가 연결되지 않아 라운드 상시 표시를 하지 않습니다.", this);
    }

    // 채팅·메모 입력 중에는 L 키를 무시한다 (NotebookToggle 과 같은 판정)
    private static bool IsTypingInInputField()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        GameObject selected = eventSystem.currentSelectedGameObject;
        if (selected == null) return false;

        TMP_InputField tmpInput = selected.GetComponent<TMP_InputField>();
        if (tmpInput != null && tmpInput.isFocused) return true;

        InputField legacyInput = selected.GetComponent<InputField>();
        return legacyInput != null && legacyInput.isFocused;
    }

    private static T ParseJson<T>(string json) where T : class
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return JsonUtility.FromJson<T>(json);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[RoundBreakPanel] JSON 해석 실패: {e.Message}");
            return null;
        }
    }
}
