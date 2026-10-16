using UnityEngine;

/// <summary>
/// 현장 방 문간의 문 하나 (Docs/Specs/Field_Room_Door.md 3장). 방 문간마다 하나.
/// 문짝을 여닫고 문간 막이(blocker)를 켜고 끈다. 언제 열고 닫을지는 FieldRoomTimer 가 정한다 — 이 컴포넌트는 시키는 대로 움직인다.
/// 닫힌 문 앞(안쪽 exitArea)에서 E 를 두 번 누르면 ExitRequested 를 한 번 낸다 (일찍 나가기, SetEarlyExitAllowed 로 켤 때만).
/// 닫을 때 플레이어가 문간에 걸쳐 있으면 닫기를 미루고, 벗어난 다음 프레임에 닫는다 (끼임 방지).
/// 처음에는 열린 채로 시작한다 — FieldRoomTimer 가 돌지 않는 씬(팀원 연습 씬)에서도 지금처럼 문간을 지나다닐 수 있게.
/// 문짝은 닫힌 모양으로 저장해 둔다. 그 회전에서 로컬 Y 로 openAngle 만큼 돌린 것이 열림이다.
/// 시간은 unscaledTime 으로 잰다 (조력자 대사가 timeScale 을 0 으로 만든 동안에도 문이 움직이고 두 번 누르기가 끝난다).
/// </summary>
public class RoomDoor : MonoBehaviour
{
    [Header("문짝")]
    [Tooltip("문짝 (경첩 축이 피벗인 Transform). 닫힌 모양으로 저장한다. 비면 모양 없이 막이만 켜고 끈다")]
    [SerializeField] private Transform leaf;

    [Tooltip("열린 각도(로컬 Y, 도). 닫힘은 0. 음수면 반대쪽으로 열린다. ⚠ 확인 필요 — 제안값 90")]
    [SerializeField] private float openAngle = 90f;

    [Tooltip("열고 닫는 시간(초). 0 이하이면 바로. ⚠ 확인 필요 — 제안값 0.5")]
    [SerializeField] private float moveSeconds = 0.5f;

    [Header("막이·일찍 나가기 자리")]
    [Tooltip("문간을 막는 솔리드 콜라이더 (트리거 아님). 닫기 시작할 때 켜고 열 때 끈다. 끼임 방지 판정에 그 경계를 쓰므로 BoxCollider 로 둔다")]
    [SerializeField] private Collider blocker;

    [Tooltip("방 안쪽 문 앞을 덮는 트리거. 플레이어가 이 안이고 문이 닫혀 있으면 일찍 나가기 안내가 뜬다. 방 타이머 area 안에 들어가야 한다")]
    [SerializeField] private Collider exitArea;

    [Tooltip("닫을 때 문간 막이 경계를 사방으로 넓혀 보는 값(m). 플레이어 몸이 이 안에 걸쳐 있으면 닫기를 미룬다. S2 제안값 0.1")]
    [SerializeField] private float closeClearance = 0.1f;

    [Header("일찍 나가기 (두 번 누르기 — ZoneDoor 와 같은 모양)")]
    [Tooltip("닫힌 문 앞(안쪽)에서 뜨는 안내. 키 안내는 FieldPrompt 가 뒤에 붙인다. ⚠ 확인 필요 — 제안 문구")]
    [SerializeField] private string exitPromptText = "방에서 나가기";

    [Tooltip("첫 E 뒤에 띄울 문구. ⚠ 확인 필요 — 제안 문구")]
    [SerializeField] private string exitConfirmText = "한 번 더 누르면 나가기 — 이 방 조사는 끝";

    [Tooltip("두 번째 E 를 기다리는 시간(초). ZoneDoor 와 같은 값. ⚠ 확인 필요 — 제안값 3")]
    [SerializeField] private float confirmWindow = 3f;

    [Header("플레이어 (비어 있으면 Player 태그로 탐색)")]
    [SerializeField] private Transform player;

    [Header("소리 (선택, Docs/Specs/Sound_Hookup.md 4장)")]
    [Tooltip("문짝이 열리기 시작할 때 한 번. 비우면 소리 없음. instant 로 열 때(현장 진입 초기화)는 내지 않는다. ⚠ 확인 필요 — 제안: 문 소리")]
    [SerializeField] private AudioClip openClip;

