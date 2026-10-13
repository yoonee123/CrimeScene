using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class PhoneTrigger : MonoBehaviour
{
    [Header("UI References")]
    public GameObject phonePanel;
    public TextMeshProUGUI phoneText;

    [Header("Answer Settings")]
    [Tooltip("전화를 받는 키 (⚠ 확인 필요 — 현장·사무실 문과 같은 E)")]
    [SerializeField] private KeyCode answerKey = KeyCode.E;

    [Header("Audio Settings")]
    public AudioSource ringtoneAudioSource;
    public AudioSource acceptAudioSource;   // 수신음 (비어 있으면 건너뜀)

    [Header("Call Lines")]
    [Tooltip("받은 뒤 한 줄씩 띄우는 통화 대사 (⚠ 확인 필요)")]
    [TextArea(2, 4)]
    public string[] callLines =
    {
        "[반장] 신입, 사건이다. 지금 바로 움직여.",
        "[반장] 미인대회 결선장 짐 보관소에서 참가자 박혜리가 숨진 채 발견됐다.",
        "[반장] 현장은 보존해 뒀다. 방마다 시간은 2분 — 단서를 최대한 챙겨 와.",
        "[반장] 용의자 다섯 명은 심문실에 붙잡아 두지. 서둘러.",
    };

    [Tooltip("대사 한 줄이 떠 있는 시간 (초, ⚠ 확인 필요)")]
    public float lineSeconds = 2.5f;

    [Tooltip("마지막 대사 뒤에 띄우고 그대로 두는 문 안내")]
    public string doorGuide = "[안내] 사무실 문으로 나가 현장으로 출발하세요.";

    [Header("Events")]
    [Tooltip("마지막 대사가 끝나 문 안내를 띄우는 순간 한 번 (사무실 문 ZoneDoor.Unlock 연결)")]
    public UnityEvent onCallFinished;

    private bool isPlayerNear = false;
    private bool hasAnswered = false;

    // 통화 대사 진행 상태 (Update 에서 시간으로 넘긴다)
    private int callLineIndex = -1;
    private float callLineTimer = 0f;
    private bool callFinished = false;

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
        // 이미 받았으면 다시 울리지 않는다 (반복 재생이라 멈출 곳이 없어진다)
        if (hasAnswered) return;

        if (ringtoneAudioSource != null)
        {
            // 받을 때까지 반복 (프리팹 값과 상관없이 코드가 맞춘다)
            ringtoneAudioSource.loop = true;

            if (!ringtoneAudioSource.isPlaying)
            {
                ringtoneAudioSource.Play(); // 전화 벨소리 재생 시작!
            }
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
        // 받은 뒤에는 통화 대사만 진행 (트리거 밖으로 나가도 계속된다)
        if (hasAnswered)
        {
            UpdateCall();
            return;
        }

        // 플레이어가 범위 안에 있을 때
        if (isPlayerNear)
        {
            // 키보드(WASD / 화살표) 입력이 있거나 실제 움직임이 있을 때 자막 표시
            bool isMoving = Input.GetAxisRaw("Horizontal") != 0 || Input.GetAxisRaw("Vertical") != 0;

            if (isMoving && phonePanel != null && !phonePanel.activeSelf)
            {
                ShowMessage($"[안내] 전화기 근처에 도달했습니다! {answerKey}키를 눌러 전화를 받으세요.");
            }

            // 받는 키(answerKey)를 눌러 전화 받기
            if (Input.GetKeyDown(answerKey))
            {
                hasAnswered = true;

                // 전화벨 소리가 재생 중이라면 끄기
                if (ringtoneAudioSource != null && ringtoneAudioSource.isPlaying)
                {
                    ringtoneAudioSource.Stop();
                }

                // 수신음
                if (acceptAudioSource != null)
                {
                    acceptAudioSource.Play();
                }

                BeginCall();
            }
        }
    }

    // 통화 대사 첫 줄을 띄운다 (대사가 없으면 바로 문 안내)
    private void BeginCall()
    {
        callLineIndex = 0;
        callLineTimer = 0f;

        if (callLines != null && callLines.Length > 0)
        {
            ShowMessage(callLines[0]);
        }
        else
        {
            FinishCall();
        }
    }

    // lineSeconds 마다 다음 줄로, 마지막 줄 뒤에 문 안내
    // (Update 에서 시간을 쌓으므로 오브젝트가 꺼졌다 켜져도 멈춘 자리부터 이어진다)
    private void UpdateCall()
    {
        if (callFinished) return;

        callLineTimer += Time.deltaTime;
        if (callLineTimer < lineSeconds) return;

        callLineTimer = 0f;
        callLineIndex++;

        if (callLines != null && callLineIndex < callLines.Length)
        {
            ShowMessage(callLines[callLineIndex]);
        }
        else
        {
            FinishCall();
        }
    }

    // 문 안내를 띄우고 그대로 둔다 + 문 열림 신호 한 번
    private void FinishCall()
    {
        if (callFinished) return;
        callFinished = true;

        ShowMessage(doorGuide);
        onCallFinished?.Invoke();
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