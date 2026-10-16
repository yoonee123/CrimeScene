using UnityEngine;

/// <summary>
/// 현장의 증거 오브젝트 하나 (Docs/Specs/Evidence_Acquisition.md 4-2).
/// 트리거 콜라이더(isTrigger) 안에서 E 키를 누르면 EvidenceState.Acquire 로 서버에 획득을 기록한다.
/// 상호작용 방식은 Inter_Trigger 와 같다 (Player 태그 진입/이탈로 안내 UI 표시, 재진입 보정 포함).
/// 현장에 FieldAim 이 있으면 트리거 안 + 점이 가리킬 때만 안내가 뜨고 E 를 받는다 (Docs/Specs/Field_Aim.md 5-1).
/// FieldAim 이 없으면 지금처럼 트리거만으로 동작한다 (폴백).
/// </summary>
public class EvidencePickup : MonoBehaviour, IFieldAimTarget
{
    [Header("증거")]
    [Tooltip("DB item_id. 비어 있으면 오브젝트 이름을 쓴다")]
    [SerializeField] private string itemId;

    [Header("안내")]
    [Tooltip("증거 문구는 FieldPrompt 의 evidenceText(\"수집\") 하나로 통일했다 (Field_Aim.md 5-1). 이 값은 그 문구가 비어 있을 때만 쓴다. 직렬화 값을 지키려고 남긴 필드다")]
    [SerializeField] private string promptText = "조사하기";

    [Tooltip("FieldPrompt 가 없는 씬의 폴백 안내 오브젝트 (Field_Interaction.md 6-3). FieldPrompt 가 있으면 쓰지 않으므로 비워 둔다")]
    [SerializeField] private GameObject promptUI;

    [Tooltip("획득하면 이 오브젝트를 비활성화한다")]
    [SerializeField] private bool hideWhenAcquired = true;

    [Header("소리 (선택, Docs/Specs/Sound_Hookup.md 4장)")]
    [Tooltip("서버가 획득을 기록했을 때(성공 콜백) 한 번. 비우면 소리 없음. 실패하면 내지 않는다. ⚠ 확인 필요 — 제안: 카메라 돌아가는 소리 또는 종이 넘기는 소리")]
    [SerializeField] private AudioClip pickupClip;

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

    /// <summary>서버 획득 요청이 진행 중인지. 진행 중이면 이 증거를 드러낸 가구가 닫히지 않는다 (Field_Furniture_Close.md 2장)</summary>
    public bool IsRequesting => requesting;

    // ---------------------------------------------------------------
    // 점 에임 대상 (Field_Aim.md 4장)
    // ---------------------------------------------------------------

    /// <summary>증거다. 점 에임은 가구보다 증거를 먼저 고른다</summary>
    public bool IsEvidence => true;

    /// <summary>트리거 안 + 미획득 + 요청 중 아님 — 지금 "안내를 띄울 조건" 그대로</summary>
    public bool AimEligible => playerInside && !requesting && isActiveAndEnabled && !IsAcquired;

    /// <summary>FieldPrompt 의 증거 문구("수집"). FieldPrompt 가 없거나 그 문구가 비면 promptText</summary>
    public string AimPromptText
    {
        get
        {
            FieldPrompt prompt = FieldPrompt.Instance;
            if (prompt != null && !string.IsNullOrEmpty(prompt.EvidenceText)) return prompt.EvidenceText;
            return promptText;
        }
    }

    /// <summary>자기와 자식의 켜진 렌더러 경계 (윤곽선 자식 제외)</summary>
    public bool TryGetAimBounds(out Bounds bounds)
    {
        return FieldAim.TryGetRendererBounds(transform, out bounds);
    }

    private bool playerInside;
    private bool requesting;
    private bool subscribed;
    private FieldAim aimHost;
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
        TryRegisterAim();

        // 부모가 다시 켜거나 구역을 재진입할 때 플레이어가 이미 안에 있으면 OnTriggerEnter 가 오지 않으므로 직접 판정한다
        playerInside = IsPlayerInsideTrigger();
        ApplyAcquiredState();
    }

    private void OnDisable()
    {
        // 점 에임 포커스였으면 FieldAim 이 안내를 내린다
        UnregisterAim();

        // 내가 안내를 띄운 상태였을 때만 끈다 (공유 promptUI 를 다른 증거가 쓰고 있을 수 있다)
        if (playerInside) SetPromptVisible(false);
        // 점 에임 경로에서는 SetPromptVisible 이 손대지 않으므로 내 안내만 직접 내린다 (주인일 때만 숨는다)
        HideOwnPrompt();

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
        // FieldAim 이 나중에 깨어난 경우를 위한 지연 등록
        if (aimHost == null) TryRegisterAim();

        UpdateHighlight();

        if (!playerInside || requesting || !Input.GetKeyDown(KeyCode.E)) return;

        // 점 에임이 있으면 점이 이 증거를 가리킬 때만 받는다 (Field_Aim.md 5-1). 없으면 트리거만 (폴백)
        FieldAim aim = FieldAim.Instance;
        if (aim != null && !aim.IsFocused(this)) return;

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
                // 오브젝트를 끄기 전에 부른다. 재생은 AudioManager(또는 따로 만든 재생 오브젝트)가 하므로 꺼져도 끊기지 않는다
                Sfx.Play(pickupClip);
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

    // ---------------------------------------------------------------
    // FieldAim 연동 (Field_Aim.md 3장) — Instance 가 늦게 깨어나면 Update 에서 다시 시도한다 (TrySubscribe 와 같은 방식)
    // ---------------------------------------------------------------

    private void TryRegisterAim()
    {
        if (aimHost != null || FieldAim.Instance == null) return;

        aimHost = FieldAim.Instance;
        aimHost.Register(this);

        // 등록 전에 트리거 경로로 띄운 안내가 있으면 내린다. 이제부터 띄우고 끄는 것은 FieldAim 이다
        HideOwnPrompt();
    }

    private void UnregisterAim()
    {
        if (aimHost != null) aimHost.Unregister(this);
        aimHost = null;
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
    // FieldAim 이 있으면 띄우고 끄는 것은 FieldAim 몫이라 손대지 않는다 (Field_Aim.md 5-1). 여기서 끄면 FieldAim 이
    // 같은 포커스를 들고 있는 동안 다시 띄우지 않는다. 이탈·획득은 AimEligible 이 false 가 되어 FieldAim 이 내리고, 비활성은 OnDisable 이 내린다.
    private void SetPromptVisible(bool visible)
    {
        if (FieldAim.Instance != null) return;

        FieldPrompt prompt = FieldPrompt.Instance;
        if (prompt != null)
        {
            if (visible) prompt.Show(this, AimPromptText);
            else prompt.Hide(this);
            return;
        }

        if (promptUI != null) promptUI.SetActive(visible);
    }

    // 내가 주인인 안내만 내린다. 다른 주인이 띄운 안내는 FieldPrompt 가 건드리지 않는다
    private void HideOwnPrompt()
    {
        FieldPrompt prompt = FieldPrompt.Instance;
        if (prompt != null) prompt.Hide(this);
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
