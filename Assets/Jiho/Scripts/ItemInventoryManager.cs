using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ItemInventoryManager : MonoBehaviour
{
    [Header("상단 안내/경고 박스 UI")]
    public GameObject noticeBoxObject;
    public TextMeshProUGUI noticeText;

    [Header("ChatManager 연동")]
    public ChatManager chatManager;

    [Header("인벤토리 동적 생성 참조")]
    public GameObject itemSlotPrefab;
    public Transform contentTransform;

    private Coroutine warningCoroutine;
    private string currentSelectedNotice = "";

    private void Start()
    {
        if (noticeBoxObject != null) noticeBoxObject.SetActive(false);

        // 🧪 DB 연동 전 테스트용 더미 데이터 (Resources/ItemIcons/ 내부 실제 파일명과 맞춤)
        List<ItemSlot.ItemData> dummyList = new List<ItemSlot.ItemData>()
        {
            new ItemSlot.ItemData { item_id = "fire extinguisher", item_name = "소화기", is_takeable = 1, is_used_in_int = 0 },
            new ItemSlot.ItemData { item_id = "alimony", item_name = "위자료 문서", is_takeable = 1, is_used_in_int = 0 },
            new ItemSlot.ItemData { item_id = "credit_card", item_name = "박강남 명의의 신용카드들", is_takeable = 1, is_used_in_int = 1 }, // 사용 완료(Grayout)
            new ItemSlot.ItemData { item_id = "deposit", item_name = "2억원 입금증", is_takeable = 1, is_used_in_int = 0 },
            new ItemSlot.ItemData { item_id = "dress", item_name = "피해자의 드레스와 수영복", is_takeable = 1, is_used_in_int = 0 },
            new ItemSlot.ItemData { item_id = "endorphin", item_name = "홍기자의 노트북 속 엔돌핀 폴더", is_takeable = 1, is_used_in_int = 0 }

        };

        PopulateInventory(dummyList);
    }

    private string currentAttachedItemId = "";
    private string currentAttachedItemName = "";

    /// <summary>
    /// 인벤토리에서 선택한 아이템 정보를 첨부 상태로 등록
    /// </summary>
    public void SetAttachedItem(string itemId, string itemName)
    {
        currentAttachedItemId = itemId;
        currentAttachedItemName = itemName;
        Debug.Log($"[ChatManager] 아이템 첨부됨: {itemName} (ID: {itemId})");
    }

    /// <summary>
    /// 아이템 선택 해제 시 첨부 정보 초기화
    /// </summary>
    public void ClearAttachedItem()
    {
        currentAttachedItemId = "";
        currentAttachedItemName = "";
        Debug.Log("[ChatManager] 아이템 첨부 해제됨");
    }

    public void PopulateInventory(List<ItemSlot.ItemData> itemList)
    {
        Debug.Log("<color=yellow>[PopulateInventory 진입 성공]</color>");

        if (itemList == null)
        {
            Debug.LogError("[에러] itemList가 null입니다.");
            return;
        }

        // 기존 슬롯 청소
        foreach (Transform child in contentTransform)
        {
            Destroy(child.gameObject);
        }

        // DB / 더미 아이템 목록 순회하여 생성
        foreach (ItemSlot.ItemData data in itemList)
        {
            GameObject newSlotObj = Instantiate(itemSlotPrefab, contentTransform);
            ItemSlot slot = newSlotObj.GetComponent<ItemSlot>();

            // Resources/ItemIcons/{item_id} 경로에서 스프라이트 로드
            Sprite iconSprite = Resources.Load<Sprite>($"ItemIcons/{data.item_id}");

            if (iconSprite == null)
            {
                Debug.LogWarning($"[Resources 로드 실패] ItemIcons/{data.item_id} 이미지 파일이 없습니다.");
            }

            bool isUsed = (data.is_used_in_int == 1);
            slot.Setup(data.item_id, data.item_name, iconSprite, isUsed, this);
        }
    }

    public void ShowNotice(string message)
    {
        currentSelectedNotice = message;
        if (noticeText != null) noticeText.text = message;
        if (noticeBoxObject != null) noticeBoxObject.SetActive(true);
    }

    public void HideNotice()
    {
        currentSelectedNotice = "";
        if (noticeBoxObject != null) noticeBoxObject.SetActive(false);
    }

    public void ShowWarningToast(string warningMessage)
    {
        if (warningCoroutine != null)
        {
            StopCoroutine(warningCoroutine);
        }
        warningCoroutine = StartCoroutine(WarningToastCoroutine(warningMessage));
    }

    private IEnumerator WarningToastCoroutine(string warningMessage)
    {
        if (noticeBoxObject != null) noticeBoxObject.SetActive(true);
        if (noticeText != null) noticeText.text = $"<color=red>{warningMessage}</color>";

        yield return new WaitForSeconds(5.0f);

        if (!string.IsNullOrEmpty(currentSelectedNotice))
        {
            if (noticeText != null) noticeText.text = currentSelectedNotice;
        }
        else
        {
            if (noticeBoxObject != null) noticeBoxObject.SetActive(false);
        }

        warningCoroutine = null;
    }
}