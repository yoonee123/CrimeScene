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
/// GameFlowManager 가 있으면 구역 전환 때 열린 수첩을 닫고, 허용 구역에서만 토글 키로 연다. 관리자가 없는 씬은 어디서나 연다.
/// 명세: Docs/Specs/Round6a_NotebookToggle.md (2026-09-14 확정), Docs/Specs/Notebook_Zone_Guard.md (2026-10-13 확정)
/// </summary>
public class NotebookToggle : MonoBehaviour
{
    [Header("참조")]
    [Tooltip("비어 있으면 Start 에서 FindObjectOfType 로 보완한다")]
    [SerializeField] private NotebookManager notebookManager;

    [Tooltip("방별 인벤토리. 현장 방 안에서 열면 그 방 탭을 고른다. 비어 있으면 Start 에서 FindObjectOfType 로 보완한다")]
    [SerializeField] private RoomInventoryManager roomInventoryManager;

    [Header("동작")]
    [Tooltip("수첩을 열고 닫는 키")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Tab;

    [Tooltip("씬 시작 시 수첩 패널을 닫는다")]
    [SerializeField] private bool closeOnStart = true;

    [Tooltip("NotebookManager 의 ESC OnGUI 토글을 막는다 (컴포넌트를 한 프레임 뒤 비활성화)")]
    [SerializeField] private bool disableEscToggle = true;

    [Tooltip("토글 키로 수첩을 열 수 있는 구역. GameFlowManager 가 없는 씬에서는 보지 않는다. 열린 수첩을 닫는 키는 구역과 상관없이 받는다")]
    [SerializeField] private GameZone[] allowedZones = { GameZone.Field, GameZone.Interrogation };

    // ESC 차단 코루틴 핸들 (OnDisable 에서 정지)
    private Coroutine disableEscRoutine;

    // OnZoneChanged 를 구독한 관리자. 관리자가 늦게 깨어나면 Update 에서 다시 시도한다
    private GameFlowManager subscribedFlow;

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

        if (roomInventoryManager == null)
        {
            roomInventoryManager = FindObjectOfType<RoomInventoryManager>();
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

    private void OnEnable()
    {
        SubscribeFlow();
    }

    private void Update()
    {
        SubscribeFlow(); // GameFlowManager 가 늦게 깨어난 경우

        if (!HasValidReference())
        {
            WarnMissingReferenceOnce();
            return;
        }

        // 열린 수첩을 닫는 키는 언제나 받는다 (허용 구역 밖에서 갇히지 않게)
        if (Input.GetKeyDown(toggleKey) && !IsTypingInInputField() && (IsOpen || IsZoneAllowed()))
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

        UnsubscribeFlow();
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
        SelectCurrentRoomTab();
        UIFocus.Acquire(this);
    }

    // 현장 방 안이면 그 방 탭을 연다 (QA_Fix_Field_Notebook_Report.md 3장). 탭 버튼을 누른 것과 같은 두 경로: SwitchTab + OnClickTab.
    // 복도·심문실·현장 밖이거나 그 방 페이지를 못 찾으면 아무것도 하지 않는다
    private void SelectCurrentRoomTab()
    {
        FieldRoomTimer timer = FieldRoomTimer.Instance;
        string roomId = timer != null ? timer.CurrentRoomId : null;
        if (string.IsNullOrEmpty(roomId) || roomInventoryManager == null || roomInventoryManager.roomContentMappings == null) return;

        GameObject[] tabPages = notebookManager.tabPages;
        if (tabPages == null) return;

        foreach (RoomInventoryManager.RoomContentMapping mapping in roomInventoryManager.roomContentMappings)
        {
            if (mapping.roomPageObject == null || !IsSameRoom(mapping.roomId, roomId)) continue;

            // 방 페이지가 탭 페이지 자체이거나 그 안에 있다
            int index = System.Array.FindIndex(tabPages, page => page != null && mapping.roomPageObject.transform.IsChildOf(page.transform));
            if (index < 0) return;

            notebookManager.SwitchTab(index);
            roomInventoryManager.OnClickTab(mapping.roomId);
            return;
        }
    }

    // RoomInventoryManager 의 방 id 비교와 같은 규칙 ("keep" 과 "room_keep" 을 같게 본다)
    private static bool IsSameRoom(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;

        string m = a.Trim().ToLower();
        string t = b.Trim().ToLower();
        return m == t || m == "room_" + t || t == "room_" + m;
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
    /// GameFlowManager 가 있으면 OnZoneChanged 를 구독한다. 이미 같은 관리자를 구독 중이면 아무것도 하지 않는다.
    /// </summary>
    private void SubscribeFlow()
    {
        GameFlowManager flow = GameFlowManager.Instance;
        if (flow == null || flow == subscribedFlow) return;
        if (subscribedFlow != null) subscribedFlow.OnZoneChanged -= HandleZoneChanged;
        flow.OnZoneChanged += HandleZoneChanged;
        subscribedFlow = flow;
    }

    private void UnsubscribeFlow()
    {
        if (subscribedFlow != null) subscribedFlow.OnZoneChanged -= HandleZoneChanged;
        subscribedFlow = null;
    }

    /// <summary>
    /// 구역이 바뀌면 열린 수첩을 소리 없이 닫고 자기 차단을 푼다.
    /// RequestZone 의 UIFocus.ReleaseAll 뒤에 패널이 열린 채로 남으면 다음 프레임 SyncFocus 가 차단을 다시 잡아 새 플레이어가 막힌다.
    /// </summary>
    private void HandleZoneChanged(GameZone previous, GameZone next)
    {
        // 관리자의 첫 구역 켜기(None → 시작 구역)는 전환이 아니다. 시작 상태는 closeOnStart 가 정한다
        if (previous == GameZone.None) return;
        if (!HasValidReference()) return;

        // CloseNotebook 을 쓰지 않는 이유는 Start 와 같다 (닫힘 효과음). 메모는 입력마다 NotebookManager 가 저장한다
        if (notebookManager.notebookPanel.activeSelf)
        {
            notebookManager.notebookPanel.SetActive(false);
        }

        ReleaseFocusIfHeld();
    }

    /// <summary>
    /// 지금 구역에서 토글 키로 수첩을 열 수 있는지.
    /// 관리자가 없거나 아직 구역을 켜지 않았으면(None) 어디서나 허용한다 (관리자 없는 씬은 기존 동작 그대로)
    /// </summary>
    private bool IsZoneAllowed()
    {
        GameFlowManager flow = GameFlowManager.Instance;
        if (flow == null || flow.Current == GameZone.None) return true;
        return allowedZones != null && System.Array.IndexOf(allowedZones, flow.Current) >= 0;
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
