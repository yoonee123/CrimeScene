using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

/// <summary>
/// 처음부터 다시 하기 — 심문·증거 전체 초기화 (Docs/Specs/Game_Restart_Button.md 3장).
/// 용의자 5명을 차례로 POST /api/reset-tension 으로 되돌리고(질문·증거·긴장도·대화·비밀·라운드·지목),
/// 이어서 POST /api/inventory/reset 으로 현장에서 주운 증거 목록을 비운 다음, 활성 씬을 다시 불러
/// 흩어져 있는 클라이언트 캐시(RoundState·EvidenceState·ChatManager 기록·수첩 탭)까지 한 번에 초기 상태로 만든다.
/// 서버는 바꾸지 않는다 — 기존 두 API 만 쓴다. 확인 절차는 UI(RoundBreakPanel 4장)가 맡고 여기서는 부르면 바로 실행한다.
/// 씬에 1개. 상시 오브젝트(GameManager 자식, RoundState 옆)에 붙인다.
/// </summary>
public class GameRestart : MonoBehaviour
{
    [Header("서버")]
    [Tooltip("ChatManager·RoundState 와 같은 주소를 넣는다")]
    [SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000";
    [Tooltip("초기화할 용의자 5명. 서버 suspect_id")]
    [SerializeField] private string[] suspectIds = { "beautiful", "director", "reporter", "screening", "swan" };

    [Header("동작")]
    [Tooltip("전부 성공하면 활성 씬을 다시 불러 클라이언트 캐시까지 되돌린다")]
    [SerializeField] private bool reloadSceneOnSuccess = true;

    private const string ResetTensionEndpoint = "/api/reset-tension";
    private const string InventoryResetEndpoint = "/api/inventory/reset";
    private const int RequestTimeoutSeconds = 10;

    private const string EvidenceStepMessage = "증거 목록 비우는 중";
    private const string ReloadStepMessage = "새로 시작하는 중…";
    private const string InvalidTargetsMessage = "초기화 대상이 잘못 설정됐습니다";

    // 사건의 용의자는 5명이다 (100_game_design.md). 이 수가 아니면 인스펙터 연결이 잘못된 것으로 보고 시작하지 않는다.
    private const int RequiredSuspectCount = 5;

    /// <summary>초기화가 진행 중인지. 진행 중에는 RestartGame 을 다시 불러도 무시한다</summary>
    public bool IsRunning { get; private set; }

    /// <summary>실패로 끝났을 때 멈춘 단계. 성공하면 빈 문자열</summary>
    public string LastError { get; private set; } = "";

    /// <summary>진행 상황 한 줄 ("용의자 초기화 3/5" 등)</summary>
    public event System.Action<string> OnProgress;

    /// <summary>끝났을 때 성공 여부. 성공이면 이 직후 씬이 다시 불린다(reloadSceneOnSuccess)</summary>
    public event System.Action<bool> OnFinished;

    private Coroutine restartRoutine;

    // ---------------------------------------------------------------
    // 서버 DTO
    // ---------------------------------------------------------------

    [System.Serializable]
    private class ResetTensionPayload
    {
        public string suspect_id;
    }

    // /api/reset-tension 과 /api/inventory/reset 모두 success 로 성패를 알린다.
    // 나머지 필드(tensions·acquired_item_ids)는 씬을 다시 부르므로 쓰지 않는다.
    [System.Serializable]
    private class SimpleResponse
    {
        public bool success;
        public string message;
    }

    [System.Serializable]
    private class ErrorResponse
    {
        public string code;
        public string message;
    }

    // ---------------------------------------------------------------
    // 공개 API
    // ---------------------------------------------------------------

    /// <summary>확인 없이 바로 전체 초기화를 시작한다 (확인 화면은 UI 가 맡는다)</summary>
    public void RestartGame()
    {
        if (IsRunning)
        {
            Debug.Log("[GameRestart] 이미 초기화가 진행 중입니다.");
            return;
        }
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("[GameRestart] 비활성 상태라 초기화를 시작할 수 없습니다.");
            Fail("초기화를 시작하지 못했습니다");
            return;
        }

        if (!HasValidTargets())
        {
            // 부분 초기화가 성공으로 보이지 않게 시작 전에 끝낸다 (2026-09-23 S3 F2)
            Fail(InvalidTargetsMessage);
            return;
        }

        IsRunning = true;
        LastError = "";
        restartRoutine = StartCoroutine(RestartRoutine());
    }

