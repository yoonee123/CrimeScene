using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 증거 획득 안내 (Docs/Specs/Evidence_Acquisition.md 4-3). 씬에 1개.
/// - EvidenceState.OnAcquired: item_name 을 format 으로 seconds 동안 표시. 겹치면 마지막 것으로 교체.
/// - EvidenceState.OnChanged: pickupRoot 아래의 모든 EvidencePickup(비활성 포함)을 획득 여부에 맞춰 켜고 끈다.
///   "다시 하기" 뒤 현장의 증거가 되살아나게 하는 부모 단위 처리다 (꺼진 오브젝트는 스스로 이벤트를 못 받는다).
/// - Awake 에서 각 EvidencePickup 의 초기 활성 상태를 기록한다. 처음부터 꺼져 있던 것(가구 안에 숨긴 증거)은
///   이 동기화가 켜지 않는다 — 켜는 일은 FieldInteractable 만 한다 (Docs/Specs/Field_Interaction.md 3-1).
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

    // 씬 로드 때 꺼져 있던 EvidencePickup 들. 여기 있는 것은 SyncPickups 가 절대 켜지 않는다.
    // 기록에 없는 것은 "처음에 켜져 있었다" 로 취급해 기존 동작을 유지한다.
    private readonly HashSet<EvidencePickup> startedHidden = new HashSet<EvidencePickup>();

    private void Awake()
    {
        CaptureInitialActiveState();
    }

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

        foreach (EvidencePickup pickup in CollectPickups())
        {
            if (pickup == null) continue;
            bool acquired = state.IsAcquired(pickup.ItemId);
            bool shouldBeActive = !(acquired && pickup.HideWhenAcquired);

            // 처음부터 꺼져 있던 증거(가구 안에 숨긴 것)는 이 동기화가 켜지 않는다.
            // 켜는 일은 FieldInteractable 만 한다 (Field_Interaction.md 3-1).
            // 숨기는 쪽은 그대로 둔다 — 드러난 뒤 획득하면 여기서 꺼진다.
            if (shouldBeActive && startedHidden.Contains(pickup)) continue;

            if (pickup.gameObject.activeSelf != shouldBeActive)
            {
                pickup.gameObject.SetActive(shouldBeActive);
            }
        }
    }

    // ---------------------------------------------------------------
    // 초기 활성 상태 기록 (Field_Interaction.md 3-1)
    // ---------------------------------------------------------------

    // 숨긴 증거 본인은 비활성이라 자기 Awake 가 돌지 않아 초기 상태를 기록할 수 없다.
    // EvidenceToast 는 상시 활성인 GameManager 에 있어 씬 로드 때 바로 도니 여기서 대신 기록한다.
    // 그 시점에는 플레이어가 아직 어떤 가구도 조작하지 못했으므로 꺼져 있는 것은 모두 "숨긴 것" 이다.
    private void CaptureInitialActiveState()
    {
        startedHidden.Clear();

        foreach (EvidencePickup pickup in CollectPickups())
        {
            if (pickup == null) continue;
            if (!pickup.gameObject.activeSelf) startedHidden.Add(pickup);
        }
    }

    // pickupRoot 가 비활성이어도 GetComponentsInChildren(true) 는 찾아낸다
    private EvidencePickup[] CollectPickups()
    {
        return pickupRoot != null
            ? pickupRoot.GetComponentsInChildren<EvidencePickup>(true)
            : FindObjectsOfType<EvidencePickup>(true);
    }
}
