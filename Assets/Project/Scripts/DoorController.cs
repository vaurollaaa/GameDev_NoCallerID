using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class DoorController : MonoBehaviour
{
    public float openAngle = 90f;
    public float duration = 0.8f;
    public bool rotateAroundWorldUp = false;
    public bool useBoundsHinge = false;
    public bool hingeAtMax = false;
    [Min(0f)] public float openPreparationDelay = 0f;
    [SerializeField] private AnomalySit openingSequence;

    [Header("Audio")]
    public AudioClip creakClip;
    [Range(0f, 1f)] public float creakVolume = 1f;
    public AudioClip closeImpactClip;
    [Range(0f, 1f)] public float closeImpactVolume = 1f;
    public bool randomizePitch = true;

    [Header("Events")]
    public UnityEvent onOpening = new UnityEvent();
    public UnityEvent onOpened = new UnityEvent();

    public bool IsOpen { get; private set; }
    public bool IsMoving => t < 1f;
    public bool IsClosed => !IsMoving && Mathf.Abs(current) < 0.01f && Mathf.Abs(target) < 0.01f;

    Quaternion closedRot;
    AudioSource audioSource;
    AudioSource closeImpactSource;
    Vector3 hingePoint;
    float appliedAngle;
    float current;
    float startAngle;
    float target;
    float dur = 1f;
    float t = 1f;
    bool closeImpactPending;
    bool openingPending;

    void Start()
    {
        closedRot = transform.rotation;
        if (useBoundsHinge) hingePoint = ComputeHinge(out _);
    }

    Vector3 ComputeHinge(out Bounds b)
    {
        var rs = GetComponentsInChildren<Renderer>();
        if (rs.Length == 0)
        {
            b = new Bounds(transform.position, Vector3.one);
            return transform.position;
        }

        b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);

        Vector3 p = b.center;
        if (b.size.x >= b.size.z) p.x = hingeAtMax ? b.max.x : b.min.x;
        else p.z = hingeAtMax ? b.max.z : b.min.z;
        return p;
    }

    void OnDrawGizmosSelected()
    {
        if (!useBoundsHinge) return;
        Vector3 h = Application.isPlaying ? hingePoint : ComputeHinge(out Bounds b);
        Bounds bb;
        ComputeHinge(out bb);
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(h, bb.size.magnitude * 0.04f);
        Gizmos.DrawLine(h - Vector3.up * bb.size.y, h + Vector3.up * bb.size.y);
    }

    public void Toggle()
    {
        if (openingPending || IsMoving) return;
        MoveTo(IsOpen ? 0f : openAngle, duration);
    }

    public void MoveTo(float angle, float time)
    {
        bool openingNow = Mathf.Abs(angle) > 1f && !IsOpen;
        if (openingNow && openingPending) return;

        bool prepareAnomaly = openingNow
            && openPreparationDelay > 0f
            && openingSequence
            && openingSequence.CanPrepareBeforeDoorOpens;
        if (prepareAnomaly)
        {
            openingPending = true;
            if (onOpening != null) onOpening.Invoke();
            StartCoroutine(OpenAfterPreparation(angle, time));
            return;
        }

        BeginMove(angle, time);
    }

    private IEnumerator OpenAfterPreparation(float angle, float time)
    {
        yield return new WaitForSeconds(openPreparationDelay);
        openingPending = false;
        BeginMove(angle, time);
    }

    private void BeginMove(float angle, float time)
    {
        if (creakClip && Mathf.Abs(angle - current) > 1f)
        {
            if (!audioSource)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1f;
                audioSource.minDistance = 2f;
                audioSource.maxDistance = 18f;
            }
            if (randomizePitch)
            {
                audioSource.pitch = Random.Range(0.93f, 1.07f);
            }
            audioSource.PlayOneShot(creakClip, creakVolume);
        }

        bool openingNow = Mathf.Abs(angle) > 1f && !IsOpen;
        IsOpen = Mathf.Abs(angle) > 1f;
        if (openingNow)
            onOpened.Invoke();
        startAngle = current;
        target = angle;
        closeImpactPending = closeImpactClip && Mathf.Abs(angle) <= 1f && Mathf.Abs(current) > 1f;
        dur = Mathf.Max(0.01f, time);
        t = 0f;
    }

    void Update()
    {
        if (t >= 1f) return;

        t = Mathf.Min(1f, t + Time.deltaTime / dur);
        current = Mathf.Lerp(startAngle, target, Mathf.SmoothStep(0f, 1f, t));

        if (useBoundsHinge)
        {
            transform.RotateAround(hingePoint, Vector3.up, current - appliedAngle);
            appliedAngle = current;
        }
        else
        {
            transform.rotation = rotateAroundWorldUp
                ? Quaternion.AngleAxis(current, Vector3.up) * closedRot
                : closedRot * Quaternion.Euler(0f, current, 0f);
        }

        if (t >= 1f && closeImpactPending)
        {
            closeImpactPending = false;
            PlayCloseImpact();
        }
        if (t >= 1f)
            IsOpen = Mathf.Abs(target) > 0.01f;
    }

    void PlayCloseImpact()
    {
        if (!closeImpactSource)
        {
            closeImpactSource = gameObject.AddComponent<AudioSource>();
            closeImpactSource.playOnAwake = false;
            closeImpactSource.spatialBlend = 1f;
            closeImpactSource.minDistance = 2f;
            closeImpactSource.maxDistance = 18f;
        }

        closeImpactSource.PlayOneShot(closeImpactClip, closeImpactVolume);
    }
}
