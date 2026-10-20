using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 시연 영상 녹화 도구 (Docs/Specs/Demo_Skip.md, UNITY-248). 항상 켜진 GameManager 에 붙인다.
/// - F8 지금 용의자 끝내기: 앉아 있는(또는 잠긴) 용의자의 이번 라운드 남은 질문을 0 으로, 잠금 해제, 돌려보낸다
/// - F9 지금 단계 끝내기: 오프닝 -> 현장 / 현장 -> 심문실 / 심문 1라운드 -> 쉬는 시간 + 국과수 감정 / 2라운드 -> final(지목)
/// - F10·F11 앉아 있는 용의자 긴장도를 highTension·panicTension 으로
/// demoMode 를 켠 녹화 때만 동작하고, 서버도 DEMO_MODE=1 로 띄워야 한다 (꺼져 있으면 /api/demo/* 가 404).
/// 다른 스크립트는 고치지 않고 공개 경로만 부른다: 라운드 반영은 RoundState.ApplyChatResponse(평소 채팅 응답과 같은 경로),
/// 용의자 내보내기는 Inter_Manager.DismissSuspect(평소 마지막 질문 뒤 자동 돌려보내기와 같은 경로), 심박수는 Inter_UI.UpdateBPM.
/// </summary>
public class DemoSkip : MonoBehaviour
{
    [Header("발표 모드")]
    [Tooltip("⚠ 확인 필요(제안: 인스펙터 체크, 녹화 때만 켠다). 꺼져 있으면 키 입력을 보지 않는다")]
    public bool demoMode = false;

    [Header("키")]
    [Tooltip("지금 용의자 끝내기")]
    public KeyCode finishSuspectKey = KeyCode.F8;
    [Tooltip("지금 단계 끝내기 (현장·심문 라운드)")]
    public KeyCode endStageKey = KeyCode.F9;
    [Tooltip("앉아 있는 용의자 긴장도 = highTension")]
    public KeyCode highTensionKey = KeyCode.F10;
    [Tooltip("앉아 있는 용의자 긴장도 = panicTension")]
    public KeyCode panicTensionKey = KeyCode.F11;

    [Header("긴장도 (⚠ 확인 필요: 제안 85·100)")]
    [Tooltip("F10. 85 = '불안' 밴드, 비밀이 샐 확률 약 60%")]
    [Range(0, 100)] public int highTension = 85;
    [Tooltip("F11. 100 = 극도 불안(패닉), 샐 확률 80%")]
    [Range(0, 100)] public int panicTension = 100;

    [Header("안내 글자")]
    [Tooltip("⚠ 확인 필요(제안: 끔 — 영상에 안 나오게). 켜면 화면 왼쪽 아래에 키 안내를 띄운다")]
    public bool showHint = false;

