using System.Collections;
using UnityEngine;

public class ShieldEnvironment : MonoBehaviour
{
    [Header("Lampu plafon (Point Light)")]
    public Light ceilingLight;
    [Tooltip("Terang normal = Intensity lampu di Inspector. Ini pengali-nya.")]
    public float mulShield2 = 0.7f;
    public float mulShield1 = 0.35f;
    public float mulLose = 0.08f;
    public Color colorNormal = Color.white;
    public Color colorShield2 = new Color(1f, 0.9f, 0.8f);
    public Color colorShield1 = new Color(1f, 0.75f, 0.65f);
    public Color colorLose = new Color(1f, 0.4f, 0.35f);
    [Tooltip("Peluang mati total per perisai [0,1,2,3]. Hanya jalan kalau lampu punya LightFlicker")]
    public float[] blackoutChance = { 0.4f, 0.25f, 0.1f, 0f };

    [Header("Pintu")]
    public DoorController door;
    public float ajarDegrees = 12f;     // Perisai 1: terbuka sedikit

    [Header("Siluet")]
    public GameObject silhouette;
    [Tooltip("Opsional: empty object induk siluet, supaya bisa maju mendekat")]
    public Transform silhouetteRoot;
    public Transform farPoint;          // posisi samar (Perisai 2)
    public Transform nearPoint;         // posisi lebih dekat (Perisai 1 dan kalah)

    [Header("Layar meredup saat kalah (opsional)")]
    public CanvasGroup fadeScreen;      // Image hitam full-screen + CanvasGroup
    public float loseScreenAlpha = 0.85f;

    [Header("Menang (pagi)")]
    public Color morningColor = new Color(1f, 0.88f, 0.65f);   // warna lampu plafon
    public float morningMul = 1.3f;
    [Tooltip("Directional Light malam (objek 'malam'). Akan dipadamkan saat menang")]
    public Light nightLight;
    [Tooltip("Directional Light pagi (objek 'siang'). Boleh nonaktif, script yang menyalakannya")]
    public Light morningSun;
    public float morningSunIntensity = 1.2f;
    public Color morningSunColor = new Color(1f, 0.78f, 0.55f);
    [Tooltip("Opsional: material skybox pagi. Kosongkan kalau belum ada")]
    public Material morningSkybox;
    public float morningDuration = 5f;

    LightFlicker flicker;
    float normalIntensity;
    float nightBase;
    Material originalSkybox;
    bool inited;
    Coroutine routine;
    Coroutine nightRoutine;

    void Start()
    {
        Init();
        if (silhouette) silhouette.SetActive(false);        // siluet tersembunyi sejak awal
        if (morningSun) morningSun.gameObject.SetActive(false);   // matahari pagi mati sejak awal
    }

    void Init()
    {
        if (inited) return;
        inited = true;
        flicker = ceilingLight.GetComponent<LightFlicker>();
        normalIntensity = flicker ? flicker.BaseIntensity : ceilingLight.intensity;
        nightBase = nightLight ? nightLight.intensity : 0f;
        originalSkybox = RenderSettings.skybox;
    }

    float GetBase() => flicker ? flicker.BaseIntensity : ceilingLight.intensity;

    void SetBase(float v)
    {
        if (flicker) flicker.BaseIntensity = v;
        else ceilingLight.intensity = v;
    }

    // Kembalikan suasana malam (dipanggil dari SetShield)
    void RestoreNight()
    {
        if (nightRoutine != null) { StopCoroutine(nightRoutine); nightRoutine = null; }
        if (nightLight) nightLight.intensity = nightBase;
        if (morningSun) morningSun.gameObject.SetActive(false);
        if (morningSkybox && RenderSettings.skybox != originalSkybox)
        {
            RenderSettings.skybox = originalSkybox;
            DynamicGI.UpdateEnvironment();
        }
    }

