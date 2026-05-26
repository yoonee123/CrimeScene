using UnityEngine;

public class InventoryUIManager : MonoBehaviour
{
    [Header("UI 프리팹 및 배치 위치")]
    [SerializeField] private GameObject itemButtonPrefab; // 만들어서 붙여줄 버튼 프리팹
    [SerializeField] private Transform contentParent;     // Scroll View의 Content 오브젝트

    void Start()
    {
        // 씬이 시작되면 서버에서 인벤토리 데이터를 요청함
        LoadInventoryUI();
    }

    public void LoadInventoryUI()
    {
        // 기존에 생성되어 있던 버튼이 있다면 싹 지우고 새로 고침
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        Debug.Log("📦 서버에서 인벤토리 목록을 가져와 UI를 생성합니다...");

        // NetworkManager를 통해 데이터를 받아옴
        NetworkManager.Instance.GetInventory(response =>
        {
            if (response != null && response.success)
            {
                foreach (var item in response.inventory)
                {
                    // 1. Content 부모 밑에 버튼 프리팹 생성
                    GameObject newButton = Instantiate(itemButtonPrefab, contentParent);

                    // 2. 버튼에 붙어있는 ItemButton 컴포넌트를 가져와 데이터 세팅
                    ItemButton itemBtnScript = newButton.GetComponent<ItemButton>();
                    if (itemBtnScript != null)
                    {
                        itemBtnScript.Setup(item);
                    }
                }
                Debug.Log($"✅ 인벤토리 UI 구성 완료! 총 {response.total_items}개의 아이템 버튼이 생성되었습니다.");
            }
            else
            {
                Debug.LogError("❌ 인벤토리 UI 로드 실패");
            }
        });
    }
}