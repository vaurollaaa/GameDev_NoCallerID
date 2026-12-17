using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public enum ResultKind { NightComplete, Win, Lose }

// Data yang dititipkan dari scene gameplay (NoCallerID) ke scene hasil (ResultScene).
// Nilai awal = contoh, supaya scene ini bisa dites langsung dengan menekan Play di ResultScene.
public static class ResultData
{
    public const string ResultSceneName = "ResultScene";
    public static string GameSceneName = "Night1";
    public static string MenuSceneName = "MainMenu";

    public static ResultKind Kind = ResultKind.NightComplete;
    public static int Night = 1;
    public static int Calls = 3;
    public static int Correct = 2;
    public static int Shield = 2;
    public static int Score = 26;
    public static string Tip = "";
    public static List<CallRecord> History = new List<CallRecord>();
    public static Sprite ShieldSprite;

    static void GrabShieldSprite()
    {
        if (HUDManager.Instance == null || HUDManager.Instance.shieldIcons == null) return;
        foreach (Image icon in HUDManager.Instance.shieldIcons)
        {
            if (icon && icon.sprite) { ShieldSprite = icon.sprite; return; }
        }
    }

    // Dipanggil NightFlow sebelum pindah ke scene hasil malam
    public static void CaptureNight(int night)
    {
        Kind = ResultKind.NightComplete;
        Night = night;
        Calls = GameState.CallCount;
        Correct = GameState.NightCorrect;
        Shield = GameState.Shield;
        Score = GameState.Score;
        GrabShieldSprite();
    }

    // Dipanggil PhoneCallManager sebelum pindah ke scene hasil akhir (menang / kalah)
    public static void CaptureEnd(bool win, int score, int shields, string tip, IReadOnlyList<CallRecord> history)
    {
        Kind = win ? ResultKind.Win : ResultKind.Lose;
        Night = GameState.Night;
        Shield = shields;
        Score = score;
        Tip = tip;
        History = history != null ? new List<CallRecord>(history) : new List<CallRecord>();
        GrabShieldSprite();
    }
}

public class ResultScene : MonoBehaviour
{
    [Header("Font (kosong = font default TMP)")]
    public TMP_FontAsset font;

    [Header("Tampilan")]
    public Color backgroundColor = new Color(0.015f, 0.02f, 0.03f, 1f);
    public float introBlackHold = 0.25f;
    public float fadeTime = 0.7f;

    [Header("Audio (opsional)")]
    public AudioClip ambienceClip;
    public AudioClip showClip;
    public AudioClip clickClip;
    [Range(0f, 1f)] public float ambienceVolume = 0.35f;
    [Range(0f, 1f)] public float sfxVolume = 0.9f;

    static readonly Color Ivory = new Color(0.93f, 0.91f, 0.86f, 1f);
    static readonly Color Muted = new Color(0.62f, 0.64f, 0.68f, 1f);
    static readonly Color Accent = new Color32(58, 68, 80, 255);
    static readonly Color WinColor = new Color(0.86f, 0.77f, 0.57f, 1f);
    static readonly Color LoseColor = new Color(0.82f, 0.28f, 0.31f, 1f);
    static readonly Color CardColor = new Color(0.035f, 0.045f, 0.06f, 0.96f);
    static readonly Color OutlineColor = new Color(0.42f, 0.46f, 0.52f, 0.9f);

    Image blackImage;
    GameObject cardObj;
    CanvasGroup cardGroup;
    RectTransform cardRect;

    // mode hasil akhir
    RectTransform summaryRoot, detailsRoot;
    RectTransform shieldIconRect;
    TMP_Text scoreValue, detailsLabel;
    bool detailsOpen;
    int targetScore;

    AudioSource sfx, music;
    Button primaryButton;
    bool busy;

    static string T(string id, string en) => Loc.Language == Loc.English ? en : id;

    static string TL(string key, string fallback)
    {
        string s = Loc.T(key);
        return string.IsNullOrEmpty(s) || s == key ? fallback : s;
    }

