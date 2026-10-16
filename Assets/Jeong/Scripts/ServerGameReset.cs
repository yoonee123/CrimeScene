using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 새 게임을 시작할 때 서버 게임 상태를 비운다 (Docs/Specs/New_Game_Reset.md, UNITY-263).
/// GameRestart 와 같은 두 API 를 같은 순서로 부른다 — 용의자 5명 POST /api/reset-tension → POST /api/inventory/reset.
/// 씬은 다시 부르지 않는다(부르는 쪽이 끝난 뒤 Main_Scene 을 처음 부른다). GameRestart 는 고치지 않고 같은 순서를 여기 따로 둔다.
/// 부르는 곳: LoginSceneLoader(로그인 성공 뒤)·GuestLogin(GUEST 클릭 뒤). 에디터에서 Main_Scene 을 바로 Play 하면 불리지 않는다.
/// 서버 상태는 전역이다 — 같은 서버에서 다른 사람이 하던 게임도 비워진다 (명세 3장).
///
/// 씬에 붙이지 않는다. TryStart 가 숨은 오브젝트를 만들어 그 위에서 코루틴을 돌리고, 끝나면 지운다.
/// 부르는 쪽 오브젝트가 꺼져도(GUEST 버튼의 패널이 회원가입 화면으로 바뀌는 등) 초기화와 끝 알림이 멈추지 않게 하려는 것이다.
/// </summary>
[AddComponentMenu("")]
public class ServerGameReset : MonoBehaviour
{
    /// <summary>부르는 컴포넌트가 인스펙터에 두는 설정. 기본값은 GameRestart 와 같다</summary>
    [System.Serializable]
    public class Settings
    {
        [Tooltip("GameRestart·ChatManager·RoundState 와 같은 주소를 넣는다")]
        public string serverBaseUrl = "http://15.165.65.99:3000";

        [Tooltip("초기화할 용의자 5명. 서버 suspect_id")]
        public string[] suspectIds = { "beautiful", "director", "reporter", "screening", "swan" };
    }

    /// <summary>진행 중 안내. ⚠ 확인 필요 — 제안 문구</summary>
    public const string PreparingMessage = "새 사건을 준비하는 중…";

    /// <summary>실패했을 때 안내. 그래도 게임은 시작한다. ⚠ 확인 필요 — 제안 문구</summary>
    public const string FailedNotice = "서버 초기화에 실패해 그대로 시작합니다";

    /// <summary>실패 안내를 보이는 시간(초). ⚠ 확인 필요 — 제안값 1.5</summary>
    public const float FailedNoticeSeconds = 1.5f;

    private const string ResetTensionEndpoint = "/api/reset-tension";
    private const string InventoryResetEndpoint = "/api/inventory/reset";

    // 요청 하나의 시간 제한. GameRestart 와 같다. ⚠ 확인 필요 — 제안값 10
    private const int RequestTimeoutSeconds = 10;

    // 사건의 용의자는 5명이다 (100_game_design.md). 이 수가 아니면 인스펙터 연결이 잘못된 것으로 보고 요청을 보내지 않는다.
    private const int RequiredSuspectCount = 5;

    private const string InvalidTargetsMessage = "초기화 대상이 잘못 설정됐습니다";

    private static ServerGameReset instance;

    /// <summary>초기화가 진행 중인지 (로그인·GUEST 중 한쪽이 시작했다). 숨은 오브젝트가 지워지면 false</summary>
    public static bool IsRunning => instance != null;

    /// <summary>초기화가 시작될 때. 다른 쪽 버튼이 이걸 듣고 잠근다 (연타·중복 로드 방지)</summary>
    public static event System.Action Started;

