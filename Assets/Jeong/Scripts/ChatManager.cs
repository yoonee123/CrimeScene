using UnityEngine;
using System.Collections;
using UnityEngine.Networking;
using UnityEngine.UI; //자동스크롤
using TMPro;

public class ChatManager : MonoBehaviour
{
    [Header("UI 연결")]
    public GameObject playerMessagePrefab;  // 수사관 말풍선 프리팹
    public GameObject aiMessagePrefab;      // 박미녀 말풍선 프리팹
    public Transform content;
    public TMP_InputField inputField;       // 유저 텍스트 입력창
    public ScrollRect scrollRect;           //최하단 스크롤로 자동

    // 🟢 [신규 추가] 아이템 첨부 상태 표시용 UI (선택사항 - 인스펙터에서 연결)
    [Header("아이템 첨부 연동")]
    public TextMeshProUGUI attachedItemText; // 예: "첨부된 물증: 소화기" 표시용 텍스트

    [Header("용의자 연동")]
    public SuspectEntrance suspectEntrance;
    public Inter_UI interrogationUI;

    private Animator suspectAnimator;
    private bool isProcessing = false; // 중복 전송 방지 플래그

    // 🟣 [신규 추가] 현재 심문 중인 용의자 ID
    public string currentSuspectId = "beautiful";

    // 🟣 [신규 추가] 다른 스크립트에서 호출하여 현재 용의자를 변경
    public void SetCurrentSuspect(string suspectId)
    {
        if (string.IsNullOrEmpty(suspectId)) return;
        currentSuspectId = suspectId;
        Debug.Log($"<color=cyan>[ChatManager]</color> currentSuspectId set to: {currentSuspectId}");
        Debug.Log($"<color=cyan>[ChatManager]</color> {currentSuspectId}를 심문 대상으로 수신했습니다.");
    }
    // 🟢 [신규 추가] 현재 첨부된 아이템 상태 저장 변수
    private string selectedItemId = "";
    private string selectedItemName = "";
    private bool hasSelectedItem = false;

    // 백엔드로 보낼 요청 데이터 구조
    [System.Serializable]
    public class ChatRequestPayload
    {
        public string message;
        public bool is_item;
        public string item_id;
        public string suspect_id;
    }

    // 서버 응답 구조 매핑
    [System.Serializable]
    public class ServerResponse
    {
        public string suspect_id;
        public string response;
        public string emotion; // "normal", "smirk", "sad", "nervous", "angry", "panic"
        public int tension;
        public int tensionDelta;
        public int bpm;
        public bool evidenceValid;
        public bool deceptive;
        public bool caseResolved;
        public bool isRetried;
    }

