using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class OpeningSequence : MonoBehaviour
{
    [Header("UI Elements")]
    public Image fadePanel;             // 화면 가릴 패널 (없으면 비워두기)
    public TextMeshProUGUI monologueText; // 독백 텍스트

    [Header("Audio Settings")]
    public AudioSource audioSource;
    public AudioClip typewriterClip;    // 타자기 소리 오디오 파일 (.wav / .mp3)

    [Tooltip("음원 시작 지점 (초 단위)")]
    public float trimStartTime = 12.0f;  // 시작 지점 (필요시 인스펙터에서 미세 조절)

    [Header("Settings")]
    public float typingSpeed = 0.05f;   // 타이핑 속도
    public float fadeDuration = 1.5f;   // 페이드아웃 시간

    [Header("Monologue Lines")]
    [TextArea(2, 5)]
    public string[] monologueLines;     // 독백 대사 목록

    [Header("Player Targets")]
    public GameObject playerObject;     // 플레이어 몸통 (Player)
    public Camera playerCamera;         // 플레이어 카메라 (Main Camera)

    [Header("External Systems")]
    public PhoneTrigger phoneTrigger;   // 전화기 스크립트 연결용 변수

    private MonoBehaviour[] playerScripts;
    private MonoBehaviour[] cameraScripts;
    private bool isPlayingSequence = true;

    private void Start()
    {
        // 오디오 소스가 안 매핑되어 있으면 자동으로 가져오기
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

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

                // 🔊 띄어쓰기(' ')나 줄바꿈('\n')이 아닐 때만 소리 재생
                if (letter != ' ' && letter != '\n' && audioSource != null && typewriterClip != null)
                {
                    audioSource.pitch = Random.Range(0.95f, 1.05f); // 찰칵 소리가 자연스럽게 미세 피치 조절

                    audioSource.clip = typewriterClip;
                    audioSource.Stop();
                    audioSource.time = trimStartTime;
                    audioSource.Play();
                }

                yield return new WaitForSeconds(typingSpeed);
            }

            // 🛑 한 줄 타핑이 완전히 끝나면 타자기 소리 바로 멈추기!
            if (audioSource != null)
            {
                audioSource.Stop();
            }

            yield return new WaitForSeconds(1.5f); // 다음 대사 넘어가기 전 대기 시간
        }

        monologueText.text = "";

        // 🛑 모든 자막 완료 후에도 혹시 소리가 남아있다면 한번 더 확실히 차단!
        if (audioSource != null)
        {
            audioSource.Stop();
        }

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

        // 4. 🔔 오프닝 연출이 끝난 직후 전화벨 및 자막 시스템 시작!
        if (phoneTrigger != null)
        {
            phoneTrigger.StartPhoneRinging();
        }

        // 5. 연출 종료 - 시선 고정 해제 및 이동 활성화!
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