    /// <summary>
    /// 도메인 리로드를 끈 상태(Enter Play Mode Options)에서도 정적 참조를 매 실행마다 초기화한다
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        Started = null;
    }

    // ---------------------------------------------------------------
    // 서버 DTO
    // ---------------------------------------------------------------

    [System.Serializable]
    private class ResetTensionPayload
    {
        public string suspect_id;
    }

    // /api/reset-tension 과 /api/inventory/reset 모두 success 로 성패를 알린다. 나머지 필드는 쓰지 않는다.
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

    /// <summary>
    /// 서버 초기화를 시작한다. 이미 진행 중이면 아무것도 하지 않고 false.
    /// 첫 실패에서 멈춘다(GameRestart 와 같다 — 서버가 죽었으면 시간 제한 한 번만 기다린다).
    /// </summary>
    /// <param name="settings">서버 주소·용의자. null 이거나 잘못되면 요청 없이 실패로 끝난다</param>
    /// <param name="onStatus">화면 안내 한 줄 ("새 사건을 준비하는 중… (용의자 초기화 3/5)", 실패 때 FailedNotice). null 이면 로그만</param>
    /// <param name="onFinished">끝났을 때 성공 여부. 성공이든 실패든 한 번 불린다. 실패면 failureNoticeSeconds 뒤에</param>
    /// <param name="failureNoticeSeconds">실패 안내를 보이고 기다릴 시간(초). 안내를 보일 곳이 없으면 0</param>
    public static bool TryStart(Settings settings, System.Action<string> onStatus, System.Action<bool> onFinished, float failureNoticeSeconds)
    {
        if (IsRunning)
        {
            Debug.Log("[ServerGameReset] 이미 서버 초기화가 진행 중입니다.");
            return false;
        }

        GameObject host = new GameObject("[ServerGameReset]");
        instance = host.AddComponent<ServerGameReset>();

        RaiseStarted();
        instance.StartCoroutine(instance.ResetRoutine(settings, onStatus, onFinished, failureNoticeSeconds));
        return true;
    }

    // ---------------------------------------------------------------
    // 초기화 절차
    // ---------------------------------------------------------------

    private IEnumerator ResetRoutine(Settings settings, System.Action<string> onStatus, System.Action<bool> onFinished, float failureNoticeSeconds)
    {
        Debug.Log("[ServerGameReset] 새 게임 서버 초기화 시작");
        Report(onStatus, PreparingMessage);

        string failure = HasValidTargets(settings) ? null : InvalidTargetsMessage;

        if (failure == null)
        {
            string baseUrl = settings.serverBaseUrl.Trim().TrimEnd('/');
            int total = settings.suspectIds.Length;

            for (int i = 0; i < total && failure == null; i++)
            {
                string suspectId = settings.suspectIds[i].Trim();
                Report(onStatus, $"{PreparingMessage} (용의자 초기화 {i + 1}/{total})");

                bool stepOk = false;
                string payload = JsonUtility.ToJson(new ResetTensionPayload { suspect_id = suspectId });
                yield return PostRoutine(baseUrl, ResetTensionEndpoint, payload, ok => stepOk = ok);

                // 여기서 멈춘다. 이미 초기화된 용의자는 되돌리지 않는다 (게임 안 [처음부터 다시]로 다시 비울 수 있다)
                if (!stepOk) failure = $"용의자 초기화에 실패했습니다 ({suspectId})";
            }

            if (failure == null)
            {
                Report(onStatus, $"{PreparingMessage} (증거 목록 비우는 중)");

                bool evidenceOk = false;
                yield return PostRoutine(baseUrl, InventoryResetEndpoint, "{}", ok => evidenceOk = ok);

                if (!evidenceOk) failure = "증거 목록 초기화에 실패했습니다";
            }
        }

        if (failure == null)
        {
            Debug.Log("[ServerGameReset] 새 게임 서버 초기화 완료");
        }
        else
        {
            // 그래도 시작한다 (명세 2장) — 서버가 아예 죽었으면 게임도 어차피 안 되고, 일부 실패는 [처음부터 다시]로 다시 비운다
            Debug.LogWarning($"[ServerGameReset] 서버 초기화 실패: {failure} — 그대로 시작합니다.");
            Report(onStatus, FailedNotice);
            if (failureNoticeSeconds > 0f) yield return new WaitForSecondsRealtime(failureNoticeSeconds);
        }

        Finish(onFinished, failure == null);
    }

    // 서버 주소가 http(s) 절대 주소이고, 용의자 5명이 비지 않게 채워져 있는가.
    // 한 칸이라도 비면 그 용의자만 초기화되지 않은 채 나머지가 성공해 정상 초기화처럼 보인다 (GameRestart 와 같은 기준).
    private static bool HasValidTargets(Settings settings)
    {
        if (settings == null)
        {
            Debug.LogError("[ServerGameReset] 설정이 비어 있어 초기화하지 않습니다.");
            return false;
        }

        string baseUrl = settings.serverBaseUrl != null ? settings.serverBaseUrl.Trim() : "";
        if (!System.Uri.TryCreate(baseUrl, System.UriKind.Absolute, out System.Uri uri)
            || (uri.Scheme != System.Uri.UriSchemeHttp && uri.Scheme != System.Uri.UriSchemeHttps))
        {
            Debug.LogError($"[ServerGameReset] serverBaseUrl '{settings.serverBaseUrl}' 이 http(s) 주소가 아니라 초기화하지 않습니다.");
            return false;
        }

        if (settings.suspectIds == null || settings.suspectIds.Length != RequiredSuspectCount)
        {
            int count = settings.suspectIds != null ? settings.suspectIds.Length : 0;
            Debug.LogError($"[ServerGameReset] suspectIds 가 {count}명입니다. {RequiredSuspectCount}명을 모두 넣어야 초기화합니다.");
            return false;
        }

        for (int i = 0; i < settings.suspectIds.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(settings.suspectIds[i])) continue;
            Debug.LogError($"[ServerGameReset] suspectIds[{i}] 가 비어 있어 초기화하지 않습니다.");
            return false;
        }

        return true;
    }

    private static IEnumerator PostRoutine(string baseUrl, string endpoint, string json, System.Action<bool> onDone)
    {
        string url = baseUrl + endpoint;

        using (UnityWebRequest request = CreateJsonPost(url, json))
        {
            request.timeout = RequestTimeoutSeconds;
            yield return request.SendWebRequest();

            bool ok = false;
            if (request.result == UnityWebRequest.Result.Success)
            {
                SimpleResponse data = ParseJson<SimpleResponse>(request.downloadHandler.text);
                ok = data != null && data.success;
                if (!ok) Debug.LogWarning($"[ServerGameReset] {endpoint} 응답을 해석하지 못했습니다.");
            }
            else
            {
                Debug.LogWarning($"[ServerGameReset] {endpoint} 실패: {request.error} ({DescribeError(request)})");
            }

            onDone(ok);
        }
    }

    // ---------------------------------------------------------------
    // 마무리
    // ---------------------------------------------------------------

    private void Finish(System.Action<bool> onFinished, bool ok)
    {
        // 먼저 진행 표시를 내린다 — onFinished 안에서 씬을 부르면 이 오브젝트도 곧 사라진다
        if (instance == this) instance = null;
        Destroy(gameObject);

        if (onFinished == null) return;
        try { onFinished(ok); }
        catch (System.Exception e) { Debug.LogException(e); }
    }

    private static void Report(System.Action<string> onStatus, string message)
    {
        Debug.Log($"[ServerGameReset] {message}");
        if (onStatus == null) return;
        try { onStatus(message); }
        catch (System.Exception e) { Debug.LogException(e); }
    }

    // 한 구독자가 예외를 던져도 나머지 구독자와 초기화가 막히지 않게 한다
    private static void RaiseStarted()
    {
        System.Action handlers = Started;
        if (handlers == null) return;
        foreach (System.Delegate d in handlers.GetInvocationList())
        {
            try { ((System.Action)d)(); }
            catch (System.Exception e) { Debug.LogException(e); }
        }
    }

    // ---------------------------------------------------------------
    // HTTP 도우미 (GameRestart 와 같은 모양)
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
            Debug.LogWarning($"[ServerGameReset] JSON 해석 실패: {e.Message}");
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
