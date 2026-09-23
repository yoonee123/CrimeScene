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

    [Header("초상화 (Docs/Specs/Suspect_Portraits_Notebook.md 4장)")]
    [Tooltip("슬롯 안에서 초상화를 넣을 Image 오브젝트 이름")]
    [SerializeField] private string portraitImageName = "Image";
    [Tooltip("Resources 아래 초상화 폴더. <폴더>/<suspect_id> 로 찾는다")]
    [SerializeField] private string portraitResourceFolder = "SuspectPortraits";
    [Tooltip("사진이 없으면 그 Image 를 끈다. false 면 그대로 둔다")]
    [SerializeField] private bool hidePortraitWhenMissing = true;

    [Header("서버")]
    [SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000";
    private const string SuspectsEndpoint = "/api/suspects";

    // SuspectManager 가 찾는 슬롯 안 버튼 이름 (Assets/Jiho/Scripts/SuspectManager.cs)
    private const string InterrogateButtonName = "interrogate_Button";

    // 슬롯 i 의 suspect_id. 한 번도 받지 못했으면 null. 창을 다시 열 때도 지우지 않는다 (S3 F6)
    private List<string> slotSuspectIds;
    private RoundState subscribedRoundState;
    private Coroutine fetchRoutine;

    // suspect_id → 초상화 스프라이트. 없는 것도 null 로 넣어 두어 Resources.Load 를 반복하지 않는다 (명세 4-3)
    private readonly Dictionary<string, Sprite> portraitCache = new Dictionary<string, Sprite>();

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

    // 선택 창이 열릴 때마다: 라운드 상태 재조회 + /api/suspects 직접 한 번. 응답이 오면 다시 적용한다.
    // 응답 전에는 마지막으로 적용한 값을 유지한다 — 열린 직후 다 쓴 용의자를 누르지 못하게 (S3 F6).
    // 이전에 받은 슬롯 순서와 RoundState 캐시가 있으면 그것으로 먼저 적용한다
    private void OnEnable()
    {
        Subscribe();
        ApplyPortraits();
        Apply();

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
        ApplyPortraits();
        Apply();
    }

    /// <summary>
    /// 슬롯마다 자기 suspect_id 의 초상화를 Resources 에서 찾아 넣는다 (명세 4장).
    /// 매핑을 아직 모르면(서버 무응답) 아무것도 건드리지 않는다 — 4-5.
    /// RoundState 와 무관하므로 회색 처리(Apply)와 따로 돈다.
    /// </summary>
    private void ApplyPortraits()
    {
        if (slotSuspectIds == null) return;
        if (suspectManager == null || suspectManager.prePlacedSlots == null) return;
        if (string.IsNullOrEmpty(portraitImageName)) return;

        List<GameObject> slots = suspectManager.prePlacedSlots;
        for (int i = 0; i < slots.Count; i++)
        {
            GameObject slot = slots[i];
            if (slot == null) continue;

            string suspectId = i < slotSuspectIds.Count ? slotSuspectIds[i] : null;
            if (string.IsNullOrEmpty(suspectId)) continue;

            Transform found = FindDeep(slot.transform, portraitImageName);
            Image image = found != null ? found.GetComponent<Image>() : null;
            if (image == null) continue;

            Sprite portrait = LoadPortrait(suspectId);
            if (portrait != null)
            {
                image.sprite = portrait;
                image.enabled = true;
            }
            else if (hidePortraitWhenMissing)
            {
                image.enabled = false;
            }
        }
    }

    private Sprite LoadPortrait(string suspectId)
    {
        if (portraitCache.TryGetValue(suspectId, out Sprite cached)) return cached;

        string folder = string.IsNullOrEmpty(portraitResourceFolder) ? "" : portraitResourceFolder.Trim('/') + "/";
        Sprite sprite = Resources.Load<Sprite>($"{folder}{suspectId}");
        if (sprite == null)
        {
            Debug.Log($"[SuspectSelectRoundGate] 초상화 없음: Resources/{folder}{suspectId}. 슬롯 Image 를 {(hidePortraitWhenMissing ? "끕니다" : "그대로 둡니다")}.");
        }
        portraitCache[suspectId] = sprite;
        return sprite;
    }

    /// <summary>
    /// 슬롯마다 phase == interrogating 이고 questions_left == 0 이면 흐리게·누를 수 없게, 아니면 원래대로.
    /// 둘 중 하나라도 아직 없으면(서버 무응답 포함) 마지막으로 적용한 값을 그대로 둔다 — 한 번도 적용하지 않았으면 아무것도 가리지 않은 상태다.
    /// </summary>
    public void Apply()
    {
        if (suspectManager == null || suspectManager.prePlacedSlots == null) return;

        RoundState round = RoundState.Instance;
        if (slotSuspectIds == null || round == null || !round.IsReady) return;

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
