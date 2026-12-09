using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class CctvEvent
{
    [Tooltip("Malam berapa event ini aktif (1-3)")]
    public int night = 1;
    [Tooltip("0 = Camera 01, 1 = Camera 02, 2 = Camera 03")]
    public int feed;
    [Tooltip("Sosok yang muncul saat kamera ini dibuka PERTAMA kali di malam itu (boleh kosong)")]
    public GameObject figureFirst;
    [Tooltip("Jarak sosok dari kamera (meter). Posisi diatur otomatis tepat di depan kamera")]
    public float distanceFirst = 9f;
    [Tooltip("Sosok saat kamera dibuka lagi (kosongkan kalau sosok harus hilang)")]
    public GameObject figureRevisit;
    public float distanceRevisit = 3.5f;
    [Tooltip("Geser sosok ke kanan(+)/kiri(-) dari tengah layar kamera (meter)")]
    public float sideOffset = 0f;
    [Tooltip("Layar CCTV glitch setiap kali kamera ini dibuka")]
    public bool glitchOnView;
    [Tooltip("Layar CCTV glitch sesekali selama kamera ini ditonton")]
    public bool periodicGlitch;
}

public class NightFlow : MonoBehaviour
{
    public static NightFlow Instance;

    [Header("Referensi Scene")]
    public MaleChara player;
    public ChairInteract chair;
    public DoorController entranceDoor;
    public LightSwitch ceilingSwitch;
    [Tooltip("Collider (Is Trigger) yang menutupi seluruh lantai dalam kios, dari lantai sampai plafon")]
    public Collider insideZone;
    public CCTVSystem cctv;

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

    [Header("CCTV")]
    public CctvEvent[] cctvEvents;
    [Tooltip("Model anomali CCTV. Jika kosong, dicari dari nama root model GLB yang diberikan.")]
    public GameObject anomalyFigure;

    [Header("Night 2 - Lampu Padam")]
    public float blackoutDelay = 3f;
    [Tooltip("Sosok di jendela (muncul 0.7 detik setelah lampu dinyalakan)")]
    public GameObject windowFigure;
    [Tooltip("Titik di luar jendela (Empty GameObject). Sosok dipindah ke sini otomatis")]
    public Transform windowFigurePoint;

    [Header("Kabut")]
    public FogController fog;

    [Header("Audio (opsional)")]
    public AudioClip nightStartClip;
    public AudioClip pcNotifyClip;
    public AudioClip blackoutClip;
    public AudioClip fallClip;
    public AudioClip knockClip;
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

    public bool Busy => busy;
    public bool CanLeaveCctvFeed(int feed) => director == null || director.IsSequenceComplete(feed);

    AudioSource sfx;
    bool doorOpenedSeen;
    readonly HashSet<int> seen = new HashSet<int>();
    readonly int[] visits = new int[16];

    public static string T(string id, string en) => Loc.Language == Loc.English ? en : id;

    void Awake()
    {
        Instance = this;

        if (SceneManager.sceneCount > 1) { enabled = false; return; }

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

        if (!cctv) cctv = FindAnyObjectByType<CCTVSystem>();
        if (!player) player = FindAnyObjectByType<MaleChara>();
        if (!anomalyFigure)
        {
            Transform[] sceneTransforms = FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Transform sceneTransform in sceneTransforms)
            {
                if (sceneTransform.name != "realistic_3d_horror_game_character") continue;
                anomalyFigure = sceneTransform.gameObject;
                break;
            }
        }
        if (cctv)
        {
            cctv.FeedChanged += OnFeedChanged;
            cctv.Opened += OnCctvOpened;
            cctv.Closed += OnCctvClosed;
        }

        HideAllFigures();
        if (windowFigure) windowFigure.SetActive(false);

