using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Graphic))]
public class OverlayFlicker : MonoBehaviour
{
    [Header("Lampu redup sesekali")]
    [Range(0f, 0.5f)] public float dipAmount = 0.2f;
    public Vector2 intervalRange = new Vector2(4f, 9f);
    public Vector2 durationRange = new Vector2(0.25f, 0.6f);

    [Header("Napas pelan")]
    [Range(0f, 0.2f)] public float breatheAmount = 0.03f;
    public float breatheSpeed = 0.2f;

    Graphic g;
    float baseA, nextDip, dipStart, dipLen;

    void Awake()
    {
        g = GetComponent<Graphic>();
        baseA = g.color.a;
        nextDip = Time.unscaledTime + Random.Range(intervalRange.x, intervalRange.y);
    }

    void Update()
    {
        float t = Time.unscaledTime;

        if (t >= nextDip)
        {
            dipStart = t;
            dipLen = Random.Range(durationRange.x, durationRange.y);
            nextDip = t + dipLen + Random.Range(intervalRange.x, intervalRange.y);
        }

        float dip = 0f;
        if (t < dipStart + dipLen)
        {
            float k = (t - dipStart) / dipLen;
            dip = Mathf.Sin(k * Mathf.PI) * dipAmount;
        }

        float breathe = Mathf.Sin(t * breatheSpeed * Mathf.PI * 2f) * breatheAmount;

        Color c = g.color;
        c.a = Mathf.Clamp01(baseA + breathe + dip);
        g.color = c;
    }
}