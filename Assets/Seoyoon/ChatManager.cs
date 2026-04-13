using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using TMPro;

// JSON 데이터를 보내기 위한 틀
[System.Serializable]
public class ChatData {
    public string message;
}

// 응답을 받기 위한 틀
[System.Serializable]
public class ResponseData {
    public string response;
}

public class ChatManager : MonoBehaviour {
    public TMP_InputField userInputField;
    public TextMeshProUGUI aiResponseText;
    public string serverUrl = "http://localhost:3000/chat";

    public void OnClickSend() {
        StartCoroutine(SendChat(userInputField.text));
    }

    IEnumerator SendChat(string text) {
        aiResponseText.text = "생각 중...";

        // 1. 보낼 데이터를 JSON으로 변환
        ChatData data = new ChatData { message = text };
        string json = JsonUtility.ToJson(data);

        // 2. 서버로 POST 요청 보내기
        using (UnityWebRequest request = new UnityWebRequest(serverUrl, "POST")) {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest(); // 서버 응답 기다리기

            if (request.result == UnityWebRequest.Result.Success) {
                // 3. 성공하면 결과 화면에 띄우기
                ResponseData res = JsonUtility.FromJson<ResponseData>(request.downloadHandler.text);
                aiResponseText.text = res.response;
            } else {
                aiResponseText.text = "서버 연결 실패! (서버 켰는지 확인하세요)";
                Debug.LogError(request.error);
            }
        }
    }
}