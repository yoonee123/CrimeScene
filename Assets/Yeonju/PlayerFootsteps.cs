using UnityEngine;

public class PlayerFootsteps : MonoBehaviour
{
    [Header("Audio Settings")]
    public AudioSource audioSource;
    public AudioClip footstepClip;

    [Header("Timing")]
    public float stepInterval = 0.45f; // 발소리 간격(초)
    private float stepTimer = 0f;

    private CharacterController characterController;

    void Start()
    {
        characterController = GetComponent<CharacterController>();

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    void Update()
    {
        // 1. 키보드/패드 이동 입력이 실제로 들어오고 있는지 확인 (WASD / 화살표)
        bool hasInput = Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.1f || Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.1f;

        // 2. 캐릭터가 실제로 이동 중인지 속도 체크 (수평 이동 속도만 정확히 측정)
        Vector3 horizontalVelocity = new Vector3(characterController.velocity.x, 0, characterController.velocity.z);
        bool isMoving = horizontalVelocity.magnitude > 0.1f;

        // 이동 키를 누르고 있고 실제로 움직일 때만 발소리 재생!
        if (hasInput && isMoving)
        {
            stepTimer += Time.deltaTime;

            if (stepTimer >= stepInterval)
            {
                PlayFootstep();
                stepTimer = 0f; // 타이머 리셋
            }
        }
        else
        {
            // 🛑 멈추는 순간 소리가 연주 중이라면 즉시 자르고 타이머 초기화!
            stepTimer = stepInterval;

            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
        }
    }

    void PlayFootstep()
    {
        if (audioSource != null && footstepClip != null)
        {
            audioSource.pitch = Random.Range(0.95f, 1.05f); // 약간의 변화로 자연스럽게!
            audioSource.PlayOneShot(footstepClip);
        }
    }
}