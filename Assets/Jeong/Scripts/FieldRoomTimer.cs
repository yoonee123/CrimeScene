using TMPro;
using UnityEngine;

/// <summary>
/// 현장 방별 제한 시간 (Docs/Specs/Field_Flow_Timer.md 5장). 현장에 하나 (Field/FieldUI).
/// 방에 들어가 있는 동안만 그 방 시간이 줄고, 복도에서는 줄지 않는다. 0 이 되면 복도로 내보내고 그 방 문을 막는다.
/// 다섯 방을 다 쓰면 심문실로 간다. 현장을 떠나는 길(시간 소진·현장 출구·녹화 도구)이 무엇이든 처리는 같다.
/// GameFlowManager 가 없는 씬(팀원 연습 씬)에서는 아무것도 하지 않는다 — 거기서 2분 뒤 쫓겨나면 안 된다.
/// 지금 방은 트리거 이벤트가 아니라 매 프레임 area.bounds 로 판정한다 (재진입 때 이벤트가 오지 않는 문제를 피한다).
/// 시간은 Time.deltaTime 으로 줄인다 — 조력자 대사가 timeScale 을 0 으로 만든 동안에는 줄지 않는다.
/// 문(RoomDoor)이 연결된 방 (Docs/Specs/Field_Room_Door.md 4장): 들어서면 문이 닫힌다. 시간이 끝나면 문이 없는 방과 같이
/// 페이드의 검은 순간에 문 앞 복도(exitPoint)로 옮기고 문을 닫아 둔다(닫힘, 2026-10-20 QA_Fix_Field_Notebook_Report.md 1장).
/// 일찍 나가기(문 앞 E 두 번)는 순간이동 없이 문이 열린다(끝남). 끝난 방 안에서는 증거·가구를 만지지 못하고,
/// 걸어 나가면 문이 닫혀 다시 못 들어간다(닫힘). 페이드 중(시간 끝 ~ 검은 순간)에도 증거·가구를 만지지 못한다.
/// </summary>
public class FieldRoomTimer : MonoBehaviour
{
    [System.Serializable]
    public class RoomEntry
    {
        [Tooltip("방 id. 예: room_keep")]
        public string roomId;

        [Tooltip("화면에 보일 방 이름. 예: 짐 보관소")]
        public string displayName;

        [Tooltip("방 안쪽을 덮는 트리거 상자. 경계(bounds)만 쓴다 — 벽·문틀 안쪽으로, 복도에 삐져나오지 않게. 문이 있는 방은 문 바로 안쪽까지 덮어야 한다(빈틈에 서면 방 밖으로 보고 문을 연다)")]
        public Collider area;

        [Tooltip("시간이 끝나면 페이드의 검은 순간에 플레이어를 옮길 자리 (그 방 문 앞 복도, 복도 쪽을 봄). 문이 있는 방도 쓴다")]
        public Transform exitPoint;

        [Tooltip("문 통로를 막는 솔리드 상자. 처음엔 꺼 두고, 시간이 끝나면 켠다. 문(door)이 없는 방만 쓴다 — 문이 있는 방은 닫힌 문이 막는다")]
        public GameObject doorBlocker;

        [Tooltip("방 문 (Field_Room_Door.md). 시간 끝에 exitPoint 로 옮긴 뒤 닫는다. 비면 doorBlocker 를 켠다")]
        public RoomDoor door;
    }

    // 방 상태 (Field_Room_Door.md 4-2). 문이 없는 방은 진행 중 → 닫힘으로 바로 간다 (지금의 소진)
    private enum RoomState
    {
        Active,  // 진행 중 (처음 포함)
        Ended,   // 끝남 — 문이 열려 있고, 플레이어가 아직 방 안에 있다
        Spent    // 닫힘(다 씀) — 다시 못 들어간다
    }

    /// <summary>씬에 하나. 없으면 null</summary>
    public static FieldRoomTimer Instance { get; private set; }

    [Header("방")]
    [Tooltip("방 다섯 개")]
    [SerializeField] private RoomEntry[] rooms;

    [Tooltip("방마다 시간(초). 사용자 확정 120")]
    [SerializeField] private float roomSeconds = 120f;

