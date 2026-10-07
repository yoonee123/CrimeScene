using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 심문 라운드 단계. 서버 phase 문자열 interrogating / break / final 에 대응한다.
/// </summary>
public enum RoundPhase { Interrogating, Break, Final }

/// <summary>
/// 심문 라운드 상태의 클라이언트 창구 (Docs/Specs/Interrogation_Rounds.md 4-1).
/// 정본은 서버(GET /api/round)이고, 이 컴포넌트는 그 캐시와 이벤트만 제공한다. EvidenceState 와 같은 싱글턴 패턴.
/// 씬에 1개(상시 오브젝트). 채팅 응답은 ApplyChatResponse 로 요청 없이 바로 반영한다.
/// </summary>
public class RoundState : MonoBehaviour
{
    public static RoundState Instance { get; private set; }

    [Header("서버")]
    [SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000";
    private const string RoundEndpoint = "/api/round";
    private const string NextRoundEndpoint = "/api/round/next";

    // 첫 Refresh 실패 시 재시도까지의 간격 (1회만)
    private const float RetryDelaySeconds = 5f;

    /// <summary>첫 Refresh 가 성공했는지. false 면 아래 값은 기본값이다</summary>
    public bool IsReady { get; private set; }

    /// <summary>마지막 서버 요청(조회·다음 라운드)이 통신 실패였는지</summary>
    public bool LastRequestFailed { get; private set; }

    public int Round { get; private set; } = 1;
    public int Rounds { get; private set; } = 2;
    public RoundPhase Phase { get; private set; } = RoundPhase.Interrogating;
    public int QuestionsPerRound { get; private set; } = 8;

    /// <summary>이번 라운드 다섯 명의 남은 질문 합</summary>
    public int RoundQuestionsLeft { get; private set; }

    /// <summary>지목 가능 (2라운드 이상이거나 쉬는 시간)</summary>
    public bool CanAccuse { get; private set; }

    /// <summary>심문 중 잠금 (R10). 없으면 null</summary>
    public string LockedSuspectId { get; private set; }

    public bool AccusationDone { get; private set; }

    /// <summary>국과수 감정이 끝났는지 (Docs/Specs/Forensics_Round2.md F7). 1라운드가 끝나 쉬는 시간에 들어갈 때 서버가 감정한다</summary>
    public bool ForensicsDone { get; private set; }

    /// <summary>감정이 끝난 item_id 목록</summary>
    public IReadOnlyList<string> ForensicsItemIds => forensicsItemIds;

    /// <summary>이번 전환에서 새로 열린 item_id 목록 (쉬는 시간 알림용). 비었으면 감정할 증거를 확보하지 못한 것이다</summary>
    public IReadOnlyList<string> NewForensicsItemIds => newForensicsItemIds;

    /// <summary>Refresh·ApplyChatResponse·RequestNextRound 로 값이 바뀐 뒤</summary>
    public event System.Action OnChanged;

    /// <summary>phase 가 실제로 바뀌었을 때 (첫 조회로 값을 채울 때는 발행하지 않는다)</summary>
    public event System.Action<RoundPhase> OnPhaseChanged;

    private readonly Dictionary<string, int> questionsLeftById = new Dictionary<string, int>();
    private readonly List<string> forensicsItemIds = new List<string>();
    private readonly List<string> newForensicsItemIds = new List<string>();
    // 마지막으로 반영한 감정 상태. 바뀌면 EvidenceState 를 한 번 다시 받는다 (설명이 2라운드 값으로 바뀌므로)
    private string forensicsSignature = "";

    private Coroutine refreshRoutine;
    private bool refreshQueued;
    private bool retryScheduled;
    private bool nextRoundInFlight;

    // ---------------------------------------------------------------
    // 서버 DTO (snake_case, JsonUtility)
    // ---------------------------------------------------------------
    [System.Serializable]
    private class RoundSuspect
    {
        public string suspect_id;
        public int questions_left;
        public int evidence_left;
    }

    [System.Serializable]
    private class RoundAccusation
    {
        public bool done;
        public string suspect_id;
    }

    [System.Serializable]
    private class RoundForensics
    {
        public bool done;
        public List<string> item_ids;
        public List<string> new_item_ids;
    }

    [System.Serializable]
    private class RoundResponse
    {
        public bool success;
        public int round;
        public int rounds;
        public string phase;
        public int questions_per_round;
        public int round_questions_left;
        public bool can_accuse;
        public string locked_suspect_id;
        public RoundAccusation accusation;
        public List<RoundSuspect> suspects;
        public RoundForensics forensics; // 감정 이전 서버는 없다 -> null
    }

    [System.Serializable]
    private class ErrorResponse
    {
        public bool success;
        public string code;
        public string message;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"[RoundState] 이미 인스턴스가 있어 {name} 의 컴포넌트를 비활성화합니다.");
            enabled = false;
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        Refresh();
    }