    // ------------------------------------------------------------------
    void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        EnsureCamera();
        EnsureEventSystem();
    }

    void Start()
    {
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;

        if (ambienceClip)
        {
            music = gameObject.AddComponent<AudioSource>();
            music.clip = ambienceClip;
            music.loop = true;
            music.volume = ambienceVolume;
            music.spatialBlend = 0f;
            music.Play();
        }

        BuildCanvas();
        if (ResultData.Kind == ResultKind.NightComplete) BuildNightCard();
        else BuildEndCard(ResultData.Kind == ResultKind.Win);

        StartCoroutine(Intro());
    }

    void Update()
    {
        if (busy || primaryButton == null || !primaryButton.interactable) return;
        var kb = Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            primaryButton.onClick.Invoke();
    }

    void EnsureCamera()
    {
        Camera cam = Camera.main;
        if (!cam) cam = FindAnyObjectByType<Camera>();
        if (!cam)
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            cam = go.GetComponent<Camera>();
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = backgroundColor;
        cam.cullingMask = 0;
    }

    void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>()) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    // ------------------------------------------------------------------
    //  Alur masuk
    // ------------------------------------------------------------------
    IEnumerator Intro()
    {
        busy = true;
        blackImage.color = new Color(0f, 0f, 0f, 1f);
        yield return new WaitForSeconds(introBlackHold);
        iTween.Stop(blackImage.gameObject);
        iTween.ValueTo(blackImage.gameObject, iTween.Hash(
            "from", 1f, "to", 0f, "time", fadeTime,
            "easetype", iTween.EaseType.easeInOutQuad,
            "onupdate", "OnBlackT", "onupdatetarget", gameObject));
        yield return StartCoroutine(Tween(cardObj, 0f, 1f, 0.5f, "OnCardT", iTween.EaseType.easeOutCubic));

        cardGroup.interactable = true;
        cardGroup.blocksRaycasts = true;
        busy = false;

        if (ResultData.Kind != ResultKind.NightComplete)
        {
            Play(showClip);

            if (shieldIconRect) StartCoroutine(PopShield());
            if (targetScore > 0 && scoreValue)
                yield return StartCoroutine(Tween(scoreValue.gameObject, 0f, targetScore,
                    Mathf.Clamp(targetScore * 0.04f, 0.3f, 1.2f), "OnScoreT", iTween.EaseType.linear));
        }
    }

    IEnumerator PopShield()
    {
        shieldIconRect.localScale = Vector3.zero;
        yield return StartCoroutine(Tween(shieldIconRect.gameObject, 0f, 1f, 0.25f, "OnShieldT", iTween.EaseType.linear));
        shieldIconRect.localScale = Vector3.one;
    }

    IEnumerator GoTo(string sceneName)
    {
        if (busy) yield break;
        busy = true;
        Play(clickClip);
        cardGroup.interactable = false;
        cardGroup.blocksRaycasts = false;
        yield return StartCoroutine(Tween(cardObj, 1f, 0f, 0.35f, "OnCardT", iTween.EaseType.easeInCubic));
        iTween.Stop(blackImage.gameObject);
        iTween.ValueTo(blackImage.gameObject, iTween.Hash(
            "from", 0f, "to", 1f, "time", fadeTime,
            "easetype", iTween.EaseType.easeInOutQuad,
            "onupdate", "OnBlackT", "onupdatetarget", gameObject));
        yield return new WaitForSeconds(fadeTime);
        SceneLoader.Load(sceneName);
    }

    void OnContinue()
    {
        int targetNight = ResultData.Kind == ResultKind.NightComplete
            ? GameState.Night
            : ResultData.Kind == ResultKind.Lose ? ResultData.Night : 1;
        StartCoroutine(GoTo(SceneLoader.SceneNameForNight(targetNight)));
    }
    void OnMenu() => StartCoroutine(GoTo(ResultData.MenuSceneName));

    // ------------------------------------------------------------------
    //  iTween helpers
    // ------------------------------------------------------------------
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

    void OnCardT(float t)
    {
        cardGroup.alpha = t;
        cardRect.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, t);
    }

    void OnScoreT(float v) { if (scoreValue) scoreValue.text = Mathf.RoundToInt(v).ToString(); }

    void OnShieldT(float k)
    {
        if (!shieldIconRect) return;
        float s = k < 0.7f ? Mathf.Lerp(0f, 1.2f, k / 0.7f) : Mathf.Lerp(1.2f, 1f, (k - 0.7f) / 0.3f);
        shieldIconRect.localScale = Vector3.one * s;
    }

    void Play(AudioClip clip)
    {
        if (clip && sfx) sfx.PlayOneShot(clip, sfxVolume);
    }

    // ------------------------------------------------------------------
    //  UI (semua dibuat lewat kode, tidak perlu objek UI manual)
    // ------------------------------------------------------------------
    void BuildCanvas()
    {
        if (!font) font = TMP_Settings.defaultFontAsset;

        var canvasObj = new GameObject("ResultCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // kartu (di bawah layar hitam)
        cardObj = new GameObject("ResultCard", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        cardObj.transform.SetParent(canvasObj.transform, false);
        cardRect = (RectTransform)cardObj.transform;
        cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardObj.GetComponent<Image>().color = CardColor;
        Outline outline = cardObj.AddComponent<Outline>();
        outline.effectColor = OutlineColor;
        outline.effectDistance = new Vector2(2f, -2f);
        cardGroup = cardObj.GetComponent<CanvasGroup>();
        cardGroup.alpha = 0f;
        cardGroup.interactable = false;
        cardGroup.blocksRaycasts = false;

        // layar hitam (paling atas, untuk fade)
        var blackObj = new GameObject("Black", typeof(RectTransform), typeof(Image));
        blackObj.transform.SetParent(canvasObj.transform, false);
        Stretch((RectTransform)blackObj.transform);
        blackImage = blackObj.GetComponent<Image>();
        blackImage.color = new Color(0f, 0f, 0f, 1f);
        blackImage.raycastTarget = false;
    }

    // ----- Kartu "NIGHT X COMPLETED" (ukuran dan posisi sama seperti sebelumnya) -----
    void BuildNightCard()
    {
        cardRect.sizeDelta = new Vector2(920f, 640f);
        cardObj.GetComponent<Image>().color = CardColor;

        int night = ResultData.Night;
        int calls = ResultData.Calls;

        TMP_Text title = MakeText(cardObj.transform, "Title", 64f, Ivory, new Vector2(0f, 230f), new Vector2(840f, 90f));
        title.characterSpacing = 2f;
        title.text = T("MALAM " + night + " SELESAI", "NIGHT " + night + " COMPLETED");

        TMP_Text body = MakeText(cardObj.transform, "Body", 38f, Ivory, new Vector2(0f, 5f), new Vector2(800f, 290f));
        body.lineSpacing = 18f;
        body.text =
            T("Panggilan Ditangani", "Calls Handled") + ": " + calls + "\n" +
            T("Keputusan Benar", "Correct Decisions") + ": " + ResultData.Correct + " / " + calls + "\n" +
            T("Perisai Saat Ini", "Current Shield") + ": " + ResultData.Shield + " / " + GameState.MaxShield + "\n" +
            T("Total Skor", "Total Score") + ": " + ResultData.Score;

        primaryButton = MakeButton(cardObj.transform, "ContinueButton", T("LANJUT", "CONTINUE"),
            new Vector2(340f, 72f), new Vector2(0f, -245f), Accent, Ivory, 30f, 3f);
        primaryButton.onClick.AddListener(OnContinue);
    }

    // ----- Kartu hasil akhir "YOU SURVIVED" / "NIGHTMARE" (sama seperti panel hasil di HUD) -----
    void BuildEndCard(bool win)
    {
        cardRect.sizeDelta = new Vector2(1040f, 800f);
        cardObj.GetComponent<Image>().color = new Color(0.035f, 0.045f, 0.06f, 0.95f);

        Color theme = win ? WinColor : LoseColor;
        List<CallRecord> history = ResultData.History;
        bool hasHistory = history != null && history.Count > 0;
        int total = hasHistory ? history.Count : 0;
        int correct = 0, firstWrong = -1, scamWrong = -1;
        for (int i = 0; i < total; i++)
        {
            if (history[i].correct) { correct++; continue; }
            if (firstWrong < 0) firstWrong = i;
            if (scamWrong < 0 && history[i].flagsTotal > 0) scamWrong = i;
        }
        int lessonIndex = scamWrong >= 0 ? scamWrong : firstWrong;

        Transform box = cardObj.transform;

        TMP_Text title = MakeText(box, "Title", 72f, theme, new Vector2(0f, 310f), new Vector2(900f, 90f));
        title.characterSpacing = 2f;
        title.text = TL(win ? "hud.win" : "hud.lose", win ? "YOU SURVIVED" : "NIGHTMARE");

        summaryRoot = Group("ResultSummary", box);
        detailsRoot = Group("ResultDetails", box);

        // kalimat penutup
        TMP_Text subtitle = MakeText(summaryRoot, "Subtitle", 30f, new Color(0.82f, 0.79f, 0.72f), new Vector2(0f, 240f), new Vector2(900f, 44f));
        subtitle.text = win ? TL("hud.winLine", "Dawn breaks. You stayed safe tonight.")
                            : TL("hud.loseLine", "The line went dead.");

        // statistik: perisai, benar, (skor kalau tidak ada riwayat)
        int shieldMax = GameState.MaxShield;
        bool showScore = !hasHistory;

        RectTransform shieldsStat = Group("StatShields", summaryRoot);
        Place(shieldsStat, new Vector2(300f, 140f), new Vector2(0f, 105f));
        Image shieldImg = MakeImage("ShieldIcon", shieldsStat, Color.white);
        shieldImg.preserveAspect = true;
        shieldImg.sprite = ResultData.ShieldSprite;
        shieldImg.enabled = ResultData.ShieldSprite != null;
        shieldIconRect = (RectTransform)shieldImg.transform;
        Place(shieldIconRect, new Vector2(72f, 72f), new Vector2(-60f, 24f));
        TMP_Text shieldsValue = MakeText(shieldsStat, "Value", 58f, ResultData.Shield > 0 ? Ivory : theme, new Vector2(48f, 24f), new Vector2(150f, 76f));
        shieldsValue.fontStyle = FontStyles.Bold;
        shieldsValue.text = Mathf.Clamp(ResultData.Shield, 0, shieldMax) + "/" + shieldMax;
        TMP_Text shieldsCaption = MakeText(shieldsStat, "Caption", 22f, Muted, new Vector2(0f, -34f), new Vector2(300f, 30f));
        shieldsCaption.characterSpacing = 6f;
        shieldsCaption.text = TL("hud.shieldsLabel", "SHIELDS");

        var stats = new List<RectTransform> { shieldsStat };

        if (hasHistory)
        {
            RectTransform correctStat = Group("StatCorrect", summaryRoot);
            Place(correctStat, new Vector2(300f, 140f), new Vector2(0f, 105f));
            TMP_Text cv = MakeText(correctStat, "Value", 58f, correct == total ? WinColor : Ivory, new Vector2(0f, 24f), new Vector2(300f, 76f));
            cv.fontStyle = FontStyles.Bold;
            cv.text = correct + "/" + total;
            TMP_Text cc = MakeText(correctStat, "Caption", 22f, Muted, new Vector2(0f, -34f), new Vector2(300f, 30f));
            cc.characterSpacing = 6f;
            cc.text = TL("hud.correctLabel", "CORRECT");
            stats.Add(correctStat);
        }

        targetScore = ResultData.Score;
        if (showScore)
        {
            RectTransform scoreStat = Group("StatScore", summaryRoot);
            Place(scoreStat, new Vector2(300f, 140f), new Vector2(0f, 105f));
            scoreValue = MakeText(scoreStat, "Value", 58f, Ivory, new Vector2(0f, 24f), new Vector2(300f, 76f));
            scoreValue.fontStyle = FontStyles.Bold;
            scoreValue.text = "0";
            TMP_Text sc = MakeText(scoreStat, "Caption", 22f, Muted, new Vector2(0f, -34f), new Vector2(300f, 30f));
            sc.characterSpacing = 6f;
            sc.text = TL("hud.scoreLabel", "SCORE");
            stats.Add(scoreStat);
        }

        float spacing = stats.Count >= 3 ? 310f : 360f;
        for (int i = 0; i < stats.Count; i++)
        {
            Vector2 p = stats[i].anchoredPosition;
            p.x = (i - (stats.Count - 1) * 0.5f) * spacing;
            stats[i].anchoredPosition = p;
        }

        // satu pelajaran utama
        bool mistake = lessonIndex >= 0 && !string.IsNullOrEmpty(history[lessonIndex].lesson);
        string lesson = mistake ? history[lessonIndex].lesson : ResultData.Tip;
        if (!string.IsNullOrEmpty(lesson))
        {
            RectTransform lessonRoot = Group("Lesson", summaryRoot);
            lessonRoot.anchoredPosition = new Vector2(0f, 60f);
            TMP_Text lh = MakeText(lessonRoot, "LessonHeader", 22f, theme, new Vector2(0f, -75f), new Vector2(900f, 32f));
            lh.characterSpacing = 6f;
            lh.text = mistake ? TL("hud.keyLesson", "KEY LESSON") : TL("hud.remember", "REMEMBER");
            TMP_Text lt = MakeText(lessonRoot, "LessonText", 30f, Ivory, new Vector2(0f, -160f), new Vector2(900f, 120f));
            lt.enableAutoSizing = true;
            lt.fontSizeMin = 22f;
            lt.fontSizeMax = 30f;
            lt.text = lesson;
        }

        // rincian (di balik tombol Details)
        TMP_Text dh = MakeText(detailsRoot, "DebriefHeader", 24f, theme, new Vector2(0f, 222f), new Vector2(900f, 36f));
        dh.characterSpacing = 6f;
        dh.text = Loc.T("hud.debriefHeader");
        TMP_Text dl = MakeText(detailsRoot, "DebriefList", 28f, Ivory, new Vector2(0f, -25f), new Vector2(940f, 420f));
        dl.alignment = TextAlignmentOptions.TopLeft;
        dl.enableAutoSizing = true;
        dl.fontSizeMin = 20f;
        dl.fontSizeMax = 28f;
        dl.paragraphSpacing = 6f;
        dl.text = hasHistory ? BuildDebrief(history) : "";
        detailsRoot.gameObject.SetActive(false);

        // tombol: utama (Main Lagi / Coba Lagi) dan sekunder (Menu)
        const float primaryWidth = 340f, secondaryWidth = 220f, gap = 24f, height = 70f, y = -295f;
        float totalW = primaryWidth + secondaryWidth + gap;
        float cursor = -totalW * 0.5f;

        string primaryText = win ? T("MAIN LAGI", "PLAY AGAIN") : T("COBA LAGI", "TRY AGAIN");
        primaryButton = MakeButton(box, "ReplayButton", primaryText,
            new Vector2(primaryWidth, height), new Vector2(cursor + primaryWidth * 0.5f, y),
            win ? WinColor : Accent, win ? new Color(0.08f, 0.07f, 0.06f, 1f) : Ivory, 30f, 2f);
        primaryButton.onClick.AddListener(OnContinue);
        cursor += primaryWidth + gap;

        Button menuBtn = MakeButton(box, "MenuButton", T("MENU", "MENU"),
            new Vector2(secondaryWidth, height), new Vector2(cursor + secondaryWidth * 0.5f, y),
            new Color32(40, 48, 58, 255), new Color32(232, 229, 219, 255), 28f, 2f);
        menuBtn.onClick.AddListener(OnMenu);

        if (hasHistory)
        {
            Button details = MakeButton(box, "DetailsButton", TL("hud.details", "DETAILS"),
                new Vector2(170f, 34f), new Vector2(0f, -362f), new Color(0.16f, 0.19f, 0.24f, 0.9f), Muted, 20f, 4f);
            detailsLabel = details.GetComponentInChildren<TMP_Text>();
            details.onClick.AddListener(() => SetDetails(!detailsOpen));
        }
    }

    void SetDetails(bool on)
    {
        detailsOpen = on;
        Play(clickClip);
        if (summaryRoot) summaryRoot.gameObject.SetActive(!on);
        if (detailsRoot) detailsRoot.gameObject.SetActive(on);
        if (detailsLabel) detailsLabel.text = on ? TL("hud.back", "BACK") : TL("hud.details", "DETAILS");
    }

    static string BuildDebrief(IReadOnlyList<CallRecord> history)
    {
        var sb = new System.Text.StringBuilder();
        foreach (CallRecord record in history)
        {
            string verdict = record.correct
                ? "<color=#7fd19a>" + Loc.T("hud.correct") + "</color>"
                : "<color=#e0646b>" + Loc.T("hud.wrong") + "</color>";
            sb.Append(verdict).Append("   <b>").Append(record.caller).Append("</b>");
            if (record.flagsTotal > 0)
                sb.Append("   <size=70%><color=#e8c15a>")
                  .Append(Loc.T("hud.flags", record.flagsFound, record.flagsTotal))
                  .Append("</color></size>");
            sb.Append("\n");
            sb.Append("<size=78%><color=#b8b0a2>").Append(record.lesson).Append("</color></size>\n");
        }
        return sb.ToString().TrimEnd();
    }

    // ------------------------------------------------------------------
    //  Pembangun elemen
    // ------------------------------------------------------------------
    TMP_Text MakeText(Transform parent, string objName, float size, Color color, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = box;
        r.anchoredPosition = pos;

        TMP_Text t = go.GetComponent<TextMeshProUGUI>();
        if (font) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        t.richText = true;
        return t;
    }

    Button MakeButton(Transform parent, string objName, string label, Vector2 size, Vector2 pos,
                      Color fill, Color labelColor, float labelSize, float spacing)
    {
        var go = new GameObject(objName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = pos;

        Image img = go.GetComponent<Image>();
        img.color = fill;
        Button b = go.GetComponent<Button>();
        b.targetGraphic = img;

        TMP_Text t = MakeText(go.transform, "Label", labelSize, labelColor, Vector2.zero, size);
        t.characterSpacing = spacing;
        t.text = label;
        Stretch((RectTransform)t.transform);
        return b;
    }

    static Image MakeImage(string objName, Transform parent, Color color)
    {
        var go = new GameObject(objName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static RectTransform Group(string objName, Transform parent)
    {
        var go = new GameObject(objName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        Stretch(r);
        return r;
    }

    static void Place(RectTransform r, Vector2 size, Vector2 pos)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = pos;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
