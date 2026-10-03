using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class VignetteOverlay : MonoBehaviour
{
    public int textureSize = 256;
    [Range(0f, 1.5f)] public float innerRadius = 0.3f;
    [Range(0f, 2f)] public float outerRadius = 0.9f;
    [Range(0f, 1f)] public float strength = 0.9f;

    void Awake()
    {
        var img = GetComponent<RawImage>();
        img.raycastTarget = false;

        int n = textureSize;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;

        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = x / (n - 1f) * 2f - 1f;
                float dy = y / (n - 1f) * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.4142f; // 0 = tengah, 1 = pojok
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(innerRadius, outerRadius, d)) * strength;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }

        t.SetPixels32(px);
        t.Apply();
        img.texture = t;
    }
}