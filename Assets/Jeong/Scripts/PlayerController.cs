using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("이동 및 회전 속도")]
    public float moveSpeed = 3.0f;
    public float mouseSensitivity = 2.0f;

    [Header("카메라 흔들림 (Head Bobbing) 설정")]
    public float bobbingSpeed = 12.0f;
    public float bobbingAmount = 0.05f;

    [Header("중력 설정")]
    public float gravity = 9.81f;
    [Tooltip("떨어질 때 아래쪽 속도의 상한(m/s). ⚠ 확인 필요 — 제안값 20")]
    public float maxFallSpeed = 20f;
    [Tooltip("마지막 접지 위치보다 이만큼 아래로 내려가면 그 위치로 되돌린다(m). ⚠ 확인 필요 — 제안값 10")]
    public float fallResetDepth = 10f;
    private float verticalVelocity = 0f;

    // 낙하 안전망: 서 있던 마지막 위치. OnEnable 에서 지우고 다음 접지 프레임에서 새로 기억한다.
    private Vector3 lastGroundedPosition;
    private bool hasGroundedPosition = false;

    [Header("앉기")]
    [Tooltip("꺼져 있으면 앉기 입력을 무시한다(기본 꺼짐 — 기존 플레이어 동작 그대로). 현장 플레이어에만 켠다")]
    public bool allowCrouch = false;
    [Tooltip("누르면 앉기·일어서기 토글. ⚠ 확인 필요 — 제안값 C")]
    public KeyCode crouchToggleKey = KeyCode.C;
    [Tooltip("누르는 동안 앉는다. ⚠ 확인 필요 — 제안값 LeftControl")]
    public KeyCode crouchHoldKey = KeyCode.LeftControl;
    [Tooltip("앉으면 카메라가 이만큼 내려간다(m, 카메라 로컬 y 기준). ⚠ 확인 필요 — 제안값 0.7")]
    public float crouchCameraDrop = 0.7f;
    [Tooltip("앉은 동안 이동 속도 배율. ⚠ 확인 필요 — 제안값 0.5")]
    public float crouchSpeedMultiplier = 0.5f;
    [Tooltip("앉고 일어서는 부드러움(클수록 빠름). ⚠ 확인 필요 — 제안값 10")]
    public float crouchTransitionSpeed = 10f;

    // 앉기: 시선만 낮춘다(CharacterController 높이·중심은 그대로). 앉은 정도 0(섬)~1(앉음)
    private bool crouchToggled = false;
    private float crouchAmount = 0f;

    // 🔴 UI 활성화 또는 착석 연출 등 조작 차단 플래그 (기본값 false)
    // 다른 폴더(CanvasMouseController 등)가 직접 대입하므로 호환용으로 남긴다.
    // 새 코드는 이 필드 대신 UIFocus.Acquire/Release 를 쓴다.
    [HideInInspector]
    public bool isUIActive = false; 

    /// <summary>
    /// 지금 플레이어 조작을 막아야 하는지. 호환 플래그(isUIActive) 또는 UIFocus 가 하나라도 열려 있으면 true.
    /// 커서 잠금·표시는 이 값을 보고 Update 가 매 프레임 맞춘다.
    /// </summary>
    public bool IsBlocked => isUIActive || UIFocus.IsAnyOpen;

    private CharacterController cc; 
    private Transform cameraTransform;
    private float verticalRotation = 0f;
    private float currentDefaultCameraY = 0f; 
    private float timer = 0f;

    void Start()
    {
        cameraTransform = Camera.main.transform;
        currentDefaultCameraY = cameraTransform.localPosition.y;
        cc = GetComponent<CharacterController>();

        // 💡 시작 시 확실하게 커서를 가두고 조작 차단 플래그 초기화
        isUIActive = false;
        SetCursorLock(true);
    }

    void OnEnable()
    {
        // 구역 전환으로 다시 켜지면 이전 구역의 접지 위치를 버린다
        hasGroundedPosition = false;

        // 구역 재진입은 선 상태로 시작한다
        if (crouchToggled || crouchAmount != 0f) StandUpImmediately();
    }

    void Update()
    {
        // 낙하 안전망: 조작이 막혀 있어도 돈다. CC 가 꺼져 있으면(착석 연출 등) 하지 않는다.
        if (cc != null && cc.enabled && hasGroundedPosition
            && transform.position.y < lastGroundedPosition.y - fallResetDepth)
        {
            Vector3 fallenPosition = transform.position;
            cc.enabled = false;
            transform.position = lastGroundedPosition;
            cc.enabled = true;
            verticalVelocity = -0.5f;
            Debug.LogWarning($"[PlayerController] 낙하 감지 — 마지막 접지 위치로 되돌림: {fallenPosition} → {lastGroundedPosition}");
        }

        // UI 가 켜져 있거나(UIFocus·호환 플래그) 조작 차단 상태일 때
        if (IsBlocked)
        {
            SetCursorLock(false); // 마우스 커서 해제
            verticalVelocity = -0.5f; // 막힘이 풀린 첫 프레임에 쌓인 속도로 튀어 내려가지 않게
            return; // 이동 및 회전 완벽 차단
        }

        // 💡 평상시 인게임 상태일 때 마우스 커서 가두기
        SetCursorLock(true);

        HandleCrouch();
        HandleRotation();
        HandleMovement();
        HandleHeadBobbing();
    }

    // 마우스 커서 상태 제어 헬퍼 함수
    public void SetCursorLock(bool isLocked)
    {
        if (isLocked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void HandleRotation()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -85f, 85f);
        cameraTransform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
    }

    void HandleMovement()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");

        Vector3 moveDirection = (transform.forward * moveZ) + (transform.right * moveX);
        Vector3 horizontalVelocity = moveDirection.normalized * CurrentMoveSpeed();

        if (cc.isGrounded)
        {
            verticalVelocity = -0.5f; 
            // 서 있는 프레임: 마지막 접지 위치로 기억 (CC 가 꺼져 있으면 기억하지 않는다)
            if (cc.enabled)
            {
                lastGroundedPosition = transform.position;
                hasGroundedPosition = true;
            }
        }
        else
        {
            verticalVelocity -= gravity * Time.deltaTime;
            if (verticalVelocity < -maxFallSpeed) verticalVelocity = -maxFallSpeed;
        }

        Vector3 finalVelocity = horizontalVelocity;
        finalVelocity.y = verticalVelocity;

        cc.Move(finalVelocity * Time.deltaTime);
    }

    void HandleHeadBobbing()
    {
        // 앉아 있으면 낮아진 기준 높이를 중심으로 흔든다
        float baseY = CameraBaseY();
        if (cc.velocity.magnitude > 0.1f)
        {
            timer += Time.deltaTime * bobbingSpeed;
            float newY = baseY + Mathf.Sin(timer) * bobbingAmount;
            cameraTransform.localPosition = new Vector3(cameraTransform.localPosition.x, newY, cameraTransform.localPosition.z);
        }
        else
        {
            timer = 0f;
            Vector3 targetPosition = new Vector3(cameraTransform.localPosition.x, baseY, cameraTransform.localPosition.z);
            cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, targetPosition, Time.deltaTime * 5f);
        }
    }

    // 앉기 입력과 앉은 정도. 조작이 막힌 동안은 Update 가 여기까지 오지 않으므로 입력도 받지 않고 상태도 그대로다
    void HandleCrouch()
    {
        if (!allowCrouch)
        {
            // 실행 중에 꺼졌으면 바로 선다 — 꺼진 플레이어의 앉은 정도는 늘 0
            if (crouchToggled || crouchAmount != 0f) StandUpImmediately();
            return;
        }

        if (Input.GetKeyDown(crouchToggleKey)) crouchToggled = !crouchToggled;
        float target = crouchToggled || Input.GetKey(crouchHoldKey) ? 1f : 0f;

        float previousOffset = CrouchCameraOffset();
        crouchAmount = Mathf.Lerp(crouchAmount, target, Time.deltaTime * crouchTransitionSpeed);
        if (Mathf.Abs(crouchAmount - target) < 0.001f) crouchAmount = target;

        // 카메라도 같은 만큼 옮긴다. 멈춰 선 채 앉을 때 머리 흔들림 복귀(Lerp 5)에 묶여 전환이 늦어지지 않게
        float delta = CrouchCameraOffset() - previousOffset;
        if (delta != 0f) MoveCameraY(-delta);
    }

    // 앉은 정도를 0 으로 즉시 되돌리고 카메라도 그만큼 바로 올린다
    void StandUpImmediately()
    {
        float offset = CrouchCameraOffset();
        crouchToggled = false;
        crouchAmount = 0f;
        if (offset != 0f && cameraTransform != null) MoveCameraY(offset);
    }

    // 앉아서 내려간 카메라 높이(m). 서 있으면 정확히 0
    float CrouchCameraOffset()
    {
        return crouchAmount > 0f ? crouchAmount * crouchCameraDrop : 0f;
    }

    // 머리 흔들림의 중심 높이 = 서 있을 때의 기준 높이 − 앉아서 내려간 만큼
    float CameraBaseY()
    {
        return currentDefaultCameraY - CrouchCameraOffset();
    }

    float CurrentMoveSpeed()
    {
        return crouchAmount > 0f ? moveSpeed * Mathf.Lerp(1f, crouchSpeedMultiplier, crouchAmount) : moveSpeed;
    }

    void MoveCameraY(float dy)
    {
        Vector3 p = cameraTransform.localPosition;
        cameraTransform.localPosition = new Vector3(p.x, p.y + dy, p.z);
    }

    public void SetVerticalRotation(float angle)
    {
        verticalRotation = angle;
        cameraTransform.localRotation = Quaternion.Euler(angle, 0f, 0f);
    }

    /// <summary>
    /// 서 있을 때의 카메라 기준 높이를 바꾸고 카메라를 그 자리로 옮긴다. 앉아 있으면 그만큼 낮은 자리로 옮긴다(서 있으면 height 그대로).
    /// </summary>
    public void SetCameraHeight(float height)
    {
        currentDefaultCameraY = height;
        cameraTransform.localPosition = new Vector3(
            cameraTransform.localPosition.x,
            CameraBaseY(),
            cameraTransform.localPosition.z
        );
    }

    public float GetVerticalRotation()
    {
        return verticalRotation;
    }

    /// <summary>
    /// 지금 카메라 기본 높이(머리 흔들림을 뺀 값, 앉아 있어도 서 있을 때의 값). 착석 연출이 일어선 뒤 되돌릴 높이로 기억한다.
    /// </summary>
    public float GetCameraHeight()
    {
        return currentDefaultCameraY;
    }
}