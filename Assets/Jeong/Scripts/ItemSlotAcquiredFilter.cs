using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 심문 아이템 선택 창에서 아직 획득하지 않은 증거 슬롯을 숨긴다 (Docs/Specs/Item_Slot_Acquired_Filter.md 3장).
/// 한지호의 ItemInventoryManager·ItemSlot(Assets/Jiho)은 고치지 않고, 창이 열릴 때 켜지는 오브젝트에 이 컴포넌트를 덧붙인다.
/// 판단 근거는 EvidenceState(서버 is_acquired) 하나뿐이고 새 HTTP 호출은 만들지 않는다.
/// EvidenceState 가 없거나 아직 서버를 못 읽었으면 아무것도 숨기지 않는다 — 목록이 비면 증거를 아예 못 내기 때문이다(명세 3-2).
/// 서버의 NOT_ACQUIRED 거절은 2차 방어로 그대로 둔다. ItemInventoryManager 가 is_acquired 를 직접 보게 되면 이 컴포넌트를 떼면 된다.
/// </summary>
public class ItemSlotAcquiredFilter : MonoBehaviour
{
    [Tooltip("비어 있으면 같은 오브젝트, 없으면 부모에서 찾는다")]
    [SerializeField] private ItemInventoryManager inventoryManager;
    [Tooltip("끄면 숨기지 않고 버튼만 잠근다 (시연 중 되돌리는 스위치)")]
    [SerializeField] private bool hideUnacquired = true;
    [Tooltip("한지호 쪽 슬롯 바인딩이 끝난 뒤 한 번 더 적용하기까지의 프레임 수")]
    [SerializeField] private int applyDelayFrames = 1;

    private EvidenceState subscribedState;
    private Coroutine delayedApplyRoutine;

    // 창을 열 때마다 한 줄만 찍기 위한 마지막 로그 값 (OnEnable 에서 초기화)
    private int loggedVisible = -1;
    private int loggedHidden = -1;

    private void Awake()
    {
        if (inventoryManager == null) inventoryManager = GetComponent<ItemInventoryManager>();
        if (inventoryManager == null) inventoryManager = GetComponentInParent<ItemInventoryManager>(true);
        if (inventoryManager == null) Debug.LogWarning("[ItemSlotAcquiredFilter] ItemInventoryManager 를 찾지 못해 필터를 적용하지 않습니다.", this);
    }

    // 창이 열릴 때마다: 지금 아는 값으로 한 번 적용 → 서버 재조회 요청 → 바인딩이 끝났을 프레임에 한 번 더.
    // 응답이 오면 OnChanged 로 다시 적용한다.
    private void OnEnable()
    {
        loggedVisible = -1;
        loggedHidden = -1;

        Subscribe();
        Apply();

        EvidenceState.Instance?.Refresh();

        if (delayedApplyRoutine != null) StopCoroutine(delayedApplyRoutine);
        delayedApplyRoutine = StartCoroutine(DelayedApplyRoutine());
    }

    private void OnDisable()
    {
        if (delayedApplyRoutine != null)
        {
            StopCoroutine(delayedApplyRoutine);
            delayedApplyRoutine = null;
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

    private IEnumerator DelayedApplyRoutine()
    {
        for (int i = 0; i < applyDelayFrames; i++) yield return null;
        delayedApplyRoutine = null;

        Subscribe(); // EvidenceState 가 늦게 생긴 경우
        Apply();
    }

    /// <summary>
    /// 슬롯마다 itemId 로 획득 여부를 보고 숨기거나 되돌린다.
    /// EvidenceState 가 없거나 IsReady == false 면 아무것도 건드리지 않는다(전부 보이는 상태 유지).
    /// </summary>
    public void Apply()
    {
        if (inventoryManager == null) return;

        List<ItemSlot> slots = inventoryManager.prePlacedSlots;
        if (slots == null) return;

        EvidenceState state = EvidenceState.Instance;
        if (state == null || !state.IsReady) return;

        int visible = 0;
        int hidden = 0;

        for (int i = 0; i < slots.Count; i++)
        {
            ItemSlot slot = slots[i];
            if (slot == null) continue;
            // 아직 서버 응답이 오기 전인 슬롯은 판단할 근거가 없다 (명세 3-2)
            if (string.IsNullOrWhiteSpace(slot.itemId)) continue;

            if (state.IsAcquired(slot.itemId))
            {
                Show(slot);
                visible++;
            }
            else
            {
                Hide(slot);
                hidden++;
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

    private void Hide(ItemSlot slot)
    {
        Deselect(slot);

        if (hideUnacquired)
        {
            if (slot.gameObject.activeSelf) slot.gameObject.SetActive(false);
        }
        else
        {
            if (!slot.gameObject.activeSelf) slot.gameObject.SetActive(true);
            if (slot.slotButton != null) slot.slotButton.interactable = false;
        }
    }

    // 숨기려는 슬롯이 선택돼 있었으면 선택을 푼다.
    // ItemSlot 은 선택된 슬롯을 private static 으로 들고 있어 밖에서 지울 수 없으므로,
    // 공개 메서드 OnSlotClicked() 로 토글을 되돌린다(그 안에서 HideNotice·ClearSelectedItem 까지 불린다).
    // 그 경로가 막혀 있으면(isUsed·매니저 없음) 표시만 내리고 ChatManager 를 직접 정리한다.
    private void Deselect(ItemSlot slot)
    {
        if (!slot.isSelected) return;

        if (!slot.isUsed && slot.inventoryManager != null)
        {
            slot.OnSlotClicked();
            if (!slot.isSelected) return;
        }

        slot.isSelected = false;
        ChatManager chat = inventoryManager.chatManager != null
            ? inventoryManager.chatManager
            : FindObjectOfType<ChatManager>(true);
        if (chat != null) chat.ClearSelectedItem();
        inventoryManager.HideNotice();
    }
}
