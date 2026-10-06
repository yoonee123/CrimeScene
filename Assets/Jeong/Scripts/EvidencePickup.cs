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
    [Tooltip("안내 문구. FieldPrompt 가 키 안내를 앞에 붙인다. 예: \"조사하기\", \"서류를 집는다\"")]
    [SerializeField] private string promptText = "조사하기";

    [Tooltip("FieldPrompt 가 없는 씬의 폴백 안내 오브젝트 (Field_Interaction.md 6-3). FieldPrompt 가 있으면 쓰지 않으므로 비워 둔다")]
    [SerializeField] private GameObject promptUI;

    [Tooltip("획득하면 이 오브젝트를 비활성화한다")]
    [SerializeField] private bool hideWhenAcquired = true;

    [Header("플레이어 (비어 있으면 Player 태그로 탐색)")]
    [SerializeField] private Transform player;

    [Header("윤곽선 힌트 (명세 5-2) — 기본 꺼짐")]
    [Tooltip("증거는 숨어 있는 것이 핵심이라 기본으로 끈다. 바닥에 그냥 둔 증거를 눈에 띄게 하고 싶을 때만 켠다")]
    [SerializeField] private bool highlight = false;

    [Tooltip("윤곽선이 켜지는 거리(m). 명세 10장 제안값 4")]
    [SerializeField] private float highlightRadius = 4f;

    [Tooltip("FieldOutline 머티리얼. 비면 Resources/FieldOutline 을 찾는다. 둘 다 없으면 윤곽선만 없고 나머지는 정상 동작한다")]
    [SerializeField] private Material outlineMaterial;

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
    private readonly FieldOutlineSet outlineSet = new FieldOutlineSet();

    private void Awake()
    {
        triggerCollider = ResolveTriggerCollider();
        if (triggerCollider == null)
        {
            Debug.LogError($"[EvidencePickup] {name}: 콜라이더가 없습니다. 트리거 콜라이더가 필요합니다.");
        }
        else if (!triggerCollider.isTrigger)
        {
            Debug.LogWarning($"[EvidencePickup] {name}: 콜라이더가 isTrigger 가 아닙니다. 진입/이탈 판정이 되지 않습니다.");
        }

        // 윤곽선 자식은 런타임에만 만든다 (명세 5-2). 기본은 꺼짐이라 보통 아무 일도 하지 않는다
        if (highlight) outlineSet.Build(transform, ResolveOutlineMaterial());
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
        outlineSet.SetVisible(false);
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

        UpdateHighlight();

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
    // 윤곽선 힌트 (명세 5-2) — 기본 꺼짐이라 highlight 를 켠 증거에만 돈다
    // ---------------------------------------------------------------

    private void UpdateHighlight()
    {
        if (!highlight || outlineSet.Count == 0) return;

        // 이미 주운 증거는 빛나지 않는다 (hideWhenAcquired 가 false 인 경우)
        if (IsAcquired)
        {
            outlineSet.SetVisible(false);
            return;
        }

        Transform target = ResolvePlayer();
        if (target == null)
        {
            outlineSet.SetVisible(false);
            return;
        }

        // 제곱 거리로 비교한다 (제곱근을 피한다)
        float sqrDistance = (target.position - transform.position).sqrMagnitude;
        outlineSet.SetVisible(sqrDistance <= highlightRadius * highlightRadius);
    }

    // 인스펙터 연결이 없으면 Resources/FieldOutline 을 찾는다. 둘 다 없으면 null 이고 윤곽선만 생기지 않는다.
    private Material ResolveOutlineMaterial()
    {
        if (outlineMaterial != null) return outlineMaterial;
        return Resources.Load<Material>("FieldOutline");
    }

    // ---------------------------------------------------------------
    // 안내·플레이어
    // ---------------------------------------------------------------

    // 안내는 공용 창구(FieldPrompt)를 거친다. 주인 추적 덕에 트리거가 겹쳐도 서로의 안내를 지우지 않는다.
    // FieldPrompt 가 없는 씬(모의본 Field_Mock 등)에서는 지금까지처럼 promptUI 를 직접 켜고 끈다 (Field_Interaction.md 6-3).
    private void SetPromptVisible(bool visible)
    {
        FieldPrompt prompt = FieldPrompt.Instance;
        if (prompt != null)
        {
            if (visible) prompt.Show(this, promptText);
            else prompt.Hide(this);
            return;
        }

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

    // 증거를 올려 둔 가구처럼 막는 콜라이더가 함께 붙을 수 있으므로
    // 첫 콜라이더가 아니라 isTrigger 인 것을 골라야 한다 (통합 발견 N-1).
    // 트리거가 하나도 없으면 전과 같이 첫 콜라이더를 들고 Awake 가 같은 경고를 낸다.
    private Collider ResolveTriggerCollider()
    {
        Collider[] colliders = GetComponents<Collider>();

        Collider fallback = null;
        foreach (Collider candidate in colliders)
        {
            if (candidate == null) continue;
            if (candidate.isTrigger) return candidate;
            if (fallback == null) fallback = candidate;
        }

        return fallback;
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
