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

    [Header("아이템 데이터")]
    public string itemId;
    public string itemName;
    public bool isUsed;
    public bool isSelected = false;

    [Header("매니저 연동")]
    public ItemInventoryManager inventoryManager;

    private static ItemSlot currentSelectedSlot = null;

    private void Awake()
    {
        if (slotButton == null) slotButton = GetComponent<Button>();
        if (slotButton != null)
        {
            slotButton.onClick.RemoveAllListeners();
            slotButton.onClick.AddListener(OnSlotClicked);
        }
    }

    // 🟢 SetActive 관련 코드 전면 제거! 오직 데이터 텍스트/스프라이트 교체만 진행
    public void Setup(string id, string name, Sprite icon, bool used, ItemInventoryManager manager)
    {
        itemId = id;
        itemName = string.IsNullOrEmpty(name) ? id : name;
        inventoryManager = manager;
        isUsed = used;

        // 1. 텍스트 출력
        if (itemNameText != null)
        {
            itemNameText.text = FormatByFirstOrSecondSpace(itemName);
        }

        // 2. 아이콘 연결 (이미지 로드에 성공하면 해당 스프라이트 적용)
        if (itemIcon != null)
        {
            if (icon != null)
            {
                itemIcon.sprite = icon;
                itemIcon.color = Color.white; // 혹시 알파값이 꺼져있을 경우 방지
            }
            else
            {
                Debug.LogWarning($"[{itemId}] 아이콘을 찾을 수 없어 기본 상태 유지");
            }
        }

        // 3. 버튼 상태 설정
        if (slotButton != null)
        {
            slotButton.interactable = !isUsed;
        }
    }

    public void OnSlotClicked()
    {
        if (isUsed || inventoryManager == null) return;

        if (currentSelectedSlot != null && currentSelectedSlot != this)
        {
            inventoryManager.ShowWarningToast("아이템 중복 선택은 불가능합니다.");
            return;
        }

        isSelected = !isSelected;

        if (isSelected)
        {
            currentSelectedSlot = this;
            inventoryManager.ShowNotice($"[{itemName}](이)가 적용 되었습니다.");

            if (inventoryManager.chatManager != null)
            {
                inventoryManager.chatManager.SelectItemForAttack(itemName, itemId);
            }
        }
        else
        {
            currentSelectedSlot = null;
            inventoryManager.HideNotice();

            if (inventoryManager.chatManager != null)
            {
                inventoryManager.chatManager.ClearSelectedItem();
            }
        }
    }

    // 선택 표시를 바깥에서 푼다 — ChatManager.ClearSelectedItem 끝에서 부른다 (QA_Fix_Flow_Ending.md 5장, 2026-10-20).
    // chatManager.ClearSelectedItem 을 다시 부르지 않는다 (되부름 금지)
    public static void ClearSelection()
    {
        ItemSlot slot = currentSelectedSlot;
        currentSelectedSlot = null;
        if (slot == null) return;

        slot.isSelected = false;
        if (slot.inventoryManager != null) slot.inventoryManager.HideNotice();
    }

    private string FormatByFirstOrSecondSpace(string text)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains(" "))
            return text;

        string[] words = text.Split(' ');

        if (words.Length == 2) return $"{words[0]}\n{words[1]}";
        if (words.Length >= 3) return $"{words[0]} {words[1]}\n{string.Join(" ", words, 2, words.Length - 2)}";

        return text;
    }
}