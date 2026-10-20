using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// 엔딩 — 지목 결과에 따라 성공/실패 영상을 재생한다 (Docs/Specs/Ending_Video.md 3장).
/// Ending 구역 루트에 붙인다. 구역이 켜질 때(OnEnable) GameFlowManager.LastAccuseCorrect 를 읽어 영상을 고르고,
/// 영상이 끝나거나 건너뛰면 로그인 씬으로 간다(2026-10-20, QA_Fix_Flow_Ending.md 2장 — 불러올 수 없으면 다시 하기로 대체).
/// 화면(screen)은 첫 프레임이 실제로 온 뒤에 켠다(같은 문서 1장). 구역이 꺼지면 멈추고 RenderTexture 를 해제한다.
/// 커서는 만지지 않는다 — 엔딩 구역에는 플레이어가 없어 GameFlowManager 가 커서를 푼다.
/// </summary>
public class EndingPlayer : MonoBehaviour
{
    [Header("재생")]
    [Tooltip("비어 있으면 이 오브젝트에서 찾고, 없으면 붙인다")]
    [SerializeField] private VideoPlayer videoPlayer;
    [Tooltip("전체 화면 RawImage — 영상이 그려질 곳")]
    [SerializeField] private RawImage screen;
    [Tooltip("진범을 맞혔을 때 (Ending_Success)")]
    [SerializeField] private VideoClip successClip;
    [Tooltip("못 맞혔을 때 (Ending_Fail)")]
    [SerializeField] private VideoClip failClip;
    [Tooltip("⚠ 확인 필요: 성공 영상을 이 시각(초)부터 재생한다 — 영상 앞부분에 앵커·깜빡임이 있으면 건너뛴다. 0 이면 처음부터")]
    [SerializeField] private float startTimeSuccess = 0f;
    [Tooltip("⚠ 확인 필요: 실패 영상을 이 시각(초)부터 재생한다 — 영상 앞부분에 앵커·깜빡임이 있으면 건너뛴다. 0 이면 처음부터")]
    [SerializeField] private float startTimeFail = 0f;
    [Tooltip("⚠ 확인 필요: 성공 영상 재생 중 이 시각(초)에 이르면 skipToSuccess 로 한 번 건너뛴다 — 영상 가운데 깜빡임 구간. 0 이면 건너뛰지 않음")]
    [SerializeField] private float skipFromSuccess = 0f;
    [Tooltip("⚠ 확인 필요: 성공 영상 건너뛰기 도착 시각(초). skipFromSuccess 보다 커야 건너뛴다")]
    [SerializeField] private float skipToSuccess = 0f;
    [Tooltip("⚠ 확인 필요: 실패 영상 재생 중 이 시각(초)에 이르면 skipToFail 로 한 번 건너뛴다. 0 이면 건너뛰지 않음")]
    [SerializeField] private float skipFromFail = 0f;
    [Tooltip("⚠ 확인 필요: 실패 영상 건너뛰기 도착 시각(초). skipFromFail 보다 커야 건너뛴다")]
    [SerializeField] private float skipToFail = 0f;

    [Header("끝난 뒤")]
    [Tooltip("영상이 끝나거나 건너뛰면 불러올 씬 (Build Settings 0번 Assets/Jiho/Login.unity)")]
    [SerializeField] private string loginSceneName = "Login";
    [Tooltip("지목 결과·영상이 없을 때 보이는 패널 (다시 하기 버튼 등). 처음엔 꺼 둔다. 영상이 끝난 뒤에는 띄우지 않는다(2026-10-20)")]
    [SerializeField] private GameObject afterPanel;
    [Tooltip("누르면 씬의 GameRestart.RestartGame()")]
    [SerializeField] private Button restartButton;

    [Header("입력")]
    [Tooltip("켜면 Space·ESC·마우스 클릭으로 영상을 끝까지 건너뛴다 (⚠ 확인 필요 — 시연 녹화 편의로 기본 켬)")]
    [SerializeField] private bool allowSkip = true;

    // 클립 크기를 읽지 못할 때 쓰는 RenderTexture 크기 (해상도는 16:9 고정)
    private const int FallbackWidth = 1920;
    private const int FallbackHeight = 1080;

    /// <summary>영상을 준비하거나 재생하는 중인지. 끝나거나 건너뛰면 false</summary>
    public bool IsPlaying { get; private set; }

    private AudioSource audioSource;
    private RenderTexture renderTexture;
    private GameRestart gameRestart;
    private double pendingStartTime;
    // 재생 중 한 번 건너뛸 구간 (QA_Fix_Flow_Ending.md 1-1). skipDone 이면 다시 넘기지 않는다
    private double skipFrom;
    private double skipTo;
    private bool skipDone;

