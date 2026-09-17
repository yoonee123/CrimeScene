using UnityEngine;

/// <summary>
/// 게임 구역. Title 은 예약값이다 (타이틀·로그인은 Login 씬에 있어 메인 씬에는 Title 구역을 만들지 않는다).
/// </summary>
public enum GameZone { None, Title, Opening, Field, Interrogation, Ending }

/// <summary>
/// 메인 씬의 구역 전환 관리자.
/// 구역별 루트 오브젝트와 플레이어 오브젝트를 켜고 끄기만 한다. 구역 안에서 무슨 일이 일어나는지는 모르고,
/// 구역 쪽이 RequestZone / RequestEnding / Restart 로 전환을 요청한다.
/// 씬을 로드하지 않고 DontDestroyOnLoad 도 쓰지 않는다. zones 가 비어 있으면 아무것도 하지 않는다.
/// 팀원 개인 테스트 씬에는 관리자가 없으므로 호출하는 쪽은 GameFlowManager.Instance?. 로 부른다.
/// 명세: Docs/Specs/Game_Flow_Manager.md (2026-09-17 확정)
/// </summary>
public class GameFlowManager : MonoBehaviour
{
    [System.Serializable]
    public class ZoneEntry
    {
        public GameZone zone;

        [Tooltip("이 구역에서 켜질 루트들. 같은 오브젝트가 여러 구역에 들어가도 된다 (공용 UI 등)")]
        public GameObject[] roots;

        [Tooltip("이 구역의 플레이어. 없으면 비워 둔다 (엔딩 등)")]
        public GameObject player;
    }

    [Header("구역")]
    [Tooltip("비어 있으면 관리자는 아무것도 하지 않는다")]
    [SerializeField] private ZoneEntry[] zones;

    [Tooltip("시작 구역이자 Restart 가 돌아가는 구역. 발표용 값은 Opening (통합 세션이 인스펙터에서 바꾼다)")]
    [SerializeField] private GameZone startZone = GameZone.Interrogation;

    /// <summary>
    /// 씬에 하나. 없으면 null
    /// </summary>
    public static GameFlowManager Instance { get; private set; }

    /// <summary>
    /// 현재 구역. Start 에서 startZone 을 켜기 전과 zones 가 비어 있을 때는 None
    /// </summary>
    public GameZone Current { get; private set; } = GameZone.None;

    /// <summary>
    /// 마지막 지목이 정답이었는지. 엔딩 화면이 읽는다. 지목 전에는 null
    /// </summary>
    public bool? LastAccuseCorrect { get; private set; }

