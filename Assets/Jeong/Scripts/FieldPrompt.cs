using TMPro;
using UnityEngine;

/// <summary>
/// 현장 안내 문구의 공용 창구 (Docs/Specs/Field_Interaction.md 4장). 씬에 1개(Field/FieldUI).
/// 상호작용마다 문구가 다르고 트리거가 겹칠 수 있으므로, 안내를 띄운 "주인"을 기억한다.
/// Hide 는 자기가 주인일 때만 숨기므로, 트리거 둘이 겹친 자리에서 한쪽이 나가도 다른 쪽 안내가 꺼지지 않는다.
/// 이 컴포넌트가 없는 씬(심문·오프닝)에서는 호출하는 쪽이 Instance 가 null 인 것을 보고 조용히 넘어간다.
/// 키 안내는 문구 뒤에 붙는다 — "수집 [E]", "조사하기 [E]" (Docs/Specs/Field_Aim.md 5-2).
/// </summary>
public class FieldPrompt : MonoBehaviour
{
    public static FieldPrompt Instance { get; private set; }

    [Header("안내")]
    [Tooltip("켜고 끌 안내 오브젝트 (지금의 Field/FieldUI/EvidencePrompt)")]
    [SerializeField] private GameObject root;

    [Tooltip("문구를 쓸 TMP_Text")]
    [SerializeField] private TMP_Text label;

    // 옛 keyHint("[E] ", 문구 앞)를 대신한다. 프리팹에 남은 keyHint 값은 필드가 없어져 무시된다.
    // FormerlySerializedAs 로 옮기지 않는다 — "[E] " 에는 {0} 이 없어 문구가 사라진다.
    [Tooltip("문구 서식. {0} 자리에 문구가 들어간다. 키를 바꾸면 이 값만 고친다. ⚠ 확인 필요 — 제안값 \"{0} [E]\"")]
    [SerializeField] private string format = "{0} [E]";

    [Tooltip("증거 안내 문구. 모든 증거가 이 문구를 쓴다 (Field_Aim.md 2장)")]
    [SerializeField] private string evidenceText = "수집";

    /// <summary>증거 안내 문구 (서식을 입히기 전). EvidencePickup 이 읽는다</summary>
    public string EvidenceText => evidenceText;

    // 지금 안내를 띄운 주인. Hide 는 이 주인이 부를 때만 받아들인다.
    private object owner;

    // 서식이 잘못됐다는 경고는 한 번만 낸다
    private bool formatWarned;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"[FieldPrompt] 이미 인스턴스가 있어 {name} 의 컴포넌트를 비활성화합니다.");
            enabled = false;
            return;
        }
        Instance = this;

        if (root == null) Debug.LogWarning($"[FieldPrompt] {name}: root 가 연결되지 않았습니다. 안내가 보이지 않습니다.");
        if (label == null) Debug.LogWarning($"[FieldPrompt] {name}: label 이 연결되지 않았습니다. 문구가 바뀌지 않습니다.");

        // 주인이 없는 상태로 시작한다. 씬에 켜진 채 저장된 안내가 남아 있을 수 있다.
        ClearPrompt();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// 안내를 띄우고 주인을 갱신한다. 나중에 부른 쪽이 주인이 된다.
    /// </summary>
    public void Show(object owner, string text)
    {
        if (owner == null) return;

        this.owner = owner;
        if (label != null) label.text = Compose(text);
        if (root != null && !root.activeSelf) root.SetActive(true);
    }

    /// <summary>
    /// 자기가 주인일 때만 안내를 숨긴다. 다른 주인이 띄운 안내는 건드리지 않는다.
    /// </summary>
    public void Hide(object owner)
    {
        if (owner == null || !ReferenceEquals(this.owner, owner)) return;
        ClearPrompt();
    }

    // 서식에 문구를 넣는다. 서식이 비었거나 {0} 이 없거나 잘못됐으면 문구만 쓰고 한 번 경고한다
    private string Compose(string text)
    {
        if (!string.IsNullOrEmpty(format) && format.Contains("{0}"))
        {
            try
            {
                return string.Format(format, text);
            }
            catch (System.FormatException)
            {
                // 아래로 내려가 경고하고 문구만 쓴다
            }
        }

        if (!formatWarned)
        {
            Debug.LogWarning($"[FieldPrompt] {name}: format \"{format}\" 을 쓸 수 없어 문구만 띄웁니다. {{0}} 자리가 있어야 합니다.");
            formatWarned = true;
        }
        return text;
    }

    private void ClearPrompt()
    {
        owner = null;
        if (label != null) label.text = string.Empty;
        if (root != null && root.activeSelf) root.SetActive(false);
    }
}
