using UnityEngine;

public class AudioManager : MonoBehaviour
{
    // 어디서든 AudioManager.instance 로 접근할 수 있게 해주는 싱글톤
    public static AudioManager instance;

    [Header("Audio Sources")]
    public AudioSource bgmSource; // 배경음악(BGM) 스피커
    public AudioSource sfxSource; // 효과음(SFX) 스피커
    public AudioSource uiSource;  // UI 효과음 스피커

    private void Awake()
    {
        // 싱글톤 패턴: 단 하나의 AudioManager만 존재하도록 보장
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject); // 씬이 바뀌어도 파괴되지 않고 유지됨!
        }
        else
        {
            Destroy(gameObject); // 이미 존재한다면 새로 생긴 중복 오브젝트 삭제
        }
    }

    // --- [BGM 제어] ---
    public void PlayBGM(AudioClip clip, bool loop = true)
    {
        if (bgmSource == null || clip == null) return;

        bgmSource.clip = clip;
        bgmSource.loop = loop;
        bgmSource.Play();
    }

    public void StopBGM()
    {
        if (bgmSource != null) bgmSource.Stop();
    }

    // --- [효과음(SFX) 제어] ---
    public void PlaySFX(AudioClip clip)
    {
        if (sfxSource == null || clip == null) return;

        sfxSource.PlayOneShot(clip);
    }

    // --- [UI 사운드 제어] ---
    public void PlayUISound(AudioClip clip)
    {
        if (uiSource == null || clip == null) return;

        uiSource.PlayOneShot(clip);
    }
}