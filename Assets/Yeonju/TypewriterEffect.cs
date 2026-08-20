using System.Collections;
using UnityEngine;
using TMPro; // TextMeshPro를 사용하는 경우

public class TypewriterEffect : MonoBehaviour
{
    [Header("UI 연결")]
    public TextMeshProUGUI textUI; // 자막이 표시될 TextMeshPro UI

    [Header("텍스트 및 사운드 설정")]
    [TextArea(3, 5)]
    public string fullText;       // 출력할 전체 자막 텍스트
    public AudioSource audioSource;
    public AudioClip typewriterClip; // 타자기 소리 파일 (.wav / .mp3)

    [Header("속도 및 타이밍")]
    public float typingSpeed = 0.05f; // 글자 나오는 간격(초) - 작을수록 빠름
    public float startDelay = 0.5f;   // 시작 전 대기 시간

    void Start()
    {
        if (textUI == null) textUI = GetComponent<TextMeshProUGUI>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        // 시작하자마자 자막 출력 시작!
        StartCoroutine(TypeText());
    }

    IEnumerator TypeText()
    {
        textUI.text = ""; // 처음엔 빈 글자로 시작
        yield return new WaitForSeconds(startDelay);

        foreach (char letter in fullText.ToCharArray())
        {
            textUI.text += letter; // 한 글자씩 추가

            // 띄어쓰기가 아닐 때만 타자기 소리 재생
            if (letter != ' ' && audioSource != null && typewriterClip != null)
            {
                audioSource.pitch = Random.Range(0.95f, 1.05f); // 매번 살짝 다른 찰칵 소리
                audioSource.PlayOneShot(typewriterClip);
            }

            yield return new WaitForSeconds(typingSpeed);
        }
    }
}