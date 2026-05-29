using UnityEngine;

public class SuspectUIManager : MonoBehaviour
{
    [Header("UI 프리팹 및 배치 위치")]
    [SerializeField] private GameObject suspectButtonPrefab; // 용의자 버튼 프리팹
    [SerializeField] private Transform contentParent;         // 두 번째 Scroll View의 Content 위치

    void Start()
    {
        // 씬이 시작되면 서버에서 용의자 데이터를 요청함
        LoadSuspectsUI();
    }

    public void LoadSuspectsUI()
    {
        // 기존 버튼 초기화
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        Debug.Log("👥 서버에서 용의자 명단을 가져와 UI를 생성합니다...");

        // NetworkManager를 통해 데이터를 받아옴
        NetworkManager.Instance.GetSuspects(response =>
        {
            if (response != null && response.success)
            {
                foreach (var suspect in response.suspects)
                {
                    // 1. 부모(Content) 밑에 용의자 버튼 프리팹 생성
                    GameObject newButton = Instantiate(suspectButtonPrefab, contentParent);

                    // 2. 버튼 스크립트에 데이터 주입
                    SuspectButton suspectBtnScript = newButton.GetComponent<SuspectButton>();
                    if (suspectBtnScript != null)
                    {
                        suspectBtnScript.Setup(suspect);
                    }
                }
                Debug.Log($"✅ 용의자 UI 구성 완료! 총 {response.total_suspects}명의 용의자 버튼이 생성되었습니다.");
            }
            else
            {
                Debug.LogError("❌ 용의자 UI 로드 실패");
            }
        });
    }
}