using UnityEngine;
using UnityEngine.UI;
using TMPro; // TMP 인풋필드를 쓰신다면 필수!

public class Inter_UI : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject mainPanel;      // 스크롤뷰와 인풋레이아웃이 담긴 부모 패널
    public Slider tensionSlider;      // 긴장도 표시용 슬라이더

    [Header("Input Control")]
    public TMP_InputField chatInputField; // 수사관이 타이핑할 인풋필드

    void Start()
    {
        // 게임 시작 시에는 심문 UI를 확실하게 꺼둡니다.
        HideUI();
    }

    // 🎯 심문 연출이 끝났을 때 매니저가 호출할 함수
    public void ShowUI(float initialTension)
    {
        mainPanel.SetActive(true);
        tensionSlider.gameObject.SetActive(true);

        // 서버에서 관리하는 기본 긴장도 값(예: 10)으로 슬라이더 초기화
        tensionSlider.value = initialTension;

        // 🖱️ 1인칭 게임 특성상 마우스를 화면에 가둬뒀을 확률이 높으므로, 커서를 해제해 줍니다.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // ⌨️ UI가 뜨자마자 플레이어가 마우스 클릭 없이 바로 키보드를 칠 수 있게 포커싱을 줍니다.
        if (chatInputField != null)
        {
            chatInputField.ActivateInputField();
        }
    }

    // 심문이 완전히 종료되거나 용의자가 체포되었을 때 꺼줄 함수
    public void HideUI()
    {
        mainPanel.SetActive(false);
        tensionSlider.gameObject.SetActive(false);

        // 다시 인게임 1인칭 시점으로 돌리기 위해 커서 숨김
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // 📈 나중에 서버 통신 결과로 텐션 값이 바뀔 때마다 슬라이더를 밀어줄 함수
    public void UpdateTensionSlider(float targetTension)
    {
        // 0~100 스케일링 (슬라이더의 Min: 0, Max: 100 확인 필수!)
        tensionSlider.value = targetTension; 
    }
}