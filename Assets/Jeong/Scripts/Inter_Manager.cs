using System.Collections;
using UnityEngine;

public class Inter_Manager : MonoBehaviour
{
    [Header("플레이어")]
    public Transform player;

    [Header("심문석 위치")]
    public Transform approachPoint;
    public Transform seatPoint;

    [Header("플레이어 컨트롤러")]
    public PlayerController playerController; 

    [Header("착석 연출")]
    public float standingCameraHeight = 1.6f;
    public float sittingCameraHeight = 1.2f;
    public float verticalRot = 10f;

    [Header("UI 컴포넌트 연동")]
    public Inter_UI interrogationUI; // 심문 메인 UI
    public GameObject suspectSelectUI; // 용의자 선택 목록 UI 패널

    [Header("트리거 및 상태 관리")]
    public GameObject interrogationTrigger;
    private bool isInterrogating = false;
    private bool isPlayerSeated = false;
    private bool isSuspectSeated = false;

    private void Start()
    {
        // 💡 [핵심] 게임 시작 시 UI들을 강제로 끄고 플레이어 상태를 100% 정상 이동 상태로 초기화!
        if (suspectSelectUI != null) suspectSelectUI.SetActive(false);
        if (interrogationUI != null && interrogationUI.mainPanel != null) interrogationUI.mainPanel.SetActive(false);
        if (interrogationUI != null && interrogationUI.tensionSlider != null) interrogationUI.tensionSlider.gameObject.SetActive(false);

        isInterrogating = false;
        isPlayerSeated = false;
        isSuspectSeated = false;

        if (playerController != null)
        {
            playerController.isUIActive = false;
            playerController.SetCursorLock(true);
        }
    }

    private void Update()
    {
        // 💡 에디터 상에서 Hierarchy로 UI를 수동으로 켰다 껐다 할 때도 플레이어 제어를 동적으로 동기화
        UpdatePlayerControlState();
    }

    /// <summary>
    /// UI의 실제 활성화 여부(activeInHierarchy)를 감지하여 플레이어 제어 플래그를 갱신
    /// </summary>
    public void UpdatePlayerControlState()
    {
        bool isSelectUIOn = (suspectSelectUI != null && suspectSelectUI.activeInHierarchy);
        bool isChatUIOn = (interrogationUI != null && interrogationUI.mainPanel != null && interrogationUI.mainPanel.activeInHierarchy);

        bool shouldBlockPlayer = isSelectUIOn || isChatUIOn || isInterrogating;

        if (playerController != null)
        {
            playerController.isUIActive = shouldBlockPlayer;
        }
    }

    public void StartInterrogation()
    {
        if (isInterrogating)
            return;

        isInterrogating = true;
        if (interrogationTrigger != null)
            interrogationTrigger.SetActive(false);

        StartCoroutine(MoveToSeatRoutine());
    }

    private IEnumerator MoveToSeatRoutine()
    {
        // 착석 연출 동안 조작 차단
        if (playerController != null) playerController.isUIActive = true;

        // 1-1. 의자 앞 이동
        Vector3 startPos = player.position;
        Quaternion startRot = player.rotation;

        float elapsed = 0f;
        float moveDuration = 1.0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / moveDuration;
            player.position = Vector3.Lerp(startPos, approachPoint.position, t);
            yield return null;
        }

        yield return new WaitForSeconds(0.1f);

        float startPitch = playerController.GetVerticalRotation();
        elapsed = 0f;

        while (elapsed < 1f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / 1f;

            player.rotation = Quaternion.Slerp(startRot, approachPoint.rotation, t);

            float pitch = Mathf.Lerp(startPitch, 20f, t);
            playerController.SetVerticalRotation(pitch);

            yield return null;
        }

        player.rotation = approachPoint.rotation;
        playerController.SetVerticalRotation(verticalRot);

        yield return new WaitForSeconds(0.3f);

        // 1-2. 착석 연출
        elapsed = 0f;
        float sitDuration = 0.8f;
        Vector3 sitStartPos = player.position;

        while (elapsed < sitDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / sitDuration;

            player.position = Vector3.Lerp(sitStartPos, seatPoint.position, t);
            player.rotation = Quaternion.Slerp(approachPoint.rotation, seatPoint.rotation, t);

            float cameraHeight = Mathf.Lerp(standingCameraHeight, sittingCameraHeight, t);
            playerController.SetCameraHeight(cameraHeight);

            yield return null;
        }

        player.position = seatPoint.position;
        player.rotation = seatPoint.rotation;

        yield return new WaitForSeconds(0.5f);

        // 🟢 플레이어 착석 완료 -> 용의자 선택 UI 오픈
        isPlayerSeated = true;
        OpenSuspectSelectUI();
    }

    private void OpenSuspectSelectUI()
    {
        if (suspectSelectUI != null)
        {
            suspectSelectUI.SetActive(true);
        }
        else
        {
            Debug.LogError("🚨 [Inter_Manager] suspectSelectUI가 연결되어 있지 않습니다!");
        }
    }

    /// <summary>
    /// 👈 [용의자 선택 버튼 OnClick에 연결할 함수]
    /// </summary>
    public void OnSelectSuspect()
    {
        // 1. 용의자 선택 UI 닫기
        if (suspectSelectUI != null)
        {
            suspectSelectUI.SetActive(false);
        }

        Debug.Log("용의자 선택 완료! 용의자가 걸어오는 로직을 시작합니다.");

        // 💡 [테스트용] 만약 용의자가 걸어오는 스크립트에서 도착 신호를 보낼 준비가 안 되어 있다면,
        // 테스트를 위해 아래 주석을 풀어 바로 도착 처리할 수도 있습니다.
        // SetSuspectArrived(true); 
    }

    /// <summary>
    /// 용의자가 걸어와서 의자에 착석을 완료했을 때 용의자 스크립트에서 호출하는 함수
    /// </summary>
    public void SetSuspectArrived(bool arrived)
    {
        isSuspectSeated = arrived;
        Debug.Log($"용의자 착석 완료 신호 수신: {arrived}");
        CheckAndOpenInterrogationUI();
    }

    /// <summary>
    /// 플레이어와 용의자 둘 다 자리에 앉았을 때 심문 UI를 띄움
    /// </summary>
    private void CheckAndOpenInterrogationUI()
    {
        Debug.Log($"[착석 상태 점검] 플레이어 착석: {isPlayerSeated} | 용의자 착석: {isSuspectSeated}");

        if (isPlayerSeated && isSuspectSeated)
        {
            Debug.LogWarning("🎉 플레이어와 용의자 모두 착석 완료! 심문 UI를 오픈합니다.");

            if (interrogationUI != null)
            {
                if (interrogationUI.mainPanel != null) interrogationUI.mainPanel.SetActive(true);
                if (interrogationUI.tensionSlider != null) interrogationUI.tensionSlider.gameObject.SetActive(true);

                interrogationUI.SetupInterrogationUI(10f);
            }
        }
    }
}