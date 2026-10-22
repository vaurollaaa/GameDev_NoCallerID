using UnityEngine;

public class DoorController : MonoBehaviour
{
    public float openAngle = 90f;   // ganti -90 kalau arahnya terbalik
    public float duration = 0.8f;   // lama buka/tutup untuk Toggle

    [Header("Audio")]
    public AudioClip creakClip;
    [Range(0f, 1f)] public float creakVolume = 1f;
    public AudioClip closeImpactClip;
    [Range(0f, 1f)] public float closeImpactVolume = 1f;
    public bool randomizePitch = true;

    public bool IsOpen { get; private set; }

    Quaternion closedRot;
    AudioSource audioSource;
    AudioSource closeImpactSource;
    float current;      // sudut sekarang
    float startAngle;
    float target;
    float dur = 1f;
    float t = 1f;       // 1 = tidak sedang bergerak
    bool closeImpactPending;

    void Start()
    {
        closedRot = transform.rotation;
    }

    public void Toggle()
    {
        MoveTo(IsOpen ? 0f : openAngle, duration);
    }

    // Gerak ke sudut tertentu (derajat dari posisi tertutup)
    public void MoveTo(float angle, float time)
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

        IsOpen = Mathf.Abs(angle) > 1f;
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
        transform.rotation = closedRot * Quaternion.Euler(0f, current, 0f);

        if (t >= 1f && closeImpactPending)
        {
            closeImpactPending = false;
            PlayCloseImpact();
        }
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