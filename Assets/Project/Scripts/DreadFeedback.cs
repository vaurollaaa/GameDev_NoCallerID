using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Umpan balik singkat tiap pilihan: salah = vignette merah + guncangan + detak, benar = napas lega.
public class DreadFeedback : MonoBehaviour
{
    const int VignetteSize = 128;
    const int OverlaySortingOrder = 400;

    static readonly Color BadColor = new Color(0.55f, 0.02f, 0.03f, 1f);
    static readonly Color GoodColor = new Color(0.75f, 0.9f, 0.85f, 1f);

    public float badPeakAlpha = 0.85f;
    public float badDuration = 1.1f;
    public float goodPeakAlpha = 0.22f;
    public float goodDuration = 0.9f;
    public float shakeDuration = 0.35f;
    public float shakeAngle = 1.6f;

    RawImage overlay;
    AudioSource thumpSource;
    Coroutine pulseRoutine;

    void Awake()
    {
        BuildOverlay();
        thumpSource = gameObject.AddComponent<AudioSource>();
        thumpSource.playOnAwake = false;
        thumpSource.spatialBlend = 0f;
    }

    public void Bad(Camera cam, AudioClip thump)
    {
        Pulse(BadColor, badPeakAlpha, badDuration);
        if (cam) StartCoroutine(Shake(cam.transform));
        if (thump) thumpSource.PlayOneShot(thump, 1f);
    }

    public void Good() => Pulse(GoodColor, goodPeakAlpha, goodDuration);

    void Pulse(Color color, float peak, float duration)
    {
        if (pulseRoutine != null) StopCoroutine(pulseRoutine);
        pulseRoutine = StartCoroutine(PulseRoutine(color, peak, duration));
    }

    IEnumerator PulseRoutine(Color color, float peak, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = t / duration;
            float attack = Mathf.Clamp01(k / 0.15f);
            float decay = 1f - Mathf.SmoothStep(0f, 1f, (k - 0.15f) / 0.85f);
            color.a = peak * (k < 0.15f ? attack : decay);
            overlay.color = color;
            yield return null;
        }
        color.a = 0f;
        overlay.color = color;
    }

    IEnumerator Shake(Transform target)
    {
        Quaternion rest = target.localRotation;
        for (float t = 0f; t < shakeDuration; t += Time.unscaledDeltaTime)
        {
            float strength = shakeAngle * (1f - t / shakeDuration);
            float x = (Mathf.PerlinNoise(t * 40f, 0f) - 0.5f) * 2f * strength;
            float y = (Mathf.PerlinNoise(0f, t * 40f) - 0.5f) * 2f * strength;
            target.localRotation = rest * Quaternion.Euler(x, y, 0f);
            yield return null;
        }
        target.localRotation = rest;
    }

    void BuildOverlay()
    {
        var canvasObject = new GameObject("DreadFeedbackCanvas", typeof(Canvas));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = OverlaySortingOrder;

        var imageObject = new GameObject("DreadVignette", typeof(RectTransform), typeof(RawImage));
        imageObject.transform.SetParent(canvasObject.transform, false);
        RectTransform rect = (RectTransform)imageObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        overlay = imageObject.GetComponent<RawImage>();
        overlay.raycastTarget = false;
        overlay.texture = BuildVignetteTexture();
        overlay.color = Color.clear;
    }

    static Texture2D BuildVignetteTexture()
    {
        int n = VignetteSize;
        var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = x / (n - 1f) * 2f - 1f;
                float dy = y / (n - 1f) * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.4142f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, d));
                pixels[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}
