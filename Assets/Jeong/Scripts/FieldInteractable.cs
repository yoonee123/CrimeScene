using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// FieldInteractable 의 움직임 방식 (Docs/Specs/Field_Interaction.md 5장).
/// 애니메이터·물리를 쓰지 않고 Transform 로컬 값만 보간한다.
/// </summary>
public enum FieldMotion
{
    None,
    Move,
    Rotate
}

/// <summary>
/// 윤곽선 자식 묶음 (Docs/Specs/Field_Interaction.md 5-2). 인버티드 헐 — 같은 메시를 하나 더 그려 테두리만 남긴다.
/// 런타임에만 만들고 HideFlags.DontSave 를 달아 씬·프리팹에 저장되지 않는다 (수동 확인 17번).
/// FieldInteractable 과 EvidencePickup 이 같이 쓴다. MonoBehaviour 가 아니다.
/// </summary>
public class FieldOutlineSet
{
    private const string ChildName = "FieldOutline (auto)";

    private readonly List<GameObject> outlines = new List<GameObject>();
    private bool visible;

    /// <summary>만들어진 윤곽선 개수. 0 이면 윤곽선이 없는 것이고 그래도 정상 동작이다</summary>
    public int Count => outlines.Count;

    /// <summary>
    /// 이 묶음이 만든 윤곽선 자식인지. 점 에임 경계에서 뺀다 (Field_Aim.md 4장).
    /// 런타임 생성물(DontSave)만 이름을 비교하므로 보통 렌더러에는 문자열 할당이 없다.
    /// </summary>
    public static bool IsOutline(GameObject candidate)
    {
        return candidate != null
            && (candidate.hideFlags & HideFlags.DontSave) != 0
            && candidate.name == ChildName;
    }

    /// <summary>
    /// root 아래의 MeshRenderer 마다 윤곽선 자식을 만든다. 처음에는 모두 꺼 둔다.
    /// material 이 null 이면 아무 것도 만들지 않고 조용히 돌아간다 (수동 확인 18번).
    /// SkinnedMeshRenderer 는 MeshRenderer 를 상속하지 않으므로 애초에 걸리지 않는다.
    /// 정적 배칭에 들어간 렌더러도 건너뛴다 (Field_Interaction_Hardening.md 2장).
    /// </summary>
    public void Build(Transform root, Material material)
    {
        Clear();
        if (root == null || material == null) return;

        MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer renderer in renderers)
        {
            if (renderer == null) continue;

            // 정적 배칭된 렌더러는 sharedMesh 가 그 배치의 통합 메시로 바뀐다.
            // 그것을 복제하면 엉뚱한 자리에 단색 덩어리가 생기므로 윤곽선만 건너뛴다.
            // 상호작용은 그대로 동작한다 (Field_Interaction_Hardening.md 2장).
            if (renderer.isPartOfStaticBatch) continue;

            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) continue;

            GameObject outline = new GameObject(ChildName);
            outline.hideFlags = HideFlags.DontSave;
            // 로컬 변환은 그대로 둔다 (두께는 셰이더가 노멀 방향으로 처리한다)
            outline.transform.SetParent(renderer.transform, false);

            MeshFilter outlineFilter = outline.AddComponent<MeshFilter>();
            outlineFilter.sharedMesh = filter.sharedMesh;

            MeshRenderer outlineRenderer = outline.AddComponent<MeshRenderer>();
            outlineRenderer.sharedMaterial = material;
            outlineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            outlineRenderer.receiveShadows = false;

            outline.SetActive(false);
            outlines.Add(outline);
        }
    }

    /// <summary>윤곽선을 한꺼번에 켜고 끈다. 값이 그대로면 아무 일도 하지 않는다</summary>
    public void SetVisible(bool value)
    {
        if (visible == value) return;
        visible = value;

        foreach (GameObject outline in outlines)
        {
            if (outline != null) outline.SetActive(value);
        }
    }

    private void Clear()
    {
        foreach (GameObject outline in outlines)
        {
            if (outline != null) Object.Destroy(outline);
        }
        outlines.Clear();
        visible = false;
    }
}

