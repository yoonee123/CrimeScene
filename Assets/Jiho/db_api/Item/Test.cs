using UnityEngine;

public class Test : MonoBehaviour
{
    void Start()
    {
        // NetworkManager가 먼저 존재해야 하므로 체크용으로 지연 호출하거나 
        // 하이어라키에 NetworkManager가 올라가 있는지 확인해 줘!
        Invoke("TestDataLoad", 0.5f);
    }

    void TestDataLoad()
    {
        Debug.Log("🕵️‍♂️ 서버로부터 추리 게임 데이터 로드 시작...");

        // 1. 용의자 명단 가s져오기 테스트
        NetworkManager.Instance.GetSuspects(response =>
        {
            if (response != null && response.success)
            {
                Debug.Log($"[성공] 총 {response.total_suspects}명의 용의자 로드 완료!");
                foreach (var suspect in response.suspects)
                {
                    Debug.Log($"용의자 이름: {suspect.name} | 프로필: {suspect.profile} | 관계: {suspect.relations}");
                }
            }
        });

        // 2. 인벤토리 아이템 가져오기 테스트
        NetworkManager.Instance.GetInventory(response =>
        {
            if (response != null && response.success)
            {
                Debug.Log($"[성공] 총 {response.total_items}개의 인벤토리 아이템 로드 완료!");
                // 샘플로 첫 번째 아이템 하나만 출력해보기
                if (response.inventory.Count > 0)
                {
                    Debug.Log($"첫 번째 아이템: {response.inventory[0].item_name} (ID: {response.inventory[0].item_id})");
                }
            }
        });
    }
}