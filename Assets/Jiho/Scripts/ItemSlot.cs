using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ItemSlot : MonoBehaviour
{
    [Header("UI 연결")]
    public Image itemIcon;
    public Image backgroundImage;
    public TextMeshProUGUI itemNameText;
    public Button slotButton;

    [Header("아이템 데이터")]
    public string itemId = "extinguisher";       // 아이템 ID (백엔드 전송용)
    public string itemName = "소화기";          // 아이템 이름 (화면 표시용)
    public bool isUsed = false;                 // 이미 사용 완료된 아이템 여부

    [Header("매니저 연동")]
    public ItemInventoryManager inventoryManager;

    private void Awake()
    {
        if (slotButton == null) slotButton = GetComponent<Button>();
    }

    private void Start()
    {
        // 1. inventoryManager 연결이 누락되었으면 씬에서 자동으로 찾아옵니다.
        if (inventoryManager == null)
        {
            inventoryManager = FindObjectOfType<ItemInventoryManager>();
        }

        // 2. 버튼 클릭 이벤트 연동
        if (slotButton != null)
        {
            slotButton.onClick.RemoveAllListeners();
            slotButton.onClick.AddListener(OnClickSlot);
        }

        // 3. 사용 완료 아이템 초기 시각화
        SetDisabledState(isUsed);
    }

    public void OnClickSlot()
    {
        Debug.Log($"<color=green>[슬롯 클릭 성공]</color> 아이템: {itemName} (ID: {itemId})");

        if (isUsed)
        {
            Debug.Log($"<color=gray>[사용 불가]</color> {itemName}은(는) 이미 사용된 아이템입니다.");
            return;
        }

        if (inventoryManager != null)
        {
            inventoryManager.OnSelectSlot(this);
        }
        else
        {
            Debug.LogError("<color=red>[에러]</color> Hierarchy에서 ItemInventoryManager를 찾을 수 없습니다! 인스펙터 연결을 확인하세요.");
        }
    }

    // 회색(Grayout) 비활성화 UI 적용 함수
    public void SetDisabledState(bool disabled)
    {
        isUsed = disabled;
        if (slotButton != null) slotButton.interactable = !disabled;

        Color targetColor = disabled ? new Color(0.4f, 0.4f, 0.4f, 0.6f) : Color.white;
        if (backgroundImage != null) backgroundImage.color = targetColor;
        if (itemIcon != null) itemIcon.color = targetColor;
    }
}