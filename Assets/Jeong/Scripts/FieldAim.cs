using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 점 에임이 가리킬 수 있는 현장 대상 (Docs/Specs/Field_Aim.md 4장).
/// EvidencePickup·FieldInteractable 이 구현하고, OnEnable·OnDisable 에서 FieldAim 에 등록·해제한다.
/// </summary>
public interface IFieldAimTarget
{
    /// <summary>증거인지. 증거가 하나라도 맞으면 가구보다 증거를 고른다</summary>
    bool IsEvidence { get; }

    /// <summary>지금 가리킬 수 있는지 — 트리거 안이고 지금 안내할 것이 있다</summary>
    bool AimEligible { get; }

    /// <summary>지금 띄울 문구 (키 안내 제외. 서식은 FieldPrompt 가 입힌다)</summary>
    string AimPromptText { get; }

    /// <summary>자기와 자식의 켜진 Renderer 를 합친 월드 경계. 렌더러가 없으면 false (그 대상은 가리킬 수 없다)</summary>
    bool TryGetAimBounds(out Bounds bounds);
}

/// <summary>
/// 현장 점 에임 (Docs/Specs/Field_Aim.md 3장). 현장에 하나(Field/FieldUI).
/// 화면 가운데 점을 띄우고, 트리거 안에 있는 대상 중 화면 가운데 광선이 맞히는 것 하나를 포커스로 잡아
/// 그 대상의 안내만 FieldPrompt 로 띄운다. 대상은 포커스일 때만 E 를 받는다.
/// 이 컴포넌트가 없는 씬에서는 대상이 지금처럼 트리거만으로 동작한다 (폴백).
/// </summary>
public class FieldAim : MonoBehaviour
{
    /// <summary>
    /// 씬에 하나. 없으면 null
    /// </summary>
    public static FieldAim Instance { get; private set; }

    [Header("점")]
    [Tooltip("화면 가운데 점 UI. 현장에서 조작할 수 있을 때 항상 보인다")]
    [SerializeField] private GameObject dot;

    [Tooltip("가리키는 중이면 점을 조금 키운다. ⚠ 확인 필요 — 제안값 true")]
    [SerializeField] private bool growDotOnFocus = true;

    [Tooltip("가리키는 중의 점 배율. ⚠ 확인 필요 — 제안값 1.6")]
    [SerializeField] private float focusDotScale = 1.6f;

    [Header("광선")]
    [Tooltip("광선 길이(m). 트리거가 이미 거리를 거르므로 넉넉히 둔다. ⚠ 확인 필요 — 제안값 4")]
    [SerializeField] private float maxDistance = 4f;

    [Tooltip("작은 증거도 맞히기 쉽게 경계를 사방으로 넓히는 값(m). ⚠ 확인 필요 — 제안값 0.05")]
    [SerializeField] private float boundsPadding = 0.05f;

    // 경계를 모을 때 쓰는 공유 버퍼. 매 프레임 배열 할당을 피한다
    private static readonly List<Renderer> rendererBuffer = new List<Renderer>();

    private readonly List<IFieldAimTarget> targets = new List<IFieldAimTarget>();
    private IFieldAimTarget focused;
    private string focusedText;
    private Vector3 dotBaseScale = Vector3.one;
    private bool dotGrown;
    private Transform playerTransform;
    private Transform controllerOwner;
    private PlayerController playerController;

