using UnityEngine;
using TMPro;

public class PhoneTrigger : MonoBehaviour
{
    [Header("UI References")]
    public GameObject phonePanel;
    public TextMeshProUGUI phoneText;

    [Header("Audio Settings")]
    public AudioSource ringtoneAudioSource;

    private bool isPlayerNear = false;
    private bool hasAnswered = false;

    // 플레이어 오브젝트 및 리지드바디 참조
    private GameObject playerObj;
    private Rigidbody playerRb;

    private void Start()
    {
        // 시작할 때 자막 패널 숨기기
        if (phonePanel != null)
            phonePanel.SetActive(false);

        // 혹시 텍스트에 남아있는 잔상 문구를 시작할 때 싹 비워둠
        if (phoneText != null)
            phoneText.text = "";
    }

    // 🔔 ★ [추가된 핵심 함수] 오프닝 끝난 직후 OpeningSequence가 호출해주는 함수!
    public void StartPhoneRinging()
    {
        if (ringtoneAudioSource != null && !ringtoneAudioSource.isPlaying)
        {
            ringtoneAudioSource.Play(); // 전화 벨소리 재생 시작!
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = true;
            playerObj = other.gameObject;
            playerRb = other.GetComponent<Rigidbody>();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = false;

            // 멀어지면 자막 끄기 (전화를 아직 안 받았을 때)
            if (!hasAnswered && phonePanel != null)
            {
                phonePanel.SetActive(false);
            }
        }
    }

    private void Update()
    {
        if (hasAnswered) return;

        // 플레이어가 범위 안에 있을 때
        if (isPlayerNear)
        {
            // 키보드(WASD / 화살표) 입력이 있거나 실제 움직임이 있을 때 자막 표시
            bool isMoving = Input.GetAxisRaw("Horizontal") != 0 || Input.GetAxisRaw("Vertical") != 0;

            if (isMoving && phonePanel != null && !phonePanel.activeSelf)
            {
                ShowMessage("[안내] 전화기 근처에 도달했습니다! M키를 눌러 전화를 받으세요.");
            }

            // M키를 눌러 전화 받기
            if (Input.GetKeyDown(KeyCode.M))
            {
                hasAnswered = true;

                // 전화벨 소리가 재생 중이라면 끄기
                if (ringtoneAudioSource != null && ringtoneAudioSource.isPlaying)
                {
                    ringtoneAudioSource.Stop();
                }

                ShowMessage("[안내] 전화를 받았습니다!");

                // 3초 뒤 자막 닫기
                Invoke(nameof(HideMessage), 3.0f);
            }
        }
    }

    private void ShowMessage(string message)
    {
        if (phonePanel != null && phoneText != null)
        {
            phoneText.text = message;
            phonePanel.SetActive(true);
        }
    }

    private void HideMessage()
    {
        if (phonePanel != null)
        {
            phonePanel.SetActive(false);
        }
    }
}