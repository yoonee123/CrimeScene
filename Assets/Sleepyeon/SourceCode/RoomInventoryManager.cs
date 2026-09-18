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
    public string room_id;      // DB 방 식별자 (room_stay, room_lodging, room_panel, room_keep, room_press)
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

    [Header("사운드 설정")]
    public AudioSource audioSource;        
    public AudioClip tabSwitchClip;        
    public AudioClip detailPopupOpenClip;

    [System.Serializable]
    public struct RoomContentMapping
    {
        [Tooltip("DB 방 식별자: room_stay, room_lodging, room_panel, room_keep, room_press")]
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

        if (audioSource != null && tabSwitchClip != null)
        {
            audioSource.PlayOneShot(tabSwitchClip);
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

    // 📌 [수정 핵심] DB 정본 식별자 및 구버전 UI 탭 이름 간 호환성 강화 매칭 로직
    private bool IsRoomMatch(string mapRoomId, string targetRoomId)
    {
        if (string.IsNullOrEmpty(mapRoomId) || string.IsNullOrEmpty(targetRoomId)) return false;

        string m = NormalizeRoomId(mapRoomId);
        string t = NormalizeRoomId(targetRoomId);

        return m == t;
    }

    // 방 이름 정규화 (구버전 씬 탭 식별자와 DB 정본 식별자 자동 변환)
    private string NormalizeRoomId(string originalId)
    {
        if (string.IsNullOrEmpty(originalId)) return "";

        string normalized = originalId.Trim().ToLower();

        // 접두어 제거
        if (normalized.StartsWith("room_"))
        {
            normalized = normalized.Substring(5);
        }

        // 구버전 클라이언트 ID -> DB 정본 ID 자동 매핑
        switch (normalized)
        {
            case "room": 
            case "waiting": 
                return "stay"; // room_room, room_waiting -> room_stay (숙박실)

            case "panel": 
            case "corridor": 
                return "panel"; // 배전반/복도

            default: 
                return normalized;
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

        // 1. 플레이어가 아이템을 주운 순서(acquiredItemIds)대로 아이템 객체를 추출합니다.
        var acquiredRoomItems = acquiredItemIds
            .Select(id => cachedAllItems.FirstOrDefault(x => x.item_id == id))
            .Where(item => item != null && !string.IsNullOrEmpty(item.room_id) && IsRoomMatch(item.room_id, targetRoomId))
            .ToList();

        int spawnedCount = 0;

        // 2. 획득한 순서대로 슬롯을 차곡차곡 생성합니다.
        foreach (var currentItem in acquiredRoomItems)
        {
            if (itemSlotPrefab != null)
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
                        // 아이템 ID별 요약 문구 지정 (UNITY-199 정본 인물명 반영 및 UNITY-195 fire_extinguisher 키값 수정)
                        switch (currentItem.item_id)
                        {
                            case "alimony": summaryDesc = "채원장의 위자료 문서..."; break;
                            case "credit_card": summaryDesc = "한미녀가 사용하던 지갑 속 카드들..."; break;
                            case "deposit": summaryDesc = "장심사의 사무실 금고에서 나온..."; break;
                            case "dress": summaryDesc = "바닥에 흩어져 있거나 걸려 있던..."; break;
                            case "endorphin": summaryDesc = "노트북 내에 숨겨진 비밀 폴더..."; break;
                            case "energy_drink": summaryDesc = "김백조의 메이크업 박스 속에..."; break;
                            case "engagement": summaryDesc = "서열 3위 재벌가 딸과의..."; break;
                            case "fire_extinguisher": summaryDesc = "범행 현장에 배치되어 있던..."; break; // UNITY-195 수정 (fire extinguisher -> fire_extinguisher)
                            case "glass_chop": summaryDesc = "짐 보관소 바닥에 어지럽게 널린..."; break;
                            case "hong_notebook": summaryDesc = "프레스룸에 있던 정기자의 노트북..."; break;
                            case "insulin": summaryDesc = "한미녀의 숙소 서랍장에서 발견된..."; break;
                            case "loan_contract": summaryDesc = "채원장의 대출 계약서..."; break;
                            case "makeup_bag": summaryDesc = "피해자의 분장 책상 아래에서..."; break;
                            case "name_card": summaryDesc = "살인 현장인 짐 보관소 바닥에서..."; break;
                            case "paparazzi": summaryDesc = "장심사 사무실 금고에서 나온 사진..."; break;
                            case "park_diary": summaryDesc = "완벽하게 아름다운 여자가 되고..."; break;
                            case "park_sp": summaryDesc = "한미녀의 휴대폰 속 저장 목록..."; break;
                            case "park_tb": summaryDesc = "피해자가 인터넷 카페에 올린..."; break;
                            case "shoulder_girdle": summaryDesc = "피해자의 목에 걸려 있던 어깨띠..."; break;
                            case "stocking": summaryDesc = "정기자의 장비 가방에서 발견된..."; break;
                            case "training": summaryDesc = "채원장의 차량 다이어리에서..."; break;
                            case "victim_sp": summaryDesc = "바닥에 배터리가 분리된 채 떨어진..."; break;
                            case "yearbook": summaryDesc = "한미녀가 소지하고 있던..."; break;

                            default:
                                if (fullDesc.Length > 13)
                                {
                                    summaryDesc = fullDesc.Substring(0, 13) + "...";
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

        // 3. 남은 빈 슬롯 채우기 (총 6개 슬롯 유지)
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

        // 4. 탭 진입 시 가장 먼저 획득했던 첫 번째 아이템의 상세 정보를 자동으로 띄웁니다.
        if (acquiredRoomItems.Count > 0)
        {
            var firstItem = acquiredRoomItems[0];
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
                if (audioSource != null)
                {
                    AudioClip clipToPlay = detailPopupOpenClip != null ? detailPopupOpenClip : tabSwitchClip;
                    if (clipToPlay != null)
                    {
                        audioSource.PlayOneShot(clipToPlay);
                    }
                }

                if (mapping.subDetailPanelObject != null)
                {
                    GameObject targetSubPanel = mapping.subDetailPanelObject;
                    targetSubPanel.SetActive(true);
                    targetSubPanel.transform.SetAsLastSibling();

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
                            targetSubPanel.SetActive(false);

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