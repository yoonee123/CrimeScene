using UnityEngine;
using System.Collections;
using TMPro;

public class Inter_UI : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject mainPanel;      // 스크롤뷰와 인풋레이아웃이 담긴 부모 패널
    public GameObject bpmPanel;
    public UnityEngine.UI.Image bpmIcon;
    public TMP_Text bpmText;

    [Header("BPM Animation")]
    [Range(0.1f, 2f)]
    public float bpmUpdateInterval = 0.5f;
    [Range(0, 10)]
    public int bpmRandomVariation = 3;

    [Header("Heart Icon Animation")]
    [Range(1f, 1.5f)]
    public float heartBeatScale = 1.18f;
    [Range(0.05f, 0.3f)]
    public float heartBeatDuration = 0.12f;
    [Range(0.1f, 3f)]
    public float calmHeartbeatInterval = 1.5f;
    [Range(0.1f, 1f)]
    public float panicHeartbeatInterval = 0.4f;

    [Header("Input Control")]
    public TMP_InputField chatInputField; // 수사관이 타이핑할 인풋필드

    [Header("심문 매니저 연동")]
    // 닫기 버튼(OnClickClose)이 심문 종료를 요청할 대상. 비어 있으면 FindObjectOfType 으로 보완
    public Inter_Manager interrogationManager;

    public int CurrentBpm { get; private set; }
    private int baseTension;
    private int baseBpm;
    private Coroutine bpmRoutine;
    private Coroutine heartBeatRoutine;
    private Vector3 heartBaseScale = Vector3.one;

    void Start()
    {
        if (bpmIcon != null) heartBaseScale = bpmIcon.rectTransform.localScale;
        if (interrogationManager == null) interrogationManager = FindObjectOfType<Inter_Manager>();
        // 게임 시작 시에는 심문 UI를 확실하게 꺼둡니다.
        HideUI();
    }

    // 🎯 [수정]: 용의자가 착석을 완료했을 때 'SuspectEntrance'가 이 오브젝트 자체를 켠 뒤, 세팅을 위해 호출할 함수
    public void SetupInterrogationUI(float initialTension)
    {
        // 🔴 [수정] 이제 패널 활성화는 부모나 Entrance가 담당하므로, 여기서는 값 세팅과 편의 기능만 수행합니다.

        // 서버에서 관리하는 초기 긴장도를 BPM으로 변환
        UpdateBPM(Mathf.RoundToInt(initialTension));

        // 🖱️ 1인칭 게임 특성상 마우스를 화면에 가둬뒀을 확률이 높으므로, 커서를 해제해 줍니다.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // ⌨️ UI가 뜨자마자 플레이어가 마우스 클릭 없이 바로 키보드를 칠 수 있게 포커싱을 줍니다.
        if (chatInputField != null)
        {
            chatInputField.ActivateInputField();
        }
    }

    // 심문이 완전히 종료되거나 용의자가 체포되었을 때 깔끔하게 다 꺼줄 함수
    public void HideUI()
    {
        if (mainPanel != null) mainPanel.SetActive(false);
        if (bpmPanel != null) bpmPanel.SetActive(false);

        if (chatInputField != null)
        {
            chatInputField.DeactivateInputField();
        }

        StopBpmRoutine();
        StopHeartBeat();

        // 다시 인게임 1인칭 시점으로 돌리기 위해 커서 숨김
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    /// <summary>
    /// 심문 패널의 닫기 버튼 OnClick 에 연결. 심문 종료를 매니저에 위임한다
    /// </summary>
    public void OnClickClose()
    {
        if (interrogationManager == null) interrogationManager = FindObjectOfType<Inter_Manager>();

        if (interrogationManager == null)
        {
            Debug.LogError("[Inter_UI] Inter_Manager 를 찾지 못해 심문을 종료할 수 없습니다.");
            return;
        }

        interrogationManager.EndInterrogation();
    }

    private void OnDisable()
    {
        StopBpmRoutine();
        StopHeartBeat();
    }

    public int TensionToBPM(int tension)
    {
        int clampedTension = Mathf.Clamp(tension, 0, 100);
        if (clampedTension <= 20) return Mathf.RoundToInt(Mathf.Lerp(65f, 75f, clampedTension / 20f));
        if (clampedTension <= 50) return Mathf.RoundToInt(Mathf.Lerp(76f, 95f, (clampedTension - 21f) / 29f));
        if (clampedTension <= 80) return Mathf.RoundToInt(Mathf.Lerp(96f, 125f, (clampedTension - 51f) / 29f));
        return Mathf.RoundToInt(Mathf.Lerp(126f, 160f, (clampedTension - 81f) / 19f));
    }

    public void UpdateBPM(int tension)
    {
        baseTension = Mathf.Clamp(tension, 0, 100);
        baseBpm = TensionToBPM(baseTension);
        CurrentBpm = baseBpm;
        if (bpmPanel != null) bpmPanel.SetActive(true);
        if (bpmText != null) bpmText.text = $"{CurrentBpm} bpm";

        if (bpmRoutine == null)
        {
            bpmRoutine = StartCoroutine(UpdateDisplayedBPM());
        }

        if (heartBeatRoutine == null && bpmIcon != null)
        {
            heartBeatRoutine = StartCoroutine(AnimateHeartBeat());
        }
    }

    private IEnumerator UpdateDisplayedBPM()
    {
        while (true)
        {
            yield return new WaitForSeconds(bpmUpdateInterval);

            int randomOffset = Random.Range(-bpmRandomVariation, bpmRandomVariation + 1);
            CurrentBpm = Mathf.Clamp(baseBpm + randomOffset, 65, 160);

            if (bpmText != null)
            {
                bpmText.text = $"{CurrentBpm} bpm";
            }
        }
    }

    private IEnumerator AnimateHeartBeat()
    {
        while (true)
        {
            float beatDuration = Mathf.Max(0.05f, heartBeatDuration);
            float elapsed = 0f;

            while (elapsed < beatDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / beatDuration);
                bpmIcon.rectTransform.localScale = Vector3.Lerp(
                    heartBaseScale,
                    heartBaseScale * heartBeatScale,
                    Mathf.SmoothStep(0f, 1f, progress));
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < beatDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / beatDuration);
                bpmIcon.rectTransform.localScale = Vector3.Lerp(
                    heartBaseScale * heartBeatScale,
                    heartBaseScale,
                    Mathf.SmoothStep(0f, 1f, progress));
                yield return null;
            }

            bpmIcon.rectTransform.localScale = heartBaseScale;
            float tensionProgress = Mathf.InverseLerp(10f, 100f, baseTension);
            float beatInterval = Mathf.Lerp(calmHeartbeatInterval, panicHeartbeatInterval, tensionProgress);
            yield return new WaitForSeconds(Mathf.Max(0.05f, beatInterval - beatDuration * 2f));
        }
    }

    private void StopBpmRoutine()
    {
        if (bpmRoutine != null)
        {
            StopCoroutine(bpmRoutine);
            bpmRoutine = null;
        }
    }

    private void StopHeartBeat()
    {
        if (heartBeatRoutine != null)
        {
            StopCoroutine(heartBeatRoutine);
            heartBeatRoutine = null;
        }

        if (bpmIcon != null) bpmIcon.rectTransform.localScale = heartBaseScale;
    }
}
