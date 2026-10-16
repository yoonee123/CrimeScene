using UnityEngine;

/// <summary>
/// 구역별 BGM·환경음 (Docs/Specs/Sound_Hookup.md 3장). 씬에 1개, 늘 켜진 곳(GameManager 등)에 붙인다.
/// GameFlowManager.OnZoneChanged 로 구역을, 심문실에서는 RoundState 로 쉬는 시간·종료(Break·Final)를 보고
/// AudioManager(채연주, DontDestroyOnLoad)에 BGM·환경음을 바꾸라고 부른다.
/// - 구역 칸이 비면 그 소스를 끈다 (이전 구역 소리가 남지 않게). 엔딩은 칸 없이 둘 다 끈다 (영상 소리만).
/// - 쉬는 시간 칸이 비면 심문실 칸을 그대로 쓴다. 쉬는 시간은 구역이 아니라 같은 방 안의 단계라서다.
/// - BGM 칸이 전부 비면 BGM 은, 환경음 칸이 전부 비면 환경음은 손대지 않는다 (지금 동작 그대로).
/// - 시간이 멈춰 있으면(조력자 대사의 timeScale 0) 페이드 없이 바로 바꾸고, 바꾸기는 물리 SettleFixedSteps 번 뒤로 미룬다.
///   처음에는 AudioManager 의 페이드가 Time.deltaTime 이라 멈추는 것을 피하려던 것이다. 2026-10-16 재작업으로 AudioManager 가
///   unscaledDeltaTime·고정 목표 볼륨으로 페이드하게 된 뒤로는 꼭 필요하지 않지만 겹쳐도 무해해 그대로 둔다 (대사 중 전환이 한 번에 바뀔 뿐 볼륨은 목표값).
/// - 같은 클립을 다시 요청하지 않는다 (같은 곡을 처음부터 다시 페이드하지 않게).
/// - 페이드로 바꾼 뒤 fadeSeconds 가 지나기 전의 다음 바꾸기는 그 뒤로 미룬다. AudioManager 는 줄이는 중인 이전 곡을 다시 부르면
///   "이미 재생 중" 으로 보고 건너뛰어(PlayBGM·PlayAmbience 첫 줄) 요청과 다른 곡이 남는다 (쉬는 시간 1초 만에 2라운드 → 2라운드 내내 쉬는 곡).
/// - 다시 하기(GameRestart 의 씬 다시 부르기) 뒤에는 새 씬의 GameAudio 가 새로 구독해 시작 구역 음원으로 바꾼다. 옛 구독은 OnDisable 에서 푼다.
/// GameFlowManager 가 없는 씬(팀원 연습 씬)에서는 아무것도 하지 않는다.
/// </summary>
public class GameAudio : MonoBehaviour
{
    [Header("오프닝 (사무실)")]
    [Tooltip("오프닝 BGM. 비우면 BGM 을 끈다. ⚠ 확인 필요 — 제안: 비움 (전화벨이 주인공)")]
    [SerializeField] private AudioClip openingBgm;

    [Tooltip("오프닝 환경음. 비우면 환경음을 끈다. ⚠ 확인 필요 — 제안: 사무실환경음")]
    [SerializeField] private AudioClip openingAmbience;

    [Header("현장")]
    [Tooltip("현장 BGM. 비우면 BGM 을 끈다. ⚠ 확인 필요 — 제안: 현장 조사 BGM 셋 중 하나")]
    [SerializeField] private AudioClip fieldBgm;

    [Tooltip("현장 환경음. 비우면 환경음을 끈다")]
    [SerializeField] private AudioClip fieldAmbience;

    [Header("심문실")]
    [Tooltip("심문실 BGM. 비우면 BGM 을 끈다. ⚠ 확인 필요 — 제안: 취조실 BGM")]
    [SerializeField] private AudioClip interrogationBgm;

    [Tooltip("심문실 환경음. 비우면 환경음을 끈다. ⚠ 확인 필요 — 제안: 취조실 시계소리")]
    [SerializeField] private AudioClip interrogationAmbience;

