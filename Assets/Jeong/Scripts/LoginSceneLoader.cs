using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 로그인 씬에서 로그인 성공을 알아채 메인 씬을 로드한다. 이 프로젝트의 유일한 씬 로드다.
/// AuthManager(Assets/Jiho)에는 성공 이벤트가 없으므로 고치지 않고 PlayerPrefs 의 AuthToken 키로 성공을 알아챈다:
/// 로그인 버튼을 누르는 순간 옛 토큰을 지우고, 그 뒤에 키가 생기면 이번 시도가 성공한 것이다.
/// 성공 뒤에는 씬을 부르기 전에 서버 게임 상태를 비운다(ServerGameReset) — 환영 문구를 읽는 시간과 함께 돌리고, 실패해도 시작한다.
/// 선행 조건: nextSceneName 이 빌드 씬 목록에 있어야 한다 (UNITY-208).
/// 명세: Docs/Specs/Game_Flow_Manager.md 5-2, Docs/Specs/New_Game_Reset.md (UNITY-263)
/// </summary>
public class LoginSceneLoader : MonoBehaviour
{
    // AuthManager 가 로그인 성공 때만 쓰는 PlayerPrefs 키
    private const string AuthTokenKey = "AuthToken";

    [Header("참조")]
    [Tooltip("AuthManager 의 로그인 버튼과 같은 버튼")]
    [SerializeField] private Button loginButton;

    [Header("동작")]
    [Tooltip("로그인 성공 뒤 로드할 씬 (빌드 씬 목록에 있어야 한다)")]
    [SerializeField] private string nextSceneName = "Main_Scene";

    [Tooltip("성공 뒤 환영 문구를 읽을 시간(초). 서버 초기화가 더 걸리면 끝날 때까지 기다린다")]
    [SerializeField] private float delayAfterSuccess = 1.0f;

    [Tooltip("이 시간(초) 안에 토큰이 안 생기면 감시를 멈춘다 (실패한 로그인)")]
    [SerializeField] private float timeout = 15f;

    [Header("새 게임 서버 초기화 (UNITY-263)")]
    [Tooltip("로그인 성공 뒤 씬을 부르기 전에 비울 서버 주소·용의자. 기본값은 GameRestart 와 같다")]
    [SerializeField] private ServerGameReset.Settings serverReset = new ServerGameReset.Settings();

    [Tooltip("선택: 초기화 진행·실패 안내를 보일 글자칸. 비우면 로그만. 환영 문구를 읽을 시간이 지난 뒤에만 쓴다")]
    [SerializeField] private TMP_Text statusText;

    // 토큰 감시 코루틴 핸들 (다시 클릭되면 멈추고 새로 시작한다)
    private Coroutine watchRoutine;

    // 성공을 알아챈 뒤에는 클릭을 무시한다 (방금 받은 토큰을 지우지 않고, 로드를 한 번만 하기 위해)
    private bool successDetected;

    // 서버 초기화를 이 컴포넌트가 시작했는지 — 자기가 일으킨 ServerGameReset.Started 를 무시하려고
    private bool preparing;

    private void Awake()
    {
        if (loginButton == null)
        {
            Debug.LogWarning("[LoginSceneLoader] loginButton 이 비어 있어 아무것도 하지 않습니다.");
            return;
        }

        loginButton.onClick.AddListener(OnLoginClicked);
        ServerGameReset.Started += OnNewGameStarted;
    }

    private void OnDestroy()
    {
        if (loginButton != null)
        {
            loginButton.onClick.RemoveListener(OnLoginClicked);
        }

        ServerGameReset.Started -= OnNewGameStarted;
    }

