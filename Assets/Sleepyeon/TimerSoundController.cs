using UnityEngine;

public class TimerSoundController : MonoBehaviour
{
    private AudioSource audioSource;
    public Stopwatch stopwatchScript;
    private bool hasPlayed = false;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        // [필수] 시작하자마자 소리를 강제로 멈춥니다.
        if (audioSource != null) audioSource.Stop();
    }

    void Update()
    {
        if (stopwatchScript == null) return;

        float remaining = stopwatchScript.countdownTime;

        // 1. 시간이 30초보다 크면: 소리를 끄고 재생 기록을 초기화
        if (remaining > 30.0f)
        {
            if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
            hasPlayed = false;
        }
        // 2. 시간이 30초 이하이고 0보다 크면: 이때만 소리 재생
        else if (remaining <= 30.0f && remaining > 0)
        {
            if (!hasPlayed)
            {
                if (audioSource != null) audioSource.Play();
                hasPlayed = true;
            }
        }
    }
}