    [Tooltip("문짝이 닫히기 시작할 때 한 번 (플레이어가 문간에 걸쳐 미룬 닫기는 실제로 닫히기 시작할 때). 비우면 소리 없음. instant 로 닫을 때는 내지 않는다. ⚠ 확인 필요 — 제안: 끼익 소리")]
    [SerializeField] private AudioClip closeClip;

    /// <summary>
    /// 닫힌 문 앞에서 E 를 두 번 눌렀다. 두 번째 E 에 한 번 낸다. FieldRoomTimer 가 그 방을 끝낸다
    /// </summary>
    public event System.Action ExitRequested;

    /// <summary>
    /// 열려 있거나 열리는 중이다. 닫기를 미루고 있는 동안(플레이어가 문간에 걸침)도 열린 것으로 본다
    /// </summary>
    public bool IsOpen
    {
        get
        {
            EnsureInitialized();
            return targetOpen;
        }
    }

    /// <summary>문짝이 움직이는 중. 문짝이 없으면 항상 false</summary>
    public bool IsMoving => initialized && leaf != null && !Mathf.Approximately(currentAngle, TargetAngle);

    private bool initialized;
    private Quaternion closedRotation = Quaternion.identity;
    private float currentAngle;

    // 문짝이 향하는 쪽. 닫기를 미루는 동안에는 아직 true 다
    private bool targetOpen = true;

    // Close 를 받았지만 플레이어가 문간에 걸쳐 있어 미루는 중. 벗어나면 Update 에서 닫기 시작한다
    private bool closePending;
    private bool closePendingInstant;

    private bool earlyExitAllowed;

    // 두 번 누르기: 첫 E 를 받은 뒤 기다리는 중인지와 마감 시각 (unscaled)
    private bool confirming;
    private float confirmUntil;

    // 지금 FieldPrompt 에 띄워 둔 문구. 없으면 null
    private string shownText;

    private Transform cachedPlayer;
    private CharacterController playerBody;
    private PlayerController playerController;

    private float TargetAngle => targetOpen ? openAngle : 0f;

    private void Awake()
    {
        EnsureInitialized();

        if (blocker == null)
        {
            Debug.LogWarning($"[RoomDoor] {name}: blocker 가 연결되지 않아 문이 닫혀도 길을 막지 못합니다.");
        }
        else
        {
            if (blocker.isTrigger) Debug.LogWarning($"[RoomDoor] {name}: blocker '{blocker.name}' 가 isTrigger 라 길을 막지 못합니다. 솔리드 콜라이더여야 합니다.");
            if (!(blocker is BoxCollider)) Debug.LogWarning($"[RoomDoor] {name}: blocker '{blocker.name}' 가 BoxCollider 가 아니라 열린 동안 경계를 알 수 없어 끼임 방지가 동작하지 않습니다.");
        }

        if (exitArea == null)
        {
            Debug.LogWarning($"[RoomDoor] {name}: exitArea 가 연결되지 않아 일찍 나가기 안내가 뜨지 않습니다.");
        }
        else if (!exitArea.isTrigger)
        {
            Debug.LogWarning($"[RoomDoor] {name}: exitArea '{exitArea.name}' 가 isTrigger 가 아닙니다. 문 앞을 막지 않게 트리거로 둡니다.");
        }
    }

    private void OnDisable()
    {
        confirming = false;
        SetPrompt(null);
    }

    private void Update()
    {
        UpdateLeaf();
        if (closePending) TryBeginPendingClose();

        // 문 앞에 있는지는 트리거 이벤트가 아니라 매 프레임 직접 판정한다. exitArea 가 이 오브젝트가 아닌 자식에 있어도 되고,
        // 켜질 때 이미 안에 있는 경우(OnTriggerEnter 가 오지 않는다)도 따로 처리할 필요가 없다 (FieldRoomTimer 와 같은 방식)
        bool offer = CanOfferExit();
        if (!offer)
        {
            confirming = false;
        }
        else
        {
            // 두 번 누르기의 기다림이 끝나면 원래 문구로 돌아간다
            if (confirming && Time.unscaledTime > confirmUntil) confirming = false;

            if (Input.GetKeyDown(KeyCode.E))
            {
                if (!confirming)
                {
                    confirming = true;
                    confirmUntil = Time.unscaledTime + confirmWindow;
                }
                else
                {
                    confirming = false;
                    ExitRequested?.Invoke();

                    // 받는 쪽이 문을 열고 일찍 나가기를 끈다. 바뀐 상태로 안내를 맞춘다
                    offer = CanOfferExit();
                }
            }
        }

        SetPrompt(offer ? (confirming ? exitConfirmText : exitPromptText) : null);
    }

