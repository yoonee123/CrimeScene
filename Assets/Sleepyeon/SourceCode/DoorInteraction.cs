using UnityEngine;

public class Helper_Trigger : MonoBehaviour
{
    public GameObject uiObject; // 조력자 UI 오브젝트
    public MonoBehaviour playerMovementScript; // 플레이어 이동 스크립트 (선택 사항)

    private void Start()
    {
        if (uiObject != null)
        {
            uiObject.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.name.Contains("Player"))
        {
            if (uiObject != null)
            {
                uiObject.SetActive(true);
            }

            if (playerMovementScript != null)
            {
                playerMovementScript.enabled = false;
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") || other.name.Contains("Player"))
        {
            if (uiObject != null)
            {
                uiObject.SetActive(false); // 범위를 벗어나면 UI 끔
            }

            if (playerMovementScript != null)
            {
                playerMovementScript.enabled = true; // 이동 복구 (필요시)
            }
        }
    }
}