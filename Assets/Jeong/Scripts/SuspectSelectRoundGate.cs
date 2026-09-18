using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// 용의자 선택 창에서 이번 라운드 질문을 다 쓴 용의자를 회색으로 가리고 누를 수 없게 한다 (Docs/Specs/Interrogation_Rounds.md 4-6).
/// 한지호의 SuspectManager(Assets/Jiho)는 고치지 않고, 선택 창 오브젝트(씬 인스턴스)에 이 컴포넌트를 덧붙인다.
/// 매핑 가정: 슬롯 i = GET /api/suspects 응답 i 번째 (SuspectManager 의 현재 동작과 같은 출처·같은 순서).
/// 서버가 응답하지 않으면 아무것도 가리지 않는다. 그래도 다 쓴 용의자를 부르면 ChatManager 가 질문 0 문구로 입력을 잠그고 돌려보낼 수 있다(2차 방어).
/// 한지호가 선택 창을 직접 회색 처리하게 되면 이 컴포넌트를 떼면 된다.
/// </summary>
public class SuspectSelectRoundGate : MonoBehaviour
{
    [Tooltip("비어 있으면 같은 오브젝트, 없으면 부모에서 찾는다")]
    [SerializeField] private SuspectManager suspectManager;
    [Tooltip("다 쓴 용의자 슬롯의 투명도")]
    [Range(0f, 1f)]
    [SerializeField] private float dimAlpha = 0.35f;
    [Tooltip("선택: 슬롯 안에 통합이 만든 '심문 완료' 표시 오브젝트 이름. 있으면 켜고 끈다")]
    [SerializeField] private string doneLabelName = "";

    [Header("서버")]
    [SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000";
    private const string SuspectsEndpoint = "/api/suspects";

    // SuspectManager 가 찾는 슬롯 안 버튼 이름 (Assets/Jiho/Scripts/SuspectManager.cs)
    private const string InterrogateButtonName = "interrogate_Button";

    // 슬롯 i 의 suspect_id. 이번에 연 창에서 아직 받지 못했으면 null
    private List<string> slotSuspectIds;
    private RoundState subscribedRoundState;
    private Coroutine fetchRoutine;

    [System.Serializable]
    private class SuspectRow
    {
        public string suspect_id;
    }

    [System.Serializable]
    private class SuspectsResponse
    {
        public bool success;
        public List<SuspectRow> suspects;
    }

    private void Awake()
    {
        if (suspectManager == null) suspectManager = GetComponent<SuspectManager>();
        if (suspectManager == null) suspectManager = GetComponentInParent<SuspectManager>(true);
        if (suspectManager == null) Debug.LogWarning("[SuspectSelectRoundGate] SuspectManager 를 찾지 못해 회색 처리를 하지 않습니다.", this);
    }

    // 선택 창이 열릴 때마다: 라운드 상태 재조회 + /api/suspects 직접 한 번. 둘 다 오면 적용한다
    private void OnEnable()
    {
        slotSuspectIds = null;
        RestoreAll(); // 받기 전에는 아무것도 가리지 않는다

        Subscribe();
        RoundState.Instance?.Refresh();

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
        if (subscribedRoundState != null) subscribedRoundState.OnChanged -= Apply;
        subscribedRoundState = null;
    }

    private void Subscribe()
    {
        RoundState round = RoundState.Instance;
        if (round == null || round == subscribedRoundState) return;
        if (subscribedRoundState != null) subscribedRoundState.OnChanged -= Apply;
        round.OnChanged += Apply;
        subscribedRoundState = round;
    }

    private IEnumerator FetchSlotOrderRoutine()
    {
        string url = serverBaseUrl.TrimEnd('/') + SuspectsEndpoint;
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 10;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                SuspectsResponse data = null;
                try { data = JsonUtility.FromJson<SuspectsResponse>(request.downloadHandler.text); }
                catch (System.Exception e) { Debug.LogWarning($"[SuspectSelectRoundGate] 용의자 목록 해석 실패: {e.Message}"); }

                if (data != null && data.success && data.suspects != null)
                {
                    slotSuspectIds = new List<string>();
                    foreach (SuspectRow row in data.suspects) slotSuspectIds.Add(row != null ? row.suspect_id : null);
                }
            }
            else
            {
                Debug.LogWarning($"[SuspectSelectRoundGate] 용의자 목록 조회 실패 (회색 처리 안 함): {request.error}");
            }
        }
        fetchRoutine = null;

        Subscribe(); // RoundState 가 늦게 생긴 경우
        Apply();
    }

    /// <summary>
    /// 슬롯마다 phase == interrogating 이고 questions_left == 0 이면 흐리게·누를 수 없게, 아니면 원래대로.
    /// 둘 중 하나라도 아직 없으면(서버 무응답 포함) 전부 원래대로 둔다.
    /// </summary>
    public void Apply()
    {
        if (suspectManager == null || suspectManager.prePlacedSlots == null) return;

        RoundState round = RoundState.Instance;
        if (slotSuspectIds == null || round == null || !round.IsReady)
        {
            RestoreAll();
            return;
        }

        List<GameObject> slots = suspectManager.prePlacedSlots;
        for (int i = 0; i < slots.Count; i++)
        {
            string suspectId = i < slotSuspectIds.Count ? slotSuspectIds[i] : null;
            bool done = !string.IsNullOrEmpty(suspectId)
                && round.Phase == RoundPhase.Interrogating
                && round.QuestionsLeft(suspectId) == 0;
            SetSlotDone(slots[i], done);
        }
    }

    private void RestoreAll()
    {
        if (suspectManager == null || suspectManager.prePlacedSlots == null) return;
        foreach (GameObject slot in suspectManager.prePlacedSlots) SetSlotDone(slot, false);
    }

    private void SetSlotDone(GameObject slot, bool done)
    {
        if (slot == null) return;

        CanvasGroup group = slot.GetComponent<CanvasGroup>();
        if (group == null)
        {
            if (!done) return; // 원래대로 돌릴 때 굳이 추가하지 않는다
            group = slot.AddComponent<CanvasGroup>();
        }
        group.alpha = done ? dimAlpha : 1f;

        Transform buttonTransform = slot.transform.Find(InterrogateButtonName);
        Button button = buttonTransform != null ? buttonTransform.GetComponent<Button>() : null;
        if (button != null) button.interactable = !done;

        if (!string.IsNullOrEmpty(doneLabelName))
        {
            Transform label = FindDeep(slot.transform, doneLabelName);
            if (label != null && label.gameObject.activeSelf != done) label.gameObject.SetActive(done);
        }
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == name) return child;
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
