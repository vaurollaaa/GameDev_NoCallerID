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

    [Header("Suasana mencekam: ambient dan kabut")]
    public bool useDreadAtmosphere = true;
    [Tooltip("Perisai 2: sedikit kemerahan")]
    public Color ambientShield2 = new Color(0.16f, 0.10f, 0.14f);
    public Color fogColorShield2 = new Color(0.08f, 0.03f, 0.04f);
    public float fogDensityShield2 = 0.035f;
    [Tooltip("Perisai 1: merah gelap")]
    public Color ambientShield1 = new Color(0.30f, 0.06f, 0.05f);
    public Color fogColorShield1 = new Color(0.20f, 0.02f, 0.02f);
    public float fogDensityShield1 = 0.045f;
    [Tooltip("Kalah / jumpscare: merah pekat")]
    public Color ambientLose = new Color(0.45f, 0.03f, 0.03f);
    public Color fogColorLose = new Color(0.30f, 0.0f, 0.0f);
    public float fogDensityLose = 0.06f;

    [Header("Pintu")]
    public DoorController door;
    public float ajarDegrees = 12f;     // Perisai 1: terbuka sedikit
    public float doorLoseDuration = 0.2f;   // lama pintu terbuka saat game over

    [Header("Audio horor")]
    public AudioClip lowHorrorDrone;
    public AudioClip heartbeat;
    public AudioClip loseSting;
    [Range(0f, 1f)] public float droneVolume = 0.22f;
    [Range(0f, 1f)] public float heartbeatVolume = 1f;
    [Range(0f, 1f)] public float loseStingVolume = 1f;
    [Header("Suara anomali (bunyi terus sejak perisai 2)")]
    public AudioClip anomalyLoop;
    [Range(0f, 1f)] public float anomalyVolume = 0.2f;        // perisai 2
    [Range(0f, 1f)] public float anomalyVolumeShield1 = 0.35f; // perisai 1 dan kalah
    public float anomalyFadeTime = 3f;
    public float jumpscareApproachDuration = 0.45f;
    public float jumpscareDistance = 0.65f;

    [Header("Siluet")]
    public bool showShieldSilhouette;
    public GameObject silhouette;
    [Tooltip("Opsional: empty object induk siluet, supaya bisa maju mendekat")]
    public Transform silhouetteRoot;
    public Transform farPoint;          // posisi samar (Perisai 2)
    public Transform nearPoint;         // posisi lebih dekat (Perisai 1 dan kalah)

    [Header("Lampu siluet (anomali)")]
    [Tooltip("Lampu di dalam Silhouette. Kosongkan = dicari otomatis di anak object Silhouette")]
    public Light silhouetteLight;
    [Tooltip("Warna lampu siluet saat jauh (Perisai 2 dan 1). Kosongkan alpha tidak perlu; pakai warna apa saja")]
    public Color silhouetteColorNormal = Color.white;
    [Tooltip("Warna lampu siluet saat kalah / jumpscare")]
    public Color silhouetteColorLose = new Color(1f, 0.1f, 0.1f);
    [Tooltip("Pengali intensitas lampu siluet saat kalah (1 = sama seperti di Inspector)")]
    public float silhouetteLoseIntensityMul = 0.5f;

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
    [Tooltip("Dipakai hanya kalau Morning Sun kosong: script membuat matahari pagi otomatis dengan arah ini (X = tinggi matahari, Y = arah sinar)")]
    public Vector3 autoSunRotation = new Vector3(25f, -40f, 0f);
    [Tooltip("Opsional: material skybox pagi. Kosongkan kalau belum ada")]
    public Material morningSkybox;
    public float morningDuration = 5f;
    [Tooltip("Lama pintu membuka saat menang (detik). Samakan dengan panjang suara derit pintu supaya gerakan dan suara pas")]
    public float winDoorOpenTime = 1.2f;

    [Header("Audio menang (pagi)")]
    [Tooltip("Loop suasana pagi (burung, kota bangun). Naik pelan saat menang")]
    public AudioClip winAmbience;
    [Tooltip("Sekali putar saat anomali hilang dan pintu terbuka (nada lega)")]
    public AudioClip winSting;
    [Range(0f, 1f)] public float winAmbienceVolume = 0.3f;
    [Range(0f, 1f)] public float winStingVolume = 0.8f;
    public float winAmbienceFadeIn = 4f;
    [Tooltip("Suara horor (drone, detak jantung, anomali) menurun pelan selama ini, bukan mati mendadak")]
    public float horrorFadeOutTime = 1.5f;

    [Header("Menang: ambient dan kabut")]
    public Color morningAmbient = new Color(0.72f, 0.58f, 0.48f);
    public Color morningFogColor = new Color(1f, 0.85f, 0.66f);
    public float morningFogDensity = 0.003f;

    LightFlicker flicker;
    float normalIntensity;
    float silhouetteNormalIntensity = 1f;
    float nightBase;
    Material originalSkybox;
    Color originalAmbient;
    Color originalFogColor;
    float originalFogDensity;
    bool inited;
    Coroutine routine;
    Coroutine nightRoutine;
    Coroutine envRoutine;
    AudioSource droneSource;
    AudioSource heartbeatSource;
    AudioSource loseStingSource;
    AudioSource anomalySource;
    AudioSource winAmbienceSource;
    AudioSource winStingSource;

    public bool IsMusicSource(AudioSource source) => source == winAmbienceSource;

    void Start()
    {
        Init();
        if (silhouette) silhouette.SetActive(false);        // siluet tersembunyi sejak awal
        if (morningSun) morningSun.gameObject.SetActive(false);   // matahari pagi mati sejak awal

        bool menuBackdrop = FindAnyObjectByType<MainMenu>() != null;
        if (!menuBackdrop && GameState.Shield > 0 && GameState.Shield < GameState.MaxShield)
            SetShield(GameState.Shield, 0f);
    }

    void Init()
    {
        if (inited) return;
        inited = true;

        // simpan suasana malam asli (langit, ambient, kabut)
        originalSkybox = RenderSettings.skybox;
        originalAmbient = RenderSettings.ambientLight;
        originalFogColor = RenderSettings.fogColor;
        originalFogDensity = RenderSettings.fogDensity;

        // lampu siluet: cari otomatis kalau belum diisi, simpan intensitas aslinya
        if (!silhouetteLight && silhouette)
            silhouetteLight = silhouette.GetComponentInChildren<Light>(true);
        if (silhouetteLight)
            silhouetteNormalIntensity = silhouetteLight.intensity;

        // matahari pagi: kalau slot kosong, buat Directional Light otomatis
        if (!morningSun)
        {
            GameObject sunObj = new GameObject("Siang (auto)");
            sunObj.transform.rotation = Quaternion.Euler(autoSunRotation);
            morningSun = sunObj.AddComponent<Light>();
            morningSun.type = LightType.Directional;
            morningSun.color = morningSunColor;
            morningSun.intensity = 0f;
            morningSun.shadows = LightShadows.Soft;
            sunObj.SetActive(false);
        }

        if (!ceilingLight)
        {
            Debug.LogWarning("ShieldEnvironment requires a ceilingLight reference.");
            return;
        }

        flicker = ceilingLight.GetComponent<LightFlicker>();
        normalIntensity = flicker ? flicker.BaseIntensity : ceilingLight.intensity;
        nightBase = nightLight ? nightLight.intensity : 0f;
    }

    float GetBase() => flicker ? flicker.BaseIntensity : ceilingLight.intensity;

    void SetBase(float v)
    {
        if (!ceilingLight) return;
        if (flicker) flicker.BaseIntensity = v;
        else ceilingLight.intensity = v;
    }

    // Kembalikan lampu malam dan langit. Ambient dan kabut TIDAK di-snap di sini,
    // karena SetShield menggesernya halus ke target yang baru.
    void RestoreNight()
    {
        if (nightRoutine != null) { StopCoroutine(nightRoutine); nightRoutine = null; }
        if (envRoutine != null) { StopCoroutine(envRoutine); envRoutine = null; }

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
        SetHorrorAudio(shield);

        float full = door ? door.openAngle : 90f;
        float mul = 1f;
        Color col = colorNormal;
        float doorAngle = 0f;
        bool showSil = false;
        Transform silPoint = null;
        float screen = 0f;

        // target ambient dan kabut (default: suasana malam asli)
        Color ambientTarget = originalAmbient;
        Color fogTarget = originalFogColor;
        float fogDensityTarget = originalFogDensity;

        switch (shield)
        {
            case 3:
                break;
            case 2:
                mul = mulShield2; col = colorShield2;
                showSil = showShieldSilhouette; silPoint = farPoint;
                if (useDreadAtmosphere)
                {
                    ambientTarget = ambientShield2;
                    fogTarget = fogColorShield2;
                    fogDensityTarget = fogDensityShield2;
                }
                break;
            case 1:
                mul = mulShield1; col = colorShield1;
                doorAngle = Mathf.Sign(full) * ajarDegrees;
                showSil = showShieldSilhouette; silPoint = nearPoint;
                if (useDreadAtmosphere)
                {
                    ambientTarget = ambientShield1;
                    fogTarget = fogColorShield1;
                    fogDensityTarget = fogDensityShield1;
                }
                break;
            case 0:
                mul = mulLose; col = colorLose; doorAngle = full;
                showSil = true; silPoint = nearPoint; screen = loseScreenAlpha;
                if (useDreadAtmosphere)
                {
                    ambientTarget = ambientLose;
                    fogTarget = fogColorLose;
                    fogDensityTarget = fogDensityLose;
                }
                break;
        }

        // warna dan intensitas lampu siluet: putih saat jauh, merah saat kalah
        bool lose = shield == 0;
        Color silCol = lose ? silhouetteColorLose : silhouetteColorNormal;
        float silInt = silhouetteNormalIntensity * (lose ? silhouetteLoseIntensityMul : 1f);

        envRoutine = StartCoroutine(FadeEnvironmentTo(ambientTarget, fogTarget, fogDensityTarget, time));

        if (door) door.MoveTo(doorAngle, shield == 0 ? doorLoseDuration : time);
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
            if (showSil && silhouetteRoot && silPoint && shield > 0)
                silPos = silPoint.position;
        }

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Transition(time, mul, col, silPos, screen, -1f, silCol, silInt));
    }

    public void SetHorrorAudio(int shield)
    {
        StopWinAudio();   // game baru dimulai: matikan suara pagi dari menang sebelumnya
        bool tense = shield <= 1;
        bool heartbeatTense = shield <= 1;
        if (lowHorrorDrone)
        {
            if (!droneSource)
            {
                droneSource = gameObject.AddComponent<AudioSource>();
                droneSource.playOnAwake = false;
                droneSource.spatialBlend = 0f;
                droneSource.loop = true;
                droneSource.clip = lowHorrorDrone;
                droneSource.volume = droneVolume;
            }
            if (tense && !droneSource.isPlaying) droneSource.Play();
            else if (!tense && droneSource.isPlaying) droneSource.Stop();
        }

        if (heartbeat)
        {
            if (!heartbeatSource)
            {
                heartbeatSource = gameObject.AddComponent<AudioSource>();
                heartbeatSource.playOnAwake = false;
                heartbeatSource.spatialBlend = 0f;
                heartbeatSource.priority = 0;
                heartbeatSource.loop = true;
            }
            heartbeatSource.clip = heartbeat;
            heartbeatSource.volume = heartbeatVolume;
            heartbeatSource.ignoreListenerPause = true;

            if (heartbeatTense && !heartbeatSource.isPlaying) heartbeatSource.Play();
            else if (!heartbeatTense && heartbeatSource.isPlaying) heartbeatSource.Stop();
        }

        // Suara anomali: mulai di perisai 2, tidak berhenti sampai menang
        if (anomalyLoop)
        {
            if (!anomalySource)
            {
                anomalySource = gameObject.AddComponent<AudioSource>();
                anomalySource.playOnAwake = false;
                anomalySource.spatialBlend = 0f;
                anomalySource.loop = true;
                anomalySource.clip = anomalyLoop;
                anomalySource.ignoreListenerPause = true;
            }

            bool anomalyHere = shield <= 2;   // perisai 2, 1, 0
            float targetVol = shield <= 1 ? anomalyVolumeShield1 : anomalyVolume;

            if (anomalyHere && !anomalySource.isPlaying)
            {
                anomalySource.volume = 0f;
                anomalySource.Play();
                StartFade(targetVol, anomalyFadeTime);
            }
            else if (anomalyHere)
            {
                StartFade(targetVol, 1.5f);   // sudah bunyi: naik pelan ke volume baru
            }
            else if (!anomalyHere && anomalySource.isPlaying)
            {
                anomalySource.Stop();
            }
        }
    }

    Coroutine anomalyFade;

    void StartFade(float target, float time)
    {
        if (anomalyFade != null) StopCoroutine(anomalyFade);
        anomalyFade = StartCoroutine(FadeAnomaly(target, time));
    }

    IEnumerator FadeAnomaly(float target, float time)
    {
        float from = anomalySource.volume;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            if (!anomalySource || !anomalySource.isPlaying) yield break;
            anomalySource.volume = Mathf.Lerp(from, target, t / time);
            yield return null;
        }
        if (anomalySource) anomalySource.volume = target;
    }

    public IEnumerator PlayLose()
    {
        SetShield(0, jumpscareApproachDuration);
        if (droneSource && droneSource.isPlaying) droneSource.Stop();
        if (heartbeatSource && heartbeatSource.isPlaying) heartbeatSource.Stop();
        if (loseSting)
        {
            if (!loseStingSource)
            {
                loseStingSource = gameObject.AddComponent<AudioSource>();
                loseStingSource.playOnAwake = false;
                loseStingSource.spatialBlend = 0f;
                loseStingSource.priority = 0;
            }
            loseStingSource.PlayOneShot(loseSting, loseStingVolume);
        }

        yield return StartCoroutine(ApproachCamera());
        yield return new WaitForSeconds(2.5f);
    }

    IEnumerator ApproachCamera()
    {
        Camera scareCamera = Camera.main;
        if (!silhouette || !silhouetteRoot || !scareCamera) yield break;

        Vector3 start = silhouetteRoot.position;
        Vector3 direction = start - scareCamera.transform.position;
        direction.y = 0f;
        float startDistance = direction.magnitude;
        if (startDistance <= 0.01f) yield break;

        direction /= startDistance;
        float endDistance = Mathf.Min(jumpscareDistance, startDistance * 0.3f);
        Vector3 end = scareCamera.transform.position + direction * endDistance;
        end.y = start.y;

        float elapsed = 0f;
        while (elapsed < jumpscareApproachDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / jumpscareApproachDuration);
            float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);
            silhouetteRoot.position = Vector3.Lerp(start, end, easedProgress);
            yield return null;
        }

        silhouetteRoot.position = end;
    }

    public IEnumerator PlayWin()
    {
        Init();
        StartCoroutine(FadeOutHorrorAudio(horrorFadeOutTime));   // suara horor menurun pelan
        PlayWinAudio();                                          // sting lega + ambience pagi
        if (silhouette) silhouette.SetActive(false);
        if (door) door.MoveTo(door.openAngle, winDoorOpenTime);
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

        // ambient dan kabut berubah pelan-pelan ke suasana pagi
        if (envRoutine != null) StopCoroutine(envRoutine);
        envRoutine = StartCoroutine(FadeEnvironmentTo(morningAmbient, morningFogColor, morningFogDensity, morningDuration));

        // langit pagi (opsional)
        if (morningSkybox)
        {
            RenderSettings.skybox = morningSkybox;
            DynamicGI.UpdateEnvironment();
        }

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Transition(morningDuration, morningMul, morningColor, null, 0f, morningSunIntensity,
            silhouetteColorNormal, silhouetteNormalIntensity));
        yield return new WaitForSeconds(morningDuration + 0.5f);
    }

    // ---------- Audio menang ----------
    void PlayWinAudio()
    {
        if (winSting)
        {
            if (!winStingSource)
            {
                winStingSource = gameObject.AddComponent<AudioSource>();
                winStingSource.playOnAwake = false;
                winStingSource.spatialBlend = 0f;
                winStingSource.ignoreListenerPause = true;
            }
            winStingSource.PlayOneShot(winSting, winStingVolume);
        }

        if (winAmbience)
        {
            if (!winAmbienceSource)
            {
                winAmbienceSource = gameObject.AddComponent<AudioSource>();
                winAmbienceSource.playOnAwake = false;
                winAmbienceSource.spatialBlend = 0f;
                winAmbienceSource.loop = true;
                winAmbienceSource.ignoreListenerPause = true;
            }
            winAmbienceSource.clip = winAmbience;
            winAmbienceSource.volume = 0f;
            winAmbienceSource.Play();
            StartCoroutine(FadeSource(winAmbienceSource, winAmbienceVolume, winAmbienceFadeIn));
        }
    }

    void StopWinAudio()
    {
        if (winAmbienceSource && winAmbienceSource.isPlaying) winAmbienceSource.Stop();
    }

    IEnumerator FadeSource(AudioSource s, float target, float time)
    {
        float from = s.volume;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            if (!s || !s.isPlaying) yield break;
            s.volume = Mathf.Lerp(from, target, t / time);
            yield return null;
        }
        if (s) s.volume = target;
    }

    // Suara horor menurun pelan lalu berhenti, supaya tidak mati mendadak saat menang
    IEnumerator FadeOutHorrorAudio(float time)
    {
        if (anomalyFade != null) { StopCoroutine(anomalyFade); anomalyFade = null; }

        float d0 = droneSource ? droneSource.volume : 0f;
        float h0 = heartbeatSource ? heartbeatSource.volume : 0f;
        float a0 = anomalySource ? anomalySource.volume : 0f;

        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float k = t / time;
            if (droneSource && droneSource.isPlaying) droneSource.volume = Mathf.Lerp(d0, 0f, k);
            if (heartbeatSource && heartbeatSource.isPlaying) heartbeatSource.volume = Mathf.Lerp(h0, 0f, k);
            if (anomalySource && anomalySource.isPlaying) anomalySource.volume = Mathf.Lerp(a0, 0f, k);
            yield return null;
        }

        if (droneSource) { droneSource.Stop(); droneSource.volume = droneVolume; }
        if (heartbeatSource) { heartbeatSource.Stop(); heartbeatSource.volume = heartbeatVolume; }
        if (anomalySource) anomalySource.Stop();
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

    // Geser ambient dan kabut dari nilai sekarang ke target (time <= 0 berarti langsung)
    IEnumerator FadeEnvironmentTo(Color ambient, Color fogColor, float fogDensity, float time)
    {
        Color a0 = RenderSettings.ambientLight;
        Color f0 = RenderSettings.fogColor;
        float d0 = RenderSettings.fogDensity;

        if (time > 0f)
        {
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / time);
                RenderSettings.ambientLight = Color.Lerp(a0, ambient, k);
                RenderSettings.fogColor = Color.Lerp(f0, fogColor, k);
                RenderSettings.fogDensity = Mathf.Lerp(d0, fogDensity, k);
                yield return null;
            }
        }

        RenderSettings.ambientLight = ambient;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
    }

    IEnumerator Transition(float time, float mul, Color col, Vector3? silPos, float screen, float sun,
                           Color silCol, float silIntensity)
    {
        if (!ceilingLight)
        {
            yield break;
        }

        float i0 = GetBase(), i1 = normalIntensity * mul;
        Color c0 = ceilingLight.color;
        Vector3 p0 = silhouetteRoot ? silhouetteRoot.position : Vector3.zero;
        float a0 = fadeScreen ? fadeScreen.alpha : 0f;
        float s0 = morningSun ? morningSun.intensity : 0f;
        Color sc0 = silhouetteLight ? silhouetteLight.color : silCol;
        float si0 = silhouetteLight ? silhouetteLight.intensity : silIntensity;

        void Apply(float k)
        {
            SetBase(Mathf.Lerp(i0, i1, k));
            ceilingLight.color = Color.Lerp(c0, col, k);
            if (silPos.HasValue && silhouetteRoot)
                silhouetteRoot.position = Vector3.Lerp(p0, silPos.Value, k);
            if (fadeScreen) fadeScreen.alpha = Mathf.Lerp(a0, screen, k);
            if (morningSun && sun >= 0f) morningSun.intensity = Mathf.Lerp(s0, sun, k);
            if (silhouetteLight)
            {
                silhouetteLight.color = Color.Lerp(sc0, silCol, k);
                silhouetteLight.intensity = Mathf.Lerp(si0, silIntensity, k);
            }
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