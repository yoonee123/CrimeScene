using TMPro;
using UnityEngine;

/// <summary>
/// 현장 안내 문구의 공용 창구 (Docs/Specs/Field_Interaction.md 4장). 씬에 1개(Field/FieldUI).
/// 상호작용마다 문구가 다르고 트리거가 겹칠 수 있으므로, 안내를 띄운 "주인"을 기억한다.
/// Hide 는 자기가 주인일 때만 숨기므로, 트리거 둘이 겹친 자리에서 한쪽이 나가도 다른 쪽 안내가 꺼지지 않는다.
/// 이 컴포넌트가 없는 씬(심문·오프닝)에서는 호출하는 쪽이 Instance 가 null 인 것을 보고 조용히 넘어간다.
/// </summary>
public class FieldPrompt : MonoBehaviour
{
    public static FieldPrompt Instance { get; private set; }

    [Header("안내")]
    [Tooltip("켜고 끌 안내 오브젝트 (지금의 Field/FieldUI/EvidencePrompt)")]
    [SerializeField] private GameObject root;

    [Tooltip("문구를 쓸 TMP_Text")]
    [SerializeField] private TMP_Text label;

    [Tooltip("문구 앞에 붙는 키 안내")]
    [SerializeField] private string keyHint = "[E] ";

    // 지금 안내를 띄운 주인. Hide 는 이 주인이 부를 때만 받아들인다.
    private object owner;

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
        if (label != null) label.text = keyHint + text;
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

    private void ClearPrompt()
    {
        owner = null;
        if (label != null) label.text = string.Empty;
        if (root != null && root.activeSelf) root.SetActive(false);
    }
}
