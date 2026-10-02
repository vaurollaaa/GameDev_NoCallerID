using UnityEngine;

public class DoorController : MonoBehaviour
{
    public float openAngle = 90f;   // ganti -90 kalau arahnya terbalik
    public float duration = 0.8f;   // lama buka/tutup (detik)

    public bool IsOpen { get; private set; }

    Quaternion closedRot;
    Quaternion openRot;
    float t;          // 0 = tertutup, 1 = terbuka
    float target;

    void Start()
    {
        closedRot = transform.rotation;
        openRot = closedRot * Quaternion.Euler(0f, openAngle, 0f);
    }

    public void Toggle()
    {
        IsOpen = !IsOpen;
        target = IsOpen ? 1f : 0f;
    }

    void Update()
    {
        if (Mathf.Approximately(t, target)) return;

        t = Mathf.MoveTowards(t, target, Time.deltaTime / duration);
        float eased = Mathf.SmoothStep(0f, 1f, t);   // pelan-cepat-pelan
        transform.rotation = Quaternion.Slerp(closedRot, openRot, eased);
    }
}