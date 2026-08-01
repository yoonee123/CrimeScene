using UnityEngine;
using System.Collections;
using UnityEngine.Networking;
using TMPro;

public class ChatManager : MonoBehaviour
{
    [Header("UI 연결")]
    public GameObject playerMessagePrefab;  // 수사관 말풍선 프리팹
    public GameObject aiMessagePrefab;      // 박미녀 말풍선 프리팹
    public Transform content;               
    public TMP_InputField inputField;       // 유저 텍스트 입력창

    [Header("용의자 연동")]
    public SuspectEntrance suspectEntrance;

    private Animator suspectAnimator;

    // 1. 최신 서버 응답 구조 매핑
    [System.Serializable]
    public class ServerResponse
    {
        public string response;
        public string emotion; // "normal", "smirk", "sad", "nervous", "angry", "panic"
        public int tension;
        public bool isRetried;
    }

    private void Awake()
    {
        ResolveSuspectAnimator();
    }

    private void ResolveSuspectAnimator()
    {
        if (suspectAnimator != null) return;

        if (suspectEntrance != null)
        {
            suspectAnimator = suspectEntrance.GetComponent<Animator>();
        }

        if (suspectAnimator == null)
        {
            SuspectEntrance foundSuspect = FindObjectOfType<SuspectEntrance>();
            if (foundSuspect != null)
            {
                suspectAnimator = foundSuspect.GetComponent<Animator>();
            }
        }
    }

    // 🕵️‍♂️ [1] 전송 버튼 연결 함수
    public void OnClickSend()
    {
        string userText = inputField.text.Trim();
        if (string.IsNullOrEmpty(userText)) return;

        CreateMessage(playerMessagePrefab, userText);
        inputField.text = "";

        StartCoroutine(SendRequestWithHumanDelay(userText));
    }

    // 🌐 [2] 서버 통신 처리 메인 코루틴
    private IEnumerator SendRequestWithHumanDelay(string message)
    {
        yield return new WaitForSeconds(0.5f);

        GameObject pendingBubble = CreateMessage(aiMessagePrefab, "음. . .");

        // EC2 혹은 로컬 서버 주소
        string url = "http://15.165.65.99:3000/api/chat";
        
        string json = "{\"message\":\"" + message + "\"}";
        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(json);

        UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(jsonToSend);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        float timer = 0f;
        bool textChangedToDelay = false;

        var asyncOperation = request.SendWebRequest();

        while (!asyncOperation.isDone)
        {
            timer += Time.deltaTime;
            
            if (timer > 4f && !textChangedToDelay)
            {
                textChangedToDelay = true;
                UpdateBubbleText(pendingBubble, "그거는요 . . .");
            }
            yield return null;
        }

        if (request.result == UnityWebRequest.Result.Success)
        {
            string jsonResponse = request.downloadHandler.text;
            HandleServerResponse(jsonResponse, pendingBubble);
        }
        else
        {
            UpdateBubbleText(pendingBubble, "미안해요. 지금은 대답할 수 없을거 같아요.");
            Debug.LogError($"<color=red><b>[통신 에러]</b></color> Node.js 서버 연결 실패: {request.error}");
        }
    }

    // 🎯 [3] 서버 응답 파싱 및 애니메이션/UI 적용 함수
    private void HandleServerResponse(string jsonResponse, GameObject bubbleToUpdate)
    {
        try
        {
            ServerResponse data = JsonUtility.FromJson<ServerResponse>(jsonResponse);
            
            string replyText = data.response; 
            string emotionTag = string.IsNullOrEmpty(data.emotion) ? "normal" : data.emotion;
            int tensionValue = data.tension;

            // 1. 화면 말풍선 텍스트 갱신
            UpdateBubbleText(bubbleToUpdate, replyText);

            // 2. 🎬 감정 Blend Tree 및 애니메이션 스위치 제어
            ApplySuspectEmotion(emotionTag);

            // 3. 디버그 로그
            Debug.Log($"<color=#00FF00><b>[대답 수신]</b></color> {replyText}");
            Debug.Log($"<color=#FF9900><b>[용의자 상태]</b></color> 긴장도: {tensionValue}/100 | 감정: {emotionTag}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"<color=red><b>[파싱 에러]</b></color> JSON 처리 중 오류: {e.Message}");
        }
    }

    // 🎭 [4] 감정 문자열 -> Blend Tree Float 변환 및 애니메이터 전달
    private void ApplySuspectEmotion(string emotion)
    {
        ResolveSuspectAnimator();
        if (suspectAnimator == null) return;

        float emotionIndex = 0.0f;

        switch (emotion.ToLower())
        {
            case "normal":  emotionIndex = 0.0f; break;
            case "smirk":   emotionIndex = 1.0f; break;
            case "sad":     emotionIndex = 2.0f; break;
            case "nervous": emotionIndex = 3.0f; break;
            case "angry":   emotionIndex = 4.0f; break;
            case "panic":   emotionIndex = 5.0f; break;
            default:        emotionIndex = 0.0f; break;
        }

        // 말하기 상태 ON & 감정 설정
        suspectAnimator.SetBool("IsTalking", true);
        suspectAnimator.SetFloat("EmotionIndex", emotionIndex);

        // 일정 시간 후(또는 대사가 끝났을 즈음) 다시 Idle로 돌아가도록 코루틴 호출 (3초 후 복귀 예시)
        StopCoroutine("ResetTalkingState");
        StartCoroutine(ResetTalkingState(4.0f));
    }

    private IEnumerator ResetTalkingState(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (suspectAnimator != null)
        {
            // 다시 Sitting Idle 자세로 복귀
            suspectAnimator.SetBool("IsTalking", false);
        }
    }

    // 📝 [5] 말풍선 텍스트 변경 헬퍼 함수
    private void UpdateBubbleText(GameObject bubble, string text)
    {
        if (bubble != null)
        {
            TextMeshProUGUI tmp = bubble.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null) 
            {
                tmp.text = text;
            }
        }
    }

    // 📝 [6] 말풍선 생성 헬퍼 함수
    private GameObject CreateMessage(GameObject prefab, string message)
    {
        GameObject newMessage = Instantiate(prefab, content);
        TextMeshProUGUI tmp = newMessage.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp != null) 
        {
            tmp.text = message;
        }
        return newMessage; 
    }
}