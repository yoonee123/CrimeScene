using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class OpeningSequence : MonoBehaviour
{
    [Header("UI Elements")]
    public Image fadePanel;             // 화면 가릴 패널 (없으면 비워두기)
    public TextMeshProUGUI monologueText; // 독백 텍스트

    [Header("Settings")]
    public float typingSpeed = 0.05f;   // 타이핑 속도
    public float fadeDuration = 1.5f;   // 페이드아웃 시간

    [Header("Monologue Lines")]
    [TextArea(2, 5)]
    public string[] monologueLines;     // 독백 대사 목록

    [Header("Player Targets")]
    public GameObject playerObject;     // 플레이어 몸통 (Player)
    public Camera playerCamera;         // 플레이어 카메라 (Main Camera)

    private MonoBehaviour[] playerScripts;
    private MonoBehaviour[] cameraScripts;
    private bool isPlayingSequence = true;

    private void Start()
    {
        // 1. Player 및 Camera 내부의 모든 스크립트 가져오기
        if (playerObject != null)
        {
            playerScripts = playerObject.GetComponents<MonoBehaviour>();
            foreach (var script in playerScripts)
            {
                if (script != this) script.enabled = false; // 이동 스크립트 끄기
            }
        }

        if (playerCamera != null)
        {
            cameraScripts = playerCamera.GetComponents<MonoBehaviour>();
            foreach (var script in cameraScripts)
            {
                script.enabled = false; // 마우스 시선 회전 스크립트 끄기
            }
        }

        // UI 초기화
        if (fadePanel != null) fadePanel.gameObject.SetActive(true);
        if (monologueText != null) monologueText.text = "";

        // 연출 시작
        StartCoroutine(StartOpeningRoutine());
    }

    private void Update()
    {
        // 자막 연출이 진행 중일 때는 마우스 클릭을 해도 시선이 안 움직이게 커서 강제 고정
        if (isPlayingSequence)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private IEnumerator StartOpeningRoutine()
    {
        yield return new WaitForSeconds(1.0f);

        // 2. 자막 한 줄씩 출력 (이 동안 시선/이동 완벽 고정)
        foreach (string line in monologueLines)
        {
            monologueText.text = "";
            foreach (char letter in line.ToCharArray())
            {
                monologueText.text += letter;
                yield return new WaitForSeconds(typingSpeed);
            }
            yield return new WaitForSeconds(1.5f);
        }

        monologueText.text = "";

        // 3. 페이드아웃 (패널이 있을 경우)
        if (fadePanel != null && fadePanel.gameObject.activeSelf)
        {
            float timer = 0f;
            Color color = fadePanel.color;

            while (timer < fadeDuration)
            {
                timer += Time.deltaTime;
                color.a = Mathf.Lerp(1f, 0f, timer / fadeDuration);
                fadePanel.color = color;
                yield return null;
            }
            fadePanel.gameObject.SetActive(false);
        }

        // 4. 연출 종료 - 시선 고정 해제 및 이동 활성화!
        isPlayingSequence = false;

        // Player 이동 스크립트 켜기
        if (playerScripts != null)
        {
            foreach (var script in playerScripts)
            {
                if (script != this) script.enabled = true;
            }
        }

        // 카메라 시선 스크립트 켜기
        if (cameraScripts != null)
        {
            foreach (var script in cameraScripts)
            {
                script.enabled = true;
            }
        }

        // 마우스 잠금 해제 (시선 및 이동 가능)
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}