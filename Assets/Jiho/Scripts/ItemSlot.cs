using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ItemSlot : MonoBehaviour
{
    [System.Serializable]
    public class ItemData
    {
        public string item_id;
        public string item_name;
        public int is_takeable;
        public int is_used_in_int;
    }

    [Header("UI 연결")]
    public Image itemIcon;
    public Image backgroundImage;
    public TextMeshProUGUI itemNameText;
    public Button slotButton;

    [Header("아이템 데이터 (자동 할당됨)")]
    public string itemId;
    public string itemName;
    public bool isUsed;
    public bool isSelected = false; // 선택 상태 저장

    [Header("매니저 연동")]
    public ItemInventoryManager inventoryManager;

    private CanvasGroup canvasGroup;

    // 현재 선택된 슬롯을 전역/정적으로 추적 (중복 선택 검사용)
    private static ItemSlot currentSelectedSlot = null;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        // 버튼 클릭 이벤트 자동 연결
        if (slotButton == null) slotButton = GetComponent<Button>();
        if (slotButton != null)
        {
            slotButton.onClick.RemoveAllListeners();
            slotButton.onClick.AddListener(OnSlotClicked);
        }
    }

    public void Setup(string id, string name, Sprite icon, bool used, ItemInventoryManager manager)
    {
        itemId = id;
        itemName = name;

        // 💡 1~2번째 띄어쓰기 기준 자동 줄바꿈
        string formattedName = FormatByFirstOrSecondSpace(name);

        if (itemNameText != null) itemNameText.text = formattedName;
        if (itemIcon != null && icon != null) itemIcon.sprite = icon;

        inventoryManager = manager;

        SetDisabledState(used);
    }

    // 💡 버튼 클릭 시 NoticeBox 및 ChatManager 연동 로직
    public void OnSlotClicked()
    {
        if (isUsed || inventoryManager == null) return;

        // 1. 이미 다른 아이템이 선택된 상태에서 클릭한 경우 -> 5초 경고 토스트 출력
        if (currentSelectedSlot != null && currentSelectedSlot != this)
        {
            inventoryManager.ShowWarningToast("아이템 중복 선택은 불가능합니다.");
            return;
        }

        // 2. 토글 처리 (선택 / 해제)
        isSelected = !isSelected;

        if (isSelected)
        {
            currentSelectedSlot = this;
            inventoryManager.ShowNotice($"[{itemName}](이)가 적용 되었습니다.");

            // 🟢 ChatManager 연동 (SelectItemForAttack 호출)
            if (inventoryManager.chatManager != null)
            {
                inventoryManager.chatManager.SelectItemForAttack(itemName, itemId);
            }
        }
        else
        {
            currentSelectedSlot = null;
            inventoryManager.HideNotice();

            // 🟢 ChatManager 연동 (ClearSelectedItem 호출)
            if (inventoryManager.chatManager != null)
            {
                inventoryManager.chatManager.ClearSelectedItem();
            }
        }
    }

    /// <summary>
    /// 띄어쓰기가 2개 이상이면 두 번째 띄어쓰기에서, 1개면 첫 번째 띄어쓰기에서 줄바꿈(\n)합니다.
    /// </summary>
    private string FormatByFirstOrSecondSpace(string text)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains(" "))
            return text;

        string[] words = text.Split(' ');

        if (words.Length == 2)
        {
            return $"{words[0]}\n{words[1]}";
        }

        if (words.Length >= 3)
        {
            string firstLine = $"{words[0]} {words[1]}";
            string secondLine = string.Join(" ", words, 2, words.Length - 2);
            return $"{firstLine}\n{secondLine}";
        }

        return text;
    }

    public void SetDisabledState(bool used)
    {
        isUsed = used;

        if (isUsed)
        {
            if (canvasGroup != null) canvasGroup.alpha = 0.5f;
            if (slotButton != null) slotButton.interactable = false;
        }
        else
        {
            if (canvasGroup != null) canvasGroup.alpha = 1.0f;
            if (slotButton != null) slotButton.interactable = true;
        }
    }
}