using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using UnityEngine.UI;
using System.Linq;

[Serializable]
public class ItemData
{
    public string item_id;
    public string room_id;
    public string item_name;
    public string desc_after;
    public string item_icon;
    public int is_used_in_int;
}

[Serializable]
public class ItemResponse
{
    public bool success;
    public int total_items;
    public List<ItemData> inventory; 
    public List<ItemData> items => inventory; 

    public static List<ItemData> ParseItemsFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;

        try
        {
            ItemResponse res = JsonUtility.FromJson<ItemResponse>(json);
            if (res != null && res.inventory != null && res.inventory.Count > 0)
            {
                return res.inventory;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[JSON 파싱 오류]: {e.Message}");
        }

        return null;
    }
}

public class RoomInventoryManager : MonoBehaviour
{
    private string itemServerUrl = "http://15.165.65.99:3000/api/inventory";

    public GameObject inventoryPanel;

    [Header("탭 전환 효과음 설정")]
    public AudioSource audioSource;        
    public AudioClip tabSwitchClip;        

    [System.Serializable]
    public struct RoomContentMapping
    {
        public string roomId;              
        public GameObject roomPageObject;   
        public Transform contentTransform;  
        
        [Header("이 탭(방) 전용 오른쪽 큰 흰색 배경")]
        public GameObject bigWhiteBackgroundObject; 

        [Header("이 탭(방) 전용 우측 하단 상세 보기 UI 패널")]
        public GameObject detailPanelObject; 

        [Header("상세보기 내부 텍스트 및 이미지 직접 연결")]
        public TMP_Text detailNameText;
        public TMP_Text detailDescText;
        public Image detailIconImage;

        [Header("상세보기 안에서 추가로 열릴 서브 탭(팝업) 패널")]
        public GameObject subDetailPanelObject;

        [Header("서브 탭 내부 UI 연결")]
        public TMP_Text subDetailNameText;
        public TMP_Text subDetailDescText;
        public Image subDetailIconImage;
        
        [Header("서브 탭 내부 전체 보기 큰 이미지 칸")]
        public Image subDetailFullImage;

        public Button subDetailOpenButton;   
        public Button subDetailCloseButton;  
    }

    public List<RoomContentMapping> roomContentMappings; 

    public GameObject itemSlotPrefab;            
    public GameObject unsearchedSlotPrefab;        

    [System.Serializable]
    public struct ItemIconMapping
    {
        public string matchKey;        
        public Sprite iconSprite;      
    }
    public List<ItemIconMapping> iconMappings;

    private List<ItemData> cachedAllItems = new List<ItemData>();
    private List<string> acquiredItemIds = new List<string>();
    private string currentSelectedRoomId = ""; 

    private void Start()
    {
        if (inventoryPanel != null)
        {
            inventoryPanel.SetActive(true);
        }

        // 📌 오디오 소스 자동 할당 보완
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        foreach (var mapping in roomContentMappings)
        {
            if (mapping.bigWhiteBackgroundObject != null)
            {
                mapping.bigWhiteBackgroundObject.SetActive(true);
            }
            if (mapping.detailPanelObject != null)
            {
                mapping.detailPanelObject.SetActive(true);
            }
            if (mapping.subDetailPanelObject != null)
            {
                mapping.subDetailPanelObject.SetActive(false);
            }

            if (mapping.subDetailOpenButton != null)
            {
                var localMapping = mapping;
                mapping.subDetailOpenButton.onClick.RemoveAllListeners();
                mapping.subDetailOpenButton.onClick.AddListener(() => OnClickOpenSubDetail(localMapping.roomId));
            }
        }
    }

