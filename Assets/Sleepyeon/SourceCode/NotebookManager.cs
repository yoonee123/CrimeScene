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
    
    [Header("각 탭별 메모 입력창 (탭 순서대로 등록해주세요)")]
    public TMP_InputField[] memoInputs;

    [Header("사운드 설정")]
    public AudioSource audioSource;
    public AudioClip notebookCloseClip; // 수첩(팝업) 닫힐 때 날 소리

    private const string MEMO_KEY_PREFIX = "NotebookMemo_Tab_";

    void Start()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        // 1. 모든 탭의 저장된 메모 불러오기
        LoadAllMemos();

        // 2. 모든 입력창에 값이 바뀔 때마다 즉시 개별 저장 리스너 등록
        for (int i = 0; i < memoInputs.Length; i++)
        {
            int index = i;
            if (memoInputs[i] != null)
            {
                memoInputs[i].onValueChanged.AddListener((text) =>
                {
                    SaveMemoNow(index, text);
                });
            }
        }

        // 3. 탭 버튼 설정
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int index = i;
            if (tabButtons[i] != null)
            {
                tabButtons[i].transition = Selectable.Transition.None;
                tabButtons[i].onClick.AddListener(() => SwitchTab(index));
            }
        }
        SwitchTab(0);
    }

    // 모든 탭의 메모를 불러옴
    private void LoadAllMemos()
    {
        for (int i = 0; i < memoInputs.Length; i++)
        {
            if (memoInputs[i] != null)
            {
                string savedText = PlayerPrefs.GetString(MEMO_KEY_PREFIX + i, "");
                memoInputs[i].text = savedText;
            }
        }
    }

    // 특정 탭의 메모를 즉시 저장
    private void SaveMemoNow(int index, string text)
    {
        string textToSave = text;
        // 한글 조합 중인 텍스트가 있다면 포함
        if (index >= 0 && index < memoInputs.Length && memoInputs[index] != null)
        {
            if (!string.IsNullOrEmpty(Input.compositionString))
            {
                textToSave += Input.compositionString;
            }
        }

        PlayerPrefs.SetString(MEMO_KEY_PREFIX + index, textToSave);
        PlayerPrefs.Save();
    }

    // 모든 탭의 현재 내용을 한 번에 강제 저장 (창을 닫거나 탭을 바꿀 때 호출)
    private void SaveAllMemosNow()
    {
        for (int i = 0; i < memoInputs.Length; i++)
        {
            if (memoInputs[i] != null)
            {
                PlayerPrefs.SetString(MEMO_KEY_PREFIX + i, memoInputs[i].text);
            }
        }
        PlayerPrefs.Save();
    }

    // 수첩 닫기 공통 메서드 (효과음 재생 포함)
    public void CloseNotebook()
    {
        if (notebookPanel != null && notebookPanel.activeSelf)
        {
            // 닫힐 때 효과음 재생
            if (audioSource != null && notebookCloseClip != null)
            {
                audioSource.PlayOneShot(notebookCloseClip);
            }

            // 1. 모든 입력창 포커스 해제 및 전체 저장
            for (int i = 0; i < memoInputs.Length; i++)
            {
                if (memoInputs[i] != null)
                {
                    memoInputs[i].DeactivateInputField();
                }
            }
            SaveAllMemosNow();

            // 2. 수첩 창 닫기
            notebookPanel.SetActive(false);
        }
    }

    // 수첩 열기 공통 메서드 (필요시 호출용)
    public void OpenNotebook()
    {
        if (notebookPanel != null && !notebookPanel.activeSelf)
        {
            notebookPanel.SetActive(true);
        }
    }

    void OnEnable()
    {
        LoadAllMemos();
    }

    void OnDisable()
    {
        SaveAllMemosNow();
    }

    // 📌 [핵심 방어] ESC 키를 먼저 가로채서 텍스트 리셋을 막고 모든 탭의 내용을 완벽하게 저장한 뒤 창 닫기
    void OnGUI()
    {
        Event e = Event.current;
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
        {
            e.Use(); // 입력창이 ESC를 보고 글자를 지우는 현상 원천 차단

            if (notebookPanel != null)
            {
                if (notebookPanel.activeSelf)
                {
                    CloseNotebook();
                }
                else
                {
                    OpenNotebook();
                }
            }
        }
    }

    public void SwitchTab(int index)
    {
        if (index < 0 || index >= tabPages.Length) return;

        // 탭을 이동하기 전에도 현재까지 적은 모든 탭 내용 안전하게 저장
        SaveAllMemosNow();

        for (int i = 0; i < tabPages.Length; i++)
            if (tabPages[i] != null) tabPages[i].SetActive(i == index);

        for (int i = 0; i < tabButtons.Length; i++)
        {
            if (tabButtons[i] == null) continue;
            TMP_Text btnText = tabButtons[i].GetComponentInChildren<TMP_Text>();
            if (btnText != null)
            {
                byte alphaValue = (i == index) ? (byte)255 : (byte)100;
                Color32 color = btnText.faceColor;
                color.a = alphaValue;
                btnText.faceColor = color;
            }
        }
    }
}