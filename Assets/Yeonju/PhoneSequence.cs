using UnityEngine;

public class PhoneSequence : MonoBehaviour
{
    [Header("Audio Sources")]
    public AudioSource ringtoneAudioSource;
    public AudioSource acceptAudioSource;

    [Header("Audio Clips")]
    public AudioClip ringtoneClip;
    public AudioClip acceptClip;

    [Header("Timer Settings")]
    private float timer = 0f;
    private float targetTime = 30f; // 30초 대기 시간 (테스트할 때 3초로 줄여도 됩니다!)
    private bool isRinging = false;
    private bool hasRung = false;
    private bool isPlayerNearby = false; // 플레이어가 전화기 근처에 있는지 체크
    private bool isPhoneAnswered = false; // 전화를 이미 받았는지 체크

    void Start()
    {
        if (ringtoneAudioSource != null && ringtoneClip != null)
        {
            ringtoneAudioSource.clip = ringtoneClip;
            ringtoneAudioSource.loop = true;
        }

        if (acceptAudioSource != null && acceptClip != null)
        {
            acceptAudioSource.clip = acceptClip;
            acceptAudioSource.loop = false;
        }
    }

    void Update()
    {
        // 1단계: 30초 타이머 작동
        if (!hasRung)
        {
            timer += Time.deltaTime;
            if (timer >= targetTime)
            {
                StartRinging();
            }
        }

        // 3단계: 전화가 울리고 있고, 플레이어가 근처에 있을 때 'M'키를 누르면 전화 받기
        if (isRinging && isPlayerNearby && !isPhoneAnswered)
        {
            if (Input.GetKeyDown(KeyCode.M))
            {
                AnswerPhone();
            }
        }
    }

    void StartRinging()
    {
        hasRung = true;
        isRinging = true;
        Debug.Log("따르릉! 전화벨이 울립니다. 전화기 근처로 가서 M키를 누르세요.");

        if (ringtoneAudioSource != null)
        {
            ringtoneAudioSource.Play();
        }
    }

    void AnswerPhone()
    {
        isRinging = false;
        isPhoneAnswered = true;
        Debug.Log("달칵! 전화를 받았습니다.");

        // 벨소리 정지
        if (ringtoneAudioSource != null)
        {
            ringtoneAudioSource.Stop();
        }

        // 수화기 드는 사운드(딸깍) 재생
        if (acceptAudioSource != null)
        {
            acceptAudioSource.Play();
        }
    }

    // 2단계: 플레이어가 감지 영역(Box Collider)에 들어왔을 때
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNearby = true;
            Debug.Log("[안내] 전화기 근처에 도달했습니다! M키를 눌러 전화를 받으세요.");
        }
    }

    // 플레이어가 감지 영역을 벗어났을 때
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNearby = false;
            Debug.Log("[안내] 전화기에서 멀어졌습니다.");
        }
    }
}