    private void Awake()
    {
        ResolveSuspectAnimator();
        ClearSelectedItem(); // 초기화
        if (interrogationUI == null) interrogationUI = FindObjectOfType<Inter_UI>();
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

    // 🕵️‍♂️ [1] 텍스트 전송 버튼 연결 함수
    public void OnClickSend()
    {
        if (isProcessing) return;

        string userText = inputField.text.Trim();
        if (string.IsNullOrEmpty(userText)) return;

        string displayMessage = "";
        string promptForLLM = "";
        ChatRequestPayload payload;

        // 🟡 [기능 변경] 첨부된 아이템이 있는지에 따라 전송 payload 및 말풍선 분기
        if (hasSelectedItem)
        {
            // 1. 아이템이 첨부된 경우 (물증 제시 + 유저 추리 조합)
            displayMessage = $"[증거 제시: {selectedItemName}]\n\"{userText}\"";
            promptForLLM = $"[시스템: 플레이어가 '{selectedItemName}'(ID: {selectedItemId}) 증거를 제시하며 다음과 같이 말했습니다.]\n{userText}";

            payload = new ChatRequestPayload
            {
                message = promptForLLM,
                is_item = true,
                item_id = selectedItemId
            };
        }
        else
        {
            // 2. 일반 텍스트 대화인 경우
            displayMessage = userText;
            promptForLLM = userText;

            payload = new ChatRequestPayload
            {
                message = promptForLLM,
                is_item = false,
                item_id = ""
            };
        }

        // 🟣 [신규 추가] 현재 활성 용의자 ID를 payload에 포함
        if (payload != null)
        {
            payload.suspect_id = currentSuspectId;
        }
        // 플레이어 말풍선 생성 및 입력창 초기화
        CreateMessage(playerMessagePrefab, displayMessage);
        inputField.text = "";

        // 서버 전송 코루틴 시작
        StartCoroutine(SendRequestWithHumanDelay(payload));

        // 🟢 [신규 추가] 전송 후 첨부되었던 아이템 상태 초기화
        ClearSelectedItem();
    }

    // 🟢 [신규 추가] 유니티 Button OnClick 이벤트 등록 전용 (인자 1개)
    // 아이템 버튼 클릭 시 즉시 전송하지 않고 "첨부(선택)" 상태로 만듭니다.
    public void OnClickSelectItemByName(string itemName)
    {
        string defaultItemId = itemName.Replace(" ", "_").ToLower();
        SelectItemForAttack(itemName, defaultItemId);
    }

    // 🟢 [신규 추가] 아이템 선택/해제 토글 로직
    public void SelectItemForAttack(string itemName, string itemId)
    {
        // 이미 같은 아이템이 선택되어 있으면 클릭 시 선택 해제
        if (hasSelectedItem && selectedItemId == itemId)
        {
            ClearSelectedItem();
            Debug.Log($"<color=yellow>[아이템 해제]</color> {itemName} 첨부 취소");
            return;
        }

        // 아이템 선택(첨부)
        selectedItemName = itemName;
        selectedItemId = itemId;
        hasSelectedItem = true;

        if (attachedItemText != null)
        {
            attachedItemText.gameObject.SetActive(true);
            attachedItemText.text = $"[첨부된 물증: {itemName}]";
        }

        Debug.Log($"<color=cyan>[아이템 첨부]</color> {itemName} (ID: {itemId}) 선택됨");
    }

    // 🟢 [신규 추가] 첨부된 아이템 선택 해제 헬퍼 함수
    public void ClearSelectedItem()
    {
        selectedItemName = "";
        selectedItemId = "";
        hasSelectedItem = false;

        if (attachedItemText != null)
        {
            attachedItemText.text = "";
            attachedItemText.gameObject.SetActive(false);
        }
    }

    // 🌐 [2] 서버 통신 처리 메인 코루틴 (공통 처리)
    private IEnumerator SendRequestWithHumanDelay(ChatRequestPayload payload)
    {
        isProcessing = true;

        yield return new WaitForSeconds(0.5f);

        GameObject pendingBubble = CreateMessage(aiMessagePrefab, "음. . .");

        string url = "http://15.165.65.99:3000/api/chat";

        // JSON 직렬화
        string json = JsonUtility.ToJson(payload);
        Debug.Log($"[심문 요청] suspect_id={payload.suspect_id} | is_item={payload.is_item} | item_id={payload.item_id} | message={payload.message}");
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
            Debug.Log($"[심문 서버 응답 원문] {jsonResponse}");
            HandleServerResponse(jsonResponse, pendingBubble);
        }
        else
        {
            UpdateBubbleText(pendingBubble, "미안해요. 지금은 대답할 수 없을거 같아요.");
            Debug.LogError($"<color=red><b>[통신 에러]</b></color> Node.js 서버 연결 실패: {request.error}");
        }

        isProcessing = false;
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
            Debug.Log($"[심문 응답 파싱] suspect_id={data.suspect_id} | tension={tensionValue} | delta={data.tensionDelta} | bpm={data.bpm}");

            // 1. 화면 말풍선 텍스트 갱신
            UpdateBubbleText(bubbleToUpdate, replyText);

            // 2. 🎬 감정 Blend Tree 및 애니메이션 스위치 제어
            ApplySuspectEmotion(emotionTag);

            if (interrogationUI == null) interrogationUI = FindObjectOfType<Inter_UI>();
            if (interrogationUI != null)
            {
                interrogationUI.UpdateBPM(tensionValue);
            }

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
            case "normal": emotionIndex = 0.0f; break;
            case "smirk": emotionIndex = 1.0f; break;
            case "sad": emotionIndex = 2.0f; break;
            case "nervous": emotionIndex = 3.0f; break;
            case "angry": emotionIndex = 4.0f; break;
            case "panic": emotionIndex = 5.0f; break;
            default: emotionIndex = 0.0f; break;
        }

        // 말하기 상태 ON & 감정 설정
        suspectAnimator.SetBool("IsTalking", true);
        suspectAnimator.SetFloat("EmotionIndex", emotionIndex);

        StopCoroutine("ResetTalkingState");
        StartCoroutine(ResetTalkingState(4.0f));
    }

    private IEnumerator ResetTalkingState(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (suspectAnimator != null)
        {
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
                AutoScrollToBottom();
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
        AutoScrollToBottom();

        return newMessage;
    }


// 🟢 [추가] 자동 스크롤 트리거 함수
private void AutoScrollToBottom()
{
    if (scrollRect != null)
    {
        StartCoroutine(ScrollToBottomCoroutine());
    }
}

// 🟢 [추가] Canvas 레이아웃 갱신 후 맨 아래로 스크롤하는 코루틴
// (UI 레이아웃 계산이 1프레임 뒤에 완료되기 때문에 WaitForEndOfFrame이 필수입니다)
private IEnumerator ScrollToBottomCoroutine()
{
    yield return new WaitForEndOfFrame();
    Canvas.ForceUpdateCanvases();
    if (scrollRect != null)
    {
        scrollRect.verticalNormalizedPosition = 0f; // 0f = 최하단
    }
}
}
