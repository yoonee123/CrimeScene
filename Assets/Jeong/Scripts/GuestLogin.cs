using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 로그인 화면의 GUEST 로그인 버튼. 누르면 계정 없이 바로 다음 씬(Main_Scene)을 불러온다.
/// 서버의 게임 API 는 인증이 없으므로(Docs/206_server.md) 로그인하지 않아도 게임이 돈다.
/// 게스트 표시: PlayerPrefs 의 UserNickname 에 guestNickname 을 넣고 AuthToken 은 지운다 — 이전 로그인 흔적이 남아 다른 계정으로 보이지 않게.
/// 두 키를 쓰는 곳은 AuthManager(로그인 성공 때 둘 다 쓴다)·LoginSceneLoader(AuthToken 으로 성공을 알아챈다)뿐이다.
/// 버튼 이벤트는 이 스크립트가 Awake 에서 붙인다 (인스펙터 OnClick 에 따로 넣지 않는다).
/// 명세: Docs/Specs/Login_Reference.md 4-1
/// </summary>
public class GuestLogin : MonoBehaviour
{
    // AuthManager 가 로그인 성공 때 쓰는 PlayerPrefs 키
    private const string AuthTokenKey = "AuthToken";
    private const string UserNicknameKey = "UserNickname";

    [Header("참조")]
    [Tooltip("GUEST 로그인 버튼. 비우면 같은 오브젝트의 Button")]
    [SerializeField] private Button button;

    [Header("동작")]
    [Tooltip("불러올 씬 (LoginSceneLoader 와 같은 이름, 빌드 씬 목록에 있어야 한다)")]
    [SerializeField] private string nextSceneName = "Main_Scene";

    [Tooltip("⚠ 확인 필요(제안 \"GUEST\"): 게스트로 들어갈 때 UserNickname 에 넣는 이름")]
    [SerializeField] private string guestNickname = "GUEST";

    // 한 번 눌린 뒤에는 무시한다 (씬 로드를 한 번만 하기 위해)
    private bool started;

    private void Awake()
    {
        if (button == null) button = GetComponent<Button>();

        if (button == null)
        {
            Debug.LogWarning("[GuestLogin] button 이 비어 있고 같은 오브젝트에 Button 도 없어 아무것도 하지 않습니다.", this);
            return;
        }

        button.onClick.AddListener(OnGuestClicked);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnGuestClicked);
    }

    private void OnGuestClicked()
    {
        if (started) return;

        // 씬을 못 불러오면 PlayerPrefs 도 건드리지 않는다 (지금 로그인 상태를 그대로 둔다)
        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError($"[GuestLogin] '{nextSceneName}' 씬이 빌드 씬 목록에 없어 로드하지 않습니다. (File > Build Settings, UNITY-208)", this);
            return;
        }

        // 1. 연타 방지 — 버튼을 잠근다
        started = true;
        button.interactable = false;

        // 2. 게스트 표시 — 옛 토큰을 지우고 닉네임을 게스트로
        PlayerPrefs.DeleteKey(AuthTokenKey);
        PlayerPrefs.SetString(UserNicknameKey, guestNickname);
        PlayerPrefs.Save();

        // 3. 계정 없이 바로 다음 씬
        Debug.Log($"[GuestLogin] 게스트로 '{nextSceneName}' 씬을 로드합니다.");
        SceneManager.LoadScene(nextSceneName);
    }
}
