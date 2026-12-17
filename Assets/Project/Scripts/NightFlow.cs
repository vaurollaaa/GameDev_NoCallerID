using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class NightFlow : MonoBehaviour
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

    [HideInInspector]
    public GameObject entityCctvPrefab;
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
    public float shield1DoorAngle = 20f;

    [Tooltip("Titik bayangan di luar jendela (Empty GameObject)")]
    public Transform windowFigurePoint;

    [Header("Kabut")]
    [HideInInspector]
    public HorrorFog fog;
    public HorrorFog fogPrefab;

    [Header("Audio (opsional)")]
    public AudioClip nightStartClip;

    [Tooltip("Background music yang diputar berulang selama gameplay malam.")]
    public AudioClip gameplayMusicClip;

    [Range(0f, 1f)]
    public float gameplayMusicVolume = 0.35f;
    public AudioClip pcNotifyClip;
    public AudioClip blackoutClip;
    public AudioClip fallClip;
    public AudioClip knockClip;
    public AudioClip jumpscareClip;

    [Range(0f, 1f)]
    public float sfxVolume = 0.9f;

    [SerializeField]
    private AudioClip night3KeyboardClip;

    [SerializeField]
    private AudioClip night3FallingObjectClip;

    [SerializeField]
    private AudioClip night3FallingFollowupClip;

    [SerializeField, Range(0f, 1f)]
    private float night3KeyboardVolume = 1f;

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

    [Tooltip(
        "Tidak dipakai lagi (kartu hasil pindah ke ResultScene). Kalau masih ada di scene, otomatis disembunyikan"
    )]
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
    bool debugSkipNight2Startup;
    bool titleLive;
    int titleNight = 1;
    System.Func<string> bannerTitleProvider;
    System.Func<string> bannerBodyProvider;
    CctvAnomalyDirector director;
    AudioClip staticCue;

    public bool Busy => busy;

    public void DebugSkipNight2StartupForTest()
    {
        if (GameState.Night != 2)
            return;
        debugSkipNight2Startup = true;
        doorOpenedSeen = true;
    }

    bool ConsumeNight2DebugSkip()
    {
        if (!debugSkipNight2Startup)
            return false;
        debugSkipNight2Startup = false;
        if (player)
            player.enabled = true;
        if (HUDManager.Instance)
            HUDManager.Instance.ShowExplore();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        return true;
    }

    AudioSource sfx;
    AudioSource gameplayMusic;
    bool doorOpenedSeen;
    readonly HashSet<int> seen = new HashSet<int>();

    public static string T(string id, string en) => Loc.Language == Loc.English ? en : id;

    void Awake()
    {
        Instance = this;

        if (SceneManager.sceneCount > 1)
        {
            enabled = false;
            return;
        }

#if UNITY_EDITOR
        if (
            debugStartNight > 1
            && GameState.Night == 1
            && !GameState.ResumeNextNight
            && !GameState.WakeAtDesk
        )
        {
            int startNight = Mathf.Clamp(debugStartNight, 2, GameState.TotalNights);
            int guard = 0;
            while (GameState.Night < startNight && guard++ < GameState.TotalNights)
                GameState.NextNight();

            int skippedCalls = GameState.FirstCallIndex;
            GameState.History.Clear();
            for (int i = 0; i < skippedCalls; i++)
                GameState.History.Add(new CallRecord { index = i, correct = true });
            GameState.Score = skippedCalls * 10;
            GameState.Correct = skippedCalls;

            GameState.ResumeNextNight = true;
        }
#endif

        if (HasSceneUI())
            EnsureOverlay(0f);
    }

    void Start()
    {
        ResultData.GameSceneName = gameObject.scene.name;
        if (HUDManager.Instance)
            HUDManager.Instance.gameSceneName = gameObject.scene.name;
        Loc.Changed += OnLanguageChanged;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;
        gameplayMusic = gameObject.AddComponent<AudioSource>();
        gameplayMusic.playOnAwake = false;
        gameplayMusic.loop = true;
        gameplayMusic.spatialBlend = 0f;
        staticCue = CreateStaticCue();

        if (!cctv)
            cctv = FindAnyObjectByType<CCTVSystem>();
        if (!player)
            player = FindAnyObjectByType<MaleChara>();
        if (cctv)
        {
            cctv.FeedChanged += OnFeedChanged;
            cctv.Closed += OnCctvClosed;
        }

        if (!fog && fogPrefab)
            fog = Instantiate(
                fogPrefab,
                fogPrefab.transform.position,
                fogPrefab.transform.rotation
            );

        GameObject entitySource = entityCctv ? entityCctv : entityCctvPrefab;
        if (entitySource && !entitySource.scene.IsValid())
        {
            entityCctv = Instantiate(entitySource);
            entityCctv.name = "entity_cctv_runtime";
            entityCctv.SetActive(false);
        }
        RaiseObjectiveBar();

        director = gameObject.AddComponent<CctvAnomalyDirector>();
        director.Init(this, cctv);

        if (GameState.Night == 2 && !InnerMonologue.Instance)
            new GameObject("InnerMonologue").AddComponent<InnerMonologue>();

        if (GameState.Night == 2)
        {
            ComputerInteract computerWork = ComputerInteract.Instance;
            if (!computerWork) computerWork = FindAnyObjectByType<ComputerInteract>();
            if (computerWork)
                computerWork.ConfigureNight2Work();
        }

        if (GameState.Night == 3)
        {
            EnsureNight3WorkSystems();
            InnerMonologue monologue = InnerMonologue.Instance;
            if (!monologue)
                monologue = new GameObject("InnerMonologue").AddComponent<InnerMonologue>();
        }

        if (GameState.WakeAtDesk)
            return;

        EnsureOverlay(0f);
        blackImage.color = new Color(0f, 0f, 0f, 1f);

        if (GameState.ResumeNextNight || GameState.Night > 1)
        {
            GameState.ResumeNextNight = false;
            StartCoroutine(ResumeNightIntro());
            return;
        }
        StartCoroutine(Night1Intro());
    }

    void OnDestroy()
    {
        Loc.Changed -= OnLanguageChanged;
        if (cctv)
        {
            cctv.FeedChanged -= OnFeedChanged;
            cctv.Closed -= OnCctvClosed;
        }
        if (staticCue)
            Destroy(staticCue);
        ReleaseNight3TitleBackdrop();
    }

    ObjectiveBarUI objBar;
}