    private void OnLoginClicked()
    {
        // GUEST 쪽이 새 게임을 준비 중일 때도 무시한다 (중복 로드 방지)
        if (successDetected || ServerGameReset.IsRunning)
        {
            return;
        }

        // 1. 옛 토큰을 지운다. 응답은 몇 프레임 뒤에 오므로 클릭 시점에 지워도 AuthManager 와 순서가 엉키지 않는다
        PlayerPrefs.DeleteKey(AuthTokenKey);

        // 2. 감시를 처음부터 다시 시작한다
        if (watchRoutine != null)
        {
            StopCoroutine(watchRoutine);
        }

        watchRoutine = StartCoroutine(WatchForToken());
    }

    private IEnumerator WatchForToken()
    {
        float elapsed = 0f;

        while (elapsed < timeout)
        {
            if (PlayerPrefs.HasKey(AuthTokenKey) && !string.IsNullOrEmpty(PlayerPrefs.GetString(AuthTokenKey)))
            {
                successDetected = true;
                watchRoutine = null;

                // 지금처럼 로드하지 않는다. 시작하지 못할 게임이므로 서버도 비우지 않는다
                if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
                {
                    LoadNextScene();
                    yield break;
                }

                yield return PrepareNewGameAndLoad();
                yield break;
            }

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        Debug.Log($"[LoginSceneLoader] {timeout}초 안에 토큰이 생기지 않아 감시를 멈춥니다.");
        watchRoutine = null;
    }

    // 서버 초기화를 시작하고, 환영 문구를 읽을 시간과 초기화가 둘 다 끝나면 씬을 부른다 (New_Game_Reset.md 2·4장).
    // 이 컴포넌트는 꺼지지 않는 AuthManager 오브젝트에 붙어 있어 기다리기를 여기서 한다.
    private IEnumerator PrepareNewGameAndLoad()
    {
        // 진행 중 잠금 (연타·중복 로드 방지)
        preparing = true;
        loginButton.interactable = false;

        bool resetDone = false;
        bool resetOk = false;
        string status = null;

        // 실패 안내는 아래에서 환영 문구 시간이 지난 뒤에 보이므로 도우미 쪽에서는 기다리지 않는다(0초)
        bool accepted = ServerGameReset.TryStart(serverReset, line => status = line, ok =>
        {
            resetOk = ok;
            resetDone = true;
        }, 0f);

        if (!accepted)
        {
            Debug.LogWarning("[LoginSceneLoader] 다른 새 게임 준비가 진행 중이라 로드하지 않습니다.");
            yield break;
        }

        float elapsed = 0f;
        while (!resetDone || elapsed < delayAfterSuccess)
        {
            // 환영 문구를 읽을 시간이 지난 뒤에만 안내를 쓴다 (AuthManager 와 같은 글자칸이어도 환영 문구를 덮지 않게)
            if (elapsed >= delayAfterSuccess) ShowStatus(status);

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        if (!resetOk && statusText != null)
        {
            ShowStatus(ServerGameReset.FailedNotice);
            yield return new WaitForSecondsRealtime(ServerGameReset.FailedNoticeSeconds);
        }

        LoadNextScene();
    }

    // GUEST 쪽이 새 게임 준비를 시작했다 — 로그인 버튼을 잠그고 토큰 감시를 멈춘다 (중복 로드 방지)
    private void OnNewGameStarted()
    {
        if (preparing) return;

        if (loginButton != null) loginButton.interactable = false;

        if (watchRoutine != null)
        {
            StopCoroutine(watchRoutine);
            watchRoutine = null;
        }
    }

    private void ShowStatus(string line)
    {
        if (statusText == null || string.IsNullOrEmpty(line)) return;
        if (statusText.text != line) statusText.text = line;
    }

    private void LoadNextScene()
    {
        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError($"[LoginSceneLoader] '{nextSceneName}' 씬이 빌드 씬 목록에 없어 로드하지 않습니다. (File > Build Settings, UNITY-208)");
            return;
        }

        Debug.Log($"[LoginSceneLoader] 로그인 성공. '{nextSceneName}' 씬을 로드합니다.");
        SceneManager.LoadScene(nextSceneName);
    }
}