    /// <summary>
    /// (이전, 다음). 전환이 끝난 뒤 한 번 발행한다
    /// </summary>
    public event System.Action<GameZone, GameZone> OnZoneChanged;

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
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"[GameFlowManager] 이미 '{Instance.name}' 에 관리자가 있어 '{name}' 의 컴포넌트를 비활성화합니다.");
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

    private void Start()
    {
        // 1. 구역 설정이 없으면 아무것도 하지 않는다 (연결 전에는 기존 동작 그대로)
        if (zones == null || zones.Length == 0)
        {
            return;
        }

        // 2. 시작 구역이 설정에 없으면 다른 구역을 끄지 않는다 (전부 꺼진 빈 화면이 되는 것을 막는다)
        ZoneEntry start = FindEntry(startZone);

        if (start == null)
        {
            Debug.LogWarning($"[GameFlowManager] 시작 구역 {startZone} 이 zones 에 없어 아무것도 하지 않습니다.");
            return;
        }

        // 3. 시작 구역이 아닌 구역을 끈다. 플레이어를 먼저 끄고, 시작 구역에도 들어 있는 오브젝트는 끄지 않는다
        for (int i = 0; i < zones.Length; i++)
        {
            ZoneEntry entry = zones[i];

            if (entry == null || entry == start)
            {
                continue;
            }

            DeactivatePlayer(entry, start);
            DeactivateRoots(entry, start);
        }

        // 4. 시작 구역을 켠다 (전환 순서 5~7)
        Enter(GameZone.None, start);
    }

    /// <summary>
    /// 구역 전환을 요청한다. 현재와 같은 구역이거나 zones 에 없는 구역이면 무시한다.
    /// </summary>
    public void RequestZone(GameZone next)
    {
        // 1. 같은 구역이거나 설정에 없으면 끝
        if (next == Current)
        {
            return;
        }

        ZoneEntry nextEntry = FindEntry(next);

        if (nextEntry == null)
        {
            Debug.LogWarning($"[GameFlowManager] 구역 {next} 이 zones 에 없어 전환 요청을 무시합니다.");
            return;
        }

        GameZone previous = Current;
        ZoneEntry previousEntry = FindEntry(previous);

        // 2. 열려 있던 UI 의 조작 차단을 전부 푼다
        UIFocus.ReleaseAll();

        if (previousEntry != null)
        {
            // 3. 이전 플레이어의 호환 플래그를 되돌린 뒤 끈다.
            //    다음 플레이어를 켜기 전에 꺼야 PlayerController.Start 의 Camera.main 이 다른 쪽 카메라를 잡지 않는다
            DeactivatePlayer(previousEntry, nextEntry);

            // 4. 이전 roots 중 다음 구역에 없는 것만 끈다
            DeactivateRoots(previousEntry, nextEntry);
        }

        // 5~7. 다음 구역을 켜고 알린다
        Enter(previous, nextEntry);
    }

    /// <summary>
    /// 지목 결과를 적고 Ending 구역으로 간다 (체포 판정이 /api/accuse 응답을 받은 뒤 호출)
    /// </summary>
    public void RequestEnding(bool accuseCorrect)
    {
        LastAccuseCorrect = accuseCorrect;
        RequestZone(GameZone.Ending);
    }

    /// <summary>
    /// 지목 결과를 비우고 startZone 으로 돌아간다. 로그인 씬으로는 가지 않는다.
    /// </summary>
    public void Restart()
    {
        LastAccuseCorrect = null;
        RequestZone(startZone);
    }

    // 버튼·UnityEvent 연결용 (인자 없는 래퍼)
    public void GoOpening() { RequestZone(GameZone.Opening); }
    public void GoField() { RequestZone(GameZone.Field); }
    public void GoInterrogation() { RequestZone(GameZone.Interrogation); }

    /// <summary>
    /// 전환 순서 5~7: roots 를 켠 다음 플레이어를 켜고, 플레이어가 없는 구역이면 커서를 풀고, 이벤트를 발행한다
    /// </summary>
    private void Enter(GameZone previous, ZoneEntry nextEntry)
    {
        // 5. roots 를 먼저 켜고 그다음에 플레이어를 켠다
        if (nextEntry.roots != null)
        {
            for (int i = 0; i < nextEntry.roots.Length; i++)
            {
                if (nextEntry.roots[i] != null)
                {
                    nextEntry.roots[i].SetActive(true);
                }
            }
        }

        if (nextEntry.player != null)
        {
            nextEntry.player.SetActive(true);
        }
        else
        {
            // 6. 플레이어가 없는 구역은 커서를 직접 푼다. 플레이어가 있으면 PlayerController 가 매 프레임 정하므로 건드리지 않는다
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // 7. 상태 갱신 후 알림
        Current = nextEntry.zone;
        Debug.Log($"[GameFlowManager] 구역 전환: {previous} -> {Current}");
        OnZoneChanged?.Invoke(previous, Current);
    }

    /// <summary>
    /// 구역의 플레이어를 끈다. CanvasMouseController 처럼 isUIActive 를 직접 쓰는 코드가 true 로 남겨 두는 일을 막기 위해 먼저 되돌린다.
    /// keep 구역에서도 쓰는 오브젝트면 플래그만 되돌리고 끄지 않는다.
    /// </summary>
    private void DeactivatePlayer(ZoneEntry entry, ZoneEntry keep)
    {
        if (entry.player == null)
        {
            return;
        }

        PlayerController controller = entry.player.GetComponentInChildren<PlayerController>(true);

        if (controller != null)
        {
            controller.isUIActive = false;
        }

        if (!IsUsedBy(keep, entry.player))
        {
            entry.player.SetActive(false);
        }
    }

    /// <summary>
    /// 구역의 roots 를 끈다. keep 구역에도 들어 있는 오브젝트는 끄지 않는다 (공용 UI 등)
    /// </summary>
    private void DeactivateRoots(ZoneEntry entry, ZoneEntry keep)
    {
        if (entry.roots == null)
        {
            return;
        }

        for (int i = 0; i < entry.roots.Length; i++)
        {
            GameObject root = entry.roots[i];

            if (root != null && !IsUsedBy(keep, root))
            {
                root.SetActive(false);
            }
        }
    }

    /// <summary>
    /// 해당 구역이 이 오브젝트를 roots 나 플레이어로 쓰는지
    /// </summary>
    private static bool IsUsedBy(ZoneEntry entry, GameObject target)
    {
        if (entry == null || target == null)
        {
            return false;
        }

        if (entry.player == target)
        {
            return true;
        }

        if (entry.roots == null)
        {
            return false;
        }

        for (int i = 0; i < entry.roots.Length; i++)
        {
            if (entry.roots[i] == target)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// zones 에서 해당 구역의 설정을 찾는다. 없으면 null. None 은 구역이 아니다.
    /// </summary>
    private ZoneEntry FindEntry(GameZone zone)
    {
        if (zone == GameZone.None || zones == null)
        {
            return null;
        }

        for (int i = 0; i < zones.Length; i++)
        {
            if (zones[i] != null && zones[i].zone == zone)
            {
                return zones[i];
            }
        }

        return null;
    }

    // 검증용 (Play Mode 에서 컴포넌트 우클릭 메뉴). 백그라운드 에디터에 키 입력을 넣을 수 없어 메서드 경로로 확인한다
    [ContextMenu("검증: Opening 으로")]
    private void DebugGoOpening() { DebugRequest(GameZone.Opening); }

    [ContextMenu("검증: Field 로")]
    private void DebugGoField() { DebugRequest(GameZone.Field); }

    [ContextMenu("검증: Interrogation 으로")]
    private void DebugGoInterrogation() { DebugRequest(GameZone.Interrogation); }

    [ContextMenu("검증: Ending 으로 (지목 결과 그대로)")]
    private void DebugGoEnding() { DebugRequest(GameZone.Ending); }

    [ContextMenu("검증: Ending 으로 (정답)")]
    private void DebugEndingCorrect()
    {
        if (IsPlayingForDebug())
        {
            RequestEnding(true);
        }
    }

    [ContextMenu("검증: Ending 으로 (오답)")]
    private void DebugEndingWrong()
    {
        if (IsPlayingForDebug())
        {
            RequestEnding(false);
        }
    }

    [ContextMenu("검증: Restart")]
    private void DebugRestart()
    {
        if (IsPlayingForDebug())
        {
            Restart();
        }
    }

    [ContextMenu("검증: 현재 상태 로그")]
    private void DebugLogState()
    {
        string accuse = LastAccuseCorrect.HasValue ? LastAccuseCorrect.Value.ToString() : "null";
        int zoneCount = zones != null ? zones.Length : 0;
        Debug.Log($"[GameFlowManager] Current={Current}, startZone={startZone}, LastAccuseCorrect={accuse}, zones={zoneCount}");
    }

    private void DebugRequest(GameZone zone)
    {
        if (IsPlayingForDebug())
        {
            RequestZone(zone);
        }
    }

    /// <summary>
    /// 편집 모드에서 검증 메뉴를 눌러 씬 오브젝트의 활성 상태가 저장되는 일을 막는다
    /// </summary>
    private bool IsPlayingForDebug()
    {
        if (Application.isPlaying)
        {
            return true;
        }

        Debug.LogWarning("[GameFlowManager] 검증 메뉴는 Play Mode 에서만 동작합니다.");
        return false;
    }
}