    [Header("쉬는 시간·종료 (심문실 라운드 Break·Final)")]
    [Tooltip("쉬는 시간·종료 BGM. 비우면 심문실 BGM 을 그대로 쓴다. ⚠ 확인 필요 — 제안: 조용한 단서")]
    [SerializeField] private AudioClip breakBgm;

    [Tooltip("쉬는 시간·종료 환경음. 비우면 심문실 환경음을 그대로 쓴다")]
    [SerializeField] private AudioClip breakAmbience;

    [Header("전환")]
    [Tooltip("페이드 시간(초). AudioManager 가 줄이기·키우기에 각각 이만큼 쓴다. 0 이면 바로. ⚠ 확인 필요 — 제안값 1.5")]
    [SerializeField] private float fadeSeconds = 1.5f;

    private GameFlowManager subscribedFlow;
    private RoundState subscribedRound;
    private bool started;

    // 마지막으로 AudioManager 에 요청한 클립 (null 은 끄기). applied 가 false 면 아직 아무것도 요청하지 않았다
    private bool bgmApplied;
    private AudioClip appliedBgm;
    private bool ambienceApplied;
    private AudioClip appliedAmbience;

    private bool warnedNoAudioManager;

    // AudioManager 호출이 예외를 냈다(소스 연결이 빔). 같은 오류를 매 전환마다 내지 않게 그 소스는 더 부르지 않는다
    private bool bgmBroken;
    private bool ambienceBroken;

    // 바꾸기 요청을 물리 몇 번 뒤로 미룬다 (위 설명). 구역이 켜진 다음 물리 단계에서 진입 트리거가 시간을 멈출 수 있다
    private const int SettleFixedSteps = 3;
    private bool applyPending;
    private int pendingFixedSteps;

    // 페이드로 바꾼 뒤 AudioManager 가 이전 곡을 다 줄일 때까지(unscaled 시각) 다음 바꾸기를 미룬다 (위 설명)
    private float holdUntil;

    private void Start()
    {
        // 처음 구독은 다른 관리자들의 Awake 가 끝난 뒤인 여기서 한다
        started = true;
        TrySubscribe();
    }

    private void OnEnable()
    {
        // 다시 켜질 때만 여기서 구독한다 (처음은 Start)
        if (started) TrySubscribe();
    }

    private void OnDisable()
    {
        // 씬을 다시 부를 때(다시 하기)도 여기로 온다 — OnDestroy 앞에는 늘 OnDisable 이 온다. 옛 씬 관리자에 구독이 남지 않게 푼다
        Unsubscribe();
    }

    private void FixedUpdate()
    {
        // 시간이 멈추면 FixedUpdate 도 돌지 않는다. 그때는 Update 가 timeScale 을 보고 바로 바꾼다
        if (applyPending) pendingFixedSteps++;
    }

    private void Update()
    {
        // 관리자가 늦게 깨어난 경우를 위한 지연 구독 (FieldRoomTimer 와 같은 방식). 끝내 없으면(연습 씬) 아무것도 하지 않는다
        if (subscribedFlow == null || subscribedRound != RoundState.Instance) TrySubscribe();

        if (applyPending && (Time.timeScale <= 0f || pendingFixedSteps >= SettleFixedSteps) && !IsHeld())
        {
            applyPending = false;
            Apply();
        }
    }

    // 앞 페이드의 줄이기가 아직 끝나지 않았다. 줄이기가 끝나는 프레임에는 AudioManager 코루틴이 이 Update 뒤에 곡을 바꾸므로
    // 지금 시각이 아니라 앞 프레임 시각으로 비교해 한 프레임 더 기다린다
    private bool IsHeld()
    {
        return Time.unscaledTime - Time.unscaledDeltaTime < holdUntil;
    }

    // 바꾸기를 예약한다. 실제로 바꾸는 것은 Update (위 SettleFixedSteps 설명)
    private void RequestApply()
    {
        applyPending = true;
        pendingFixedSteps = 0;
    }

