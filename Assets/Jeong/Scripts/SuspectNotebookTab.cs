using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// 수첩의 마지막 탭 — 용의자 상세보기. 목록 5줄에서 고르면 상세 자리에 초상화·이름·프로필·관계를 보여 준다.
/// 명세: Docs/Specs/Suspect_Portraits_Notebook.md 5장 (UNITY-222), Docs/Specs/Suspect_Notebook_Layout.md 3장 (UNITY-224)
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

    [Header("용의자 목록")]
    [SerializeField] private Button[] suspectButtons;
    [Tooltip("선택: 버튼 글자. 비어 있으면 건드리지 않는다")]
    [SerializeField] private TMP_Text[] suspectButtonLabels;
    [Tooltip("선택: 목록 줄 썸네일. 버튼과 같은 순서. 초상화가 없으면 그 Image 를 끈다")]
    [SerializeField] private Image[] suspectButtonIcons;
    [Tooltip("선택: 목록 줄 한 줄 요약(프로필의 마침표 뒤 나머지). 비어 있으면 건드리지 않는다")]
    [SerializeField] private TMP_Text[] subtitleTexts;

    [Header("상세")]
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
    private const int SummaryMaxLength = 24;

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
    // 에디터 도메인 리로드(Play 진입)를 지나면 빈 리스트로 되살아나므로 null 만 보지 않는다 (UNITY-224 D-A)
    private List<SuspectRow> suspects;
    private Coroutine fetchRoutine;

    /// <summary>쓸 수 있는 목록을 이미 들고 있는가. 비어 있으면 없는 것으로 본다 (도메인 리로드 대응)</summary>
    private bool HasSuspects => suspects != null && suspects.Count > 0;

    // 마지막으로 보던 용의자. 처음 열면 0 번 (명세 5-3)
    private int selectedIndex = 0;

    // OpenFor 로 들어왔는데 목록이 아직 없을 때 기억해 두는 id (명세 5-5)
    private string pendingSuspectId;

    // suspect_id → 초상화. 없는 것도 null 로 넣어 두어 Resources.Load 를 반복하지 않는다
    private readonly Dictionary<string, Sprite> portraitCache = new Dictionary<string, Sprite>();

    private int resolvedTabIndex = -1;
    private bool buttonsWired;

    // 길이 경고는 한 번만 (명세 3-4)
    private bool lengthWarned;

    private void Awake()
    {
        ResolveNotebookManager();
        WireButtons();
    }

    private void OnEnable()
    {
        ResolveNotebookManager();
        WireButtons();

        if (HasSuspects)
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
        if (isActiveAndEnabled && HasSuspects) ApplyPendingOrSelection();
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
        // 리로드로 되살아난 빈 리스트를 미리 버린다 — 아래 실패 안내 판정이 처음 조회 때와 같아진다
        if (!HasSuspects) suspects = null;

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
        ApplyList();
        ApplyPendingOrSelection();
    }

    private void ApplyPendingOrSelection()
    {
        if (suspects == null) return;

        ApplyList();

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

    /// <summary>용의자 i 를 상세 자리에 보여 준다 (명세 5-2)</summary>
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

    /// <summary>목록 줄에 이름·썸네일·한 줄 요약을 채운다 (명세 3-1~3-4)</summary>
    private void ApplyList()
    {
        if (suspects == null) return;

        WarnOnLengthMismatch();

        ApplyRowLabels();
        ApplyRowIcons();
        ApplyRowSubtitles();
    }

    private void ApplyRowLabels()
    {
        if (suspectButtonLabels == null) return;

        for (int i = 0; i < suspectButtonLabels.Length; i++)
        {
            if (suspectButtonLabels[i] == null) continue;
            if (i >= suspects.Count || suspects[i] == null) continue;
            suspectButtonLabels[i].text = suspects[i].name ?? "";
        }
    }

    /// <summary>목록 줄 썸네일. 큰 초상화와 같은 규칙·같은 캐시를 쓴다 (명세 3-2)</summary>
    private void ApplyRowIcons()
    {
        if (suspectButtonIcons == null) return;

        for (int i = 0; i < suspectButtonIcons.Length; i++)
        {
            if (suspectButtonIcons[i] == null) continue;
            if (i >= suspects.Count || suspects[i] == null) continue;

            Sprite portrait = LoadPortrait(suspects[i].suspect_id);
            if (portrait != null)
            {
                suspectButtonIcons[i].sprite = portrait;
                suspectButtonIcons[i].enabled = true;
            }
            else
            {
                suspectButtonIcons[i].enabled = false;
            }
        }
    }

    /// <summary>목록 줄 한 줄 요약 = profile 의 마침표 뒤 나머지. 비어 있으면 건드리지 않는다 (명세 3-3)</summary>
    private void ApplyRowSubtitles()
    {
        if (subtitleTexts == null) return;

        for (int i = 0; i < subtitleTexts.Length; i++)
        {
            if (subtitleTexts[i] == null) continue;
            if (i >= suspects.Count || suspects[i] == null) continue;

            string summary = RowSummary(suspects[i].profile);
            if (!string.IsNullOrEmpty(summary)) subtitleTexts[i].text = summary;
        }
    }

    /// <summary>
    /// 목록 줄 요약 = profile 의 첫 '.' 또는 줄바꿈 **뒤의 나머지**.
    /// 그런 자리가 없거나 뒤가 비면 profile 전체를 쓰고, 길면 앞 24자 + '…' 로 자른다.
    /// (2026-09-23 브레인 지시로 '첫 문장' 에서 바뀌었다 — 앞쪽은 나이·성별뿐이라 목록에서 쓸모가 없다)
    /// </summary>
    private static string RowSummary(string profile)
    {
        if (string.IsNullOrEmpty(profile)) return "";

        string text = profile.Trim();
        if (text.Length == 0) return "";

        int cut = text.IndexOfAny(new[] { '.', '\n', '\r' });
        if (cut >= 0)
        {
            string rest = text.Substring(cut + 1).Trim();
            if (rest.Length > 0) text = rest;
            // 마침표가 맨 끝이면 뒤가 비므로 profile 전체를 그대로 쓴다
        }

        if (text.Length <= SummaryMaxLength) return text;
        return text.Substring(0, SummaryMaxLength) + "…";
    }

    /// <summary>배열 길이가 버튼 수와 다르면 경고 한 줄. 채우기는 있는 만큼만 한다 (명세 3-4)</summary>
    private void WarnOnLengthMismatch()
    {
        if (lengthWarned) return;
        lengthWarned = true;

        int buttonCount = suspectButtons != null ? suspectButtons.Length : 0;
        if (buttonCount == 0) return;

        List<string> mismatched = new List<string>();
        if (suspectButtonLabels != null && suspectButtonLabels.Length != buttonCount)
            mismatched.Add($"suspectButtonLabels {suspectButtonLabels.Length}");
        if (suspectButtonIcons != null && suspectButtonIcons.Length != buttonCount)
            mismatched.Add($"suspectButtonIcons {suspectButtonIcons.Length}");
        if (subtitleTexts != null && subtitleTexts.Length != buttonCount)
            mismatched.Add($"subtitleTexts {subtitleTexts.Length}");

        if (mismatched.Count > 0)
            Debug.LogWarning($"[SuspectNotebookTab] 목록 배열 길이가 버튼 {buttonCount} 개와 다릅니다: {string.Join(", ", mismatched)}. 있는 만큼만 채웁니다.", this);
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
