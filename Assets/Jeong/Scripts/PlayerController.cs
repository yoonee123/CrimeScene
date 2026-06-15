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
    public float gravity = 9.81f;       // 중력의 세기
    private float verticalVelocity = 0f; // 현재 수직(y축) 속도

    // 🔴 [핵심 추가]: UI(용의자 선택창 등)가 켜졌을 때 조작을 차단하기 위한 플래그
    [HideInInspector] // 인스펙터창이 복잡해지지 않게 숨겨두지만 다른 스크립트에서 접근 가능하게 설정
    public bool isUIActive = false; 

    private CharacterController cc; 
    private Transform cameraTransform;
    private float verticalRotation = 0f;
    private float defaultCameraY = 0f;
    private float timer = 0f;

    void Start()
    {
        cameraTransform = Camera.main.transform;
        defaultCameraY = cameraTransform.localPosition.y;

        // 게임 시작 시 초기 마우스 세팅
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        cc = GetComponent<CharacterController>();
    }

    void Update()
    {
        // UI가 켜져 있으면 마우스를 풀고, 아래의 모든 움직임/시선 조작을 올스톱 시킵니다.
        if (isUIActive)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return; // 💥 W, A, S, D 및 마우스 회전 완벽 봉쇄!
        }

        // UI가 꺼지면 비로소 실행되는 인게임 조작
        HandleRotation();
        HandleMovement();
        HandleHeadBobbing();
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
        float moveX = Input.GetAxisRaw("Horizontal"); // A, D
        float moveZ = Input.GetAxisRaw("Vertical");   // W, S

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
            float newY = defaultCameraY + Mathf.Sin(timer) * bobbingAmount;
            cameraTransform.localPosition = new Vector3(cameraTransform.localPosition.x, newY, cameraTransform.localPosition.z);
        }
        else
        {
            timer = 0f;
            Vector3 targetPosition = new Vector3(cameraTransform.localPosition.x, defaultCameraY, cameraTransform.localPosition.z);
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
}