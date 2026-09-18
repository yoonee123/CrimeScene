using UnityEngine;

public class Inter_Trigger : MonoBehaviour
{
    public GameObject interrogationUI; // "E 키로 심문 시작" 안내 UI
    public Inter_Manager interrogationManager;

    [Header("플레이어 (비어 있으면 Inter_Manager.player -> Player 태그 순으로 탐색)")]
    public Transform player;

    private bool playerInside;
    private Collider triggerCollider;

    private void Awake()
    {
        triggerCollider = GetComponent<Collider>();
    }

    private void OnEnable()
    {
        if (interrogationManager == null) interrogationManager = FindObjectOfType<Inter_Manager>();

        // 심문 종료 후 트리거가 다시 켜질 때, 플레이어가 이미 콜라이더 안에 있으면
        // OnTriggerEnter 가 다시 오지 않을 수 있으므로 직접 내부 여부를 판정해 안내 UI 를 복구한다
        playerInside = IsPlayerInsideTrigger();
        SetPromptVisible(playerInside);
    }

    private void OnDisable()
    {
        playerInside = false;
        SetPromptVisible(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = true;
            SetPromptVisible(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;
            SetPromptVisible(false);
        }
    }

    private void Update()
    {
        if (!playerInside || !Input.GetKeyDown(KeyCode.E)) return;

        if (interrogationManager == null) interrogationManager = FindObjectOfType<Inter_Manager>();
        if (interrogationManager == null)
        {
            Debug.LogError("[Inter_Trigger] Inter_Manager 가 연결되어 있지 않습니다.");
            return;
        }

        // 심문 진행·종료 중에는 재진입을 막는다
        if (interrogationManager.IsInterrogating) return;

        // 기록 화면·수첩 등 다른 UI 가 열려 있으면 앉지 않는다 (겹침 방지, S3 F4)
        if (UIFocus.IsAnyOpen) return;

        SetPromptVisible(false);
        interrogationManager.StartInterrogation();
    }

    private void SetPromptVisible(bool visible)
    {
        if (interrogationUI != null)
        {
            interrogationUI.SetActive(visible);
        }
    }

    private Transform ResolvePlayer()
    {
        if (player != null) return player;

        if (interrogationManager != null && interrogationManager.player != null)
        {
            return interrogationManager.player;
        }

        GameObject tagged = GameObject.FindWithTag("Player");
        return tagged != null ? tagged.transform : null;
    }

    private bool IsPlayerInsideTrigger()
    {
        Transform target = ResolvePlayer();
        if (target == null || triggerCollider == null) return false;

        // ClosestPoint 는 점이 콜라이더 내부이면 그 점 자체를 돌려준다 (convex 콜라이더 기준)
        Vector3 point = target.position;
        Vector3 closest = triggerCollider.ClosestPoint(point);
        return (closest - point).sqrMagnitude < 0.0001f;
    }
}
