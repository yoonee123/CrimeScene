using System.Collections;
using UnityEngine;

public class Inter_Manager : MonoBehaviour
{
    [Header("플레이어")]
    public Transform player;

    [Header("심문석 위치")]
    public Transform approachPoint;
    public Transform seatPoint;

    [Header("플레이어 컨트롤러")]
    public PlayerController playerController;

    [Header("착석 연출")]
    [Tooltip("기억한 실제 높이(착석 시작 때의 PlayerController.GetCameraHeight)가 없을 때의 대체값")]
    public float standingCameraHeight = 1.6f;
    public float sittingCameraHeight = 1.2f;
    public float verticalRot = 10f;
    [Tooltip("의자 앞까지 이동 속도(m/s). 2026-10-07 미리보기에서 사용자 확정 1.5")]
    public float approachSpeed = 1.5f;
    [Tooltip("의자 앞이 아주 가까울 때도 쓰는 최소 이동 시간(초). 2026-10-07 미리보기에서 사용자 확정 0.8")]
    public float approachMinDuration = 0.8f;

    [Header("소리 (선택, Docs/Specs/Sound_Hookup.md 4장)")]
    [Tooltip("의자 앞까지 이동이 끝나고 앉기 시작할 때 한 번. 비우면 소리 없음. ⚠ 확인 필요 — 제안: 의자 끄는 소리")]
    [SerializeField] private AudioClip playerSitClip;

    // 착석 시작 때 기억한 실제 서 있는 카메라 높이 (Docs/Specs/Interrogation_Seating.md 4-3)
    private float rememberedStandingCameraHeight;
    private bool hasRememberedStandingCameraHeight;

    // 착석~기립 연출 동안 꺼 둔 플레이어 CharacterController. 다시 켜는 곳은 RestorePlayerCollision 하나다 (4-4)
    private CharacterController disabledPlayerCollision;

    [Header("UI 컴포넌트 연동")]
    public Inter_UI interrogationUI; // 심문 메인 UI
    public GameObject suspectSelectUI; // 용의자 선택 목록 UI 패널

    [Header("채팅 매니저 연동")]
    // 착석 시점에 심문 세션(POST /api/interrogation/start)을 여는 대상. 비어 있으면 FindObjectOfType 으로 보완
    public ChatManager chatManager;

    [Header("트리거 및 상태 관리")]
    public GameObject interrogationTrigger;
    private bool isInterrogating = false;
    private bool isPlayerSeated = false;
    private bool isSuspectSeated = false;
    private bool isEnding = false;
    private bool isDismissing = false;

    [Header("돌려보내기 입력")]
    [Tooltip("ESC 키로 앉아 있는 용의자를 돌려보낼지 여부 (닫기 버튼과 같은 규칙. 자리에서 일어나기는 '일어나기' 버튼만)")]
    [SerializeField] private bool endWithEscapeKey = true;
    [Tooltip("이 패널들 중 하나라도 활성 상태면 ESC 입력을 무시한다 (예: 수첩 패널)")]
    [SerializeField] private GameObject[] escapeBlockingPanels;

    [Header("용의자 퇴장 대기")]
    [Tooltip("용의자 퇴장 완료를 기다리는 최대 시간(초). 초과 시 다음 단계로 넘어간다")]
    [SerializeField] private float suspectLeaveTimeout = 10f;

    [Header("라운드제 (Docs/Specs/Interrogation_Rounds.md 4-5)")]
    [Tooltip("좌석 대기(플레이어 착석, 용의자 없음)에서만 보이는 '일어나기' 버튼. OnClick 을 StandUp 에 연결한다")]
    public GameObject standUpButton;
    [Tooltip("쉬는 시간·기록 화면. 쉬는 시간·종료 단계의 좌석 대기에서 선택 UI 대신 연다. 비어 있으면 FindObjectOfType 으로 보완")]
    public RoundBreakPanel roundBreakPanel;
    [Tooltip("⚠ 확인 필요(제안 4초): 이번 라운드 마지막 질문의 답을 받은 뒤 용의자를 자동으로 돌려보내기까지의 시간(초)")]
    [SerializeField] private float autoDismissDelay = 4f;

    // 잠긴 용의자를 돌려보내려 할 때의 안내 (명세 4-5 1)
    private const string DismissBlockedFormat = "아직 질문이 {0}개 남았습니다. 심문을 끝까지 마쳐야 합니다.";
    private const string WaitingReplyMessage = "답을 기다리는 중입니다.";

    private Coroutine seatRoutine;
    private Coroutine endRoutine;
    private Coroutine dismissRoutine;
    private Coroutine autoDismissRoutine;
    private SuspectEntrance[] cachedEntrances;
    private ChatManager subscribedChatManager;
    private RoundState subscribedRoundState;
    private NotebookToggle notebookToggle;

    // 응답 대기 중에 돌려보내기를 요청했는지 (S3 F1). 요청이 통신 실패(타임아웃 포함)로 끝나면 탈출구 판단으로 넘어간다
    private bool dismissPendingOnReply;

