using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 심문 아이템 선택 창에서 아직 획득하지 않은 증거 슬롯을 숨긴다 (Docs/Specs/Item_Slot_Acquired_Filter.md 3장).
/// 한지호의 ItemInventoryManager·ItemSlot(Assets/Jiho)은 고치지 않고, 창이 열릴 때 켜지는 오브젝트에 이 컴포넌트를 덧붙인다.
///
/// 슬롯의 itemId 에 기대지 않는다 (S3 D1·D2, 2026-09-23). 씬의 ItemSlot 23개는 itemId 가 옛 값
/// "fire extinguisher"(공백)로 직렬화돼 있어, 한지호 Setup 이 끝나기 전에는 전부 미획득으로 판정됐다.
/// 그래서 SuspectSelectRoundGate 와 같은 방식으로 이 컴포넌트가 GET /api/inventory 를 직접 받아
/// "슬롯 i = 응답 i" 매핑(item_id 목록)을 들고, 그 매핑으로 판정한다. 한지호 ItemInventoryManager 도
/// 같은 응답을 같은 순서로 슬롯에 채우므로(ItemInventoryManager.cs:95~109) 전제가 같다.
///
/// 획득 여부의 근거는 EvidenceState 하나뿐이다. 매핑 응답에도 is_acquired 가 있지만 일부러 쓰지 않는다 —
/// 근거가 둘이면 어긋난다. 직접 받은 응답은 "어떤 슬롯이 어떤 증거인가" 에만 쓴다.
/// 매핑을 아직 못 받았거나, EvidenceState 가 없거나 IsReady == false 면 아무것도 숨기지 않는다(명세 3-2) —
/// 목록이 비면 증거를 아예 못 내기 때문이다.
/// 서버의 NOT_ACQUIRED 거절은 2차 방어로 그대로 둔다. ItemInventoryManager 가 is_acquired 를 직접 보게 되면 이 컴포넌트를 떼면 된다.
/// </summary>
public class ItemSlotAcquiredFilter : MonoBehaviour
{
    [Tooltip("비어 있으면 같은 오브젝트, 없으면 부모에서 찾는다")]
    [SerializeField] private ItemInventoryManager inventoryManager;
    [Tooltip("끄면 숨기지 않고 버튼만 잠근다 (시연 중 되돌리는 스위치)")]
    [SerializeField] private bool hideUnacquired = true;

    [Header("서버 (슬롯↔증거 매핑 전용)")]
    [SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000";
    private const string InventoryEndpoint = "/api/inventory";

    // 슬롯 i 의 item_id. 한 번도 받지 못했으면 null. 창을 다시 열어도 지우지 않는다(받은 매핑은 재사용)
    private List<string> slotItemIds;

    private EvidenceState subscribedState;
    private Coroutine fetchRoutine;

    // 창을 열 때마다 한 줄만 찍기 위한 마지막 로그 값 (OnEnable 에서 초기화)
    private int loggedVisible = -1;
    private int loggedHidden = -1;
    // 선택을 풀 수 없어 숨기지 못한 슬롯 경고는 창마다 한 번만 찍는다 (S3 D3)
    private bool warnedStuckSelection;

    [System.Serializable]
    private class InventoryRow
    {
        public string item_id;
    }

    [System.Serializable]
    private class InventoryResponse
    {
        public bool success;
        public List<InventoryRow> inventory;
    }

    private void Awake()
    {
        if (inventoryManager == null) inventoryManager = GetComponent<ItemInventoryManager>();
        if (inventoryManager == null) inventoryManager = GetComponentInParent<ItemInventoryManager>(true);
        if (inventoryManager == null) Debug.LogWarning("[ItemSlotAcquiredFilter] ItemInventoryManager 를 찾지 못해 필터를 적용하지 않습니다.", this);
    }

    // 창이 열릴 때마다: 이미 아는 매핑으로 한 번 적용 → 매핑과 획득 목록을 각각 다시 받는다.
    // 응답이 오면 FetchSlotOrderRoutine 끝과 EvidenceState.OnChanged 에서 다시 적용한다.
    private void OnEnable()
    {
        loggedVisible = -1;
        loggedHidden = -1;
        warnedStuckSelection = false;

        Subscribe();
        Apply();

        EvidenceState.Instance?.Refresh();

        if (fetchRoutine != null) StopCoroutine(fetchRoutine);
        fetchRoutine = StartCoroutine(FetchSlotOrderRoutine());
    }

    private void OnDisable()
    {
        if (fetchRoutine != null)
        {
            StopCoroutine(fetchRoutine);
            fetchRoutine = null;
        }
        if (subscribedState != null) subscribedState.OnChanged -= Apply;
        subscribedState = null;
    }

    private void Subscribe()
    {
        EvidenceState state = EvidenceState.Instance;
        if (state == null || state == subscribedState) return;
        if (subscribedState != null) subscribedState.OnChanged -= Apply;
        state.OnChanged += Apply;
        subscribedState = state;
    }

    // 슬롯↔증거 매핑을 직접 받는다. 실패하면 이전 매핑을 그대로 두고(한 번도 못 받았으면 계속 null) 아무것도 숨기지 않는다.
    private IEnumerator FetchSlotOrderRoutine()
    {
        string url = serverBaseUrl.TrimEnd('/') + InventoryEndpoint;
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 10;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                InventoryResponse data = null;
                try { data = JsonUtility.FromJson<InventoryResponse>(request.downloadHandler.text); }
                catch (System.Exception e) { Debug.LogWarning($"[ItemSlotAcquiredFilter] 증거 목록 해석 실패: {e.Message}"); }

                if (data != null && data.success && data.inventory != null)
                {
                    List<string> ids = new List<string>();
                    foreach (InventoryRow row in data.inventory) ids.Add(row != null ? row.item_id : null);
                    slotItemIds = ids;
                }
            }
            else
            {
                Debug.LogWarning($"[ItemSlotAcquiredFilter] 증거 목록 조회 실패 (숨기지 않음): {request.error}");
            }
        }
        fetchRoutine = null;

