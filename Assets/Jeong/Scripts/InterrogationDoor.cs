using UnityEngine;

/// <summary>
/// 심문실 문 열림 (Docs/Specs/Interrogation_Door.md).
/// 용의자가 걷기 시작하면 열고, 문 평면을 passDistance 만큼 지나면 닫는다.
/// SuspectEntrance 의 정적 이벤트만 구독하므로 어느 용의자인지 미리 알 필요가 없다.
/// </summary>
public class InterrogationDoor : MonoBehaviour
{
    [Header("문 애니메이터 (seo OfficeAndPoliceStation Door.controller)")]
    [Tooltip("팩의 Door 애니메이터. 비어 있으면 자기와 자식에서 찾는다")]
    public Animator doorAnimator;
    public string openState = "Open";
    [Tooltip("속도 -1 로 Door_open 을 거꾸로 재생하는 상태")]
    public string closeState = "Close";

    [Header("통과 판정")]
    [Tooltip("통과 판정 기준점. 비어 있으면 자기 transform")]
    public Transform doorPivot;
    [Tooltip("이 Transform 의 forward 가 방 안쪽을 가리킨다. 비어 있으면 doorPivot.forward")]
    public Transform insideDirection;
    [Tooltip("⚠ 확인 필요(제안 2.0): 문 평면에서 이만큼 넘어가면 지나갔다고 본다")]
    public float passDistance = 2.0f;

    [Header("소리 (선택)")]
    [Tooltip("비어 있으면 자기에서 찾는다. 없으면 소리 없이 동작한다")]
    public AudioSource audioSource;
    public AudioClip openSound;
    public AudioClip closeSound;

    private enum Passage { None, Entering, Leaving }

    private SuspectEntrance trackedSuspect;
    private Passage passage = Passage.None;
    private bool isOpen = false;
    private bool needsClosedPose = false;
    private bool warnedNoAnimator = false;

    private int openHash;
    private int closeHash;

    private void Awake()
    {
        openHash = Animator.StringToHash(openState);
        closeHash = Animator.StringToHash(closeState);

        if (doorAnimator == null) doorAnimator = GetComponentInChildren<Animator>(true);
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        SuspectEntrance.WalkStarted += HandleWalkStarted;
        SuspectEntrance.LeaveWalkStarted += HandleLeaveWalkStarted;
        SuspectEntrance.LeaveFinished += HandleLeaveFinished;

        // 구역이 꺼졌다 켜지면 닫힌 상태로 맞춘다. 애니메이터가 아직 켜지지 않았을 수 있어 첫 Update 에서 적용한다
        trackedSuspect = null;
        passage = Passage.None;
        isOpen = false;
        needsClosedPose = true;
    }

    private void OnDisable()
    {
        SuspectEntrance.WalkStarted -= HandleWalkStarted;
        SuspectEntrance.LeaveWalkStarted -= HandleLeaveWalkStarted;
        SuspectEntrance.LeaveFinished -= HandleLeaveFinished;

        trackedSuspect = null;
        passage = Passage.None;
    }

    private void Update()
    {
        if (needsClosedPose && doorAnimator != null && doorAnimator.isActiveAndEnabled)
        {
            // Close 는 거꾸로 재생이라 normalizedTime 0 이 닫힌 자세다
            doorAnimator.Play(closeHash, 0, 0f);
            needsClosedPose = false;
        }

        if (passage == Passage.None) return;

        if (trackedSuspect == null)
        {
            passage = Passage.None;
            return;
        }

        float side = SignedDistanceFromDoor(trackedSuspect.transform.position);
        if (passage == Passage.Entering && side >= passDistance)
        {
            passage = Passage.None;
            Close();
        }
        else if (passage == Passage.Leaving && side <= -passDistance)
        {
            passage = Passage.None;
            Close();
        }
    }

    private void HandleWalkStarted(SuspectEntrance suspect)
    {
        trackedSuspect = suspect;
        passage = Passage.Entering;
        Open();
    }

    private void HandleLeaveWalkStarted(SuspectEntrance suspect)
    {
        trackedSuspect = suspect;
        passage = Passage.Leaving;
        Open();
    }

    private void HandleLeaveFinished(SuspectEntrance suspect)
    {
        // 다른 용의자를 따라가는 중이면 건드리지 않는다
        if (trackedSuspect != null && trackedSuspect != suspect) return;

        trackedSuspect = null;
        passage = Passage.None;
        Close();
    }

    /// <summary>
    /// 문 평면에서 방 안쪽(+)·복도 쪽(-)으로 떨어진 수평 거리
    /// </summary>
    private float SignedDistanceFromDoor(Vector3 position)
    {
        Transform pivot = doorPivot != null ? doorPivot : transform;
        Vector3 inside = (insideDirection != null ? insideDirection : pivot).forward;

        // 높이 차로 판정이 흔들리지 않게 수평으로만 본다
        Vector3 flat = new Vector3(inside.x, 0f, inside.z);
        if (flat.sqrMagnitude > 0.0001f) inside = flat;
        inside.Normalize();

        return Vector3.Dot(position - pivot.position, inside);
    }

    private void Open()
    {
        if (isOpen) return;
        if (!HasAnimator()) return;

        isOpen = true;
        needsClosedPose = false;

        // 닫히는 중이었으면 그 자리부터 연다. 아니면 처음(닫힌 자세)부터
        float start = CurrentProgress(closeHash, 0f);
        doorAnimator.Play(openHash, 0, start);
        PlaySound(openSound);
    }

    private void Close()
    {
        if (!isOpen) return;
        if (!HasAnimator()) return;

        isOpen = false;

        // 열리는 중이었으면 그 자리부터 거꾸로 닫는다. 아니면 끝(열린 자세)부터
        float start = CurrentProgress(openHash, 1f);
        doorAnimator.Play(closeHash, 0, start);
        PlaySound(closeSound);
    }

    /// <summary>
    /// 지금 재생 중인 상태가 expectedHash 이면 그 진행도(0~1, 0=닫힘·1=열림)를, 아니면 fallback 을 돌려준다.
    /// Open·Close 는 같은 클립이라 normalizedTime 이 곧 문이 열린 정도다
    /// </summary>
    private float CurrentProgress(int expectedHash, float fallback)
    {
        if (!doorAnimator.isActiveAndEnabled) return fallback;

        AnimatorStateInfo info = doorAnimator.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash != expectedHash) return fallback;

        return Mathf.Clamp01(info.normalizedTime);
    }

    private bool HasAnimator()
    {
        if (doorAnimator != null) return true;

        if (!warnedNoAnimator)
        {
            Debug.LogWarning($"[InterrogationDoor] {gameObject.name}: 문 애니메이터를 찾지 못해 문을 움직이지 않습니다.");
            warnedNoAnimator = true;
        }
        return false;
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }
}
