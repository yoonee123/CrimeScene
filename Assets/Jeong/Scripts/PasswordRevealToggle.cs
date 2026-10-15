using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 비밀번호 칸의 눈 아이콘 버튼. 누를 때마다 target 의 contentType 을 Password ↔ Standard 로 바꿔 비밀번호를 보였다 가린다.
/// 이 컴포넌트는 눈 아이콘 Button 과 같은 오브젝트에 붙인다 — 포인터 다운을 같은 오브젝트에서 받아야 포커스를 되돌릴 수 있다.
/// 포커스 유지: 버튼을 누르는 순간 EventSystem 이 입력칸의 선택을 풀어 버린다. 그래서 누르기 직전에 칸이 포커스였으면
/// 바꾼 뒤 칸을 다시 켜고 커서·선택 위치를 되돌린다 (다시 켤 때 전체 선택이 되지 않게 onFocusSelectAll 을 잠시 끈다).
/// 버튼 이벤트는 이 스크립트가 Awake 에서 붙인다 (인스펙터 OnClick 에 따로 넣지 않는다).
/// 명세: Docs/Specs/Login_Reference.md 4-2
/// </summary>
public class PasswordRevealToggle : MonoBehaviour, IPointerDownHandler
{
    [Header("참조")]
    [Tooltip("비밀번호 입력칸 (처음엔 Content Type = Password)")]
    [SerializeField] private TMP_InputField target;
    [Tooltip("눈 아이콘 버튼. 비우면 같은 오브젝트의 Button")]
    [SerializeField] private Button button;

    [Header("아이콘 (선택)")]
    [Tooltip("모양을 바꿀 Image. 비우거나 아래 그림이 없으면 아이콘은 그대로")]
    [SerializeField] private Image icon;
    [Tooltip("비밀번호가 보일 때의 그림")]
    [SerializeField] private Sprite shownSprite;
    [Tooltip("비밀번호가 가려졌을 때의 그림")]
    [SerializeField] private Sprite hiddenSprite;

    // 칸이 포커스였던 마지막 프레임과 그때의 선택 위치 (문자열 기준)
    private int lastFocusedFrame = -1;
    private int savedAnchor;
    private int savedFocus;

    // 이번 누름이 끝나면 칸의 포커스를 되돌릴지 (포인터 다운 때 정한다)
    private bool restoreFocus;
    private int restoreAnchor;
    private int restoreFocusPos;

    private Coroutine restoreRoutine;

    // 되돌리는 동안 잠시 끈 target.onFocusSelectAll 의 원래 값 (중간에 꺼져도 되돌리기 위해)
    private bool selectAllOverridden;
    private bool originalSelectAll;

    /// <summary>지금 비밀번호가 보이는지 (target 이 없으면 false)</summary>
    public bool IsRevealed => target != null && target.contentType != TMP_InputField.ContentType.Password;

    private void Awake()
    {
        if (button == null) button = GetComponent<Button>();

        if (target == null)
        {
            Debug.LogWarning("[PasswordRevealToggle] target 이 비어 있어 비밀번호를 보일 수 없습니다.", this);
        }

        if (button != null)
        {
            button.onClick.AddListener(Toggle);
        }
        else
        {
            Debug.LogWarning("[PasswordRevealToggle] button 이 비어 있고 같은 오브젝트에 Button 도 없어 눌러도 동작하지 않습니다.", this);
        }
    }

    private void OnEnable()
    {
        UpdateIcon();
    }

    private void OnDisable()
    {
        restoreFocus = false;
        if (restoreRoutine != null)
        {
            StopCoroutine(restoreRoutine);
            restoreRoutine = null;
        }
        RestoreSelectAll();
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(Toggle);
    }

    // 포커스였던 동안의 선택 위치를 프레임마다 적어 둔다 — 누르는 순간에는 이미 선택이 풀려 있다
    private void LateUpdate()
    {
        if (target == null || !target.isFocused) return;

        lastFocusedFrame = Time.frameCount;
        savedAnchor = target.selectionStringAnchorPosition;
        savedFocus = target.selectionStringFocusPosition;
    }

    // EventSystem 은 선택을 푼 뒤 포인터 다운을 보낸다. 직전 프레임까지 포커스였으면 이번 누름 뒤에 되돌린다
    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        restoreFocus = target != null && lastFocusedFrame >= Time.frameCount - 1;
        restoreAnchor = savedAnchor;
        restoreFocusPos = savedFocus;
    }

    /// <summary>비밀번호를 보이기 ↔ 가리기</summary>
    public void Toggle()
    {
        if (target == null) return;

        target.contentType = IsRevealed ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
        target.ForceLabelUpdate();
        UpdateIcon();

        if (restoreFocus && isActiveAndEnabled)
        {
            if (restoreRoutine != null) StopCoroutine(restoreRoutine);
            RestoreSelectAll();
            restoreRoutine = StartCoroutine(RestoreFocus(restoreAnchor, restoreFocusPos));
        }
        restoreFocus = false;
    }

    // 칸을 다시 켜고 (TMP 는 LateUpdate 에서 실제로 켠다) 다음 프레임에 선택 위치를 되돌린다
    private IEnumerator RestoreFocus(int anchor, int focus)
    {
        originalSelectAll = target.onFocusSelectAll;
        selectAllOverridden = true;
        target.onFocusSelectAll = false;
        target.ActivateInputField();

        yield return null;

        RestoreSelectAll();

        int length = target.text != null ? target.text.Length : 0;
        target.selectionStringAnchorPosition = Mathf.Clamp(anchor, 0, length);
        target.selectionStringFocusPosition = Mathf.Clamp(focus, 0, length);
        restoreRoutine = null;
    }

    private void RestoreSelectAll()
    {
        if (!selectAllOverridden) return;

        selectAllOverridden = false;
        if (target != null) target.onFocusSelectAll = originalSelectAll;
    }

    private void UpdateIcon()
    {
        if (icon == null) return;

        Sprite sprite = IsRevealed ? shownSprite : hiddenSprite;
        if (sprite != null) icon.sprite = sprite;
    }
}
