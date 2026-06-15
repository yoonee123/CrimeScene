using UnityEngine;

public class CanvasMouseController : MonoBehaviour
{
    public Texture2D cursorTexture; // 화살표 커서 이미지
    public Vector2 hotspot = Vector2.zero; // 클릭 기준점

    [Header("플레이어 컨트롤러 스크립트 직접 연결")]
    // 🔴 인스펙터 창에서 플레이어(Player) 오브젝트를 드래그해서 넣어주세요.
    public PlayerController playerController; 

    // 용의자 선택 UI창이 활성화될 때
    private void OnEnable()
    {
        // 🔴 1. 플레이어 조작을 얼리고 매 프레임 마우스 락 거는 루프를 정지시킵니다.
        if (playerController != null) 
        {
            playerController.isUIActive = true;
        }

        // 2. 마우스를 해방하고 강제 표시
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        
        // 3. 이쁜 수사관 전용 커서 이미지 입히기
        if (cursorTexture != null)
        {
            Cursor.SetCursor(cursorTexture, hotspot, CursorMode.ForceSoftware);
        }
        
        Debug.LogWarning($"[UI 수사 모드] 플레이어 이동 차단 및 커서 활성화 완료!");
    }

    // 심문하기 버튼을 눌러 UI창이 꺼질 때
    private void OnDisable()
    {
        // 🔴 1. 플레이어 조작 봉인을 해제하여 다시 정상 작동하게 합니다.
        if (playerController != null) 
        {
            playerController.isUIActive = false;
        }

        // 2. 다시 1인칭 인게임 모드로 들어가기 위해 락을 걸고 마우스를 숨깁니다.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        // 3. 커서 스타일 초기화
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        
        Debug.LogWarning($"[인게임 모드] UI가 닫혀 플레이어 조작이 재개됩니다.");
    }
}