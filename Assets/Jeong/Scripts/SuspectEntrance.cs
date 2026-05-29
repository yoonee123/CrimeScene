using System.Collections;
using UnityEngine;

public class SuspectEntrance : MonoBehaviour
{
    private Animator animator;

    [Header("이동 설정")]
    public Transform targetChairTransform; // 걸어갈 의자 앞 목적지 오브젝트
    public float moveSpeed = 2.0f;         // 걷는 속도
    public float rotationSpeed = 5.0f;     // 회전 속도
    public float stopDistance = 0.1f;      // 의자 앞 도착 판정 거리
    public float YAxisFixAngle = 3f;              // 앉기 직전 Y축 각도 고정값

    private bool isArrived = false;
    private bool isMoving = false; // 중복 실행 방지용 플래그

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    [ContextMenu("의자로 이동 시키기")] // 💡 인스펙터 컴포넌트 우클릭으로 테스트 가능!
    public void TriggerWalkToChair()
    {
        // 이미 이동 중이거나 목적지에 도착했다면 중복 실행 방지
        if (isMoving || isArrived) 
        {
            Debug.LogWarning("용의자가 이미 이동 중이거나 의자에 도착한 상태입니다.");
            return;
        }

        StartCoroutine(WalkToChairRoutine());
    }

    private IEnumerator WalkToChairRoutine()
    {
        if (targetChairTransform == null)
        {
            Debug.LogError("의자 목적지(Target Chair Transform)가 지정되지 않았습니다!");
            yield break;
        }

        isMoving = true;
        animator.SetBool("isWalking", true);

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

        animator.SetBool("isWalking", false);

        // [플레이어 정면 바라보도록 회전 루프] -> 팀장님이 만족하신 원본 1초 딜레이 템포 유지!
        float rotateTime = 0f;
        while (rotateTime < 1.0f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, targetChairTransform.rotation, rotationSpeed * Time.deltaTime);
            rotateTime += Time.deltaTime;
            yield return null;
        }

        // 🎯 [핵심 수정] 1초간 정면을 노려본 뒤, 앉기 직전에 Y축 각도를 칼같이 YAxisFixAngle로 고정하여 삐딱함을 방지합니다.
        transform.eulerAngles = new Vector3(transform.eulerAngles.x, YAxisFixAngle, transform.eulerAngles.z);

        // [앉기 애니메이션 발동]
        animator.SetBool("isSitting", true);
        isMoving = false; // 이동 프로세스 종료
        
        Debug.Log("용의자가 정면을 지시한 뒤 정확히 Y:" + YAxisFixAngle + "도 방향으로 착석했습니다.");
    }
}