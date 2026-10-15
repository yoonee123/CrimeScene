using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 심문실 안내판 — 넘기는 안내판 6장 (Docs/Specs/Interrogation_Guide_Record.md 3장, UNITY-259).
/// 처음 심문실에 도착했을 때 한 번 띄우고, 위 [안내] 아이콘(Open)으로 다시 연다. "띄운 적" 은 인스턴스 값이라
/// 다시 하기(씬 다시 불러오기) 뒤에는 처음 도착 때 다시 한 번 뜬다.
/// 열려 있는 동안 UIFocus 를 쥐어 플레이어 조작을 막는다 (기록 화면 RoundBreakPanel 과 같은 방식). ESC·닫기·마지막 장의 [닫기]로 닫는다.
/// 이 컴포넌트는 root 의 부모 쪽(심문실 구역이 켜질 때 함께 켜지거나 늘 켜진 오브젝트)에 붙인다 — root 에 붙이면 닫힌 동안 도착 처리가 돌지 않는다.
/// 관리자(GameFlowManager)·페이드(ScreenFader) 정적 인스턴스만 본다. 관리자가 없는 씬(팀원 연습 씬)에서는 스스로 열지 않는다.
/// 버튼 OnClick 은 이 스크립트가 Awake 에서 붙인다 (인스펙터 OnClick 에 따로 넣지 않는다). [안내] 아이콘만 인스펙터에서 Open 에 연결한다.
/// </summary>
public class InterrogationGuide : MonoBehaviour
{
    [System.Serializable]
    public class Page
    {
        public string title;
        [TextArea(3, 12)] public string body;
    }

