using System.Collections;
using UnityEngine;

public class SuspectEntrance : MonoBehaviour
{
    private Animator animator;

    [Header("상체 대화 레이어")]
    public string upperBodyLayerName = "UpperBodyTalk";

    [Header("앉은 상태 대기")]
    public string sittingIdleStateName = "Sitting Idle";

    [Header("이동 설정")]
    public Transform targetChairTransform; // 걸어갈 의자 앞 목적지 오브젝트
    public float moveSpeed = 2.0f;         // 걷는 속도
    public float rotationSpeed = 5.0f;     // 회전 속도
    public float stopDistance = 0.1f;      // 의자 앞 도착 판정 거리
    public float YAxisFixAngle = 3f;       // 앉기 직전 Y축 각도 고정값

    [Header("용의자 착석 완료 후 띄울 심문 채팅 UI")]
    // 🔴 [핵심 추가]: 용의자가 착석 완료 시 띄워줄 Inter_UI 스크립트를 연결합니다.
    public Inter_UI interrogationUI; 

    private bool isArrived = false;
    private bool isMoving = false; // 중복 실행 방지용 플래그
    private int upperBodyLayerIndex = -1;

    void Start()
    {
        animator = GetComponent<Animator>();
        ResolveUpperBodyLayerIndex();
        SetUpperBodyLayerWeight(0f);
    }

    [ContextMenu("의자로 이동 시키기")] 
    public void TriggerWalkToChair()
    {
        if (isMoving || isArrived) 
        {
            Debug.LogWarning("용의자가 이미 이동 중이거나 의자에 도착한 상태입니다.");
            return;
        }

        SetUpperBodyLayerWeight(0f);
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

        // [플레이어 정면 바라보도록 회전 루프]
        float rotateTime = 0f;
        while (rotateTime < 1.0f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, targetChairTransform.rotation, rotationSpeed * Time.deltaTime);
            rotateTime += Time.deltaTime;
            yield return null;
        }

        // 앉기 직전에 Y축 각도를 칼같이 고정
        transform.eulerAngles = new Vector3(transform.eulerAngles.x, YAxisFixAngle, transform.eulerAngles.z);

        // [앉기 애니메이션 발동]
        // SuspectEntrance.cs 루틴 최하단부 예시
        animator.SetBool("isSitting", true);
        StartCoroutine(EnableUpperBodyLayerAfterSittingIdle());
        isMoving = false; 

        Debug.Log("용의자 착석 완료 -> 심문 UI 세팅 프로세스 시작");

        Inter_Manager interManager = FindObjectOfType<Inter_Manager>();
        if (interManager != null)
        {
            interManager.SetSuspectArrived(true);
        }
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
    }
}