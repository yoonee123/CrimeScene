using System;
using UnityEngine;

/// <summary>
/// 전체 볼륨 하나 (Docs/Specs/Login_Volume.md 3장). 값은 AudioListener.volume 에 적용하고 PlayerPrefs 에 저장한다.
/// MonoBehaviour 가 아니므로 씬 오브젝트나 인스펙터 연결이 필요 없다 — 시작할 때 저장값을 적용하므로 로그인·메인 씬 모두 같은 값으로 시작한다.
/// AudioListener.volume 은 씬을 바꿔도 유지되는 전역 값이다. 이 클래스 밖에서 그 값을 쓰지 않는다.
/// </summary>
public static class VolumeSettings
{
    /// <summary>PlayerPrefs 키</summary>
    public const string Key = "MasterVolume";

    /// <summary>⚠ 확인 필요(제안 1 = 100%): 저장값이 없을 때의 볼륨</summary>
    public const float DefaultVolume = 1f;

    /// <summary>현재 볼륨 (0~1)</summary>
    public static float Volume { get; private set; } = DefaultVolume;

    /// <summary>Set 으로 값이 바뀔 때 발행 (인자 = 0~1 로 자른 새 값)</summary>
    public static event Action<float> Changed;

    /// <summary>
    /// 도메인 리로드를 끈 상태(Enter Play Mode Options)에서도 구독자를 매 실행마다 비운다
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Changed = null;
    }

    /// <summary>
    /// 첫 씬이 불리기 전에 저장값을 적용한다
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySaved()
    {
        Volume = Sanitize(PlayerPrefs.GetFloat(Key, DefaultVolume), DefaultVolume);
        AudioListener.volume = Volume;
    }

    /// <summary>
    /// 볼륨을 바꾼다. 0~1 로 자르고 AudioListener.volume 에 적용, PlayerPrefs 에 저장한 뒤 Changed 를 발행한다.
    /// 같은 값이면 저장·발행을 건너뛴다 (슬라이더를 끌 때 같은 값이 거듭 들어온다)
    /// </summary>
    public static void Set(float v)
    {
        float clamped = Sanitize(v, Volume);
        AudioListener.volume = clamped;
        if (clamped == Volume) return;

        Volume = clamped;
        PlayerPrefs.SetFloat(Key, clamped);
        PlayerPrefs.Save();
        Changed?.Invoke(clamped);
    }

    // NaN 은 Mathf.Clamp01 을 그대로 통과하므로 따로 거른다
    private static float Sanitize(float v, float fallback)
    {
        if (float.IsNaN(v)) return Mathf.Clamp01(fallback);
        return Mathf.Clamp01(v);
    }
}