    [Header("화면")]
    [Tooltip("안내판 루트. 처음엔 꺼 둔다")]
    [SerializeField] private GameObject root;
    [Tooltip("쪽 표시 (선택)")]
    [SerializeField] private TMP_Text pageLabel;
    [Tooltip("⚠ 확인 필요: 쪽 표시 서식. {0} 지금 쪽, {1} 전체 쪽 수")]
    [SerializeField] private string pageLabelFormat = "심문 안내 · {0} / {1}";
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [Tooltip("이전. 첫 장에서는 눌리지 않는다")]
    [SerializeField] private Button prevButton;
    [Tooltip("다음. 마지막 장에서는 닫기로 동작하고 글자(버튼 자식 TMP)가 lastLabel 로 바뀐다")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private string nextLabel = "다음";
    [Tooltip("⚠ 확인 필요: 마지막 장에서 다음 버튼 글자")]
    [SerializeField] private string lastLabel = "닫기";
    [Tooltip("쪽 점 (선택). 지금 쪽까지 채운 점 + 나머지 빈 점 (예: 2/6 이면 ●●○○○○)")]
    [SerializeField] private TMP_Text dotsText;
    [SerializeField] private string filledDot = "●";
    [SerializeField] private string emptyDot = "○";

    [Header("내용 (⚠ 확인 필요 — 명세 7장)")]
    [SerializeField] private Page[] pages = DefaultPages();

    [Header("동작")]
    [Tooltip("처음 심문실에 도착했을 때 띄울지")]
    [SerializeField] private bool showOnFirstEntry = true;
    [Tooltip("닫는 키. 같은 프레임의 다른 Update(Inter_Manager 의 ESC 돌려보내기 등)가 끝난 뒤 LateUpdate 에서 닫는다")]
    [SerializeField] private KeyCode closeKey = KeyCode.Escape;

    /// <summary>안내판이 열려 있는지</summary>
    public bool IsOpen => root != null && root.activeSelf;

    private int currentPage;
    // 이 인스턴스가 안내판을 띄운 적이 있는지. 씬을 다시 불러오면 새 인스턴스라 false 로 시작한다
    private bool shownOnce;
    // 도착했지만 페이드가 끝나지 않아 아직 띄우지 않았다
    private bool pendingFirstOpen;
    private GameFlowManager subscribedFlow;
    private TMP_Text nextButtonLabel;

    // ---------------------------------------------------------------
    // 수명
    // ---------------------------------------------------------------

    private void Awake()
    {
        if (root == gameObject)
        {
            Debug.LogWarning("[InterrogationGuide] root 가 이 컴포넌트와 같은 오브젝트입니다. 닫힌 동안 도착 처리가 돌지 않으니 컴포넌트를 root 의 부모 쪽으로 옮기세요.", this);
        }

        if (prevButton != null) prevButton.onClick.AddListener(OnClickPrev);
        if (nextButton != null)
        {
            nextButton.onClick.AddListener(OnClickNext);
            nextButtonLabel = nextButton.GetComponentInChildren<TMP_Text>(true);
        }
        if (closeButton != null) closeButton.onClick.AddListener(Close);

        if (root != null && root != gameObject) root.SetActive(false);
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        // 구역 전환 등으로 꺼지면 안내판을 닫고 조작 차단을 푼다
        pendingFirstOpen = false;
        Unsubscribe();
        if (root != null && root != gameObject && root.activeSelf) root.SetActive(false);
        UIFocus.Release(this);
    }

    private void OnDestroy()
    {
        Unsubscribe();
        UIFocus.Release(this);
    }

    private void Update()
    {
        // 관리자가 늦게 깨어난 경우를 위한 지연 구독. 끝내 없으면(연습 씬) 스스로 열지 않는다
        if (subscribedFlow == null) TrySubscribe();
        if (pendingFirstOpen) TryOpenPending();
    }

    // ESC 는 LateUpdate 에서 닫는다. Update 에서 닫으면 실행 순서에 따라 같은 프레임의 Inter_Manager 가
    // 안내판이 이미 닫힌 것으로 보고 ESC 를 돌려보내기로 쓸 수 있다 (escapeBlockingPanels 에 root 를 넣는 것과 짝)
    private void LateUpdate()
    {
        if (IsOpen && Input.GetKeyDown(closeKey)) Close();
    }

    // ---------------------------------------------------------------
    // 열기·닫기
    // ---------------------------------------------------------------

    /// <summary>안내판을 연다 ([안내] 아이콘 OnClick). page 는 0 부터</summary>
    public void Open(int page = 0)
    {
        if (root == null)
        {
            Debug.LogWarning("[InterrogationGuide] root 가 연결되지 않아 안내판을 열 수 없습니다.", this);
            return;
        }
        if (pages == null || pages.Length == 0)
        {
            Debug.LogWarning("[InterrogationGuide] pages 가 비어 있어 안내판을 열 수 없습니다.", this);
            return;
        }

        shownOnce = true;
        pendingFirstOpen = false;
        root.SetActive(true);
        UIFocus.Acquire(this);
        ShowPage(page);
    }

    /// <summary>안내판을 닫는다</summary>
    public void Close()
    {
        if (root != null && root.activeSelf) root.SetActive(false);
        UIFocus.Release(this);
    }

    private void OnClickPrev()
    {
        if (currentPage > 0) ShowPage(currentPage - 1);
    }

    // 마지막 장의 다음 = 닫기
    private void OnClickNext()
    {
        if (IsLastPage()) Close();
        else ShowPage(currentPage + 1);
    }

    private void ShowPage(int index)
    {
        currentPage = Mathf.Clamp(index, 0, pages.Length - 1);
        Page page = pages[currentPage];

        if (titleText != null) titleText.text = page != null ? page.title ?? "" : "";
        if (bodyText != null) bodyText.text = page != null ? page.body ?? "" : "";
        if (pageLabel != null) pageLabel.text = FormatPageLabel(currentPage + 1, pages.Length);
        if (dotsText != null) dotsText.text = Dots(currentPage + 1, pages.Length);
        if (prevButton != null) prevButton.interactable = currentPage > 0;
        if (nextButtonLabel != null) nextButtonLabel.text = IsLastPage() ? lastLabel : nextLabel;
    }

    private bool IsLastPage()
    {
        return pages == null || currentPage >= pages.Length - 1;
    }

    private string FormatPageLabel(int page, int total)
    {
        try
        {
            return string.Format(pageLabelFormat ?? "", page, total);
        }
        catch (System.FormatException)
        {
            return $"{page} / {total}";
        }
    }

    private string Dots(int filled, int total)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < total; i++) sb.Append(i < filled ? filledDot : emptyDot);
        return sb.ToString();
    }

    // ---------------------------------------------------------------
    // 처음 도착 때 한 번 (명세 3장)
    // ---------------------------------------------------------------

    private void TrySubscribe()
    {
        GameFlowManager flow = GameFlowManager.Instance;
        if (flow == null || flow == subscribedFlow) return;

        Unsubscribe();
        flow.OnZoneChanged += HandleZoneChanged;
        subscribedFlow = flow;

        // 켜질 때 이미 심문실이면 같은 처리 (보통은 켜진 직후 OnZoneChanged 가 온다 — 구역 켜기가 이벤트보다 먼저다)
        if (flow.Current == GameZone.Interrogation) RequestFirstOpen();
    }

    private void Unsubscribe()
    {
        if (subscribedFlow != null) subscribedFlow.OnZoneChanged -= HandleZoneChanged;
        subscribedFlow = null;
    }

    private void HandleZoneChanged(GameZone previous, GameZone next)
    {
        if (next == GameZone.Interrogation)
        {
            RequestFirstOpen();
            return;
        }

        // 심문실을 떠나면 닫는다 (조작 차단은 RequestZone 이 이미 모두 풀었다)
        pendingFirstOpen = false;
        if (IsOpen) Close();
    }

    private void RequestFirstOpen()
    {
        if (!showOnFirstEntry || shownOnce) return;
        pendingFirstOpen = true;
        TryOpenPending();
    }

    // 페이드 중이면(검은 순간에 구역이 바뀐다) 다 밝아진 뒤에 연다
    private void TryOpenPending()
    {
        GameFlowManager flow = GameFlowManager.Instance;
        if (flow == null || flow.Current != GameZone.Interrogation)
        {
            pendingFirstOpen = false;
            return;
        }

        ScreenFader fader = ScreenFader.Instance;
        if (fader != null && fader.IsFading) return;

        pendingFirstOpen = false;
        if (IsOpen) shownOnce = true;
        else Open(0);
    }

    // ---------------------------------------------------------------
    // 기본 문구 (명세 7장, ⚠1 — 인스펙터에서 고친다)
    // ---------------------------------------------------------------

    private static Page[] DefaultPages()
    {
        return new[]
        {
            new Page
            {
                title = "심문을 시작하며",
                body = "· 용의자는 다섯 명. 이 중 한 명이 박혜리를 죽였다.\n"
                     + "· 심문석에서 E 로 앉고, 용의자 선택 창에서 [심문하기]를 눌러 불러 앉힌다.\n"
                     + "· 아래 입력창에 질문을 쓰고 Enter. 사건과 관련해 자유롭게 물을 수 있다.\n"
                     + "· 조작: E 앉기 · Enter 질문 · Tab 수첩 · 위 [기록]·[안내]"
            },
            new Page
            {
                title = "질문과 라운드",
                body = "· 심문은 두 라운드. 사이에 쉬는 시간이 있다.\n"
                     + "· 라운드마다 용의자 한 명에게 질문 8번. 남은 질문은 화면 위에 보인다.\n"
                     + "· 첫 질문을 하면 8번을 다 쓸 때까지 다른 용의자로 바꿀 수 없다. 질문하기 전이라면 [돌려보내기]로 용의자를 바꿀 수 있다.\n"
                     + "· 8번을 다 쓰면 용의자가 나가고, 다음 용의자를 고른다.\n"
                     + "· 다섯 명 모두 심문하면 라운드가 끝난다."
            },
            new Page
            {
                title = "긴장도와 심박수",
                body = "· 용의자를 몰아붙이면 긴장도가 오르고, 오른쪽 위 심박수가 빨라진다(초록 → 주황 → 빨강).\n"
                     + "· 그 사람의 약점을 구체적으로 찌를수록 많이 오른다. 엉뚱하거나 부드러운 말은 긴장을 풀어 준다.\n"
                     + "· 긴장이 어느 정도 오르면 숨긴 비밀이 대답 속에 새어 나오기 시작하고, 빨강에 가까울수록 비밀을 드러낸다.\n"
                     + "· 긴장도는 다음 라운드로 이어진다."
            },
            new Page
            {
                title = "증거 제시",
                body = "· 현장에서 주운 증거만 쓸 수 있다.\n"
                     + "· 아이템 창에서 증거를 누르면 입력창 왼쪽에 \"증거: 이름\" 이 붙는다. 질문과 함께 보내면 증거를 들이민다.\n"
                     + "· 증거는 라운드마다 용의자 한 명에게 한 번. 증거를 낸 질문도 질문 1번으로 센다.\n"
                     + "· 그 사람과 관계있는 증거일수록 크게 흔들린다. 관계없는 증거는 오히려 여유를 준다.\n"
                     + "· 같은 증거를 같은 사람에게 두 번 낼 수는 없다."
            },
            new Page
            {
                title = "쉬는 시간과 국과수 감정",
                body = "· 1라운드가 끝나면 쉬는 시간 화면이 열린다. 쉬는 시간에는 질문할 수 없다.\n"
                     + "· 용의자별 대화 기록을 다시 읽을 수 있다.\n"
                     + "· 현장에서 주운 증거 중 감정할 만한 것을 국과수가 자동으로 감정한다. 목록을 누르면 감정서 전문이 열린다.\n"
                     + "· 감정된 증거는 수첩의 설명이 바뀐다. 2라운드 전에 확인하자.\n"
                     + "· 준비되면 [2라운드 시작].\n"
                     + "· 대화 기록은 심문 중에도 언제든 위 [기록]으로 볼 수 있다."
            },
            new Page
            {
                title = "범인 지목",
                body = "· 1라운드가 끝난 뒤에만 지목할 수 있다(쉬는 시간 · 2라운드 · 심문 종료 뒤).\n"
                     + "· 위 [기록]을 열고 [지목하기] → 용의자 선택 → 확인. 심문 중인 용의자가 있으면 먼저 돌려보내야 한다.\n"
                     + "· 지목은 단 한 번, 되돌릴 수 없다. 맞히면 체포 성공, 틀리면 오인 체포.\n"
                     + "· 2라운드까지 모두 끝나면 더 질문할 수 없고 지목만 남는다."
            },
        };
    }
}
