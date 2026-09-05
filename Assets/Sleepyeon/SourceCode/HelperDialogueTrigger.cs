using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class HelperDialogueTrigger : MonoBehaviour
{
    [Header("UI 연결")]
    public GameObject dialogueText;             // 조력자 대사창 패널 (InterrogationUI)
    public TextMeshProUGUI guideText;           // 대사 텍스트 TMP
    public GameObject nextUI;                   // 대사 종료 후 뜰 [M]키 안내 UI (Open Door)

    [Header("플레이어 제어")]
    public GameObject playerObject;             // 플레이어 오브젝트
    public MonoBehaviour playerMovementScript;  // 이동/시야 스크립트

    [Header("대사 설정")]
    [TextArea]
    public string[] messages;                   // 조력자 대사 목록
    public float messageTime = 2.0f;            // 대사 전환 시간

    private bool hasTriggered = false;
    private CharacterController charController;
    private Rigidbody playerRigidbody;
    private List<MonoBehaviour> disabledScripts = new List<MonoBehaviour>();

    private void Awake()
    {
        SetUIActive(dialogueText, false);
        ForceHideNextUI();
    }

    private void Start()
    {
        ForceHideNextUI();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        if (other.CompareTag("Player") || other.name.Contains("Player"))
        {
            hasTriggered = true;

            if (playerObject == null) 
                playerObject = other.transform.root.gameObject;

            ForceHideNextUI();

            // 1. 전체 시간 정지
            Time.timeScale = 0f;

            // 2. 플레이어 이동 및 시야 회전 정지
            FreezePlayer(true);

            // 3. 조력자 대화창 출력
            SetUIActive(dialogueText, true);

            if (messages != null && messages.Length > 0 && guideText != null)
            {
                StartCoroutine(ShowSequence());
            }
            else
            {
                StartCoroutine(WaitAndFinish());
            }
        }
    }

    IEnumerator ShowSequence()
    {
        foreach (string msg in messages)
        {
            if (guideText != null) 
                guideText.text = msg;

            yield return new WaitForSecondsRealtime(messageTime);
        }

        if (guideText != null) 
            guideText.text = "";

        FinishDialogue();
    }

    IEnumerator WaitAndFinish()
    {
        yield return new WaitForSecondsRealtime(messageTime);
        FinishDialogue();
    }

    private void FinishDialogue()
    {
        // 1. 조력자 대화창 비활성화
        SetUIActive(dialogueText, false);

        // 2. 일시정지 및 플레이어 스크립트 해제
        Time.timeScale = 1f;
        FreezePlayer(false);

        // 3. [M] UI 강제 활성화 및 렌더링 보장
        ShowNextUI();
    }

    private void ForceHideNextUI()
    {
        if (nextUI == null) return;
        nextUI.SetActive(false);
        
        CanvasGroup group = nextUI.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }
    }

    private void ShowNextUI()
    {
        if (nextUI == null) return;

        Canvas parentCanvas = nextUI.GetComponentInParent<Canvas>(true);
        if (parentCanvas != null && !parentCanvas.gameObject.activeSelf)
        {
            parentCanvas.gameObject.SetActive(true);
        }

        nextUI.SetActive(true);

        CanvasGroup group = nextUI.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = 1f;
            group.blocksRaycasts = true;
            group.interactable = true;
        }

        RectTransform rect = nextUI.GetComponent<RectTransform>();
        if (rect != null)
        {
            Vector3 pos = rect.anchoredPosition3D;
            pos.z = 0;
            rect.anchoredPosition3D = pos;
        }

        nextUI.transform.SetAsLastSibling();
    }

    private void SetUIActive(GameObject targetUI, bool isActive)
    {
        if (targetUI == null) return;

        targetUI.SetActive(isActive);

        CanvasGroup group = targetUI.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = isActive ? 1f : 0f;
            group.blocksRaycasts = isActive;
            group.interactable = isActive;
        }
    }

    private void FreezePlayer(bool freeze)
    {
        if (playerObject == null) return;

        if (freeze)
        {
            disabledScripts.Clear();

            MonoBehaviour[] allScripts = playerObject.GetComponentsInChildren<MonoBehaviour>();
            foreach (var script in allScripts)
            {
                if (script != null && script != this && script.enabled)
                {
                    if (script.gameObject.GetComponent<RectTransform>() == null)
                    {
                        script.enabled = false;
                        disabledScripts.Add(script);
                    }
                }
            }

            if (Camera.main != null)
            {
                MonoBehaviour[] camScripts = Camera.main.GetComponents<MonoBehaviour>();
                foreach (var script in camScripts)
                {
                    if (script != null && script != this && script.enabled)
                    {
                        script.enabled = false;
                        disabledScripts.Add(script);
                    }
                }
            }

            charController = playerObject.GetComponentInChildren<CharacterController>();
            if (charController != null) charController.enabled = false;

            playerRigidbody = playerObject.GetComponentInChildren<Rigidbody>();
            if (playerRigidbody != null) playerRigidbody.isKinematic = true;

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            foreach (var script in disabledScripts)
            {
                if (script != null) 
                    script.enabled = true;
            }
            disabledScripts.Clear();

            if (charController != null) charController.enabled = true;
            if (playerRigidbody != null) playerRigidbody.isKinematic = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}