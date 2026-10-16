using UnityEngine;

public class DoorController : MonoBehaviour
{
    public float openAngle = 90f;   // ganti -90 kalau arahnya terbalik
    public float duration = 0.8f;   // lama buka/tutup untuk Toggle

    public bool IsOpen { get; private set; }

    Quaternion closedRot;
    float current;      // sudut sekarang
    float startAngle;
    float target;
    float dur = 1f;
    float t = 1f;       // 1 = tidak sedang bergerak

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
        IsOpen = Mathf.Abs(angle) > 1f;
        startAngle = current;
        target = angle;
        dur = Mathf.Max(0.01f, time);
        t = 0f;
    }

    void Update()
    {
        if (t >= 1f) return;

        t = Mathf.Min(1f, t + Time.deltaTime / dur);
        current = Mathf.Lerp(startAngle, target, Mathf.SmoothStep(0f, 1f, t));
        transform.rotation = closedRot * Quaternion.Euler(0f, current, 0f);
    }
}