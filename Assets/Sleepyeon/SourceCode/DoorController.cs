using System.Collections;
using UnityEngine;

public class DoorController : MonoBehaviour
{
    public Transform doorMesh; 
    public float openAngleY = 90f;         // 열리는 최대 각도 (90도)
    public float speed = 5f;               // 문 열리는 속도
    public float autoCloseDelay = 3.0f;    // 문이 자동으로 닫히기까지 걸리는 시간 (초)
    public GameObject interactText;        
    public Transform player; 
    public float openDistance = 10f;       

    [Header("심문실 연동")]
    public GameObject interrogationRoomObject;

    private bool isOpen = false;
    private Quaternion closedRotation;     
    private Quaternion targetRotation;     
    private Coroutine doorCoroutine;

    void Start()
    {
        if (doorMesh == null) 
            doorMesh = transform;

        // 시작 시점의 기본 로컬 회전 저장
        closedRotation = doorMesh.localRotation;
        targetRotation = closedRotation;

        FindPlayer();
    }

    void Update()
    {
        if (player == null)
        {
            FindPlayer();
        }

        // 문 회전을 Target 값으로 부드럽게 이동
        doorMesh.localRotation = Quaternion.Slerp(doorMesh.localRotation, targetRotation, Time.deltaTime * speed);

        // 거리 검사
        bool isCloseEnough = false;
        if (player != null)
        {
            float distance = Vector3.Distance(player.position, transform.position);
            isCloseEnough = distance <= openDistance;
        }

        // M키 입력 처리 (문이 닫혀 있을 때 M키로 열기)
        if (isCloseEnough && !isOpen)
        {
            bool isUIActive = (interactText == null || interactText.activeInHierarchy);
            if (isUIActive && Input.GetKeyDown(KeyCode.M))
            {
                OpenDoor();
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

        // 문을 열려고 시도하는 현재 플레이어 위치 계산
        if (player == null) FindPlayer();

        // 플레이어 위치를 기반으로 미는 방향 확정 (들어올 때 / 나갈 때 모두 적용)
        Vector3 doorToPlayer = player != null ? (player.position - transform.position).normalized : transform.forward;
        float dot = Vector3.Dot(transform.forward, doorToPlayer);

        // 플레이어가 서 있는 반대 방향으로 문을 미는 각도 계산
        float finalAngle = (dot >= 0) ? -Mathf.Abs(openAngleY) : Mathf.Abs(openAngleY);
        targetRotation = closedRotation * Quaternion.Euler(0, finalAngle, 0);

        isOpen = true;

        if (interactText != null) 
            interactText.SetActive(false);

        if (interrogationRoomObject != null) 
            interrogationRoomObject.SetActive(true);

        // 이전 닫힘 코루틴 정리 후 자동 닫힘 타이머 시작
        if (doorCoroutine != null) 
            StopCoroutine(doorCoroutine);

        if (autoCloseDelay > 0f)
        {
            doorCoroutine = StartCoroutine(AutoCloseRoutine());
        }
    }

    // 일정 시간 후 자동으로 문을 닫는 코루틴
    IEnumerator AutoCloseRoutine()
    {
        yield return new WaitForSeconds(autoCloseDelay);
        CloseDoor();
    }

    public void CloseDoor()
    {
        // 원래 닫힌 회전 값으로 복귀
        targetRotation = closedRotation;
        isOpen = false;
    }
}