    [Header("서버")]
    [Tooltip("RoundState 와 같은 기본 주소. 로컬 서버로 녹화할 때만 바꾸고 커밋하지 않는다")]
    [SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000";
    private const string FinishSuspectEndpoint = "/api/demo/finish-suspect";
    private const string EndRoundEndpoint = "/api/demo/end-round";
    private const string TensionEndpoint = "/api/demo/tension";
    private const int RequestTimeoutSeconds = 10;

    // 심문실 쪽 컴포넌트. 구역이 꺼져 있으면 못 찾으므로 키를 누를 때 찾는다
    private Inter_Manager interManager;
    private ChatManager chatManager;

    // 연타 방지: 서버 요청이 진행 중이면 다음 키를 무시한다
    private bool requestInFlight;

    private GUIStyle hintStyle;

    // ---------------------------------------------------------------
    // 서버 DTO (snake_case, JsonUtility)
    // ---------------------------------------------------------------
    [System.Serializable]
    private class SuspectPayload
    {
        public string suspect_id;
    }

    [System.Serializable]
    private class TensionPayload
    {
        public string suspect_id;
        public int tension;
    }

    // GET /api/round 모양 + round_ended. 여기서 쓰는 필드만 받는다 (나머지는 RoundState.Refresh 가 다시 받는다)
    [System.Serializable]
    private class DemoRoundResponse
    {
        public bool success;
        public int round;
        public string phase;
        public int round_questions_left;
        public bool round_ended;
    }

    [System.Serializable]
    private class DemoTensionResponse
    {
        public bool success;
        public string suspect_id;
        public int tension;
        public int bpm;
    }

    [System.Serializable]
    private class ErrorResponse
    {
        public bool success;
        public string code;
        public string message;
    }

    private void OnDisable()
    {
        // 꺼지면 코루틴이 멈추므로 진행 중 표시가 남지 않게 한다
        requestInFlight = false;
    }

    private void Update()
    {
        if (!demoMode) return;

        if (Input.GetKeyDown(finishSuspectKey)) FinishSuspect();
        else if (Input.GetKeyDown(endStageKey)) EndStage();
        else if (Input.GetKeyDown(highTensionKey)) SetTension(highTension, highTensionKey);
        else if (Input.GetKeyDown(panicTensionKey)) SetTension(panicTension, panicTensionKey);
    }

    private void OnGUI()
    {
        if (!demoMode || !showHint) return;

        if (hintStyle == null)
        {
            hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            hintStyle.normal.textColor = Color.white;
        }
        string hint = $"발표 모드 · {finishSuspectKey} 용의자 끝 · {endStageKey} 단계 끝 · {highTensionKey} 긴장↑ · {panicTensionKey} 패닉";
        GUI.Label(new Rect(12f, Screen.height - 32f, Screen.width - 24f, 24f), hint, hintStyle);
    }

    // ---------------------------------------------------------------
    // F8 지금 용의자 끝내기
    // ---------------------------------------------------------------

    private void FinishSuspect()
    {
        const string label = "F8 용의자 끝내기";
        if (!CanSendInterrogationRequest(label)) return;

        // 앉아 있는 용의자 우선, 없으면 잠긴 용의자 (Docs/Specs/Demo_Skip.md 2장)
        string seatedId = SeatedSuspectId();
        string targetId = seatedId ?? RoundState.Instance?.LockedSuspectId;
        if (string.IsNullOrEmpty(targetId))
        {
            Debug.Log($"[DemoSkip] {label}: 앉아 있거나 잠긴 용의자가 없어 아무것도 하지 않습니다.");
            return;
        }

        string json = JsonUtility.ToJson(new SuspectPayload { suspect_id = targetId });
        StartCoroutine(PostRoutine(FinishSuspectEndpoint, json, label, text =>
        {
            DemoRoundResponse data = ParseJson<DemoRoundResponse>(text);
            if (data == null || !data.success)
            {
                Debug.LogWarning($"[DemoSkip] {label}: 응답을 해석하지 못했습니다. {text}");
                return;
            }

            Debug.Log($"[DemoSkip] {label}: {targetId} 이번 라운드 질문 0 | {data.round}라운드 {data.phase} | 남은 질문 합 {data.round_questions_left}");
            ApplyRoundResult(targetId, data);

            // 평소 마지막 질문 뒤처럼 돌려보낸다 -> 좌석 대기(선택 창, 라운드가 끝났으면 쉬는 시간 화면)
            if (targetId == seatedId) DismissSuspectIfPresent();
        }));
    }

    // ---------------------------------------------------------------
    // F9 지금 단계 끝내기
    // ---------------------------------------------------------------

    private void EndStage()
    {
        const string label = "F9 단계 끝내기";
        GameFlowManager flow = GameFlowManager.Instance;
        GameZone zone = flow != null ? flow.Current : GameZone.None;

        // 현장 -> 심문실. 현장 타이머(Sleepyeon Stopwatch)는 0 이 돼도 구역을 넘기지 않으므로 넘기는 경로는 이것 하나다
        if (zone == GameZone.Field)
        {
            Debug.Log($"[DemoSkip] {label}: 현장 끝 -> 심문실");
            flow.GoInterrogation();
            return;
        }

        // 오프닝 -> 현장 (QA_Fix_Flow_Ending.md 6장). 오프닝 연출을 끝까지 보지 않고 넘긴다
        if (zone == GameZone.Opening)
        {
            Debug.Log($"[DemoSkip] {label}: 오프닝 끝 -> 현장");
            flow.GoField();
            return;
        }

        if (!CanSendInterrogationRequest(label)) return;

        // 앉아 있는 용의자가 있으면 라운드를 끝낸 뒤 평소처럼 먼저 돌려보내고, 퇴장이 끝나면 쉬는 시간(또는 final) 화면이 열린다
        string seatedId = SeatedSuspectId();
        string targetId = seatedId ?? RoundState.Instance?.LockedSuspectId;

        StartCoroutine(PostRoutine(EndRoundEndpoint, "{}", label, text =>
        {
            DemoRoundResponse data = ParseJson<DemoRoundResponse>(text);
            if (data == null || !data.success)
            {
                Debug.LogWarning($"[DemoSkip] {label}: 응답을 해석하지 못했습니다. {text}");
                return;
            }

            Debug.Log($"[DemoSkip] {label}: {data.round}라운드 종료 -> {data.phase}");
            ApplyRoundResult(targetId, data);
            DismissSuspectIfPresent();
        }));
    }

    // ---------------------------------------------------------------
    // F10·F11 긴장도
    // ---------------------------------------------------------------

    private void SetTension(int tension, KeyCode key)
    {
        string label = $"{key} 긴장도 {tension}";
        if (!CanSendInterrogationRequest(label)) return;

        string seatedId = SeatedSuspectId();
        if (string.IsNullOrEmpty(seatedId))
        {
            Debug.Log($"[DemoSkip] {label}: 앉아 있는 용의자가 없어 아무것도 하지 않습니다.");
            return;
        }

        string json = JsonUtility.ToJson(new TensionPayload { suspect_id = seatedId, tension = Mathf.Clamp(tension, 0, 100) });
        StartCoroutine(PostRoutine(TensionEndpoint, json, label, text =>
        {
            DemoTensionResponse data = ParseJson<DemoTensionResponse>(text);
            if (data == null || !data.success)
            {
                Debug.LogWarning($"[DemoSkip] {label}: 응답을 해석하지 못했습니다. {text}");
                return;
            }

            Debug.Log($"[DemoSkip] {label}: {seatedId} 긴장도 {data.tension} | bpm {data.bpm}");

            // 평소 채팅 응답과 같이 심문 패널이 보이고 그 용의자가 지금 대상일 때만 심박수를 바꾼다 (ChatManager.HandleServerResponse 와 같은 조건)
            Inter_UI ui = ResolveInterrogationUI();
            if (ui != null && ui.mainPanel != null && ui.mainPanel.activeInHierarchy
                && chatManager != null && chatManager.currentSuspectId == seatedId)
            {
                ui.UpdateBPM(data.tension);
            }
        }));
    }

    // ---------------------------------------------------------------
    // 공통 판단
    // ---------------------------------------------------------------

    // 심문실 서버 요청(F8·F9 심문·F10·F11)을 보낼 수 있는지. 아니면 이유를 로그 한 줄로 남긴다
    private bool CanSendInterrogationRequest(string label)
    {
        if (requestInFlight)
        {
            Debug.Log($"[DemoSkip] {label}: 앞 요청이 진행 중이라 무시합니다.");
            return false;
        }

        GameFlowManager flow = GameFlowManager.Instance;
        GameZone zone = flow != null ? flow.Current : GameZone.None;
        // 관리자가 없거나 구역 설정이 없는 씬(None)은 심문실로 본다 (RoundBreakPanel 과 같은 판단)
        if (zone != GameZone.None && zone != GameZone.Interrogation)
        {
            Debug.Log($"[DemoSkip] {label}: 지금 구역({zone})에서는 아무것도 하지 않습니다.");
            return false;
        }

        RoundState round = RoundState.Instance;
        if (round != null && round.IsReady && round.Phase != RoundPhase.Interrogating)
        {
            Debug.Log($"[DemoSkip] {label}: 지금 단계({round.Phase})에서는 아무것도 하지 않습니다.");
            return false;
        }

        ResolveReferences();
        // 답을 기다리는 중이면 그 질문의 쓰기가 긴장도·남은 질문을 덮거나 409 로 튕긴다. 답을 받은 뒤 다시 누른다
        if (chatManager != null && chatManager.IsProcessing)
        {
            Debug.Log($"[DemoSkip] {label}: 용의자 답을 기다리는 중이라 무시합니다.");
            return false;
        }
        return true;
    }

    // 지금 심문석에 앉아 있는 용의자 ID. Inter_Manager 에 공개된 값이 없어 ChatManager 의 바인딩(착석 여부)과
    // currentSuspectId(Inter_Manager 가 심문 세션을 여는 ID, Inter_Manager.BeginInterrogationSession)로 판단한다. 없으면 null
    private string SeatedSuspectId()
    {
        ResolveReferences();
        if (chatManager == null) return null;
        if (interManager != null && !interManager.IsInterrogating) return null;

        SuspectEntrance bound = chatManager.BoundSuspect;
        if (bound == null || !bound.IsSeated) return null;
        return string.IsNullOrEmpty(chatManager.currentSuspectId) ? null : chatManager.currentSuspectId;
    }

    // 서버 결과를 평소 채팅 응답과 같은 경로로 반영한다.
    // RoundState.ApplyChatResponse: 그 용의자 남은 질문 0·잠금 해제 -> OnChanged(선택 창 회색 처리·HUD),
    // 단계가 바뀌면 OnPhaseChanged(쉬는 시간·final 화면 자동 열림), 쉬는 시간 진입이면 감정 결과를 다시 받는다
    private void ApplyRoundResult(string suspectId, DemoRoundResponse data)
    {
        RoundState round = RoundState.Instance;
        if (round != null)
        {
            round.ApplyChatResponse(suspectId, 0, true, data.round, data.phase, data.round_questions_left);
            // 라운드가 끝났으면 다섯 명의 남은 질문·감정을 서버 값으로 다시 맞춘다 (F9 는 다른 용의자도 0 이 됐다).
            // 쉬는 시간 진입이면 위 호출이 이미 요청했고, 겹치면 RoundState 가 이어서 한 번 더 받는다
            if (data.round_ended) round.Refresh();
        }
        else
        {
            Debug.LogWarning("[DemoSkip] RoundState 가 없어 라운드 표시를 갱신하지 못했습니다.");
        }

        // 심문창의 남은 질문 표시 (평소 ChatManager 가 응답마다 Inter_UI.UpdateSessionInfo 로 갱신하는 칸)
        if (!string.IsNullOrEmpty(suspectId) && chatManager != null && chatManager.currentSuspectId == suspectId)
        {
            Inter_UI ui = ResolveInterrogationUI();
            if (ui != null) ui.UpdateSessionInfo(0, 0);
        }
    }

    // 앉아 있거나 입장 중인 용의자를 평소 돌려보내기 경로(Inter_Manager.DismissSuspect)로 내보낸다. 없으면 아무것도 안 한다
    private void DismissSuspectIfPresent()
    {
        ResolveReferences();
        if (interManager == null || !interManager.IsInterrogating || !interManager.IsSuspectPresent) return;
        interManager.DismissSuspect();
    }

    private void ResolveReferences()
    {
        if (interManager == null) interManager = FindObjectOfType<Inter_Manager>();
        if (chatManager == null)
        {
            chatManager = interManager != null && interManager.chatManager != null
                ? interManager.chatManager
                : FindObjectOfType<ChatManager>();
        }
    }

    private Inter_UI ResolveInterrogationUI()
    {
        if (interManager != null && interManager.interrogationUI != null) return interManager.interrogationUI;
        if (chatManager != null && chatManager.interrogationUI != null) return chatManager.interrogationUI;
        return FindObjectOfType<Inter_UI>();
    }

    // ---------------------------------------------------------------
    // HTTP 도우미 (RoundState 와 같은 방식)
    // ---------------------------------------------------------------

    private IEnumerator PostRoutine(string endpoint, string json, string label, System.Action<string> onSuccess)
    {
        requestInFlight = true;
        string url = serverBaseUrl.TrimEnd('/') + endpoint;
        byte[] body = new System.Text.UTF8Encoding().GetBytes(json);

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = RequestTimeoutSeconds;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try { onSuccess(request.downloadHandler.text); }
                catch (System.Exception e) { Debug.LogException(e, this); }
            }
            else
            {
                string hint = request.responseCode == 404 ? " — 서버가 DEMO_MODE=1 로 떠 있는지 확인하세요" : "";
                Debug.LogWarning($"[DemoSkip] {label} 실패: {request.error} ({DescribeError(request)}){hint}");
                // 409(단계가 다름 등)면 서버 상태와 어긋났으므로 라운드를 다시 조회한다
                if (request.responseCode == 409) RoundState.Instance?.Refresh();
            }
        }

        requestInFlight = false;
    }

    private static T ParseJson<T>(string json) where T : class
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return JsonUtility.FromJson<T>(json);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[DemoSkip] JSON 해석 실패: {e.Message}");
            return null;
        }
    }

    // 실패 사유 한 줄. 본문이 JSON 이 아니면(라우트가 없을 때의 404 HTML 등) 상태 코드만 — 실패 로그를 한 줄로 두려고 따로 경고하지 않는다
    private static string DescribeError(UnityWebRequest request)
    {
        string text = request.downloadHandler != null ? request.downloadHandler.text : null;
        if (string.IsNullOrEmpty(text)) return $"HTTP {request.responseCode}";

        ErrorResponse error = null;
        try { error = JsonUtility.FromJson<ErrorResponse>(text); }
        catch (System.Exception) { }
        if (error == null || string.IsNullOrEmpty(error.code)) return $"HTTP {request.responseCode}";
        return $"HTTP {request.responseCode} {error.code}: {error.message}";
    }
}
