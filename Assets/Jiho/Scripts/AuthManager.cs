//Unity의 TMP_InputField 및
//Button 컴포넌트와 연결하여 실제 비동기 HTTP 통신을 처리하는 매니저 스크립트

using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;
using TMPro;

public class AuthManager : MonoBehaviour
{
    [Header("Server Config")]
    [SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000";

    [Header("Login UI")]
    [SerializeField] private TMP_InputField loginUsernameInput;
    [SerializeField] private TMP_InputField loginPasswordInput;
    [SerializeField] private Button loginButton;
    [SerializeField] private Button goToRegisterButton;
    [SerializeField] private Button goToFindAccountButton;

    [Header("Register UI")]
    [SerializeField] private TMP_InputField regUsernameInput;
    [SerializeField] private TMP_InputField regPasswordInput;
    [SerializeField] private TMP_InputField regNicknameInput;
    [SerializeField] private TMP_InputField regRealNameInput;
    [SerializeField] private TMP_InputField regPhoneNumberInput;
    [SerializeField] private Button registerButton;
    [SerializeField] private Button registerBackTextButton;

    [Header("Find Account UI - Tab Buttons")]
    [SerializeField] private Button switchToFindIdTabButton;
    [SerializeField] private Button switchToResetPasswordTabButton;

    [Header("Find Account UI - Inputs & Buttons")]
    [SerializeField] private TMP_InputField findIdRealNameInput;
    [SerializeField] private TMP_InputField findIdPhoneInput;
    [SerializeField] private Button findIdButton;

    [SerializeField] private TMP_InputField resetPasswordUsernameInput;
    [SerializeField] private TMP_InputField resetPasswordRealNameInput;
    [SerializeField] private TMP_InputField resetPasswordPhoneInput;
    [SerializeField] private TMP_InputField resetPasswordNewPassInput;
    [SerializeField] private Button resetPasswordButton;

    [SerializeField] private Button findAccountBackTextButton;

    [Header("Status UI")]
    [SerializeField] private TextMeshProUGUI statusText;

    [Header("UI Panels")]
    public GameObject loginPanel;
    public GameObject registerPanel;
    public GameObject findAccountPanel;

    [Header("Find Account Sub Panels")]
    [SerializeField] private GameObject findIdSubPanel;
    [SerializeField] private GameObject resetPasswordSubPanel;

    // [추가] 상태 텍스트 자동 삭제용 코루틴 참조 변수
    private Coroutine clearStatusCoroutine;

    private void Start()
    {
        if (loginButton != null) loginButton.onClick.AddListener(OnLoginButtonClicked);
        if (registerButton != null) registerButton.onClick.AddListener(OnRegisterButtonClicked);

        if (findIdButton != null) findIdButton.onClick.AddListener(OnFindIdButtonClicked);
        if (resetPasswordButton != null) resetPasswordButton.onClick.AddListener(OnResetPasswordButtonClicked);

        if (goToRegisterButton != null) goToRegisterButton.onClick.AddListener(ShowRegisterPanel);
        if (goToFindAccountButton != null) goToFindAccountButton.onClick.AddListener(ShowFindAccountPanel);

        if (registerBackTextButton != null) registerBackTextButton.onClick.AddListener(ShowLoginPanel);
        if (findAccountBackTextButton != null) findAccountBackTextButton.onClick.AddListener(ShowLoginPanel);

        if (switchToFindIdTabButton != null) switchToFindIdTabButton.onClick.AddListener(ShowFindIdTab);
        if (switchToResetPasswordTabButton != null) switchToResetPasswordTabButton.onClick.AddListener(ShowResetPasswordTab);

        // 시작 시 로그인 패널 첫 번째 칸 포커스
        FocusInputField(loginUsernameInput);
    }

    // [추가] Tab 키 입력 처리 (Next / Previous Selectable 탐색)
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            EventSystem system = EventSystem.current;
            if (system == null) return;

            GameObject currentSelected = system.currentSelectedGameObject;

            if (currentSelected != null)
            {
                Selectable currentSelectable = currentSelected.GetComponent<Selectable>();

                if (currentSelectable != null)
                {
                    Selectable nextSelectable = null;

                    // Shift + Tab: 이전 UI (Up)
                    if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                    {
                        nextSelectable = currentSelectable.FindSelectableOnUp();
                    }
                    // Tab: 다음 UI (Down)
                    else
                    {
                        nextSelectable = currentSelectable.FindSelectableOnDown();
                    }

                    if (nextSelectable != null)
                    {
                        nextSelectable.Select();
                    }
                }
            }
        }
    }

    // [추가] 입력 칸 포커스 지정 헬퍼 메서드
    private void FocusInputField(TMP_InputField inputField)
    {
        if (inputField != null)
        {
            inputField.Select();
            inputField.ActivateInputField();
        }
    }

    // [1] 회원가입 버튼 클릭 이벤트
    public void OnRegisterButtonClicked()
    {
        RegisterRequest requestData = new RegisterRequest
        {
            username = regUsernameInput.text,
            password = regPasswordInput.text,
            nickname = regNicknameInput.text,
            real_name = regRealNameInput.text,
            phone_number = regPhoneNumberInput.text
        };

        StartCoroutine(SendRegisterRequest(requestData));
    }

    // [2] 로그인 버튼 클릭 이벤트
    public void OnLoginButtonClicked()
    {
        LoginRequest requestData = new LoginRequest
        {
            username = loginUsernameInput.text,
            password = loginPasswordInput.text
        };

        StartCoroutine(SendLoginRequest(requestData));
    }

    // [3] 아이디 찾기 버튼 클릭 이벤트
    public void OnFindIdButtonClicked()
    {
        FindIdRequest requestData = new FindIdRequest
        {
            real_name = findIdRealNameInput.text,
            phone_number = findIdPhoneInput.text
        };

        StartCoroutine(SendFindIdRequest(requestData));
    }

    // [4] 비밀번호 재설정 버튼 클릭 이벤트
    public void OnResetPasswordButtonClicked()
    {
        ResetPasswordRequest requestData = new ResetPasswordRequest
        {
            username = resetPasswordUsernameInput.text,
            real_name = resetPasswordRealNameInput.text,
            phone_number = resetPasswordPhoneInput.text,
            new_password = resetPasswordNewPassInput.text
        };

        StartCoroutine(SendResetPasswordRequest(requestData));
    }

    // 회원가입 코루틴
    private IEnumerator SendRegisterRequest(RegisterRequest data)
    {
        string url = $"{serverBaseUrl}/api/auth/register";
        string json = JsonUtility.ToJson(data);

        using (UnityWebRequest www = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            yield return www.SendWebRequest();

            string responseText = www.downloadHandler.text;

            if (www.result == UnityWebRequest.Result.Success)
            {
                AuthResponse res = JsonUtility.FromJson<AuthResponse>(responseText);
                SetStatusText(res.message, false);
            }
            else
            {
                AuthResponse errRes = JsonUtility.FromJson<AuthResponse>(responseText);
                string errMsg = errRes != null ? errRes.message : "회원가입 실패";
                SetStatusText(errMsg, true);
            }
        }
    }

    // 로그인 코루틴
    private IEnumerator SendLoginRequest(LoginRequest data)
    {
        string url = $"{serverBaseUrl}/api/auth/login";
        string json = JsonUtility.ToJson(data);

        using (UnityWebRequest www = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            yield return www.SendWebRequest();

            string responseText = www.downloadHandler.text;

            if (www.result == UnityWebRequest.Result.Success)
            {
                AuthResponse res = JsonUtility.FromJson<AuthResponse>(responseText);

                PlayerPrefs.SetString("AuthToken", res.token);
                PlayerPrefs.SetString("UserNickname", res.user.nickname);
                PlayerPrefs.Save();

                SetStatusText($"반갑습니다, {res.user.nickname}님!", false);
            }
            else
            {
                AuthResponse errRes = JsonUtility.FromJson<AuthResponse>(responseText);
                string errMsg = errRes != null ? errRes.message : "로그인 실패";
                SetStatusText(errMsg, true);
            }
        }
    }

    // 아이디 찾기 코루틴
    private IEnumerator SendFindIdRequest(FindIdRequest data)
    {
        string url = $"{serverBaseUrl}/api/auth/find-id";
        string json = JsonUtility.ToJson(data);

        using (UnityWebRequest www = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            yield return www.SendWebRequest();

            string responseText = www.downloadHandler.text;

            if (www.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    FindIdResponse res = JsonUtility.FromJson<FindIdResponse>(responseText);
                    SetStatusText($"찾으시는 아이디는 [{res.username}] 입니다.", false);
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"JSON Parsing Error: {ex.Message}");
                    SetStatusText("응답 데이터 해석 실패", true);
                }
            }
            else
            {
                try
                {
                    FindIdResponse errRes = JsonUtility.FromJson<FindIdResponse>(responseText);
                    string errMsg = (errRes != null && !string.IsNullOrEmpty(errRes.message))
                                    ? errRes.message
                                    : "아이디 찾기 실패";
                    SetStatusText(errMsg, true);
                }
                catch
                {
                    SetStatusText("일치하는 계정 정보를 찾을 수 없습니다.", true);
                }
            }
        }
    }

    // 비밀번호 재설정 코루틴
    private IEnumerator SendResetPasswordRequest(ResetPasswordRequest data)
    {
        string url = $"{serverBaseUrl}/api/auth/reset-password";
        string json = JsonUtility.ToJson(data);

        using (UnityWebRequest www = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            yield return www.SendWebRequest();

            string responseText = www.downloadHandler.text;

            if (www.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    ResetPasswordResponse res = JsonUtility.FromJson<ResetPasswordResponse>(responseText);
                    SetStatusText(res.message, false);
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"JSON Parsing Error: {ex.Message}");
                    SetStatusText("응답 데이터 해석 실패", true);
                }
            }
            else
            {
                try
                {
                    ResetPasswordResponse errRes = JsonUtility.FromJson<ResetPasswordResponse>(responseText);
                    string errMsg = (errRes != null && !string.IsNullOrEmpty(errRes.message))
                                    ? errRes.message
                                    : "비밀번호 변경 실패";
                    SetStatusText(errMsg, true);
                }
                catch
                {
                    SetStatusText("일치하는 계정 정보를 찾을 수 없거나 변경에 실패했습니다.", true);
                }
            }
        }
    }

    // [수정] 상태 텍스트 출력 및 4초 자동 삭제 타이머 동작
    private void SetStatusText(string message, bool isError)
    {
        if (statusText != null)
        {
            // 이미 실행 중인 초기화 타이머가 있다면 취소
            if (clearStatusCoroutine != null)
            {
                StopCoroutine(clearStatusCoroutine);
            }

            statusText.text = message;
            statusText.color = isError ? Color.red : Color.green;

            // 4초 후 상태 텍스트를 지우는 코루틴 실행
            clearStatusCoroutine = StartCoroutine(ClearStatusTextAfterDelay(4.0f));
        }
    }

    // [추가] 상태 텍스트 즉시 초기화 메서드
    public void ClearStatusText()
    {
        if (clearStatusCoroutine != null)
        {
            StopCoroutine(clearStatusCoroutine);
            clearStatusCoroutine = null;
        }

        if (statusText != null)
        {
            statusText.text = "";
        }
    }

    // [추가] 지정된 시간(초) 후 상태 텍스트를 클리어하는 코루틴
    private IEnumerator ClearStatusTextAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (statusText != null)
        {
            statusText.text = "";
        }
        clearStatusCoroutine = null;
    }

    public void ShowLoginPanel()
    {
        ClearStatusText(); // 패널 이동 시 텍스트 즉시 삭제
        SetPanelActive(true, false, false);
        FocusInputField(loginUsernameInput); // 로그인 창 첫 번째 칸 포커스
    }

    public void ShowRegisterPanel()
    {
        ClearStatusText(); // 패널 이동 시 텍스트 즉시 삭제
        SetPanelActive(false, true, false);
        FocusInputField(regUsernameInput); // 회원가입 창 첫 번째 칸 포커스
    }

    public void ShowFindAccountPanel()
    {
        ClearStatusText(); // 패널 이동 시 텍스트 즉시 삭제
        SetPanelActive(false, false, true);
        ShowFindIdTab();
    }

    public void ShowFindIdTab()
    {
        ClearStatusText(); // 탭 이동 시 텍스트 즉시 삭제
        if (findIdSubPanel != null) findIdSubPanel.SetActive(true);
        if (resetPasswordSubPanel != null) resetPasswordSubPanel.SetActive(false);
        FocusInputField(findIdRealNameInput); // 아이디 찾기 첫 번째 칸 포커스
    }

    public void ShowResetPasswordTab()
    {
        ClearStatusText(); // 탭 이동 시 텍스트 즉시 삭제
        if (findIdSubPanel != null) findIdSubPanel.SetActive(false);
        if (resetPasswordSubPanel != null) resetPasswordSubPanel.SetActive(true);
        FocusInputField(resetPasswordUsernameInput); // 비밀번호 재설정 첫 번째 칸 포커스
    }

    private void SetPanelActive(bool login, bool register, bool find)
    {
        if (loginPanel != null) loginPanel.SetActive(login);
        if (registerPanel != null) registerPanel.SetActive(register);
        if (findAccountPanel != null) findAccountPanel.SetActive(find);
    }
}