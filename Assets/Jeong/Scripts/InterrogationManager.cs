using System.Collections;
using UnityEngine;

public class InterrogationManager : MonoBehaviour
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

            player.rotation =
                Quaternion.Slerp(
                    startRot,
                    approachPoint.rotation,
                    t);

            float pitch =
                Mathf.Lerp(
                    startPitch,
                    20f,
                    t);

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

            player.position =
                Vector3.Lerp(
                    sitStartPos,
                    seatPoint.position,
                    t);

            player.rotation =
                Quaternion.Slerp(
                    approachPoint.rotation,
                    seatPoint.rotation,
                    t);

            float cameraHeight =
                Mathf.Lerp(
                    standingCameraHeight,
                    sittingCameraHeight,
                    t);

            playerController.SetCameraHeight(cameraHeight);

            yield return null;
        }

        player.position = seatPoint.position;
        player.rotation = seatPoint.rotation;

        yield return new WaitForSeconds(0.5f);

        

        Debug.Log("심문 시작");
    }
}