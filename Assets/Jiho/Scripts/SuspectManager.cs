using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using UnityEngine.UI;

[Serializable]
public class StaticSuspectData
{
    public string suspect_id;
    public string name;
    public string profile;
    public string relations;
    public int arrest_status;
    public int chat_count; // DB/서버에서 받아올 심문 횟수 변수
}

[Serializable]
public class StaticSuspectResponse
{
    public bool success;
    public List<StaticSuspectData> suspects;
}

[Serializable]
public class InterrogateCountData
{
    public string suspect_id;
    public int chat_count;
}

[Serializable]
public class InterrogateCountResponse
{
    public bool success;
    public List<InterrogateCountData> interrogations;
}

public class SuspectManager : MonoBehaviour
{
    private string serverUrl = "http://15.165.65.99:3000/api/suspects";

    [Header("용의자 선택 UI 창 자체 오브젝트")]
    public GameObject suspectSelectionPanel;

    [Header("미리 배치된 고정 UI 슬롯들")]
    public List<GameObject> prePlacedSlots;

    [Header("인게임 용의자 이동 스크립트 연결")]
    public List<SuspectEntrance> suspectEntrances;

    [Header("CanvasMouseController가 붙어있는 최상위 UI 오브젝트")]
    public GameObject suspectSelectionCanvas;

    [Header("인게임 심문 카메라 연출 매니저 연결")]
    public Inter_Manager interManager;

    // 🟢 [추가] ChatManager 연결 변수 (Inspector 연결 또는 Awake에서 자동 탐색)
    [Header("ChatManager 연결")]
    public ChatManager chatManager;

    private void Awake()
    {
        // chatManager가 연결되어 있지 않다면 씬에서 자동으로 검색
        if (chatManager == null)
        {
            chatManager = FindObjectOfType<ChatManager>();
        }
    }

    private void OnEnable()
    {
        StartCoroutine(FetchAndFillSuspectsCo());
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private IEnumerator FetchAndFillSuspectsCo()
    {
        // 1. 용의자 기본 정보 목록 가져오기 (GET /api/suspects)
        string suspectsJson = null;

        using (UnityWebRequest req1 = UnityWebRequest.Get(serverUrl))
        {
            yield return req1.SendWebRequest();
            if (req1.result == UnityWebRequest.Result.Success)
            {
                suspectsJson = req1.downloadHandler.text;
            }
            else
            {
                Debug.LogError($"[용의자 목록 가져오기 실패]: {req1.error}");
                yield break;
            }
        }

        // 2. 심문 횟수 전용 API 호출
        string countJson = null;

        using (UnityWebRequest req2 = UnityWebRequest.Get($"{serverUrl}/interrogate-count"))
        {
            yield return req2.SendWebRequest();
            if (req2.result == UnityWebRequest.Result.Success)
            {
                countJson = req2.downloadHandler.text;
            }
            else
            {
                Debug.LogWarning($"[심문 횟수 가져오기 실패 (기본값 0 적용)]: {req2.error}");
            }
        }

        // 3. 데이터 결합 및 UI 바인딩 함수 호출
        FillDataIntoStaticSlots(suspectsJson, countJson);
    }

    private void FillDataIntoStaticSlots(string suspectsJson, string countJson)
    {
        try
        {
            StaticSuspectResponse response = JsonUtility.FromJson<StaticSuspectResponse>(suspectsJson);

            Dictionary<string, int> countMap = new Dictionary<string, int>();
            if (!string.IsNullOrEmpty(countJson))
            {
                InterrogateCountResponse countResp = JsonUtility.FromJson<InterrogateCountResponse>(countJson);
                if (countResp != null && countResp.interrogations != null)
                {
                    foreach (var item in countResp.interrogations)
                    {
                        if (!string.IsNullOrEmpty(item.suspect_id))
                        {
                            countMap[item.suspect_id] = item.chat_count;
                        }
                    }
                }
            }

            if (response != null && response.suspects != null)
            {
                foreach (GameObject slot in prePlacedSlots)
                {
                    if (slot != null) slot.SetActive(false);
                }

                int loopCount = Mathf.Min(response.suspects.Count, prePlacedSlots.Count);

                for (int i = 0; i < loopCount; i++)
                {
                    GameObject currentSlot = prePlacedSlots[i];
                    StaticSuspectData suspect = response.suspects[i];

                    if (currentSlot == null) continue;

                    currentSlot.SetActive(true);

                    if (countMap.TryGetValue(suspect.suspect_id, out int fetchedCount))
                    {
                        suspect.chat_count = fetchedCount;
                    }
                    else
                    {
                        suspect.chat_count = 0;
                    }

                    TMP_Text nameTxt = currentSlot.transform.Find("Name_Text(TMP)")?.GetComponent<TMP_Text>();
                    TMP_Text seateTxt = currentSlot.transform.Find("Seate_Text(TMP)")?.GetComponent<TMP_Text>();
                    Button interrogateBtn = currentSlot.transform.Find("interrogate_Button")?.GetComponent<Button>();

                    if (nameTxt != null) nameTxt.text = suspect.name;

                    StaticSuspectData currentSuspect = suspect;

                    if (seateTxt != null) seateTxt.text = $"* {currentSuspect.chat_count}번 심문한 용의자";

                    SuspectEntrance matchingEntrance = null;
                    if (i < suspectEntrances.Count)
                    {
                        matchingEntrance = suspectEntrances[i];
                    }

                    if (interrogateBtn != null)
                    {
                        interrogateBtn.onClick.RemoveAllListeners();
                        interrogateBtn.onClick.AddListener(() => {
                            Debug.LogWarning($"▶ [심문하기 버튼 클릭] 대상 용의자: {currentSuspect.name} (ID: {currentSuspect.suspect_id})");

                            // 🟢 [핵심 추가] 선택한 용의자 ID를 ChatManager에 설정
                            if (chatManager == null) chatManager = FindObjectOfType<ChatManager>();
                            if (chatManager != null)
                            {
                                chatManager.SetCurrentSuspect(currentSuspect.suspect_id);
                                Debug.Log($"<color=cyan>[SuspectManager]</color> ChatManager의 currentSuspectId를 '{currentSuspect.suspect_id}'로 설정했습니다.");
                            }

                            // 심문 버튼 클릭 시 백엔드로 POST 요청을 보내 chat_count 1 증가
                            StartCoroutine(PostInterrogateCount(currentSuspect.suspect_id));

                            if (suspectSelectionCanvas != null)
                            {
                                suspectSelectionCanvas.SetActive(false);
                            }

                            if (matchingEntrance != null)
                            {
                                matchingEntrance.TriggerWalkToChair();
                            }
                        });
                    }
                }
                Debug.LogWarning($"[배치 완료] {loopCount}개의 프리팹 데이터 바인딩 완료.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"JSON 파싱 또는 데이터 매칭 오류: {ex.Message}");
        }
    }

    private IEnumerator PostInterrogateCount(string suspectId)
    {
        string url = $"{serverUrl}/interrogate".Trim();

        string jsonBody = $"{{\"suspect_id\": \"{suspectId}\"}}";
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"✅ [DB 저장 성공] {suspectId} 심문 횟수 증가 완료: {request.downloadHandler.text}");
            }
            else
            {
                Debug.LogError($"❌ [DB 저장 실패] 심문 횟수 증가 실패: {request.error}\n응답: {request.downloadHandler.text}");
            }
        }
    }
}