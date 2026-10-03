using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class FilmGrain : MonoBehaviour
{
    public int textureSize = 256;
    public int frameCount = 6;
    [Tooltip("Pergantian pola per detik. Makin kecil makin tenang")]
    public float fps = 8f;
    [Range(0f, 1f)] public float strength = 0.35f;
    [Tooltip("Berapa kali tekstur diulang di lebar layar. Makin besar = butiran makin halus")]
    public float tilesX = 6f;

    RawImage img;
    Texture2D[] frames;
    float timer;
    int idx;

    void Awake()
    {
        img = GetComponent<RawImage>();
        img.raycastTarget = false;
        img.color = Color.white;

        frames = new Texture2D[Mathf.Max(2, frameCount)];
        for (int i = 0; i < frames.Length; i++) frames[i] = Build();

        img.texture = frames[0];
        Shuffle();
    }

    Texture2D Build()
    {
        int n = textureSize;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Bilinear;

        var px = new Color32[n * n];
        for (int i = 0; i < px.Length; i++)
        {
            byte g = Random.value > 0.5f ? (byte)255 : (byte)0;
            float a = Mathf.Pow(Random.value, 5f) * strength;
            px[i] = new Color32(g, g, g, (byte)(a * 255f));
        }

        t.SetPixels32(px);
        t.Apply();
        return t;
    }

    void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer < 1f / fps) return;
        timer = 0f;

        idx = (idx + 1) % frames.Length;
        img.texture = frames[idx];
        Shuffle();
    }

    void Shuffle()
    {
        float tilesY = tilesX * Screen.height / Mathf.Max(1f, Screen.width);
        img.uvRect = new Rect(Random.value, Random.value, tilesX, tilesY);
    }
}