    // 직전 프레임에 채팅 입력창에 포커스가 있었는지 (S3 F5).
    // TMP_InputField 가 ESC 로 포커스를 먼저 풀 수 있어 이번 프레임 값만으로는 입력 중 ESC 를 놓친다
    private bool chatInputFocusedLastFrame;

    /// <summary>
    /// 심문 시작(StartInterrogation)부터 복귀 연출 완료까지 true
    /// </summary>
    public bool IsInterrogating => isInterrogating;

    /// <summary>
    /// 플레이어가 심문석에 앉아 있는지 (착석 연출 완료 ~ 기립 시작)
    /// </summary>
    public bool IsPlayerSeated => isPlayerSeated;

    /// <summary>
    /// 용의자가 앉아 있거나 입장·퇴장 중인지
    /// </summary>
    public bool IsSuspectPresent => isSuspectSeated || isDismissing || IsAnySuspectBusy(GetEntrances());

    /// <summary>
    /// 좌석 대기: 플레이어는 앉아 있고 용의자는 없다 (선택 UI 또는 쉬는 시간 화면을 보는 상태)
    /// </summary>
    public bool IsSeatWaiting => isInterrogating && isPlayerSeated && !isEnding && !IsSuspectPresent;

    /// <summary>
    /// 심문 UI 가 열릴 때 발행
    /// </summary>
    public event System.Action OnInterrogationStarted;

    /// <summary>
    /// 플레이어가 일어나 복귀 연출까지 끝난 뒤 발행 (돌려보내기에서는 발행하지 않는다)
    /// </summary>
    public event System.Action OnInterrogationEnded;

    /// <summary>
    /// 용의자를 돌려보내 퇴장이 끝난 뒤 발행. 플레이어는 앉아 있다
    /// </summary>
    public event System.Action OnSuspectDismissed;

    private void Start()
    {
        // 💡 [핵심] 게임 시작 시 UI들을 강제로 끄고 플레이어 상태를 100% 정상 이동 상태로 초기화!
        if (suspectSelectUI != null) suspectSelectUI.SetActive(false);
        if (interrogationUI != null && interrogationUI.mainPanel != null) interrogationUI.mainPanel.SetActive(false);

        isInterrogating = false;
        isPlayerSeated = false;
        isSuspectSeated = false;
        isEnding = false;
        isDismissing = false;
        if (standUpButton != null) standUpButton.SetActive(false);
        if (roundBreakPanel == null) roundBreakPanel = FindObjectOfType<RoundBreakPanel>(true);
        SubscribeChatManager();

        // 재시작 안전: 이전 실행에서 쥐고 있던 조작 차단이 있으면 해제한다.
        // 커서 잠금은 PlayerController.Update 가 IsBlocked 를 보고 다음 프레임에 맞춘다.
        UIFocus.Release(this);
    }

    private void OnEnable()
    {
        // 에디터에서 UI 를 수동으로 켜 둔 상태로 활성화된 경우를 UIFocus 에 동기화
        UpdatePlayerControlState();
    }

    private void OnDisable()
    {
        // 비활성·파괴 시 조작 차단 소유가 남아 PlayerController.IsBlocked 가 고정되지 않도록 해제한다.
        // 상태 플래그는 건드리지 않는다 (재활성 시 OnEnable 이 UI 상태로 다시 동기화).
        if (isInterrogating)
        {
            Debug.LogWarning("[Inter_Manager] 심문 진행 중 비활성화되어 조작 차단을 해제합니다.");
        }
        UIFocus.Release(this);

        // 착석 연출이 끊겨도 CharacterController 가 꺼진 채 남지 않게 한다 (4-4)
        RestorePlayerCollision();
    }

    private void OnDestroy()
    {
        if (subscribedChatManager != null) subscribedChatManager.OnResponseReceived -= HandleChatResponse;
        subscribedChatManager = null;
        if (subscribedRoundState != null) subscribedRoundState.OnPhaseChanged -= HandleRoundPhaseChanged;
        subscribedRoundState = null;
    }

    private void Update()
    {
        EnsureRoundStateSubscribed();
        ResolvePendingDismiss();

        if (endWithEscapeKey && Input.GetKeyDown(KeyCode.Escape) && CanDismissByInput())
        {
            RequestDismiss();
        }

        // "일어나기" 버튼은 좌석 대기에서만 보인다
        if (standUpButton != null)
        {
            bool show = IsSeatWaiting;
            if (standUpButton.activeSelf != show) standUpButton.SetActive(show);
        }
    }

    private void LateUpdate()
    {
        chatInputFocusedLastFrame = IsChatInputFocused();
    }

    private bool IsChatInputFocused()
    {
        return chatManager != null && chatManager.inputField != null && chatManager.inputField.isFocused;
    }

