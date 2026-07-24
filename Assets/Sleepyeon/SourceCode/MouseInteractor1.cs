using UnityEngine;

public class MouseInteractor : MonoBehaviour
{
    public Texture2D cursorTexture; // 여기에 아까 그 화살표 이미지를 넣으세요
    public Vector2 hotspot = Vector2.zero; // 클릭 기준점

    void Start()
    {
        // 마우스를 강제로 표시합니다.
        Cursor.visible = true;
        
        // 커서를 설정합니다 (맥 환경에서 안정적인 ForceSoftware 모드 사용)
        Cursor.SetCursor(cursorTexture, hotspot, CursorMode.ForceSoftware);
    }
}