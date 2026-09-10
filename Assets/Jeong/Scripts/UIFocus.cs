using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어 조작을 막아야 하는 UI·연출의 참조 카운트.
/// 소유자(owner) 단위로 중복 획득을 막고, 하나라도 쥐고 있으면 IsAnyOpen 이 true 다.
/// MonoBehaviour 가 아니므로 씬 오브젝트나 인스펙터 연결이 필요 없다.
/// 커서 잠금·표시는 여기서 하지 않고 PlayerController 가 IsAnyOpen 을 보고 처리한다.
/// </summary>
public static class UIFocus
{
    private static readonly HashSet<object> owners = new HashSet<object>();
    private static readonly List<object> deadOwners = new List<object>();

    /// <summary>
    /// 하나 이상의 소유자가 조작 차단을 쥐고 있는지
    /// </summary>
    public static bool IsAnyOpen => owners.Count > 0;

    /// <summary>
    /// 현재 조작 차단을 쥐고 있는 소유자 수
    /// </summary>
    public static int Count => owners.Count;

    /// <summary>
    /// IsAnyOpen 이 바뀔 때만 발행 (true = 차단 시작, false = 전부 해제)
    /// </summary>
    public static event System.Action<bool> OnChanged;

    /// <summary>
    /// 도메인 리로드를 끈 상태(Enter Play Mode Options)에서도 정적 상태를 매 실행마다 초기화한다
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        owners.Clear();
        deadOwners.Clear();
        OnChanged = null;
    }

    /// <summary>
    /// 조작 차단을 획득한다. 같은 owner 의 중복 Acquire 는 무시한다.
    /// </summary>
    public static void Acquire(object owner)
    {
        PruneDeadOwners();

        if (IsDead(owner))
        {
            Debug.LogWarning("[UIFocus] null 이거나 파괴된 소유자의 Acquire 를 무시합니다.");
            return;
        }

        bool wasOpen = IsAnyOpen;

        if (!owners.Add(owner))
        {
            return;
        }

        if (!wasOpen)
        {
            OnChanged?.Invoke(true);
        }
    }

    /// <summary>
    /// 조작 차단을 해제한다. 획득하지 않은 owner 의 Release 는 무시한다.
    /// </summary>
    public static void Release(object owner)
    {
        PruneDeadOwners();

        if (owner == null)
        {
            return;
        }

        if (!owners.Remove(owner))
        {
            return;
        }

        if (!IsAnyOpen)
        {
            OnChanged?.Invoke(false);
        }
    }

    /// <summary>
    /// 해당 owner 가 조작 차단을 쥐고 있는지
    /// </summary>
    public static bool IsHeldBy(object owner)
    {
        PruneDeadOwners();

        if (owner == null)
        {
            return false;
        }

        return owners.Contains(owner);
    }

    /// <summary>
    /// 모든 소유자를 해제한다. 씬 전환·Play 종료 대비용.
    /// </summary>
    public static void ReleaseAll()
    {
        int released = owners.Count;
        bool wasOpen = IsAnyOpen;

        owners.Clear();
        Debug.Log($"[UIFocus] 모든 소유자를 해제합니다. (해제 수: {released})");

        if (wasOpen)
        {
            OnChanged?.Invoke(false);
        }
    }

    /// <summary>
    /// null 이거나 파괴된 UnityEngine.Object 인지 판정한다.
    /// object 형으로 받은 참조는 == null 이 Unity 의 오버로드를 타지 않으므로 별도로 검사한다.
    /// </summary>
    private static bool IsDead(object owner)
    {
        if (owner == null)
        {
            return true;
        }

        if (owner is Object unityObject && unityObject == null)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// 파괴된 UnityEngine.Object 소유자가 남아 차단이 풀리지 않는 일을 막는다.
    /// 소유자가 사라져 IsAnyOpen 이 false 가 되면 OnChanged(false) 를 발행한다.
    /// </summary>
    private static void PruneDeadOwners()
    {
        if (owners.Count == 0)
        {
            return;
        }

        deadOwners.Clear();

        foreach (object owner in owners)
        {
            if (IsDead(owner))
            {
                deadOwners.Add(owner);
            }
        }

        if (deadOwners.Count == 0)
        {
            return;
        }

        for (int i = 0; i < deadOwners.Count; i++)
        {
            owners.Remove(deadOwners[i]);
        }

        Debug.LogWarning($"[UIFocus] 파괴된 소유자 {deadOwners.Count}개를 정리했습니다.");
        deadOwners.Clear();

        if (!IsAnyOpen)
        {
            OnChanged?.Invoke(false);
        }
    }
}
