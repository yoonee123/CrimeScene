using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class NotebookManager : MonoBehaviour
{
    [Header("탭 설정 (페이지들)")]
    public GameObject[] tabPages;

    [Header("탭 버튼")]
    public Button[] tabButtons;

    [Header("수첩 전체 오브젝트")]
    public GameObject notebookPanel;

    [Header("메모 입력창")]
    public TMP_InputField memoInput;

    private const string MEMO_KEY = "NotebookMemo";

    void Start()
    {
        // 1. 메모 불러오기
        if (memoInput != null)
        {
            memoInput.text = PlayerPrefs.GetString(MEMO_KEY, "");
            memoInput.onValueChanged.AddListener((text) =>
            {
                PlayerPrefs.SetString(MEMO_KEY, text);
                PlayerPrefs.Save();
            });
        }

        // 2. 버튼 설정
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int index = i;
            if (tabButtons[i] != null)
            {
                // UI가 버튼 상태에 따라 색상을 바꾸지 못하도록 고정
                tabButtons[i].transition = Selectable.Transition.None;
                tabButtons[i].onClick.AddListener(() => SwitchTab(index));
            }
        }

        SwitchTab(0);
    }

    public void SwitchTab(int index)
    {
        if (index < 0 || index >= tabPages.Length) return;

        // 페이지 활성화
        for (int i = 0; i < tabPages.Length; i++)
        {
            if (tabPages[i] != null) tabPages[i].SetActive(i == index);
        }

        // 텍스트 명도 조절
        for (int i = 0; i < tabButtons.Length; i++)
        {
            if (tabButtons[i] == null) continue;

            TMP_Text btnText = tabButtons[i].GetComponentInChildren<TMP_Text>();
            if (btnText != null)
            {
                // 선택된 것은 불투명(255), 나머지는 반투명(100)
                byte alphaValue = (i == index) ? (byte)255 : (byte)100;
                
                // TextMeshPro의 FaceColor를 직접 수정하여 렌더링 깨짐 방지
                Color32 color = btnText.faceColor;
                color.a = alphaValue;
                btnText.faceColor = color;
            }
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (notebookPanel != null) notebookPanel.SetActive(!notebookPanel.activeSelf);
        }
    }
}