        director = gameObject.AddComponent<CctvAnomalyDirector>();
        director.Init(this, cctv, entranceDoor);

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
        if (!cctv) return;
        cctv.FeedChanged -= OnFeedChanged;
        cctv.Opened -= OnCctvOpened;
        cctv.Closed -= OnCctvClosed;
    }

    IEnumerator Night1Intro()
    {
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

        if (chair) chair.sitGate = PrepDone;
        string last = "";
        while (chair && !chair.IsSitting)
        {
            TrackDoor();
            string s = PrepText();
            if (s != last)
            {
                last = s;
                ObjectiveBar.Set(s);
            }
            yield return null;
        }
        if (chair) chair.sitGate = null;
    }

    IEnumerator ResumeNightIntro()
    {
        busy = true;
        if (player) player.enabled = false;
        GameState.MarkNightStartOnce();
        yield return null;

        if (entranceDoor) entranceDoor.MoveTo(0f, 0.01f);
        if (ceilingSwitch) ceilingSwitch.SetOn(true);
        if (chair) chair.ForceSit();
        if (player && chair)
            player.SetSittingCameraView(new Vector3(chair.sittingCamRotationOffset.x, chair.sittingCamRotationOffset.y, 0f));
        ResetCctvTracking();
        HideAllFigures();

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

    bool PlayerInside()
    {
        if (!insideZone || !player) return doorOpenedSeen;
        return insideZone.bounds.Contains(player.transform.position);
    }

    bool DoorClosed() => doorOpenedSeen && entranceDoor && !entranceDoor.IsOpen;
    bool LightOn() => ceilingSwitch && ceilingSwitch.IsOn;
    bool PrepDone() => DoorClosed() && LightOn();

    static string Check(bool ok, string text) => (ok ? "<color=#7FD18F>[x]</color> " : "[ ] ") + text;

    string PrepText()
    {
        return Loc.T("ark.obj.prepare") + "\n"
            + Check(DoorClosed(), Loc.T("ark.obj.closeDoor")) + "\n"
            + Check(LightOn(), Loc.T("ark.obj.lightOn")) + "\n"
            + Check(false, Loc.T("ark.obj.sit"));
    }

    public IEnumerator PreCallSequence(int night)
    {
        ResetCctvTracking();
        if (cctv) cctv.SetClock(nightClockHour[Mathf.Clamp(night - 1, 0, nightClockHour.Length - 1)]);

        if (night == 3 && fog) fog.StartFog();

        if (night == 2) yield return StartCoroutine(Night2Blackout());
        else
        {
            yield return StartCoroutine(CctvCheck(night == 1 ? "ark.obj.checkAll" : "ark.obj.check"));
            if (night == 3)
            {
                PosterQuest posterQuest = GetComponent<PosterQuest>();
                if (!posterQuest)
                    posterQuest = gameObject.AddComponent<PosterQuest>();
                yield return StartCoroutine(posterQuest.Run(player, chair));
            }
        }

        ObjectiveBar.Hide();
    }

    IEnumerator CctvCheck(string titleKey)
    {
        if (cctv == null || cctv.feeds == null || cctv.feeds.Length == 0) yield break;

        Play(pcNotifyClip);
        int need = cctv.feeds.Length;
        int shown = -1;
        while (seen.Count < need || cctv.IsOpen
            || (director && !director.AreRequiredSequencesComplete(need)))
        {
            if (seen.Count != shown)
            {
                shown = seen.Count;
                ObjectiveBar.Set(() => Loc.T(titleKey) + "  (" + seen.Count + "/" + need + ")");
            }
            yield return null;
        }
        yield return new WaitForSeconds(0.8f);
    }

    IEnumerator Night2Blackout()
    {
        PhoneCallManager phone = PhoneCallManager.Instance;
        ObjectiveBar.Hide();
        yield return new WaitForSeconds(blackoutDelay);

        if (ceilingSwitch) ceilingSwitch.SetOn(false);
        if (fog) fog.StartFog();
        Play(blackoutClip);
        yield return new WaitForSeconds(0.9f);
        Play(fallClip);
        yield return new WaitForSeconds(0.8f);

        yield return StartCoroutine(CctvCheck("ark.obj.check"));

        ObjectiveBar.Set(() => Loc.T("ark.obj.lightsBack") + "\n" + Loc.T("ark.obj.standUp"));
        yield return new WaitUntil(() => Keyboard.current != null
            && Keyboard.current.qKey.wasPressedThisFrame
            && (cctv == null || !cctv.IsOpen));

        if (chair) chair.StandUpInside();
        if (phone) phone.SetWalking(true);
        ObjectiveBar.Set(() => Loc.T("ark.obj.lightsBack"));

        yield return new WaitUntil(() => ceilingSwitch == null || ceilingSwitch.IsOn);
        if (fog) fog.StopFog();

        yield return new WaitForSeconds(0.4f);
        if (windowFigure)
        {
            if (windowFigurePoint)
            {
                windowFigure.transform.position = windowFigurePoint.position;
                windowFigure.transform.rotation = windowFigurePoint.rotation;
            }
            windowFigure.SetActive(true);
            yield return new WaitForSeconds(0.7f);
            windowFigure.SetActive(false);
        }

        ObjectiveBar.Set(() => Loc.T("ark.obj.backDesk"));
        yield return new WaitUntil(() => chair == null || chair.IsSitting);
        if (phone) phone.SetWalking(false);
        ObjectiveBar.Hide();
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

        while ((cctv && cctv.IsOpen) || !RequiredCctvCheckComplete())
        {
            ObjectiveBar.Set(() => Loc.T("ark.obj.check"));
            yield return null;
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

    bool RequiredCctvCheckComplete()
    {
        if (!cctv || cctv.feeds == null || cctv.feeds.Length == 0)
            return true;

        return seen.Count >= cctv.feeds.Length
            && (!director || director.AreRequiredSequencesComplete(cctv.feeds.Length));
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
        System.Array.Clear(visits, 0, visits.Length);
        if (director) director.ResetNight();
    }

    public void PlaySfx(AudioClip clip) => Play(clip);

    void OnCctvOpened()
    {
        if (GameState.Night < 2) StartCoroutine(PeriodicGlitch());
    }

    void OnCctvClosed()
    {
        HideAllFigures();
        if (director) director.OnClosed();
    }

    void OnFeedChanged(int old, int now)
    {
        if (old >= 0) HideFigures(old);
        seen.Add(now);

        int idx = Mathf.Clamp(now, 0, visits.Length - 1);
        bool first = visits[idx] == 0;
        visits[idx]++;

        if (director && GameState.Night >= 2)
        {
            director.OnFeed(now);
            return;
        }

        if (cctvEvents == null) return;
        foreach (CctvEvent e in cctvEvents)
        {
            if (e.night != GameState.Night || e.feed != now) continue;

            GameObject g = first ? e.figureFirst : e.figureRevisit;
            if (g)
            {
                PlaceFigure(g, now, first ? e.distanceFirst : e.distanceRevisit, e.sideOffset);
                g.SetActive(true);
            }
            if (e.glitchOnView && cctv) cctv.Glitch(0.5f, 0.8f);
        }
    }

    IEnumerator PeriodicGlitch()
    {
        while (cctv && cctv.IsOpen)
        {
            yield return new WaitForSeconds(Random.Range(3f, 6f));
            if (!cctv || !cctv.IsOpen) yield break;
            if (cctvEvents == null) continue;
            foreach (CctvEvent e in cctvEvents)
            {
                if (e.periodicGlitch && e.night == GameState.Night && e.feed == cctv.CurrentFeed)
                {
                    cctv.Glitch(0.35f, 0.5f);
                    break;
                }
            }
        }
    }

    void HideFigures(int feed)
    {
        if (cctvEvents == null) return;
        foreach (CctvEvent e in cctvEvents)
        {
            if (e.feed != feed) continue;
            if (e.figureFirst) e.figureFirst.SetActive(false);
            if (e.figureRevisit) e.figureRevisit.SetActive(false);
        }
    }

    void HideAllFigures()
    {
        if (anomalyFigure) anomalyFigure.SetActive(false);
        if (cctvEvents == null) return;
        foreach (CctvEvent e in cctvEvents)
        {
            if (e.figureFirst) e.figureFirst.SetActive(false);
            if (e.figureRevisit) e.figureRevisit.SetActive(false);
        }
    }

    public void PlaceFigure(GameObject g, int feed, float distance, float side)
    {
        if (!cctv || cctv.feeds == null || feed < 0 || feed >= cctv.feeds.Length) return;
        Camera c = cctv.feeds[feed].camera;
        if (!c) return;

        Transform ct = c.transform;
        Vector3 p = ct.position + ct.forward * distance + ct.right * side;

        RaycastHit[] hits = Physics.RaycastAll(new Vector3(p.x, ct.position.y, p.z), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(g.transform)) continue;
            if (hit.distance < best)
            {
                best = hit.distance;
                p.y = hit.point.y;
            }
        }

        g.transform.position = p;
        Vector3 look = ct.position - p;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f) g.transform.rotation = Quaternion.LookRotation(look);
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
