using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class FogLayer : MonoBehaviour
{
    [Header("Bentuk kabut")]
    public int textureSize = 256;
    [Tooltip("Makin besar = gumpalan makin kecil dan rapat")]
    public float frequency = 3f;
    [Range(1, 5)] public int octaves = 3;
    [Range(0f, 1f)] public float threshold = 0.35f;
    public float contrast = 2.5f;
    public int seed = 1;

    [Header("Gerak")]
    public Vector2 scrollSpeed = new Vector2(0.006f, 0.002f);
    public Vector2 tiling = new Vector2(1.5f, 1f);

    [Header("Napas (kepekatan naik turun pelan)")]
    [Range(0f, 1f)] public float breatheAmount = 0.2f;
    public float breatheSpeed = 0.25f;

    RawImage img;
    Rect uv;
    float baseAlpha;

    void Awake()
    {
        img = GetComponent<RawImage>();
        img.raycastTarget = false;
        baseAlpha = img.color.a;
        img.texture = BuildTexture();
        uv = new Rect(0f, 0f, tiling.x, tiling.y);
        img.uvRect = uv;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        uv.x = Mathf.Repeat(uv.x + scrollSpeed.x * dt, 1f);
        uv.y = Mathf.Repeat(uv.y + scrollSpeed.y * dt, 1f);
        uv.width = tiling.x;
        uv.height = tiling.y;
        img.uvRect = uv;

        float k = 1f + Mathf.Sin(Time.unscaledTime * breatheSpeed * Mathf.PI * 2f) * breatheAmount;
        Color c = img.color;
        c.a = Mathf.Clamp01(baseAlpha * k);
        img.color = c;
    }

    Texture2D BuildTexture()
    {
        int n = textureSize;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Bilinear;

        var px = new Color32[n * n];
        float off = 100f + seed * 37.13f;

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float v = 0f, amp = 1f, total = 0f, f = frequency;
                for (int o = 0; o < octaves; o++)
                {
                    v += TileNoise(x, y, n, f, off + o * 11.7f) * amp;
                    total += amp;
                    amp *= 0.5f;
                    f *= 2f;
                }
                v /= total;
                float a = Mathf.Clamp01((v - threshold) * contrast);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }

        t.SetPixels32(px);
        t.Apply();
        return t;
    }

    // Noise yang menyambung mulus di tepi, supaya bisa digulir tanpa garis sambungan
    static float TileNoise(int x, int y, int n, float freq, float off)
    {
        float s = freq / n;
        float fx = x, fy = y;
        float a = Mathf.PerlinNoise(off + fx * s, off + fy * s);
        float b = Mathf.PerlinNoise(off + (fx - n) * s, off + fy * s);
        float c = Mathf.PerlinNoise(off + (fx - n) * s, off + (fy - n) * s);
        float d = Mathf.PerlinNoise(off + fx * s, off + (fy - n) * s);
        float u = fx / n, w = fy / n;
        return a * (1 - u) * (1 - w) + b * u * (1 - w) + c * u * w + d * (1 - u) * w;
    }
}