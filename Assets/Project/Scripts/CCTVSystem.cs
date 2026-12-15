using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;
using TMPro;

[Serializable]
public class CctvFeed
{
    public Camera camera;
    public string labelId = "DEPAN";
    public string labelEn = "FRONT";
}

public class CCTVSystem : MonoBehaviour
{
    public static CCTVSystem Instance;

    [Header("Referensi Scene")]
    public MaleChara player;
    public Transform computer;
    public CctvFeed[] feeds;

    [Header("Tampilan")]
    public TMP_FontAsset font;
    public int feedWidth = 1920;
    public int feedHeight = 1080;
    public bool hideFogOnFeeds = true;
    public float lookDistance = 3.5f;
    public float aimPadding = 0.15f;
    public Collider aimBox;
    [Range(0f, 1f)] public float staticIdle = 0.025f;
    [Range(0f, 1f)] public float switchBurst = 0.12f;
    public int noiseWidth = 640;
    public int noiseHeight = 360;
    public float noiseRefresh = 0.05f;

    [Header("iTween")]
    public float openTime = 0.35f;
    public float closeTime = 0.25f;
    public float switchStaticTime = 0.3f;

    [Header("Audio")]
    public AudioClip openSound;
    public AudioClip closeSound;
    public AudioClip switchSound;
    public AudioClip staticLoop;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;
    [Range(0f, 1f)] public float staticVolume = 0.25f;

    public bool IsOpen { get; private set; }
    public bool GlobalSignalLossActive => globalSignalLoss;
    public int CurrentFeed { get; private set; } = -1;

    public event Action Opened;
    public event Action Closed;
    public event Action<int, int> FeedChanged;

    RenderTexture rt;
    Texture2D noiseTex;
    Color32[] noisePixels;
    float nextNoise;
    bool closing;
    bool wasPaused;
    float clock = 22f * 3600f;
    uint noiseSeed = 2463534242u;
    bool hasBounds;
    Bounds computerBounds;
    bool playerWasEnabled;

    GameObject panelObj;
    CanvasGroup panelGroup;
    RectTransform panelRect;
    GameObject noiseObj;
    RawImage noiseImage;
    RawImage feedImage;
    TMP_Text promptText;
    TMP_Text labelText;
    TMP_Text recText;
    TMP_Text timeText;
    TMP_Text hintText;
    TMP_Text signalText;
    bool signalLoss;
    bool globalSignalLoss;
    Coroutine globalSignalLossRoutine;
    AudioSource sfx;
    AudioSource loop;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (!player) player = FindAnyObjectByType<MaleChara>();
        CacheBounds();

        rt = new RenderTexture(feedWidth, feedHeight, 24);
        rt.name = "CCTV_RT";
        rt.antiAliasing = 4;
        rt.filterMode = FilterMode.Bilinear;
        rt.useMipMap = false;

        foreach (var f in feeds)
        {
            if (!f.camera) continue;
            f.camera.targetTexture = rt;
            f.camera.enabled = false;
            var listener = f.camera.GetComponent<AudioListener>();
            if (listener) listener.enabled = false;
        }

        noiseTex = new Texture2D(noiseWidth, noiseHeight, TextureFormat.RGBA32, false);
        noiseTex.filterMode = FilterMode.Point;
        noisePixels = new Color32[noiseWidth * noiseHeight];

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;

        loop = gameObject.AddComponent<AudioSource>();
        loop.playOnAwake = false;
        loop.spatialBlend = 0f;
        loop.loop = true;
        loop.clip = staticLoop;

