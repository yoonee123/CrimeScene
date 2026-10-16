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

    [Header("심전도 모니터 (Docs/Specs/Bpm_Ecg_Ui.md)")]
    [Tooltip("박동마다 파형 하나를 그리는 심전도 선. bpmIcon 이 비어 있어도 이것이 있으면 박동 루프가 돈다")]
    public EcgGraph ecgGraph;
    [Tooltip("선택. 숫자 아래 \"BPM\" 글자. 연결하면 시작할 때 글자를 \"BPM\" 으로 맞춘다")]
    public TMP_Text bpmLabelText;
    [Tooltip("색 진행도 p = (bpm - 최소) / (최대 - 최소) 의 최소·최대 bpm")]
    public float bpmColorMin = 62f;
    public float bpmColorMax = 145f;
    [Tooltip("p 가 이 값보다 작으면 평온 색 (⚠ 확인 필요)")]
    [Range(0f, 1f)]
    public float bpmWarnThreshold = 0.4f;
    [Tooltip("p 가 이 값보다 작으면 경계 색, 이상이면 위험 색 (⚠ 확인 필요)")]
    [Range(0f, 1f)]
    public float bpmDangerThreshold = 0.75f;
    public Color bpmCalmColor = new Color(0x4F / 255f, 0xD1 / 255f, 0x8B / 255f);
    public Color bpmWarnColor = new Color(0xF0 / 255f, 0xB2 / 255f, 0x3E / 255f);
    public Color bpmDangerColor = new Color(0xEF / 255f, 0x5A / 255f, 0x52 / 255f);

    [Header("비밀 누설 연출 (Docs/Specs/Leak_Cue.md)")]
    [Tooltip("선택. 누설 때 심장 소리를 낼 AudioSource (playOnAwake 끔). 비면 소리 없이 번쩍만 한다")]
    public AudioSource leakAudioSource;
    [Tooltip("선택. 심장 소리 음원 (⚠ 확인 필요). 비면 leakAudioSource 의 clip 을 쓴다")]
    public AudioClip leakClip;
    [Tooltip("번쩍 색. 기본은 위험 색과 같다")]
    public Color leakFlashColor = new Color(0xEF / 255f, 0x5A / 255f, 0x52 / 255f);
    [Tooltip("번쩍 전체 길이(초, Time.timeScale 과 무관) (⚠ 확인 필요)")]
    [Range(0.1f, 5f)]
    public float leakFlashSeconds = 1.2f;
    [Tooltip("번쩍 횟수. 번쩍 색으로 갔다 돌아오기 한 번이 1 (⚠ 확인 필요)")]
    [Range(1, 6)]
    public int leakFlashCount = 2;
    [Tooltip("선택. 숫자·심전도 선과 함께 번쩍일 그림(심박수 판 배경 등). 비면 숫자·선 색만 번쩍인다. 끝나면 번쩍 전 색으로 돌린다")]
    public UnityEngine.UI.Graphic leakFlashTarget;
    [Tooltip("누설 때 심장 아이콘이 한 번 크게 뛰는 배율 (⚠ 확인 필요)")]
    [Range(1f, 2f)]
    public float leakHeartBeatScale = 1.45f;

    [Header("Input Control")]
    public TMP_InputField chatInputField; // 수사관이 타이핑할 인풋필드

    [Header("심문 매니저 연동")]
    // 닫기(돌려보내기) 버튼(OnClickClose)이 돌려보내기를 요청할 대상. 비어 있으면 FindObjectOfType 으로 보완
    public Inter_Manager interrogationManager;

    [Header("세션 정보 (심문 엔진 v2)")]
    [Tooltip("남은 질문·증거 수를 표시할 텍스트")]
    [SerializeField] private TMP_Text sessionInfoText;
    [Tooltip("안내 문구와 입력 잠금 사유를 표시할 텍스트. 연결하지 않으면 ChatManager 가 말풍선으로 대체한다")]
    [SerializeField] private TMP_Text noticeText;
    [Tooltip("입력 잠금 시 함께 비활성화할 전송 버튼")]
    [SerializeField] private UnityEngine.UI.Button sendButton;
    [Tooltip("잠금이 아닌 안내 문구가 화면에 남는 시간(초). 0 이면 지우지 않는다")]
    [SerializeField] private float noticeDuration = 4f;

    [Header("디버그")]
    [Tooltip("긴장도 초기화 버튼. 에디터·Development Build 에서만 활성화된다")]
    [SerializeField] private GameObject resetTensionButton;

    public int CurrentBpm { get; private set; }

    /// <summary>
    /// 안내 문구를 표시할 대상(noticeText)이 연결돼 있는지. false 면 호출 측이 다른 경로로 대체한다
    /// </summary>
    public bool HasNoticeTarget => noticeText != null;

    /// <summary>
    /// 입력창·전송 버튼이 잠겨 있는지
    /// </summary>
    public bool IsInputLocked => isInputLocked;

    private bool isInputLocked;
    private Coroutine noticeRoutine;
    private int baseTension;
    private int baseBpm;
    private Coroutine bpmRoutine;
    private Coroutine heartBeatRoutine;
    private Vector3 heartBaseScale = Vector3.one;

    // 누설 번쩍. null 이 아니면 번쩍 중이고 숫자·선 색은 번쩍 루틴이 칠한다
    private Coroutine leakFlashRoutine;
    // 번쩍 중인 leakFlashTarget 과 번쩍 전 색. 끝나거나 멈추면 이 그림을 이 색으로 돌린다
    private UnityEngine.UI.Graphic leakFlashingTarget;
    private Color leakTargetBaseColor;

    private void Awake()
    {
        // 릴리스 빌드에서는 디버그용 긴장도 초기화 버튼을 숨긴다. 에디터·개발 빌드에서는 씬 상태를 그대로 둔다.
        // 버튼 OnClick 은 씬에서 ChatManager.ResetTension 에 직접 연결한다 (Inter_UI 는 ChatManager 를 참조하지 않는다).
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
        if (resetTensionButton != null) resetTensionButton.SetActive(false);
#endif
    }

    void Start()
    {
        if (bpmIcon != null) heartBaseScale = bpmIcon.rectTransform.localScale;
        if (bpmLabelText != null) bpmLabelText.text = "BPM";
        if (interrogationManager == null) interrogationManager = FindObjectOfType<Inter_Manager>();
        // 게임 시작 시에는 심문 UI를 확실하게 꺼둡니다.
        HideUI();
    }

    // 🎯 [수정]: 용의자가 착석을 완료했을 때 'SuspectEntrance'가 이 오브젝트 자체를 켠 뒤, 세팅을 위해 호출할 함수
    public void SetupInterrogationUI(float initialTension)
    {
        // 🔴 [수정] 이제 패널 활성화는 부모나 Entrance가 담당하므로, 여기서는 값 세팅과 편의 기능만 수행합니다.

        // 이전 심문에서 걸어 둔 입력 잠금을 푼다. 남은 질문·증거는 서버 응답이 오면 채워진다
        SetInputLocked(false, "");
        UpdateSessionInfo(-1, -1);

        // 서버에서 관리하는 초기 긴장도를 BPM으로 변환
        UpdateBPM(Mathf.RoundToInt(initialTension));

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
        StopNoticeRoutine();
        StopLeakFlash();
        StopLeakSound();
    }

    /// <summary>
    /// 심문 패널의 닫기(= 돌려보내기) 버튼 OnClick 에 연결. 용의자만 돌려보내고 플레이어는 앉아 있다.
    /// 잠긴 용의자의 질문이 남아 있으면 매니저가 막고 안내한다 (Docs/Specs/Interrogation_Rounds.md 4-5).
    /// 자리에서 일어나기는 별도 "일어나기" 버튼(Inter_Manager.StandUp)으로 한다.
    /// </summary>
    public void OnClickClose()
    {
        if (interrogationManager == null) interrogationManager = FindObjectOfType<Inter_Manager>();

        if (interrogationManager == null)
        {
            Debug.LogError("[Inter_UI] Inter_Manager 를 찾지 못해 용의자를 돌려보낼 수 없습니다.");
            return;
        }

        interrogationManager.RequestDismiss();
    }

    private void OnDisable()
    {
        StopBpmRoutine();
        StopHeartBeat();
        StopNoticeRoutine();
        StopLeakFlash();
    }

    // ---------------------------------------------------------------
    // 심문 세션 표시 (심문 엔진 v2). 값은 전부 서버 응답에서 온다
    // ---------------------------------------------------------------

    /// <summary>
    /// 서버가 내려준 남은 질문·증거 수를 표시한다. 음수는 "아직 모름" 으로 보고 표시를 비운다
    /// </summary>
    public void UpdateSessionInfo(int questionsLeft, int evidenceLeft)
    {
        if (sessionInfoText == null) return;

        if (questionsLeft < 0 || evidenceLeft < 0)
        {
            sessionInfoText.text = "";
            return;
        }

        sessionInfoText.text = $"남은 질문 {questionsLeft} · 남은 증거 {evidenceLeft}";
    }

    /// <summary>
    /// 입력창과 전송 버튼을 잠그거나 푼다. 잠글 때의 사유는 안내 영역에 계속 남긴다
    /// </summary>
    public void SetInputLocked(bool locked, string reason)
    {
        isInputLocked = locked;

        if (chatInputField != null)
        {
            chatInputField.interactable = !locked;
            if (locked)
            {
                chatInputField.DeactivateInputField();
            }
            else if (mainPanel != null && mainPanel.activeInHierarchy)
            {
                chatInputField.ActivateInputField();
            }
        }

        if (sendButton != null) sendButton.interactable = !locked;

        StopNoticeRoutine();

        if (noticeText == null) return;

        if (locked)
        {
            noticeText.text = reason ?? "";
            noticeText.gameObject.SetActive(!string.IsNullOrEmpty(noticeText.text));
        }
        else
        {
            ClearNotice();
        }
    }

    /// <summary>
    /// 용의자 대사가 아닌 안내 문구를 표시한다. noticeDuration 뒤에 지워진다(잠금 상태에서는 남는다).
    /// 표시 대상이 없으면 false 를 돌려주므로 호출 측이 말풍선 등으로 대체할 수 있다
    /// </summary>
    public bool ShowNotice(string message)
    {
        if (noticeText == null) return false;

        StopNoticeRoutine();
        noticeText.text = message;
        noticeText.gameObject.SetActive(true);

        // 잠금 사유는 계속 남겨야 하므로 잠긴 상태에서는 자동으로 지우지 않는다.
        // 비활성 상태에서는 코루틴을 시작할 수 없으므로 그대로 둔다 (다음 심문 시작 시 지워진다).
        if (!isInputLocked && noticeDuration > 0f && isActiveAndEnabled)
        {
            noticeRoutine = StartCoroutine(ClearNoticeAfter(noticeDuration));
        }

        return true;
    }

    private IEnumerator ClearNoticeAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        noticeRoutine = null;
        ClearNotice();
    }

    private void ClearNotice()
    {
        if (noticeText == null) return;
        noticeText.text = "";
        noticeText.gameObject.SetActive(false);
    }

    private void StopNoticeRoutine()
    {
        if (noticeRoutine != null)
        {
            StopCoroutine(noticeRoutine);
            noticeRoutine = null;
        }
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
        RefreshBpmDisplay();

        if (bpmRoutine == null)
        {
            bpmRoutine = StartCoroutine(UpdateDisplayedBPM());
        }

        if (heartBeatRoutine == null && (bpmIcon != null || ecgGraph != null))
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

            RefreshBpmDisplay();
        }
    }

    // 숫자는 "71" 처럼 숫자만 표시한다("BPM" 은 판의 고정 글자). 숫자와 심전도 선에 같은 색을 입힌다.
    // 누설 번쩍 중에는 색을 번쩍 루틴이 칠한다 (끝나면 같은 BpmToColor 색으로 돌린다)
    private void RefreshBpmDisplay()
    {
        if (bpmText != null) bpmText.text = CurrentBpm.ToString();
        if (leakFlashRoutine == null) ApplyBpmColor(BpmToColor(CurrentBpm));
    }

    private void ApplyBpmColor(Color color)
    {
        if (bpmText != null) bpmText.color = color;
        if (ecgGraph != null) ecgGraph.color = color;
    }

    private Color BpmToColor(int bpm)
    {
        float progress = Mathf.Clamp01(Mathf.InverseLerp(bpmColorMin, bpmColorMax, bpm));
        if (progress < bpmWarnThreshold) return bpmCalmColor;
        if (progress < bpmDangerThreshold) return bpmWarnColor;
        return bpmDangerColor;
    }

    // firstBeatScale 이 0 보다 크면 첫 박동만 그 배율로 뛴다 (누설 연출). 그 뒤 박동은 heartBeatScale
    private IEnumerator AnimateHeartBeat(float firstBeatScale = 0f)
    {
        bool bigBeat = firstBeatScale > 0f;
        while (true)
        {
            float beatScale = bigBeat ? firstBeatScale : heartBeatScale;
            bigBeat = false;
            float beatDuration = Mathf.Max(0.05f, heartBeatDuration);
            float elapsed = 0f;

            // 박동 시점에 심전도 파형 하나를 시작한다
            if (ecgGraph != null) ecgGraph.Beat();

            while (elapsed < beatDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / beatDuration);
                if (bpmIcon != null)
                {
                    bpmIcon.rectTransform.localScale = Vector3.Lerp(
                        heartBaseScale,
                        heartBaseScale * beatScale,
                        Mathf.SmoothStep(0f, 1f, progress));
                }
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < beatDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / beatDuration);
                if (bpmIcon != null)
                {
                    bpmIcon.rectTransform.localScale = Vector3.Lerp(
                        heartBaseScale * beatScale,
                        heartBaseScale,
                        Mathf.SmoothStep(0f, 1f, progress));
                }
                yield return null;
            }

            if (bpmIcon != null) bpmIcon.rectTransform.localScale = heartBaseScale;
            float tensionProgress = Mathf.InverseLerp(10f, 100f, baseTension);
            float beatInterval = Mathf.Lerp(calmHeartbeatInterval, panicHeartbeatInterval, tensionProgress);
            yield return new WaitForSeconds(Mathf.Max(0.05f, beatInterval - beatDuration * 2f));
        }
    }

    // ---------------------------------------------------------------
    // 비밀 누설 연출 (Docs/Specs/Leak_Cue.md 4). ChatManager 가 누설 턴의 답 말풍선 뒤에 부른다
    // ---------------------------------------------------------------

    /// <summary>
    /// 심장 소리 한 번, 숫자·심전도 선(과 leakFlashTarget)을 leakFlashColor 로 leakFlashCount 번 번쩍, 심장 아이콘 한 번 크게 뛰기.
    /// 끝나면 숫자·선은 BpmToColor 규칙의 색으로 돌아간다. 숫자(CurrentBpm)·심전도 곡선·색 구간은 바꾸지 않는다.
    /// 판이 꺼져 있거나 UI 가 숨어 있으면 아무것도 하지 않는다. 번쩍 중에 다시 부르면 앞 번쩍을 멈추고 처음부터 한다.
    /// 비어 있는 필드는 건너뛴다
    /// </summary>
    public void PlayLeakCue()
    {
        if (!isActiveAndEnabled) return;
        if (mainPanel != null && !mainPanel.activeInHierarchy) return;
        if (bpmPanel != null && !bpmPanel.activeInHierarchy) return;

        PlayLeakSound();

        StopLeakFlash();
        leakFlashingTarget = IsSeparateFlashTarget(leakFlashTarget) ? leakFlashTarget : null;
        if (leakFlashingTarget != null) leakTargetBaseColor = leakFlashingTarget.color;
        leakFlashRoutine = StartCoroutine(LeakFlashRoutine());

        // 박동 루프를 크게 한 번 뛰는 박동부터 다시 시작한다 (심전도 파형도 이때 하나 그린다)
        if (heartBeatRoutine != null)
        {
            StopCoroutine(heartBeatRoutine);
            heartBeatRoutine = StartCoroutine(AnimateHeartBeat(leakHeartBeatScale));
        }
    }

    // 연속 누설이면 앞 소리를 멈추고 새로 낸다 (겹쳐 울리지 않게). leakAudioSource 는 누설 전용으로 둔다
    private void PlayLeakSound()
    {
        if (leakAudioSource == null || !leakAudioSource.isActiveAndEnabled) return;

        AudioClip clip = leakClip != null ? leakClip : leakAudioSource.clip;
        if (clip == null) return;

        leakAudioSource.Stop();
        leakAudioSource.PlayOneShot(clip);
    }

    private void StopLeakSound()
    {
        if (leakAudioSource != null && leakAudioSource.isActiveAndEnabled) leakAudioSource.Stop();
    }

    // 숫자·선은 따로 칠하므로 leakFlashTarget 이 그 둘 중 하나면 대상으로 보지 않는다
    private bool IsSeparateFlashTarget(UnityEngine.UI.Graphic target)
    {
        return target != null && target != bpmText && target != ecgGraph;
    }

    // 번쩍 색으로 갔다 돌아오기를 leakFlashCount 번. 매 프레임 지금 CurrentBpm 의 색에서 섞으므로
    // 번쩍 중에 UpdateBPM 이 와도 끝나면 맞는 색이다
    private IEnumerator LeakFlashRoutine()
    {
        int count = Mathf.Max(1, leakFlashCount);
        float duration = Mathf.Max(0.05f, leakFlashSeconds);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float cycle = Mathf.Clamp01(elapsed / duration) * count;
            float weight = Mathf.Sin(Mathf.PI * Mathf.Repeat(cycle, 1f));

            ApplyBpmColor(Color.Lerp(BpmToColor(CurrentBpm), leakFlashColor, weight));
            if (leakFlashingTarget != null) leakFlashingTarget.color = Color.Lerp(leakTargetBaseColor, leakFlashColor, weight);
            yield return null;
        }

        leakFlashRoutine = null;
        RestoreLeakFlashColors();
    }

    // 번쩍을 멈추고 색을 되돌린다. 번쩍 중이 아니면 아무것도 하지 않는다
    private void StopLeakFlash()
    {
        if (leakFlashRoutine == null) return;

        StopCoroutine(leakFlashRoutine);
        leakFlashRoutine = null;
        RestoreLeakFlashColors();
    }

    // 숫자·선은 BpmToColor 색으로, leakFlashTarget 은 번쩍 전 색으로
    private void RestoreLeakFlashColors()
    {
        ApplyBpmColor(BpmToColor(CurrentBpm));
        if (leakFlashingTarget != null) leakFlashingTarget.color = leakTargetBaseColor;
        leakFlashingTarget = null;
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
        // 숨김·심문 종료 때 선을 평평하게 되돌린다 (HideUI·OnDisable 이 여기를 거친다)
        if (ecgGraph != null) ecgGraph.Clear();
    }
}
