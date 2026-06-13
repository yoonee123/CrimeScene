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
    public List<StaticSuspectData> data;
}

public class SuspectManager : MonoBehaviour
{
    private string serverUrl = "http://localhost:3000/api/suspects";

    [Header("미리 배치된 고정 UI 슬롯들")]
    public List<GameObject> prePlacedSlots;

    [Header("인게임 용의자 이동 스크립트 연결")]
    // 🔴 [핵심 추가]: Hierarchy 창에 있는 용의자(Walking) 오브젝트들의 'SuspectEntrance' 스크립트를 UI 슬롯 순서와 똑같이 넣어줍니다.
    public List<SuspectEntrance> suspectEntrances;

    // 스크롤뷰 오브젝트가 켜지는(SetActive(true) 되는) 그 순간 자동으로 호출
    private void OnEnable()
    {
        StartCoroutine(FetchAndFillSuspectsCo());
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

            if (response != null && response.data != null)
            {
                // UI 슬롯 초기 숨김 처리
                foreach (GameObject slot in prePlacedSlots)
                {
                    if (slot != null) slot.SetActive(false);
                }

                // 서버 데이터, UI 슬롯 개수, 실제 용의자 배치 개수 중 가장 작은 값을 기준으로 안전하게 루프를 돕니다.
                int loopCount = Mathf.Min(response.data.Count, prePlacedSlots.Count);

                for (int i = 0; i < loopCount; i++)
                {
                    GameObject currentSlot = prePlacedSlots[i];
                    StaticSuspectData suspect = response.data[i];

                    if (currentSlot == null) continue;

                    currentSlot.SetActive(true);

                    // UI 컴포넌트 찾기
                    TMP_Text nameTxt = currentSlot.transform.Find("Name_Text(TMP)")?.GetComponent<TMP_Text>();
                    TMP_Text seateTxt = currentSlot.transform.Find("Seate_Text(TMP)")?.GetComponent<TMP_Text>();
                    Button interrogateBtn = currentSlot.transform.Find("interrogate_Button")?.GetComponent<Button>();

                    if (nameTxt != null) nameTxt.text = suspect.name;
                    if (seateTxt != null) seateTxt.text = suspect.profile;

                    // 현재 순번에 매칭되는 3D 인게임 용의자 스크립트 가져오기
                    SuspectEntrance matchingEntrance = null;
                    if (i < suspectEntrances.Count)
                    {
                        matchingEntrance = suspectEntrances[i];
                    }

                    // 버튼 이벤트 연결
                    if (interrogateBtn != null)
                    {
                        interrogateBtn.onClick.RemoveAllListeners();
                        interrogateBtn.onClick.AddListener(() => {
                            // 1. 기존 기능: 콘솔창에 신상정보 출력
                            Debug.LogWarning("==================================================");
                            Debug.LogWarning($"▶ [심사하기 버튼 클릭] 대상 용의자: {suspect.name}");
                            Debug.Log($"   - 이름 (Name): {suspect.name}");
                            Debug.Log($"   - 나이/정보 (Profile): {suspect.profile}");
                            Debug.Log($"   - 인물 관계도 (Relations): {suspect.relations}");
                            Debug.Log($"   - 체포 상태 코드 (Arrest Status): {suspect.arrest_status}");
                            Debug.LogWarning("==================================================");

                            // 2. 신규 기능: 클릭된 슬롯의 순서와 매칭되는 3D 월드의 용의자를 의자로 이동시키기
                            if (matchingEntrance != null)
                            {
                                matchingEntrance.TriggerWalkToChair();
                                Debug.LogWarning($"🎯 {suspect.name} 오브젝트의 의자 이동 스크립트(TriggerWalkToChair)가 실행되었습니다.");
                            }
                            else
                            {
                                Debug.LogError($"❌ UI 슬롯 {i}번에 매칭될 'SuspectEntrance' 스크립트가 인스펙터에 등록되지 않았습니다!");
                            }
                        });
                    }
                }

                Debug.LogWarning($"[배치 완료] 진열된 {loopCount}개의 프리팹에 데이터 바인딩 및 3D 오브젝트 연동을 마쳤습니다.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"JSON 파싱 또는 데이터 매칭 오류: {ex.Message}");
        }
    }
}