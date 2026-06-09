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

    private CharacterController cc; // 🔥 캐릭터 컨트롤러 컴포넌트 변수
    private Transform cameraTransform;
    private float verticalRotation = 0f;
    private float defaultCameraY = 0f;
    private float timer = 0f;

    void Start()
    {
        cameraTransform = Camera.main.transform;
        defaultCameraY = cameraTransform.localPosition.y;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // 🔥 캐릭터 컨트롤러 컴포넌트 가져오기
        cc = GetComponent<CharacterController>();
    }

    void Update()
    {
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

        // 1. 플레이어의 앞뒤좌우 수평 이동 벡터 계산
        Vector3 moveDirection = (transform.forward * moveZ) + (transform.right * moveX);
        Vector3 horizontalVelocity = moveDirection.normalized * moveSpeed;

        // 2. 캐릭터 컨트롤러가 바닥(IsGrounded)에 닿아있는지 체크
        if (cc.isGrounded)
        {
            // 바닥에 안정적으로 붙어있을 때는 수직 속도를 거의 0으로 초기화 (약간의 하향 리셋)
            verticalVelocity = -0.5f; 
        }
        else
        {
            // 공중에 떠 있는 상태(의자 위에서 떨어질 때 등)라면 중력 수치를 계속 누적하여 아래로 떨어뜨림
            verticalVelocity -= gravity * Time.deltaTime;
        }

        // 3. 수평 속도와 수직(중력) 속도를 최종 합체
        Vector3 finalVelocity = horizontalVelocity;
        finalVelocity.y = verticalVelocity;

        // 4. 캐릭터 컨트롤러를 최종 이동시킴
        cc.Move(finalVelocity * Time.deltaTime);
    }
    void HandleHeadBobbing()
    {
        // 캐릭터 컨트롤러가 실제로 움직이고 있을 때 (속도가 0이 아닐 때) 흔들림 적용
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