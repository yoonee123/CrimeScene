using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 국과수 감정 결과·감정서 전문 보기 (Docs/Specs/Forensics_Round2.md 5-3).
/// 쉬는 시간 화면(RoundBreakPanel)의 단서 목록에서 줄을 누르면 연다.
/// 본문은 서버 desc_after(감정 완료 행은 2라운드 값)를 그대로 쓴다 — 클라이언트에 문구를 두지 않는다.
/// 구분선은 문자(─)가 아니라 씬의 얇은 Image 로 긋는다 (폰트에 ─·〜·－ 글리프가 없다, 명세 5-3).
/// ESC·닫기 버튼으로 닫는다. 열려 있는 동안 UIFocus 를 쥔다.
/// </summary>
public class ForensicsReportPanel : MonoBehaviour
{
    [Header("화면")]
    [Tooltip("화면 루트. 처음엔 꺼져 있다. 비어 있으면 이 오브젝트")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [Tooltip("아이템 이미지 (선택). Resources/ItemIcons/<item_id> 가 있으면 보이고, 없거나 비어 있으면 숨긴다")]
    [SerializeField] private Image iconImage;
    [Tooltip("보고서 본문 (ScrollRect 안)")]
    [SerializeField] private TMP_Text bodyText;
    [Tooltip("본문 스크롤 (선택). 열 때 맨 위로 올린다")]
    [SerializeField] private ScrollRect bodyScrollRect;
    [SerializeField] private Button closeButton;

    [Header("입력")]
    [SerializeField] private KeyCode closeKey = KeyCode.Escape;

    private const string NotFoundMessage = "보고서를 불러오지 못했습니다. 잠시 뒤 다시 열어 주세요.";

    /// <summary>열려 있는지</summary>
    public bool IsOpen => Root != null && Root.activeSelf;

    /// <summary>지금 보여 주는 item_id. 닫혀 있으면 null</summary>
    public string CurrentItemId { get; private set; }

    private GameObject Root => panel != null ? panel : gameObject;

    private void Awake()
    {
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        // panel 이 따로 있으면 처음엔 끈다. 이 오브젝트 자체가 루트면 씬에서 꺼 두는 것으로 충분하다
        if (panel != null && panel != gameObject) panel.SetActive(false);
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(closeKey)) Close();
    }

    private void OnDisable()
    {
        UIFocus.Release(this);
    }

    private void OnDestroy()
    {
        UIFocus.Release(this);
    }

    /// <summary>그 아이템의 보고서를 연다. 본문은 EvidenceState 캐시의 desc_after</summary>
    public void Show(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return;

        EvidenceState evidence = EvidenceState.Instance;
        EvidenceItem item = null;
        bool found = evidence != null && evidence.TryGetItem(itemId, out item) && item != null;

        CurrentItemId = itemId;
        if (titleText != null) titleText.text = found && !string.IsNullOrEmpty(item.item_name) ? item.item_name : itemId;
        if (bodyText != null) bodyText.text = found && !string.IsNullOrEmpty(item.desc_after) ? item.desc_after : NotFoundMessage;
        if (!found) Debug.LogWarning($"[ForensicsReportPanel] 증거 캐시에 {itemId} 가 없습니다.", this);
        ShowIcon(itemId);

        Root.SetActive(true);
        UIFocus.Acquire(this);

        if (bodyScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            bodyScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    // 아이템 이미지 — ItemInventoryManager 와 같은 경로 규칙 (Resources/ItemIcons/<item_id>)
    private void ShowIcon(string itemId)
    {
        if (iconImage == null) return;

        Sprite icon = Resources.Load<Sprite>("ItemIcons/" + itemId);
        iconImage.sprite = icon;
        iconImage.gameObject.SetActive(icon != null);
    }

    /// <summary>닫는다</summary>
    public void Close()
    {
        CurrentItemId = null;
        if (Root.activeSelf) Root.SetActive(false);
        UIFocus.Release(this);
    }
}