    // 인스펙터 suspectIds 가 5명으로 비지 않게 채워져 있는가.
    // 한 칸이라도 비면 그 용의자만 초기화되지 않은 채 나머지가 성공해 정상 초기화처럼 보인다.
    private bool HasValidTargets()
    {
        if (suspectIds == null || suspectIds.Length != RequiredSuspectCount)
        {
            int count = suspectIds != null ? suspectIds.Length : 0;
            Debug.LogError($"[GameRestart] suspectIds 가 {count}명입니다. {RequiredSuspectCount}명을 모두 연결해야 초기화합니다.", this);
            return false;
        }

        for (int i = 0; i < suspectIds.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(suspectIds[i])) continue;
            Debug.LogError($"[GameRestart] suspectIds[{i}] 가 비어 있어 초기화를 시작하지 않습니다.", this);
            return false;
        }

        return true;
    }

    private void OnDisable()
    {
        // 구역 전환 등으로 꺼지면 코루틴이 멈춘다. IsRunning 이 남으면 UI 잠금이 풀리지 않으므로 실패로 끝낸다.
        if (!IsRunning) return;
        restartRoutine = null;
        Debug.LogWarning("[GameRestart] 초기화 도중 컴포넌트가 꺼져 중단합니다.");
        Fail("초기화가 중단되었습니다");
    }

    // ---------------------------------------------------------------
    // 초기화 절차
    // ---------------------------------------------------------------

    private IEnumerator RestartRoutine()
    {
        Debug.Log("[GameRestart] 전체 초기화 시작");

        // HasValidTargets() 를 통과한 배열이므로 total 은 실제 초기화할 대상 수와 같다.
        int total = suspectIds.Length;
        for (int i = 0; i < total; i++)
        {
            string suspectId = suspectIds[i];
            if (string.IsNullOrWhiteSpace(suspectId))
            {
                // 생길 수 없는 경우다(플레이 중 인스펙터를 고치면 가능). 건너뛰면 부분 초기화가 성공으로 보이므로 멈춘다.
                // 서버는 빈 suspect_id 를 400 SUSPECT_ID_REQUIRED 로 거절한다 (Server/index.js:446, 206_server.md 2-4).
                Fail(InvalidTargetsMessage);
                yield break;
            }

            Report($"용의자 초기화 {i + 1}/{total}");

            bool stepOk = false;
            string payload = JsonUtility.ToJson(new ResetTensionPayload { suspect_id = suspectId.Trim() });
            yield return PostRoutine(ResetTensionEndpoint, payload, ok => stepOk = ok);

            if (!stepOk)
            {
                // 여기서 멈춘다. 이미 초기화된 용의자는 되돌리지 않는다 (다시 누르면 된다)
                Fail($"용의자 초기화에 실패했습니다 ({suspectId})");
                yield break;
            }
        }

        Report(EvidenceStepMessage);

        bool evidenceOk = false;
        yield return PostRoutine(InventoryResetEndpoint, "{}", ok => evidenceOk = ok);

        if (!evidenceOk)
        {
            Fail("증거 목록 초기화에 실패했습니다");
            yield break;
        }

        Report(ReloadStepMessage);
        Succeed();
    }

    private IEnumerator PostRoutine(string endpoint, string json, System.Action<bool> onDone)
    {
        string url = serverBaseUrl.TrimEnd('/') + endpoint;

        using (UnityWebRequest request = CreateJsonPost(url, json))
        {
            request.timeout = RequestTimeoutSeconds;
            yield return request.SendWebRequest();

            bool ok = false;
            if (request.result == UnityWebRequest.Result.Success)
            {
                SimpleResponse data = ParseJson<SimpleResponse>(request.downloadHandler.text);
                ok = data != null && data.success;
                if (!ok) Debug.LogWarning($"[GameRestart] {endpoint} 응답을 해석하지 못했습니다.");
            }
            else
            {
                Debug.LogWarning($"[GameRestart] {endpoint} 실패: {request.error} ({DescribeError(request)})");
            }

            onDone(ok);
        }
    }

    // ---------------------------------------------------------------
    // 마무리
    // ---------------------------------------------------------------

    private void Succeed()
    {
        restartRoutine = null;
        IsRunning = false;
        LastError = "";
        Debug.Log("[GameRestart] 전체 초기화 완료");
        RaiseFinished(true);

        if (!reloadSceneOnSuccess)
        {
            // 씬을 다시 부르지 않는 설정이면 최소한 서버 정본을 다시 받아 둔다 (말풍선·수첩 등 나머지 캐시는 남는다)
            RoundState.Instance?.Refresh();
            EvidenceState.Instance?.Refresh();
            return;
        }

        // 씬을 다시 부르기 전에 커서·조작 잠금이 남지 않게 푼다
        UIFocus.ReleaseAll();

        Scene active = SceneManager.GetActiveScene();
        if (active.buildIndex >= 0)
        {
            SceneManager.LoadScene(active.buildIndex);
        }
        else
        {
            // Build Settings 에 없는 씬(에디터에서 직접 연 씬)은 이름으로 부른다
            Debug.LogWarning($"[GameRestart] '{active.name}' 이 Build Settings 에 없어 이름으로 다시 부릅니다.");
            SceneManager.LoadScene(active.name);
        }
    }

    private void Fail(string message)
    {
        restartRoutine = null;
        IsRunning = false;
        LastError = message ?? "";
        Debug.LogWarning($"[GameRestart] 초기화 중단: {LastError}");
        Report(LastError);
        RaiseFinished(false);
    }

    private void Report(string message)
    {
        Debug.Log($"[GameRestart] {message}");

        System.Action<string> handlers = OnProgress;
        if (handlers == null) return;
        foreach (System.Delegate d in handlers.GetInvocationList())
        {
            try { ((System.Action<string>)d)(message); }
            catch (System.Exception e) { Debug.LogException(e, this); }
        }
    }

    // 한 구독자가 예외를 던져도 나머지 구독자와 씬 재로드가 막히지 않게 한다
    private void RaiseFinished(bool ok)
    {
        System.Action<bool> handlers = OnFinished;
        if (handlers == null) return;
        foreach (System.Delegate d in handlers.GetInvocationList())
        {
            try { ((System.Action<bool>)d)(ok); }
            catch (System.Exception e) { Debug.LogException(e, this); }
        }
    }

    // ---------------------------------------------------------------
    // HTTP 도우미
    // ---------------------------------------------------------------

    private static UnityWebRequest CreateJsonPost(string url, string json)
    {
        byte[] body = new System.Text.UTF8Encoding().GetBytes(json);
        UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(body);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        return request;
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
            Debug.LogWarning($"[GameRestart] JSON 해석 실패: {e.Message}");
            return null;
        }
    }

    // 4xx 본문의 code·message 를 로그용으로 뽑는다 (206_server.md 2-5)
    private static string DescribeError(UnityWebRequest request)
    {
        string text = request.downloadHandler != null ? request.downloadHandler.text : null;
        if (string.IsNullOrEmpty(text)) return $"HTTP {request.responseCode}";
        ErrorResponse error = ParseJson<ErrorResponse>(text);
        if (error == null || string.IsNullOrEmpty(error.code)) return $"HTTP {request.responseCode}";
        return $"HTTP {request.responseCode} {error.code}: {error.message}";
    }
}
