using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource uiSource;

    [Header("Volume")]
    [Tooltip("BGM fade-in target volume. 0 or less = bgmSource volume at Awake (0.5 if that is 0)")]
    [SerializeField] private float bgmVolume = 0f;
    [Tooltip("Ambience fade-in target volume")]
    [SerializeField] private float ambienceVolume = 0.4f;

    private Coroutine bgmFadeCoroutine;
    private Coroutine ambienceFadeCoroutine;

    private void Awake()
    {
        // 싱글톤 패턴 적용 (씬이 변경되어도 파괴되지 않음)
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (bgmVolume <= 0f) bgmVolume = (bgmSource != null && bgmSource.volume > 0f) ? bgmSource.volume : 0.5f;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    #region BGM Control
    /// <summary>
    /// BGM을 페이드 효과와 함께 전환합니다.
    /// </summary>
    public void PlayBGM(AudioClip clip, float fadeDuration = 1.0f, bool loop = true)
    {
        if (clip == null) return;
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;

        if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
        bgmFadeCoroutine = StartCoroutine(FadeBGMCoroutine(clip, fadeDuration, loop));
    }

    private IEnumerator FadeBGMCoroutine(AudioClip newClip, float duration, bool loop)
    {
        float startVolume = bgmSource.volume;

        // Fade Out
        if (bgmSource.isPlaying)
        {
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                bgmSource.volume = Mathf.Lerp(startVolume, 0, t / duration);
                yield return null;
            }
        }

        bgmSource.Stop();
        bgmSource.clip = newClip;
        bgmSource.loop = loop;
        bgmSource.Play();

        // Fade In
        for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
        {
            bgmSource.volume = Mathf.Lerp(0, bgmVolume, t / duration);
            yield return null;
        }

        bgmSource.volume = bgmVolume;
    }

    public void StopBGM(float fadeDuration = 1.0f)
    {
        if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
        bgmFadeCoroutine = StartCoroutine(FadeOutStop(bgmSource, fadeDuration));
    }
    #endregion

    #region Ambience Control (환경음: 시계 초침, 바람 소리 등)
    /// <summary>
    /// 취조실/사무실 공간별 루프 환경음을 재생합니다.
    /// </summary>
    public void PlayAmbience(AudioClip clip, float fadeDuration = 1.0f)
    {
        if (clip == null) return;
        if (ambienceSource.clip == clip && ambienceSource.isPlaying) return;

        if (ambienceFadeCoroutine != null) StopCoroutine(ambienceFadeCoroutine);
        ambienceFadeCoroutine = StartCoroutine(FadeAmbienceCoroutine(clip, fadeDuration));
    }

    private IEnumerator FadeAmbienceCoroutine(AudioClip newClip, float duration)
    {
        float startVolume = ambienceSource.volume;

        if (ambienceSource.isPlaying)
        {
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                ambienceSource.volume = Mathf.Lerp(startVolume, 0, t / duration);
                yield return null;
            }
        }

        ambienceSource.Stop();
        ambienceSource.clip = newClip;
        ambienceSource.loop = true;
        ambienceSource.Play();

        for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
        {
            ambienceSource.volume = Mathf.Lerp(0, ambienceVolume, t / duration); // 환경음 기본 볼륨 0.4 설정
            yield return null;
        }

        ambienceSource.volume = ambienceVolume;
    }

    public void StopAmbience(float fadeDuration = 1.0f)
    {
        if (ambienceFadeCoroutine != null) StopCoroutine(ambienceFadeCoroutine);
        ambienceFadeCoroutine = StartCoroutine(FadeOutStop(ambienceSource, fadeDuration));
    }
    #endregion

    #region SFX & UI Control
    /// <summary>
    /// 단발성 효과음(아이템 조사, 타자음 등)을 재생합니다.
    /// </summary>
    public void PlaySFX(AudioClip clip, float volume = 1.0f)
    {
        if (clip != null)
        {
            sfxSource.PlayOneShot(clip, volume);
        }
    }

    /// <summary>
    /// UI 피드백 사운드(버튼 클릭 등)를 재생합니다.
    /// </summary>
    public void PlayUISound(AudioClip clip, float volume = 1.0f)
    {
        if (clip != null)
        {
            uiSource.PlayOneShot(clip, volume);
        }
    }
    #endregion

    private IEnumerator FadeOutStop(AudioSource source, float duration)
    {
        float startVolume = source.volume;
        for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
        {
            source.volume = Mathf.Lerp(startVolume, 0, t / duration);
            yield return null;
        }
        source.Stop();
        source.volume = startVolume;
    }
}