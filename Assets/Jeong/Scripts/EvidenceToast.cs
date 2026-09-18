using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// 증거 획득 안내 (Docs/Specs/Evidence_Acquisition.md 4-3). 씬에 1개.
/// - EvidenceState.OnAcquired: item_name 을 format 으로 seconds 동안 표시. 겹치면 마지막 것으로 교체.
/// - EvidenceState.OnChanged: pickupRoot 아래의 모든 EvidencePickup(비활성 포함)을 획득 여부에 맞춰 켜고 끈다.
///   "다시 하기" 뒤 현장의 증거가 되살아나게 하는 부모 단위 처리다 (꺼진 오브젝트는 스스로 이벤트를 못 받는다).
/// </summary>
public class EvidenceToast : MonoBehaviour
{
    [Header("표시")]
    [SerializeField] private TMP_Text label;
    [SerializeField] private float seconds = 2f;
    [SerializeField] private string format = "「{0}」 확보";

    [Header("현장 증거 동기화")]
    [Tooltip("이 아래의 EvidencePickup 을 획득 여부에 맞춰 활성/비활성한다. 비어 있으면 씬 전체(비활성 포함)를 대상으로 한다")]
    [SerializeField] private Transform pickupRoot;

    private bool subscribed;
    private Coroutine hideRoutine;

    private void OnEnable()
    {
        TrySubscribe();
        HideLabel();
    }

    private void Start()
    {
        // EvidenceState 의 Awake 가 이보다 늦었을 수 있으므로 한 번 더
        TrySubscribe();
    }

    private void Update()
    {
        if (!subscribed) TrySubscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }
    }

    // ---------------------------------------------------------------
    // 구독
    // ---------------------------------------------------------------

    private void TrySubscribe()
    {
        if (subscribed || EvidenceState.Instance == null) return;
        EvidenceState.Instance.OnAcquired += HandleAcquired;
        EvidenceState.Instance.OnChanged += HandleChanged;
        subscribed = true;

        // 이미 준비돼 있으면 (구역 재진입 등) 바로 한 번 맞춘다
        if (EvidenceState.Instance.IsReady) SyncPickups();
    }

    private void Unsubscribe()
    {
        if (!subscribed) return;
        if (EvidenceState.Instance != null)
        {
            EvidenceState.Instance.OnAcquired -= HandleAcquired;
            EvidenceState.Instance.OnChanged -= HandleChanged;
        }
        subscribed = false;
    }

    // ---------------------------------------------------------------
    // 안내 표시
    // ---------------------------------------------------------------

    private void HandleAcquired(string itemId)
    {
        string itemName = itemId;
        if (EvidenceState.Instance != null && EvidenceState.Instance.TryGetItem(itemId, out EvidenceItem item)
            && !string.IsNullOrEmpty(item.item_name))
        {
            itemName = item.item_name;
        }

        string text;
        try
        {
            text = string.Format(format, itemName);
        }
        catch (System.FormatException)
        {
            Debug.LogWarning($"[EvidenceToast] format 이 잘못됐습니다: \"{format}\"");
            text = itemName;
        }

        Show(text);
    }

    private void Show(string text)
    {
        if (label == null)
        {
            Debug.Log($"[EvidenceToast] (label 미연결) {text}");
            return;
        }

        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        label.text = text;
        label.gameObject.SetActive(true);

        if (seconds > 0f && isActiveAndEnabled)
        {
            hideRoutine = StartCoroutine(HideAfter(seconds));
        }
    }

    private IEnumerator HideAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        hideRoutine = null;
        HideLabel();
    }

    private void HideLabel()
    {
        if (label == null) return;
        label.text = "";
        label.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------
    // 현장 증거 활성/비활성 동기화
    // ---------------------------------------------------------------

    private void HandleChanged()
    {
        SyncPickups();
    }

    private void SyncPickups()
    {
        EvidenceState state = EvidenceState.Instance;
        if (state == null || !state.IsReady) return;

        EvidencePickup[] pickups = pickupRoot != null
            ? pickupRoot.GetComponentsInChildren<EvidencePickup>(true)
            : FindObjectsOfType<EvidencePickup>(true);

        foreach (EvidencePickup pickup in pickups)
        {
            if (pickup == null) continue;
            bool acquired = state.IsAcquired(pickup.ItemId);
            bool shouldBeActive = !(acquired && pickup.HideWhenAcquired);
            if (pickup.gameObject.activeSelf != shouldBeActive)
            {
                pickup.gameObject.SetActive(shouldBeActive);
            }
        }
    }
}
