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
    private float verticalVelocity = 0f;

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

    void Update()
    {
        // UI 가 켜져 있거나(UIFocus·호환 플래그) 조작 차단 상태일 때
        if (IsBlocked)
        {
            SetCursorLock(false); // 마우스 커서 해제
            return; // 이동 및 회전 완벽 차단
        }

        // 💡 평상시 인게임 상태일 때 마우스 커서 가두기
        SetCursorLock(true);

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
        Vector3 horizontalVelocity = moveDirection.normalized * moveSpeed;

        if (cc.isGrounded)
        {
            verticalVelocity = -0.5f; 
        }
        else
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }

        Vector3 finalVelocity = horizontalVelocity;
        finalVelocity.y = verticalVelocity;

        cc.Move(finalVelocity * Time.deltaTime);
    }

    void HandleHeadBobbing()
    {
        if (cc.velocity.magnitude > 0.1f)
        {
            timer += Time.deltaTime * bobbingSpeed;
            float newY = currentDefaultCameraY + Mathf.Sin(timer) * bobbingAmount;
            cameraTransform.localPosition = new Vector3(cameraTransform.localPosition.x, newY, cameraTransform.localPosition.z);
        }
        else
        {
            timer = 0f;
            Vector3 targetPosition = new Vector3(cameraTransform.localPosition.x, currentDefaultCameraY, cameraTransform.localPosition.z);
            cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, targetPosition, Time.deltaTime * 5f);
        }
    }

    public void SetVerticalRotation(float angle)
    {
        verticalRotation = angle;
        cameraTransform.localRotation = Quaternion.Euler(angle, 0f, 0f);
    }

    public void SetCameraHeight(float height)
    {
        currentDefaultCameraY = height;
        cameraTransform.localPosition = new Vector3(
            cameraTransform.localPosition.x,
            height,
            cameraTransform.localPosition.z
        );
    }

    public float GetVerticalRotation()
    {
        return verticalRotation;
    }

    /// <summary>
    /// 지금 카메라 기본 높이(머리 흔들림을 뺀 값). 착석 연출이 일어선 뒤 되돌릴 높이로 기억한다.
    /// </summary>
    public float GetCameraHeight()
    {
        return currentDefaultCameraY;
    }
}