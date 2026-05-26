using UnityEngine;
using UnityEngine.UI;
using TMPro; // 1. TextMeshPro를 사용하기 위해 이 줄을 꼭 추가해줘!

public class ItemButton : MonoBehaviour
{
    private ItemData itemData;

    // 2. 타입을 기존 Text에서 TMP_Text로 변경!
    [SerializeField] private TMP_Text buttonText;

    // 버튼이 생성될 때 데이터를 셋팅해주는 함수
    public void Setup(ItemData data)
    {
        itemData = data;

        // 버튼 텍스트를 아이템 이름으로 변경
        if (buttonText != null)
        {
            buttonText.text = itemData.item_name;
        }

        // 버튼 컴포넌트를 가져와서 클릭 리스너 연결
        Button btn = GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OnItemClick);
        }
    }

    // 아이템 버튼을 클릭했을 때 실행될 함수
    private void OnItemClick()
    {
        Debug.Log($"==================================================");
        Debug.Log($"🔍 [아이템 클릭] 단서 확인");
        Debug.Log($"🆔 아이템 ID: {itemData.item_id}");
        Debug.Log($"📛 아이템 이름: {itemData.item_name}");
        Debug.Log($"📝 상세 설명: {itemData.desc_after}");
        Debug.Log($"📊 심문 사용 여부: {(itemData.is_used_in_int ? "사용함" : "미사용")}");
        Debug.Log($"==================================================");
    }
}