using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 로그인 씬에서 로그인 성공을 알아채 메인 씬을 로드한다. 이 프로젝트의 유일한 씬 로드다.
/// AuthManager(Assets/Jiho)에는 성공 이벤트가 없으므로 고치지 않고 PlayerPrefs 의 AuthToken 키로 성공을 알아챈다:
/// 로그인 버튼을 누르는 순간 옛 토큰을 지우고, 그 뒤에 키가 생기면 이번 시도가 성공한 것이다.
/// 선행 조건: nextSceneName 이 빌드 씬 목록에 있어야 한다 (UNITY-208).
/// 명세: Docs/Specs/Game_Flow_Manager.md 5-2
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

    [Tooltip("성공 뒤 환영 문구를 읽을 시간(초)")]
    [SerializeField] private float delayAfterSuccess = 1.0f;

    [Tooltip("이 시간(초) 안에 토큰이 안 생기면 감시를 멈춘다 (실패한 로그인)")]
    [SerializeField] private float timeout = 15f;

    // 토큰 감시 코루틴 핸들 (다시 클릭되면 멈추고 새로 시작한다)
    private Coroutine watchRoutine;

    // 성공을 알아챈 뒤에는 클릭을 무시한다 (방금 받은 토큰을 지우지 않고, 로드를 한 번만 하기 위해)
    private bool successDetected;

    private void Awake()
    {
        if (loginButton == null)
        {
            Debug.LogWarning("[LoginSceneLoader] loginButton 이 비어 있어 아무것도 하지 않습니다.");
            return;
        }

        loginButton.onClick.AddListener(OnLoginClicked);
    }

    private void OnDestroy()
    {
        if (loginButton != null)
        {
            loginButton.onClick.RemoveListener(OnLoginClicked);
        }
    }

    private void OnLoginClicked()
    {
        if (successDetected)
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
                yield return new WaitForSecondsRealtime(delayAfterSuccess);
                LoadNextScene();
                watchRoutine = null;
                yield break;
            }

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        Debug.Log($"[LoginSceneLoader] {timeout}초 안에 토큰이 생기지 않아 감시를 멈춥니다.");
        watchRoutine = null;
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
