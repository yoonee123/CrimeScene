using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class AudioSystem : MonoBehaviour
{
    public static AudioSystem Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource voiceSource;

    private Coroutine bgmFadeCoroutine;
    private Coroutine ambienceFadeCoroutine;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    #region BGM Controls
    public void PlayBGM(AudioClip clip, float fadeDuration = 1.0f)
    {
        if (clip == null || bgmSource.clip == clip) return;

        if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
        bgmFadeCoroutine = StartCoroutine(FadeBGMCoroutine(clip, fadeDuration));
    }

    private IEnumerator FadeBGMCoroutine(AudioClip newClip, float duration)
    {
        float startVolume = bgmSource.volume;

        if (bgmSource.isPlaying)
        {
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                bgmSource.volume = Mathf.Lerp(startVolume, 0, t / duration);
                yield return null;
            }
        }

        bgmSource.clip = newClip;
        bgmSource.Play();

        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            bgmSource.volume = Mathf.Lerp(0, 1.0f, t / duration);
            yield return null;
        }
        bgmSource.volume = 1.0f;
    }
    #endregion

    #region Ambience Controls
    public void PlayAmbience(AudioClip clip, float fadeDuration = 1.0f)
    {
        if (clip == null || ambienceSource.clip == clip) return;

        if (ambienceFadeCoroutine != null) StopCoroutine(ambienceFadeCoroutine);
        ambienceFadeCoroutine = StartCoroutine(FadeAmbienceCoroutine(clip, fadeDuration));
    }

    private IEnumerator FadeAmbienceCoroutine(AudioClip newClip, float duration)
    {
        if (ambienceSource.isPlaying)
        {
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                ambienceSource.volume = Mathf.Lerp(1.0f, 0, t / duration);
                yield return null;
            }
        }

        ambienceSource.clip = newClip;
        ambienceSource.loop = true;
        ambienceSource.Play();

        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            ambienceSource.volume = Mathf.Lerp(0, 1.0f, t / duration);
            yield return null;
        }
        ambienceSource.volume = 1.0f;
    }
    #endregion

    #region SFX & Voice Controls
    public void PlaySFX(AudioClip clip)
    {
        if (clip != null) sfxSource.PlayOneShot(clip);
    }

    public void PlayVoice(AudioClip clip)
    {
        if (clip != null)
        {
            voiceSource.Stop();
            voiceSource.clip = clip;
            voiceSource.Play();
        }
    }
    #endregion
}