using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// 수첩의 마지막 탭 — 용의자 상세보기. 왼쪽 버튼 5개로 고르면 오른쪽에 초상화·이름·프로필·관계를 보여 준다.
/// 명세: Docs/Specs/Suspect_Portraits_Notebook.md 5장 (UNITY-222)
///
/// 김서연의 NotebookManager 는 고치지 않는다 — 공개 API(OpenNotebook / SwitchTab / tabPages)만 쓴다.
/// 이 컴포넌트는 탭 '페이지' 오브젝트에 붙인다(페이지가 켜질 때 OnEnable 로 목록을 받는다).
/// 문구는 서버 값(profile·relations)을 그대로 보여 준다 — 다듬기는 다음 작업 (명세 2-5, 7장).
/// </summary>
public class SuspectNotebookTab : MonoBehaviour
{
    [Header("수첩")]
    [Tooltip("비어 있으면 부모에서 찾는다")]
    [SerializeField] private NotebookManager notebookManager;
    [Tooltip("이 탭의 인덱스. -1 이면 NotebookManager.tabPages 에서 자기 위치를 찾아 쓴다")]
    [SerializeField] private int tabIndex = -1;

    [Header("왼쪽 용의자 목록")]
    [SerializeField] private Button[] suspectButtons;
    [Tooltip("선택: 버튼 글자. 비어 있으면 건드리지 않는다")]
    [SerializeField] private TMP_Text[] suspectButtonLabels;

    [Header("오른쪽 상세")]
    [SerializeField] private Image portraitImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text profileText;
    [SerializeField] private TMP_Text relationsText;
    [Tooltip("선택: 서버를 못 읽었을 때 안내")]
    [SerializeField] private TMP_Text emptyText;

