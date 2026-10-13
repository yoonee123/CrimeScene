using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// 엔딩 — 지목 결과에 따라 성공/실패 영상을 재생한다 (Docs/Specs/Ending_Video.md 3장).
/// Ending 구역 루트에 붙인다. 구역이 켜질 때(OnEnable) GameFlowManager.LastAccuseCorrect 를 읽어 영상을 고르고,
/// 영상이 끝나거나 건너뛰면 afterPanel(다시 하기 버튼 등)을 보인다. 구역이 꺼지면 멈추고 RenderTexture 를 해제한다.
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

    [Header("끝난 뒤")]
    [Tooltip("영상이 끝나면 보이는 패널 (다시 하기 버튼 등). 처음엔 꺼 둔다")]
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
        PlayClip(clip);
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
            videoPlayer.Stop();
        }

        ReleaseRenderTexture();
        if (afterPanel != null) afterPanel.SetActive(false);
    }

    private void Update()
    {
        if (!IsPlaying || !allowSkip) return;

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
    /// 영상 크기의 RenderTexture 를 만들어 screen 에 연결하고 Prepare 한다. 준비되면 HandlePrepared 가 Play 한다
    /// </summary>
    private void PlayClip(VideoClip clip)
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
            screen.enabled = true;
        }
        else
        {
            Debug.LogWarning("[EndingPlayer] screen 이 연결되지 않아 영상이 보이지 않습니다.", this);
        }

        videoPlayer.clip = clip;
        videoPlayer.targetTexture = renderTexture;
        SetupAudio(clip);

        IsPlaying = true;
        videoPlayer.Prepare();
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
        source.Play();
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
    /// 영상이 끝났거나 건너뛰었을 때: 멈추고 afterPanel 을 켠다
    /// </summary>
    private void Finish()
    {
        if (!IsPlaying) return;

        IsPlaying = false;
        videoPlayer.Stop();
        ShowAfterPanel();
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