        Subscribe(); // EvidenceState 가 늦게 생긴 경우
        Apply();
    }

    /// <summary>
    /// 슬롯 i 의 증거 id(직접 받은 매핑)로 획득 여부를 보고 숨기거나 되돌린다.
    /// 매핑이 없거나, EvidenceState 가 없거나 IsReady == false 면 아무것도 건드리지 않는다(전부 보이는 상태 유지).
    /// </summary>
    public void Apply()
    {
        if (inventoryManager == null) return;

        List<ItemSlot> slots = inventoryManager.prePlacedSlots;
        if (slots == null) return;

        if (slotItemIds == null) return;

        EvidenceState state = EvidenceState.Instance;
        if (state == null || !state.IsReady) return;

        int visible = 0;
        int hidden = 0;

        for (int i = 0; i < slots.Count; i++)
        {
            ItemSlot slot = slots[i];
            if (slot == null) continue;

            // 매핑에 없는 슬롯(응답보다 슬롯이 많다)은 판단할 근거가 없다
            string itemId = i < slotItemIds.Count ? slotItemIds[i] : null;
            if (string.IsNullOrWhiteSpace(itemId)) continue;

            if (state.IsAcquired(itemId))
            {
                Show(slot);
                visible++;
            }
            else if (TryHide(slot))
            {
                hidden++;
            }
            else
            {
                visible++; // 숨기지 못하고 잠근 채 남긴 슬롯 (hideUnacquired = false 이거나 S3 D3)
            }
        }

        if (visible != loggedVisible || hidden != loggedHidden)
        {
            loggedVisible = visible;
            loggedHidden = hidden;
            Debug.Log($"[ItemSlotAcquiredFilter] 보임 {visible} / 숨김 {hidden}");
        }
    }

    private void Show(ItemSlot slot)
    {
        if (!slot.gameObject.activeSelf) slot.gameObject.SetActive(true);
        // 이미 낸 증거(isUsed)의 잠금은 한지호 쪽 규칙이므로 그대로 따른다
        if (slot.slotButton != null) slot.slotButton.interactable = !slot.isUsed;
    }

    /// <summary>미획득 슬롯을 처리한다. 실제로 숨겼으면 true, 보이는 채로 잠갔으면 false.</summary>
    private bool TryHide(ItemSlot slot)
    {
        // 선택을 풀 수 없는 슬롯은 숨기지 않는다 (S3 D3): 화면에서 사라지면 플레이어가 그 선택을 손댈 수 없다.
        // 보이는 채로 버튼만 잠근다.
        if (slot.isSelected && !TryDeselect(slot))
        {
            if (!warnedStuckSelection)
            {
                warnedStuckSelection = true;
                Debug.LogWarning($"[ItemSlotAcquiredFilter] 선택을 풀 수 없어 숨기지 않고 잠급니다: {slot.name} (isUsed={slot.isUsed})", slot);
            }
            LockVisible(slot);
            return false;
        }

        if (!hideUnacquired)
        {
            LockVisible(slot);
            return false;
        }

        if (slot.gameObject.activeSelf) slot.gameObject.SetActive(false);
        return true;
    }

    private void LockVisible(ItemSlot slot)
    {
        if (!slot.gameObject.activeSelf) slot.gameObject.SetActive(true);
        if (slot.slotButton != null) slot.slotButton.interactable = false;
    }

    // 숨기려는 슬롯이 선택돼 있으면 선택을 푼다.
    // ItemSlot 은 선택된 슬롯을 private static(currentSelectedSlot)으로 들고 있어 밖에서 지울 수 없으므로,
    // 공개 메서드 OnSlotClicked() 로 토글을 되돌리는 정상 경로만 쓴다(그 안에서 HideNotice·ClearSelectedItem 까지 불린다).
    // 그 경로가 막혀 있으면(isUsed·매니저 없음·다른 슬롯이 선택된 상태) false 를 돌려주고 숨기지 않는다.
    private bool TryDeselect(ItemSlot slot)
    {
        if (!slot.isSelected) return true;
        if (slot.isUsed || slot.inventoryManager == null) return false;

        slot.OnSlotClicked();
        return !slot.isSelected;
    }
}
