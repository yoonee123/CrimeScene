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
    // [Fix] Re-import script reference for animator parameter sync

    [Header("용의자 대화 애니메이션")]
    public string[] suspectTalkTriggers = new string[] { "Talk1", "Talk2", "Talk3" };

    private Animator suspectAnimator;

    // JSON 파싱을 안전하게 하기 위한 내부 클래스 (서버 응답 구조 매핑)
    [System.Serializable]
    public class ServerResponse
    {
        public string response;
        public int tension;
        public bool isRetried;
    }

    // 🕵️‍♂️ [1] 전송 버튼에 이 함수를 연결하세요 (Event Trigger 또는 Button OnClick)
    public void OnClickSend()
    {
        string userText = inputField.text.Trim();
        if (string.IsNullOrEmpty(userText)) return;

        // 플레이어 질문은 엔터 치자마자 즉시 화면에 생성
        CreateMessage(playerMessagePrefab, userText);
        inputField.text = ""; // 인풋창 초기화

        // 🚀 팀장님이 기획하신 '인간미 버퍼' 코루틴 시동
        StartCoroutine(SendRequestWithHumanDelay(userText));
    }


    // 🌐 [2] 0.5초 숨 고르고 서버 통신을 처리하는 메인 코루틴
    private IEnumerator SendRequestWithHumanDelay(string message)
    {
        // ⏱️ 플레이어가 채팅 치고 1초 동안 취조실 정적 연출
        yield return new WaitForSeconds(1f);

        // 0.5초 뒤 박미녀가 반응하기 시작하며 "음. . ." 말풍선 먼저 선행 생성
        GameObject pendingBubble = CreateMessage(aiMessagePrefab, "음. . .");

        // 로컬 혹은 AWS 서버 주소 (서윤 님 세팅에 맞게 변경 가능)
        string url = "http://15.165.65.99:3000/api/chat";
        
        // 규격에 맞게 JSON 바디 조립
        string json = "{\"message\":\"" + message + "\"}";
        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(json);

        UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(jsonToSend);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        float timer = 0f;
        bool textChangedToDelay = false;

        // 비동기 요청 시작
        var asyncOperation = request.SendWebRequest();

        // 서버 응답을 기다리는 동안 실시간 루프
        while (!asyncOperation.isDone)
        {
            timer += Time.deltaTime;
            
            // 만약 구글 서버가 바빠서 뒤에서 재시도하느라 응답이 4초 이상 지연되면
            // 실시간으로 말풍선 텍스트를 "그거는요 . . ."으로 교체해 뜸 들이는 연출 고도화
            if (timer > 4f && !textChangedToDelay)
            {
                textChangedToDelay = true;
                UpdateBubbleText(pendingBubble, "그거는요 . . .");
            }
            yield return null;
        }

        // 통신 성공 시 처리
        if (request.result == UnityWebRequest.Result.Success)
        {
            string jsonResponse = request.downloadHandler.text;
            HandleServerResponse(jsonResponse, pendingBubble);
        }
        else
        {
            // 통신 에러 시 처리
            UpdateBubbleText(pendingBubble, "미안해요. 지금은 대답할 수 없을거 같아요.");
            Debug.LogError($"<color=red><b>[통신 에러]</b></color> Node.js 서버 연결 실패: {request.error}");
        }
    }

    // 🎯 [3] 서버 응답 데이터를 받아서 쪼개고 디버깅하는 핵심 함수
    private void HandleServerResponse(string jsonResponse, GameObject bubbleToUpdate)
    {
        try
        {
            // 유니티 내장 JsonUtility로 안전하게 파싱
            ServerResponse data = JsonUtility.FromJson<ServerResponse>(jsonResponse);
            string rawAiText = data.response; 

            PlayRandomSuspectTalkAnimation();
            
            string cleanBodyText = ""; 
            string parsedTension = data.tension.ToString(); // 서버가 준 실제 연산된 텐션값
            string parsedEmotion = "기본 상태";

            // 대괄호 포맷 파싱 시작: "[현재 Tension: 45 / 심리적 균열] 대사" -> 분리 작업
            if (rawAiText.StartsWith("[") && rawAiText.Contains("]"))
            {
                int closingBracketIndex = rawAiText.IndexOf(']');
                string headerContent = rawAiText.Substring(1, closingBracketIndex - 1);
                
                // 🤫 플레이어 화면에 보여줄 순수 대사만 깔끔하게 도려내기
                cleanBodyText = rawAiText.Substring(closingBracketIndex + 1).Trim();

                if (headerContent.Contains("/"))
                {
                    string[] splitHeader = headerContent.Split('/');
                    parsedEmotion = splitHeader[1].Trim(); // "공격적 방어", "심리적 균열" 등 추출
                }
            }
            else
            {
                // 예외 처리: 만약 괄호 포맷 없이 그냥 오면 전체를 대사로 처리
                cleanBodyText = rawAiText;
            }

            // 1. 플레이어 화면 말풍선에는 가짜 텍스트를 지우고 [순수 대사]만 노출!
            UpdateBubbleText(bubbleToUpdate, cleanBodyText);

            // 2. 🕵️‍♂️ 팀장님 디버깅용 유니티 콘솔 실시간 비밀 로그 출력
            Debug.Log($"<color=#00FF00><b>[말풍선 갱신 성공]</b></color> {cleanBodyText}");
            Debug.Log($"<color=#FF9900><b>[박미녀 내부 스펙]</b></color> 실시간 긴장도: {parsedTension}/100 | 감정 상태: {parsedEmotion} | 구글서버재시도여부: {data.isRetried}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"<color=red><b>[파싱 에러]</b></color> 데이터 분리 중 오류 발생: {e.Message}");
        }
    }

    private void Awake()
    {
        ResolveSuspectAnimator();
    }

    private void ResolveSuspectAnimator()
    {
        if (suspectAnimator != null)
        {
            return;
        }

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

    // 🎲 용의자 대화 애니메이션 3개 중 하나를 완전 랜덤으로 실행
    private void PlayRandomSuspectTalkAnimation()
    {
        ResolveSuspectAnimator();

        if (suspectAnimator == null || suspectTalkTriggers == null || suspectTalkTriggers.Length == 0)
        {
            return;
        }

        int animationIndex = Random.Range(0, suspectTalkTriggers.Length);
        string selectedTrigger = suspectTalkTriggers[animationIndex];

        if (!string.IsNullOrEmpty(selectedTrigger))
        {
            suspectAnimator.SetTrigger(selectedTrigger);
        }
    }

    // 📝 [4] 말풍선 내 텍스트 컴포넌트를 안전하게 변경해주는 헬퍼 함수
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

    // 📝 [5] 새 말풍선 프리팹을 생성하고 글자를 채워주는 기본 함수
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