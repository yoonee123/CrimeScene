using TMPro;
using UnityEngine;

/// <summary>
/// "이 자리에서 E 를 누르면 다음 구역으로" (Docs/Specs/Field_Flow_Timer.md 4장). 오프닝 출구와 현장 출구 둘 다 이것으로 한다.
/// 같은 오브젝트에 isTrigger 가 켜진 Collider 가 있어야 하고, 플레이어는 Player 태그다.
/// 안내 UI 는 자기 것(promptRoot·promptLabel)을 쓰고, 둘 다 비어 있으면 FieldPrompt 를 쓴다 (현장).
/// 전환은 ScreenFader 의 검은 순간에 GameFlowManager.RequestZone 으로 요청한다. 페이드가 없으면 바로 요청한다.
/// 에임 대상이 아니다 — 트리거 안에만 들어오면 E 가 먹는다 (Field_Aim.md 와 독립).
/// </summary>
public class ZoneDoor : MonoBehaviour
{
    [Header("이동")]
    [Tooltip("E 를 누르면 갈 구역")]
    [SerializeField] private GameZone target = GameZone.Field;

    [Tooltip("안내 문구. 예: \"현장으로 출발\", \"수사 마치고 심문실로\"")]
    [SerializeField] private string promptText = "현장으로 출발";

    [Tooltip("켜면 Unlock() 이 불릴 때까지 안내도 E 도 없다. 한 번 풀리면 다시 잠기지 않는다")]
    [SerializeField] private bool startLocked = false;

    [Header("두 번 누르기 (⚠ 확인 필요 — 실수로 이동하는 것을 막는 안)")]
    [Tooltip("켜면 첫 E 에 confirmText 를 띄우고, confirmWindow 안에 E 를 한 번 더 눌러야 간다")]
    [SerializeField] private bool confirmTwice = false;

    [Tooltip("첫 E 뒤에 띄울 문구. ⚠ 확인 필요 — 제안값")]
    [SerializeField] private string confirmText = "한 번 더 누르면 이동";

    [Tooltip("두 번째 E 를 기다리는 시간(초). ⚠ 확인 필요 — 제안값 3")]
    [SerializeField] private float confirmWindow = 3f;

    [Header("자기 안내 UI (FieldPrompt 가 없는 곳 — 오프닝 등)")]
    [Tooltip("켜고 끌 안내 오브젝트. promptLabel 과 둘 다 비어 있으면 FieldPrompt.Instance 를 쓴다")]
    [SerializeField] private GameObject promptRoot;

    [Tooltip("문구를 쓸 TMP_Text")]
    [SerializeField] private TMP_Text promptLabel;

    [Tooltip("자기 안내 UI 의 문구 모양. {0} 자리에 문구가 들어간다. ⚠ 확인 필요 — 제안값 \"{0} [E]\" (FieldPrompt 를 쓸 때는 FieldPrompt 의 모양을 따른다)")]
    [SerializeField] private string promptFormat = "{0} [E]";

    [Header("플레이어 (비어 있으면 Player 태그로 탐색)")]
    [SerializeField] private Transform player;

    [Header("소리 (선택, Docs/Specs/Sound_Hookup.md 4장)")]
    [Tooltip("전환을 시작할 때(페이드를 걸 때) 한 번. 비우면 소리 없음. 다른 페이드와 겹쳐 E 가 무시되면 내지 않는다. ⚠ 확인 필요 — 제안: 문 소리")]
    [SerializeField] private AudioClip useClip;

    /// <summary>잠겨 있으면 안내도 E 도 없다</summary>
    public bool IsLocked { get; private set; }

    private Collider triggerCollider;
    private PlayerController playerController;
    private bool playerInside;
    private bool promptShown;
    private bool warnedNoPrompt;

    // 두 번 누르기: 첫 E 를 받은 뒤 기다리는 중인지와 마감 시각 (unscaled)
    private bool confirming;
    private float confirmUntil;

    // E 로 페이드를 걸어 두고 검은 순간을 기다리는 중
    private bool transitioning;

    private void Awake()
    {
        IsLocked = startLocked;

        triggerCollider = ResolveTriggerCollider();
        if (triggerCollider == null || !triggerCollider.isTrigger)
        {
            Debug.LogWarning($"[ZoneDoor] '{name}' 에 isTrigger 가 켜진 Collider 가 없어 동작하지 않습니다.");
        }
    }

    private void OnEnable()
    {
        // 구역을 재진입할 때 플레이어가 이미 트리거 안이면 OnTriggerEnter 가 오지 않으므로 직접 판정한다
        playerInside = IsPlayerInsideTrigger();
        confirming = false;
        transitioning = false;
        RefreshPrompt();
    }

    private void OnDisable()
    {
        playerInside = false;
        confirming = false;
        transitioning = false;
        SetPrompt(null);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = true;
        confirming = false;
        RefreshPrompt();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = false;
        confirming = false;
        RefreshPrompt();
    }

    private void Update()
    {
        if (transitioning)
        {
            ScreenFader activeFader = ScreenFader.Instance;
            if (activeFader != null && activeFader.IsFading) return;

            // 검은 순간이 오지 않은 채 페이드가 끝났다(페이드가 도중에 꺼진 경우). 다시 E 를 받을 수 있게 되돌린다
            FinishTransition();
        }

        if (!playerInside || IsLocked) return;

        // 두 번 누르기의 기다림이 끝나면 원래 문구로 돌아간다
        if (confirming && Time.unscaledTime > confirmUntil)
        {
            confirming = false;
            RefreshPrompt();
        }

        if (!Input.GetKeyDown(KeyCode.E)) return;

        // UI·연출로 조작이 막혀 있으면 무시 (EvidencePickup 과 같은 규칙)
        PlayerController controller = ResolvePlayerController();
        if (controller != null && controller.IsBlocked) return;

        // 페이드 중이면 무시 (다른 전환이 진행 중)
        ScreenFader fader = ScreenFader.Instance;
        if (fader != null && fader.IsFading) return;

        if (confirmTwice && !confirming)
        {
            confirming = true;
            confirmUntil = Time.unscaledTime + confirmWindow;
            RefreshPrompt();
            return;
        }

        Go();
    }

