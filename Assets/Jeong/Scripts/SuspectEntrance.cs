using System.Collections;
using UnityEngine;

public class SuspectEntrance : MonoBehaviour
{
    private Animator animator;

    [Header("상체 대화 레이어")]
    public string upperBodyLayerName = "UpperBodyTalk";

    [Header("앉은 상태 대기")]
    public string sittingIdleStateName = "Sitting Idle";

    [Header("기립·퇴장 설정")]
    public string standToSitStateName = "Stand to Sit";
    public string sitToStandStateName = "Sit to Stand";
    public string idleStateName = "Idle";
    [Tooltip("isSitting=false 이후 컨트롤러의 기립 전이가 끝나기를 기다리는 최대 시간(초)")]
    public float standUpTimeout = 3f;
    [Tooltip("컨트롤러에 기립 전이가 없을 때 Idle 상태로 강제 크로스페이드하는 시간(초)")]
    public float standUpCrossFadeDuration = 0.25f;

    [Header("이동 설정")]
    public Transform targetChairTransform; // 걸어갈 의자 앞 목적지 오브젝트
    public float moveSpeed = 2.0f;         // 걷는 속도
    public float rotationSpeed = 5.0f;     // 회전 속도
    public float stopDistance = 0.1f;      // 의자 앞 도착 판정 거리
    [Tooltip("앉기 직전 월드 Y축 각도. alignToChairRotation 이 거짓일 때만 쓴다")]
    public float YAxisFixAngle = 3f;       // 앉기 직전 Y축 각도 고정값

    [Header("착석 정렬 (Docs/Specs/Interrogation_Seating.md 3-1·3-2)")]
    [Tooltip("참이면 앉기 직전 방향을 targetChairTransform 의 Y 회전으로 맞춘다(X·Z 회전은 쓰지 않는다). 거짓이면 월드 YAxisFixAngle")]
    public bool alignToChairRotation = true;
    [Tooltip("⚠ 확인 필요(제안 180): 도착 뒤 의자 방향으로 도는 각속도(도/초)")]
    public float seatTurnSpeed = 180f;
    [Tooltip("⚠ 확인 필요(제안 0.15): 도착 뒤 기준점 XZ 로 맞추는 시간(초)")]
    public float seatSnapDuration = 0.15f;
    [Tooltip("참이면 기준점 XZ 로 맞출 때 Y 도 기준점 Y 로 맞춘다. 거짓이면 용의자 자신의 Y 를 유지한다")]
    public bool useChairHeight = false;

    // 착석 완료 알림을 Sitting Idle 진입까지 기다리는 최대 시간(초). 상체 레이어 대기와 같은 값 (3-3)
    private const float SittingIdleWaitTimeout = 3f;

    [Header("대기 중 숨김 (Docs/Specs/Suspect_Hide_While_Idle.md)")]
    [Tooltip("참이면 시작 위치에서 대기하는 동안 렌더러를 끄고, 부를 때(TriggerWalkToChair)부터 퇴장이 끝날 때까지만 보인다. 거짓이면 늘 보인다")]
    public bool hideWhileIdle = true;

    [Header("용의자 착석 완료 후 띄울 심문 채팅 UI")]
    // 🔴 [핵심 추가]: 용의자가 착석 완료 시 띄워줄 Inter_UI 스크립트를 연결합니다.
    public Inter_UI interrogationUI;

    [Header("감정 애니메이션 바인딩")]
    [Tooltip("이 용의자의 서버 suspect_id. 비어 있으면 오브젝트 이름을 쓴다. Main_Scene 에서는 이 컴포넌트가 모델 오브젝트(dancer 등)에 붙어 있으므로 반드시 입력한다")]
    [SerializeField] private string suspectId = "";
    [Tooltip("입장·퇴장 시 바인딩을 알릴 ChatManager. 비어 있으면 씬에서 1회 탐색한다")]
    [SerializeField] private ChatManager chatManager;

    [Header("소리 (선택, Docs/Specs/Sound_Hookup.md 4장)")]
    [Tooltip("앉기 애니메이션을 시작할 때 한 번. 비우면 소리 없음. ⚠ 확인 필요 — 제안: 의자 끄는 소리")]
    [SerializeField] private AudioClip sitClip;

    [Tooltip("앉아 있다가 일어나기 시작할 때 한 번 (걸어오던 중 퇴장하면 내지 않는다). 비우면 소리 없음. ⚠ 확인 필요 — 제안: 의자 끄는 소리")]
    [SerializeField] private AudioClip standClip;