    private void OnEnable()
    {
        StartCoroutine(FetchAllItemsCo());
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (inventoryPanel != null && inventoryPanel.activeSelf)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public bool IsSubDetailOpen()
    {
        foreach (var mapping in roomContentMappings)
        {
            if (mapping.subDetailPanelObject != null && mapping.subDetailPanelObject.activeSelf)
            {
                return true;
            }
        }
        return false;
    }

    private IEnumerator FetchAllItemsCo()
    {
        using (UnityWebRequest request = UnityWebRequest.Get(itemServerUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[아이템 서버 연결 실패]: {request.error}");
            }
            else
            {
                string jsonResponse = request.downloadHandler.text;
                ParseAllItems(jsonResponse);
            }
        }
    }

    private void ParseAllItems(string json)
    {
        try
        {
            List<ItemData> parsedList = ItemResponse.ParseItemsFromJson(json);

            if (parsedList != null && parsedList.Count > 0)
            {
                cachedAllItems = parsedList;

                acquiredItemIds.Clear();
                foreach (var item in cachedAllItems)
                {
                    if (item != null && !string.IsNullOrEmpty(item.item_id) && !acquiredItemIds.Contains(item.item_id))
                    {
                        acquiredItemIds.Add(item.item_id);
                    }
                }

                RefreshAllRooms();

                if (roomContentMappings != null && roomContentMappings.Count > 0)
                {
                    OnClickTab(roomContentMappings[0].roomId);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[아이템 JSON 파싱 예외 발생]: {ex.Message}");
        }
    }

    public void AcquireItem(string itemId)
    {
        if (!string.IsNullOrEmpty(itemId) && !acquiredItemIds.Contains(itemId))
        {
            acquiredItemIds.Add(itemId); 
            RefreshAllRooms();
        }
    }

    public void OnClickTab(string selectedRoomId)
    {
        if (string.IsNullOrEmpty(selectedRoomId)) return;

        if (IsSubDetailOpen()) return;

        // 📌 다른 탭을 누를 때만 효과음 재생
        if (!string.Equals(currentSelectedRoomId.Trim(), selectedRoomId.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            if (audioSource != null && tabSwitchClip != null)
            {
                audioSource.PlayOneShot(tabSwitchClip);
            }
        }

        currentSelectedRoomId = selectedRoomId;

        foreach (var mapping in roomContentMappings)
        {
            bool isMatch = IsRoomMatch(mapping.roomId, selectedRoomId);

            if (mapping.roomPageObject != null)
            {
                mapping.roomPageObject.SetActive(isMatch);
            }

            if (mapping.bigWhiteBackgroundObject != null)
            {
                mapping.bigWhiteBackgroundObject.SetActive(true);
            }

            if (mapping.detailPanelObject != null)
            {
                mapping.detailPanelObject.SetActive(true);
            }

            if (mapping.subDetailPanelObject != null)
            {
                mapping.subDetailPanelObject.SetActive(false);
            }

            if (isMatch)
            {
                PopulateRoomContent(mapping);
            }
        }
    }

    public void RefreshAllRooms()
    {
        foreach (var mapping in roomContentMappings)
        {
            if (!string.IsNullOrEmpty(mapping.roomId))
            {
                PopulateRoomContent(mapping);
            }
        }
    }

    private bool IsRoomMatch(string mapRoomId, string targetRoomId)
    {
        if (string.IsNullOrEmpty(mapRoomId) || string.IsNullOrEmpty(targetRoomId)) return false;

        string m = mapRoomId.Trim().ToLower();
        string t = targetRoomId.Trim().ToLower();

        return m == t || 
               m == "room_" + t || 
               t == "room_" + m;
    }

    private string GetRoomIdFromItemId(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return "";

        switch (itemId.Trim().ToLower())
        {
            case "energy_drink":
            case "makeup_bag":
            case "park_diary":
            case "park_sp":
            case "yearbook":
                return "room_waiting";

            case "dress":
            case "fire extinguisher":
            case "glass_chop":
            case "name_card":
            case "shoulder_girdle":
            case "victim_sp":
                return "room_keep";

            case "credit_card":
            case "deposit":
            case "insulin":
            case "loan_contract":
            case "training":
                return "room_room";

            case "alimony":
            case "endorphin":
            case "engagement":
            case "hong_notebook":
            case "paparazzi":
            case "park_tb":
            case "stocking":
                return "room_press";

            default:
                return "room_waiting";
        }
    }

    private void PopulateRoomContent(RoomContentMapping mapping)
    {
        Transform targetContent = mapping.contentTransform;
        if (targetContent == null) return;

        foreach (Transform child in targetContent)
        {
            Destroy(child.gameObject);
        }

        string targetRoomId = mapping.roomId;
        var roomItems = cachedAllItems.Where(item => {
            if (item == null) return false;
            
            string dbRoom = !string.IsNullOrEmpty(item.room_id) ? item.room_id.Trim().ToLower() : GetRoomIdFromItemId(item.item_id).Trim().ToLower();
            return IsRoomMatch(dbRoom, targetRoomId);
        }).ToList();

        int spawnedCount = 0;

        foreach (var acquiredId in acquiredItemIds)
        {
            var currentItem = roomItems.FirstOrDefault(x => x.item_id == acquiredId);
            if (currentItem != null && itemSlotPrefab != null)
            {
                GameObject newSlot = Instantiate(itemSlotPrefab);
                newSlot.transform.SetParent(targetContent, false);
                newSlot.SetActive(true);

                Image itemIconImage = null;
                Transform foundIcon = newSlot.transform.Find("Waiting room_Image01");
                if (foundIcon != null)
                {
                    itemIconImage = foundIcon.GetComponent<Image>();
                }

                Sprite targetSprite = null;
                if (itemIconImage != null)
                {
                    foreach (var map in iconMappings)
                    {
                        string mapKey = map.matchKey != null ? map.matchKey.Trim().ToLower() : "";
                        string dbId = currentItem.item_id != null ? currentItem.item_id.Trim().ToLower() : "";

                        if (mapKey == dbId)
                        {
                            targetSprite = map.iconSprite;
                            break;
                        }
                    }

                    if (targetSprite != null)
                    {
                        itemIconImage.sprite = targetSprite;
                        itemIconImage.gameObject.SetActive(true);
                    }
                }

                TMP_Text[] textComps = newSlot.GetComponentsInChildren<TMP_Text>(true);

                if (textComps.Length >= 2)
                {
                    textComps[0].text = currentItem.item_name;   

                    string fullDesc = currentItem.desc_after;
                    string summaryDesc = fullDesc;

                    if (!string.IsNullOrEmpty(fullDesc))
                    {
                        switch (currentItem.item_id)
                        {
                            case "alimony": summaryDesc = "채원장의 위자료 문서..."; break;
                            case "credit_card": summaryDesc = "박미녀가 사용하던 지갑 속..."; break;
                            case "deposit": summaryDesc = "장심사의 사무실 금고에서..."; break;
                            case "dress": summaryDesc = "바닥에 흩어져 있거나 걸려 있던..."; break;
                            case "endorphin": summaryDesc = "노트북 내에 숨겨진 비밀 폴더..."; break;
                            case "energy_drink": summaryDesc = "하백조의 메이크업 박스 속에..."; break;
                            case "engagement": summaryDesc = "재벌가 딸과의 결혼 발표 기사..."; break;
                            case "fire extinguisher": summaryDesc = "범행 현장에 배치되어 있던..."; break;
                            case "glass_chop": summaryDesc = "짐 보관소 바닥에 어지럽게 널린..."; break;
                            case "hong_notebook": summaryDesc = "프레스룸에 있던 홍기자의 노트북..."; break;
                            case "insulin": summaryDesc = "박미녀의 숙소 서랍장에서..."; break;
                            case "loan_contract": summaryDesc = "채원장의 대출 계약서..."; break;
                            case "makeup_bag": summaryDesc = "박혜리의 분장 책상 아래에서..."; break;
                            case "name_card": summaryDesc = "살인 현장인 짐 보관소 바닥에서..."; break;
                            case "paparazzi": summaryDesc = "장심사 사무실 금고에서 나온 사진..."; break;
                            case "park_diary": summaryDesc = "완벽하게 아름다운 여자가..."; break;
                            case "park_sp": summaryDesc = "박미녀의 휴대폰 속 저장 목록..."; break;
                            case "park_tb": summaryDesc = "피해자가 인터넷 카페에 올린..."; break;
                            case "shoulder_girdle": summaryDesc = "피해자 목에 걸려 있던 어깨띠..."; break;
                            case "stocking": summaryDesc = "홍기자의 장비 가방에서 발견된..."; break;
                            case "training": summaryDesc = "오원장의 차량 다이어리에서..."; break;
                            case "victim_sp": summaryDesc = "바닥에 배터리가 분리된 채 떨어진..."; break;
                            case "yearbook": summaryDesc = "박미녀가 소지하고 있던..."; break;

                            default:
                                int firstDotIndex = fullDesc.IndexOf('.');
                                if (firstDotIndex != -1)
                                {
                                    summaryDesc = fullDesc.Substring(0, firstDotIndex + 1) + "..";
                                }
                                break;
                        }
                    }
                    textComps[1].text = summaryDesc;  
                }
                else if (textComps.Length == 1)
                {
                    textComps[0].text = currentItem.item_name;
                }

                Button slotBtn = newSlot.GetComponent<Button>();
                if (slotBtn == null)
                {
                    slotBtn = newSlot.AddComponent<Button>();
                }

                Image slotImage = newSlot.GetComponent<Image>();
                if (slotImage != null)
                {
                    slotImage.raycastTarget = true; 
                }

                string clickedName = currentItem.item_name;
                string clickedDesc = currentItem.desc_after; 
                Sprite clickedSprite = targetSprite;

                slotBtn.onClick.RemoveAllListeners();
                slotBtn.onClick.AddListener(() =>
                {
                    ShowDetailForMapping(mapping, clickedName, clickedDesc, clickedSprite);
                });

                spawnedCount++;
            }
        }

        int targetTotalSlots = 6; 
        while (spawnedCount < targetTotalSlots)
        {
            if (unsearchedSlotPrefab != null)
            {
                GameObject unsearchedSlot = Instantiate(unsearchedSlotPrefab);
                unsearchedSlot.transform.SetParent(targetContent, false);
                unsearchedSlot.SetActive(true);
            }
            spawnedCount++;
        }

        if (roomItems.Count > 0 && acquiredItemIds.Contains(roomItems[0].item_id))
        {
            var firstItem = roomItems[0];
            Sprite firstSprite = null;
            foreach (var map in iconMappings)
            {
                if (map.matchKey != null && map.matchKey.Trim().ToLower() == firstItem.item_id.Trim().ToLower())
                {
                    firstSprite = map.iconSprite;
                    break;
                }
            }
            ShowDetailForMapping(mapping, firstItem.item_name, firstItem.desc_after, firstSprite);
        }

        Canvas.ForceUpdateCanvases();
        ScrollRect scrollRect = targetContent.GetComponentInParent<ScrollRect>();
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void ShowDetailForMapping(RoomContentMapping mapping, string itemName, string fullDesc, Sprite itemSprite)
    {
        if (mapping.bigWhiteBackgroundObject != null)
        {
            mapping.bigWhiteBackgroundObject.SetActive(true);
        }

        if (mapping.detailPanelObject != null)
        {
            mapping.detailPanelObject.SetActive(true);
            mapping.detailPanelObject.transform.SetAsLastSibling();
        }

        if (mapping.detailNameText != null) 
        {
            mapping.detailNameText.text = itemName;
        }

        if (mapping.detailDescText != null)
        {
            mapping.detailDescText.text = fullDesc;
        }

        if (mapping.detailIconImage != null)
        {
            if (itemSprite != null)
            {
                mapping.detailIconImage.sprite = itemSprite;
                mapping.detailIconImage.gameObject.SetActive(true);
            }
            else 
            {
                mapping.detailIconImage.gameObject.SetActive(false);
            }
        }
    }

    public void OnClickOpenSubDetail(string targetRoomId)
    {
        foreach (var mapping in roomContentMappings)
        {
            if (IsRoomMatch(mapping.roomId, targetRoomId))
            {
                if (mapping.subDetailPanelObject != null)
                {
                    mapping.subDetailPanelObject.SetActive(true);
                    mapping.subDetailPanelObject.transform.SetAsLastSibling();

                    ScrollRect scrollRect = mapping.contentTransform != null ? mapping.contentTransform.GetComponentInParent<ScrollRect>() : null;
                    if (scrollRect != null)
                    {
                        scrollRect.enabled = false;
                    }

                    string nameToUse = mapping.detailNameText != null ? mapping.detailNameText.text : "";
                    string descToUse = mapping.detailDescText != null ? mapping.detailDescText.text : "";
                    Sprite spriteToUse = mapping.detailIconImage != null ? mapping.detailIconImage.sprite : null;

                    if (mapping.subDetailNameText != null) mapping.subDetailNameText.text = nameToUse;
                    if (mapping.subDetailDescText != null) mapping.subDetailDescText.text = descToUse;
                    
                    if (mapping.subDetailIconImage != null)
                    {
                        if (spriteToUse != null)
                        {
                            mapping.subDetailIconImage.sprite = spriteToUse;
                            mapping.subDetailIconImage.gameObject.SetActive(true);
                        }
                        else mapping.subDetailIconImage.gameObject.SetActive(false);
                    }

                    if (mapping.subDetailFullImage != null)
                    {
                        if (spriteToUse != null)
                        {
                            mapping.subDetailFullImage.sprite = spriteToUse;
                            mapping.subDetailFullImage.gameObject.SetActive(true);
                        }
                        else mapping.subDetailFullImage.gameObject.SetActive(false);
                    }

                    if (mapping.subDetailCloseButton != null)
                    {
                        mapping.subDetailCloseButton.onClick.RemoveAllListeners();
                        mapping.subDetailCloseButton.onClick.AddListener(() =>
                        {
                            mapping.subDetailPanelObject.SetActive(false);

                            if (scrollRect != null)
                            {
                                scrollRect.enabled = true;
                            }
                        });
                    }
                }
                break;
            }
        }
    }
}