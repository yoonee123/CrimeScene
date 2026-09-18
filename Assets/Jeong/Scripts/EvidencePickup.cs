using UnityEngine;

/// <summary>
/// 현장의 증거 오브젝트 하나 (Docs/Specs/Evidence_Acquisition.md 4-2).
/// 트리거 콜라이더(isTrigger) 안에서 E 키를 누르면 EvidenceState.Acquire 로 서버에 획득을 기록한다.
/// 상호작용 방식은 Inter_Trigger 와 같다 (Player 태그 진입/이탈로 안내 UI 표시, 재진입 보정 포함).
/// </summary>
public class EvidencePickup : MonoBehaviour
{
    [Header("증거")]
    [Tooltip("DB item_id. 비어 있으면 오브젝트 이름을 쓴다")]
    [SerializeField] private string itemId;

    [Header("안내")]
    [Tooltip("\"[E] 조사하기\" 안내 오브젝트. 여러 증거가 하나를 공유해도 된다 (Inter_Trigger 와 같은 방식)")]
    [SerializeField] private GameObject promptUI;

    [Tooltip("획득하면 이 오브젝트를 비활성화한다")]
    [SerializeField] private bool hideWhenAcquired = true;

    [Header("플레이어 (비어 있으면 Player 태그로 탐색)")]
    [SerializeField] private Transform player;

    /// <summary>이 증거의 item_id (비어 있으면 오브젝트 이름)</summary>
    public string ItemId => string.IsNullOrWhiteSpace(itemId) ? gameObject.name : itemId.Trim();

    /// <summary>EvidenceState 기준 획득 여부. EvidenceState 가 없거나 준비 전이면 false</summary>
    public bool IsAcquired => EvidenceState.Instance != null && EvidenceState.Instance.IsAcquired(ItemId);

    /// <summary>획득 시 오브젝트를 숨기는지 (EvidenceToast 의 활성/비활성 동기화가 참조)</summary>
    public bool HideWhenAcquired => hideWhenAcquired;

    private bool playerInside;
    private bool requesting;
    private bool subscribed;
    private Collider triggerCollider;
    private PlayerController playerController;

    private void Awake()
    {
        triggerCollider = GetComponent<Collider>();
        if (triggerCollider == null)
        {
            Debug.LogError($"[EvidencePickup] {name}: 콜라이더가 없습니다. 트리거 콜라이더가 필요합니다.");
        }
        else if (!triggerCollider.isTrigger)
        {
            Debug.LogWarning($"[EvidencePickup] {name}: 콜라이더가 isTrigger 가 아닙니다. 진입/이탈 판정이 되지 않습니다.");
        }
    }

    private void OnEnable()
    {
        TrySubscribe();

        // 부모가 다시 켜거나 구역을 재진입할 때 플레이어가 이미 안에 있으면 OnTriggerEnter 가 오지 않으므로 직접 판정한다
        playerInside = IsPlayerInsideTrigger();
        ApplyAcquiredState();
    }

    private void OnDisable()
    {
        // 내가 안내를 띄운 상태였을 때만 끈다 (공유 promptUI 를 다른 증거가 쓰고 있을 수 있다)
        if (playerInside) SetPromptVisible(false);
        playerInside = false;
        Unsubscribe();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = true;
        if (!IsAcquired) SetPromptVisible(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = false;
        SetPromptVisible(false);
    }

    private void Update()
    {
        // EvidenceState 가 나중에 깨어난 경우를 위한 지연 구독
        if (!subscribed) TrySubscribe();

        if (!playerInside || requesting || !Input.GetKeyDown(KeyCode.E)) return;

        EvidenceState state = EvidenceState.Instance;
        if (state == null || !state.IsReady)
        {
            Debug.LogWarning($"[EvidencePickup] {name}: EvidenceState 가 준비되지 않아 획득할 수 없습니다.");
            return;
        }

        // UI·연출로 조작이 막혀 있으면 무시 (심문 UI 와 같은 규칙)
        PlayerController controller = ResolvePlayerController();
        if (controller != null && controller.IsBlocked) return;

        if (IsAcquired)
        {
            SetPromptVisible(false);
            return;
        }

        string id = ItemId;
        requesting = true;
        state.Acquire(id, ok =>
        {
            requesting = false;
            if (this == null) return;

            if (ok)
            {
                SetPromptVisible(false);
                if (hideWhenAcquired) gameObject.SetActive(false);
            }
            else
            {
                Debug.LogWarning($"[EvidencePickup] {name}: 획득 요청 실패 ({id}). 다시 시도할 수 있습니다.");
            }
        });
    }

    // ---------------------------------------------------------------
    // EvidenceState 연동
    // ---------------------------------------------------------------

    private void TrySubscribe()
    {
        if (subscribed || EvidenceState.Instance == null) return;
        EvidenceState.Instance.OnChanged += HandleStateChanged;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed) return;
        if (EvidenceState.Instance != null) EvidenceState.Instance.OnChanged -= HandleStateChanged;
        subscribed = false;
    }

    private void HandleStateChanged()
    {
        ApplyAcquiredState();
    }

    // 획득 여부에 맞춰 안내·표시를 맞춘다. 준비 전(IsReady=false)에는 판단하지 않는다.
    // 초기화로 미획득이 되는 경우: 자기 자신이 꺼져 있으면 이벤트를 못 받으므로 EvidenceToast 가 부모 단위로 다시 켠다 (4-3).
    private void ApplyAcquiredState()
    {
        EvidenceState state = EvidenceState.Instance;
        if (state == null || !state.IsReady)
        {
            SetPromptVisible(playerInside);
            return;
        }

        if (state.IsAcquired(ItemId))
        {
            if (playerInside) SetPromptVisible(false);
            if (hideWhenAcquired) gameObject.SetActive(false);
        }
        else
        {
            SetPromptVisible(playerInside);
        }
    }

    // ---------------------------------------------------------------
    // 안내·플레이어
    // ---------------------------------------------------------------

    private void SetPromptVisible(bool visible)
    {
        if (promptUI != null) promptUI.SetActive(visible);
    }

    private Transform ResolvePlayer()
    {
        if (player != null && player.gameObject.activeInHierarchy) return player;
        GameObject tagged = GameObject.FindWithTag("Player");
        return tagged != null ? tagged.transform : player;
    }

    private PlayerController ResolvePlayerController()
    {
        if (playerController != null && playerController.gameObject.activeInHierarchy) return playerController;
        Transform target = ResolvePlayer();
        playerController = target != null ? target.GetComponentInParent<PlayerController>() : null;
        return playerController;
    }

    private bool IsPlayerInsideTrigger()
    {
        Transform target = ResolvePlayer();
        if (target == null || triggerCollider == null) return false;

        // ClosestPoint 는 점이 콜라이더 내부이면 그 점 자체를 돌려준다 (convex 콜라이더 기준)
        Vector3 point = target.position;
        Vector3 closest = triggerCollider.ClosestPoint(point);
        return (closest - point).sqrMagnitude < 0.0001f;
    }
}