    // RoundState 는 Start 뒤에 생길 수 있어 Update 에서 늦게 구독한다
    private void EnsureRoundStateSubscribed()
    {
        RoundState round = RoundState.Instance;
        if (round == null || round == subscribedRoundState) return;

        if (subscribedRoundState != null) subscribedRoundState.OnPhaseChanged -= HandleRoundPhaseChanged;
        round.OnPhaseChanged += HandleRoundPhaseChanged;
        subscribedRoundState = round;
    }

    // 2라운드가 시작됐는데 좌석 대기에서 선택 UI 도 쉬는 시간 화면도 열려 있지 않으면 선택 UI 를 연다 (S3 F2)
    private void HandleRoundPhaseChanged(RoundPhase phase)
    {
        if (phase != RoundPhase.Interrogating || !IsSeatWaiting) return;
        if (suspectSelectUI != null && suspectSelectUI.activeInHierarchy) return;
        if (roundBreakPanel != null && roundBreakPanel.IsOpen) return;

        OpenSuspectSelectUI();
        UpdatePlayerControlState();
    }

    // 응답 대기 중 보류한 돌려보내기를 응답이 끝난 뒤 처리한다 (S3 F1).
    // 통신 실패(타임아웃 포함)로 끝났으면 탈출구 판단(RequestDismiss -> IsDismissBlocked)으로 넘긴다.
    // 답을 받았으면 보류만 푼다 — 플레이어가 답을 읽고 다시 닫는다.
    private void ResolvePendingDismiss()
    {
        if (!dismissPendingOnReply || chatManager == null || chatManager.IsProcessing) return;

        dismissPendingOnReply = false;
        if (chatManager.LastRequestFailed) RequestDismiss();
    }

    // 8회째 답을 받으면 자동으로 돌려보내기 위해 채팅 응답을 구독한다
    private void SubscribeChatManager()
    {
        if (chatManager == null) chatManager = FindObjectOfType<ChatManager>();
        if (chatManager == null || subscribedChatManager == chatManager) return;

        if (subscribedChatManager != null) subscribedChatManager.OnResponseReceived -= HandleChatResponse;
        chatManager.OnResponseReceived += HandleChatResponse;
        subscribedChatManager = chatManager;
    }

    /// <summary>
    /// UI 의 실제 활성화 여부(activeInHierarchy)를 UIFocus 에 동기화한다.
    /// 에디터에서 Hierarchy 로 UI 를 수동으로 켜고 끌 때를 위한 보조 경로이며, 매 프레임 호출하지 않는다.
    /// 심문 흐름 자체의 획득·해제는 StartInterrogation / EndInterrogationRoutine 이 담당한다.
    /// - 선택 UI 또는 심문 패널이 열려 있는데 이 매니저가 UIFocus 를 쥐고 있지 않으면 Acquire
    /// - 둘 다 닫혔고 심문 중이 아니면 Release
    /// </summary>
    public void UpdatePlayerControlState()
    {
        bool isSelectUIOn = (suspectSelectUI != null && suspectSelectUI.activeInHierarchy);
        bool isChatUIOn = (interrogationUI != null && interrogationUI.mainPanel != null && interrogationUI.mainPanel.activeInHierarchy);
        bool isAnyUIOn = isSelectUIOn || isChatUIOn;

        if (isAnyUIOn)
        {
            if (!UIFocus.IsHeldBy(this))
            {
                UIFocus.Acquire(this);
            }
        }
        else if (!isInterrogating)
        {
            UIFocus.Release(this);
        }
    }

    /// <summary>
    /// ESC 입력으로 돌려보내기를 요청할 수 있는 상태인지 판정.
    /// 플레이어 착석 이후 용의자가 앉아 있거나 입장 중일 때만 허용하고 (좌석 대기에서는 무시한다 — 일어나기는 버튼으로만)
    /// escapeBlockingPanels 에 등록된 패널이 열려 있으면 무시한다.
    /// </summary>
    private bool CanDismissByInput()
    {
        if (!isInterrogating || isEnding || isDismissing || !isPlayerSeated) return false;
        if (!isSuspectSeated && !IsAnySuspectBusy(GetEntrances())) return false;
        if (roundBreakPanel != null && roundBreakPanel.IsOpen) return false;

        // 수첩·채팅 입력 중 ESC 는 그쪽의 닫기다. escapeBlockingPanels 연결과 별개로 직접 확인한다 (S3 F5)
        if (notebookToggle == null) notebookToggle = FindObjectOfType<NotebookToggle>();
        if (notebookToggle != null && notebookToggle.IsOpen) return false;
        if (chatInputFocusedLastFrame || IsChatInputFocused()) return false;

        if (escapeBlockingPanels != null)
        {
            for (int i = 0; i < escapeBlockingPanels.Length; i++)
            {
                if (escapeBlockingPanels[i] != null && escapeBlockingPanels[i].activeInHierarchy)
                {
                    return false;
                }
            }
        }

        return true;
    }

