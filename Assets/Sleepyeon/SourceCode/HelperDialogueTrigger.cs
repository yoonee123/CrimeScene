using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class HelperDialogueTrigger : MonoBehaviour
{
    [Header("UI 연결")]
    [Tooltip("조력자 대사창 패널 (interrogationUI)")]
    public GameObject dialogueText;             

    [Tooltip("대사 텍스트 TMP (Text (TMP))")]
    public TextMeshProUGUI guideText;           

    [Tooltip("대사 종료 후 뜰 [M]키 안내 UI (Door_M)")]
    public GameObject nextUI;                   

    [Header("플레이어 제어")]
    [Tooltip("비어둘 경우 OnTriggerEnter 시 자동으로 찾습니다")]
    public GameObject playerObject;             
    public MonoBehaviour playerMovementScript;  

    [Header("대사 설정")]
    [TextArea]
    public string[] messages;                   // 인스펙터에 적은 대사 목록
    public float messageTime = 2.0f;            // 대사 전환 시간 (초)

    private bool hasTriggered = false;
    private CharacterController charController;
    private Rigidbody playerRigidbody;
    private List<MonoBehaviour> disabledScripts = new List<MonoBehaviour>();
    private HashSet<string> warnedAssetFields = new HashSet<string>();

    private void Awake()
    {
        // 시작 시 모든 UI 확실히 숨김 (CanvasGroup 이용)
        HideUI(dialogueText, nameof(dialogueText));
        HideUI(nextUI, nameof(nextUI));
    }

    private void Start()
    {
        HideUI(dialogueText, nameof(dialogueText));
        HideUI(nextUI, nameof(nextUI));
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        if (other.CompareTag("Player") || other.name.Contains("Player"))
        {
            if (playerObject == null)
                playerObject = other.transform.root.gameObject;

            TriggerNow();
        }
    }

    /// <summary>
    /// 트리거 상자에 닿지 않아도 지금 대사를 띄운다 (FieldRoomTimer 가 현장 진입 페이드가 끝나면 부른다, QA_Fix_Field_Notebook_Report.md 2장).
    /// 이미 뜬 적이 있으면 아무것도 하지 않는다. playerObject 가 비어 있으면 부르는 쪽이 먼저 채운다
    /// </summary>
    public void TriggerNow()
    {
        if (hasTriggered) return;
        hasTriggered = true;

        HideUI(nextUI, nameof(nextUI));

        // 1. 전체 시간 정지
        Time.timeScale = 0f;

        // 2. 플레이어 이동 정지
        FreezePlayer(true);

        // 3. 조력자 대화창 출력
        ShowUI(dialogueText, nameof(dialogueText));

        if (messages != null && messages.Length > 0 && guideText != null)
        {
            StartCoroutine(ShowSequence());
        }
        else
        {
            StartCoroutine(WaitAndFinish());
        }
    }

    IEnumerator ShowSequence()
    {
        // 인스펙터 대사 목록 순차 출력
        foreach (string msg in messages)
        {
            if (guideText != null && !IsAsset(guideText.gameObject, nameof(guideText)))
                guideText.text = msg;

            // Time.timeScale = 0 상태이므로 Realtime 대기 필수
            yield return new WaitForSecondsRealtime(messageTime);
        }

        if (guideText != null && !IsAsset(guideText.gameObject, nameof(guideText)))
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
        // 1. 대화창 비활성화
        HideUI(dialogueText, nameof(dialogueText));

        // 2. 일시정지 해제 및 플레이어 이동 복구
        Time.timeScale = 1f;
        FreezePlayer(false);

        // 3. [M] 안내 UI 활성화 (있는 경우)
        if (nextUI != null)
        {
            ShowUI(nextUI, nameof(nextUI));
        }
    }

    // UI 보이기 (CanvasGroup 및 SetActive 양쪽 안전 처리)
    private void ShowUI(GameObject targetUI, string fieldName)
    {
        if (targetUI == null) return;
        if (IsAsset(targetUI, fieldName)) return;

        targetUI.SetActive(true);

        CanvasGroup group = targetUI.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = targetUI.AddComponent<CanvasGroup>();
        }

        group.alpha = 1f;
        group.blocksRaycasts = true;
        group.interactable = true;
    }

    // UI 숨기기 (CanvasGroup 및 SetActive 양쪽 안전 처리)
    private void HideUI(GameObject targetUI, string fieldName)
    {
        if (targetUI == null) return;
        if (IsAsset(targetUI, fieldName)) return;

        CanvasGroup group = targetUI.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = targetUI.AddComponent<CanvasGroup>();
        }

        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
    }

    // 참조가 씬 오브젝트가 아니라 프리팹 에셋이면 true (에셋은 씬이 없다). 필드마다 경고 한 번
    private bool IsAsset(GameObject target, string fieldName)
    {
        if (target.scene.IsValid()) return false;

        if (warnedAssetFields.Add(fieldName))
        {
            Debug.LogWarning($"[HelperDialogueTrigger] {name}: '{fieldName}' 가 프리팹 에셋({target.name})을 가리킨다 — 씬 오브젝트로 연결해야 보인다. 에셋은 고치지 않고 건너뛴다.", this);
        }
        return true;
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