    private void Awake()
    {
        // 1. VideoPlayer 보완: 비어 있으면 자기에게서 찾고, 없으면 붙인다
        if (videoPlayer == null) videoPlayer = GetComponent<VideoPlayer>();
        if (videoPlayer == null) videoPlayer = gameObject.AddComponent<VideoPlayer>();

        videoPlayer.playOnAwake = false;
        videoPlayer.waitForFirstFrame = true;
        videoPlayer.isLooping = false;
        videoPlayer.skipOnDrop = true;
        videoPlayer.source = VideoSource.VideoClip;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;

        // 2. 오디오는 같은 오브젝트의 AudioSource 로 낸다 (다른 BGM 은 건드리지 않는다)
        audioSource = videoPlayer.GetComponent<AudioSource>();
        if (audioSource == null) audioSource = videoPlayer.gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (restartButton != null) restartButton.onClick.AddListener(OnClickRestart);
    }

    private void OnEnable()
    {
        videoPlayer.prepareCompleted += HandlePrepared;
        videoPlayer.loopPointReached += HandleFinished;
        videoPlayer.errorReceived += HandleError;

        if (afterPanel != null) afterPanel.SetActive(false);

        // 1. 지목 결과를 읽는다. 지목 전(null)이면 아무것도 재생하지 않는다 (명세 3장 ⚠2)
        bool? correct = GameFlowManager.Instance?.LastAccuseCorrect;
        if (!correct.HasValue)
        {
            Debug.LogWarning("[EndingPlayer] 지목 결과가 없어 영상을 재생하지 않습니다.", this);
            ShowAfterPanel();
            return;
        }

        // 2. 결과에 맞는 영상을 고른다
        VideoClip clip = correct.Value ? successClip : failClip;
        if (clip == null)
        {
            Debug.LogWarning($"[EndingPlayer] {(correct.Value ? "successClip" : "failClip")} 이 연결되지 않아 영상을 재생하지 않습니다.", this);
            ShowAfterPanel();
            return;
        }

        Debug.Log($"[EndingPlayer] 엔딩 영상 재생: {(correct.Value ? "성공" : "실패")} ({clip.name})");
        if (correct.Value) SetSkipRange(skipFromSuccess, skipToSuccess);
        else SetSkipRange(skipFromFail, skipToFail);
        PlayClip(clip, correct.Value ? startTimeSuccess : startTimeFail);
    }

    private void OnDisable()
    {
        // 다시 하기 뒤 다시 들어와도 처음부터 재생되게 전부 되돌린다
        IsPlaying = false;

        // 씬을 내릴 때는 VideoPlayer 가 먼저 파괴됐을 수 있다
        if (videoPlayer != null)
        {
            videoPlayer.prepareCompleted -= HandlePrepared;
            videoPlayer.loopPointReached -= HandleFinished;
            videoPlayer.errorReceived -= HandleError;
            videoPlayer.frameReady -= HandleFirstFrame;
            videoPlayer.sendFrameReadyEvents = false;
            videoPlayer.Stop();
        }

        ReleaseRenderTexture();
        if (afterPanel != null) afterPanel.SetActive(false);
    }

