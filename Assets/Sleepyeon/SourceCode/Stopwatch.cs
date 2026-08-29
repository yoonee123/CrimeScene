using UnityEngine;
using TMPro;

public class Stopwatch : MonoBehaviour
{
    [Header("타이머 설정")]
    public float countdownTime = 240f; 
    private bool isFinished = false;
    private bool isPlayingWarning = false; // 📌 중복 재생 방지 플래그

    [Header("UI 및 오디오 연결")]
    public TextMeshProUGUI timerText;
    public AudioSource audioSource; 

    [Header("경고 효과 설정")]
    public float blinkSpeed = 5.0f;

    void Start()
    {
        if (timerText == null) timerText = GetComponentInChildren<TextMeshProUGUI>();
        
        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = true; 
            audioSource.Stop();
        }
    }

    void Update()
    {
        if (isFinished) return;

        countdownTime -= Time.deltaTime;

        // 1. 종료 처리
        if (countdownTime <= 0)
        {
            countdownTime = 0;
            isFinished = true;
            timerText.color = Color.red;
            if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
        }
        // 2. 60초 이하 ~ 0초 초과: 점멸 + 소리 재생
        else if (countdownTime <= 60.0f)
        {
            float alpha = Mathf.Abs(Mathf.Sin(Time.time * blinkSpeed));
            timerText.color = new Color(1f, 1f - alpha, 1f - alpha);

            if (audioSource != null && !isPlayingWarning)
            {
                audioSource.Play();
                isPlayingWarning = true; // 📌 최초 한 번만 실행되어 루프 유지
            }
        }
        // 3. 60초 초과: 평상시
        else
        {
            timerText.color = Color.white;
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
            isPlayingWarning = false;
        }

        UpdateTimerDisplay();
    }

    void UpdateTimerDisplay()
    {
        int minutes = Mathf.FloorToInt(countdownTime / 60f);
        int seconds = Mathf.FloorToInt(countdownTime % 60f);
        int milliseconds = Mathf.FloorToInt((countdownTime * 100f) % 100f);
        timerText.text = string.Format("00:{0:D2}:{1:D2}:{2:D2}", minutes, seconds, milliseconds);
    }
}