/// <summary>
/// 조작해야 드러나는 가구 (Docs/Specs/Field_Interaction.md 5장). 서랍·액자·침대 밑에 공통으로 붙인다.
/// 플레이어가 트리거에 들어오면 FieldPrompt 로 안내를 띄우고, E 를 받으면
/// revealTargets 를 켜고 movingPart 를 목표 로컬 값으로 보간한다.
/// 숨긴 증거는 EvidencePickup 오브젝트를 꺼 두면 되고, 켜지는 순간 EvidencePickup.OnEnable 이
/// 플레이어 위치를 다시 판정하므로 여기서 따로 해 줄 일이 없다.
/// 열린 상태는 저장하지 않는다. 씬을 다시 불러오면 닫힌 상태로 돌아간다.
/// 현장에 FieldAim 이 있으면 트리거 안 + 점이 가리킬 때만 안내가 뜨고 E 를 받는다 (Docs/Specs/Field_Aim.md 5-1).
/// FieldAim 이 없으면 지금처럼 트리거만으로 동작한다 (폴백).
/// </summary>
public class FieldInteractable : MonoBehaviour, IFieldAimTarget
{
    [Header("안내")]
    [Tooltip("안내 문구. FieldPrompt 가 서식(기본 \"{0} [E]\")으로 키 안내를 뒤에 붙인다. 예: \"서랍 열기\", \"액자 뒤를 본다\"")]
    [SerializeField] private string promptText = "조사하기";

    [Tooltip("열린 뒤 띄울 문구. 비어 있으면 안내를 숨긴다")]
    [SerializeField] private string promptAfterOpen = "";

    [Header("드러낼 것")]
    [Tooltip("조작했을 때 켜는 오브젝트들. 보통 그 안의 증거. 비어 있어도 된다 (움직임만). 같은 프리팹 안의 오브젝트만 가리킬 수 있다")]
    [SerializeField] private GameObject[] revealTargets;

    [Header("움직임")]
    [Tooltip("None: 움직이지 않는다 / Move: targetLocalPosition 으로 / Rotate: targetLocalEuler 로")]
    [SerializeField] private FieldMotion motion = FieldMotion.None;

    [Tooltip("움직일 부분. 비어 있으면 자기 자신")]
    [SerializeField] private Transform movingPart;

    [Tooltip("motion 이 Move 일 때의 목표 로컬 위치")]
    [SerializeField] private Vector3 targetLocalPosition;

    [Tooltip("motion 이 Rotate 일 때의 목표 로컬 회전 (오일러 각)")]
    [SerializeField] private Vector3 targetLocalEuler;

    [Tooltip("보간 시간(초). 0 이면 즉시")]
    [SerializeField] private float duration = 0.35f;

    [Header("동작")]
    [Tooltip("한 번 열면 다시 반응하지 않는다")]
    [SerializeField] private bool openOnce = true;

    [Header("소리 (선택)")]
    [Tooltip("조작할 때 한 번 재생한다. AudioSource 가 같이 붙어 있으면 그것으로, 없으면 위치 재생. openClip 이 있으면 openClip 만 낸다")]
    [SerializeField] private AudioClip sfx;

    [Tooltip("열 때(조작해 움직임을 시작할 때) 한 번, AudioManager 효과음 소스로 (Docs/Specs/Sound_Hookup.md 4장). 비우면 위 sfx 그대로. ⚠ 확인 필요 — 제안: 서랍·문 끼익 소리, 금고 열쇠 소리")]
    [SerializeField] private AudioClip openClip;

    [Header("윤곽선 힌트 (명세 5-2)")]
    [Tooltip("윤곽선을 쓸지. 비균일 스케일 가구에서 두께가 고르지 않으면 이 가구만 끈다")]
    [SerializeField] private bool highlight = true;

    [Tooltip("윤곽선이 켜지는 거리(m). 상호작용 트리거보다 넓게 둔다 (명세 10장 제안값 4)")]
    [SerializeField] private float highlightRadius = 4f;

    [Tooltip("FieldOutline 머티리얼. 비면 Resources/FieldOutline 을 찾는다. 둘 다 없으면 윤곽선만 없고 나머지는 정상 동작한다")]
    [SerializeField] private Material outlineMaterial;

    // ---------------------------------------------------------------
    // 점 에임 대상 (Field_Aim.md 4장)
    // ---------------------------------------------------------------

    /// <summary>가구다. 증거가 함께 맞으면 점 에임은 증거를 고른다</summary>
    public bool IsEvidence => false;

    /// <summary>트리거 안 + 지금 문구가 비어 있지 않음 — 지금 "안내를 띄울 조건" 그대로</summary>
    public bool AimEligible => playerInside && isActiveAndEnabled && !string.IsNullOrEmpty(CurrentPromptText);

    /// <summary>지금 띄울 문구. 열기 전 promptText, openOnce 로 열린 뒤 promptAfterOpen</summary>
    public string AimPromptText => CurrentPromptText;