    [Header("서버 / 리소스")]
    [SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000";
    [Tooltip("Resources 아래 초상화 폴더. <폴더>/<suspect_id> 로 찾는다")]
    [SerializeField] private string portraitResourceFolder = "SuspectPortraits";

    private const string SuspectsEndpoint = "/api/suspects";
    private const string LoadFailedMessage = "용의자 정보를 불러오지 못했습니다.";

    [System.Serializable]
    private class SuspectRow
    {
        public string suspect_id;
        public string name;
        public string profile;
        public string relations;
    }

    [System.Serializable]
    private class SuspectsResponse
    {
        public bool success;
        public List<SuspectRow> suspects;
    }

    // 한 번 받으면 보관한다. 다시 받으려면 Refresh()
    private List<SuspectRow> suspects;
    private Coroutine fetchRoutine;

    // 마지막으로 보던 용의자. 처음 열면 0 번 (명세 5-3)
    private int selectedIndex = 0;

    // OpenFor 로 들어왔는데 목록이 아직 없을 때 기억해 두는 id (명세 5-5)
    private string pendingSuspectId;

    // suspect_id → 초상화. 없는 것도 null 로 넣어 두어 Resources.Load 를 반복하지 않는다
    private readonly Dictionary<string, Sprite> portraitCache = new Dictionary<string, Sprite>();

    private int resolvedTabIndex = -1;
    private bool buttonsWired;

    private void Awake()
    {
        ResolveNotebookManager();
        WireButtons();
    }

    private void OnEnable()
    {
        ResolveNotebookManager();
        WireButtons();

        if (suspects != null)
        {
            ApplyPendingOrSelection();
            return;
        }

        if (fetchRoutine == null) fetchRoutine = StartCoroutine(FetchRoutine());
    }

    private void OnDisable()
    {
        if (fetchRoutine != null)
        {
            StopCoroutine(fetchRoutine);
            fetchRoutine = null;
        }
    }

    /// <summary>
    /// 밖에서 이 탭을 여는 길: 수첩을 열고, 이 탭으로 바꾸고, 그 용의자를 보여 준다 (명세 5-5).
    /// 목록을 아직 못 받았으면 받은 뒤에 선택한다. 이번 범위에서 부르는 곳은 없다.
    /// 탭이 열린 채 이전 조회가 실패한 상태에서는 재조회하지 않는다 — UNITY-71 연결 때 고칠 것 (S3 D2).
    /// </summary>
    public void OpenFor(string suspectId)
    {
        pendingSuspectId = suspectId;

        ResolveNotebookManager();
        if (notebookManager == null)
        {
            Debug.LogWarning("[SuspectNotebookTab] NotebookManager 를 찾지 못해 수첩을 열지 못했습니다.", this);
            return;
        }

        notebookManager.OpenNotebook();

        int index = ResolveTabIndex();
        if (index >= 0) notebookManager.SwitchTab(index);
        else Debug.LogWarning("[SuspectNotebookTab] 이 페이지가 NotebookManager.tabPages 에 없습니다. tabIndex 를 인스펙터에 직접 넣으세요.", this);

        // SwitchTab 이 페이지를 켰으면 OnEnable 이 처리한다. 이미 켜져 있었으면 여기서 처리한다.
        if (isActiveAndEnabled && suspects != null) ApplyPendingOrSelection();
    }

    /// <summary>목록을 버리고 서버에서 다시 받는다</summary>
    public void Refresh()
    {
        suspects = null;
        if (!isActiveAndEnabled) return;

        if (fetchRoutine != null) StopCoroutine(fetchRoutine);
        fetchRoutine = StartCoroutine(FetchRoutine());
    }

    private IEnumerator FetchRoutine()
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
                catch (System.Exception e) { Debug.LogWarning($"[SuspectNotebookTab] 용의자 목록 해석 실패: {e.Message}"); }

                if (data != null && data.success && data.suspects != null) suspects = data.suspects;
                else Debug.LogWarning("[SuspectNotebookTab] 용의자 목록 응답이 비었습니다.");
            }
            else
            {
                Debug.LogWarning($"[SuspectNotebookTab] 용의자 목록 조회 실패: {request.error}");
            }
        }
        fetchRoutine = null;

        if (suspects == null)
        {
            // 실패: 안내만 띄우고 버튼은 그대로 둔다. 다시 열면 한 번 더 시도한다 (명세 5-4)
            SetEmptyMessage(LoadFailedMessage);
            yield break;
        }

        SetEmptyMessage(null);
        ApplyLabels();
        ApplyPendingOrSelection();
    }

    private void ApplyPendingOrSelection()
    {
        if (suspects == null) return;

        ApplyLabels();

        if (!string.IsNullOrEmpty(pendingSuspectId))
        {
            string requested = pendingSuspectId;
            pendingSuspectId = null;

            int index = IndexOfSuspect(requested);
            if (index >= 0)
            {
                Show(index);
                return;
            }
            Debug.LogWarning($"[SuspectNotebookTab] 용의자 '{requested}' 를 목록에서 찾지 못했습니다.");
        }

        Show(selectedIndex);
    }

    private int IndexOfSuspect(string suspectId)
    {
        for (int i = 0; i < suspects.Count; i++)
        {
            if (suspects[i] != null && suspects[i].suspect_id == suspectId) return i;
        }
        return -1;
    }

    /// <summary>용의자 i 를 오른쪽에 보여 준다 (명세 5-2)</summary>
    public void Show(int index)
    {
        if (suspects == null || suspects.Count == 0) return;
        if (index < 0 || index >= suspects.Count) index = 0;

        selectedIndex = index;
        SuspectRow row = suspects[index];
        if (row == null) return;

        if (nameText != null) nameText.text = row.name ?? "";
        if (profileText != null) profileText.text = row.profile ?? "";
        if (relationsText != null) relationsText.text = row.relations ?? "";

        if (portraitImage != null)
        {
            Sprite portrait = LoadPortrait(row.suspect_id);
            if (portrait != null)
            {
                portraitImage.sprite = portrait;
                portraitImage.enabled = true;
            }
            else
            {
                portraitImage.enabled = false;
            }
        }
    }

    private void ApplyLabels()
    {
        if (suspects == null || suspectButtonLabels == null) return;

        for (int i = 0; i < suspectButtonLabels.Length; i++)
        {
            if (suspectButtonLabels[i] == null) continue;
            if (i >= suspects.Count || suspects[i] == null) continue;
            suspectButtonLabels[i].text = suspects[i].name ?? "";
        }
    }

    private void WireButtons()
    {
        if (buttonsWired || suspectButtons == null) return;

        for (int i = 0; i < suspectButtons.Length; i++)
        {
            if (suspectButtons[i] == null) continue;
            int index = i;
            suspectButtons[i].onClick.AddListener(() => Show(index));
        }
        buttonsWired = true;
    }

    private void SetEmptyMessage(string message)
    {
        if (emptyText == null) return;

        emptyText.text = message ?? "";
        emptyText.gameObject.SetActive(!string.IsNullOrEmpty(message));
    }

    private Sprite LoadPortrait(string suspectId)
    {
        if (string.IsNullOrEmpty(suspectId)) return null;
        if (portraitCache.TryGetValue(suspectId, out Sprite cached)) return cached;

        string folder = string.IsNullOrEmpty(portraitResourceFolder) ? "" : portraitResourceFolder.Trim('/') + "/";
        Sprite sprite = Resources.Load<Sprite>($"{folder}{suspectId}");
        if (sprite == null) Debug.Log($"[SuspectNotebookTab] 초상화 없음: Resources/{folder}{suspectId}. 초상화 Image 를 끕니다.");
        portraitCache[suspectId] = sprite;
        return sprite;
    }

    private void ResolveNotebookManager()
    {
        if (notebookManager == null) notebookManager = GetComponentInParent<NotebookManager>(true);
        if (notebookManager == null) notebookManager = FindObjectOfType<NotebookManager>();
    }

    /// <summary>인스펙터 tabIndex 가 -1 이면 tabPages 에서 자기 페이지 위치를 찾는다</summary>
    private int ResolveTabIndex()
    {
        if (tabIndex >= 0) return tabIndex;
        if (resolvedTabIndex >= 0) return resolvedTabIndex;
        if (notebookManager == null || notebookManager.tabPages == null) return -1;

        for (int i = 0; i < notebookManager.tabPages.Length; i++)
        {
            if (notebookManager.tabPages[i] == gameObject)
            {
                resolvedTabIndex = i;
                return i;
            }
        }
        return -1;
    }
}
