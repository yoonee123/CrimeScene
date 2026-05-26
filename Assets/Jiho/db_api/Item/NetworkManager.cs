using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class NetworkManager : MonoBehaviour
{
    public static NetworkManager Instance { get; private set; }

    // 본인의 Node.js 서버 주소 (로컬 테스트용)
    private const string BaseUrl = "http://localhost:3000/api";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // [GET] 인벤토리 데이터 요청 함수
    public void GetInventory(Action<InventoryResponse> callback)
    {
        StartCoroutine(GetRequest<InventoryResponse>("/inventory", callback));
    }

    // [GET] 용의자 데이터 요청 함수
    public void GetSuspects(Action<SuspectResponse> callback)
    {
        StartCoroutine(GetRequest<SuspectResponse>("/suspects", callback));
    }

    // [POST] 심문 중 증거물 제시(사용) 요청 함수
    public void UseItem(string itemId, Action<bool> callback)
    {
        StartCoroutine(PostUseItemRequest(itemId, callback));
    }

    // Generic GET 통신 코루틴
    private IEnumerator GetRequest<T>(string endpoint, Action<T> callback)
    {
        using (UnityWebRequest webRequest = UnityWebRequest.Get(BaseUrl + endpoint))
        {
            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.ConnectionError || webRequest.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError($"[NetworkManager] 에러 발생: {webRequest.error}");
                callback?.Invoke(default);
            }
            else
            {
                // 받아온 JSON 텍스트를 C# 객체로 변환
                string jsonResult = webRequest.downloadHandler.text;
                T responseData = JsonUtility.FromJson<T>(jsonResult);
                callback?.Invoke(responseData);
            }
        }
    }

    // POST 통신 코루틴 (아이템 사용 처리)
    private IEnumerator PostUseItemRequest(string itemId, Action<bool> callback)
    {
        string url = BaseUrl + "/inventory/use";

        // 서버가 기대하는 {"item_id": "데이터"} 형태의 JSON 생성
        string jsonBody = "{\"item_id\":\"" + itemId + "\"}";
        byte[] jsonToSend = new UTF8Encoding().GetBytes(jsonBody);

        using (UnityWebRequest webRequest = new UnityWebRequest(url, "POST"))
        {
            webRequest.uploadHandler = new UploadHandlerRaw(jsonToSend);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");

            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[NetworkManager] 증거 제시 성공: {itemId}");
                callback?.Invoke(true);
            }
            else
            {
                Debug.LogError($"[NetworkManager] 증거 제시 실패: {webRequest.error}");
                callback?.Invoke(false);
            }
        }
    }
}