    /// <summary>자기와 자식의 켜진 렌더러 경계 (윤곽선 자식 제외)</summary>
    public bool TryGetAimBounds(out Bounds bounds)
    {
        return FieldAim.TryGetRendererBounds(transform, out bounds);
    }

    private string CurrentPromptText => (opened && openOnce) ? promptAfterOpen : promptText;

    private bool playerInside;
    private bool opened;
    private FieldAim aimHost;
    private Collider triggerCollider;
    private AudioSource audioSource;
    private PlayerController playerController;
    private Transform playerTransform;
    private Coroutine motionRoutine;
    private readonly FieldOutlineSet outlineSet = new FieldOutlineSet();

    private void Awake()
    {
        triggerCollider = ResolveTriggerCollider();
        if (triggerCollider == null)
        {
            Debug.LogError($"[FieldInteractable] {name}: 콜라이더가 없습니다. 트리거 콜라이더가 필요합니다.");
        }
        else if (!triggerCollider.isTrigger)
        {
            Debug.LogWarning($"[FieldInteractable] {name}: 콜라이더가 isTrigger 가 아닙니다. 진입/이탈 판정이 되지 않습니다.");
        }

        audioSource = GetComponent<AudioSource>();

        // 윤곽선 자식은 런타임에만 만든다 (명세 5-2). 머티리얼이 없으면 조용히 건너뛴다
        if (highlight) outlineSet.Build(transform, ResolveOutlineMaterial());
    }

    private void OnEnable()
    {
        TryRegisterAim();

        // 부모가 다시 켜거나 구역을 재진입할 때 플레이어가 이미 안에 있으면 OnTriggerEnter 가 오지 않으므로 직접 판정한다
        playerInside = IsPlayerInsideTrigger();
        RefreshPrompt();
    }

    private void OnDisable()
    {
        // 점 에임 포커스였으면 FieldAim 이 안내를 내린다
        UnregisterAim();

        if (motionRoutine != null)
        {
            StopCoroutine(motionRoutine);
            motionRoutine = null;
        }

        // 보간 중에 꺼지면 반쯤 열린 가구가 남으므로 목표값으로 즉시 맞춘다 (한 번도 열지 않았으면 손대지 않는다)
        if (opened) ApplyMotionTarget();

        FieldPrompt prompt = FieldPrompt.Instance;
        if (prompt != null) prompt.Hide(this);
        playerInside = false;
        outlineSet.SetVisible(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = true;
        RefreshPrompt();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = false;
        RefreshPrompt();
    }

    private void Update()
    {
        // FieldAim 이 나중에 깨어난 경우를 위한 지연 등록 (EvidencePickup.TrySubscribe 와 같은 방식)
        if (aimHost == null) TryRegisterAim();

        UpdateHighlight();

        if (!playerInside) return;
        if (opened && openOnce) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;

        // 점 에임이 있으면 점이 이 가구를 가리킬 때만 받는다 (Field_Aim.md 5-1). 없으면 트리거만 (폴백)
        FieldAim aim = FieldAim.Instance;
        if (aim != null && !aim.IsFocused(this)) return;

        // UI·연출로 조작이 막혀 있으면 무시 (EvidencePickup 과 같은 규칙)
        PlayerController controller = ResolvePlayerController();
        if (controller != null && controller.IsBlocked) return;

        Operate();
    }

    // ---------------------------------------------------------------
    // 조작
    // ---------------------------------------------------------------

    private void Operate()
    {
        opened = true;

        int revealed = 0;
        if (revealTargets != null)
        {
            foreach (GameObject target in revealTargets)
            {
                if (target == null) continue;
                target.SetActive(true);
                revealed++;
            }
        }

        // 소리 칸을 둘 다 채웠으면 openClip 만 낸다 (같은 순간에 두 번 나지 않게)
        if (openClip != null)
        {
            Sfx.Play(openClip);
        }
        else if (sfx != null)
        {
            if (audioSource != null) audioSource.PlayOneShot(sfx);
            else AudioSource.PlayClipAtPoint(sfx, transform.position);
        }

        StartMotion();
        RefreshPrompt();

        Debug.Log($"[FieldInteractable] {name} 조작, 드러낸 것 {revealed}개");
    }

    private void StartMotion()
    {
        if (motion == FieldMotion.None) return;

        if (motionRoutine != null)
        {
            StopCoroutine(motionRoutine);
            motionRoutine = null;
        }

        if (duration <= 0f || !isActiveAndEnabled)
        {
            ApplyMotionTarget();
            return;
        }

        motionRoutine = StartCoroutine(MotionRoutine());
    }

    private IEnumerator MotionRoutine()
    {
        Transform part = ResolveMovingPart();
        if (part == null)
        {
            motionRoutine = null;
            yield break;
        }

        Vector3 fromPosition = part.localPosition;
        Quaternion fromRotation = part.localRotation;
        Quaternion toRotation = Quaternion.Euler(targetLocalEuler);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));