    // ---------------------------------------------------------------
    // 구독
    // ---------------------------------------------------------------

    private void TrySubscribe()
    {
        bool changed = false;

        GameFlowManager flow = GameFlowManager.Instance;
        if (flow != null && flow != subscribedFlow)
        {
            if (subscribedFlow != null) subscribedFlow.OnZoneChanged -= HandleZoneChanged;
            flow.OnZoneChanged += HandleZoneChanged;
            subscribedFlow = flow;
            changed = true;
        }

        // OnPhaseChanged 는 첫 조회로 값을 채울 때 발행하지 않으므로 OnChanged 도 본다 (같은 클립이면 아무것도 하지 않는다)
        RoundState round = RoundState.Instance;
        if (round != subscribedRound)
        {
            if (subscribedRound != null)
            {
                subscribedRound.OnPhaseChanged -= HandlePhaseChanged;
                subscribedRound.OnChanged -= HandleRoundChanged;
            }
            if (round != null)
            {
                round.OnPhaseChanged += HandlePhaseChanged;
                round.OnChanged += HandleRoundChanged;
            }
            subscribedRound = round;
            changed = true;
        }

        // 구독할 때 이미 구역이 정해져 있으면 그 구역으로 한 번 맞춘다 (관리자의 Start 가 먼저 돈 경우, 다시 하기 뒤의 시작 구역 포함)
        if (changed) RequestApply();
    }

    private void Unsubscribe()
    {
        if (subscribedFlow != null) subscribedFlow.OnZoneChanged -= HandleZoneChanged;
        subscribedFlow = null;

        if (subscribedRound != null)
        {
            subscribedRound.OnPhaseChanged -= HandlePhaseChanged;
            subscribedRound.OnChanged -= HandleRoundChanged;
        }
        subscribedRound = null;
    }

    // 구독자 쪽에서는 예약만 한다 — GameFlowManager 는 구독자를 격리하지 않고 부르므로 여기서 예외가 나면 뒤의 구독자(현장 타이머 등)가 전환을 못 받는다
    private void HandleZoneChanged(GameZone previous, GameZone next)
    {
        RequestApply();
    }

    private void HandlePhaseChanged(RoundPhase phase)
    {
        RequestApply();
    }

    private void HandleRoundChanged()
    {
        RequestApply();
    }

    // ---------------------------------------------------------------
    // 적용
    // ---------------------------------------------------------------

