using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class OfficerAnimController : MonoBehaviour
{
    [SerializeField]
    Animator animator;

    static readonly int LookTrigger = Animator.StringToHash("Look");
    static readonly int LaughTrigger = Animator.StringToHash("Laugh");
    static readonly int PointTrigger = Animator.StringToHash("Point");
    static readonly int IdleState = Animator.StringToHash("Base Layer.Breathing Idle");

    Coroutine gestureRoutine;

    void Awake()
    {
        if (!animator)
            animator = GetComponent<Animator>();
    }

    public void PlayLaugh() => PlayGesture(LaughTrigger, "laughing", 0.85f, 1.5f);

    public void PlayLook() => PlayGesture(LookTrigger, "look around", 1f);

    public void PlayPoint() => PlayGesture(PointTrigger, "pointing", 1f);

    void PlayGesture(int trigger, string stateName, float speed, float maxDuration = -1f)
    {
        if (!animator)
            return;

        if (gestureRoutine != null)
            StopCoroutine(gestureRoutine);

        animator.speed = 1f;
        animator.CrossFade(IdleState, 0.05f, 0);
        animator.ResetTrigger(LookTrigger);
        animator.ResetTrigger(LaughTrigger);
        animator.ResetTrigger(PointTrigger);
        animator.speed = speed;
        animator.SetTrigger(trigger);
        gestureRoutine = StartCoroutine(ReturnToIdle(stateName, speed, maxDuration));
    }

    IEnumerator ReturnToIdle(string stateName, float speed, float maxDuration)
    {
        float waited = 0f;
        while (waited < 2f && !animator.GetCurrentAnimatorStateInfo(0).IsName(stateName))
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if (animator.GetCurrentAnimatorStateInfo(0).IsName(stateName))
        {
            float duration = maxDuration > 0f
                ? maxDuration
                : animator.GetCurrentAnimatorStateInfo(0).length / Mathf.Max(0.1f, speed);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        if (animator)
        {
            animator.speed = 1f;
            animator.CrossFade(IdleState, 0.05f, 0);
        }
        gestureRoutine = null;
    }
}
