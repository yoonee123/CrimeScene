using UnityEngine;

/// <summary>
/// 플레이어가 지나가면 GameFlowManager 에 구역 전환을 요청하는 트리거 볼륨.
/// 팀원 코드를 고치지 않고 "문을 지나면 다음 구역"을 만들기 위한 것이다 (오프닝의 DoorController 는 그대로 두고 문 뒤에 둔다).
/// 같은 오브젝트에 isTrigger 가 켜진 Collider 가 있어야 한다. 되돌아가는 볼륨은 두지 않는다 — 진행은 한 방향이다.
/// 명세: Docs/Specs/Game_Flow_Manager.md 5-1
/// </summary>
public class ZoneTriggerVolume : MonoBehaviour
{
    [Tooltip("플레이어가 들어오면 전환할 구역")]
    [SerializeField] private GameZone target = GameZone.Interrogation;

    [Tooltip("한 번 전환한 뒤에는 다시 동작하지 않는다")]
    [SerializeField] private bool once = true;

    // once 가 켜진 상태에서 이미 전환을 일으켰는지
    private bool fired;

    private void Start()
    {
        Collider volume = GetComponent<Collider>();

        if (volume == null || !volume.isTrigger)
        {
            Debug.LogWarning($"[ZoneTriggerVolume] '{name}' 에 isTrigger 가 켜진 Collider 가 없어 동작하지 않습니다.");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (once && fired)
        {
            return;
        }

        if (!other.CompareTag("Player"))
        {
            return;
        }

        GameFlowManager manager = GameFlowManager.Instance;

        if (manager == null)
        {
            Debug.LogWarning($"[ZoneTriggerVolume] GameFlowManager 가 씬에 없어 '{name}' 의 전환 요청({target})을 보내지 못했습니다.");
            return;
        }

        manager.RequestZone(target);

        // 요청이 무시된 경우(zones 에 없는 구역)에는 소진하지 않는다
        if (manager.Current == target)
        {
            fired = true;
        }
    }
}