    // 지금 구역(과 심문실 단계)에 맞는 BGM·환경음으로 바꾼다. 예외는 밖으로 내보내지 않는다
    private void Apply()
    {
        try
        {
            if (subscribedFlow == null) return;

            bool touchBgm = HasAnyBgm();
            bool touchAmbience = HasAnyAmbience();
            if (!touchBgm && !touchAmbience) return;

            GameZone zone = subscribedFlow.Current;
            AudioClip bgm;
            AudioClip ambience;
            if (!ResolveClips(zone, out bgm, out ambience)) return;

            AudioManager audio = AudioManager.Instance;
            if (audio == null)
            {
                if (!warnedNoAudioManager)
                {
                    warnedNoAudioManager = true;
                    Debug.LogWarning("[GameAudio] AudioManager 가 씬에 없어 BGM·환경음을 바꾸지 않습니다.");
                }
                return;
            }

            // 시간이 멈춰 있으면 바로 바꾼다. AudioManager 가 unscaledDeltaTime 으로 페이드하게 된 뒤로는 꼭 필요하지 않지만 무해해 둔다 (요약 주석)
            bool paused = Time.timeScale <= 0f;
            float fade = paused ? 0f : Mathf.Max(0f, fadeSeconds);

            bool bgmChanged = touchBgm && ApplyBgm(audio, bgm, fade);
            bool ambienceChanged = touchAmbience && ApplyAmbience(audio, ambience, fade);

            if (bgmChanged || ambienceChanged)
            {
                // 이전 곡을 줄이는 동안(fade 초)은 다음 바꾸기를 미룬다. 페이드가 없으면 AudioManager 가 그 자리에서 바꾸므로 미룰 것이 없다
                if (fade > 0f) holdUntil = Time.unscaledTime + fade;

                string place = zone == GameZone.Interrogation && IsBreakPhase() ? "Interrogation (쉬는 시간·종료)" : zone.ToString();
                string how = paused ? " (시간 정지 중 — 페이드 없이)" : "";
                Debug.Log($"[GameAudio] {place}: BGM {Describe(touchBgm, appliedBgm)} / 환경음 {Describe(touchAmbience, appliedAmbience)}{how}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogException(e, this);
        }
    }

    // 구역(과 심문실 단계)에 맞는 클립. 소리를 바꿀 구역이 아니면(None·Title) false
    private bool ResolveClips(GameZone zone, out AudioClip bgm, out AudioClip ambience)
    {
        switch (zone)
        {
            case GameZone.Opening:
                bgm = openingBgm;
                ambience = openingAmbience;
                return true;

            case GameZone.Field:
                bgm = fieldBgm;
                ambience = fieldAmbience;
                return true;

            case GameZone.Interrogation:
                bgm = interrogationBgm;
                ambience = interrogationAmbience;
                if (IsBreakPhase())
                {
                    if (breakBgm != null) bgm = breakBgm;
                    if (breakAmbience != null) ambience = breakAmbience;
                }
                return true;

            case GameZone.Ending:
                // 엔딩은 영상 소리만 (EndingPlayer 가 자기 AudioSource 로 낸다)
                bgm = null;
                ambience = null;
                return true;

            default:
                bgm = null;
                ambience = null;
                return false;
        }
    }

    // 쉬는 시간·종료 단계인가. RoundState 가 없으면(연습 씬) 아니다
    private static bool IsBreakPhase()
    {
        RoundState round = RoundState.Instance;
        if (round == null) return false;
        return round.Phase == RoundPhase.Break || round.Phase == RoundPhase.Final;
    }

    // 지난번과 같은 클립이면 아무것도 하지 않는다. 바꿨으면 true
    private bool ApplyBgm(AudioManager audio, AudioClip clip, float fade)
    {
        if (bgmBroken || (bgmApplied && clip == appliedBgm)) return false;

        bgmApplied = true;
        appliedBgm = clip;

        try
        {
            if (clip != null) audio.PlayBGM(clip, fade);
            else audio.StopBGM(fade);
        }
        catch (System.Exception e)
        {
            bgmBroken = true;
            Debug.LogWarning($"[GameAudio] BGM 을 바꾸지 못했습니다 — AudioManager 의 bgmSource 연결을 확인하세요. 이번 실행 동안 BGM 은 더 바꾸지 않습니다. ({e.GetType().Name}: {e.Message})", this);
        }

        return true;
    }

    private bool ApplyAmbience(AudioManager audio, AudioClip clip, float fade)
    {
        if (ambienceBroken || (ambienceApplied && clip == appliedAmbience)) return false;

        ambienceApplied = true;
        appliedAmbience = clip;

        try
        {
            if (clip != null) audio.PlayAmbience(clip, fade);
            else audio.StopAmbience(fade);
        }
        catch (System.Exception e)
        {
            ambienceBroken = true;
            Debug.LogWarning($"[GameAudio] 환경음을 바꾸지 못했습니다 — AudioManager 의 ambienceSource 연결을 확인하세요. 이번 실행 동안 환경음은 더 바꾸지 않습니다. ({e.GetType().Name}: {e.Message})", this);
        }

        return true;
    }

    private bool HasAnyBgm()
    {
        return openingBgm != null || fieldBgm != null || interrogationBgm != null || breakBgm != null;
    }

    private bool HasAnyAmbience()
    {
        return openingAmbience != null || fieldAmbience != null || interrogationAmbience != null || breakAmbience != null;
    }

    private static string Describe(bool touched, AudioClip clip)
    {
        if (!touched) return "(그대로)";
        return clip != null ? clip.name : "끔";
    }
}
