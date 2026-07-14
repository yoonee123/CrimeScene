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
}

[Serializable]
public class StaticSuspectResponse
{
    public bool success;
    public List<StaticSuspectData> suspects;
}

public class SuspectManager : MonoBehaviour
{
    private string serverUrl = "http://54.180.25.152:3000/api/suspects";

    [Header("용의자 선택 UI 창 자체 오브젝트")]
    // 🔴 2번 기획 반영: 버튼 클릭 즉시 꺼버릴 용의자 선택창 패널 오브젝트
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
                    if (seateTxt != null) seateTxt.text = suspect.profile;

                    SuspectEntrance matchingEntrance = null;
                    if (i < suspectEntrances.Count)
                    {
                        matchingEntrance = suspectEntrances[i];
                    }

                    if (interrogateBtn != null)
                    {
                        interrogateBtn.onClick.RemoveAllListeners();
                        interrogateBtn.onClick.AddListener(() => {
                            Debug.LogWarning($"▶ [심문하기 버튼 클릭] 대상 용의자: {suspect.name}");

                            // 1. 마우스 컨트롤러가 붙은 최상위 오브젝트를 꺼서 플레이어 조작 복구 및 UI 닫기
                            if (suspectSelectionCanvas != null)
                            {
                                suspectSelectionCanvas.SetActive(false); 
                            }

                            // 🔴 [문제 1번 해결]: 플레이어를 강제로 앉히던 interManager 코드를 완전히 통째로 삭제합니다!
                            // 이제 플레이어는 의자 근처로 직접 이동해서 트리거로 앉아야 합니다.

                            // 2. 3D 용의자 의자로 출발시키고, 용의자가 출발했음을 기록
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
}