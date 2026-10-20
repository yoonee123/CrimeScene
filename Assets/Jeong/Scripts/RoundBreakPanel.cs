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
/// + 위 [기록] 아이콘으로 열기(심문실에서는 언제든 — 심문 중에는 보기 전용)·부제·용의자 초상화와 쓴 질문·대화 말풍선·지목 카드
///   (Docs/Specs/Interrogation_Guide_Record.md 4장).
///   새 필드는 모두 선택이다 — 비어 있으면 그 부분은 지금 동작 그대로다 (말풍선 셋 중 하나라도 비면 logText).
/// 오브젝트는 통합이 만들고 이 스크립트는 참조만 받는다. 버튼 OnClick 은 이 스크립트가 Awake 에서 붙인다 (인스펙터 OnClick 에 따로 넣지 않는다).
/// 이 컴포넌트는 항상 켜져 있는 오브젝트(심문실 구역 Canvas 아래)에 붙이고, panel 은 그 자식으로 둔다 — panel 에 붙이면 닫힌 동안 자동 열림·상시 표시가 돌지 않는다.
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
    [Tooltip("화면 밖 상시 표시. 심문 중 '1라운드 · 남은 질문 32', 쉬는 시간·종료는 아래 두 문구")]
    [SerializeField] private TMP_Text hudText;
    [Tooltip("⚠ 확인 필요: 쉬는 시간 상시 표시")]
    [SerializeField] private string hudBreakText = "쉬는 시간 · 위 [기록]에서 2라운드 시작";
    [Tooltip("⚠ 확인 필요: 심문 종료 상시 표시")]
    [SerializeField] private string hudFinalText = "심문 종료 · 위 [기록]에서 범인 지목";

    [Header("제목·부제 (Interrogation_Guide_Record.md 4-3)")]
    [Tooltip("⚠ 확인 필요: 심문 종료 제목")]
    [SerializeField] private string finalTitle = "심문 종료 — 범인을 지목하세요";
    [Tooltip("제목 아래 한 줄 (선택)")]
    [SerializeField] private TMP_Text subtitleText;
    [Tooltip("⚠ 확인 필요: 쉬는 시간 부제")]
    [SerializeField] private string breakSubtitle = "기록을 읽고 국과수 감정 결과를 확인하세요";
    [Tooltip("⚠ 확인 필요: 심문 종료 부제")]
    [SerializeField] private string finalSubtitle = "더 질문할 수 없습니다. 기록을 보고 범인을 지목하세요";
    [Tooltip("⚠ 확인 필요: 그 밖(라운드 진행 중·라운드 정보 없음)의 부제")]
    [SerializeField] private string defaultSubtitle = "용의자와 나눈 대화";
    [Tooltip("⚠ 확인 필요: 심문 중(보기 전용)의 부제. 다른 부제보다 먼저")]
    [SerializeField] private string viewOnlySubtitle = "심문 중에는 기록만 볼 수 있습니다";

    // 기록 화면을 여닫는 키(옛 openKey = L)는 없앴다 (Interrogation_Guide_Record.md 4-1, 2026-10-15 사용자 "L 버튼은 빼기로 했다").
    // 필드째 지웠으므로 씬에 남은 직렬화 값(openKey: 108)은 읽히지 않는다. 2026-10-20 부터 R 키가 [기록] 아이콘과 같이 연다·닫는다
    // (QA_Fix_Flow_Ending.md 4장, 코드 고정 — 입력칸에 글자를 치는 중이면 무시)

    [Header("[기록] 아이콘으로 열기 (4-1) — 심문실에서는 언제든, 심문 중에는 보기 전용")]
    [Tooltip("그래도 열고 닫을 수 없을 때 잠깐 보이는 안내 (선택). panel 밖(늘 보이는 곳)에 둔다. 비어 있으면 로그만")]
    [SerializeField] private TMP_Text blockedNoticeText;
    [SerializeField] private float blockedNoticeSeconds = 2f;
    [Tooltip("⚠ 확인 필요: 심문실 밖에서 눌렀을 때")]
    [SerializeField] private string blockedByZoneMessage = "심문실에서만 열 수 있습니다";
    [Tooltip("⚠ 확인 필요: 지목·2라운드 시작·처음부터 다시 요청이 진행 중이라 닫을 수 없을 때")]
    [SerializeField] private string blockedByRequestMessage = "요청을 처리하는 중입니다. 잠시 뒤에 다시 눌러 주세요";

    [Header("용의자 목록 (4-4) — 모두 선택")]
    [Tooltip("탭 초상화 5개. suspectIds 와 같은 순서. Resources/SuspectPortraits/<id> 가 없으면 그 Image 를 숨긴다")]
    [SerializeField] private Image[] suspectPortraits = new Image[SuspectCount];
    [Tooltip("탭의 쓴 질문 5개. 이번 라운드 남은 질문을 모르면 숨긴다")]
    [SerializeField] private TMP_Text[] suspectCountTexts = new TMP_Text[SuspectCount];
    [Tooltip("⚠ 확인 필요: 쓴 질문. {0} 이번 라운드에 쓴 수, {1} 라운드당 질문 수")]
    [SerializeField] private string questionCountFormat = "질문 {0}/{1}";
    [Tooltip("켜면 탭 버튼 Image 색을 아래 두 색으로 바꾼다. 꺼 두면 지금처럼 (연결 전 씬의 모습을 바꾸지 않게)")]
    [SerializeField] private bool applyRowColors = false;
    [SerializeField] private Color selectedRowColor = new Color32(0x1B, 0x3A, 0x54, 0xFF);
    [SerializeField] private Color normalRowColor = new Color32(0x1B, 0x3A, 0x54, 0x00);

    [Header("대화 말풍선 (4-5) — 셋 다 연결되면 말풍선, 하나라도 비면 위 logText")]
    [Tooltip("말풍선을 담을 부모 (VerticalLayoutGroup, 보통 logScrollRect 의 content)")]
    [SerializeField] private Transform logContent;
    [Tooltip("대화창(UNITY-255)의 ChatBubble_Player")]
    [SerializeField] private GameObject playerBubblePrefab;
    [Tooltip("대화창(UNITY-255)의 ChatBubble_Suspect. 그 용의자 초상화를 붙인다")]
    [SerializeField] private GameObject suspectBubblePrefab;
    [Tooltip("라운드 구분 줄·안내 한 줄 (선택, ChatBubble_System). 비어 있으면 용의자 말풍선을 초상화 없이 쓴다")]
    [SerializeField] private GameObject systemBubblePrefab;
    [Tooltip("대화 머리글 (선택). 탭을 바꿀 때 '한미녀와의 대화' 처럼 바뀐다")]
    [SerializeField] private TMP_Text logHeaderText;
    [Tooltip("⚠ 확인 필요: 대화 머리글. {0} 이름, {1} 받침에 맞춘 '와'/'과'")]
    [SerializeField] private string logHeaderFormat = "{0}{1}의 대화";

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
    [Tooltip("쓰지 않음(2026-10-20) — 지목 결과 문구('체포 성공'·'오인 체포')는 빼고 바로 엔딩으로 간다. 실패 문구에만 쓴다")]
    [SerializeField] private TMP_Text accuseResultText;
    [Tooltip("쓰지 않음(2026-10-20) — 지목 뒤 기다리지 않고 바로 엔딩으로 간다")]
    [SerializeField] private float accuseResultDelay = 2f;
    [Tooltip("한지호 지목 UI(UNITY-71)로 바꿔 끼울 때 켠다. 켜면 '지목하기' 가 최소 지목 화면 대신 onAccuseRequested 를 부른다")]
    [SerializeField] private bool useExternalAccuseUI = false;
    [SerializeField] private UnityEvent onAccuseRequested = new UnityEvent();

    [Header("지목 카드 (4-6) — 모두 선택")]
    [Tooltip("지목 카드 초상화 5개. suspectIds 와 같은 순서. 초상화가 없으면 그 Image 를 숨긴다")]
    [SerializeField] private Image[] accusePortraits = new Image[SuspectCount];
    [Tooltip("지목 카드 이름 5개. 이름 출처는 대화 기록과 같다 (suspectNames → 탭 버튼 글자 → suspect_id)")]
    [SerializeField] private TMP_Text[] accuseNameTexts = new TMP_Text[SuspectCount];
    [Tooltip("켜면 지목 카드 버튼 Image 색으로 고른 용의자를 강조한다. 꺼 두면 지금처럼")]
    [SerializeField] private bool applyAccuseColors = false;
    [SerializeField] private Color accuseSelectedColor = new Color32(0xC8, 0x89, 0x3A, 0xFF);
    [SerializeField] private Color accuseNormalColor = new Color32(0x2E, 0x58, 0x77, 0xFF);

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

    // Resources 아래 초상화 폴더. <폴더>/<suspect_id> 로 찾는다 (수첩·대화창과 같은 경로)
    private const string PortraitResourceFolder = "SuspectPortraits";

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
    // 막힘 안내를 숨길 시각 (Time.unscaledTime). 보이지 않으면 -1
    private float blockedNoticeUntil = -1f;
    // 이 스크립트가 logContent 아래에 만든 말풍선. logContent 의 다른 자식은 건드리지 않는다
    private readonly List<GameObject> logBubbles = new List<GameObject>();
    // suspect_id → 초상화. 없는 것도 null 로 넣어 두어 Resources.Load 를 반복하지 않는다
    private readonly Dictionary<string, Sprite> portraitCache = new Dictionary<string, Sprite>();

    // 마지막으로 그린 화면이 보기 전용이었는지. 열린 동안 바뀌면 다시 그린다
    private bool shownViewOnly;
    // 보기 전용이라 "처음부터 다시" 를 이 스크립트가 숨겼는지
    private bool restartHiddenForViewOnly;
    // 지금 탭의 기록(또는 실패 문구)을 한 번이라도 그렸는지. 아직 "불러오는 중" 이면 false
    private bool historyDrawn;

    // 말풍선 셋이 다 연결됐는지 (4-5). 하나라도 비면 logText 경로 그대로
    private bool UseBubbles => logContent != null && playerBubblePrefab != null && suspectBubblePrefab != null;

    // 보기 전용 (4-1): 심문 중인데 좌석 대기가 아니다 = 용의자가 앉아 있거나 드나드는 중, 또는 앉고 일어나는 연출 중.
    // 자동 열림(CanAutoOpen)은 이때 열지 않으므로, 이 상태의 화면은 [기록] 아이콘으로 연 것뿐이다
    private bool IsViewOnly => interManager != null && interManager.IsInterrogating && !interManager.IsSeatWaiting;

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
            Debug.LogWarning("[RoundBreakPanel] panel 이 이 컴포넌트와 같은 오브젝트입니다. 닫힌 동안 자동 열림·상시 표시가 동작하지 않으니 컴포넌트를 항상 켜진 부모로 옮기세요.", this);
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
        if (blockedNoticeText != null) blockedNoticeText.gameObject.SetActive(false);

        // 말풍선으로 그릴 때는 텍스트 기록을 쓰지 않는다. 씬에 남은 글이 보이지 않게 숨긴다 (말풍선 부모를 품은 오브젝트면 그대로 둔다)
        if (UseBubbles && logText != null && !logContent.IsChildOf(logText.transform)) logText.gameObject.SetActive(false);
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
        HideBlockedNotice();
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

        // 심문 중(보기 전용)에 연 화면은 용의자가 나가면 [지목하기]·[2라운드 시작] 등이 다시 보여야 한다
        if (IsOpen && IsViewOnly != shownViewOnly) RefreshView();

        if (IsOpen) KeepChatInputReleased();

        // R 키 = [기록] 아이콘 (QA_Fix_Flow_Ending.md 4장). 입력칸에 글자를 치는 중이면 글자로 둔다
        if (Input.GetKeyDown(KeyCode.R) && !IsTypingInInputField()) ToggleFromButton();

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

        UpdateBlockedNotice();
        UpdateHud();
    }

    // TMP 입력창은 ActivateInputField 뒤 자기 LateUpdate 에서 선택·포커스를 잡는다. 실행 순서가 그 뒤면 같은 프레임에 바로 뺀다
    // (앞이면 다음 프레임 Update 가 뺀다) — 입력이 새어 들어갈 틈을 한 프레임 안으로 줄인다
    private void LateUpdate()
    {
        if (IsOpen) KeepChatInputReleased();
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
        HideBlockedNotice();
        ReleaseInputFocus();
        UIFocus.Acquire(this);

        RoundState.Instance?.Refresh();
        RefreshView();

        // 심문 중에 열면 앉아 있는 용의자 탭부터 (ShowTab 이 기록을 새로 받으므로 지금 대화까지 보인다)
        int first = IsViewOnly && interManager.IsSuspectPresent && chatManager != null ? IndexOf(chatManager.currentSuspectId) : -1;
        if (first < 0) first = IndexOf(lastInterrogatedId);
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
        RestoreChatInputFocus();
    }

    // 닫기 버튼. "2라운드 시작"·초기화 요청 중에는 닫지 않는다 — 응답 전에 닫으면 phase 가 아직 Break 라 선택 UI 로 돌아가지 못한다 (S3 F2)
    private void OnClickClose()
    {
        if (nextRoundInFlight || restartInFlight) return;
        Close();
    }

    /// <summary>
    /// 위 [기록] 아이콘 OnClick (4-1). 심문실 구역이면 언제든 연다 — 용의자가 앉아 있거나 드나드는 중에도(그때는 보기 전용).
    /// 진행 중 요청이 있으면 닫지 않는다. 열거나 닫을 수 없으면 짧은 안내를 띄운다. R 키도 여기로 온다 (L 키는 2026-10-15 에 없앴고 R 은 2026-10-20 에 넣었다)
    /// </summary>
    public void ToggleFromButton()
    {
        if (IsOpen)
        {
            if (accuseInFlight || nextRoundInFlight || restartInFlight)
            {
                ShowBlockedNotice(blockedByRequestMessage);
                return;
            }
            Close();
            return;
        }

        if (!IsInInterrogationZone())
        {
            ShowBlockedNotice(blockedByZoneMessage);
            return;
        }

        // 수첩이 열려 있으면 닫고 연다 — 조작 차단을 쥔 화면 둘이 겹치지 않게
        if (notebookToggle != null && notebookToggle.IsOpen) notebookToggle.Close();
        Open();
    }

    // 대화 입력창(또는 다른 입력칸)에 키보드 포커스가 남아 있으면 뺀다 — 기록을 보는 동안 타이핑이 입력창으로 가지 않게 (4-1)
    private static void ReleaseInputFocus()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || eventSystem.currentSelectedGameObject == null) return;

        GameObject selected = eventSystem.currentSelectedGameObject;
        if (selected.GetComponent<TMP_InputField>() != null || selected.GetComponent<InputField>() != null)
        {
            eventSystem.SetSelectedGameObject(null);
        }
    }

    // 열린 동안 대화 입력창이 다시 선택·활성되면 뺀다 (S3 F2). 용의자 입장 중에 열면 착석 순간 Inter_UI.SetupInterrogationUI·SetInputLocked(false) 가
    // ActivateInputField 를 불러, 기록 화면이 열린 채 타이핑·Enter(InputFieldEnterSubmit)가 뒤의 대화창으로 나간다.
    // 대화 입력창만 본다 — ReleaseInputFocus 처럼 모든 입력칸을 비우면 기록 화면 위에 연 수첩의 메모 입력칸까지 빼앗는다
    private void KeepChatInputReleased()
    {
        TMP_InputField input = chatManager != null ? chatManager.inputField : null;
        if (input == null) return;

        EventSystem eventSystem = EventSystem.current;
        bool selected = eventSystem != null && eventSystem.currentSelectedGameObject == input.gameObject;
        if (!selected && !input.isFocused) return;

        input.DeactivateInputField();
        if (selected) eventSystem.SetSelectedGameObject(null);
    }

    // 닫은 뒤 아래에 대화창이 보이면(용의자가 앉아 있음) 입력창에 포커스를 돌려준다 — 바로 이어서 물을 수 있게.
    // 잠긴 입력창(interactable 꺼짐)·숨은 대화창이면 건드리지 않는다. ChatManager 는 공개 필드 inputField 만 읽는다
    private void RestoreChatInputFocus()
    {
        if (interManager == null || !interManager.IsSuspectPresent || chatManager == null) return;

        TMP_InputField input = chatManager.inputField;
        if (input == null || !input.isActiveAndEnabled || !input.interactable) return;

        input.Select();
        input.ActivateInputField();
    }

    private void ShowBlockedNotice(string message)
    {
        if (blockedNoticeText == null)
        {
            Debug.Log($"[RoundBreakPanel] 기록 화면을 열 수 없습니다: {message}");
            return;
        }

        blockedNoticeText.text = message ?? "";
        blockedNoticeText.gameObject.SetActive(true);
        blockedNoticeUntil = Time.unscaledTime + Mathf.Max(0f, blockedNoticeSeconds);
    }

    private void UpdateBlockedNotice()
    {
        if (blockedNoticeUntil >= 0f && Time.unscaledTime >= blockedNoticeUntil) HideBlockedNotice();
    }

    private void HideBlockedNotice()
    {
        blockedNoticeUntil = -1f;
        if (blockedNoticeText != null && blockedNoticeText.gameObject.activeSelf) blockedNoticeText.gameObject.SetActive(false);
    }

    private bool CanAutoOpen()
    {
        if (!IsInInterrogationZone()) return false;
        if (interManager == null) return true;
        if (!interManager.IsInterrogating) return true;   // 서 있으면 바로 연다
        return interManager.IsSeatWaiting;                // 앉아 있던 용의자가 퇴장한 뒤
    }

    // 현재 선택된 UI 오브젝트가 포커스된 입력창(TMP_InputField 또는 InputField)인지 — R 키가 채팅·메모 입력 중에 오작동하지 않게.
    // NotebookToggle.IsTypingInInputField 와 같은 방식 (그 파일은 고치지 않는다)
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

        // 질문을 보낸 직후 기록을 열었으면 답이 온 뒤 그 탭을 조용히 다시 받는다 (4-1, 맨 아래로 — 새 답이 보이게)
        if (data == null || data.evidenceRejected || !IsOpen || !isActiveAndEnabled) return;
        if (currentTab < 0 || currentTab >= suspectIds.Length || suspectIds[currentTab] != suspectId) return;
        StartCoroutine(FetchHistoryRoutine(suspectId, ++historyRequestToken, true));
    }

    private void RefreshView()
    {
        RoundState round = RoundState.Instance;
        bool ready = round != null && round.IsReady;

        if (titleText != null)
        {
            if (!ready) titleText.text = "대화 기록";
            else if (round.Phase == RoundPhase.Break) titleText.text = $"{round.Round}라운드 종료 — 쉬는 시간";
            else if (round.Phase == RoundPhase.Final) titleText.text = finalTitle;
            else titleText.text = $"{round.Round}라운드 진행 중";
        }

        // 심문 중(보기 전용)에는 서버 상태를 바꾸는 버튼을 숨긴다 (Interrogation_Guide_Record.md 4-1)
        bool viewOnly = IsViewOnly;
        shownViewOnly = viewOnly;

        if (subtitleText != null)
        {
            if (viewOnly) subtitleText.text = viewOnlySubtitle;
            else if (!ready) subtitleText.text = defaultSubtitle;
            else if (round.Phase == RoundPhase.Break) subtitleText.text = breakSubtitle;
            else if (round.Phase == RoundPhase.Final) subtitleText.text = finalSubtitle;
            else subtitleText.text = defaultSubtitle;
        }

        RefreshSuspectRows();

        if (nextRoundButton != null)
        {
            nextRoundButton.gameObject.SetActive(ready && round.Phase == RoundPhase.Break && !viewOnly);
            nextRoundButton.interactable = !nextRoundInFlight;
        }
        if (accuseButton != null) accuseButton.gameObject.SetActive(ready && round.CanAccuse && !viewOnly);

        // "처음부터 다시" 는 라운드·단계와 무관하게 늘 보인다 (4-6). 초기화 중에만 눌리지 않는다.
        // 심문 중(보기 전용)에는 숨긴다 — 답을 기다리는 채팅 요청이 초기화 뒤에 서버 상태를 다시 쓸 수 있다 (GameRestart 는 채팅을 기다리지 않는다)
        if (restartButton != null)
        {
            // 이 스크립트가 숨긴 것만 다시 보인다 (씬에서 꺼 둔 버튼은 건드리지 않는다)
            if (viewOnly && restartButton.gameObject.activeSelf)
            {
                restartButton.gameObject.SetActive(false);
                restartHiddenForViewOnly = true;
            }
            else if (!viewOnly && restartHiddenForViewOnly)
            {
                restartButton.gameObject.SetActive(true);
                restartHiddenForViewOnly = false;
            }
            restartButton.interactable = !restartInFlight;
        }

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
        if (round.Phase == RoundPhase.Break)
        {
            text = hudBreakText ?? "";
        }
        else if (round.Phase == RoundPhase.Final)
        {
            text = hudFinalText ?? "";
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
        ApplyRowColors();
        SetLogHeader(suspectIds[index]);

        historyDrawn = false;
        if (UseBubbles) ShowLogNotice(LoadingMessage);
        else if (logText != null) logText.text = LoadingMessage;
        if (isActiveAndEnabled) StartCoroutine(FetchHistoryRoutine(suspectIds[index], ++historyRequestToken));
    }

    // scrollToEnd: 답이 와서 조용히 다시 받을 때는 맨 아래(새 답)로, 탭을 바꿀 때는 지금처럼 맨 위로
    private IEnumerator FetchHistoryRoutine(string suspectId, int token, bool scrollToEnd = false)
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

            // 조용히 다시 받다가 실패하면 보이던 기록을 그대로 둔다 (첫 조회를 밀어내 아직 "불러오는 중" 이면 실패 문구를 보인다)
            if (scrollToEnd && historyDrawn && (data == null || !data.success)) yield break;
            historyDrawn = true;

            if (UseBubbles)
            {
                if (data != null && data.success) DrawHistoryBubbles(suspectId, data.turns);
                else ShowLogNotice(LoadFailedMessage);
                ScrollLog(scrollToEnd);
                yield break;
            }

            if (logText == null) yield break;
            logText.text = data != null && data.success ? FormatHistory(suspectId, data.turns) : LoadFailedMessage;
            if (logScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                logScrollRect.verticalNormalizedPosition = scrollToEnd ? 0f : 1f;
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
                sb.Append(RoundDivider(turn.round)).Append('\n');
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

    // 라운드 머리글. 옛 기록(round 없음 -> 0)은 "이전 기록"
    private static string RoundDivider(int round)
    {
        return round > 0 ? $"— {round}라운드 —" : "— 이전 기록 —";
    }

    // ---------------------------------------------------------------
    // 대화 말풍선 (4-5) — UseBubbles 일 때만
    // ---------------------------------------------------------------

    // 라운드가 바뀌는 곳에 구분 줄, 플레이어 줄은 플레이어 말풍선, 용의자 줄은 용의자 말풍선 + 그 용의자 초상화
    private void DrawHistoryBubbles(string suspectId, List<HistoryTurn> turns)
    {
        ClearLogBubbles();

        Sprite portrait = LoadPortrait(suspectId);
        int header = int.MinValue;
        foreach (HistoryTurn turn in turns ?? new List<HistoryTurn>())
        {
            if (turn == null) continue;
            if (turn.round != header)
            {
                AddLogBubble(SystemBubblePrefab, RoundDivider(turn.round), null);
                header = turn.round;
            }

            if (turn.role == "player") AddLogBubble(playerBubblePrefab, PlayerBubbleText(turn), null);
            else AddLogBubble(suspectBubblePrefab, turn.text, portrait);
        }

        if (logBubbles.Count == 0) ShowLogNotice(EmptyLogMessage);
    }

    // 증거 줄은 대화창에서 보낸 모양 그대로 "[증거 제시: 이름]" + 다음 줄에 질문 (ChatManager.OnClickSend 의 displayMessage)
    private static string PlayerBubbleText(HistoryTurn turn)
    {
        if (string.IsNullOrEmpty(turn.item_id)) return turn.text;

        string evidence = $"[증거 제시: {ItemNameOf(turn.item_id)}]";
        string spoken = SpokenPartOfEvidenceTurn(turn.text);
        return string.IsNullOrEmpty(spoken) ? evidence : $"{evidence}\n\"{spoken}\"";
    }

    // 불러오는 중·기록 없음·실패 안내 한 줄
    private void ShowLogNotice(string message)
    {
        ClearLogBubbles();
        AddLogBubble(SystemBubblePrefab, message, null);
    }

    private GameObject SystemBubblePrefab => systemBubblePrefab != null ? systemBubblePrefab : suspectBubblePrefab;

    // 프리팹 루트에 ChatBubble 이 있으면 그것으로 글·초상화를 넣고, 없으면 첫 글자칸에 넣는다 (ChatManager.CreateMessage 와 같은 방식)
    private void AddLogBubble(GameObject prefab, string text, Sprite avatar)
    {
        if (prefab == null || logContent == null) return;

        GameObject bubble = Instantiate(prefab, logContent);
        ChatBubble chatBubble = bubble.GetComponent<ChatBubble>();
        if (chatBubble != null)
        {
            chatBubble.Set(text, avatar);
        }
        else
        {
            TMP_Text label = bubble.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = text;
        }
        logBubbles.Add(bubble);
    }

    // 이 스크립트가 만든 말풍선만 지운다. Destroy 는 프레임 끝이라 같은 프레임에 다시 그린 것과 겹치지 않게 먼저 끈다
    private void ClearLogBubbles()
    {
        foreach (GameObject bubble in logBubbles)
        {
            if (bubble == null) continue;
            bubble.SetActive(false);
            Destroy(bubble);
        }
        logBubbles.Clear();
    }

    // 맨 위(탭을 바꿀 때) 또는 맨 아래(답이 와서 다시 받을 때)
    private void ScrollLog(bool toEnd)
    {
        if (logScrollRect == null) return;
        Canvas.ForceUpdateCanvases();
        logScrollRect.verticalNormalizedPosition = toEnd ? 0f : 1f;
    }

    // "한미녀와의 대화". 이름 끝 글자 받침에 따라 와/과
    private void SetLogHeader(string suspectId)
    {
        if (logHeaderText == null) return;
        string name = NameOf(suspectId);
        logHeaderText.text = SafeFormat(logHeaderFormat, name, HasFinalConsonant(name) ? "과" : "와");
    }

    private static bool HasFinalConsonant(string word)
    {
        if (string.IsNullOrEmpty(word)) return false;
        char last = word[word.Length - 1];
        return last >= '가' && last <= '힣' && (last - '가') % 28 != 0;
    }

    // ---------------------------------------------------------------
    // 용의자 목록·지목 카드 (4-4·4-6)
    // ---------------------------------------------------------------

    // 탭 초상화와 쓴 질문. 쓴 질문 = 라운드당 질문 - 이번 라운드 남은 질문 (RoundState: GET /api/round 의 suspects[].questions_left, 채팅 응답마다 갱신)
    private void RefreshSuspectRows()
    {
        RoundState round = RoundState.Instance;
        for (int i = 0; i < suspectIds.Length; i++)
        {
            Image portrait = ElementAt(suspectPortraits, i);
            if (portrait != null) ApplyPortrait(portrait, suspectIds[i]);

            TMP_Text count = ElementAt(suspectCountTexts, i);
            if (count == null) continue;

            int left = round != null ? round.QuestionsLeft(suspectIds[i]) : -1;
            bool known = left >= 0;
            if (count.gameObject.activeSelf != known) count.gameObject.SetActive(known);
            if (known) count.text = SafeFormat(questionCountFormat, Mathf.Max(0, round.QuestionsPerRound - left), round.QuestionsPerRound);
        }
        ApplyRowColors();
    }

    // 고른 탭은 selectedRowColor, 나머지는 normalRowColor (탭 버튼 Image 색). applyRowColors 가 꺼져 있으면 건드리지 않는다
    private void ApplyRowColors()
    {
        if (!applyRowColors) return;
        for (int i = 0; i < suspectButtons.Length; i++)
        {
            Button button = suspectButtons[i];
            if (button != null && button.image != null) button.image.color = i == currentTab ? selectedRowColor : normalRowColor;
        }
    }

    // 지목 카드 초상화·이름. 지목 화면을 열 때마다 채운다
    private void RefreshAccuseCards()
    {
        for (int i = 0; i < suspectIds.Length; i++)
        {
            Image portrait = ElementAt(accusePortraits, i);
            if (portrait != null) ApplyPortrait(portrait, suspectIds[i]);

            TMP_Text nameText = ElementAt(accuseNameTexts, i);
            if (nameText != null) nameText.text = NameOf(suspectIds[i]);
        }
        ApplyAccuseColors();
    }

    private void ApplyAccuseColors()
    {
        if (!applyAccuseColors) return;
        for (int i = 0; i < accuseSuspectButtons.Length; i++)
        {
            Button button = accuseSuspectButtons[i];
            if (button != null && button.image != null) button.image.color = i == selectedAccuseIndex ? accuseSelectedColor : accuseNormalColor;
        }
    }

    // 초상화가 없으면 그 Image 를 숨긴다
    private void ApplyPortrait(Image image, string suspectId)
    {
        Sprite sprite = LoadPortrait(suspectId);
        if (sprite != null) image.sprite = sprite;
        bool show = sprite != null;
        if (image.gameObject.activeSelf != show) image.gameObject.SetActive(show);
    }

    // 용의자 초상화. 용의자별로 한 번만 읽는다 (수첩·대화창과 같은 경로·같은 방식)
    private Sprite LoadPortrait(string suspectId)
    {
        if (string.IsNullOrEmpty(suspectId)) return null;
        if (portraitCache.TryGetValue(suspectId, out Sprite cached)) return cached;

        Sprite sprite = Resources.Load<Sprite>($"{PortraitResourceFolder}/{suspectId}");
        if (sprite == null) Debug.Log($"[RoundBreakPanel] 초상화 없음: Resources/{PortraitResourceFolder}/{suspectId}");
        portraitCache[suspectId] = sprite;
        return sprite;
    }

    private static T ElementAt<T>(T[] items, int index) where T : Object
    {
        return items != null && index >= 0 && index < items.Length ? items[index] : null;
    }

    // 인스펙터 서식이 잘못돼도 매 갱신마다 예외가 나지 않게 한다
    private static string SafeFormat(string format, params object[] args)
    {
        try
        {
            return string.Format(format ?? "", args);
        }
        catch (System.FormatException)
        {
            return string.Join(" ", args);
        }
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
            TMP_Text label = TabNameLabel(index);
            if (label != null && !string.IsNullOrEmpty(label.text)) return label.text;
        }
        return suspectId;
    }

    // 탭 버튼의 첫 글자칸. 탭 안에 쓴 질문 칸(suspectCountTexts)이 있으면 그것은 이름이 아니므로 건너뛴다
    private TMP_Text TabNameLabel(int index)
    {
        TMP_Text countText = ElementAt(suspectCountTexts, index);
        if (countText == null) return suspectButtons[index].GetComponentInChildren<TMP_Text>(true);

        foreach (TMP_Text label in suspectButtons[index].GetComponentsInChildren<TMP_Text>(true))
        {
            if (label != countText) return label;
        }
        return null;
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
        RefreshAccuseCards();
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
        ApplyAccuseColors();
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
        Debug.Log($"[RoundBreakPanel] 지목 {suspectId} -> {(isKiller ? "정답" : "오답")}");

        // 결과 문구·대기 없이 바로 엔딩으로 간다 (QA_Fix_Flow_Ending.md 3장, 2026-10-20 사용자 결정)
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

    // "다시 시작": 실제 초기화. 끝날 때까지 두 버튼·닫기를 막는다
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