        BuildUi();
        RefreshTexts();
        Loc.Changed += RefreshTexts;
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        RenderPipelineManager.endCameraRendering += OnEndCamera;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        RenderPipelineManager.endCameraRendering -= OnEndCamera;
    }

    bool fogWas;

    bool IsFeedCamera(Camera c)
    {
        if (feeds == null) return false;
        foreach (var f in feeds) if (f.camera == c) return true;
        return false;
    }

    void OnBeginCamera(ScriptableRenderContext context, Camera c)
    {
        if (!hideFogOnFeeds || !IsFeedCamera(c)) return;
        fogWas = RenderSettings.fog;
        RenderSettings.fog = false;
    }

    void OnEndCamera(ScriptableRenderContext context, Camera c)
    {
        if (!hideFogOnFeeds || !IsFeedCamera(c)) return;
        RenderSettings.fog = fogWas;
    }

    void OnDestroy()
    {
        Loc.Changed -= RefreshTexts;
        if (rt) rt.Release();
        if (noiseTex) Destroy(noiseTex);
    }

    byte NextNoise()
    {
        noiseSeed ^= noiseSeed << 13;
        noiseSeed ^= noiseSeed >> 17;
        noiseSeed ^= noiseSeed << 5;
        return (byte)noiseSeed;
    }

    void Update()
    {
        bool paused = Time.timeScale == 0f;
        if (paused != wasPaused)
        {
            wasPaused = paused;
            if (IsOpen && staticLoop)
            {
                if (paused) loop.Pause();
                else loop.UnPause();
            }
        }
        if (paused) return;

        if (GameState.Night == 2 && IsOpen)
        {
            Close();
            return;
        }

        clock += Time.deltaTime;

        var kb = Keyboard.current;
        if (kb == null || player == null || closing) return;

        var phone = PhoneCallManager.Instance;
        bool busy = (phone != null && (phone.IsRinging || phone.InCall))
            || (ComputerInteract.Instance != null && ComputerInteract.Instance.IsWorking);

        if (IsOpen)
        {
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) Step(1);
            else if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) Step(-1);
            else if (kb.cKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) { Close(); return; }

            TickScreen();
            return;
        }

        bool allowed = ComputerInteract.Instance == null || ComputerInteract.Instance.CctvAllowed;
        bool can = !busy && allowed && player.isSitting && LookingAtComputer();
        if (promptText.gameObject.activeSelf) promptText.gameObject.SetActive(false);
    }

    void CacheBounds()
    {
        if (aimBox) return;

        if (!computer)
        {
            Debug.LogWarning("CCTVSystem: field Computer belum diisi");
            return;
        }

        Renderer[] renderers = computer.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Debug.LogWarning("CCTVSystem: objek Computer tidak punya Renderer");
            return;
        }

        computerBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) computerBounds.Encapsulate(renderers[i].bounds);
        computerBounds.Expand(aimPadding);
        hasBounds = true;
    }

    public bool LookingAtComputer()
    {
        if (!player.cameraTransform) return false;
        Transform cam = player.cameraTransform;
        var ray = new Ray(cam.position, cam.forward);

        if (aimBox) return aimBox.enabled && aimBox.Raycast(ray, out RaycastHit hit, lookDistance);
        if (!hasBounds) return false;
        return computerBounds.IntersectRay(ray, out float d) && d <= lookDistance;
    }

    public void Open()
    {
        if (GameState.Night == 2) return;
        if (IsOpen || closing || feeds == null || feeds.Length == 0) return;

        IsOpen = true;
        promptText.gameObject.SetActive(false);
        playerWasEnabled = player.enabled;
        player.enabled = false;

        panelObj.SetActive(true);
        panelGroup.alpha = 0f;
        iTween.Stop(panelObj);
        iTween.ValueTo(panelObj, iTween.Hash(
            "from", 0f, "to", 1f, "time", openTime,
            "easetype", iTween.EaseType.easeOutCubic,
            "onupdate", "OnPanelT", "onupdatetarget", gameObject));

        PlayOnce(openSound);
        if (staticLoop) { loop.volume = staticVolume; loop.Play(); }

        CurrentFeed = -1;
        CancelGlobalSignalLoss();
        SetSignalLoss(false);
        SetFeed(0, false);
        Opened?.Invoke();
    }

    public void Close()
    {
        if (!IsOpen || closing) return;

        closing = true;
        PlayOnce(closeSound);
        loop.Stop();

        iTween.Stop(panelObj);
        iTween.ValueTo(panelObj, iTween.Hash(
            "from", 1f, "to", 0f, "time", closeTime,
            "easetype", iTween.EaseType.easeInCubic,
            "onupdate", "OnPanelT", "onupdatetarget", gameObject,
            "oncomplete", "OnCloseDone", "oncompletetarget", gameObject));
    }

    void OnCloseDone()
    {
        foreach (var f in feeds) if (f.camera) f.camera.enabled = false;
        panelObj.SetActive(false);
        player.enabled = playerWasEnabled;
        IsOpen = false;
        closing = false;
        CurrentFeed = -1;
        CancelGlobalSignalLoss();
        SetSignalLoss(false);
        Closed?.Invoke();
    }

    void OnPanelT(float t)
    {
        panelGroup.alpha = t;
        panelRect.localScale = Vector3.one * Mathf.Lerp(1.06f, 1f, t);
    }

    public void SetClock(float hours24) { clock = hours24 * 3600f; }

    // Tulisan "SINYAL HILANG / NO SIGNAL" di tengah layar (kamera yang sinyalnya terganggu)
    public void SetSignalLoss(bool on)
    {
        signalLoss = on || globalSignalLoss;
        if (signalText) signalText.gameObject.SetActive(signalLoss);
    }

    public void TriggerGlobalSignalLoss(float duration)
    {
        if (!IsOpen) return;

        CancelGlobalSignalLoss();
        globalSignalLoss = true;
        foreach (CctvFeed feed in feeds)
            if (feed.camera) feed.camera.enabled = false;
        if (feedImage) feedImage.color = Color.black;
        SetSignalLoss(true);
        globalSignalLossRoutine = StartCoroutine(EndGlobalSignalLoss(duration));
    }

    IEnumerator EndGlobalSignalLoss(float duration)
    {
        yield return new WaitForSeconds(duration);
        globalSignalLoss = false;
        if (IsOpen && CurrentFeed >= 0 && CurrentFeed < feeds.Length && feeds[CurrentFeed].camera)
            feeds[CurrentFeed].camera.enabled = true;
        if (feedImage) feedImage.color = Color.white;
        SetSignalLoss(false);
        globalSignalLossRoutine = null;
    }

    void CancelGlobalSignalLoss()
    {
        if (globalSignalLossRoutine != null)
            StopCoroutine(globalSignalLossRoutine);
        globalSignalLossRoutine = null;
        globalSignalLoss = false;
        if (feedImage) feedImage.color = Color.white;
    }

    public void Glitch(float duration = 0.45f, float strength = 0.7f)
    {
        if (!IsOpen || noiseObj == null) return;
        iTween.Stop(noiseObj);
        iTween.ValueTo(noiseObj, iTween.Hash(
            "from", strength, "to", staticIdle, "time", duration,
            "easetype", iTween.EaseType.easeOutQuad,
            "onupdate", "OnNoiseAlpha", "onupdatetarget", gameObject));
        PlayOnce(switchSound);
    }

    void OnNoiseAlpha(float a)
    {
        noiseImage.color = new Color(1f, 1f, 1f, a);
    }

    void Step(int dir)
    {
        int n = feeds.Length;
        SetFeed((CurrentFeed + dir + n) % n, true);
    }

    void SetFeed(int index, bool withStatic)
    {
        if (index == CurrentFeed) return;
        int old = CurrentFeed;

        if (old >= 0 && feeds[old].camera) feeds[old].camera.enabled = false;
        CurrentFeed = index;
        if (feeds[index].camera) feeds[index].camera.enabled = !globalSignalLoss;

        SetSignalLoss(globalSignalLoss);
        if (feedImage) feedImage.color = globalSignalLoss ? Color.black : Color.white;
        RefreshTexts();

        if (withStatic)
        {
            PlayOnce(switchSound);
            iTween.Stop(noiseObj);
            iTween.ValueTo(noiseObj, iTween.Hash(
                "from", switchBurst, "to", staticIdle, "time", switchStaticTime,
                "easetype", iTween.EaseType.easeOutQuad,
                "onupdate", "OnNoiseAlpha", "onupdatetarget", gameObject));
        }

        FeedChanged?.Invoke(old, index);
    }

    void TickScreen()
    {
        if (clock >= nextNoise)
        {
            nextNoise = clock + noiseRefresh;
            for (int i = 0; i < noisePixels.Length; i++)
            {
                byte v = NextNoise();
                noisePixels[i] = new Color32(v, v, v, 255);
            }
            noiseTex.SetPixels32(noisePixels);
            noiseTex.Apply(false);
        }

        recText.alpha = Mathf.Repeat(clock, 1f) < 0.6f ? 1f : 0.15f;
        if (signalLoss && signalText)
            signalText.alpha = Mathf.Repeat(clock * 2.3f, 1f) < 0.7f ? 1f : 0.2f;

        TimeSpan t = TimeSpan.FromSeconds(clock);
        timeText.text = $"N{GameState.Night}  {((int)t.TotalHours) % 24:00}:{t.Minutes:00}:{t.Seconds:00}";
    }

    void RefreshTexts()
    {
        if (!labelText) return;
        bool en = Loc.Language == Loc.English;
        promptText.text = Loc.T("prompt.cctv");
        hintText.text = Loc.T("cctv.hint");
        recText.text = "[ REC ]";
        if (signalText)
            signalText.text = GameState.Night == 3 ? "NO SIGNAL" : Loc.T("cctv.noSignal");
        if (CurrentFeed >= 0 && feeds != null && CurrentFeed < feeds.Length)
        {
            CctvFeed f = feeds[CurrentFeed];
            labelText.text = $"CAM {CurrentFeed + 1}  -  {(en ? f.labelEn : f.labelId)}";
        }
    }

    void PlayOnce(AudioClip clip)
    {
        if (clip) sfx.PlayOneShot(clip, sfxVolume);
    }

    void BuildUi()
    {
        var canvasObj = new GameObject("CCTVCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        panelObj = new GameObject("CCTVPanel", typeof(RectTransform), typeof(CanvasGroup));
        panelObj.transform.SetParent(canvasObj.transform, false);
        panelRect = panelObj.GetComponent<RectTransform>();
        Stretch(panelRect);
        panelGroup = panelObj.GetComponent<CanvasGroup>();
        panelGroup.blocksRaycasts = false;
        panelGroup.interactable = false;

        var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
        black.transform.SetParent(panelObj.transform, false);
        Stretch(black.GetComponent<RectTransform>());
        var blackImage = black.GetComponent<Image>();
        blackImage.color = Color.black;
        blackImage.raycastTarget = false;

        var feedObj = new GameObject("Feed", typeof(RectTransform), typeof(RawImage));
        feedObj.transform.SetParent(panelObj.transform, false);
        Stretch(feedObj.GetComponent<RectTransform>());
        feedImage = feedObj.GetComponent<RawImage>();
        feedImage.texture = rt;
        feedImage.raycastTarget = false;

        noiseObj = new GameObject("Noise", typeof(RectTransform), typeof(RawImage));
        noiseObj.transform.SetParent(panelObj.transform, false);
        Stretch(noiseObj.GetComponent<RectTransform>());
        noiseImage = noiseObj.GetComponent<RawImage>();
        noiseImage.texture = noiseTex;
        noiseImage.color = new Color(1f, 1f, 1f, staticIdle);
        noiseImage.raycastTarget = false;

        labelText = MakeText(panelObj.transform, "Label", TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -45f), new Vector2(900f, 80f), 44f);
        recText = MakeText(panelObj.transform, "Rec", TextAlignmentOptions.TopRight,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-60f, -45f), new Vector2(400f, 80f), 44f);
        recText.color = new Color(0.9f, 0.1f, 0.1f, 1f);
        timeText = MakeText(panelObj.transform, "Time", TextAlignmentOptions.BottomLeft,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(60f, 45f), new Vector2(700f, 80f), 40f);
        hintText = MakeText(panelObj.transform, "Hint", TextAlignmentOptions.Bottom,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(1000f, 70f), 32f);
        hintText.color = new Color(1f, 1f, 1f, 0.7f);

        signalText = MakeText(panelObj.transform, "Signal", TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 120f), 80f);
        signalText.color = new Color(0.95f, 0.95f, 0.95f, 1f);
        signalText.characterSpacing = 12f;
        signalText.gameObject.SetActive(false);

        promptText = MakeText(canvasObj.transform, "Prompt", TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 220f), new Vector2(800f, 80f), 40f);
        promptText.gameObject.SetActive(false);

        panelObj.SetActive(false);
    }

    TMP_Text MakeText(Transform parent, string objName, TextAlignmentOptions align,
        Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, float fontSize)
    {
        var go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = anchor;
        r.anchorMax = anchor;
        r.pivot = pivot;
        r.anchoredPosition = pos;
        r.sizeDelta = size;

        TMP_Text t = go.GetComponent<TMP_Text>();
        if (font) t.font = font;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = new Color(0.9f, 0.95f, 0.9f, 1f);
        t.raycastTarget = false;
        return t;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
