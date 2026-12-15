using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class OfficerHorrorAnimation : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private Transform target;
    [SerializeField] private float maxYaw = 80f;
    [SerializeField] private float maxPitch = 25f;
    [SerializeField, Range(0f, 1f)] private float neckShare = 0.4f;
    [SerializeField] private float followSpeed = 3f;

    private Transform neck;
    private Transform head;
    private float yaw;
    private float pitch;
    private float roll;
    private bool following;
    private Coroutine routine;
    private bool poseFrozen;
    private Quaternion frozenNeckRotation;
    private Quaternion frozenHeadRotation;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
        if (animator != null && animator.avatar != null && animator.avatar.isHuman)
        {
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
        }
    }

    private void LateUpdate()
    {
        if (following && target != null && head != null)
        {
            yaw = Mathf.Lerp(yaw, YawTo(target.position), followSpeed * Time.deltaTime);
            pitch = Mathf.Lerp(pitch, PitchTo(target.position), followSpeed * Time.deltaTime);
        }

        GetOffsets(out Quaternion neckOffset, out Quaternion headOffset);

        if (neck != null)
        {
            Quaternion baseRotation = poseFrozen ? frozenNeckRotation : neck.rotation;
            neck.rotation = neckOffset * baseRotation;
        }
        if (head != null)
        {
            Quaternion baseRotation = poseFrozen ? frozenHeadRotation : head.rotation;
            head.rotation = headOffset * baseRotation;
        }
    }

    private void GetOffsets(out Quaternion neckOffset, out Quaternion headOffset)
    {
        Quaternion offset =
            Quaternion.AngleAxis(yaw, transform.up)
            * Quaternion.AngleAxis(pitch, transform.right)
            * Quaternion.AngleAxis(roll, transform.forward);
        neckOffset = Quaternion.Slerp(Quaternion.identity, offset, neckShare);
        headOffset = Quaternion.Slerp(Quaternion.identity, offset, 1f - neckShare);
    }

    private float YawTo(Vector3 point)
    {
        if (head == null)
            return yaw;
        Vector3 dir = point - head.position;
        dir.y = 0f;
        float angle = Vector3.SignedAngle(transform.forward, dir, Vector3.up);
        return Mathf.Clamp(angle, -maxYaw, maxYaw);
    }

    private float PitchTo(Vector3 point)
    {
        if (head == null)
            return pitch;
        Vector3 dir = point - head.position;
        float horizontal = new Vector2(dir.x, dir.z).magnitude;
        float angle = -Mathf.Atan2(dir.y, horizontal) * Mathf.Rad2Deg;
        return Mathf.Clamp(angle, -maxPitch, maxPitch);
    }

    private void Animate(float toYaw, float toPitch, float toRoll, float duration, bool abruptEnd)
    {
        if (routine != null)
            StopCoroutine(routine);
        routine = StartCoroutine(AnimateRoutine(toYaw, toPitch, toRoll, duration, abruptEnd));
    }

    private IEnumerator AnimateRoutine(
        float toYaw,
        float toPitch,
        float toRoll,
        float duration,
        bool abruptEnd
    )
    {
        float startYaw = yaw;
        float startPitch = pitch;
        float startRoll = roll;
        float t = 0f;

        while (t < 1f)
        {
            t = Mathf.Clamp01(t + Time.deltaTime / Mathf.Max(duration, 0.01f));
            float k = abruptEnd ? t * t * t : Mathf.SmoothStep(0f, 1f, t);
            yaw = Mathf.Lerp(startYaw, toYaw, k);
            pitch = Mathf.Lerp(startPitch, toPitch, k);
            roll = Mathf.Lerp(startRoll, toRoll, k);
            yield return null;
        }

        routine = null;
    }

    public void HeadTilt(float angle = 14f, float duration = 1.5f)
    {
        following = false;
        Animate(yaw, pitch, angle, duration, false);
    }

    public void LookDown(float angle = 18f, float duration = 2.5f)
    {
        following = false;
        Animate(yaw, angle, roll, duration, false);
    }

    public void LookAside(float angle = -45f, float duration = 1f)
    {
        following = false;
        Animate(angle, pitch, roll, duration, false);
    }

    public void LookAtPlayer(float duration = 0.8f)
    {
        if (target == null)
            return;
        following = false;
        Animate(YawTo(target.position), PitchTo(target.position), roll, duration, false);
    }

    public void LookBehindPlayer(float duration = 1f)
    {
        if (target == null)
            return;
        following = false;
        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        Vector3 point = target.position + dir.normalized * 2f;
        Animate(YawTo(point), PitchTo(point), roll, duration, false);
    }

    public void SlowHeadTurn(float duration = 2f, float tilt = 18f)
    {
        if (target == null)
            return;
        following = false;
        Animate(YawTo(target.position), PitchTo(target.position), tilt, duration, true);
    }

    public void FollowPlayer(bool on)
    {
        following = on;
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }
    }

    public void ResetPose(float duration = 0.6f)
    {
        following = false;
        Animate(0f, 0f, 0f, duration, false);
    }

    public void FreezePose()
    {
        if (animator == null)
            return;
        poseFrozen = true;
        GetOffsets(out Quaternion neckOffset, out Quaternion headOffset);
        if (neck != null)
            frozenNeckRotation = Quaternion.Inverse(neckOffset) * neck.rotation;
        if (head != null)
            frozenHeadRotation = Quaternion.Inverse(headOffset) * head.rotation;
        animator.speed = 0f;
    }

    public void UnfreezePose()
    {
        poseFrozen = false;
        if (animator != null)
            animator.speed = 1f;
    }
}
