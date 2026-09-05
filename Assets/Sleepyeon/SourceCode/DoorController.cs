using UnityEngine;

public class DoorController : MonoBehaviour
{
    public Transform doorMesh; 
    public float openAngleY = 90f;         // 미는 기본 각도
    public float speed = 5f;               
    public GameObject interactText;        
    public Transform player; 
    public float openDistance = 10f;       

    [Header("심문실 연동")]
    public GameObject interrogationRoomObject;

    private bool isOpen = false;
    private Quaternion closedRotation;     
    private Quaternion openRotation;       

    void Start()
    {
        if (doorMesh == null) 
            doorMesh = transform;

        // 시작 시점의 로컬 회전 저장
        closedRotation = doorMesh.localRotation;

        FindPlayer();
    }

    void Update()
    {
        if (player == null)
        {
            FindPlayer();
        }

        // 1. 문 회전
        if (isOpen)
        {
            doorMesh.localRotation = Quaternion.Slerp(doorMesh.localRotation, openRotation, Time.deltaTime * speed);
        }
        else
        {
            doorMesh.localRotation = Quaternion.Slerp(doorMesh.localRotation, closedRotation, Time.deltaTime * speed);
        }

        // 2. 거리 검사
        bool isCloseEnough = true;
        if (player != null)
        {
            float distance = Vector3.Distance(player.position, transform.position);
            isCloseEnough = distance <= openDistance;
        }

        // 3. M키 입력 처리
        if (isCloseEnough)
        {
            bool isUIActive = (interactText != null && interactText.activeInHierarchy);
            if (!isOpen && isUIActive)
            {
                if (Input.GetKeyDown(KeyCode.M))
                {
                    OpenDoor();
                }
            }
            else if (isOpen)
            {
                if (Input.GetKeyDown(KeyCode.M))
                {
                    CloseDoor();
                }
            }
        }
    }

    private void FindPlayer()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
        else if (Camera.main != null)
        {
            player = Camera.main.transform;
        }
    }

    public void OpenDoor()
    {
        if (isOpen) return;

        // 플레이어 위치 판별: 문 정면 기준 플레이어가 어디 있는지 계산하여 무조건 반대쪽(미는 방향)으로 회전 각도 결정
        Vector3 doorToPlayer = player != null ? (player.position - transform.position).normalized : transform.forward;
        float dot = Vector3.Dot(transform.forward, doorToPlayer);

        // 플레이어가 앞에 있으면 음수(-), 뒤에 있으면 양수(+) 각도로 밀기
        float finalAngle = (dot >= 0) ? -Mathf.Abs(openAngleY) : Mathf.Abs(openAngleY);

        openRotation = closedRotation * Quaternion.Euler(0, finalAngle, 0);

        isOpen = true;

        if (interactText != null) 
            interactText.SetActive(false);

        if (interrogationRoomObject != null) 
            interrogationRoomObject.SetActive(true);
    }

    public void CloseDoor()
    {
        if (!isOpen) return;

        isOpen = false;
    }
} 