    // ---------------------------------------------------------------
    // 여닫기 (FieldRoomTimer 가 부른다)
    // ---------------------------------------------------------------

    /// <summary>문을 연다. 막이를 바로 끄고 문짝을 연다. 미뤄 둔 닫기는 취소한다</summary>
    public void Open(bool instant = false)
    {
        EnsureInitialized();

        closePending = false;
        if (!targetOpen)
        {
            targetOpen = true;
            SetBlocker(false);
            if (!instant) Sfx.Play(openClip);
        }

        if (instant) SnapLeaf();
    }

    /// <summary>
    /// 문을 닫는다. 플레이어가 문간에 걸쳐 있으면 벗어날 때까지 미룬다.
    /// 막이는 닫기 시작할 때 켠다 — 문짝이 닫히는 동안 빠져나가지 못하게
    /// </summary>
    public void Close(bool instant = false)
    {
        EnsureInitialized();

        if (!targetOpen)
        {
            if (instant) SnapLeaf();
            return;
        }

        closePendingInstant = closePending ? closePendingInstant || instant : instant;
        closePending = true;
        TryBeginPendingClose();
    }

    /// <summary>일찍 나가기를 켜고 끈다. FieldRoomTimer 가 그 방이 진행 중이고 플레이어가 안에 있을 때만 켠다</summary>
    public void SetEarlyExitAllowed(bool allowed)
    {
        if (earlyExitAllowed == allowed) return;

        earlyExitAllowed = allowed;
        if (!allowed)
        {
            confirming = false;
            SetPrompt(null);
        }
    }

    // 플레이어가 문간에서 벗어났으면 닫기를 시작한다
    private void TryBeginPendingClose()
    {
        if (!closePending || IsPlayerInDoorway()) return;

        closePending = false;
        targetOpen = false;
        SetBlocker(true);

        if (closePendingInstant) SnapLeaf();
        else Sfx.Play(closeClip);
        closePendingInstant = false;
    }

    private void SetBlocker(bool on)
    {
        if (blocker != null && blocker.enabled != on) blocker.enabled = on;
    }

    // ---------------------------------------------------------------
    // 문짝
    // ---------------------------------------------------------------

    // 처음 한 번: 저장된 문짝 회전을 닫힘으로 기억하고 열린 채로 시작한다.
    // FieldRoomTimer 가 이 오브젝트의 Awake 보다 먼저 Open·Close 를 부를 수 있어(같은 프리팹이 켜지는 순서) 부르는 쪽마다 확인한다
    private void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        if (leaf != null) closedRotation = leaf.localRotation;

