using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using TMPro;

[System.Serializable]
public class ChatData
{
    public string message;
    public int tension;
}

[System.Serializable]
public class ResponseData
{
    public string response;
}

public class ChatManager : MonoBehaviour
{
    [Header("입력")]
    public TMP_InputField userInputField;

    [Header("긴장도")]
    public Slider tensionSlider;

    [Header("서버")]
    public string serverUrl = "http://localhost:3000/chat";

    [Header("채팅 UI")]
    public Transform content;

    public GameObject userMessagePrefab;
    public GameObject aiMessagePrefab;

    public ScrollRect scrollRect;

    public void OnClickSend()
    {
        string userMessage = userInputField.text;

        if (string.IsNullOrWhiteSpace(userMessage))
            return;

        // 🔥 유저 메시지 먼저 생성
        CreateMessage(userMessagePrefab, userMessage);

        int currentTension = Mathf.RoundToInt(tensionSlider.value);

        StartCoroutine(SendChat(userMessage, currentTension));

        // 입력창 비우기
        userInputField.text = "";
    }

    IEnumerator SendChat(string text, int tensionVal)
    {
        ChatData data = new ChatData
        {
            message = text,
            tension = tensionVal
        };

        string json = JsonUtility.ToJson(data);

        using (UnityWebRequest request = new UnityWebRequest(serverUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);

            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                ResponseData res =
                    JsonUtility.FromJson<ResponseData>(
                        request.downloadHandler.text);

                // 🔥 AI 메시지 생성
                CreateMessage(aiMessagePrefab, res.response);
            }
            else
            {
                CreateMessage(aiMessagePrefab, "서버 연결 실패!");
                Debug.LogError(request.error);
            }
        }
    }

    void CreateMessage(GameObject prefab, string message)
    {
        // 1. 단순 Instantiate 대신 '부모(content)'를 인자로 명확히 지정하고, 
        // worldPositionStays를 false로 주어 UI 크기나 스케일이 터지는 것을 원천 차단합니다.
        GameObject msg = Instantiate(prefab, content, false);

        // 2. 자식 오브젝트들 중에서 TextMeshPro 컴포넌트를 정밀 탐색합니다.
        TMP_Text text = msg.GetComponentInChildren<TMP_Text>(true); // true를 넣어 비활성화 상태여도 찾도록 방어

        // ⚠️ 방어 코드: 혹시라도 프리팹 세팅 실수로 자식에게 TMP_Text가 없을 때 에러 로그를 명확히 찍어줍니다.
        if (text != null)
        {
            text.text = message;
        }
        else
        {
            Debug.LogError($"[ChatManager] {prefab.name} 프리팹의 '자식 오브젝트'에서 TMP_Text 컴포넌트를 찾을 수 없습니다! 프리팹 구조를 확인해 주세요.");
            return; 
        }

        // 🔥 스크롤 맨 아래 이동 및 레이아웃 강제 리프레시
        Canvas.ForceUpdateCanvases();
        
        // 부모-자식 구조로 바뀌면 사이즈 피터 연산에 시간이 미세하게 걸리므로 
        // LayoutRebuilder로 Content 영역을 한 번 강제로 새로고침 해줍니다.
        LayoutRebuilder.ForceRebuildLayoutImmediate(content.GetComponent<RectTransform>());
        
        scrollRect.verticalNormalizedPosition = 0f;
    }
}