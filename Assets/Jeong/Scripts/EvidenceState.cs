using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 서버 응답의 증거 한 항목 (GET /api/inventory 의 inventory[] 요소). 키는 서버 JSON 과 같은 snake_case.
/// </summary>
[System.Serializable]
public class EvidenceItem
{
    public string item_id;
    public string room_id;
    public string item_name;
    public string desc_after;
    public int is_takeable;
    public int is_used_in_int;
    public int is_acquired;
    /// <summary>국과수 감정 완료 (Docs/Specs/Forensics_Round2.md F4). 1 이면 desc_after 가 2라운드 감정 결과다</summary>
    public int is_forensics_done;
}

/// <summary>
/// 증거 획득 상태의 클라이언트 창구 (Docs/Specs/Evidence_Acquisition.md 4-1).
/// 정본은 서버(acquired_item_ids)이고, 이 컴포넌트는 그 캐시와 이벤트만 제공한다.
/// 씬에 1개(GameManager 자식). 획득 여부·목록·이벤트는 전부 여기서만 가져간다.
/// </summary>
public class EvidenceState : MonoBehaviour
{
    public static EvidenceState Instance { get; private set; }

    [Header("서버")]
    [SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000";
    private const string InventoryEndpoint = "/api/inventory";
    private const string AcquireEndpoint = "/api/inventory/acquire";
    private const string ResetEndpoint = "/api/inventory/reset";

    // 첫 Refresh 실패 시 재시도까지의 간격 (1회만)
    private const float RetryDelaySeconds = 5f;

    /// <summary>첫 Refresh 가 성공해 캐시·획득 집합이 채워졌는지</summary>
    public bool IsReady { get; private set; }

    /// <summary>획득한 item_id 집합 (읽기 전용 뷰)</summary>
    public IReadOnlyCollection<string> AcquiredIds => acquiredIds;

    /// <summary>이번에 새로 얻은 것만 (서버가 already=true 를 돌려주면 발행하지 않는다)</summary>
    public event System.Action<string> OnAcquired;

    /// <summary>Refresh·Acquire·Reset 뒤</summary>
    public event System.Action OnChanged;

    private readonly HashSet<string> acquiredIds = new HashSet<string>();
    private readonly Dictionary<string, EvidenceItem> items = new Dictionary<string, EvidenceItem>();

    private Coroutine refreshRoutine;
    private bool refreshQueued;
    private bool retryScheduled;

    // ---------------------------------------------------------------
    // 서버 DTO (snake_case, JsonUtility)
    // ---------------------------------------------------------------
    [System.Serializable]
    private class InventoryResponse
    {
        public bool success;
        public int total_items;
        public int acquired_count;
        public List<EvidenceItem> inventory;
    }

    [System.Serializable]
    private class AcquirePayload
    {
        public string item_id;
    }

    [System.Serializable]
    private class AcquireResponse
    {
        public bool success;
        public string item_id;
        public bool already;
        public List<string> acquired_item_ids;
    }

    [System.Serializable]
    private class ResetResponse
    {
        public bool success;
        public List<string> acquired_item_ids;
    }

    [System.Serializable]
    private class ErrorResponse
    {
        public bool success;
        public string code;
        public string message;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"[EvidenceState] 이미 인스턴스가 있어 {name} 의 컴포넌트를 비활성화합니다.");
            enabled = false;
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        Refresh();
    }

    // ---------------------------------------------------------------
    // 조회
    // ---------------------------------------------------------------

    /// <summary>획득했는지. 비교는 서버와 같이 대소문자를 무시한다</summary>
    public bool IsAcquired(string itemId)
    {
        string key = NormalizeId(itemId);
        return key != null && acquiredIds.Contains(key);
    }

    /// <summary>서버 응답 캐시에서 항목을 찾는다 (이름·방·설명). Refresh 전에는 false</summary>
    public bool TryGetItem(string itemId, out EvidenceItem item)
    {
        string key = NormalizeId(itemId);
        if (key == null)
        {
            item = null;
            return false;
        }
        return items.TryGetValue(key, out item);
    }

    // ---------------------------------------------------------------
    // 갱신
    // ---------------------------------------------------------------

