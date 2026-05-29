using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SuspectButton : MonoBehaviour
{
    private SuspectData suspectData;
    [SerializeField] private TMP_Text buttonText; // 버튼에 표시될 용의자 이름

    // 버튼 생성 시 데이터를 세팅해주는 함수
    public void Setup(SuspectData data)
    {
        suspectData = data;

        if (buttonText != null)
        {
            buttonText.text = suspectData.name;
        }

        // 버튼 클릭 이벤트 리스너 연결
        Button btn = GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OnSuspectClick);
        }
    }

    // 용의자 버튼을 클릭했을 때 실행되는 함수
    private void OnSuspectClick()
    {
        Debug.Log($"==================================================");
        Debug.Log($"[용의자 선택] 프로필 확인");
        Debug.Log($"용의자 ID: {suspectData.suspect_id}");
        Debug.Log($"이름: {suspectData.name}");
        Debug.Log($"프로필: {suspectData.profile}");
        Debug.Log($"관계도 정보: {suspectData.relations}");
        Debug.Log($"구속 여부: {(suspectData.arrest_status ? "구속됨" : "적발 전")}");
        Debug.Log($"==================================================");

        // (나중에 여기에 '이 용의자와 심문 시작하기' 또는 '심문 화면으로 전환'하는 로직을 얹으면 돼!)
    }
}