    private void Update()
    {
        if (!IsPlaying) return;

        SkipMiddleIfNeeded();

        if (!allowSkip) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0))
        {
            Debug.Log("[EndingPlayer] 엔딩 영상 건너뛰기");
            Finish();
        }
    }

    // ---------------------------------------------------------------
    // 재생
    // ---------------------------------------------------------------

    /// <summary>
    /// 영상 크기의 RenderTexture 를 만들어 screen 에 연결하고 Prepare 한다. 준비되면 HandlePrepared 가 Play 한다.
    /// screen 은 꺼 둔다 — 준비 중 그려지는 프레임이 비치지 않게, 첫 프레임이 온 뒤 HandleFirstFrame 이 켠다
    /// </summary>
    private void PlayClip(VideoClip clip, float startTime)
    {
        int width = clip.width > 0 ? (int)clip.width : FallbackWidth;
        int height = clip.height > 0 ? (int)clip.height : FallbackHeight;

        ReleaseRenderTexture();
        renderTexture = new RenderTexture(width, height, 0);
        renderTexture.name = "EndingVideo";
        renderTexture.Create();
        ClearToBlack(renderTexture);

        if (screen != null)
        {
            screen.texture = renderTexture;
            screen.enabled = false;
        }
        else
        {
            Debug.LogWarning("[EndingPlayer] screen 이 연결되지 않아 영상이 보이지 않습니다.", this);
        }

        videoPlayer.clip = clip;
        videoPlayer.targetTexture = renderTexture;
        SetupAudio(clip);
        pendingStartTime = startTime > 0f ? startTime : 0d;

        IsPlaying = true;
        videoPlayer.Prepare();
    }

    // 건너뛸 구간을 정한다. from 이 0 이하이거나 to 가 from 이하이면 건너뛰지 않는다
    private void SetSkipRange(float from, float to)
    {
        bool valid = from > 0f && to > from;
        skipFrom = valid ? from : 0d;
        skipTo = valid ? to : 0d;
        skipDone = !valid;
    }

    // 재생 중 skipFrom 에 이르면 한 번만 skipTo 로 넘긴다. 화면은 끄지 않는다 —
    // RenderTexture 에 마지막 프레임이 그대로 남아 있다가 새 위치의 프레임이 오면 이어 그려진다
    private void SkipMiddleIfNeeded()
    {
        if (skipDone || !videoPlayer.isPlaying) return;
        double now = videoPlayer.time;
        if (now < skipFrom) return;

        skipDone = true;
        if (now >= skipTo) return;   // 이미 지났으면(startTime 이 구간 뒤 등) 뒤로 돌리지 않는다

        Debug.Log($"[EndingPlayer] 영상 구간 건너뛰기 {skipFrom:0.##}s -> {skipTo:0.##}s");
        videoPlayer.time = skipTo;
    }

    // 소리 트랙이 있으면 첫 트랙을 AudioSource 로 보낸다. Prepare 전에 정해야 한다
    private void SetupAudio(VideoClip clip)
    {
        if (clip.audioTrackCount == 0)
        {
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            return;
        }

        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.controlledAudioTrackCount = 1;
        videoPlayer.EnableAudioTrack(0, true);
        videoPlayer.SetTargetAudioSource(0, audioSource);
    }

    private void HandlePrepared(VideoPlayer source)
    {
        // 준비 중에 건너뛰었으면 재생하지 않는다
        if (!IsPlaying) return;

        if (pendingStartTime > 0d) source.time = pendingStartTime;

        // 첫 프레임이 실제로 오면 화면을 켠다 (한 번만 받고 끈다)
        source.frameReady -= HandleFirstFrame;
        source.frameReady += HandleFirstFrame;
        source.sendFrameReadyEvents = true;
        source.Play();
    }

    private void HandleFirstFrame(VideoPlayer source, long frameIdx)
    {
        source.frameReady -= HandleFirstFrame;
        source.sendFrameReadyEvents = false;

        if (!IsPlaying) return;
        if (screen != null && renderTexture != null) screen.enabled = true;
    }

    private void HandleFinished(VideoPlayer source)
    {
        Finish();
    }

    private void HandleError(VideoPlayer source, string message)
    {
        Debug.LogWarning($"[EndingPlayer] 영상 재생 오류: {message}", this);
        Finish();
    }

    /// <summary>
    /// 영상이 끝났거나 건너뛰었을 때: 멈추고 화면을 검게 한 뒤 로그인 씬으로 간다 (판은 띄우지 않는다)
    /// </summary>
    private void Finish()
    {
        if (!IsPlaying) return;

        IsPlaying = false;
        videoPlayer.frameReady -= HandleFirstFrame;
        videoPlayer.sendFrameReadyEvents = false;
        videoPlayer.Stop();

        // 씬이 바뀌기 전 프레임에 마지막 장면·앵커가 남지 않게 검게 지운다
        if (renderTexture != null) ClearToBlack(renderTexture);

        GoToLogin();
    }

    // 로그인 씬으로 간다. 서버 초기화는 로그인·GUEST 버튼이 한다. 불러올 수 없으면 다시 하기로 대체한다
    private void GoToLogin()
    {
        if (!Application.CanStreamedLevelBeLoaded(loginSceneName))
        {
            Debug.LogWarning($"[EndingPlayer] '{loginSceneName}' 씬이 빌드 씬 목록에 없어 다시 하기로 대체합니다.", this);
            OnClickRestart();
            return;
        }

        Debug.Log($"[EndingPlayer] 엔딩이 끝나 '{loginSceneName}' 씬을 로드합니다.");
        UIFocus.ReleaseAll();
        SceneManager.LoadScene(loginSceneName);
    }

    private void ShowAfterPanel()
    {
        // 재생할 영상이 없으면 빈 RawImage 가 흰 화면으로 보이지 않게 끈다
        if (renderTexture == null && screen != null) screen.enabled = false;

        if (afterPanel != null)
        {
            afterPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning("[EndingPlayer] afterPanel 이 연결되지 않았습니다.", this);
        }
    }

    // ---------------------------------------------------------------
    // 다시 하기
    // ---------------------------------------------------------------

    private void OnClickRestart()
    {
        if (gameRestart == null) gameRestart = FindObjectOfType<GameRestart>(true);
        if (gameRestart == null)
        {
            Debug.LogWarning("[EndingPlayer] 씬에 GameRestart 가 없어 다시 하기를 할 수 없습니다.", this);
            return;
        }

        gameRestart.RestartGame();   // 진행 중이면 GameRestart 가 무시한다
    }

    // ---------------------------------------------------------------
    // RenderTexture
    // ---------------------------------------------------------------

    // 첫 프레임이 나오기 전에 RenderTexture 의 초기 내용이 비치지 않게 검게 지운다
    private static void ClearToBlack(RenderTexture target)
    {
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        GL.Clear(true, true, Color.black);
        RenderTexture.active = previous;
    }

    private void ReleaseRenderTexture()
    {
        if (videoPlayer != null) videoPlayer.targetTexture = null;
        if (screen != null) screen.texture = null;
        if (renderTexture == null) return;

        renderTexture.Release();
        Destroy(renderTexture);
        renderTexture = null;
    }
}