    /// <summary>
    /// 이 용의자의 서버 suspect_id. 인스펙터 값이 비어 있으면 gameObject.name 을 쓴다.
    /// Main_Scene 에서는 이 컴포넌트가 모델 오브젝트(dancer 등)에 붙어 있어 오브젝트 이름이 suspect_id 와 다르므로
    /// 반드시 인스펙터에 suspect_id 를 입력한다.
    /// </summary>
    public string SuspectId => string.IsNullOrEmpty(suspectId) ? gameObject.name : suspectId;

    private bool isArrived = false;
    private bool isMoving = false; // 중복 실행 방지용 플래그
    private int upperBodyLayerIndex = -1;

    // 시작 위치·회전 (퇴장 시 되돌아갈 곳)
    private Vector3 startPosition;
    private Quaternion startRotation;
    private bool hasStartPose = false;

    // 코루틴 핸들 (문자열 StopCoroutine 은 사용하지 않는다)
    private Coroutine walkRoutine;
    private Coroutine leaveRoutine;
    private Coroutine upperBodyRoutine;
    private Coroutine arriveNotifyRoutine;

    // 숨김 대상 렌더러(자기와 자식)와 시작 때의 enabled 상태. 원래 꺼져 있던 렌더러는 보이게 할 때도 켜지 않는다
    private Renderer[] cachedRenderers;
    private bool[] rendererOriginallyEnabled;

    /// <summary>
    /// 의자에 도착해 착석한 상태. 퇴장 루틴이 끝나면 false 로 돌아간다
    /// </summary>
    public bool IsSeated => isArrived;

    /// <summary>
    /// 의자로 이동 중이거나 퇴장 중이면 true
    /// </summary>
    public bool IsMoving => isMoving;

    // 심문실 문 알림 (Docs/Specs/Interrogation_Door.md 3-1). 흐름에는 관여하지 않는다
    /// <summary>TriggerWalkToChair 가 실제로 걷기를 시작할 때(거절 경로에서는 보내지 않는다)</summary>
    public static event System.Action<SuspectEntrance> WalkStarted;
    /// <summary>LeaveChairRoutine 이 기립 대기를 끝내고 시작 위치로 걷기 시작할 때</summary>
    public static event System.Action<SuspectEntrance> LeaveWalkStarted;
    /// <summary>퇴장 상태 초기화 직후</summary>
    public static event System.Action<SuspectEntrance> LeaveFinished;

    void Start()
    {
        animator = GetComponent<Animator>();
        CacheStartPose();
        ResolveUpperBodyLayerIndex();
        SetUpperBodyLayerWeight(0f);

        // 앉아 있지도 이동 중이지도 않으면 시작 위치에서 대기 중이므로 숨긴다
        if (!isArrived && !isMoving)
        {
            SetIdleHidden(true);
        }
    }

