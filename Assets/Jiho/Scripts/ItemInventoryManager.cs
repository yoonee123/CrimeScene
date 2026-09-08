using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;

public class ItemInventoryManager : MonoBehaviour
{
    // 백엔드 API 주소
    private string serverUrl = "http://15.165.65.99:3000/api/inventory";

    [System.Serializable]
    public class ItemResponse
    {
        public bool success;
        public int total_items;
        public List<ItemSlot.ItemData> inventory;
    }

    [System.Serializable]
    public class ItemUseRequest
    {
        public string item_id;
    }

    [Header("상단 안내/경고 박스 UI")]
    public GameObject noticeBoxObject;
    public TextMeshProUGUI noticeText;

    [Header("ChatManager 연동")]
    public ChatManager chatManager;

    [Header("인벤토리 미리 배치된 고정 UI 슬롯들")]
    public Transform contentTransform;
    public List<ItemSlot> prePlacedSlots;

    private Coroutine warningCoroutine;
    private string currentSelectedNotice = "";

    private void Awake()
    {
        if (chatManager == null)
        {
            chatManager = FindObjectOfType<ChatManager>();
        }

        if (prePlacedSlots == null || prePlacedSlots.Count == 0)
        {
            prePlacedSlots = new List<ItemSlot>(contentTransform.GetComponentsInChildren<ItemSlot>(true));
        }
    }

    private void OnEnable()
    {
        if (noticeBoxObject != null) noticeBoxObject.SetActive(false);

        StartCoroutine(FetchAndFillItemsCo());
    }

    /// <summary>
    /// GET /api/items 호출하여 DB 아이템 데이터 가져오기
    /// </summary>
    private IEnumerator FetchAndFillItemsCo()
    {
        using (UnityWebRequest req = UnityWebRequest.Get(serverUrl))
        {
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                string jsonResult = req.downloadHandler.text;
                FillDataIntoStaticSlots(jsonResult);
            }
            else
            {
                Debug.LogError($"[아이템 목록 가져오기 실패]: {req.error}");
            }
        }
    }

    /// <summary>
    /// 미리 배치된 고정 슬롯에 DB 데이터 바인딩
    /// </summary>
    private void FillDataIntoStaticSlots(string jsonResult)
    {
        try
        {
            ItemResponse response = JsonUtility.FromJson<ItemResponse>(jsonResult);

            // response.items -> response.inventory 로 변경
            if (response != null && response.inventory != null)
            {
                int loopCount = Mathf.Min(response.inventory.Count, prePlacedSlots.Count);

                for (int i = 0; i < loopCount; i++)
                {
                    ItemSlot slot = prePlacedSlots[i];
                    ItemSlot.ItemData data = response.inventory[i]; // response.inventory 로 변경

                    if (slot == null) continue;

                    Sprite iconSprite = Resources.Load<Sprite>($"ItemIcons/{data.item_id}");
                    bool isUsed = (data.is_used_in_int == 1);

                    // slot.Setup 호출 (선택하신 방법에 맞춰 연결)
                    slot.Setup(data.item_id, data.item_name, iconSprite, isUsed, this);
                }

                Debug.Log($"<color=cyan>[ItemInventoryManager]</color> {loopCount}개 아이템 데이터 바인딩 완료.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ItemInventoryManager] JSON 파싱 오류: {ex.Message}");
        }
    }

    /// <summary>
    /// 아이템 사용 시 DB에 POST 요청 전달 (POST /api/items/use)
    /// </summary>
    public void PostUseItem(string itemId)
    {
        StartCoroutine(PostUseItemCo(itemId));
    }

    private IEnumerator PostUseItemCo(string itemId)
    {
        string url = $"{serverUrl}/use".Trim();

        ItemUseRequest reqData = new ItemUseRequest { item_id = itemId };
        string jsonBody = JsonUtility.ToJson(reqData);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"✅ [DB 아이템 사용 처리 성공] {itemId}: {request.downloadHandler.text}");
            }
            else
            {
                Debug.LogError($"❌ [DB 아이템 사용 처리 실패]: {request.error}\n응답: {request.downloadHandler.text}");
            }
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
        if (warningCoroutine != null) StopCoroutine(warningCoroutine);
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