    // ---------------------------------------------------------------
    // 조회
    // ---------------------------------------------------------------

    /// <summary>그 용의자의 이번 라운드 남은 질문. 모르면 -1</summary>
    public int QuestionsLeft(string suspectId)
    {
        if (string.IsNullOrEmpty(suspectId)) return -1;
        return questionsLeftById.TryGetValue(suspectId, out int value) ? value : -1;
    }

    public static RoundPhase ParsePhase(string phase)
    {
        switch (phase)
        {
            case "break": return RoundPhase.Break;
            case "final": return RoundPhase.Final;
            default: return RoundPhase.Interrogating;
        }
    }

    // ---------------------------------------------------------------
    // 갱신
    // ---------------------------------------------------------------

    /// <summary>GET /api/round 로 다시 조회한다. 끝나면 OnChanged</summary>
    public void Refresh()
    {
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("[RoundState] 비활성 상태라 Refresh 를 시작할 수 없습니다.");
            return;
        }
        if (refreshRoutine != null)
        {
            refreshQueued = true;
            return;
        }
        refreshRoutine = StartCoroutine(RefreshRoutine());
    }

    /// <summary>채팅 응답의 라운드 필드를 요청 없이 반영한다</summary>
    public void ApplyChatResponse(int round, string phase, int roundQuestionsLeft)
    {
        // 채팅 응답을 받았다 = 서버와 통신된다. 앞선 조회 실패로 남은 탈출구 플래그를 푼다 (S3 F3)
        LastRequestFailed = false;

        if (round <= 0 || string.IsNullOrEmpty(phase)) return; // 라운드 필드가 없는 옛 서버 응답

        RoundPhase previous = Phase;
        Round = round;
        Phase = ParsePhase(phase);
        RoundQuestionsLeft = Mathf.Max(0, roundQuestionsLeft);
        CanAccuse = Round >= 2 || Phase == RoundPhase.Break;
        if (Phase != RoundPhase.Interrogating) LockedSuspectId = null;

        RaiseChanged();
        if (IsReady && previous != Phase) RaisePhaseChanged(Phase);

        // 쉬는 시간 진입: 채팅 응답에는 감정 결과가 없으므로 라운드를 다시 조회한다. 감정이 바뀌었으면 그 조회가 EvidenceState 를 갱신한다
        if (previous != RoundPhase.Break && Phase == RoundPhase.Break) Refresh();
    }

    /// <summary>
    /// 채팅 응답의 라운드 필드와 그 용의자의 남은 질문을 함께 반영한다.
    /// 잠금은 서버 규칙(R10)대로 추정한다: 질문을 소비했고 남은 질문이 있으면 그 용의자, 0 이면 해제.
    /// </summary>
    public void ApplyChatResponse(string suspectId, int questionsLeft, bool consumedQuestion, int round, string phase, int roundQuestionsLeft)
    {
        if (!string.IsNullOrEmpty(suspectId) && questionsLeft >= 0)
        {
            questionsLeftById[suspectId] = questionsLeft;
            if (consumedQuestion)
            {
                if (questionsLeft > 0) LockedSuspectId = suspectId;
                else if (LockedSuspectId == suspectId) LockedSuspectId = null;
            }
        }
        ApplyChatResponse(round, phase, roundQuestionsLeft);
    }

    /// <summary>POST /api/round/next. 성공하면 값을 갱신하고 OnChanged·OnPhaseChanged. onDone(성공 여부)</summary>
    public void RequestNextRound(System.Action<bool> onDone = null)
    {
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("[RoundState] 비활성 상태라 다음 라운드를 요청할 수 없습니다.");
            onDone?.Invoke(false);
            return;
        }
        if (nextRoundInFlight)
        {
            onDone?.Invoke(false);
            return;
        }
        StartCoroutine(NextRoundRoutine(onDone));
    }

    // ---------------------------------------------------------------
    // 코루틴
    // ---------------------------------------------------------------

    private IEnumerator RefreshRoutine()
    {
        string url = serverBaseUrl.TrimEnd('/') + RoundEndpoint;
        bool ok = false;

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 10;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                RoundResponse data = ParseJson<RoundResponse>(request.downloadHandler.text);
                if (data != null && data.success)
                {
                    ApplyRoundResponse(data);
                    ok = true;
                }
                else
                {
                    Debug.LogError("[RoundState] 라운드 응답을 해석하지 못했습니다.");
                }
            }
            else
            {
                Debug.LogError($"[RoundState] 라운드 조회 실패: {request.error} ({DescribeError(request)})");
            }
            LastRequestFailed = !ok && request.result != UnityWebRequest.Result.Success;
        }

        refreshRoutine = null;

        if (!ok && !IsReady && !retryScheduled)
        {
            retryScheduled = true;
            StartCoroutine(RetryRoutine());
        }

        if (refreshQueued)
        {
            refreshQueued = false;
            Refresh();
        }
    }

    private IEnumerator RetryRoutine()
    {
        yield return new WaitForSeconds(RetryDelaySeconds);
        if (!IsReady)
        {
            Debug.Log("[RoundState] 라운드 조회 재시도");
            Refresh();
        }
    }

    private IEnumerator NextRoundRoutine(System.Action<bool> onDone)
    {
        nextRoundInFlight = true;
        string url = serverBaseUrl.TrimEnd('/') + NextRoundEndpoint;
        bool ok = false;

        byte[] body = new System.Text.UTF8Encoding().GetBytes("{}");
        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 10;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                RoundResponse data = ParseJson<RoundResponse>(request.downloadHandler.text);
                if (data != null && data.success)
                {
                    ApplyRoundResponse(data);
                    ok = true;
                    Debug.Log($"[RoundState] {Round}라운드 시작");
                }
            }
            else
            {
                // 409 ROUND_NOT_BREAK 등: 서버 상태와 어긋났으므로 다시 조회한다
                Debug.LogWarning($"[RoundState] 다음 라운드 요청 실패: {request.error} ({DescribeError(request)})");
                if (request.responseCode == 409) Refresh();
            }
            LastRequestFailed = request.result == UnityWebRequest.Result.ConnectionError;
        }

        nextRoundInFlight = false;
        onDone?.Invoke(ok);
    }

    // ---------------------------------------------------------------
    // 내부 상태
    // ---------------------------------------------------------------

    private void ApplyRoundResponse(RoundResponse data)
    {
        bool wasReady = IsReady;
        RoundPhase previous = Phase;

        Round = data.round;
        Rounds = data.rounds > 0 ? data.rounds : Rounds;
        Phase = ParsePhase(data.phase);
        if (data.questions_per_round > 0) QuestionsPerRound = data.questions_per_round;
        RoundQuestionsLeft = data.round_questions_left;
        CanAccuse = data.can_accuse;
        LockedSuspectId = string.IsNullOrEmpty(data.locked_suspect_id) ? null : data.locked_suspect_id;
        AccusationDone = data.accusation != null && data.accusation.done;

        questionsLeftById.Clear();
        if (data.suspects != null)
        {
            foreach (RoundSuspect s in data.suspects)
            {
                if (s != null && !string.IsNullOrEmpty(s.suspect_id)) questionsLeftById[s.suspect_id] = s.questions_left;
            }
        }

        bool forensicsChanged = ApplyForensics(data.forensics);

        IsReady = true;
        LastRequestFailed = false;

        // 감정 상태가 바뀌면 증거 설명(desc_after)을 새로 받아야 수첩·아이템 창이 2라운드 텍스트를 보여 준다 (명세 5-1).
        // 첫 조회는 EvidenceState 가 스스로 Start 에서 받으므로 부르지 않는다
        if (wasReady && forensicsChanged) RefreshEvidence();

        RaiseChanged();
        if (wasReady && previous != Phase) RaisePhaseChanged(Phase);
    }

    // 감정 필드를 반영한다. 반영 전후로 값이 달라졌으면 true
    private bool ApplyForensics(RoundForensics forensics)
    {
        forensicsItemIds.Clear();
        newForensicsItemIds.Clear();
        ForensicsDone = forensics != null && forensics.done;
        if (forensics != null)
        {
            if (forensics.item_ids != null) forensicsItemIds.AddRange(forensics.item_ids.FindAll(id => !string.IsNullOrEmpty(id)));
            if (forensics.new_item_ids != null) newForensicsItemIds.AddRange(forensics.new_item_ids.FindAll(id => !string.IsNullOrEmpty(id)));
        }

        string signature = ForensicsDone + "|" + string.Join(",", forensicsItemIds);
        bool changed = signature != forensicsSignature;
        forensicsSignature = signature;
        return changed;
    }

    private void RefreshEvidence()
    {
        EvidenceState evidence = EvidenceState.Instance;
        if (evidence == null)
        {
            Debug.LogWarning("[RoundState] 감정 결과가 바뀌었지만 EvidenceState 가 없어 증거 설명을 갱신하지 못했습니다.");
            return;
        }
        Debug.Log($"[RoundState] 국과수 감정 반영: {forensicsItemIds.Count}건, 증거 목록을 다시 받습니다.");
        evidence.Refresh();
    }

    // ---------------------------------------------------------------
    // 이벤트 (구독자 예외는 각각 격리한다)
    // ---------------------------------------------------------------

    private void RaiseChanged()
    {
        System.Action handlers = OnChanged;
        if (handlers == null) return;
        foreach (System.Delegate d in handlers.GetInvocationList())
        {
            try { ((System.Action)d)(); }
            catch (System.Exception e) { Debug.LogException(e, this); }
        }
    }

    private void RaisePhaseChanged(RoundPhase phase)
    {
        System.Action<RoundPhase> handlers = OnPhaseChanged;
        if (handlers == null) return;
        foreach (System.Delegate d in handlers.GetInvocationList())
        {
            try { ((System.Action<RoundPhase>)d)(phase); }
            catch (System.Exception e) { Debug.LogException(e, this); }
        }
    }

    // ---------------------------------------------------------------
    // HTTP 도우미
    // ---------------------------------------------------------------

    private static T ParseJson<T>(string json) where T : class
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return JsonUtility.FromJson<T>(json);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[RoundState] JSON 해석 실패: {e.Message}");
            return null;
        }
    }

    private static string DescribeError(UnityWebRequest request)
    {
        string text = request.downloadHandler != null ? request.downloadHandler.text : null;
        if (string.IsNullOrEmpty(text)) return $"HTTP {request.responseCode}";
        ErrorResponse error = ParseJson<ErrorResponse>(text);
        if (error == null || string.IsNullOrEmpty(error.code)) return $"HTTP {request.responseCode}";
        return $"HTTP {request.responseCode} {error.code}: {error.message}";
    }
}