    /// <summary>
    /// 도메인 리로드를 끈 상태(Enter Play Mode Options)에서도 정적 참조를 매 실행마다 초기화한다
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"[FieldAim] 이미 '{Instance.name}' 에 점 에임이 있어 '{name}' 의 컴포넌트를 비활성화합니다.");
            enabled = false;
            return;
        }

        Instance = this;

        // 점을 자기 자신이나 부모로 연결하면 점을 숨길 때 FieldAim 까지 꺼진다
        if (dot != null && (dot == gameObject || transform.IsChildOf(dot.transform)))
        {
            Debug.LogWarning($"[FieldAim] {name}: dot 이 FieldAim 자신이나 부모입니다. 점은 별도 자식 오브젝트로 연결해야 합니다. 점 없이 동작합니다.");
            dot = null;
        }

        if (dot == null)
        {
            Debug.LogWarning($"[FieldAim] {name}: dot 이 연결되지 않았습니다. 점은 보이지 않고 가리키기는 그대로 동작합니다.");
        }
        else
        {
            dotBaseScale = dot.transform.localScale;
            dot.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnDisable()
    {
        if (Instance != this) return;

        // 구역이 꺼지면 포커스 안내와 점을 남기지 않는다
        SetFocus(null);
        SetDotVisible(false);
    }

    // ---------------------------------------------------------------
    // 대상 등록
    // ---------------------------------------------------------------

    /// <summary>대상을 등록한다. 대상이 OnEnable 에서 부른다 (Instance 가 늦게 깨어나면 대상의 Update 에서)</summary>
    public void Register(IFieldAimTarget target)
    {
        if (target == null || targets.Contains(target)) return;
        targets.Add(target);
    }

    /// <summary>대상 등록을 푼다. 포커스였으면 그 안내를 내린다</summary>
    public void Unregister(IFieldAimTarget target)
    {
        if (target == null) return;
        targets.Remove(target);
        if (ReferenceEquals(focused, target)) SetFocus(null);
    }

    /// <summary>지금 점이 이 대상을 가리키고 있는지. 대상은 이것이 true 일 때만 E 를 받는다</summary>
    public bool IsFocused(IFieldAimTarget target)
    {
        return target != null && ReferenceEquals(focused, target);
    }

    /// <summary>지금 점이 가리키는 대상이 있는지. 방 문(RoomDoor)이 일찍 나가기 안내보다 이 안내를 먼저 띄우려고 읽는다 (Field_Room_Door.md 3장)</summary>
    public bool HasFocus => focused != null;

    // ---------------------------------------------------------------
    // 매 프레임
    // ---------------------------------------------------------------

    private void LateUpdate()
    {
        Camera cam;
        if (!CanAim(out cam))
        {
            SetFocus(null);
            SetDotVisible(false);
            return;
        }

        SetDotVisible(true);
        SetFocus(PickTarget(cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))));
    }

    // 플레이어가 없거나 조작이 막혀 있거나 카메라가 없으면 가리킬 수 없다 (수첩·심문 UI 를 열면 점이 숨는다).
    // 시간이 끝난 방 안에서도 가리킬 수 없다 — 포커스가 없으니 증거·가구가 E 를 받지 않는다 (Field_Room_Door.md 4-4)
    private bool CanAim(out Camera cam)
    {
        cam = null;

        Transform player = ResolvePlayer();
        if (player == null) return false;

        PlayerController controller = ResolvePlayerController(player);
        if (controller != null && controller.IsBlocked) return false;

        FieldRoomTimer timer = FieldRoomTimer.Instance;
        if (timer != null && timer.InteractionLocked) return false;

        cam = Camera.main;
        return cam != null;
    }

    // 증거가 하나라도 맞으면 증거 중 가장 가까운 것, 없으면 가구 중 가장 가까운 것.
    // 열린 서랍 안 증거를 가리킬 때 서랍 경계가 먼저 맞아도 증거를 고르기 위해서다.
    // 물리 가림(벽 너머)은 보지 않는다 — 트리거가 이미 방 안으로 거른다.
    private IFieldAimTarget PickTarget(Ray ray)
    {
        IFieldAimTarget bestEvidence = null;
        IFieldAimTarget bestOther = null;
        float evidenceDistance = float.MaxValue;
        float otherDistance = float.MaxValue;

        for (int i = targets.Count - 1; i >= 0; i--)
        {
            IFieldAimTarget target = targets[i];
            if (IsGone(target))
            {
                targets.RemoveAt(i);
                continue;
            }

            if (!target.AimEligible) continue;

            float distance;
            if (!TryHit(target, ray, out distance)) continue;

            if (target.IsEvidence)
            {
                if (distance < evidenceDistance)
                {
                    bestEvidence = target;
                    evidenceDistance = distance;
                }
            }
            else if (distance < otherDistance)
            {
                bestOther = target;
                otherDistance = distance;
            }
        }

        return bestEvidence != null ? bestEvidence : bestOther;
    }

    private bool TryHit(IFieldAimTarget target, Ray ray, out float distance)
    {
        distance = 0f;

        Bounds bounds;
        if (!target.TryGetAimBounds(out bounds)) return false;

        // Expand 는 크기에 더하므로 사방으로 boundsPadding 만큼 넓히려면 두 배를 준다
        bounds.Expand(boundsPadding * 2f);

        // 카메라가 경계 안이면 거리 0 으로 맞은 것으로 본다. 밖이면 광선 앞쪽에서 맞은 것만 받는다
        if (bounds.Contains(ray.origin)) return true;
        return bounds.IntersectRay(ray, out distance) && distance >= 0f && distance <= maxDistance;
    }

    // 포커스가 바뀌면 이전 대상의 안내를 내리고 새 대상의 안내를 띄운다.
    // 같은 대상이어도 문구가 바뀌면(가구 열기 → 열린 뒤 문구) 다시 띄운다.
    private void SetFocus(IFieldAimTarget next)
    {
        string nextText = next != null ? next.AimPromptText : null;
        if (ReferenceEquals(next, focused) && nextText == focusedText) return;

        FieldPrompt prompt = FieldPrompt.Instance;
        if (focused != null && !ReferenceEquals(focused, next) && prompt != null) prompt.Hide(focused);

        focused = next;
        focusedText = nextText;

        if (next != null && prompt != null)
        {
            if (string.IsNullOrEmpty(nextText)) prompt.Hide(next);
            else prompt.Show(next, nextText);
        }

        UpdateDotScale();
    }

    // ---------------------------------------------------------------
    // 점
    // ---------------------------------------------------------------

    private void SetDotVisible(bool visible)
    {
        if (dot != null && dot.activeSelf != visible) dot.SetActive(visible);
    }

    private void UpdateDotScale()
    {
        if (dot == null) return;

        bool grow = growDotOnFocus && focused != null;
        if (grow == dotGrown) return;

        dotGrown = grow;
        dot.transform.localScale = grow ? dotBaseScale * focusDotScale : dotBaseScale;
    }

    // ---------------------------------------------------------------
    // 경계·플레이어
    // ---------------------------------------------------------------

    /// <summary>
    /// root 와 자식의 켜진 Renderer 를 합친 월드 경계 (명세 4장). 윤곽선 자식(FieldOutline (auto))은 뺀다.
    /// 켜진 렌더러가 하나도 없으면 false — 그 대상은 가리킬 수 없다.
    /// </summary>
    public static bool TryGetRendererBounds(Transform root, out Bounds bounds)
    {
        bounds = default;
        if (root == null) return false;

        bool found = false;
        root.GetComponentsInChildren(false, rendererBuffer);
        foreach (Renderer renderer in rendererBuffer)
        {
            if (renderer == null || !renderer.enabled) continue;
            if (FieldOutlineSet.IsOutline(renderer.gameObject)) continue;

            if (found)
            {
                bounds.Encapsulate(renderer.bounds);
            }
            else
            {
                bounds = renderer.bounds;
                found = true;
            }
        }

        rendererBuffer.Clear();
        return found;
    }

    // 등록을 풀지 못하고 파괴된 대상을 걸러 낸다 (OnDisable 이 먼저 불리므로 보통은 없다)
    private static bool IsGone(IFieldAimTarget target)
    {
        if (target == null) return true;
        Object unityObject = target as Object;
        return !ReferenceEquals(unityObject, null) && unityObject == null;
    }

    private Transform ResolvePlayer()
    {
        // 매 프레임 보므로 찾은 것을 들고 있는다 (FieldInteractable 과 같은 투). 꺼진 플레이어는 없는 것으로 본다
        if (playerTransform != null && playerTransform.gameObject.activeInHierarchy) return playerTransform;
        GameObject tagged = GameObject.FindWithTag("Player");
        playerTransform = tagged != null ? tagged.transform : null;
        return playerTransform;
    }

    // 플레이어가 바뀔 때만 다시 찾는다. 컨트롤러가 없는 플레이어는 막히지 않은 것으로 본다
    private PlayerController ResolvePlayerController(Transform player)
    {
        if (ReferenceEquals(player, controllerOwner)) return playerController;
        controllerOwner = player;
        playerController = player != null ? player.GetComponentInParent<PlayerController>() : null;
        return playerController;
    }
}