    // Dipanggil saat awal game (time = 0) dan setiap perisai berubah
    public void SetShield(int shield, float time = 2f)
    {
        Init();
        RestoreNight();
        shield = Mathf.Clamp(shield, 0, 3);

        float full = door ? door.openAngle : 90f;
        float mul = 1f;
        Color col = colorNormal;
        float doorAngle = 0f;
        bool showSil = false;
        Transform silPoint = null;
        float screen = 0f;

        switch (shield)
        {
            case 3:
                break;
            case 2:
                mul = mulShield2; col = colorShield2;
                showSil = true; silPoint = farPoint;
                break;
            case 1:
                mul = mulShield1; col = colorShield1;
                doorAngle = Mathf.Sign(full) * ajarDegrees;
                showSil = true; silPoint = nearPoint;
                break;
            case 0:
                mul = mulLose; col = colorLose; doorAngle = full;
                showSil = true; silPoint = nearPoint; screen = loseScreenAlpha;
                break;
        }

        if (door) door.MoveTo(doorAngle, time);
        if (flicker && shield < blackoutChance.Length)
            flicker.blackoutChance = blackoutChance[shield];

        Vector3? silPos = null;
        if (silhouette)
        {
            if (showSil && !silhouette.activeSelf)
            {
                if (silhouetteRoot && silPoint) silhouetteRoot.position = silPoint.position;
                silhouette.SetActive(true);
            }
            else if (!showSil)
            {
                silhouette.SetActive(false);
            }
            if (showSil && silhouetteRoot && silPoint) silPos = silPoint.position;
        }

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Transition(time, mul, col, silPos, screen, -1f));
    }

    public IEnumerator PlayLose()
    {
        SetShield(0, 3f);
        yield return new WaitForSeconds(3.5f);
    }

    public IEnumerator PlayWin()
    {
        Init();
        if (silhouette) silhouette.SetActive(false);
        if (door) door.MoveTo(door.openAngle, 4f);
        if (flicker) flicker.blackoutChance = 0f;

        // matahari pagi: nyalakan objeknya, mulai dari gelap
        if (morningSun)
        {
            morningSun.gameObject.SetActive(true);
            morningSun.enabled = true;
            morningSun.color = morningSunColor;
            morningSun.intensity = 0f;
        }

        // malam dipadamkan pelan-pelan
        if (nightLight)
        {
            if (nightRoutine != null) StopCoroutine(nightRoutine);
            nightRoutine = StartCoroutine(FadeLight(nightLight, 0f, morningDuration));
        }

        // langit pagi (opsional)
        if (morningSkybox)
        {
            RenderSettings.skybox = morningSkybox;
            DynamicGI.UpdateEnvironment();
        }

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Transition(morningDuration, morningMul, morningColor, null, 0f, morningSunIntensity));
        yield return new WaitForSeconds(morningDuration + 0.5f);
    }

    IEnumerator FadeLight(Light l, float to, float time)
    {
        float from = l.intensity;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            l.intensity = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / time));
            yield return null;
        }
        l.intensity = to;
    }

    IEnumerator Transition(float time, float mul, Color col, Vector3? silPos, float screen, float sun)
    {
        float i0 = GetBase(), i1 = normalIntensity * mul;
        Color c0 = ceilingLight.color;
        Vector3 p0 = silhouetteRoot ? silhouetteRoot.position : Vector3.zero;
        float a0 = fadeScreen ? fadeScreen.alpha : 0f;
        float s0 = morningSun ? morningSun.intensity : 0f;

        void Apply(float k)
        {
            SetBase(Mathf.Lerp(i0, i1, k));
            ceilingLight.color = Color.Lerp(c0, col, k);
            if (silPos.HasValue && silhouetteRoot)
                silhouetteRoot.position = Vector3.Lerp(p0, silPos.Value, k);
            if (fadeScreen) fadeScreen.alpha = Mathf.Lerp(a0, screen, k);
            if (morningSun && sun >= 0f) morningSun.intensity = Mathf.Lerp(s0, sun, k);
        }

        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            Apply(Mathf.SmoothStep(0f, 1f, t / time));
            yield return null;
        }
        Apply(1f);
    }

    // ---------- Tes cepat dari Inspector (Play mode) ----------
    [ContextMenu("Test Shield 3")] void T3() => SetShield(3, 1f);
    [ContextMenu("Test Shield 2")] void T2() => SetShield(2, 1f);
    [ContextMenu("Test Shield 1")] void T1() => SetShield(1, 1f);
    [ContextMenu("Test Shield 0")] void T0() => SetShield(0, 2f);
    [ContextMenu("Test Menang")] void TW() => StartCoroutine(PlayWin());
}