            if (motion == FieldMotion.Move) part.localPosition = Vector3.Lerp(fromPosition, targetLocalPosition, t);
            else part.localRotation = Quaternion.Slerp(fromRotation, toRotation, t);

            yield return null;
        }

        ApplyMotionTarget();
        motionRoutine = null;
    }

    private void ApplyMotionTarget()
    {
        if (motion == FieldMotion.None) return;

        Transform part = ResolveMovingPart();
        if (part == null) return;

        if (motion == FieldMotion.Move) part.localPosition = targetLocalPosition;
        else part.localRotation = Quaternion.Euler(targetLocalEuler);
    }

    private Transform ResolveMovingPart()
    {
        return movingPart != null ? movingPart : transform;
    }

    // ---------------------------------------------------------------
    // 윤곽선 힌트 (명세 5-2)
    // ---------------------------------------------------------------

    // 안내(트리거)보다 넓은 반경에서 켠다. 방에 들어서면 만질 수 있는 가구가 먼저 보이고, 다가가면 안내가 뜬다.
    private void UpdateHighlight()
    {
        if (!highlight || outlineSet.Count == 0) return;

        // 할 일이 끝난 가구는 빛나지 않는다 (수동 확인 15번)
        if (opened && openOnce)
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

    // 지금 상태에 맞는 문구를 띄우거나 숨긴다. FieldPrompt 가 없는 씬에서는 아무 일도 하지 않는다.
    // FieldAim 이 있으면 띄우고 끄는 것은 FieldAim 몫이라 손대지 않는다 (Field_Aim.md 5-1). 여기서 끄면 FieldAim 이
    // 같은 포커스를 들고 있는 동안 다시 띄우지 않는다. 이탈·열기는 AimEligible·AimPromptText 가 바뀌어 FieldAim 이 맞추고, 비활성은 OnDisable 이 내린다.
    private void RefreshPrompt()
    {
        if (FieldAim.Instance != null) return;

        FieldPrompt prompt = FieldPrompt.Instance;
        if (prompt == null) return;

        if (!playerInside)
        {
            prompt.Hide(this);
            return;
        }

        string text = CurrentPromptText;
        if (string.IsNullOrEmpty(text)) prompt.Hide(this);
        else prompt.Show(this, text);
    }

    // FieldAim 에 등록한다. Instance 가 늦게 깨어나면 Update 에서 다시 시도한다
    private void TryRegisterAim()
    {
        if (aimHost != null || FieldAim.Instance == null) return;

        aimHost = FieldAim.Instance;
        aimHost.Register(this);

        // 등록 전에 트리거 경로로 띄운 안내가 있으면 내린다. 이제부터 띄우고 끄는 것은 FieldAim 이다
        FieldPrompt prompt = FieldPrompt.Instance;
        if (prompt != null) prompt.Hide(this);
    }

    private void UnregisterAim()
    {
        if (aimHost != null) aimHost.Unregister(this);
        aimHost = null;
    }

    private Transform ResolvePlayer()
    {
        // 매 프레임 거리를 재므로 찾은 것을 들고 있는다 (EvidencePickup 과 같은 투)
        if (playerTransform != null && playerTransform.gameObject.activeInHierarchy) return playerTransform;
        GameObject tagged = GameObject.FindWithTag("Player");
        playerTransform = tagged != null ? tagged.transform : null;
        return playerTransform;
    }

    private PlayerController ResolvePlayerController()
    {
        if (playerController != null && playerController.gameObject.activeInHierarchy) return playerController;
        Transform target = ResolvePlayer();
        playerController = target != null ? target.GetComponentInParent<PlayerController>() : null;
        return playerController;
    }

    // 가구에는 플레이어를 막는 콜라이더와 트리거 콜라이더가 함께 붙는 것이 표준이므로
    // (Field_Structure.md 5장) 첫 콜라이더가 아니라 isTrigger 인 것을 골라야 한다 (통합 발견 N-1).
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