        targetOpen = true;
        closePending = false;
        SetBlocker(false);
        SnapLeaf();
    }

    private void UpdateLeaf()
    {
        if (leaf == null) return;

        float target = TargetAngle;
        if (Mathf.Approximately(currentAngle, target)) return;

        if (moveSeconds <= 0f)
        {
            currentAngle = target;
        }
        else
        {
            float speed = Mathf.Abs(openAngle) / moveSeconds;
            currentAngle = Mathf.MoveTowards(currentAngle, target, speed * Time.unscaledDeltaTime);
        }

        ApplyLeaf();
    }

    private void SnapLeaf()
    {
        currentAngle = TargetAngle;
        ApplyLeaf();
    }

    private void ApplyLeaf()
    {
        if (leaf != null) leaf.localRotation = closedRotation * Quaternion.Euler(0f, currentAngle, 0f);
    }

    // ---------------------------------------------------------------
    // 일찍 나가기 안내
    // ---------------------------------------------------------------

    // 허용됨 · 문이 다 닫힘 · 플레이어가 문 앞(안쪽) · 조작이 막히지 않음 · 페이드 중 아님 · 점 에임이 아무것도 가리키지 않음
    private bool CanOfferExit()
    {
        if (!earlyExitAllowed || targetOpen || closePending || IsMoving) return false;

        // 점 에임이 증거·가구를 가리키면 그 안내와 E 가 먼저다. 같은 프레임에 대상도 같은 포커스 값을 보므로 E 가 한쪽에만 간다
        FieldAim aim = FieldAim.Instance;
        if (aim != null && aim.HasFocus) return false;

        ScreenFader fader = ScreenFader.Instance;
        if (fader != null && fader.IsFading) return false;

        Transform target = ResolvePlayer();
        if (target == null) return false;

        // 조력자 대사(HelperDialogueTrigger)는 IsBlocked 가 아니라 플레이어 스크립트를 꺼서 멈춘다. 그동안도 막힌 것으로 본다
        PlayerController controller = ResolvePlayerController(target);
        if (controller != null && (controller.IsBlocked || !controller.isActiveAndEnabled)) return false;

        return IsPlayerInExitArea(target);
    }

    // 문구가 바뀔 때만 FieldPrompt 에 알린다. 숨길 때는 자기가 주인일 때만 숨는다 (FieldPrompt 가 주인을 확인한다)
    private void SetPrompt(string text)
    {
        if (text == shownText) return;

        FieldPrompt prompt = FieldPrompt.Instance;
        shownText = text;
        if (prompt == null) return;

        if (text != null) prompt.Show(this, text);
        else prompt.Hide(this);
    }

    // ---------------------------------------------------------------
    // 플레이어·판정
    // ---------------------------------------------------------------

    // 판정할 플레이어. CharacterController 가 붙은 오브젝트(이동의 주인)를 고른다 (FieldRoomTimer 와 같은 방식)
    private Transform ResolvePlayer()
    {
        if (cachedPlayer != null && cachedPlayer.gameObject.activeInHierarchy) return cachedPlayer;

        Transform found = player != null && player.gameObject.activeInHierarchy ? player : null;
        if (found == null)
        {
            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null) found = tagged.transform;
        }

        if (found == null)
        {
            cachedPlayer = null;
            playerBody = null;
            playerController = null;
            return null;
        }

        playerBody = found.GetComponentInParent<CharacterController>();
        cachedPlayer = playerBody != null ? playerBody.transform : found;
        playerController = null;
        return cachedPlayer;
    }

    private PlayerController ResolvePlayerController(Transform target)
    {
        if (playerController != null) return playerController;
        playerController = target.GetComponentInParent<PlayerController>();
        return playerController;
    }

    // 몸 가운데(캡슐 중심)가 exitArea 안인가. 발끝은 바닥 높이라 트리거 아랫면에 걸릴 수 있어 가운데로 본다
    private bool IsPlayerInExitArea(Transform target)
    {
        if (exitArea == null || !exitArea.enabled || !exitArea.gameObject.activeInHierarchy) return false;

        Vector3 point = playerBody != null && playerBody.enabled ? playerBody.bounds.center : target.position;

        // ClosestPoint 는 점이 콜라이더 내부이면 그 점 자체를 돌려준다 (convex 콜라이더 기준, ZoneDoor 와 같은 방식)
        Vector3 closest = exitArea.ClosestPoint(point);
        return (closest - point).sqrMagnitude < 0.0001f;
    }

    // 플레이어 몸이 문간 막이 경계(closeClearance 만큼 넓힌 것)에 걸쳐 있는가. 경계를 알 수 없으면 걸치지 않은 것으로 본다
    private bool IsPlayerInDoorway()
    {
        Bounds doorway;
        if (!TryGetBlockerBounds(out doorway)) return false;
        doorway.Expand(closeClearance * 2f);

        Transform target = ResolvePlayer();
        if (target == null) return false;

        Bounds body = playerBody != null && playerBody.enabled ? playerBody.bounds : new Bounds(target.position, Vector3.zero);
        return doorway.Intersects(body);
    }

    // 막이의 월드 경계. 꺼진 콜라이더의 bounds 는 비어 있으므로 BoxCollider 는 모양에서 직접 계산한다
    private bool TryGetBlockerBounds(out Bounds bounds)
    {
        bounds = default;
        if (blocker == null) return false;

        BoxCollider box = blocker as BoxCollider;
        if (box == null)
        {
            if (!blocker.enabled || !blocker.gameObject.activeInHierarchy) return false;
            bounds = blocker.bounds;
            return true;
        }

        Transform t = box.transform;
        Vector3 half = box.size * 0.5f;
        bounds = new Bounds(t.TransformPoint(box.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3(
                (i & 1) == 0 ? -half.x : half.x,
                (i & 2) == 0 ? -half.y : half.y,
                (i & 4) == 0 ? -half.z : half.z);
            bounds.Encapsulate(t.TransformPoint(box.center + corner));
        }

        return true;
    }
}
