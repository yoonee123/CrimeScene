using UnityEngine;
using UnityEngine.UI;
using TMPro; // TextMeshPro 사용을 위해 필요

[RequireComponent(typeof(TMP_InputField))]
public class InputFieldEnterSubmit : MonoBehaviour
{
    [Header("연결할 전송 버튼")]
    public Button sendButton;

    private TMP_InputField inputField;

    private void Awake()
    {
        inputField = GetComponent<TMP_InputField>();
    }

    private void Start()
    {
        if (inputField != null)
        {
            // TextMeshPro의 엔터 키(Submit) 이벤트 연결
            inputField.onSubmit.AddListener((text) =>
            {
                // 빈 문자열이 아닐 때만 전송
                if (!string.IsNullOrEmpty(text.Trim()) && sendButton != null)
                {
                    sendButton.onClick.Invoke(); // 전송 버튼 클릭 효과 실행!

                    // 전송 후 바로 다음 타자를 칠 수 있게 포커스 유지
                    inputField.ActivateInputField();
                }
            });
        }
    }
}