    public void StartInterrogation()
    {
        if (isInterrogating || isEnding || seatRoutine != null)
            return;

        isInterrogating = true;
        isPlayerSeated = false;
        isSuspectSeated = false;

        // 심문 시작부터 복귀 완료까지 조작 차단을 한 번 획득한다 (해제는 EndInterrogationRoutine 마지막)
        UIFocus.Acquire(this);
        cachedEntrances = null;
        SubscribeChatManager();

        if (interrogationTrigger != null)
            interrogationTrigger.SetActive(false);

        seatRoutine = StartCoroutine(MoveToSeatRoutine());
    }

    /// <summary>
    /// "일어나기" 버튼 OnClick 에 연결. 플레이어가 자리에서 일어난다 (= EndInterrogation).
    /// </summary>
    public void StandUp()
    {
        BeginStandUp();
    }

    /// <summary>
    /// 심문 종료(기립). 선택 UI·쉬는 시간 화면 숨김 -> (남은 용의자 있으면 퇴장) -> 플레이어 기립 -> 조작 복구 -> 트리거 재활성 -> 상태 초기화.
    /// 종료·돌려보내기 진행 중이거나 플레이어 착석 연출이 끝나기 전에는 무시한다.
    /// 라운드제 이후 일어나기는 "일어나기" 버튼(StandUp)으로 한다. 이 공개 메서드는 좌석 대기(앉은 용의자 없음)에서만 동작한다 —
    /// 씬에서 버튼을 여기에 직접 연결해도 잠긴 용의자를 두고 일어나지 못하게 (S3 F7).
    /// </summary>
    public void EndInterrogation()
    {
        if (isInterrogating && isPlayerSeated && !isEnding && IsSuspectPresent)
        {
            Debug.LogWarning("[Inter_Manager] 용의자가 앉아 있어 EndInterrogation 을 무시합니다. 돌려보내기는 RequestDismiss(Inter_UI.OnClickClose), 일어나기는 StandUp 을 쓰세요.");
            return;
        }
        BeginStandUp();
    }

    private void BeginStandUp()
    {
        if (!isInterrogating || isEnding || isDismissing || endRoutine != null)
            return;

        if (!isPlayerSeated)
        {
            Debug.LogWarning("[Inter_Manager] 플레이어 착석 연출이 끝나기 전에는 심문을 종료할 수 없습니다.");
            return;
        }

        isEnding = true;
        endRoutine = StartCoroutine(EndInterrogationRoutine());
    }

    private IEnumerator MoveToSeatRoutine()
    {
        // 착석 연출 동안의 조작 차단은 StartInterrogation 의 UIFocus.Acquire 가 담당한다

        // 연출 동안 CharacterController 를 끄고, 서 있는 실제 카메라 높이를 기억한다 (4-3·4-4)
        DisablePlayerCollision();
        RememberStandingCameraHeight();
        float standHeight = GetStandingCameraHeight();

        // 1-1. 의자 앞 이동: 거리 비례 시간, XZ 만 이동하며 몸(Y 회전)과 숙임을 함께 맞춘다 (4-1·4-2)
        Vector3 startPos = player.position;
        Quaternion startRot = player.rotation;
        Vector3 approachPos = new Vector3(approachPoint.position.x, startPos.y, approachPoint.position.z);
        Quaternion approachRot = Quaternion.Euler(0f, approachPoint.eulerAngles.y, 0f);

        float approachDistance = Vector3.Distance(startPos, approachPos);
        float moveDuration = Mathf.Max(approachDistance / Mathf.Max(approachSpeed, 0.01f), approachMinDuration);
        float startPitch = playerController.GetVerticalRotation();

        float elapsed = 0f;
        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / moveDuration);

            player.position = Vector3.Lerp(startPos, approachPos, t);
            player.rotation = Quaternion.Slerp(startRot, approachRot, t);
            playerController.SetVerticalRotation(Mathf.Lerp(startPitch, verticalRot, t));