    [Tooltip("이하이면 숫자가 빨갛게 깜빡인다(초). ⚠ 확인 필요 — 제안값 30")]
    [SerializeField] private float warnSeconds = 30f;

    [Tooltip("깜빡임 주기(초). ⚠ 확인 필요 — 제안값 0.5")]
    [SerializeField] private float blinkPeriod = 0.5f;

    [Header("타이머 UI (화면 위 가운데)")]
    [SerializeField] private GameObject timerRoot;

    [Tooltip("남은 시간 mm:ss (크게)")]
    [SerializeField] private TMP_Text timeLabel;

    [Tooltip("지금 방 이름")]
    [SerializeField] private TMP_Text roomLabel;

    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color warnColor = Color.red;

    [Header("알림 (선택)")]
    [Tooltip("\"짐 보관소 조사 시간이 끝났습니다\" 같은 알림. 비면 로그만 남긴다")]
    [SerializeField] private TMP_Text noticeLabel;

    [Tooltip("알림이 떠 있는 시간(초). ⚠ 확인 필요 — 제안값 2.5")]
    [SerializeField] private float noticeSeconds = 2.5f;

    [Tooltip("방 시간이 끝났을 때 알림. {0} 자리에 방 이름. ⚠ 확인 필요 — 제안 문구")]
    [SerializeField] private string roomEndedFormat = "{0} 조사 시간이 끝났습니다";

    [Tooltip("모든 방 시간이 끝났을 때 알림. ⚠ 확인 필요 — 제안 문구")]
    [SerializeField] private string allEndedText = "모든 방 조사를 마쳤습니다";

    [Tooltip("쓰지 않음(2026-10-20) — 시간 끝은 문이 있는 방도 roomEndedFormat 을 쓴다. 예전: 문이 있는 방의 시간이 끝났을 때 알림 (문이 열린다)")]
    [SerializeField] private string roomEndedDoorFormat = "{0} 조사 시간이 끝났습니다 — 문으로 나가세요";

    [Tooltip("문 앞에서 E 를 두 번 눌러 일찍 나갈 때 알림. {0} 자리에 방 이름. ⚠ 확인 필요 — 제안 문구")]
    [SerializeField] private string roomLeftFormat = "{0} 조사를 마쳤습니다 — 문으로 나가세요";

    [Header("플레이어")]
    [Tooltip("비면 Player 태그로 찾는다 (켜진 것)")]
    [SerializeField] private Transform player;

    [Tooltip("현장에 들어올 때 플레이어를 놓을 자리·방향. 비면 옮기지 않는다")]
    [SerializeField] private Transform playerSpawn;

    [Tooltip("켜면 수첩 등 UI 가 열려 조작이 막힌 동안 시간이 멈춘다. ⚠ 확인 필요 — 기본은 멈추지 않음")]
    [SerializeField] private bool pauseWhileBlocked = false;

    [Header("진입 안내 (선택)")]
    [Tooltip("현장 진입 안내 (Field/FieldEntryGuide). 현장에 들어서는 순간부터 조작을 막고, 페이드가 끝나면 바로 띄운다. 비면 지금처럼 트리거 상자에 닿을 때 뜬다")]
    [SerializeField] private HelperDialogueTrigger entryGuide;

    /// <summary>지금 들어가 있는 방의 id. 복도(또는 현장 밖)면 null</summary>
    public string CurrentRoomId => IsValidIndex(currentIndex) ? rooms[currentIndex].roomId : null;

    /// <summary>지금 방의 남은 시간(초). 복도(또는 현장 밖)면 0</summary>
    public float RemainingInCurrentRoom => IsValidIndex(currentIndex) && remaining != null ? Mathf.Max(0f, remaining[currentIndex]) : 0f;

    /// <summary>
    /// 현장이고 방 시간 끝 페이드가 검은 순간을 기다리는 중이거나, 플레이어가 끝남 상태인 방 안에 있다.
    /// FieldAim 이 이것을 보고 점을 숨겨 증거·가구가 E 를 받지 않게 한다
    /// </summary>
    public bool InteractionLocked => inField && (endingIndex >= 0 || (IsValidIndex(currentIndex) && states[currentIndex] == RoomState.Ended));

