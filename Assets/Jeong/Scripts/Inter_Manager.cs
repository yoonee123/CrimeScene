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

    [Header("추가된 UI 컴포넌트 연동")]
    public Inter_UI interrogationUI; // 👈 방금 만든 UI 스크립트 연결 변수

    private bool isInterrogating = false;
    public GameObject interrogationTrigger;
    private bool isPlayerSeated = false;  // 플레이어 착석 완료 여부
    private bool isSuspectSeated = false; // 용의자 착석 완료 여부
    
    public void SetSuspectArrived(bool arrived)
    {
        isSuspectSeated = arrived;
        CheckAndOpenInterrogationUI(); // 둘 다 앉았는지 매번 체크
    }

    public void StartInterrogation()
    {
        if (isInterrogating)
            return;

        isInterrogating = true;
        interrogationTrigger.SetActive(false);

        StartCoroutine(MoveToSeatRoutine());
    }

    private IEnumerator MoveToSeatRoutine()
    {
        playerController.enabled = false;

        //-----------------------------------
        // 1단계 : 의자 앞까지 이동
        //-----------------------------------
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

        //-----------------------------------
        // 잠깐 멈춤
        //-----------------------------------
        yield return new WaitForSeconds(0.3f);

        //-----------------------------------
        // 2단계 : 착석 연출
        //-----------------------------------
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

        // 🔴 플레이어 착석 완료 상태 기록
        isPlayerSeated = true;

        // 🔴 둘 다 앉았는지 체크하고 UI를 엽니다.
        CheckAndOpenInterrogationUI();
    }

        // 💥 [핵심 추가]: 플레이어와 용의자가 '둘 다' 자리에 앉았을 때만 심문 채팅 UI를 안전하게 오픈!
    private void CheckAndOpenInterrogationUI()
    {
        if (isPlayerSeated && isSuspectSeated)
        {
            Debug.LogWarning("🎉 플레이어와 용의자가 모두 자리에 착석했습니다! 심문 채팅 UI를 오픈합니다.");

            if (interrogationUI != null)
            {
                if (interrogationUI.mainPanel != null) interrogationUI.mainPanel.SetActive(true);
                if (interrogationUI.tensionSlider != null) interrogationUI.tensionSlider.gameObject.SetActive(true);

                interrogationUI.SetupInterrogationUI(10f); // 마우스 커서 해제 및 인풋필드 포커싱
            }
            
            // 다음 심문을 위해 상태 리셋 (선택 사항)
            isPlayerSeated = false;
            isSuspectSeated = false;
        }
        else
        {
            Debug.Log($"[착석 대기 중] 플레이어 착석: {isPlayerSeated} | 용의자 착석: {isSuspectSeated}");
        }
    }
}
