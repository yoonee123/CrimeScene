using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 수첩 UI 를 단축키(기본 Tab)로 열고 닫는다.
/// 슬립연의 NotebookManager 공개 API(OpenNotebook / CloseNotebook / notebookPanel)만 호출하고,
/// 플레이어 조작 차단은 UIFocus.Acquire / Release 로 처리한다.
/// 커서 잠금·표시는 PlayerController 가 IsBlocked 를 보고 처리하므로 여기서는 건드리지 않는다.
/// 명세: Docs/Specs/Round6a_NotebookToggle.md (2026-09-14 확정)
/// </summary>
public class NotebookToggle : MonoBehaviour
{
    [Header("참조")]
    [Tooltip("비어 있으면 Start 에서 FindObjectOfType 로 보완한다")]
    [SerializeField] private NotebookManager notebookManager;

    [Header("동작")]
    [Tooltip("수첩을 열고 닫는 키")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Tab;

    [Tooltip("씬 시작 시 수첩 패널을 닫는다")]
    [SerializeField] private bool closeOnStart = true;

    [Tooltip("NotebookManager 의 ESC OnGUI 토글을 막는다 (컴포넌트를 한 프레임 뒤 비활성화)")]
    [SerializeField] private bool disableEscToggle = true;

    // ESC 차단 코루틴 핸들 (OnDisable 에서 정지)
    private Coroutine disableEscRoutine;

    // 참조 누락 경고를 한 번만 내기 위한 플래그
    private bool warnedMissingReference;

    /// <summary>
    /// 수첩 패널이 현재 열려 있는지 (notebookPanel.activeSelf)
    /// </summary>
    public bool IsOpen
    {
        get
        {
            if (!HasValidReference())
            {
                return false;
            }

            return notebookManager.notebookPanel.activeSelf;
        }
    }

    private void Start()
    {
        // 1. 참조 보완 (프로젝트 관례: 인스펙터 연결이 비어 있으면 FindObjectOfType)
        if (notebookManager == null)
        {
            notebookManager = FindObjectOfType<NotebookManager>();
        }

        if (!HasValidReference())
        {
            WarnMissingReferenceOnce();
            return;
        }

        // 2. 시작 상태: 패널을 닫는다. CloseNotebook 을 쓰지 않는 이유는 닫힘 효과음을 내지 않기 위해서다.
        if (closeOnStart)
        {
            notebookManager.notebookPanel.SetActive(false);
        }

        // 3. ESC 전역 소비(NotebookManager.OnGUI) 차단. NotebookManager.Start 가 탭 버튼 리스너·메모 로드를
        //    끝낼 수 있도록 한 프레임 뒤에 컴포넌트를 끈다. 공개 메서드는 비활성 상태에서도 호출할 수 있다.
        if (disableEscToggle)
        {
            disableEscRoutine = StartCoroutine(DisableEscToggleRoutine());
        }
    }

    private void Update()
    {
        if (!HasValidReference())
        {
            WarnMissingReferenceOnce();
            return;
        }

        if (Input.GetKeyDown(toggleKey) && !IsTypingInInputField())
        {
            Toggle();
        }

        SyncFocus();
    }

    private void OnDisable()
    {
        if (disableEscRoutine != null)
        {
            StopCoroutine(disableEscRoutine);
            disableEscRoutine = null;
        }

        ReleaseFocusIfHeld();
    }

    private void OnDestroy()
    {
        ReleaseFocusIfHeld();
    }

    /// <summary>
    /// 수첩을 열고 조작 차단을 획득한다.
    /// </summary>
    public void Open()
    {
        if (!HasValidReference())
        {
            WarnMissingReferenceOnce();
            return;
        }

        notebookManager.OpenNotebook();
        UIFocus.Acquire(this);
    }

    /// <summary>
    /// 수첩을 닫고 조작 차단을 해제한다.
    /// </summary>
    public void Close()
    {
        if (!HasValidReference())
        {
            WarnMissingReferenceOnce();
            return;
        }

        notebookManager.CloseNotebook();
        UIFocus.Release(this);
    }

    /// <summary>
    /// 열려 있으면 닫고, 닫혀 있으면 연다.
    /// </summary>
    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>
    /// 한 프레임 대기 후 NotebookManager 컴포넌트를 비활성화해 OnGUI 의 ESC 처리를 멈춘다.
    /// 비활성화 시 NotebookManager.OnDisable 이 메모를 저장하는 것은 무해하다.
    /// </summary>
    private IEnumerator DisableEscToggleRoutine()
    {
        yield return null;

        if (notebookManager != null)
        {
            notebookManager.enabled = false;
        }

        disableEscRoutine = null;
    }

    /// <summary>
    /// 다른 경로(슬립연 UI 의 닫기 버튼 등)로 패널이 여닫혀도 UIFocus 상태가 어긋나지 않게 맞춘다.
    /// - 패널이 열려 있는데 이 컴포넌트가 쥐고 있지 않으면 Acquire
    /// - 패널이 닫혀 있는데 쥐고 있으면 Release
    /// </summary>
    private void SyncFocus()
    {
        bool open = notebookManager.notebookPanel.activeSelf;
        bool held = UIFocus.IsHeldBy(this);

        if (open && !held)
        {
            UIFocus.Acquire(this);
        }
        else if (!open && held)
        {
            UIFocus.Release(this);
        }
    }

    /// <summary>
    /// 현재 선택된 UI 오브젝트가 포커스된 입력창(TMP_InputField 또는 InputField)인지.
    /// 채팅 입력·메모 입력 중에 토글 키가 오작동하는 것을 막는다.
    /// </summary>
    private bool IsTypingInInputField()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            return false;
        }

        GameObject selected = eventSystem.currentSelectedGameObject;
        if (selected == null)
        {
            return false;
        }

        TMP_InputField tmpInput = selected.GetComponent<TMP_InputField>();
        if (tmpInput != null && tmpInput.isFocused)
        {
            return true;
        }

        InputField legacyInput = selected.GetComponent<InputField>();
        if (legacyInput != null && legacyInput.isFocused)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// notebookManager 와 notebookPanel 이 모두 연결되어 있는지
    /// </summary>
    private bool HasValidReference()
    {
        return notebookManager != null && notebookManager.notebookPanel != null;
    }

    /// <summary>
    /// 참조 누락 경고를 한 번만 낸다. 이후 Update 는 아무것도 하지 않는다.
    /// </summary>
    private void WarnMissingReferenceOnce()
    {
        if (warnedMissingReference)
        {
            return;
        }

        warnedMissingReference = true;
        Debug.LogWarning("[NotebookToggle] NotebookManager 또는 notebookPanel 이 연결되지 않아 수첩 토글을 비활성화합니다.", this);
    }

    /// <summary>
    /// 이 컴포넌트가 조작 차단을 쥐고 있으면 해제한다 (포커스 잔존 방지).
    /// </summary>
    private void ReleaseFocusIfHeld()
    {
        if (UIFocus.IsHeldBy(this))
        {
            UIFocus.Release(this);
        }
    }
}