    private void CacheRenderers()
    {
        if (cachedRenderers != null) return;

        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        rendererOriginallyEnabled = new bool[cachedRenderers.Length];
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            rendererOriginallyEnabled[i] = cachedRenderers[i] != null && cachedRenderers[i].enabled;
        }
    }

    /// <summary>
    /// 대기 중 숨김을 켜고 끈다. GameObject 는 끄지 않고 자기와 자식의 Renderer.enabled 만 바꾼다
    /// (애니메이터·코루틴·FindObjectsOfType 참조를 살려 둔다). hideWhileIdle 이 거짓이면 아무것도 하지 않는다.
    /// </summary>
    private void SetIdleHidden(bool hidden)
    {
        if (!hideWhileIdle) return;

        CacheRenderers();
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            Renderer renderer = cachedRenderers[i];
            if (renderer == null || !rendererOriginallyEnabled[i]) continue;
            renderer.enabled = !hidden;
        }
    }

    private void CacheStartPose()
    {
        if (hasStartPose) return;

        startPosition = transform.position;
        startRotation = transform.rotation;
        hasStartPose = true;
    }

    [ContextMenu("의자로 이동 시키기")]
    public void TriggerWalkToChair()
    {
        if (isMoving || isArrived)
        {
            Debug.LogWarning("용의자가 이미 이동 중이거나 의자에 도착한 상태입니다.");
            return;
        }

        if (targetChairTransform == null)
        {
            Debug.LogError("의자 목적지(Target Chair Transform)가 지정되지 않았습니다!");
            return;
        }

        CacheStartPose();
        SetUpperBodyLayerWeight(0f);
        // 실제로 걷기를 시작하는 순간부터 보인다 (거절 경로에서는 위에서 이미 돌아갔다)
        SetIdleHidden(false);
        walkRoutine = StartCoroutine(WalkToChairRoutine());
        WalkStarted?.Invoke(this);

        // 이동을 시작하는 시점에 바로 바인딩한다. 걸어오는 동안 응답이 올 수 있으므로 도착을 기다리지 않는다.
        ChatManager manager = ResolveChatManager();
        if (manager != null)
        {
            manager.BindSuspect(this);
        }
    }

    // 인스펙터 연결이 비어 있으면 씬에서 1회 탐색해 보완한다 (기존 관례).
    private ChatManager ResolveChatManager()
    {
        if (chatManager == null)
        {
            chatManager = FindObjectOfType<ChatManager>();
            if (chatManager == null)
            {
                Debug.LogWarning($"[SuspectEntrance] {gameObject.name}: ChatManager 를 찾지 못해 감정 애니메이션 바인딩을 건너뜁니다.");
            }
        }
        return chatManager;
    }

    /// <summary>
    /// 기립 -> 시작 위치·회전으로 걸어감 -> 상태 초기화.
    /// 의자로 이동 중이었다면 이동을 취소하고 현재 위치에서 되돌아간다.
    /// </summary>
    [ContextMenu("의자에서 퇴장 시키기")]
    public void TriggerLeaveChair()
    {
        if (leaveRoutine != null)
        {
            Debug.LogWarning("용의자가 이미 퇴장 중입니다.");
            return;
        }

        bool wasSeated = isArrived;
        bool wasWalking = walkRoutine != null;

        if (!wasSeated && !wasWalking)
        {
            Debug.Log("[SuspectEntrance] 앉아 있지도, 이동 중이지도 않아 퇴장을 건너뜁니다.");
            return;
        }

        if (wasWalking)
        {
            StopCoroutine(walkRoutine);
            walkRoutine = null;
        }

        if (upperBodyRoutine != null)
        {
            StopCoroutine(upperBodyRoutine);
            upperBodyRoutine = null;
        }

        // 앉기 애니메이션이 끝나기 전에 퇴장하면 착석 완료를 알리지 않는다 (3-3)
        if (arriveNotifyRoutine != null)
        {
            StopCoroutine(arriveNotifyRoutine);
            arriveNotifyRoutine = null;
        }

        leaveRoutine = StartCoroutine(LeaveChairRoutine(wasSeated));
    }

    private IEnumerator WalkToChairRoutine()
    {
        if (targetChairTransform == null)
        {
            Debug.LogError("의자 목적지(Target Chair Transform)가 지정되지 않았습니다!");
            walkRoutine = null;
            yield break;
        }

        isMoving = true;
        if (animator != null) animator.SetBool("isWalking", true);

        // [목적지 이동 루프]
        while (!isArrived)
        {
            Vector3 targetPos = new Vector3(targetChairTransform.position.x, transform.position.y, targetChairTransform.position.z);
            float distance = Vector3.Distance(transform.position, targetPos);

            if (distance <= stopDistance)
            {
                isArrived = true;
                break;
            }

            Vector3 direction = (targetPos - transform.position).normalized;
            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }

            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);

            yield return null;
        }

        if (animator != null) animator.SetBool("isWalking", false);

        // [기준점 XZ 로 짧게 맞추기] 순간이동으로 튀지 않게 보간한다 (3-1 2, 3-2)
        Vector3 snapStart = transform.position;
        Vector3 chairPos = targetChairTransform.position;
        Vector3 snapEnd = new Vector3(chairPos.x, useChairHeight ? chairPos.y : snapStart.y, chairPos.z);

        float snapElapsed = 0f;
        while (snapElapsed < seatSnapDuration)
        {
            snapElapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(snapStart, snapEnd, snapElapsed / seatSnapDuration);
            yield return null;
        }
        transform.position = snapEnd;

        // [의자 방향으로 끝까지 회전] 일정 각속도, 0.5° 이하면 정확히 맞춘다 (3-1 3·4)
        float targetYaw = alignToChairRotation ? targetChairTransform.eulerAngles.y : YAxisFixAngle;
        Quaternion seatRotation = Quaternion.Euler(transform.eulerAngles.x, targetYaw, transform.eulerAngles.z);

        if (seatTurnSpeed > 0f)
        {
            float maxTurnTime = 180f / seatTurnSpeed + 0.5f;
            float turnElapsed = 0f;
            while (Quaternion.Angle(transform.rotation, seatRotation) > 0.5f && turnElapsed < maxTurnTime)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, seatRotation, seatTurnSpeed * Time.deltaTime);
                turnElapsed += Time.deltaTime;
                yield return null;
            }
        }
        transform.rotation = seatRotation;

        // [앉기 애니메이션 발동]
        if (animator != null) animator.SetBool("isSitting", true);
        Sfx.Play(sitClip);
        upperBodyRoutine = StartCoroutine(EnableUpperBodyLayerAfterSittingIdle());
        isMoving = false;
        walkRoutine = null;

        // 착석 완료 알림은 앉기 애니메이션이 Sitting Idle 에 들어간 뒤 보낸다 (3-3)
        arriveNotifyRoutine = StartCoroutine(NotifyArrivedAfterSittingIdle());
    }

    /// <summary>
    /// 앉기 애니메이션이 Sitting Idle 에 들어가면(최대 SittingIdleWaitTimeout 초) Inter_Manager 에 착석 완료를 알린다.
    /// 애니메이터가 없으면 바로 알린다. 대기 중 퇴장하면 TriggerLeaveChair 가 이 코루틴을 멈춘다.
    /// </summary>
    private IEnumerator NotifyArrivedAfterSittingIdle()
    {
        if (animator != null)
        {
            float waitTime = 0f;
            while (!IsInSittingIdle())
            {
                waitTime += Time.deltaTime;
                if (waitTime >= SittingIdleWaitTimeout)
                {
                    Debug.LogWarning($"[SuspectEntrance] {gameObject.name}: Sitting Idle 상태를 찾지 못해 {SittingIdleWaitTimeout}초 뒤 착석 완료를 알립니다.");
                    break;
                }
                yield return null;
            }
        }

        arriveNotifyRoutine = null;

        Debug.Log("용의자 착석 완료 -> 심문 UI 세팅 프로세스 시작");

        Inter_Manager interManager = FindObjectOfType<Inter_Manager>();
        if (interManager != null)
        {
            interManager.SetSuspectArrived(true);
        }
    }

    // 전이 중이 아니고 Base Layer 가 Sitting Idle 이면 true (EnableUpperBodyLayerAfterSittingIdle 과 같은 조건)
    private bool IsInSittingIdle()
    {
        if (animator == null) return false;

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        return !animator.IsInTransition(0)
            && (stateInfo.IsName(sittingIdleStateName)
                || stateInfo.IsName($"Base Layer.{sittingIdleStateName}"));
    }

    private IEnumerator LeaveChairRoutine(bool wasSeated)
    {
        isMoving = true;
        SetUpperBodyLayerWeight(0f);

        // 앉아 있었을 때만 일어나는 소리 (애니메이터가 없어도 의자에서 떠나는 것은 같다)
        if (wasSeated) Sfx.Play(standClip);

        if (animator != null)
        {
            animator.SetBool("IsTalking", false);
            animator.SetBool("isWalking", false);

            if (wasSeated)
            {
                // [기립] 컨트롤러에 기립 전이가 있으면 기다리고, 없으면 Idle 로 강제 전이
                animator.SetBool("isSitting", false);
                yield return StartCoroutine(WaitForStandUp());
            }
        }

        isArrived = false;

        // [시작 위치로 이동 루프]
        if (animator != null) animator.SetBool("isWalking", true);
        LeaveWalkStarted?.Invoke(this);

        while (true)
        {
            Vector3 targetPos = new Vector3(startPosition.x, transform.position.y, startPosition.z);
            float distance = Vector3.Distance(transform.position, targetPos);

            if (distance <= stopDistance)
            {
                break;
            }

            Vector3 direction = (targetPos - transform.position).normalized;
            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }

            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);

            yield return null;
        }

        if (animator != null) animator.SetBool("isWalking", false);

        // [시작 회전으로 정렬 루프]
        float rotateTime = 0f;
        while (rotateTime < 1.0f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, startRotation, rotationSpeed * Time.deltaTime);
            rotateTime += Time.deltaTime;
            yield return null;
        }

        // 재진입을 위해 시작 포즈로 정확히 스냅
        transform.position = startPosition;
        transform.rotation = startRotation;

        // [상태 초기화]
        SetUpperBodyLayerWeight(0f);
        isMoving = false;
        isArrived = false;
        leaveRoutine = null;

        // 시작 위치로 돌아왔으니 다시 숨긴다
        SetIdleHidden(true);
        LeaveFinished?.Invoke(this);

        // 내가 바인딩돼 있을 때만 해제한다. 다른 용의자가 이미 바인딩돼 있으면 건드리지 않는다.
        ChatManager manager = ResolveChatManager();
        if (manager != null && manager.BoundSuspect == this)
        {
            manager.BindSuspect(null);
        }

        Debug.Log("[SuspectEntrance] 용의자 퇴장 완료, 상태 초기화");
    }

    /// <summary>
    /// isSitting=false 이후 Base Layer 가 앉은 상태(Sitting Idle / Stand to Sit / Sit to Stand)를 벗어날 때까지 대기.
    /// 두 프레임이 지나도 전이가 시작되지 않으면 컨트롤러에 기립 전이가 없는 것으로 보고 Idle 로 크로스페이드한다.
    /// </summary>
    private IEnumerator WaitForStandUp()
    {
        if (animator == null)
        {
            yield break;
        }

        yield return null;
        yield return null;

        if (!animator.IsInTransition(0) && IsInSittingState())
        {
            Debug.Log("[SuspectEntrance] 컨트롤러에 기립 전이가 없어 Idle 상태로 강제 전이합니다.");
            animator.CrossFadeInFixedTime(idleStateName, standUpCrossFadeDuration, 0);
            yield return new WaitForSeconds(standUpCrossFadeDuration);
            yield break;
        }

        float waited = 0f;
        while (waited < standUpTimeout && (animator.IsInTransition(0) || IsInSittingState()))
        {
            waited += Time.deltaTime;
            yield return null;
        }

        if (waited >= standUpTimeout)
        {
            Debug.LogWarning("[SuspectEntrance] 기립 전이 대기 시간을 초과했습니다. 그대로 퇴장을 진행합니다.");
        }
    }

    private bool IsInSittingState()
    {
        if (animator == null) return false;

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        // Sit to Stand(기립 역재생) 도 앉은 상태로 봐야 기립이 끝나기 전에 걷기가 시작되지 않는다.
        return stateInfo.IsName(sittingIdleStateName)
            || stateInfo.IsName($"Base Layer.{sittingIdleStateName}")
            || stateInfo.IsName(standToSitStateName)
            || stateInfo.IsName($"Base Layer.{standToSitStateName}")
            || stateInfo.IsName(sitToStandStateName)
            || stateInfo.IsName($"Base Layer.{sitToStandStateName}");
    }

    private void ResolveUpperBodyLayerIndex()
    {
        if (animator == null)
        {
            return;
        }

        for (int i = 0; i < animator.layerCount; i++)
        {
            if (animator.GetLayerName(i) == upperBodyLayerName)
            {
                upperBodyLayerIndex = i;
                return;
            }
        }

        upperBodyLayerIndex = -1;
    }

    public void SetUpperBodyLayerWeight(float weight)
    {
        if (animator == null)
        {
            return;
        }

        if (upperBodyLayerIndex < 0)
        {
            ResolveUpperBodyLayerIndex();
        }

        if (upperBodyLayerIndex >= 0)
        {
            animator.SetLayerWeight(upperBodyLayerIndex, Mathf.Clamp01(weight));
        }
    }

    private IEnumerator EnableUpperBodyLayerAfterSittingIdle()
    {
        if (animator == null)
        {
            yield break;
        }

        float waitTime = 0f;
        while (true)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            bool isSittingIdle = !animator.IsInTransition(0)
                && (stateInfo.IsName(sittingIdleStateName)
                    || stateInfo.IsName($"Base Layer.{sittingIdleStateName}"));

            if (isSittingIdle)
            {
                break;
            }

            waitTime += Time.deltaTime;
            if (waitTime >= 3f)
            {
                Debug.LogWarning($"[SuspectEntrance] Sitting Idle 상태를 찾지 못했습니다. 현재 state hash: {stateInfo.fullPathHash}. 상체 레이어를 강제로 활성화합니다.");
                break;
            }

            yield return null;
        }

        yield return new WaitForSeconds(1f);
        SetUpperBodyLayerWeight(1f);
        upperBodyRoutine = null;
    }
}
