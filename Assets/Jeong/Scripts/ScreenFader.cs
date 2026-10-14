using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면을 검게 덮었다 걷는 공용 페이드 (Docs/Specs/Field_Flow_Timer.md 3장). 씬에 1개.
/// 상시 켜진 Screen Space Overlay 캔버스(GameManager 아래, 정렬 순서를 다른 캔버스보다 높게)에 붙인다.
/// 부르는 쪽은 Instance 가 null 이면 atBlack 을 바로 부른다 — 팀원 연습 씬처럼 페이드가 없는 곳에서도 동작해야 한다.
/// 시간은 Time.unscaledDeltaTime 으로 잰다 (조력자 대사가 timeScale 을 0 으로 만든 동안에도 끝까지 간다).
/// </summary>
public class ScreenFader : MonoBehaviour
{
    [Header("페이드")]
    [Tooltip("전체 화면 검은 Image. 시작할 때 알파 0, 투명할 때는 raycastTarget 을 끈다")]
    [SerializeField] private Image fadeImage;

    [Tooltip("검게 되는 시간(초). ⚠ 확인 필요 — 제안값 0.4")]
    [SerializeField] private float outSeconds = 0.4f;

    [Tooltip("검은 채로 머무는 시간(초). ⚠ 확인 필요 — 제안값 0.1")]
    [SerializeField] private float holdSeconds = 0.1f;

    [Tooltip("다시 밝아지는 시간(초). ⚠ 확인 필요 — 제안값 0.4")]
    [SerializeField] private float inSeconds = 0.4f;

    /// <summary>씬에 하나. 없으면 null</summary>
    public static ScreenFader Instance { get; private set; }

    /// <summary>검게 되기 시작해서 다 밝아질 때까지 true</summary>
    public bool IsFading { get; private set; }

    /// <summary>
    /// 도메인 리로드를 끈 상태(Enter Play Mode Options)에서도 정적 참조를 매 실행마다 초기화한다
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"[ScreenFader] 이미 '{Instance.name}' 에 페이드가 있어 '{name}' 의 컴포넌트를 비활성화합니다.");
            enabled = false;
            return;
        }

        Instance = this;

        if (fadeImage == null)
        {
            Debug.LogWarning($"[ScreenFader] {name}: fadeImage 가 연결되지 않았습니다. 페이드 없이 바로 전환합니다.");
        }

        // 씬에 검게 저장돼 있어도 투명하게 시작한다
        SetAlpha(0f);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnDisable()
    {
        // 페이드 도중 꺼지면 코루틴이 멈춘다. 화면이 검은 채 클릭까지 막힌 상태로 남지 않게 되돌린다
        if (!IsFading) return;

        IsFading = false;
        SetAlpha(0f);
        Debug.LogWarning($"[ScreenFader] {name}: 페이드 도중 꺼져 화면을 되돌렸습니다.");
    }

    /// <summary>
    /// 검게 → atBlack 호출 → 머묾 → 밝게. 이미 페이드 중이면 아무것도 하지 않고 false.
    /// fadeImage 가 없거나 컴포넌트가 꺼져 있어 페이드를 할 수 없으면 atBlack 만 바로 부르고 true.
    /// </summary>
    public bool FadeOutIn(System.Action atBlack)
    {
        if (IsFading) return false;

        if (fadeImage == null || !isActiveAndEnabled)
        {
            InvokeSafely(atBlack);
            return true;
        }

        IsFading = true;
        StartCoroutine(FadeRoutine(atBlack));
        return true;
    }

    private IEnumerator FadeRoutine(System.Action atBlack)
    {
        // 1. 페이드 중에는 뒤의 UI 클릭을 막는다 (IsFading 이 이미 true)
        SetAlpha(0f);

        // 2. 검게
        yield return FadeAlpha(0f, 1f, outSeconds);

        // 3. 검은 순간에 전환. 여기서 예외가 나도 화면이 검은 채 멈추지 않게 밝히기까지 간다
        InvokeSafely(atBlack);

        // 4. 머묾
        float held = 0f;
        while (held < holdSeconds)
        {
            held += Time.unscaledDeltaTime;
            yield return null;
        }

        // 5. 밝게
        yield return FadeAlpha(1f, 0f, inSeconds);

        // IsFading 을 먼저 내려야 SetAlpha 가 클릭 막기를 푼다
        IsFading = false;
        SetAlpha(0f);
    }

    private IEnumerator FadeAlpha(float from, float to, float seconds)
    {
        if (seconds <= 0f)
        {
            SetAlpha(to);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, elapsed / seconds));
            yield return null;
        }

        SetAlpha(to);
    }

    // 알파를 맞추고, 페이드 중에만 클릭을 막는다 (투명할 때는 raycastTarget = false)
    private void SetAlpha(float alpha)
    {
        if (fadeImage == null) return;

        Color color = fadeImage.color;
        color.a = alpha;
        fadeImage.color = color;
        fadeImage.raycastTarget = IsFading;
    }

    // atBlack 의 예외는 콘솔에 남기되 페이드는 끝까지 진행한다 (명세 3장 — 검은 채로 멈추지 않는다)
    private void InvokeSafely(System.Action atBlack)
    {
        if (atBlack == null) return;

        try
        {
            atBlack();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e, this);
        }
    }
}