    /// <summary>GET /api/inventory 로 캐시·획득 집합을 다시 채운다. 끝나면 OnChanged</summary>
    public void Refresh()
    {
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("[EvidenceState] 비활성 상태라 Refresh 를 시작할 수 없습니다.");
            return;
        }
        if (refreshRoutine != null)
        {
            // 진행 중이면 끝난 뒤 한 번 더 돈다 (중간에 바뀐 상태를 놓치지 않게)
            refreshQueued = true;
            return;
        }
        refreshRoutine = StartCoroutine(RefreshRoutine());
    }

    /// <summary>POST /api/inventory/acquire. 성공하면 집합 갱신, 새로 얻은 것이면 OnAcquired, 이어서 OnChanged</summary>
    public void Acquire(string itemId, System.Action<bool> onDone = null)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            Debug.LogWarning("[EvidenceState] Acquire: item_id 가 비어 있습니다.");
            onDone?.Invoke(false);
            return;
        }
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("[EvidenceState] 비활성 상태라 Acquire 를 시작할 수 없습니다.");
            onDone?.Invoke(false);
            return;
        }
        StartCoroutine(AcquireRoutine(itemId.Trim(), onDone));
    }

    /// <summary>POST /api/inventory/reset. 성공하면 집합을 비우고 OnChanged</summary>
    public void ResetAll(System.Action<bool> onDone = null)
    {
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("[EvidenceState] 비활성 상태라 ResetAll 을 시작할 수 없습니다.");
            onDone?.Invoke(false);
            return;
        }
        StartCoroutine(ResetRoutine(onDone));
    }

    // ---------------------------------------------------------------
    // 코루틴
    // ---------------------------------------------------------------

    private IEnumerator RefreshRoutine()
    {
        string url = serverBaseUrl.TrimEnd('/') + InventoryEndpoint;
        bool ok = false;

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                InventoryResponse data = ParseJson<InventoryResponse>(request.downloadHandler.text);
                if (data != null && data.success && data.inventory != null)
                {
                    ApplyInventory(data.inventory);
                    IsReady = true;
                    ok = true;
                    Debug.Log($"[EvidenceState] 증거 {items.Count}개, 획득 {acquiredIds.Count}개");
                }
                else
                {
                    Debug.LogError("[EvidenceState] 증거 목록 응답을 해석하지 못했습니다.");
                }
            }
            else
            {
                Debug.LogError($"[EvidenceState] 증거 목록 조회 실패: {request.error} ({DescribeError(request)})");
            }
        }

        refreshRoutine = null;

        if (ok)
        {
            RaiseChanged();
        }
        else if (!IsReady && !retryScheduled)
        {
            // 첫 조회 실패: 5초 뒤 1회 재시도
            retryScheduled = true;
            StartCoroutine(RetryRoutine());
        }

        if (refreshQueued)
        {
            refreshQueued = false;
            Refresh();
        }
    }

    private IEnumerator RetryRoutine()
    {
        yield return new WaitForSeconds(RetryDelaySeconds);
        if (!IsReady)
        {
            Debug.Log("[EvidenceState] 증거 목록 조회 재시도");
            Refresh();
        }
    }

    private IEnumerator AcquireRoutine(string itemId, System.Action<bool> onDone)
    {
        string url = serverBaseUrl.TrimEnd('/') + AcquireEndpoint;
        string json = JsonUtility.ToJson(new AcquirePayload { item_id = itemId });
        bool ok = false;
        bool newlyAcquired = false;
        string canonicalId = itemId;

        using (UnityWebRequest request = CreateJsonPost(url, json))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                AcquireResponse data = ParseJson<AcquireResponse>(request.downloadHandler.text);
                if (data != null && data.success)
                {
                    ok = true;
                    newlyAcquired = !data.already;
                    if (!string.IsNullOrEmpty(data.item_id)) canonicalId = data.item_id;
                    if (data.acquired_item_ids != null) ReplaceAcquired(data.acquired_item_ids);
                    else AddAcquired(canonicalId);
                    Debug.Log($"[EvidenceState] 획득 {canonicalId}{(data.already ? " (이미 획득)" : "")}, 총 {acquiredIds.Count}개");
                }
                else
                {
                    Debug.LogError($"[EvidenceState] 획득 응답을 해석하지 못했습니다: {itemId}");
                }
            }
            else
            {
                Debug.LogError($"[EvidenceState] 획득 실패 {itemId}: {request.error} ({DescribeError(request)})");
            }
        }

        if (ok)
        {
            if (newlyAcquired)
            {
                RaiseAcquired(canonicalId);
                BridgeToRoomInventory(canonicalId);
            }
            RaiseChanged();
        }
        onDone?.Invoke(ok);
    }

    private IEnumerator ResetRoutine(System.Action<bool> onDone)
    {
        string url = serverBaseUrl.TrimEnd('/') + ResetEndpoint;
        bool ok = false;

        using (UnityWebRequest request = CreateJsonPost(url, "{}"))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                ResetResponse data = ParseJson<ResetResponse>(request.downloadHandler.text);
                if (data != null && data.success)
                {
                    ok = true;
                    ReplaceAcquired(data.acquired_item_ids ?? new List<string>());
                    Debug.Log("[EvidenceState] 획득 목록 초기화");
                }
                else
                {
                    Debug.LogError("[EvidenceState] 초기화 응답을 해석하지 못했습니다.");
                }
            }
            else
            {
                Debug.LogError($"[EvidenceState] 초기화 실패: {request.error} ({DescribeError(request)})");
            }
        }

        if (ok) RaiseChanged();
        onDone?.Invoke(ok);
    }

    // ---------------------------------------------------------------
    // 내부 상태
    // ---------------------------------------------------------------

    private void ApplyInventory(List<EvidenceItem> inventory)
    {
        items.Clear();
        acquiredIds.Clear();
        foreach (EvidenceItem item in inventory)
        {
            string key = NormalizeId(item?.item_id);
            if (key == null) continue;
            items[key] = item;
            if (item.is_acquired == 1) acquiredIds.Add(key);
        }
    }

    // 서버가 돌려준 전체 목록으로 집합을 교체하고 캐시의 is_acquired 도 맞춘다
    private void ReplaceAcquired(List<string> ids)
    {
        acquiredIds.Clear();
        foreach (string id in ids)
        {
            string key = NormalizeId(id);
            if (key != null) acquiredIds.Add(key);
        }
        foreach (KeyValuePair<string, EvidenceItem> pair in items)
        {
            pair.Value.is_acquired = acquiredIds.Contains(pair.Key) ? 1 : 0;
        }
    }

    private void AddAcquired(string id)
    {
        string key = NormalizeId(id);
        if (key == null) return;
        acquiredIds.Add(key);
        if (items.TryGetValue(key, out EvidenceItem item)) item.is_acquired = 1;
    }

    private static string NormalizeId(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId)) return null;
        return itemId.Trim().ToLowerInvariant();
    }

    // ---------------------------------------------------------------
    // 이벤트 (구독자 예외는 각각 격리한다)
    // ---------------------------------------------------------------

    private void RaiseAcquired(string itemId)
    {
        System.Action<string> handlers = OnAcquired;
        if (handlers == null) return;
        foreach (System.Delegate d in handlers.GetInvocationList())
        {
            try { ((System.Action<string>)d)(itemId); }
            catch (System.Exception e) { Debug.LogException(e, this); }
        }
    }

    private void RaiseChanged()
    {
        System.Action handlers = OnChanged;
        if (handlers == null) return;
        foreach (System.Delegate d in handlers.GetInvocationList())
        {
            try { ((System.Action)d)(); }
            catch (System.Exception e) { Debug.LogException(e, this); }
        }
    }

    // 호환 브리지 (명세 4-1): 씬에 RoomInventoryManager(Sleepyeon) 가 있으면 공개 API 로 방별 인벤토리를 갱신한다.
    // 팀원 코드는 고치지 않는다. 없으면 아무것도 하지 않는다.
    private void BridgeToRoomInventory(string itemId)
    {
        RoomInventoryManager room = FindObjectOfType<RoomInventoryManager>(true);
        if (room == null) return;
        try
        {
            room.AcquireItem(itemId);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e, room);
        }
    }

    // ---------------------------------------------------------------
    // HTTP 도우미
    // ---------------------------------------------------------------

    private static UnityWebRequest CreateJsonPost(string url, string json)
    {
        byte[] body = new System.Text.UTF8Encoding().GetBytes(json);
        UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(body);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        return request;
    }

    private static T ParseJson<T>(string json) where T : class
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return JsonUtility.FromJson<T>(json);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EvidenceState] JSON 해석 실패: {e.Message}");
            return null;
        }
    }

    // 4xx 본문의 code·message 를 로그용으로 뽑는다 (206_server.md 2-5: 4xx 도 downloadHandler 에 본문이 있다)
    private static string DescribeError(UnityWebRequest request)
    {
        string text = request.downloadHandler != null ? request.downloadHandler.text : null;
        if (string.IsNullOrEmpty(text)) return $"HTTP {request.responseCode}";
        ErrorResponse error = ParseJson<ErrorResponse>(text);
        if (error == null || string.IsNullOrEmpty(error.code)) return $"HTTP {request.responseCode}";
        return $"HTTP {request.responseCode} {error.code}: {error.message}";
    }
}