    /// <summary>
    /// 잠금을 푼다. 한 번 풀리면 다시 잠그지 않는다 (다시 하기는 씬을 다시 불러 초기값으로 돌아간다).
    /// 플레이어가 이미 트리거 안이면 안내를 바로 띄운다.
    /// </summary>
    public void Unlock()
    {
        if (!IsLocked) return;

        IsLocked = false;
        if (isActiveAndEnabled)
        {
            playerInside = playerInside || IsPlayerInsideTrigger();
            RefreshPrompt();
        }
    }

    // 페이드의 검은 순간에 구역 전환을 요청한다. 페이드가 없으면 바로 요청한다
    private void Go()
    {
        if (GameFlowManager.Instance == null)
        {
            Debug.LogWarning($"[ZoneDoor] GameFlowManager 가 씬에 없어 '{name}' 의 전환 요청({target})을 보내지 못했습니다.");
            return;
        }

        confirming = false;
        transitioning = true;
        SetPrompt(null);

        System.Action atBlack = () =>
        {
            GameFlowManager.Instance?.RequestZone(target);
            FinishTransition();
        };

        ScreenFader fader = ScreenFader.Instance;
        if (fader == null)
        {
            Sfx.Play(useClip);
            atBlack();
            return;
        }

        if (!fader.FadeOutIn(atBlack))
        {
            // 그 사이 다른 페이드가 시작됐다. 이번 E 는 없던 일로 한다
            FinishTransition();
            return;
        }

        Sfx.Play(useClip);
    }

    // 전환이 끝났거나 무시됐을 때. 구역이 바뀌었으면 이 문은 이미 꺼져 있고(OnDisable), 아니면 안내를 되살린다
    private void FinishTransition()
    {
        if (this == null) return;

        transitioning = false;
        if (isActiveAndEnabled) RefreshPrompt();
    }

    // ---------------------------------------------------------------
    // 안내
    // ---------------------------------------------------------------

    // 지금 상태에 맞는 문구를 띄우거나 숨긴다
    private void RefreshPrompt()
    {
        if (!playerInside || IsLocked || transitioning)
        {
            SetPrompt(null);
            return;
        }

        SetPrompt(confirming ? confirmText : promptText);
    }

    // text 가 null 이면 숨긴다. 자기 UI 가 있으면 그것을, 없으면 FieldPrompt 를 쓴다
    private void SetPrompt(string text)
    {
        bool visible = text != null;

        if (HasOwnPrompt)
        {
            if (visible && promptLabel != null) promptLabel.text = FormatPrompt(text);

            GameObject root = promptRoot != null ? promptRoot : promptLabel.gameObject;
            if (root.activeSelf != visible) root.SetActive(visible);
            promptShown = visible;
            return;
        }

        FieldPrompt prompt = FieldPrompt.Instance;
        if (prompt == null)
        {
            if (visible && !warnedNoPrompt)
            {
                warnedNoPrompt = true;
                Debug.LogWarning($"[ZoneDoor] {name}: 안내 UI(promptRoot·promptLabel)도 FieldPrompt 도 없어 안내 없이 동작합니다.");
            }
            promptShown = false;
            return;
        }

        if (visible)
        {
            prompt.Show(this, text);
            promptShown = true;
        }
        else if (promptShown)
        {
            // 자기가 띄운 안내만 숨긴다 (FieldPrompt 가 주인을 확인한다)
            prompt.Hide(this);
            promptShown = false;
        }
    }

    private bool HasOwnPrompt => promptRoot != null || promptLabel != null;

    private string FormatPrompt(string text)
    {
        if (string.IsNullOrEmpty(promptFormat)) return text;

        try
        {
            return string.Format(promptFormat, text);
        }
        catch (System.FormatException)
        {
            Debug.LogWarning($"[ZoneDoor] {name}: promptFormat '{promptFormat}' 이 잘못돼 문구만 띄웁니다.");
            return text;
        }
    }

    // ---------------------------------------------------------------
    // 플레이어·트리거
    // ---------------------------------------------------------------

    private Transform ResolvePlayer()
    {
        if (player != null && player.gameObject.activeInHierarchy) return player;
        GameObject tagged = GameObject.FindWithTag("Player");
        return tagged != null ? tagged.transform : player;
    }

    private PlayerController ResolvePlayerController()
    {
        if (playerController != null && playerController.gameObject.activeInHierarchy) return playerController;
        Transform found = ResolvePlayer();
        playerController = found != null ? found.GetComponentInParent<PlayerController>() : null;
        return playerController;
    }

    // 막는 콜라이더가 함께 붙을 수 있으므로 isTrigger 인 것을 고른다 (EvidencePickup 과 같은 방식)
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
        if (triggerCollider == null || !triggerCollider.enabled) return false;

        Transform found = ResolvePlayer();
        if (found == null || !found.gameObject.activeInHierarchy) return false;

        // ClosestPoint 는 점이 콜라이더 내부이면 그 점 자체를 돌려준다 (convex 콜라이더 기준)
        Vector3 point = found.position;
        Vector3 closest = triggerCollider.ClosestPoint(point);
        return (closest - point).sqrMagnitude < 0.0001f;
    }
}
