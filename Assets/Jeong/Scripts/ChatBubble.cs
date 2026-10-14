using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 심문 대화창 말풍선 하나. 말풍선 프리팹 루트에 붙는다 (Docs/Specs/Chat_UI_Messenger.md 3장, UNITY-255).
/// 받은 글·초상화만 그린다 — 다른 컴포넌트·씬을 찾지 않는다.
///
/// 폭 맞추기: 짧은 글은 짧은 말풍선, 긴 글은 maxWidth 에서 줄바꿈한다. 글이 바뀔 때마다 다시 계산한다.
/// body 가 bubble 의 바로 아래 자식이고 bubble 에 레이아웃 그룹이 없으면 body 를 padding 만큼 안쪽에 맞춘다
/// (여백 값이 이 컴포넌트 한 곳에만 있게).
/// </summary>
public class ChatBubble : MonoBehaviour
{
    [Tooltip("본문")]
    [SerializeField] private TMP_Text body;
    [Tooltip("선택: 초상화 동그라미(용의자 말풍선만). 초상화가 없으면 숨긴다")]
    [SerializeField] private Image avatar;
    [Tooltip("배경 판(폭을 맞출 대상)")]
    [SerializeField] private RectTransform bubble;
    [Tooltip("폭 제한용. 보통 bubble 에 붙인다")]
    [SerializeField] private LayoutElement bubbleLayout;
    [Tooltip("⚠ 말풍선 최대 폭(px, 1920×1080 기준)")]
    [SerializeField] private float maxWidth = 380f;
    [Tooltip("⚠ 글과 테두리 사이 (가로, 세로)")]
    [SerializeField] private Vector2 padding = new Vector2(20f, 14f);

    private bool bodyFitted;

    /// <summary>본문을 넣고, 초상화가 있으면 보이고 없으면 동그라미를 숨긴다</summary>
    public void Set(string text, Sprite avatarSprite)
    {
        SetAvatar(avatarSprite);
        SetText(text);
    }

    /// <summary>본문만 바꾼다 ("음. . ." 생각 중 → 답으로 바뀔 때)</summary>
    public void SetText(string text)
    {
        if (body == null) return;

        body.text = text ?? "";
        FitWidth();
    }

    private void SetAvatar(Sprite avatarSprite)
    {
        if (avatar == null) return;

        bool show = avatarSprite != null;
        if (show) avatar.sprite = avatarSprite;

        // 동그라미가 마스크 부모(Knob + Mask)라면 그 부모째 숨긴다 — 빈 회색 동그라미가 남지 않게
        GameObject circle = AvatarCircle();
        if (circle.activeSelf != show) circle.SetActive(show);
    }

    // 초상화 Image 의 부모가 원형 마스크이고 말풍선 루트·배경 판이 아니면 그 부모가 동그라미다
    private GameObject AvatarCircle()
    {
        Transform parent = avatar.transform.parent;
        if (parent != null && parent != transform && parent != bubble
            && (parent.GetComponent<Mask>() != null || parent.GetComponent<RectMask2D>() != null))
        {
            return parent.gameObject;
        }
        return avatar.gameObject;
    }

    // 글 폭에 맞춰 말풍선 폭·높이를 정한다. 최대 폭을 넘으면 그 폭에서 줄바꿈된다
    private void FitWidth()
    {
        if (bubble == null) return;

        FitBodyInsideBubble();

        float innerMax = Mathf.Max(1f, maxWidth - padding.x * 2f);
        Vector2 size = body.GetPreferredValues(body.text, innerMax, 0f);

        // 올림 + 1px: 잰 폭 그대로 두면 소수점 차이로 마지막 낱말이 다음 줄로 넘어갈 수 있다
        float innerWidth = Mathf.Min(innerMax, Mathf.Ceil(size.x) + 1f);
        float innerHeight = body.GetPreferredValues(body.text, innerWidth, 0f).y;

        float width = innerWidth + padding.x * 2f;
        float height = Mathf.Ceil(innerHeight) + padding.y * 2f;

        if (bubbleLayout != null)
        {
            bubbleLayout.preferredWidth = width;
            bubbleLayout.preferredHeight = height;
        }

        // 부모 레이아웃 그룹이 없어도 크기가 맞도록 직접도 넣는다. 그룹이 있으면 같은 값으로 다시 덮는다
        bubble.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        bubble.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
    }

    private void FitBodyInsideBubble()
    {
        if (bodyFitted) return;
        bodyFitted = true;

        RectTransform bodyRect = body.rectTransform;
        if (bodyRect.parent != bubble || bubble.GetComponent<LayoutGroup>() != null) return;

        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.pivot = new Vector2(0.5f, 0.5f);
        bodyRect.offsetMin = new Vector2(padding.x, padding.y);
        bodyRect.offsetMax = new Vector2(-padding.x, -padding.y);
    }
}
