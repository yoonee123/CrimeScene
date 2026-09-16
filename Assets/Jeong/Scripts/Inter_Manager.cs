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
    public float standingCameraHeight = 1.6f;
    public float sittingCameraHeight = 1.2f;
    public float verticalRot = 10f;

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

    [Header("심문 종료 입력")]
    [Tooltip("ESC 키로 심문을 종료할지 여부")]
    [SerializeField] private bool endWithEscapeKey = true;
    [Tooltip("이 패널들 중 하나라도 활성 상태면 ESC 종료 입력을 무시한다 (예: 수첩 패널)")]
    [SerializeField] private GameObject[] escapeBlockingPanels;

    [Header("용의자 퇴장 대기")]
    [Tooltip("용의자 퇴장 완료를 기다리는 최대 시간(초). 초과 시 플레이어 기립으로 넘어간다")]
    [SerializeField] private float suspectLeaveTimeout = 10f;

    private Coroutine seatRoutine;
    private Coroutine endRoutine;

    /// <summary>
    /// 심문 시작(StartInterrogation)부터 복귀 연출 완료까지 true
    /// </summary>
    public bool IsInterrogating => isInterrogating;

    /// <summary>
    /// 심문 UI 가 열릴 때 발행
    /// </summary>
    public event System.Action OnInterrogationStarted;

    /// <summary>
    /// 복귀 연출까지 끝난 뒤 발행
    /// </summary>
    public event System.Action OnInterrogationEnded;

    private void Start()
    {
        // 💡 [핵심] 게임 시작 시 UI들을 강제로 끄고 플레이어 상태를 100% 정상 이동 상태로 초기화!
        if (suspectSelectUI != null) suspectSelectUI.SetActive(false);
        if (interrogationUI != null && interrogationUI.mainPanel != null) interrogationUI.mainPanel.SetActive(false);

        isInterrogating = false;
        isPlayerSeated = false;
        isSuspectSeated = false;
        isEnding = false;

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
    }

    private void Update()
    {
        if (endWithEscapeKey && Input.GetKeyDown(KeyCode.Escape) && CanEndByInput())
        {
            EndInterrogation();
        }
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
    /// ESC 입력으로 종료 가능한 상태인지 판정.
    /// 플레이어 착석 이후(용의자 선택 UI, 용의자 이동 중, 심문 UI)에만 허용하고
    /// escapeBlockingPanels 에 등록된 패널이 열려 있으면 무시한다.
    /// </summary>
    private bool CanEndByInput()
    {
        if (!isInterrogating || isEnding || !isPlayerSeated) return false;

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

        if (interrogationTrigger != null)
            interrogationTrigger.SetActive(false);

        seatRoutine = StartCoroutine(MoveToSeatRoutine());
    }

    /// <summary>
    /// 심문 종료. HideUI -> 용의자 퇴장 -> 플레이어 기립 -> 조작 복구 -> 트리거 재활성 -> 상태 초기화.
    /// 종료 진행 중이거나 플레이어 착석 연출이 끝나기 전에는 무시한다.
    /// </summary>
    public void EndInterrogation()
    {
        if (!isInterrogating || isEnding || endRoutine != null)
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

        // 1-1. 의자 앞 이동
        Vector3 startPos = player.position;
        Quaternion startRot = player.rotation;

        float elapsed = 0f;
        float moveDuration = 1.0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / moveDuration;
            player.position = Vector3.Lerp(startPos, approachPoint.position, t);
            yield return null;
        }

        yield return new WaitForSeconds(0.1f);

        float startPitch = playerController.GetVerticalRotation();
        elapsed = 0f;

        while (elapsed < 1f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / 1f;

            player.rotation = Quaternion.Slerp(startRot, approachPoint.rotation, t);

            float pitch = Mathf.Lerp(startPitch, 20f, t);
            playerController.SetVerticalRotation(pitch);

            yield return null;
        }

        player.rotation = approachPoint.rotation;
        playerController.SetVerticalRotation(verticalRot);

        yield return new WaitForSeconds(0.3f);

        // 1-2. 착석 연출
        elapsed = 0f;
        float sitDuration = 0.8f;
        Vector3 sitStartPos = player.position;

        while (elapsed < sitDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / sitDuration;

            player.position = Vector3.Lerp(sitStartPos, seatPoint.position, t);
            player.rotation = Quaternion.Slerp(approachPoint.rotation, seatPoint.rotation, t);

            float cameraHeight = Mathf.Lerp(standingCameraHeight, sittingCameraHeight, t);
            playerController.SetCameraHeight(cameraHeight);

            yield return null;
        }

        player.position = seatPoint.position;
        player.rotation = seatPoint.rotation;

        yield return new WaitForSeconds(0.5f);

        // 🟢 플레이어 착석 완료 -> 용의자 선택 UI 오픈
        isPlayerSeated = true;
        seatRoutine = null;
        OpenSuspectSelectUI();
    }

    /// <summary>
    /// 종료 연출. 착석 코루틴(MoveToSeatRoutine)의 수치를 역순으로 사용한다.
    /// </summary>
    private IEnumerator EndInterrogationRoutine()
    {
        // 2-1. UI 정리 (심문 UI, 용의자 선택 UI 모두)
        if (interrogationUI != null) interrogationUI.HideUI();
        if (suspectSelectUI != null) suspectSelectUI.SetActive(false);

        // 2-2. 용의자 기립·퇴장 (앉아 있거나 이동 중인 용의자만). 미선택 상태면 건너뛴다
        SuspectEntrance[] entrances = FindObjectsOfType<SuspectEntrance>();
        bool anySuspectLeaving = false;

        for (int i = 0; i < entrances.Length; i++)
        {
            if (entrances[i].IsSeated || entrances[i].IsMoving)
            {
                entrances[i].TriggerLeaveChair();
                anySuspectLeaving = true;
            }
        }

        if (anySuspectLeaving)
        {
            float waited = 0f;
            while (waited < suspectLeaveTimeout && IsAnySuspectBusy(entrances))
            {
                waited += Time.deltaTime;
                yield return null;
            }

            if (waited >= suspectLeaveTimeout)
            {
                Debug.LogWarning("[Inter_Manager] 용의자 퇴장 대기 시간을 초과하여 플레이어 기립으로 넘어갑니다.");
            }
        }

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
            yield break;
        }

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

            float cameraHeight = Mathf.Lerp(sittingCameraHeight, standingCameraHeight, t);
            playerController.SetCameraHeight(cameraHeight);

            yield return null;
        }

        player.position = approachPoint.position;
        player.rotation = approachPoint.rotation;
        playerController.SetCameraHeight(standingCameraHeight);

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
    }

    private void OpenSuspectSelectUI()
    {
        if (suspectSelectUI != null)
        {
            suspectSelectUI.SetActive(true);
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
