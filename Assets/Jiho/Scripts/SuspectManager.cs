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
    public int chat_count;
}

[Serializable]
public class StaticSuspectResponse
{
    public bool success;
    public List<StaticSuspectData> suspects;
}

// 🎯 [NEW] 서버로 심문 횟수 증가 요청을 보낼 때 사용할 구조체
[Serializable]
public class InterrogateIncrementRequest
{
    public string suspect_id;
}

public class SuspectManager : MonoBehaviour
{
    private string serverUrl = "http://15.165.65.99:3000/api/suspects";

    // 🎯 [NEW] 심문 횟수 1 증가 전용 백엔드 API 엔드포인트
    private string incrementUrl = "http://15.165.65.99:3000/api/suspects/interrogate";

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

    private void OnEnable()
    {
        StartCoroutine(FetchAndFillSuspectsCo());
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private IEnumerator FetchAndFillSuspectsCo()
    {
        using (UnityWebRequest request = UnityWebRequest.Get(serverUrl))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError($"[서버 연결 실패]: {request.error}");
            }
            else
            {
                string jsonResponse = request.downloadHandler.text;
                FillDataIntoStaticSlots(jsonResponse);
            }
        }
    }

    private void FillDataIntoStaticSlots(string json)
    {
        try
        {
            StaticSuspectResponse response = JsonUtility.FromJson<StaticSuspectResponse>(json);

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

                    TMP_Text nameTxt = currentSlot.transform.Find("Name_Text(TMP)")?.GetComponent<TMP_Text>();
                    TMP_Text seateTxt = currentSlot.transform.Find("Seate_Text(TMP)")?.GetComponent<TMP_Text>();
                    Button interrogateBtn = currentSlot.transform.Find("interrogate_Button")?.GetComponent<Button>();

                    if (nameTxt != null) nameTxt.text = suspect.name;
                    if (seateTxt != null) seateTxt.text = $"* {suspect.chat_count}번 심문한 용의자";

                    SuspectEntrance matchingEntrance = null;
                    if (i < suspectEntrances.Count)
                    {
                        matchingEntrance = suspectEntrances[i];
                    }

                    if (interrogateBtn != null)
                    {
                        interrogateBtn.onClick.RemoveAllListeners();
                        interrogateBtn.onClick.AddListener(() => {
                            Debug.LogWarning($"▶ [심문하기 버튼 클릭] 대상 용의자: {suspect.name} (ID: {suspect.suspect_id})");

                            // 🎯 [2단계 핵심]: 클릭 즉시 서버로 해당 용의자의 chat_count 1 증가 요청 전송!
                            StartCoroutine(SendInterrogateCountCo(suspect.suspect_id));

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

    // 🎯 [2단계 핵심 코루틴]: POST 요청으로 백엔드 DB의 chat_count 1 증가 처리
    private IEnumerator SendInterrogateCountCo(string suspectId)
    {
        InterrogateIncrementRequest reqData = new InterrogateIncrementRequest { suspect_id = suspectId };
        string jsonBody = JsonUtility.ToJson(reqData);
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);

        UnityWebRequest request = new UnityWebRequest(incrementUrl, "POST");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            Debug.Log($"<color=#00FF00><b>[심문 횟수 증가 성공]</b></color> 용의자({suspectId}) DB 기록 1 증가 완료!");
        }
        else
        {
            Debug.LogError($"[심문 횟수 증가 실패]: {request.error}");
        }
    }
}