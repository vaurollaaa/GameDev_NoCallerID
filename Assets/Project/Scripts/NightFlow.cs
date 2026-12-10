using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class NightFlow : MonoBehaviour
{
    public static NightFlow Instance;

    [Header("Referensi Scene")]
    public MaleChara player;
    public ChairInteract chair;
    public DoorController entranceDoor;
    public LightSwitch ceilingSwitch;
    public CCTVSystem cctv;

    [Header("Debug (hapus sebelum kumpul)")]
    public int debugStartNight = 0;

    [Header("Anomali CCTV")]
    public GameObject entityCctv;
    [HideInInspector] public GameObject entityCctvPrefab;
    public float night2DistanceFirst = 18f;
    public float night2DistanceRevisit = 13f;
    public float night3DistanceFirst = 18f;
    public float night3DistanceRevisit = 9f;
    public float night3DistanceClose = 3.5f;

    [Header("Posisi Manual Anomali (kosong = pakai jarak otomatis)")]
    public Transform night2SpotFirst;
    public Transform night2SpotRevisit;
    public Transform night3SpotFirst;
    public Transform night3SpotRevisit;
    public Transform night3SpotClose;

    [Header("Font (kosong = ikut HUDManager)")]
    public TMP_FontAsset titleFont;
    public TMP_FontAsset bodyFont;

    [Header("Judul Malam")]
    public float[] nightClockHour = { 22f, 23f, 24f };
    public float introBlackHold = 1.2f;
    public float titleFadeIn = 0.8f;
    public float titleHold = 2.2f;
    public float titleFadeOut = 0.8f;
    public float screenFade = 1f;

    [Header("Night 2 - Lampu Padam")]
    public float blackoutDelay = 3f;
    [Tooltip("Titik bayangan di luar jendela (Empty GameObject)")]
    public Transform windowFigurePoint;

    [Header("Kabut")]
    [HideInInspector] public HorrorFog fog;
    public HorrorFog fogPrefab;

    [Header("Audio (opsional)")]
    public AudioClip nightStartClip;
    public AudioClip pcNotifyClip;
    public AudioClip blackoutClip;
    public AudioClip fallClip;
    public AudioClip knockClip;
    public AudioClip jumpscareClip;
    [Range(0f, 1f)] public float sfxVolume = 0.9f;

    static readonly Color Ivory = new Color(0.93f, 0.91f, 0.86f, 1f);
    static readonly Color Muted = new Color(0.62f, 0.64f, 0.68f, 1f);
    static readonly Color Accent = new Color(0.62f, 0.16f, 0.2f, 1f);
    static readonly Color Gold = new Color(0.86f, 0.77f, 0.57f, 1f);

    [Header("UI (dibuat lewat klik kanan komponen > Build UI Preview)")]
    public GameObject canvasObj;
    public Image blackImage;
    public GameObject titleObj;
    public TMP_Text titleText;
    public TMP_Text subText;
    [Tooltip("Tidak dipakai lagi (kartu hasil pindah ke ResultScene). Kalau masih ada di scene, otomatis disembunyikan")]
    public GameObject cardObj;
    public GameObject bannerObj;
    public TMP_Text bannerTitle;
    public TMP_Text bannerBody;

    GameObject blackObj;
    CanvasGroup titleGroup;
    RectTransform titleRect;
    CanvasGroup bannerGroup;
    RectTransform bannerRect;
    Vector2 bannerBase = new Vector2(0f, -40f);
    Coroutine bannerRoutine;
    bool uiReady;
    bool busy;
    bool titleLive;
    int titleNight = 1;
    System.Func<string> bannerTitleProvider;
    System.Func<string> bannerBodyProvider;
    CctvAnomalyDirector director;
    AudioClip staticCue;

    public bool Busy => busy;

    AudioSource sfx;
    bool doorOpenedSeen;
    readonly HashSet<int> seen = new HashSet<int>();

    public static string T(string id, string en) => Loc.Language == Loc.English ? en : id;

    void Awake()
    {
        Instance = this;

        if (SceneManager.sceneCount > 1) { enabled = false; return; }

#if UNITY_EDITOR
        if (debugStartNight > 1 && GameState.Night == 1 && !GameState.ResumeNextNight && !GameState.WakeAtDesk)
        {
            int guard = 0;
            while (GameState.Night < debugStartNight && guard++ < 5) GameState.NextNight();
            GameState.ResumeNextNight = true;
        }
#endif

        if (HasSceneUI()) EnsureOverlay(0f);
    }

    void Start()
    {
        ResultData.GameSceneName = gameObject.scene.name;
        if (HUDManager.Instance) HUDManager.Instance.gameSceneName = gameObject.scene.name;
        Loc.Changed += OnLanguageChanged;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;
        staticCue = CreateStaticCue();

        if (!cctv) cctv = FindAnyObjectByType<CCTVSystem>();
        if (!player) player = FindAnyObjectByType<MaleChara>();
        if (cctv)
        {
            cctv.FeedChanged += OnFeedChanged;
            cctv.Closed += OnCctvClosed;
        }

        if (!fog && fogPrefab)
            fog = Instantiate(fogPrefab, fogPrefab.transform.position, fogPrefab.transform.rotation);

        GameObject entitySource = entityCctv ? entityCctv : entityCctvPrefab;
        if (entitySource && !entitySource.scene.IsValid())
        {
            entityCctv = Instantiate(entitySource);
            entityCctv.name = "entity_cctv_runtime";
            entityCctv.SetActive(false);
        }
        DebugEntity("Start");
        RaiseObjectiveBar();

        director = gameObject.AddComponent<CctvAnomalyDirector>();
        director.Init(this, cctv);

        if (GameState.WakeAtDesk) return;

        EnsureOverlay(0f);
        blackImage.color = new Color(0f, 0f, 0f, 1f);

        if (GameState.ResumeNextNight)
        {
            GameState.ResumeNextNight = false;
            StartCoroutine(ResumeNightIntro());
            return;
        }
        StartCoroutine(Night1Intro());
    }

    void OnLanguageChanged()
    {
        if (!uiReady) return;
        if (titleLive) ApplyTitleTexts();
        if (bannerObj && bannerObj.activeSelf && bannerTitleProvider != null)
        {
            bannerTitle.text = bannerTitleProvider();
            bannerBody.text = bannerBodyProvider();
        }
    }

    void OnDestroy()
    {
        Loc.Changed -= OnLanguageChanged;
        if (cctv)
        {
            cctv.FeedChanged -= OnFeedChanged;
            cctv.Closed -= OnCctvClosed;
        }
        if (staticCue) Destroy(staticCue);
    }

    IEnumerator Night1Intro()
    {
        if (GameState.Night == 1 && fog) fog.StartFog();
        if (player) player.enabled = false;
        yield return new WaitForSeconds(introBlackHold);
        yield return StartCoroutine(TitleCard(1));
        yield return StartCoroutine(Fade(1f, 0f, screenFade));
        if (player) player.enabled = true;

        doorOpenedSeen = false;
        ObjectiveBar.Set(() => Loc.T("ark.obj.enter"));
        while (!PlayerInside())
        {
            TrackDoor();
            yield return null;
        }

        if (!chair)
        {
            Debug.LogError("NightFlow requires a ChairInteract to show the kiosk preparation objective.", this);
            yield break;
        }

        TrackDoor();
        chair.sitGate = PrepDone;
        string previousPrepText = null;
        while (!chair.IsSitting)
        {
            TrackDoor();
            string prepText = PrepText();
            if (prepText != previousPrepText)
            {
                ObjectiveBar.Set(() => PrepText());
                previousPrepText = prepText;
            }
            yield return null;
        }
        ObjectiveBar.Hide();
    }

    IEnumerator ResumeNightIntro()
    {
        busy = true;
        if (player) player.enabled = false;
        GameState.MarkNightStartOnce();
        yield return null;

        if (entranceDoor) entranceDoor.MoveTo(0f, 0.01f);
        if (ceilingSwitch) ceilingSwitch.SetOn(true);

        ResetCctvTracking();

        yield return StartCoroutine(TitleCard(GameState.Night));

        if (HUDManager.Instance) HUDManager.Instance.ShowSeated();
        if (player) player.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        yield return StartCoroutine(Fade(1f, 0f, screenFade));
        busy = false;
    }

    void TrackDoor()
    {
        if (entranceDoor && entranceDoor.IsOpen) doorOpenedSeen = true;
    }

    bool PlayerInside() => doorOpenedSeen;

    bool DoorClosed() => doorOpenedSeen && entranceDoor && !entranceDoor.IsOpen;
    bool LightOn() => ceilingSwitch && ceilingSwitch.IsOn;
    bool PrepDone() => DoorClosed() && LightOn();

    static string Check(bool ok, string text) => (ok ? "<color=#7FD18F>[x]</color> " : "[ ] ") + text;

    string PrepText()
    {
        return Loc.T("ark.obj.prepare") + "\n"
            + Check(DoorClosed(), Loc.T("ark.obj.closeDoor")) + "\n"
            + Check(LightOn(), Loc.T("ark.obj.lightOn")) + "\n"
            + Check(chair && chair.IsSitting, Loc.T("ark.obj.sit"));
    }

    static string CheckCctvText() => T("Periksa CCTV.", "Check the CCTV.");
    static string ExitCctvText() => T("Keluar dari CCTV.", "Exit the CCTV.");

    public IEnumerator PreCallSequence(int night)
    {
        ResetCctvTracking();
        if (cctv) cctv.SetClock(nightClockHour[Mathf.Clamp(night - 1, 0, nightClockHour.Length - 1)]);

        if (night == 3 && fog) fog.StartFog();

        if (night == 2)
        {
            if (!HasCctvStorySetup()) yield break;
            yield return StartCoroutine(Night2CctvSequence());
            yield return StartCoroutine(Night2Blackout());
        }
        else if (night == 3)
        {
            if (!HasCctvStorySetup()) yield break;
            yield return StartCoroutine(Night3CctvSequence());
            yield return StartCoroutine(Night3JumpscareSequence());

            PosterQuest posterQuest = GetComponent<PosterQuest>();
            if (!posterQuest)
                posterQuest = gameObject.AddComponent<PosterQuest>();
            yield return StartCoroutine(posterQuest.Run(player, chair));
        }
        ObjectiveBar.Hide();
    }

    bool HasCctvStorySetup()
    {
        if (!cctv || cctv.feeds == null || cctv.feeds.Length < 3)
        {
            Debug.LogError("NightFlow's Night 2/3 sequence requires three configured CCTV feeds.", this);
            return false;
        }

        for (int i = 0; i < 3; i++)
        {
            if (cctv.feeds[i].camera) continue;
            Debug.LogError($"NightFlow's CCTV feed {i + 1} has no camera assigned.", this);
            return false;
        }

        if (director && entityCctv)
            return true;

        Debug.LogError("NightFlow requires an entity CCTV model assigned for the Night 2/3 sequence.", this);
        return false;
    }

    IEnumerator Night2CctvSequence()
    {
        Play(pcNotifyClip);
        Play(staticCue);
        ObjectiveBar.Set(() => CheckCctvText());
        yield return new WaitUntil(() => director.Night2Stage >= 3);

        ObjectiveBar.Set(() => ExitCctvText());
        yield return new WaitUntil(() => !cctv.IsOpen);
    }

    IEnumerator Night3CctvSequence()
    {
        Play(staticCue);
        ObjectiveBar.Set(() => CheckCctvText());
        yield return new WaitUntil(() => director.Night3Stage >= 3);

        ObjectiveBar.Set(() => ExitCctvText());
        yield return new WaitUntil(() => director.Night3Stage >= 4 && !cctv.IsOpen);

        ObjectiveBar.Set(() => CheckCctvText());
        yield return new WaitUntil(() => director.Night3Stage >= 6 && cctv.IsOpen);

        ObjectiveBar.Set(() => ExitCctvText());
        yield return new WaitUntil(() => director.Night3Stage >= 7 && !cctv.IsOpen);
    }

    IEnumerator Night2Blackout()
    {
        PhoneCallManager phone = PhoneCallManager.Instance;
        yield return new WaitForSeconds(blackoutDelay);

        if (chair && chair.IsSitting)
            chair.StandUpInside();
        if (phone)
            phone.SetWalking(true);
        if (ceilingSwitch) ceilingSwitch.SetOn(false);
        if (fog) fog.StartFog();
        Play(blackoutClip);
        yield return new WaitForSeconds(0.9f);
        Play(fallClip);
        yield return new WaitForSeconds(0.8f);

        ObjectiveBar.Set(() => Loc.T("ark.obj.lightsBack"));
        yield return new WaitUntil(() => ceilingSwitch == null || ceilingSwitch.IsOn);
        if (fog) fog.StopFog();

        yield return new WaitForSeconds(0.4f);
        if (director)
        {
            director.ShowWindowShadow();
            yield return new WaitForSeconds(0.7f);
            director.HideTransientFigure();
        }

        ObjectiveBar.Set(() => Loc.T("ark.obj.backDesk"));
        yield return new WaitUntil(() => chair == null || chair.IsSitting);
        if (phone) phone.SetWalking(false);
        ObjectiveBar.Hide();
    }

    IEnumerator Night3JumpscareSequence()
    {
        PhoneCallManager phone = PhoneCallManager.Instance;
        if (chair && chair.IsSitting)
            chair.StandUpInside();
        if (phone)
            phone.SetWalking(true);

        yield return new WaitForSeconds(blackoutDelay);
        if (ceilingSwitch) ceilingSwitch.SetOn(false);
        if (fog) fog.StartFog();
        Play(blackoutClip);
        Play(fallClip);
        EnsureOverlay(1f);
        blackImage.color = new Color(0f, 0f, 0f, 1f);
        yield return new WaitForSeconds(1f);

        if (director) director.ShowJumpscareFigure();
        Play(jumpscareClip);
        yield return StartCoroutine(Fade(1f, 0f, 0.25f));
        ObjectiveBar.Set(() => Loc.T("ark.obj.lightsBack"));
        yield return new WaitUntil(() => ceilingSwitch == null || ceilingSwitch.IsOn);

        if (director) director.HideTransientFigure();
        if (fog) fog.StopFog();
        ObjectiveBar.Set(() => Loc.T("ark.obj.backDesk"));
        yield return new WaitUntil(() => chair == null || chair.IsSitting);
        if (phone) phone.SetWalking(false);
        ObjectiveBar.Hide();
    }

    public IEnumerator PlayFinalEnding()
    {
        EnsureOverlay(1f);
        ObjectiveBar.Hide();
        if (player) player.enabled = false;
        blackImage.color = new Color(0f, 0f, 0f, 1f);
        titleObj.SetActive(true);
        titleText.text = "CONNECTION LOST";
        titleText.fontSize = 84f;
        subText.text = "...\n\nYOU SHOULD NOT HAVE ANSWERED.";
        subText.fontSize = 38f;
        RectTransform subRect = subText.rectTransform;
        subRect.sizeDelta = new Vector2(1500f, 200f);
        subRect.anchoredPosition = new Vector2(0f, -145f);
        titleGroup.alpha = 0f;
        titleRect.localScale = Vector3.one * 1.06f;

        yield return new WaitForSecondsRealtime(2f);
        yield return StartCoroutine(Tween(titleObj, 0f, 1f, 1f, "OnTitleT", iTween.EaseType.easeOutCubic));
        yield return new WaitForSecondsRealtime(4f);
    }

    public IEnumerator NightTransition(int finishedNight)
    {
        if (finishedNight != GameState.Night)
        {
            Debug.LogError($"NightFlow cannot transition from night {finishedNight}; current night is {GameState.Night}.");
            yield break;
        }

        int requiredCalls = GameState.FirstCallIndex + GameState.CallCount;
        if (!GameState.CallsCompletedThrough(requiredCalls))
        {
            Debug.LogError($"NightFlow cannot leave night {finishedNight} before all {GameState.CallCount} calls are recorded.");
            yield break;
        }

        if (fog) fog.StopFog();
        EnsureOverlay(0f);
        ObjectiveBar.Hide();

        if (player) player.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (finishedNight == 2)
        {
            Play(knockClip);
            yield return new WaitForSeconds(1.6f);
        }

        yield return StartCoroutine(Fade(0f, 1f, screenFade));
        if (HUDManager.Instance && HUDManager.Instance.hudSeated)
            HUDManager.Instance.hudSeated.SetActive(false);

        ResultData.CaptureNight(finishedNight);
        GameState.NextNight();
        GameState.ResumeNextNight = true;
        SceneManager.LoadScene(ResultData.ResultSceneName, LoadSceneMode.Single);
    }

    IEnumerator TitleCard(int night)
    {
        titleNight = Mathf.Clamp(night, 1, 3);
        titleLive = true;
        ApplyTitleTexts();
        titleGroup.alpha = 0f;
        Play(nightStartClip);
        yield return StartCoroutine(Tween(titleObj, 0f, 1f, titleFadeIn, "OnTitleT", iTween.EaseType.easeOutCubic));
        yield return new WaitForSeconds(titleHold);
        yield return StartCoroutine(Tween(titleObj, 1f, 0f, titleFadeOut, "OnTitleT", iTween.EaseType.easeInCubic));
        titleLive = false;
    }

    void ApplyTitleTexts()
    {
        titleText.text = Loc.T("night.title", titleNight) + " - " + Loc.T("ark.clock." + titleNight);
        subText.text = Loc.T("night.sub." + titleNight);
    }

    public void ShowBanner(string title, string body, float hold = 4.5f)
    {
        ShowBanner(() => title, () => body, hold);
    }

    public void ShowBanner(System.Func<string> title, System.Func<string> body, float hold = 4.5f)
    {
        EnsureOverlay(0f);
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerTitleProvider = title;
        bannerBodyProvider = body;
        bannerRoutine = StartCoroutine(BannerRoutine(hold));
    }

    IEnumerator BannerRoutine(float hold)
    {
        bannerTitle.text = bannerTitleProvider();
        bannerBody.text = bannerBodyProvider();
        bannerObj.SetActive(true);
        bannerGroup.alpha = 0f;
        yield return StartCoroutine(Tween(bannerObj, 0f, 1f, 0.45f, "OnBannerT", iTween.EaseType.easeOutCubic));
        yield return new WaitForSeconds(hold);
        yield return StartCoroutine(Tween(bannerObj, 1f, 0f, 0.4f, "OnBannerT", iTween.EaseType.easeInCubic));
        bannerObj.SetActive(false);
        bannerRoutine = null;
    }

    void ResetCctvTracking()
    {
        seen.Clear();
        if (director) director.ResetNight();
    }

    public void PlaySfx(AudioClip clip) => Play(clip);
    public void PlayStaticCue() => Play(staticCue);

    void OnCctvClosed()
    {
        if (director) director.OnClosed();
    }

    void OnFeedChanged(int old, int now)
    {
        seen.Add(now);
        Debug.Log("[Anomali] feed " + (old + 1) + " -> " + (now + 1) + " | malam " + GameState.Night
            + " | objective aktif: " + (objBar ? objBar.gameObject.activeInHierarchy.ToString() : "tidak ketemu"));

        if (director && GameState.Night >= 2)
        {
            director.OnFeed(old, now);
        }
    }

    ObjectiveBarUI objBar;

    void RaiseObjectiveBar()
    {
        objBar = FindAnyObjectByType<ObjectiveBarUI>(FindObjectsInactive.Include);
        if (!objBar)
        {
            Debug.LogWarning("[Objective] ObjectiveBarUI tidak ketemu di scene");
            return;
        }

        Canvas barCanvas = objBar.GetComponentInParent<Canvas>(true);
        if (!barCanvas)
        {
            Debug.LogWarning("[Objective] ObjectiveBarUI tidak punya Canvas");
            return;
        }

        barCanvas = barCanvas.rootCanvas;
        Canvas cctvCanvas = cctv ? cctv.GetComponentInChildren<Canvas>(true) : null;
        Debug.Log("[Objective] canvas objective: " + barCanvas.name + " | mode " + barCanvas.renderMode + " | order " + barCanvas.sortingOrder
            + " | canvas CCTV: " + (cctvCanvas ? cctvCanvas.rootCanvas.name + " order " + cctvCanvas.rootCanvas.sortingOrder : "tidak ketemu"));

        barCanvas.sortingOrder = 5000;
    }

    IEnumerator WatchEntity(GameObject g, int feed, float distance)
    {
        yield return new WaitForSeconds(0.6f);
        if (!g || !cctv || cctv.feeds == null || feed < 0 || feed >= cctv.feeds.Length) yield break;

        Camera c = cctv.feeds[feed].camera;
        if (!c) yield break;

        Vector3 vp = c.WorldToViewportPoint(g.transform.position + Vector3.up);
        Renderer r = g.GetComponentInChildren<Renderer>(true);
        bool inView = vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;

        Debug.Log("[Anomali] cek 0.6 detik | CCTV " + (feed + 1)
            + " | aktif: " + g.activeInHierarchy
            + " | renderer on: " + (r ? r.enabled.ToString() : "tidak ada")
            + " | jarak kamera: " + Vector3.Distance(c.transform.position, g.transform.position).ToString("F1")
            + " | far clip: " + c.farClipPlane
            + " | kamera aktif: " + c.enabled
            + " | di layar: " + inView
            + " | viewport: " + vp, g);
    }

    void DebugEntity(string tag)
    {
        if (!entityCctv)
        {
            Debug.LogWarning("[Anomali] " + tag + ": entityCctv KOSONG");
            return;
        }

        Renderer[] rs = entityCctv.GetComponentsInChildren<Renderer>(true);
        Bounds b = new Bounds(entityCctv.transform.position, Vector3.zero);
        bool first = true;
        foreach (Renderer r in rs)
        {
            if (first) { b = r.bounds; first = false; }
            else b.Encapsulate(r.bounds);
        }

        string cams = "";
        if (cctv && cctv.feeds != null)
        {
            for (int i = 0; i < cctv.feeds.Length; i++)
            {
                Camera c = cctv.feeds[i].camera;
                if (!c) continue;
                bool sees = (c.cullingMask & (1 << entityCctv.layer)) != 0;
                cams += " | CCTV" + (i + 1) + (sees ? " lihat" : " TIDAK LIHAT layer ini");
            }
        }

        Debug.Log("[Anomali] " + tag + ": " + entityCctv.name
            + " | di scene: " + entityCctv.scene.IsValid()
            + " | aktif: " + entityCctv.activeInHierarchy
            + " | renderer: " + rs.Length
            + " | ukuran: " + b.size
            + " | posisi: " + entityCctv.transform.position
            + " | layer: " + LayerMask.LayerToName(entityCctv.layer)
            + cams, entityCctv);
    }

    void DebugForceShow()
    {
        if (!entityCctv || !cctv || cctv.feeds == null || cctv.feeds.Length < 3 || !cctv.feeds[2].camera)
        {
            Debug.LogWarning("[Anomali] F9 gagal: entityCctv atau kamera CCTV 03 belum siap");
            return;
        }

        entityCctv.SetActive(true);
        PlaceFigure(entityCctv, 2, night2DistanceFirst, 0f);
        DebugEntity("F9 tes");
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb.f9Key.wasPressedThisFrame) DebugForceShow();
        if (kb.f10Key.wasPressedThisFrame && entityCctv) entityCctv.SetActive(false);
    }

    static bool Near(float a, float b) => Mathf.Abs(a - b) < 0.01f;

    Transform SpotFor(float distance)
    {
        if (GameState.Night == 2)
        {
            if (Near(distance, night2DistanceFirst)) return night2SpotFirst;
            if (Near(distance, night2DistanceRevisit)) return night2SpotRevisit;
        }
        else if (GameState.Night == 3)
        {
            if (Near(distance, night3DistanceClose)) return night3SpotClose;
            if (Near(distance, night3DistanceRevisit)) return night3SpotRevisit;
            if (Near(distance, night3DistanceFirst)) return night3SpotFirst;
        }
        return null;
    }

    public void PlaceFigure(GameObject g, int feed, float distance, float side)
    {
        if (!g || !cctv || cctv.feeds == null || feed < 0 || feed >= cctv.feeds.Length) return;
        Camera c = cctv.feeds[feed].camera;
        if (!c) return;

        Transform ct = c.transform;
        Transform spot = SpotFor(distance);
        Debug.Log("[Anomali] PlaceFigure " + g.name + " | CCTV " + (feed + 1)
            + " | jarak " + distance + " | titik: " + (spot ? spot.name : "otomatis"), g);
        Vector3 p;

        if (spot)
        {
            p = spot.position;
        }
        else
        {
            p = ct.position + ct.forward * distance + ct.right * side;

            RaycastHit[] hits = Physics.RaycastAll(new Vector3(p.x, ct.position.y, p.z), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore);
            float groundY = float.MaxValue;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(g.transform)) continue;
                if (hit.normal.y < 0.5f) continue;
                if (hit.point.y < groundY) groundY = hit.point.y;
            }
            if (groundY < float.MaxValue) p.y = groundY;
        }

        g.transform.position = p;
        Vector3 look = ct.position - p;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
        {
            float yaw = Quaternion.LookRotation(look).eulerAngles.y;
            Vector3 current = g.transform.eulerAngles;
            g.transform.rotation = Quaternion.Euler(current.x, yaw, current.z);
        }

        StartCoroutine(WatchEntity(g, feed, distance));
    }

    public bool HasSeenCctvFeed(int feed) => seen.Contains(feed);

    AudioClip CreateStaticCue()
    {
        const int sampleRate = 22050;
        const int sampleCount = sampleRate / 5;
        float[] samples = new float[sampleCount];
        System.Random random = new System.Random(8147);
        for (int i = 0; i < samples.Length; i++)
        {
            float envelope = Mathf.Min(i / 180f, (samples.Length - i) / 180f);
            samples[i] = ((float)random.NextDouble() * 2f - 1f) * 0.12f * Mathf.Clamp01(envelope);
        }

        AudioClip clip = AudioClip.Create("CCTVStaticCue", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void Play(AudioClip clip)
    {
        if (clip && sfx) sfx.PlayOneShot(clip, sfxVolume);
    }

    IEnumerator Fade(float from, float to, float time)
    {
        EnsureOverlay(from);
        yield return StartCoroutine(Tween(blackObj, from, to, time, "OnBlackT", iTween.EaseType.easeInOutQuad));
    }

    IEnumerator Tween(GameObject target, float from, float to, float time, string method, iTween.EaseType ease)
    {
        iTween.Stop(target);
        iTween.ValueTo(target, iTween.Hash(
            "from", from, "to", to, "time", time,
            "easetype", ease,
            "onupdate", method, "onupdatetarget", gameObject));
        yield return new WaitForSeconds(time);
    }

    void OnBlackT(float a) { if (blackImage) blackImage.color = new Color(0f, 0f, 0f, a); }

    void OnTitleT(float t)
    {
        titleGroup.alpha = t;
        titleRect.localScale = Vector3.one * Mathf.Lerp(1.06f, 1f, t);
    }

    void OnBannerT(float t)
    {
        bannerGroup.alpha = t;
        bannerRect.anchoredPosition = bannerBase + new Vector2(0f, Mathf.Lerp(40f, 0f, t));
    }

    bool HasSceneUI() => canvasObj && blackImage && titleObj && bannerObj && titleText && subText
        && bannerTitle && bannerBody;

    void EnsureOverlay(float blackAlpha)
    {
        if (uiReady) return;
        if (!HasSceneUI()) BuildUI();
        BindUI();
        blackImage.color = new Color(0f, 0f, 0f, blackAlpha);
        titleGroup.alpha = 0f;
        if (cardObj) cardObj.SetActive(false);
        bannerObj.SetActive(false);
        uiReady = true;
    }

    void BindUI()
    {
        blackObj = blackImage.gameObject;
        titleGroup = titleObj.GetComponent<CanvasGroup>();
        titleRect = (RectTransform)titleObj.transform;
        bannerGroup = bannerObj.GetComponent<CanvasGroup>();
        bannerRect = (RectTransform)bannerObj.transform;
        bannerBase = bannerRect.anchoredPosition;
    }

    [ContextMenu("Build UI Preview (Night + Objective)")]
    void BuildUIPreview()
    {
#if UNITY_EDITOR
        ObjectiveBarUI oldBar = FindAnyObjectByType<ObjectiveBarUI>(FindObjectsInactive.Include);
        if ((canvasObj || oldBar) && !UnityEditor.EditorUtility.DisplayDialog("Build UI Preview",
                "UI sudah ada di scene. Hapus lalu buat ulang? (perubahan yang sudah kamu edit akan hilang)", "Buat ulang", "Batal"))
            return;

        if (canvasObj) DestroyImmediate(canvasObj);
        if (oldBar) DestroyImmediate(oldBar.gameObject);

        BuildUI();
        titleObj.GetComponent<CanvasGroup>().alpha = 1f;
        titleText.text = "NIGHT 1 - 10:00 PM";
        subText.text = "THE BEGINNING";
        bannerTitle.text = "INVESTIGATION COMPLETE";
        bannerBody.text = "The tracking number could not be found. The caller was likely a scammer.";
        ObjectiveBarUI.Create(true);

        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        Debug.Log("UI preview dibuat. Matikan (uncheck) panel yang tidak sedang kamu edit di Hierarchy karena semuanya tampil bertumpuk. Saat Play, semua otomatis disembunyikan dan dikontrol script.");
#endif
    }

    void BuildUI()
    {
        if (!titleFont) titleFont = TMP_Settings.defaultFontAsset;
        if (!bodyFont) bodyFont = TMP_Settings.defaultFontAsset;

        canvasObj = new GameObject("NightFlowCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        blackObj = new GameObject("Black", typeof(RectTransform), typeof(Image));
        blackObj.transform.SetParent(canvasObj.transform, false);
        Stretch((RectTransform)blackObj.transform);
        blackImage = blackObj.GetComponent<Image>();
        blackImage.color = new Color(0f, 0f, 0f, 0f);
        blackImage.raycastTarget = false;

        titleObj = new GameObject("NightTitle", typeof(RectTransform), typeof(CanvasGroup));
        titleObj.transform.SetParent(canvasObj.transform, false);
        titleRect = (RectTransform)titleObj.transform;
        Stretch(titleRect);
        titleGroup = titleObj.GetComponent<CanvasGroup>();
        titleGroup.alpha = 0f;
        titleGroup.blocksRaycasts = false;
        titleGroup.interactable = false;
        titleText = MakeText(titleObj.transform, "Heading", 84f, Ivory, new Vector2(0f, 40f), new Vector2(1600f, 120f), true);
        titleText.characterSpacing = 6f;
        subText = MakeText(titleObj.transform, "Sub", 38f, Muted, new Vector2(0f, -50f), new Vector2(1200f, 60f), false);
        subText.characterSpacing = 10f;

        bannerObj = new GameObject("Banner", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        bannerObj.transform.SetParent(canvasObj.transform, false);
        bannerRect = (RectTransform)bannerObj.transform;
        bannerRect.anchorMin = bannerRect.anchorMax = bannerRect.pivot = new Vector2(0.5f, 1f);
        bannerRect.sizeDelta = new Vector2(1100f, 150f);
        bannerRect.anchoredPosition = new Vector2(0f, -40f);
        bannerObj.GetComponent<Image>().color = new Color(0.035f, 0.045f, 0.06f, 0.95f);
        bannerObj.GetComponent<Image>().raycastTarget = false;
        Outline bannerOutline = bannerObj.AddComponent<Outline>();
        bannerOutline.effectColor = new Color(0.42f, 0.46f, 0.52f, 0.9f);
        bannerOutline.effectDistance = new Vector2(2f, -2f);
        bannerGroup = bannerObj.GetComponent<CanvasGroup>();
        bannerGroup.blocksRaycasts = false;
        bannerGroup.interactable = false;
        bannerTitle = MakeText(bannerObj.transform, "Title", 40f, Gold, new Vector2(0f, 34f), new Vector2(1040f, 56f), true);
        bannerTitle.characterSpacing = 4f;
        bannerBody = MakeText(bannerObj.transform, "Body", 28f, Ivory, new Vector2(0f, -26f), new Vector2(1040f, 80f), false);
    }

    TMP_Text MakeText(Transform parent, string objName, float size, Color color, Vector2 pos, Vector2 box, bool isTitle)
    {
        var go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = box;
        r.anchoredPosition = pos;

        TMP_Text t = go.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset font = isTitle ? (titleFont ? titleFont : bodyFont) : bodyFont;
        if (font) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    static void MakeLine(Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject("Line", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = pos;
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}