            yield return null;
        }

        player.position = approachPos;
        player.rotation = approachRot;
        playerController.SetVerticalRotation(verticalRot);

        yield return new WaitForSeconds(0.3f);

        // 1-2. 착석 연출
        Sfx.Play(playerSitClip);
        elapsed = 0f;
        float sitDuration = 0.8f;
        Vector3 sitStartPos = player.position;
        Quaternion sitStartRot = player.rotation;

        while (elapsed < sitDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / sitDuration;

            player.position = Vector3.Lerp(sitStartPos, seatPoint.position, t);
            player.rotation = Quaternion.Slerp(sitStartRot, seatPoint.rotation, t);

            float cameraHeight = Mathf.Lerp(standHeight, sittingCameraHeight, t);
            playerController.SetCameraHeight(cameraHeight);

            yield return null;
        }

        player.position = seatPoint.position;
        player.rotation = seatPoint.rotation;

        yield return new WaitForSeconds(0.5f);

        // 🟢 플레이어 착석 완료 -> 좌석 대기 (용의자 선택 UI, 쉬는 시간이면 쉬는 시간 화면)
        isPlayerSeated = true;
        seatRoutine = null;
        EnterSeatWaiting();
    }

    // ---------------------------------------------------------------
    // 돌려보내기 (라운드제, Docs/Specs/Interrogation_Rounds.md 4-5)
    // ---------------------------------------------------------------

    /// <summary>
    /// 심문창 닫기(돌려보내기) 버튼·ESC 에서 부른다. 잠긴 용의자의 질문이 남아 있으면 막고 안내한다.
    /// 자동 돌려보내기를 기다리는 중이면 바로 돌려보낸다 (마지막 답을 다 읽은 플레이어용).
    /// </summary>
    public void RequestDismiss()
    {
        if (!isInterrogating || isEnding || isDismissing || !isPlayerSeated) return;

        if (autoDismissRoutine != null)
        {
            DismissSuspect();
            return;
        }

        if (chatManager == null) chatManager = FindObjectOfType<ChatManager>();

        // 응답을 기다리는 중에 돌려보내면 그 질문이 서버에서 잠금을 걸어 버린다. 답을 받은 뒤 다시 판단한다.
        if (chatManager != null && chatManager.IsProcessing)
        {
            dismissPendingOnReply = true;
            chatManager.ShowSystemNotice(WaitingReplyMessage);
            return;
        }

        if (IsDismissBlocked(out int questionsLeft))
        {
            if (chatManager != null) chatManager.ShowSystemNotice(string.Format(DismissBlockedFormat, questionsLeft));
            return;
        }

        DismissSuspect();
    }

    /// <summary>
    /// 앉아 있는(또는 입장 중인) 용의자만 퇴장시킨다. 플레이어는 앉은 채 좌석 대기로 간다.
    /// 잠금 검사는 하지 않는다 (RequestDismiss 가 한다). 자동 돌려보내기와 닫기 버튼이 부른다.
    /// </summary>
    public void DismissSuspect()
    {
        if (!isInterrogating || isEnding || isDismissing || !isPlayerSeated) return;

        StopAutoDismiss();
        dismissPendingOnReply = false;
        isDismissing = true;
        dismissRoutine = StartCoroutine(DismissSuspectRoutine());
    }

    /// <summary>
    /// 잠긴 용의자가 앉아 있고 질문이 남아 있으면 true (돌려보내기 막힘).
    /// 서버와 통신이 안 되는 상태(마지막 요청이 통신 실패, 또는 라운드 상태를 한 번도 받지 못함)면 막지 않는다 — 시연 중 갇히지 않게 (4-5 5).
    /// </summary>
    private bool IsDismissBlocked(out int questionsLeft)
    {
        questionsLeft = 0;
        RoundState round = RoundState.Instance;
        if (round == null || !round.IsReady || round.LastRequestFailed) return false;
        if (chatManager == null || chatManager.LastRequestFailed) return false;
        if (!isSuspectSeated) return false; // 입장 중인 용의자는 아직 질문을 받지 않았다
        if (round.Phase != RoundPhase.Interrogating) return false;

        string suspectId = chatManager.currentSuspectId;
        if (string.IsNullOrEmpty(suspectId) || round.LockedSuspectId != suspectId) return false;

        questionsLeft = round.QuestionsLeft(suspectId);
        return questionsLeft > 0;
    }

    private IEnumerator DismissSuspectRoutine()
    {
        // 1. 심문 UI 숨김
        if (interrogationUI != null) interrogationUI.HideUI();

        // 2. 앉은 용의자 퇴장 (종료 루틴과 같은 퇴장 대기)
        yield return StartCoroutine(LeaveSuspectsRoutine());

        // 3. 플레이어는 앉은 채 좌석 대기로
        isSuspectSeated = false;
        isDismissing = false;
        dismissRoutine = null;

        Debug.Log("[Inter_Manager] 용의자를 돌려보냈습니다. 좌석 대기");
        OnSuspectDismissed?.Invoke();
        EnterSeatWaiting();
    }

    // 8회째 답(이번 라운드 이 용의자의 마지막 질문)을 받으면 autoDismissDelay 뒤 자동으로 돌려보낸다 (4-5 3)
    private void HandleChatResponse(string suspectId, ChatManager.ServerResponse data)
    {
        if (data == null || data.evidenceRejected || data.questions_left > 0) return;
        if (!isInterrogating || isEnding || isDismissing || !isSuspectSeated) return;
        if (chatManager != null && suspectId != chatManager.currentSuspectId) return;

        StopAutoDismiss();
        autoDismissRoutine = StartCoroutine(AutoDismissRoutine());
    }

    private IEnumerator AutoDismissRoutine()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, autoDismissDelay));
        autoDismissRoutine = null;
        DismissSuspect();
    }

    private void StopAutoDismiss()
    {
        if (autoDismissRoutine != null)
        {
            StopCoroutine(autoDismissRoutine);
            autoDismissRoutine = null;
        }
    }

    /// <summary>
    /// 좌석 대기로 들어간다. interrogating 이면 용의자 선택 UI 를, 쉬는 시간·종료면 쉬는 시간 화면을 앉은 자리에서 연다.
    /// "일어나기" 버튼은 Update 가 좌석 대기 동안 보인다.
    /// </summary>
    private void EnterSeatWaiting()
    {
        if (!isInterrogating || isEnding || !isPlayerSeated) return;

        RoundState round = RoundState.Instance;
        bool breakTime = round != null && round.IsReady && round.Phase != RoundPhase.Interrogating;

        if (breakTime && roundBreakPanel != null)
        {
            SetSuspectSelectVisible(false);
            roundBreakPanel.Open();
        }
        else if (roundBreakPanel != null && roundBreakPanel.IsOpen)
        {
            // 선 채로 연 기록 화면이 남아 있으면 겹치지 않게 선택 UI 를 열지 않는다. 닫히면 NotifyBreakPanelClosed 가 연다 (S3 F4)
            SetSuspectSelectVisible(false);
        }
        else
        {
            OpenSuspectSelectUI();
        }
        UpdatePlayerControlState();
    }

    /// <summary>
    /// 쉬는 시간 화면이 열릴 때 RoundBreakPanel 이 알린다. 좌석 대기면 선택 UI 를 가린다 (겹치지 않게)
    /// </summary>
    public void NotifyBreakPanelOpened()
    {
        if (IsSeatWaiting) SetSuspectSelectVisible(false);
    }

    /// <summary>
    /// 쉬는 시간 화면이 닫힐 때 RoundBreakPanel 이 알린다. 좌석 대기이고 심문 단계면 선택 UI 로 돌아간다
    /// ("2라운드 시작" 성공 뒤, 또는 1라운드 중 L 로 연 기록 화면을 닫았을 때)
    /// </summary>
    public void NotifyBreakPanelClosed()
    {
        if (!IsSeatWaiting) return;

        RoundState round = RoundState.Instance;
        if (round == null || !round.IsReady || round.Phase == RoundPhase.Interrogating)
        {
            OpenSuspectSelectUI();
        }
    }

    private void SetSuspectSelectVisible(bool visible)
    {
        if (suspectSelectUI != null && suspectSelectUI.activeSelf != visible) suspectSelectUI.SetActive(visible);
    }

    private SuspectEntrance[] GetEntrances()
    {
        if (cachedEntrances == null) cachedEntrances = FindObjectsOfType<SuspectEntrance>();
        return cachedEntrances;
    }

    // 앉아 있거나 이동 중인 용의자를 퇴장시키고 끝날 때까지(최대 suspectLeaveTimeout) 기다린다. 미선택 상태면 바로 끝난다
    private IEnumerator LeaveSuspectsRoutine()
    {
        cachedEntrances = null;
        SuspectEntrance[] entrances = GetEntrances();
        bool anySuspectLeaving = false;

        for (int i = 0; i < entrances.Length; i++)
        {
            if (entrances[i] != null && (entrances[i].IsSeated || entrances[i].IsMoving))
            {
                entrances[i].TriggerLeaveChair();
                anySuspectLeaving = true;
            }
        }

        if (!anySuspectLeaving) yield break;

        float waited = 0f;
        while (waited < suspectLeaveTimeout && IsAnySuspectBusy(entrances))
        {
            waited += Time.deltaTime;
            yield return null;
        }

        if (waited >= suspectLeaveTimeout)
        {
            Debug.LogWarning("[Inter_Manager] 용의자 퇴장 대기 시간을 초과하여 다음 단계로 넘어갑니다.");
        }
    }

    /// <summary>
    /// 종료 연출. 착석 코루틴(MoveToSeatRoutine)의 수치를 역순으로 사용한다.
    /// </summary>
    private IEnumerator EndInterrogationRoutine()
    {
        // 2-1. UI 정리 (심문 UI, 용의자 선택 UI, 쉬는 시간 화면, 일어나기 버튼)
        StopAutoDismiss();
        if (interrogationUI != null) interrogationUI.HideUI();
        if (suspectSelectUI != null) suspectSelectUI.SetActive(false);
        if (standUpButton != null) standUpButton.SetActive(false);
        if (roundBreakPanel != null && roundBreakPanel.IsOpen) roundBreakPanel.Close();

        // 2-2. 용의자 기립·퇴장 (앉아 있거나 이동 중인 용의자만). 미선택 상태면 건너뛴다
        yield return StartCoroutine(LeaveSuspectsRoutine());

        isSuspectSeated = false;

        // 2-3. 플레이어 기립 연출 (착석의 역순)
        yield return StartCoroutine(StandUpRoutine());

        // 2-4. 상태 초기화 및 조작 복구
        isInterrogating = false;
        isEnding = false;
        isPlayerSeated = false;
        endRoutine = null;

        // UI 상태를 UIFocus 에 동기화한 뒤 이 매니저의 조작 차단을 해제한다.
        // 커서 잠금은 PlayerController.Update 가 IsBlocked 를 보고 다음 프레임에 맞춘다.
        UpdatePlayerControlState();
        UIFocus.Release(this);

        // 2-5. 트리거 재활성
        if (interrogationTrigger != null)
            interrogationTrigger.SetActive(true);

        Debug.Log("[Inter_Manager] 심문 종료 및 복귀 완료");
        OnInterrogationEnded?.Invoke();
    }

    private bool IsAnySuspectBusy(SuspectEntrance[] entrances)
    {
        if (entrances == null) return false;
        for (int i = 0; i < entrances.Length; i++)
        {
            if (entrances[i] != null && (entrances[i].IsSeated || entrances[i].IsMoving))
            {
                return true;
            }
        }
        return false;
    }

    private IEnumerator StandUpRoutine()
    {
        if (player == null || approachPoint == null || playerController == null)
        {
            Debug.LogError("[Inter_Manager] player / approachPoint / playerController 가 연결되어 있지 않아 기립 연출을 건너뜁니다.");
            RestorePlayerCollision();
            yield break;
        }

        float standHeight = GetStandingCameraHeight();

        // 착석 코루틴 마지막 대기(0.5s)의 역순
        yield return new WaitForSeconds(0.5f);

        // 3-1. 기립: seatPoint -> approachPoint, 카메라 높이 sitting -> standing (0.8s)
        float elapsed = 0f;
        float standDuration = 0.8f;
        Vector3 standStartPos = player.position;
        Quaternion standStartRot = player.rotation;

        while (elapsed < standDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / standDuration;

            player.position = Vector3.Lerp(standStartPos, approachPoint.position, t);
            player.rotation = Quaternion.Slerp(standStartRot, approachPoint.rotation, t);

            float cameraHeight = Mathf.Lerp(sittingCameraHeight, standHeight, t);
            playerController.SetCameraHeight(cameraHeight);

            yield return null;
        }

        player.position = approachPoint.position;
        player.rotation = approachPoint.rotation;
        playerController.SetCameraHeight(standHeight);

        yield return new WaitForSeconds(0.3f);

        // 3-2. 수직 회전 복구: 현재 pitch -> 0 (1.0s)
        float startPitch = playerController.GetVerticalRotation();
        elapsed = 0f;

        while (elapsed < 1f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / 1f;

            float pitch = Mathf.Lerp(startPitch, 0f, t);
            playerController.SetVerticalRotation(pitch);

            yield return null;
        }

        playerController.SetVerticalRotation(0f);

        yield return new WaitForSeconds(0.1f);

        // 기립이 끝났으니 다시 걸을 수 있게 한다. 다음 착석은 새로 기억한다 (4-3·4-4)
        hasRememberedStandingCameraHeight = false;
        RestorePlayerCollision();
    }

    // 착석 시작 때 서 있는 실제 카메라 높이를 기억한다. 인스펙터 대체값과 0.05 이상 다르면 씬 값 점검용 경고 (4-3)
    private void RememberStandingCameraHeight()
    {
        if (playerController == null) return;

        rememberedStandingCameraHeight = playerController.GetCameraHeight();
        hasRememberedStandingCameraHeight = true;

        if (Mathf.Abs(rememberedStandingCameraHeight - standingCameraHeight) >= 0.05f)
        {
            Debug.LogWarning($"[Inter_Manager] 실제 서 있는 카메라 높이({rememberedStandingCameraHeight:0.###})가 standingCameraHeight({standingCameraHeight:0.###})와 다릅니다. 기립 때는 실제 높이로 되돌립니다.");
        }
    }

    private float GetStandingCameraHeight()
    {
        return hasRememberedStandingCameraHeight ? rememberedStandingCameraHeight : standingCameraHeight;
    }

    // 연출 동안 transform 을 직접 옮기므로 CharacterController 를 끈다. 없거나 이미 꺼져 있으면 아무것도 안 한다 (4-4)
    private void DisablePlayerCollision()
    {
        if (player == null) return;

        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller == null || !controller.enabled) return;

        controller.enabled = false;
        disabledPlayerCollision = controller;
    }

    // 꺼 둔 CharacterController 를 다시 켠다. 기립 끝·기립 건너뜀·비활성화 경로가 모두 여기로 온다 (4-4)
    private void RestorePlayerCollision()
    {
        if (disabledPlayerCollision == null) return;

        disabledPlayerCollision.enabled = true;
        disabledPlayerCollision = null;
    }

    private void OpenSuspectSelectUI()
    {
        if (suspectSelectUI != null)
        {
            suspectSelectUI.SetActive(true);

            // 한지호 SuspectManager 는 용의자를 고를 때 suspectSelectionCanvas 를 끈다. 그 오브젝트가 선택 UI 와 다르면
            // 다시 켜 줘야 좌석 대기에서 선택 창이 보인다 (같은 오브젝트면 이미 켜져 있어 아무것도 하지 않는다)
            SuspectManager selector = FindObjectOfType<SuspectManager>(true);
            if (selector != null && selector.suspectSelectionCanvas != null && !selector.suspectSelectionCanvas.activeSelf)
            {
                selector.suspectSelectionCanvas.SetActive(true);
            }
        }
        else
        {
            Debug.LogError("🚨 [Inter_Manager] suspectSelectUI가 연결되어 있지 않습니다!");
        }
    }

    /// <summary>
    /// 👈 [용의자 선택 버튼 OnClick에 연결할 함수]
    /// </summary>
    public void OnSelectSuspect()
    {
        // 1. 용의자 선택 UI 닫기
        if (suspectSelectUI != null)
        {
            suspectSelectUI.SetActive(false);
        }

        Debug.Log("용의자 선택 완료! 용의자가 걸어오는 로직을 시작합니다.");

        // 💡 [테스트용] 만약 용의자가 걸어오는 스크립트에서 도착 신호를 보낼 준비가 안 되어 있다면,
        // 테스트를 위해 아래 주석을 풀어 바로 도착 처리할 수도 있습니다.
        // SetSuspectArrived(true);
    }

    /// <summary>
    /// 용의자가 걸어와서 의자에 착석을 완료했을 때 용의자 스크립트에서 호출하는 함수
    /// </summary>
    public void SetSuspectArrived(bool arrived)
    {
        if (isEnding)
        {
            Debug.Log("[Inter_Manager] 종료 진행 중이므로 용의자 착석 신호를 무시합니다.");
            return;
        }

        isSuspectSeated = arrived;
        Debug.Log($"용의자 착석 완료 신호 수신: {arrived}");
        CheckAndOpenInterrogationUI();
        UpdatePlayerControlState();
    }

    /// <summary>
    /// 플레이어와 용의자 둘 다 자리에 앉았을 때 심문 UI를 띄움
    /// </summary>
    private void CheckAndOpenInterrogationUI()
    {
        Debug.Log($"[착석 상태 점검] 플레이어 착석: {isPlayerSeated} | 용의자 착석: {isSuspectSeated}");

        if (isPlayerSeated && isSuspectSeated)
        {
            Debug.LogWarning("🎉 플레이어와 용의자 모두 착석 완료! 심문 UI를 오픈합니다.");

            if (interrogationUI != null)
            {
                if (interrogationUI.mainPanel != null) interrogationUI.mainPanel.SetActive(true);
                interrogationUI.SetupInterrogationUI(10f);
            }

            // 질문을 보내기 전에 심문 세션을 연다 (심문 엔진 v2).
            // ChatManager.SetCurrentSuspect 가 아니라 여기서 부른다: 그쪽에는 같은 ID 조기 반환이 있어
            // 진범(currentSuspectId 초기값)을 첫 번째로 고르면 세션이 열리지 않는다.
            BeginInterrogationSession();

            OnInterrogationStarted?.Invoke();
        }
    }

    /// <summary>
    /// 착석한 용의자의 심문 세션을 서버에 연다.
    /// 용의자 ID 는 바인딩된 SuspectEntrance 의 것을 쓰되, 채팅이 실제로 보내는 ID(ChatManager.currentSuspectId)와
    /// 다르면 후자를 쓴다. 다른 ID 로 세션을 열면 /api/chat 이 그대로 409 로 튕기기 때문이다.
    /// </summary>
    private void BeginInterrogationSession()
    {
        if (chatManager == null) chatManager = FindObjectOfType<ChatManager>();

        if (chatManager == null)
        {
            Debug.LogError("[Inter_Manager] ChatManager 를 찾지 못해 심문 세션을 시작하지 못했습니다. 질문을 보내면 서버가 409 로 거절합니다.");
            return;
        }

        string chatSuspectId = chatManager.currentSuspectId;
        string seatedSuspectId = chatManager.BoundSuspect != null ? chatManager.BoundSuspect.SuspectId : null;

        string suspectId = seatedSuspectId;
        if (string.IsNullOrEmpty(suspectId) || (!string.IsNullOrEmpty(chatSuspectId) && suspectId != chatSuspectId))
        {
            if (!string.IsNullOrEmpty(seatedSuspectId) && !string.IsNullOrEmpty(chatSuspectId))
            {
                Debug.LogWarning($"[Inter_Manager] 착석한 용의자({seatedSuspectId})와 채팅 대상({chatSuspectId})이 다릅니다. 채팅 대상으로 세션을 엽니다. SuspectEntrance 의 suspectId 인스펙터 값을 확인하세요.");
            }
            suspectId = chatSuspectId;
        }

        if (string.IsNullOrEmpty(suspectId))
        {
            Debug.LogError("[Inter_Manager] 용의자 ID 를 알 수 없어 심문 세션을 시작하지 못했습니다.");
            return;
        }

        chatManager.BeginSession(suspectId);
    }
}
