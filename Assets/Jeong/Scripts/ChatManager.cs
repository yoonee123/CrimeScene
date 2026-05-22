using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using TMPro;

// 🔥 JSON 데이터 틀에 tension 추가
[System.Serializable]
public class ChatData {
    public string message;
    public int tension; // 추가된 필드
}

[System.Serializable]
public class ResponseData {
    public string response;
}

public class ChatManager : MonoBehaviour {
    public TMP_InputField userInputField;
    public TextMeshProUGUI aiResponseText;
    
    [Header("테스트용 수치 조절")]
    public Slider tensionSlider; // 🔥 유니티 에디터에서 Slider를 인스펙터로 드래그 앤 드롭 하세요!
    
    public string serverUrl = "http://localhost:3000/chat";

    public void OnClickSend() {
        // 슬라이더의 값(float)을 정수(int)로 변환하여 전달
        int currentTension = Mathf.RoundToInt(tensionSlider.value);
        StartCoroutine(SendChat(userInputField.text, currentTension));
    }

    IEnumerator SendChat(string text, int tensionVal) {
        aiResponseText.text = "생각 중...";

        // 🔥 message와 tension을 함께 묶어서 JSON으로 변환
        ChatData data = new ChatData { 
            message = text, 
            tension = tensionVal 
        };
        string json = JsonUtility.ToJson(data);

        using (UnityWebRequest request = new UnityWebRequest(serverUrl, "POST")) {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success) {
                ResponseData res = JsonUtility.FromJson<ResponseData>(request.downloadHandler.text);
                aiResponseText.text = res.response;
            } else {
                aiResponseText.text = "서버 연결 실패!";
                Debug.LogError(request.error);
            }
        }
    }
}