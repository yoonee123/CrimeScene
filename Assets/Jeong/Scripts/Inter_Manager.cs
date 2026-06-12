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

        //-----------------------------------
        // 🎉 3단계 : 연출 종료 및 취조 UI 팝업!
        //-----------------------------------
        Debug.Log("심문 연출 종료 -> 채팅 UI 활성화");
        
        if (interrogationUI != null)
        {
            // 서버에 세팅해둔 초기 텐션 수치(10)를 매개변수로 주면서 화면에 오픈!
            interrogationUI.ShowUI(10f); 
        }
        else
        {
            Debug.LogError("Inter_Manager에 Inter_UI 스크립트가 할당되지 않았습니다!");
        }
    }
}