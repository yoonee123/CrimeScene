using UnityEngine;

/// <summary>
/// 효과음 한 번 재생 도우미 (Docs/Specs/Sound_Hookup.md 4장).
/// AudioManager(채연주, Assets/Yeonju)가 있으면 그 효과음·UI 소스로, 없으면(팀원 연습 씬) 카메라 위치에서 재생한다.
/// 클립이 null 이면 아무것도 하지 않는다 — 소리 칸을 비워 두면 지금 동작 그대로다.
/// 부르는 쪽(문·용의자 입장 코루틴·서버 콜백)의 흐름이 끊기지 않게 예외를 밖으로 내보내지 않는다.
/// AudioManager 의 소스 연결이 비어 있으면(NullReferenceException) 경고를 한 번 남기고 카메라 위치 재생으로 대신한다.
/// </summary>
public static class Sfx
{
    // 같은 경고를 매번 남기지 않는다. 도메인 리로드를 끈 상태에서도 실행마다 다시 알린다
    private static bool warnedSfxSource;
    private static bool warnedUiSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        warnedSfxSource = false;
        warnedUiSource = false;
    }

    /// <summary>효과음을 한 번 재생한다 (AudioManager.PlaySFX). 기다리지 않는다</summary>
    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;

        AudioManager audio = AudioManager.Instance;
        if (audio != null)
        {
            try
            {
                audio.PlaySFX(clip, volume);
                return;
            }
            catch (System.Exception e)
            {
                if (!warnedSfxSource)
                {
                    warnedSfxSource = true;
                    Debug.LogWarning($"[Sfx] AudioManager 효과음 재생 실패 — sfxSource 연결을 확인하세요. 카메라 위치에서 대신 재생합니다. ({e.GetType().Name})");
                }
            }
        }

        PlayAtListener(clip, volume);
    }

    /// <summary>UI 소리를 한 번 재생한다 (AudioManager.PlayUISound). 기다리지 않는다</summary>
    public static void PlayUI(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;

        AudioManager audio = AudioManager.Instance;
        if (audio != null)
        {
            try
            {
                audio.PlayUISound(clip, volume);
                return;
            }
            catch (System.Exception e)
            {
                if (!warnedUiSource)
                {
                    warnedUiSource = true;
                    Debug.LogWarning($"[Sfx] AudioManager UI 소리 재생 실패 — uiSource 연결을 확인하세요. 카메라 위치에서 대신 재생합니다. ({e.GetType().Name})");
                }
            }
        }

        PlayAtListener(clip, volume);
    }

    // AudioManager 가 없을 때. 카메라(보통 AudioListener 가 붙은 곳) 위치에서 재생하면 3D 소리여도 거리 감쇠 없이 들린다
    private static void PlayAtListener(AudioClip clip, float volume)
    {
        try
        {
            Camera camera = Camera.main;
            Vector3 position = camera != null ? camera.transform.position : Vector3.zero;
            AudioSource.PlayClipAtPoint(clip, position, volume);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
        }
    }
}
