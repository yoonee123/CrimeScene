using UnityEngine;
using TMPro;

public class ShowTextOnInput : MonoBehaviour
{
    private TextMeshProUGUI monologueText;
    private string originalText; // 원래 적혀있던 자막 내용을 저장할 변수
    private bool playerHasMoved = false;

    private void Awake()
    {
        monologueText = GetComponent<TextMeshProUGUI>();

        if (monologueText != null)
        {
            // 인스펙터에 적어둔 원래 텍스트 저장해두기
            originalText = monologueText.text;
            // 시작할 때는 글자를 비워서 안 보이게 만듦
            monologueText.text = "";
        }
    }

    private void Update()
    {
        // 아직 안 움직였고, 이동 키(WASD / 화살표) 입력이 들어오면!
        if (!playerHasMoved && (Input.GetAxisRaw("Horizontal") != 0 || Input.GetAxisRaw("Vertical") != 0))
        {
            playerHasMoved = true;

            if (monologueText != null)
            {
                // 원래 자막 내용을 다시 짜잔! 하고 출력
                monologueText.text = originalText;
            }
        }
    }
}