    // 방마다 남은 시간·상태 (rooms 와 같은 순서). 현장에 들어올 때 새로 만든다. 끝남 이상이 지금의 소진이다
    private float[] remaining;
    private RoomState[] states;

    // 방 문의 일찍 나가기 구독 (rooms 와 같은 순서). 켜질 때 걸고 꺼질 때 푼다
    private RoomDoor[] subscribedDoors;
    private System.Action[] exitHandlers;

    private GameFlowManager subscribedManager;
    private bool inField;
    private int currentIndex = -1;

    // 시간이 0 이 돼 페이드의 검은 순간을 기다리는 방. 없으면 -1
    private int endingIndex = -1;
    private bool endingFadeStarted;

    // 현장에 들어오고 나갈 때마다 바뀐다. 늦게 도착한 페이드 콜백이 지난 방문을 건드리지 않게 한다
    private int visit;

    // 현장에 들어와 진입 안내를 띄우려고 페이드가 끝나기를 기다리는 중 (그동안 UIFocus 로 조작을 막는다)
    private bool entryGuidePending;

    private float noticeUntil = -1f;
    private Transform cachedPlayer;
    private PlayerController playerController;

    /// <summary>
    /// 도메인 리로드를 끈 상태(Enter Play Mode Options)에서도 정적 참조를 매 실행마다 초기화한다
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        // 씬·프리팹에 켜진 채 저장돼 있어도 숨긴 채 시작한다 (현장일 때만 보인다)
        SetTimerVisible(false);
        HideNotice();

        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"[FieldRoomTimer] 이미 '{Instance.name}' 에 방 타이머가 있어 '{name}' 의 컴포넌트를 비활성화합니다.");
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnEnable()
    {
        SubscribeDoors();
        TrySubscribe();
    }

    private void OnDisable()
    {
        // 구역 전환으로 Field 가 꺼지면 OnZoneChanged 보다 먼저 꺼지므로 여기서도 떠남을 처리한다
        LeaveField();
        Unsubscribe();
        UnsubscribeDoors();
    }

    private void Update()
    {
        // 관리자가 늦게 깨어난 경우를 위한 지연 구독. 끝내 없으면(연습 씬) 아무것도 하지 않는다
        if (subscribedManager == null) TrySubscribe();

        UpdateNotice();

        if (!inField) return;

        // 진입 안내: 페이드가 다 밝아지면 띄우고 조작 차단을 넘긴다 (안내가 스스로 시간·플레이어를 멈춘다)
        if (entryGuidePending && !IsFaderBusy()) ShowEntryGuide();

        // 0 이 된 방은 페이드의 검은 순간까지 00:00 을 보인 채 기다린다
        if (endingIndex >= 0)
        {
            // 페이드를 걸었는데 검은 순간이 오지 않은 채 끝났으면(페이드가 도중에 꺼진 경우) 다시 건다
            if (endingFadeStarted && !IsFaderBusy()) endingFadeStarted = false;
            if (!endingFadeStarted) TryStartRoomEnd();
            ShowRoom(endingIndex);
            return;
        }

        currentIndex = FindCurrentRoom();
        UpdateDoors();

        if (currentIndex < 0)
        {
            // 복도: 숨기고 시간은 그대로
            SetTimerVisible(false);
            return;
        }

        // 끝난 방(문이 있는 방만) 안: 00:00 을 보인 채 기다린다. 걸어 나가면 UpdateDoors 가 닫는다
        if (states[currentIndex] == RoomState.Ended)
        {
            ShowRoom(currentIndex);
            return;
        }

        if (!(pauseWhileBlocked && IsPlayerBlocked()))
        {
            remaining[currentIndex] -= Time.deltaTime;
        }

        if (remaining[currentIndex] <= 0f)
        {
            remaining[currentIndex] = 0f;
            EndRoom(currentIndex, false);
        }

        ShowRoom(currentIndex);
    }

    // ---------------------------------------------------------------
    // 구역 연동
    // ---------------------------------------------------------------

    private void TrySubscribe()
    {
        if (subscribedManager != null) return;

        GameFlowManager manager = GameFlowManager.Instance;
        if (manager == null) return;

        manager.OnZoneChanged += HandleZoneChanged;
        subscribedManager = manager;

        // 켜질 때 이미 현장이면 바로 시작한다 (보통은 켜진 직후 OnZoneChanged 가 온다)
        if (manager.Current == GameZone.Field && !inField) EnterField();
    }

    private void Unsubscribe()
    {
        if (subscribedManager == null) return;
        subscribedManager.OnZoneChanged -= HandleZoneChanged;
        subscribedManager = null;
    }

    private void HandleZoneChanged(GameZone previous, GameZone next)
    {
        if (previous == GameZone.Field) LeaveField();
        if (next == GameZone.Field) EnterField();
    }

    // 현장에 들어올 때: 모든 방 초기화, 플레이어를 시작 자리로
    private void EnterField()
    {
        visit++;
        inField = true;
        currentIndex = -1;
        endingIndex = -1;
        endingFadeStarted = false;
        cachedPlayer = null;
        playerController = null;

        ResetRooms();
        SetTimerVisible(false);
        HideNotice();

        if (playerSpawn != null) MovePlayer(playerSpawn);

        // 구역 전환의 검은 순간이다. 페이드가 끝날 때까지 조작을 막고 Update 에서 진입 안내를 띄운다
        if (entryGuide != null)
        {
            entryGuidePending = true;
            UIFocus.Acquire(this);
        }
    }

    // 진입 안내를 띄운다. 이미 뜬 안내면 HelperDialogueTrigger 가 아무것도 하지 않는다 (같은 판에 두 번 뜨지 않는다)
    private void ShowEntryGuide()
    {
        entryGuidePending = false;

        if (entryGuide != null)
        {
            Transform target = ResolvePlayer();
            if (entryGuide.playerObject == null && target != null) entryGuide.playerObject = target.root.gameObject;
            entryGuide.TriggerNow();
        }

        UIFocus.Release(this);
    }

    private void CancelEntryGuide()
    {
        if (!entryGuidePending) return;
        entryGuidePending = false;
        UIFocus.Release(this);
    }

    // 현장을 떠날 때: 멈추고 UI·알림을 숨긴다. 초기화는 다음에 들어올 때 한다
    private void LeaveField()
    {
        if (!inField) return;

        visit++;
        inField = false;
        currentIndex = -1;
        endingIndex = -1;
        endingFadeStarted = false;
        CancelEntryGuide();

        SetTimerVisible(false);
        HideNotice();

        // 문 여닫힘은 다음에 들어올 때 다시 맞춘다. 일찍 나가기만 꺼 둔다
        if (rooms != null)
        {
            foreach (RoomEntry room in rooms)
            {
                if (room != null && room.door != null) room.door.SetEarlyExitAllowed(false);
            }
        }
    }

    private void ResetRooms()
    {
        int count = rooms != null ? rooms.Length : 0;
        remaining = new float[count];
        states = new RoomState[count];

        if (count == 0)
        {
            Debug.LogWarning($"[FieldRoomTimer] {name}: rooms 가 비어 있어 방 시간이 돌지 않습니다.");
            return;
        }

        for (int i = 0; i < count; i++)
        {
            remaining[i] = roomSeconds;
            states[i] = RoomState.Active;

            RoomEntry room = rooms[i];
            if (room == null) continue;

            if (room.doorBlocker != null) room.doorBlocker.SetActive(false);
            if (room.area == null) Debug.LogWarning($"[FieldRoomTimer] {name}: rooms[{i}] '{room.roomId}' 의 area 가 비어 있어 이 방은 시간이 돌지 않습니다.");

            // 문은 모두 열린 채로 시작한다. 일찍 나가기는 들어서면 켠다
            if (room.door != null)
            {
                room.door.Open(true);
                room.door.SetEarlyExitAllowed(false);
            }
        }
    }

    // ---------------------------------------------------------------
    // 방 문 (Field_Room_Door.md 4장)
    // ---------------------------------------------------------------

    // 방 상태와 플레이어 위치에 맞춰 문을 여닫는다. Open·Close·SetEarlyExitAllowed 는 같은 값이면 아무것도 하지 않는다
    private void UpdateDoors()
    {
        if (rooms == null || states == null || states.Length != rooms.Length) return;

        for (int i = 0; i < rooms.Length; i++)
        {
            RoomEntry room = rooms[i];
            if (room == null || room.door == null) continue;

            RoomDoor door = room.door;
            bool inside = i == currentIndex;

            switch (states[i])
            {
                case RoomState.Active:
                    // 들어서면 닫고(문간에 걸쳐 있으면 RoomDoor 가 미룬다), 밖이면 연다 — 들어오기 전이거나, 닫히기 전에 도로 나간 경우
                    if (inside) door.Close();
                    else door.Open();
                    door.SetEarlyExitAllowed(inside);
                    break;

                case RoomState.Ended:
                    door.SetEarlyExitAllowed(false);
                    if (inside)
                    {
                        door.Open();
                    }
                    else
                    {
                        // 걸어 나갔다. 닫기가 시작되면(문간을 벗어나면) 닫힘. 그 전에 도로 들어오면 위에서 다시 연다
                        door.Close();
                        if (!door.IsOpen)
                        {
                            states[i] = RoomState.Spent;
                            Debug.Log($"[FieldRoomTimer] '{room.roomId}' 문을 닫았습니다. 이 방은 다시 들어갈 수 없습니다.");
                        }
                    }
                    break;
            }
        }
    }

    // 시간이 0 이 됐거나 일찍 나가기를 했다. 시간 끝·문이 없는 방·마지막 남은 방이면 페이드로, 일찍 나가기는 문을 열고 끝남으로
    private void EndRoom(int index, bool early)
    {
        RoomEntry room = rooms[index];
        RoomDoor door = room != null ? room.door : null;
        if (door != null) door.SetEarlyExitAllowed(false);

        if (!early || door == null || IsLastRoom(index))
        {
            BeginRoomEnd(index);
            return;
        }

        states[index] = RoomState.Ended;
        remaining[index] = 0f;
        door.Open();

        string message = FormatRoomText(roomLeftFormat, index);
        Debug.Log($"[FieldRoomTimer] {message} ({room.roomId})");
        ShowNotice(message);
    }

    // 방 문의 E 두 번. 그 방이 진행 중이고 플레이어가 그 방 안일 때만 받는다 (문은 그때만 일찍 나가기가 켜져 있다)
    private void HandleExitRequested(int index)
    {
        if (!inField || endingIndex >= 0 || !IsValidIndex(index)) return;
        if (states[index] != RoomState.Active || index != currentIndex) return;

        Debug.Log($"[FieldRoomTimer] '{rooms[index].roomId}' 일찍 나가기 (남은 {remaining[index]:0.0}초).");
        remaining[index] = 0f;
        EndRoom(index, true);
    }

    private void SubscribeDoors()
    {
        UnsubscribeDoors();

        int count = rooms != null ? rooms.Length : 0;
        subscribedDoors = new RoomDoor[count];
        exitHandlers = new System.Action[count];

        for (int i = 0; i < count; i++)
        {
            RoomDoor door = rooms[i] != null ? rooms[i].door : null;
            if (door == null) continue;

            int index = i;
            System.Action handler = () => HandleExitRequested(index);
            door.ExitRequested += handler;
            subscribedDoors[i] = door;
            exitHandlers[i] = handler;
        }
    }

    private void UnsubscribeDoors()
    {
        if (subscribedDoors == null) return;

        for (int i = 0; i < subscribedDoors.Length; i++)
        {
            // 파괴된 문이어도 C# 이벤트는 풀 수 있다
            if (!ReferenceEquals(subscribedDoors[i], null) && exitHandlers[i] != null) subscribedDoors[i].ExitRequested -= exitHandlers[i];
        }

        subscribedDoors = null;
        exitHandlers = null;
    }

    // ---------------------------------------------------------------
    // 방 판정·시간 소진
    // ---------------------------------------------------------------

    // 플레이어가 area.bounds 안에 있는, 닫히지 않은(진행 중·끝남) 방. 없으면 -1 (복도).
    // 끝난 방도 넣는다 — 끝난 방 안에 서 있는 동안을 알아야 문을 열어 두고 줍기를 막는다 (문이 없는 방은 끝남을 거치지 않는다)
    private int FindCurrentRoom()
    {
        if (rooms == null || remaining == null || remaining.Length != rooms.Length) return -1;

        Transform target = ResolvePlayer();
        if (target == null) return -1;

        Vector3 position = target.position;
        for (int i = 0; i < rooms.Length; i++)
        {
            RoomEntry room = rooms[i];
            if (room == null || room.area == null || states[i] == RoomState.Spent) continue;
            if (room.area.bounds.Contains(position)) return i;
        }

        return -1;
    }

    // 방 시간이 0 이 됐다(또는 마지막 남은 방을 일찍 나갔다). 알림을 띄우고 페이드를 건다 (실제 처리는 검은 순간에)
    private void BeginRoomEnd(int index)
    {
        endingIndex = index;
        endingFadeStarted = false;
        ShowNotice(IsLastRoom(index) ? allEndedText : FormatRoomEnded(index));
        TryStartRoomEnd();
    }

    // 다른 페이드가 진행 중이면 false 가 오므로 다음 프레임에 다시 건다 (같은 처리를 두 번 하지 않는다)
    private void TryStartRoomEnd()
    {
        int index = endingIndex;
        int startedVisit = visit;
        System.Action atBlack = () => ApplyRoomEnd(index, startedVisit);

        // 페이드가 없거나 바로 처리되면 콜백이 이 안에서 불려 endingFadeStarted 를 다시 내린다
        endingFadeStarted = true;

        ScreenFader fader = ScreenFader.Instance;
        if (fader == null)
        {
            atBlack();
            return;
        }

        if (!fader.FadeOutIn(atBlack)) endingFadeStarted = false;
    }

    // 검은 순간: 소진 표시 후, 마지막 방이면 심문실로, 아니면 문 앞 복도로 옮기고 문을 닫는다(문이 없으면 doorBlocker 로 막는다)
    private void ApplyRoomEnd(int index, int startedVisit)
    {
        // 그 사이 현장을 떠났거나(녹화 도구 F9 등) 다시 들어왔으면 지난 방문의 처리이므로 버린다
        if (this == null || startedVisit != visit || !inField || !IsValidIndex(index)) return;

        bool last = IsLastRoom(index);
        states[index] = RoomState.Spent;
        endingIndex = -1;
        endingFadeStarted = false;
        currentIndex = -1;
        SetTimerVisible(false);

        RoomEntry room = rooms[index];

        if (last)
        {
            Debug.Log($"[FieldRoomTimer] {allEndedText} — 심문실로 갑니다.");
            GameFlowManager manager = GameFlowManager.Instance;
            if (manager != null) manager.RequestZone(GameZone.Interrogation);
            else Debug.LogWarning("[FieldRoomTimer] GameFlowManager 가 없어 심문실로 가지 못했습니다.");
            return;
        }

        string message = FormatRoomEnded(index);
        Debug.Log($"[FieldRoomTimer] {message} ({room.roomId})");

        if (room.exitPoint == null)
        {
            // 옮길 자리가 없는데 문을 막으면 방 안에 갇힌다. 문은 열어 두고 시간만 끝낸다
            Debug.LogWarning($"[FieldRoomTimer] {name}: '{room.roomId}' 의 exitPoint 가 비어 있어 플레이어를 옮기지 않고 문도 막지 않습니다.");
        }
        else
        {
            MovePlayer(room.exitPoint);
            if (room.door != null)
            {
                room.door.Close(true);
                room.door.SetEarlyExitAllowed(false);
            }
            else if (room.doorBlocker != null)
            {
                room.doorBlocker.SetActive(true);
            }
        }

        // 밝아진 뒤에도 읽을 수 있게 알림 시간을 검은 순간부터 다시 잰다
        ShowNotice(message);
    }

    // 이 방을 빼면 들어갈 수 있는 방(area 가 있고 진행 중인 방)이 남지 않는가. 끝남 이상을 소진으로 센다
    private bool IsLastRoom(int index)
    {
        if (rooms == null || states == null) return true;

        for (int i = 0; i < rooms.Length; i++)
        {
            if (i == index || states[i] != RoomState.Active) continue;
            if (rooms[i] != null && rooms[i].area != null) return false;
        }

        return true;
    }

    private static bool IsFaderBusy()
    {
        ScreenFader fader = ScreenFader.Instance;
        return fader != null && fader.IsFading;
    }

    private bool IsValidIndex(int index)
    {
        return index >= 0 && rooms != null && index < rooms.Length && states != null && index < states.Length;
    }

    // ---------------------------------------------------------------
    // UI
    // ---------------------------------------------------------------

    // 방의 남은 시간·이름을 보이고, warnSeconds 이하이면 깜빡인다. 끝난 방은 00:00 을 경고 색으로 고정한다
    private void ShowRoom(int index)
    {
        if (!IsValidIndex(index)) return;

        float seconds = Mathf.Max(0f, remaining[index]);

        if (timeLabel != null)
        {
            // 초는 올림: 시작이 02:00, 다음이 01:59
            int total = Mathf.CeilToInt(seconds);
            timeLabel.text = $"{total / 60:00}:{total % 60:00}";
            if (states[index] == RoomState.Ended) timeLabel.color = warnColor;
            else timeLabel.color = seconds <= warnSeconds && IsBlinkOn() ? warnColor : normalColor;
        }

        if (roomLabel != null) roomLabel.text = rooms[index].displayName;

        SetTimerVisible(true);
    }

    // 깜빡임의 빨강 차례인가. 주기가 0 이하이면 계속 빨강
    private bool IsBlinkOn()
    {
        if (blinkPeriod <= 0f) return true;
        return Mathf.FloorToInt(Time.unscaledTime / blinkPeriod) % 2 == 0;
    }

    private void SetTimerVisible(bool visible)
    {
        if (timerRoot != null && timerRoot.activeSelf != visible) timerRoot.SetActive(visible);
    }

    private string FormatRoomEnded(int index)
    {
        return FormatRoomText(roomEndedFormat, index);
    }

    // {0} 자리에 방 이름. 서식이 비면 방 이름만, 잘못됐으면 서식 그대로
    private string FormatRoomText(string format, int index)
    {
        string roomName = IsValidIndex(index) ? rooms[index].displayName : "";
        if (string.IsNullOrEmpty(format)) return roomName;

        try
        {
            return string.Format(format, roomName);
        }
        catch (System.FormatException)
        {
            return format;
        }
    }

    private void ShowNotice(string message)
    {
        if (noticeLabel == null)
        {
            Debug.Log($"[FieldRoomTimer] 알림: {message}");
            return;
        }

        noticeLabel.text = message;
        if (!noticeLabel.gameObject.activeSelf) noticeLabel.gameObject.SetActive(true);
        noticeUntil = Time.unscaledTime + noticeSeconds;
    }

    private void UpdateNotice()
    {
        if (noticeUntil >= 0f && Time.unscaledTime >= noticeUntil) HideNotice();
    }

    private void HideNotice()
    {
        noticeUntil = -1f;
        if (noticeLabel != null && noticeLabel.gameObject.activeSelf) noticeLabel.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------
    // 플레이어
    // ---------------------------------------------------------------

    // 옮기고 판정할 플레이어. CharacterController 가 붙은 오브젝트(이동의 주인)를 고른다
    private Transform ResolvePlayer()
    {
        if (cachedPlayer != null && cachedPlayer.gameObject.activeInHierarchy) return cachedPlayer;

        Transform found = player != null && player.gameObject.activeInHierarchy ? player : null;
        if (found == null)
        {
            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null) found = tagged.transform;
        }

        if (found == null) return null;

        CharacterController controller = found.GetComponentInParent<CharacterController>();
        cachedPlayer = controller != null ? controller.transform : found;
        return cachedPlayer;
    }

    private bool IsPlayerBlocked()
    {
        if (playerController == null || !playerController.gameObject.activeInHierarchy)
        {
            Transform target = ResolvePlayer();
            playerController = target != null ? target.GetComponentInParent<PlayerController>() : null;
        }

        return playerController != null && playerController.IsBlocked;
    }

    // CharacterController 를 껐다 옮기고 원래대로 돌린다 (PlayerController 낙하 방어와 같은 방식). 방향은 수평만 따른다
    private void MovePlayer(Transform destination)
    {
        Transform target = ResolvePlayer();
        if (target == null)
        {
            Debug.LogWarning($"[FieldRoomTimer] {name}: 플레이어를 찾지 못해 '{destination.name}' 로 옮기지 못했습니다.");
            return;
        }

        Quaternion facing = Quaternion.Euler(0f, destination.eulerAngles.y, 0f);

        CharacterController controller = target.GetComponent<CharacterController>();
        bool wasEnabled = controller != null && controller.enabled;
        if (wasEnabled) controller.enabled = false;

        target.SetPositionAndRotation(destination.position, facing);

        if (wasEnabled) controller.enabled = true;
    }

    // ---------------------------------------------------------------
    // 검증 메뉴 (Play Mode 에서 컴포넌트 우클릭). 백그라운드 에디터에 키 입력을 넣을 수 없어 메서드 경로로 확인한다
    // ---------------------------------------------------------------

    [ContextMenu("검증: 지금 방 남은 시간 5초로")]
    private void DebugSetCurrentRoomFiveSeconds()
    {
        if (!IsPlayingForDebug()) return;

        if (!inField || !IsValidIndex(currentIndex) || remaining == null)
        {
            Debug.Log("[FieldRoomTimer] 지금 들어가 있는 방이 없어 바꾸지 않았습니다 (복도이거나 현장 밖).");
            return;
        }

        if (states[currentIndex] != RoomState.Active)
        {
            Debug.Log($"[FieldRoomTimer] '{rooms[currentIndex].roomId}' 는 이미 끝난 방이라 바꾸지 않았습니다.");
            return;
        }

        remaining[currentIndex] = 5f;
        Debug.Log($"[FieldRoomTimer] '{rooms[currentIndex].roomId}' 남은 시간을 5초로 바꿨습니다.");
    }

    [ContextMenu("검증: 지금 방 일찍 나가기")]
    private void DebugEarlyExitCurrentRoom()
    {
        if (!IsPlayingForDebug()) return;

        if (!inField || !IsValidIndex(currentIndex))
        {
            Debug.Log("[FieldRoomTimer] 지금 들어가 있는 방이 없어 일찍 나가지 않았습니다 (복도이거나 현장 밖).");
            return;
        }

        RoomEntry room = rooms[currentIndex];
        if (room.door == null)
        {
            Debug.Log($"[FieldRoomTimer] '{room.roomId}' 는 문이 없는 방이라 일찍 나가기가 없습니다.");
            return;
        }

        if (states[currentIndex] != RoomState.Active)
        {
            Debug.Log($"[FieldRoomTimer] '{room.roomId}' 는 이미 끝난 방입니다.");
            return;
        }

        // 문 앞 E 두 번이 내는 ExitRequested 와 같은 처리로 간다
        HandleExitRequested(currentIndex);
    }

    [ContextMenu("검증: 방 상태 로그")]
    private void DebugLogRooms()
    {
        if (!IsPlayingForDebug()) return;

        int count = rooms != null ? rooms.Length : 0;
        string current = CurrentRoomId ?? "(복도)";
        string manager = GameFlowManager.Instance != null ? GameFlowManager.Instance.Current.ToString() : "(관리자 없음)";
        Debug.Log($"[FieldRoomTimer] 구역={manager}, inField={inField}, 지금 방={current}, 방 수={count}, 줍기 막힘={InteractionLocked}");

        for (int i = 0; i < count; i++)
        {
            RoomEntry room = rooms[i];
            string id = room != null ? room.roomId : "(비어 있음)";
            float left = remaining != null && i < remaining.Length ? remaining[i] : -1f;
            string state = states != null && i < states.Length ? StateLabel(states[i]) : "(현장 밖)";
            string door = room == null || room.door == null ? "없음" : (room.door.IsOpen ? "열림" : "닫힘") + (room.door.IsMoving ? "(움직이는 중)" : "");
            Debug.Log($"[FieldRoomTimer]   [{i}] {id}: 남은 {left:0.0}초, 상태={state}, 문={door}");
        }
    }

    private static string StateLabel(RoomState state)
    {
        switch (state)
        {
            case RoomState.Active: return "진행 중";
            case RoomState.Ended: return "끝남";
            default: return "닫힘";
        }
    }

    // 편집 모드에서 검증 메뉴를 눌러 씬 오브젝트의 상태가 저장되는 일을 막는다
    private bool IsPlayingForDebug()
    {
        if (Application.isPlaying) return true;

        Debug.LogWarning("[FieldRoomTimer] 검증 메뉴는 Play Mode 에서만 동작합니다.");
        return false;
    }
}
