using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance;

    [Header("Grup")]
    public GameObject hudExplore;
    public GameObject hudSeated;
    public GameObject panelResult;

    [Header("Explore")]
    public TMP_Text objectiveText;

    [Header("Seated")]
    public Image[] shieldIcons;
    public TMP_Text scoreText;
    public Color shieldOn = new Color(0.3f, 0.85f, 1f, 1f);
    public Color shieldOff = new Color(0.25f, 0.25f, 0.25f, 0.6f);

    [Header("Result")]
    public TMP_Text resultTitle;
    public TMP_Text resultScore;
    public TMP_Text resultShield;
    public TMP_Text resultTip;

    [Header("Tampilan")]
    public TMP_FontAsset displayFont;
    public TMP_FontAsset interfaceFont;

    [Header("Panel hasil")]
    [Tooltip("Tampilkan skor sebagai angka ketiga. Skor = 10 x jawaban benar, jadi sebenarnya mengulang angka Correct")]
    public bool showScoreStat = false;
    [Tooltip("Tampilkan deret titik hijau/merah per panggilan di bawah angka")]
    public bool showCallTrail = false;

    [Header("Scene")]
    public string gameSceneName = "NoCallerID";
    public string menuSceneName = "MainMenu";

    static readonly Vector2 ResultCardSize = new Vector2(1040f, 800f);
    static readonly Color Accent = new Color(0.62f, 0.16f, 0.2f, 1f);
    static readonly Color WinColor = new Color(0.86f, 0.77f, 0.57f, 1f);
    static readonly Color LoseColor = new Color(0.82f, 0.28f, 0.31f, 1f);
    static readonly Color Ivory = new Color(0.93f, 0.91f, 0.86f, 1f);
    static readonly Color Muted = new Color(0.62f, 0.64f, 0.68f, 1f);
    static readonly Color OkColor = new Color(0.5f, 0.82f, 0.6f, 1f);
    static readonly Color BadColor = new Color(0.88f, 0.39f, 0.42f, 1f);

    Coroutine objectiveRoutine;
    Coroutine introRoutine;
    TMP_Text debriefHeader;
    TMP_Text debriefList;
    int lastScore;
    int lastShields = 3;

    // ---------- Panel hasil (dibuat lewat kode) ----------
    readonly List<Image> accentBars = new List<Image>();
    RectTransform summaryRoot;
    RectTransform detailsRoot;
    RectTransform chipsRoot;
    RectTransform lessonRoot;
    RectTransform shieldsStat;
    RectTransform correctStat;
    RectTransform scoreStat;
    Image shieldIcon;
    int shieldMax = 3;
    TMP_Text subtitleText;
    TMP_Text shieldsCaption;
    TMP_Text shieldsValue;
    TMP_Text correctValue;
    TMP_Text correctCaption;
    TMP_Text scoreValue;
    TMP_Text scoreCaption;
    TMP_Text lessonHeader;
    TMP_Text lessonText;
    Button primaryButton;
    Button detailsButton;
    TMP_Text detailsLabel;
    bool detailsOpen;

    void Start()
    {
        if (!GameState.WakeAtDesk) ShowObjective(Loc.T("hud.objective.enter"), 6f);
        Loc.Changed += RefreshLanguage;
    }

    void OnDestroy() => Loc.Changed -= RefreshLanguage;

    void RefreshLanguage()
    {
        SetScore(lastScore);
        if (debriefHeader) debriefHeader.text = Loc.T("hud.debriefHeader");
    }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        ApplyTypography();
        BuildResultFrame();
        ShowExplore();
        if (objectiveText) objectiveText.gameObject.SetActive(false);
    }

    void ApplyTypography()
    {
        if (displayFont && resultTitle)
        {
            resultTitle.font = displayFont;
            resultTitle.characterSpacing = 2f;
        }

        if (!interfaceFont) return;

        TMP_Text[] interfaceTexts = { objectiveText, scoreText, resultScore, resultShield, resultTip };
        foreach (TMP_Text text in interfaceTexts)
        {
            if (text) text.font = interfaceFont;
        }
    }

    // Teks dari Loc; kalau kunci belum ada di tabel, pakai teks cadangan (Inggris)
    static string T(string key, string fallback)
    {
        string s = Loc.T(key);
        return string.IsNullOrEmpty(s) || s == key ? fallback : s;
    }

    // =====================================================================
    //  PANEL HASIL: kerangka
    // =====================================================================
    void BuildResultFrame()
    {
        if (!panelResult || panelResult.transform.Find("ResultBackdrop")) return;

        // latar lebih tipis supaya adegan di belakang (pagi atau siluet) tetap terlihat
        Image backdrop = CreateImage("ResultBackdrop", panelResult.transform, new Color(0.015f, 0.02f, 0.03f, 0.58f));
        RectTransform backdropRect = (RectTransform)backdrop.transform;
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;
        backdrop.transform.SetAsFirstSibling();

        Image card = CreateImage("ResultFrame", backdrop.transform, new Color(0.035f, 0.045f, 0.06f, 0.95f));
        RectTransform cardRect = (RectTransform)card.transform;
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = ResultCardSize;
        card.raycastTarget = false;

        Outline outline = card.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.42f, 0.46f, 0.52f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        float hx = ResultCardSize.x * 0.5f - 8f;
        float hy = ResultCardSize.y * 0.5f - 8f;
        AddCornerBars(card.transform, "TopLeft", Accent, new Vector2(-hx, hy), new Vector2(70f, 3f), new Vector2(3f, 70f));
        AddCornerBars(card.transform, "TopRight", Accent, new Vector2(hx, hy), new Vector2(70f, 3f), new Vector2(3f, 70f), true);
        AddCornerBars(card.transform, "BottomLeft", Accent, new Vector2(-hx, -hy), new Vector2(70f, 3f), new Vector2(3f, 70f), false, true);
        AddCornerBars(card.transform, "BottomRight", Accent, new Vector2(hx, -hy), new Vector2(70f, 3f), new Vector2(3f, 70f), true, true);

        BuildResultContent();
    }

    // =====================================================================
    //  PANEL HASIL: isi
    //  Tampilan ringkas:  judul, kalimat penutup, 3 angka (perisai, benar, skor),
    //                     deret panggilan, satu pelajaran utama, tombol.
    //  Tombol "Details" membuka rincian lengkap tiap panggilan.
    // =====================================================================
    void BuildResultContent()
    {
        Transform box = resultTitle ? resultTitle.transform.parent : null;
        if (!box) return;

        ((RectTransform)box).sizeDelta = ResultCardSize - new Vector2(20f, 20f);

        // judul
        if (resultTitle)
        {
            resultTitle.enableAutoSizing = false;
            resultTitle.fontSize = 72f;
            resultTitle.alignment = TextAlignmentOptions.Center;
            Place(resultTitle.rectTransform, new Vector2(900f, 90f), new Vector2(0f, 310f));
        }

        summaryRoot = CreateGroup("ResultSummary", box);
        detailsRoot = CreateGroup("ResultDetails", box);

        // ---- ringkasan ----
        subtitleText = CreateText("Subtitle", summaryRoot, 30f, new Color(0.82f, 0.79f, 0.72f));
        subtitleText.alignment = TextAlignmentOptions.Center;
        Place(subtitleText.rectTransform, new Vector2(900f, 44f), new Vector2(0f, 240f));

        shieldsStat = CreateStat(summaryRoot, "StatShields");
        shieldMax = shieldIcons != null && shieldIcons.Length > 0 ? shieldIcons.Length : 3;
        shieldIcon = BuildShieldIcon(shieldsStat);
        shieldsValue = CreateStatValue(shieldsStat);
        Place(shieldsValue.rectTransform, new Vector2(150f, 76f), new Vector2(48f, 24f));
        shieldsCaption = CreateCaption(shieldsStat);

        correctStat = CreateStat(summaryRoot, "StatCorrect");
        correctValue = CreateStatValue(correctStat);
        correctCaption = CreateCaption(correctStat);

        scoreStat = CreateStat(summaryRoot, "StatScore");
        scoreValue = CreateStatValue(scoreStat);
        scoreCaption = CreateCaption(scoreStat);

        chipsRoot = CreateGroup("Chips", summaryRoot);

        lessonRoot = CreateGroup("Lesson", summaryRoot);
        lessonHeader = CreateText("LessonHeader", lessonRoot, 22f, Accent);
        lessonHeader.alignment = TextAlignmentOptions.Center;
        lessonHeader.characterSpacing = 6f;
        Place(lessonHeader.rectTransform, new Vector2(900f, 32f), new Vector2(0f, -75f));
        lessonText = CreateText("LessonText", lessonRoot, 30f, Ivory);
        lessonText.alignment = TextAlignmentOptions.Center;
        lessonText.enableAutoSizing = true;
        lessonText.fontSizeMin = 22f;
        lessonText.fontSizeMax = 30f;
        Place(lessonText.rectTransform, new Vector2(900f, 120f), new Vector2(0f, -160f));

        // ---- rincian (dibuka lewat tombol Details) ----
        debriefHeader = CreateText("DebriefHeader", detailsRoot, 24f, Accent);
        debriefHeader.text = Loc.T("hud.debriefHeader");
        debriefHeader.alignment = TextAlignmentOptions.Center;
        debriefHeader.characterSpacing = 6f;
        Place(debriefHeader.rectTransform, new Vector2(900f, 36f), new Vector2(0f, 222f));

        debriefList = CreateText("DebriefList", detailsRoot, 28f, Ivory);
        debriefList.alignment = TextAlignmentOptions.TopLeft;
        debriefList.enableAutoSizing = true;
        debriefList.fontSizeMin = 20f;
        debriefList.fontSizeMax = 28f;
        debriefList.paragraphSpacing = 6f;
        Place(debriefList.rectTransform, new Vector2(940f, 420f), new Vector2(0f, -25f));

        StyleResultButtons(box);
        detailsRoot.gameObject.SetActive(false);
    }

    // Tombol Play Again jadi tombol utama (besar, berwarna), Menu jadi tombol sekunder.
    // Tombol utama dikenali dari namanya (replay, again, ulang, retry, restart); kalau tidak ada, tombol pertama.
    void StyleResultButtons(Transform box)
    {
        Button primary = null;
        var others = new List<Button>();
        foreach (Button button in box.GetComponentsInChildren<Button>(true))
        {
            string n = button.name.ToLowerInvariant();
            bool isPrimary = n.Contains("replay") || n.Contains("again") || n.Contains("ulang")
                             || n.Contains("retry") || n.Contains("restart");
            if (!primary && isPrimary) primary = button;
            else others.Add(button);
        }
        if (!primary && others.Count > 0)
        {
            primary = others[0];
            others.RemoveAt(0);
        }

        const float primaryWidth = 340f;
        const float secondaryWidth = 220f;
        const float gap = 24f;
        const float height = 70f;
        const float y = -295f;

        float total = (primary ? primaryWidth : 0f) + others.Count * (secondaryWidth + gap) - (primary ? 0f : gap);
        float cursor = -total * 0.5f;

        if (primary)
        {
            Place((RectTransform)primary.transform, new Vector2(primaryWidth, height), new Vector2(cursor + primaryWidth * 0.5f, y));
            cursor += primaryWidth + gap;
            StyleLabels(primary, Ivory, 30f);
        }
        foreach (Button other in others)
        {
            Place((RectTransform)other.transform, new Vector2(secondaryWidth, height), new Vector2(cursor + secondaryWidth * 0.5f, y));
            cursor += secondaryWidth + gap;
            if (other.image) other.image.color = new Color32(40, 48, 58, 255);
            StyleLabels(other, new Color32(232, 229, 219, 255), 28f);
        }
        primaryButton = primary;

        // tombol kecil untuk membuka rincian
        detailsButton = CreateButton("DetailsButton", box, T("hud.details", "DETAILS"),
            new Vector2(170f, 34f), new Vector2(0f, -362f), new Color(0.16f, 0.19f, 0.24f, 0.9f), 20f, out detailsLabel);
        detailsLabel.color = Muted;
        detailsLabel.characterSpacing = 4f;
        detailsButton.onClick.AddListener(() => SetDetails(!detailsOpen));
        detailsButton.gameObject.SetActive(false);
    }

    void StyleLabels(Button button, Color color, float size)
    {
        foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
        {
            label.color = color;
            label.enableAutoSizing = false;
            label.fontSize = size;
            label.characterSpacing = 2f;
            if (interfaceFont) label.font = interfaceFont;
        }
    }

    void SetDetails(bool on)
    {
        detailsOpen = on;
        if (summaryRoot) summaryRoot.gameObject.SetActive(!on);
        if (detailsRoot) detailsRoot.gameObject.SetActive(on);
        if (detailsLabel) detailsLabel.text = on ? T("hud.back", "BACK") : T("hud.details", "DETAILS");
    }

    // =====================================================================
    //  Elemen pembangun
    // =====================================================================
    RectTransform CreateGroup(string objectName, Transform parent)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    RectTransform CreateStat(Transform parent, string objectName)
    {
        RectTransform rect = CreateGroup(objectName, parent);
        Place(rect, new Vector2(300f, 140f), new Vector2(0f, 105f));
        return rect;
    }

    TMP_Text CreateStatValue(Transform parent)
    {
        TMP_Text value = CreateText("Value", parent, 58f, Ivory);
        value.fontStyle = FontStyles.Bold;
        value.alignment = TextAlignmentOptions.Center;
        Place(value.rectTransform, new Vector2(300f, 76f), new Vector2(0f, 24f));
        return value;
    }

    TMP_Text CreateCaption(Transform parent)
    {
        TMP_Text caption = CreateText("Caption", parent, 22f, Muted);
        caption.alignment = TextAlignmentOptions.Center;
        caption.characterSpacing = 6f;
        Place(caption.rectTransform, new Vector2(300f, 30f), new Vector2(0f, -34f));
        return caption;
    }

    // Satu ikon perisai; angka sisa perisai ditaruh di sampingnya
    Image BuildShieldIcon(Transform parent)
    {
        Image icon = CreateImage("ShieldIcon", parent, Color.white);
        icon.preserveAspect = true;
        Place((RectTransform)icon.transform, new Vector2(72f, 72f), new Vector2(-60f, 24f));
        return icon;
    }

    Button CreateButton(string objectName, Transform parent, string label, Vector2 size, Vector2 position,
                        Color fill, float fontSize, out TMP_Text labelText)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, size, position);

        Image image = go.GetComponent<Image>();
        image.color = fill;
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;

        labelText = CreateText("Label", go.transform, fontSize, Color.white);
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.text = label;
        RectTransform labelRect = labelText.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        return button;
    }

    TMP_Text CreateText(string objectName, Transform parent, float size, Color color)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.layer = parent.gameObject.layer;
        textObject.transform.SetParent(parent, false);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        if (interfaceFont) text.font = interfaceFont;
        text.fontSize = size;
        text.color = color;
        text.raycastTarget = false;
        text.richText = true;
        return text;
    }

    static void Place(RectTransform rect, Vector2 size, Vector2 position)
    {
        if (!rect) return;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    static void SetX(RectTransform rect, float x)
    {
        Vector2 p = rect.anchoredPosition;
        p.x = x;
        rect.anchoredPosition = p;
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

    Image CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.layer = parent.gameObject.layer;
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    void AddFrameBar(Transform parent, string objectName, Color color, Vector2 size, Vector2 position)
    {
        Image bar = CreateImage(objectName, parent, color);
        RectTransform rect = (RectTransform)bar.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        accentBars.Add(bar);   // warnanya diganti sesuai menang (emas) atau kalah (merah)
    }

    void AddCornerBars(Transform parent, string objectName, Color color, Vector2 corner, Vector2 horizontalSize, Vector2 verticalSize, bool right = false, bool bottom = false)
    {
        float xDirection = right ? -1f : 1f;
        float yDirection = bottom ? 1f : -1f;
        AddFrameBar(parent, objectName + "Horizontal", color, horizontalSize, corner + new Vector2(xDirection * horizontalSize.x * 0.5f, 0f));
        AddFrameBar(parent, objectName + "Vertical", color, verticalSize, corner + new Vector2(0f, yDirection * verticalSize.y * 0.5f));
    }

    // ---------- Mode HUD ----------
    public void ShowExplore()
    {
        hudExplore.SetActive(true);
        hudSeated.SetActive(false);
        panelResult.SetActive(false);
    }

    public void ShowSeated()
    {
        hudExplore.SetActive(false);
        hudSeated.SetActive(true);
        panelResult.SetActive(false);
        SetScore(GameState.Score);
        SetShields(GameState.Shield);
    }

    // ---------- Isi HUD ----------
    public void SetScore(int score)
    {
        lastScore = score;
        if (scoreText) scoreText.text = Loc.T("hud.score", score);
    }

    public void SetShields(int count)
    {
        for (int i = 0; i < shieldIcons.Length; i++)
        {
            Image icon = shieldIcons[i];
            bool on = i < count;
            bool justBroke = !on && i < lastShields;

            if (justBroke)
            {
                StartCoroutine(BreakShield(icon));
            }
            else if (on)
            {
                icon.enabled = true;
                icon.color = shieldOn;
                icon.rectTransform.localScale = Vector3.one;
            }
            else
            {
                icon.enabled = false;
            }
        }
        lastShields = count;
    }

    IEnumerator BreakShield(Image icon)
    {
        const float duration = 0.5f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = t / duration;
            icon.color = new Color(1f, 0.2f, 0.2f, 1f - k);
            icon.rectTransform.localScale = Vector3.one * (1f + k * 0.4f);
            yield return null;
        }
        icon.rectTransform.localScale = Vector3.one;
        icon.enabled = false;
    }

    public void ShowObjective(string text, float duration = 5f)
    {
        if (objectiveRoutine != null) StopCoroutine(objectiveRoutine);
        objectiveRoutine = StartCoroutine(ObjectiveRoutine(text, duration));
    }

    IEnumerator ObjectiveRoutine(string text, float duration)
    {
        objectiveText.text = text;
        objectiveText.gameObject.SetActive(true);
        yield return new WaitForSeconds(duration);
        objectiveText.gameObject.SetActive(false);
    }

    // =====================================================================
    //  HASIL
    // =====================================================================
    public void ShowResult(bool win, int score, int shields, string tip, IReadOnlyList<CallRecord> history = null)
    {
        hudSeated.SetActive(false);
        panelResult.SetActive(true);

        Color theme = win ? WinColor : LoseColor;
        resultTitle.text = Loc.T(win ? "hud.win" : "hud.lose");
        resultTitle.color = theme;
        resultTitle.alignment = TextAlignmentOptions.Center;

        if (summaryRoot)
        {
            // tampilan baru: teks lama disembunyikan, diganti ringkasan
            if (resultScore) resultScore.gameObject.SetActive(false);
            if (resultShield) resultShield.gameObject.SetActive(false);
            if (resultTip) resultTip.gameObject.SetActive(false);
            PopulateResult(win, score, shields, tip, history, theme);
        }
        else
        {
            // cadangan kalau kerangka baru tidak terbentuk: tampilan teks sederhana
            if (resultScore) { resultScore.text = Loc.T("hud.score", score); resultScore.alignment = TextAlignmentOptions.Center; }
            if (resultShield) { resultShield.text = Loc.T("hud.shieldsLeft", shields); resultShield.alignment = TextAlignmentOptions.Center; }
            if (resultTip) { resultTip.text = tip; resultTip.alignment = TextAlignmentOptions.Center; }
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void PopulateResult(bool win, int score, int shields, string tip, IReadOnlyList<CallRecord> history, Color theme)
    {
        bool hasHistory = history != null && history.Count > 0;
        int total = hasHistory ? history.Count : 0;
        int correct = 0;
        int firstWrong = -1;
        int scamWrong = -1;   // panggilan penipuan (punya red flag) yang dijawab salah
        for (int i = 0; i < total; i++)
        {
            if (history[i].correct) { correct++; continue; }
            if (firstWrong < 0) firstWrong = i;
            if (scamWrong < 0 && history[i].flagsTotal > 0) scamWrong = i;
        }
        int lessonIndex = scamWrong >= 0 ? scamWrong : firstWrong;

        // warna tema: emas kalau menang, merah kalau kalah
        foreach (Image bar in accentBars)
            if (bar) bar.color = theme;
        if (lessonHeader) lessonHeader.color = theme;
        if (debriefHeader) debriefHeader.color = theme;
        if (primaryButton)
        {
            if (primaryButton.image) primaryButton.image.color = win ? WinColor : Accent;
            foreach (TMP_Text label in primaryButton.GetComponentsInChildren<TMP_Text>(true))
                label.color = win ? new Color(0.08f, 0.07f, 0.06f, 1f) : Ivory;
        }

        // kalimat penutup
        subtitleText.text = win
            ? T("hud.winLine", "Dawn breaks. You stayed safe tonight.")
            : T("hud.loseLine", "The line went dead.");

        // perisai (memakai gambar perisai dari HUD)
        Sprite sprite = null;
        if (shieldIcons != null)
        {
            foreach (Image icon in shieldIcons)
            {
                if (icon && icon.sprite) { sprite = icon.sprite; break; }
            }
        }
        // satu ikon perisai (warna asli gambar, merah terang) dan angka sisa di sampingnya
        shieldIcon.sprite = sprite;
        shieldIcon.color = Color.white;
        shieldIcon.rectTransform.localScale = Vector3.zero;   // muncul di animasi
        shieldsValue.text = Mathf.Clamp(shields, 0, shieldMax) + "/" + shieldMax;
        shieldsValue.color = shields > 0 ? Ivory : theme;
        shieldsCaption.text = T("hud.shieldsLabel", "SHIELDS");

        // angka: perisai, benar, skor
        bool showScore = showScoreStat || !hasHistory;
        correctStat.gameObject.SetActive(hasHistory);
        scoreStat.gameObject.SetActive(showScore);

        var stats = new List<RectTransform> { shieldsStat };
        if (hasHistory) stats.Add(correctStat);
        if (showScore) stats.Add(scoreStat);
        float spacing = stats.Count >= 3 ? 310f : 360f;
        for (int i = 0; i < stats.Count; i++)
            SetX(stats[i], (i - (stats.Count - 1) * 0.5f) * spacing);

        if (hasHistory)
        {
            correctValue.text = correct + "/" + total;
            correctValue.color = correct == total ? WinColor : Ivory;
            correctCaption.text = T("hud.correctLabel", "CORRECT");
        }
        scoreValue.text = "0";
        scoreCaption.text = T("hud.scoreLabel", "SCORE");

        // deret panggilan (opsional)
        bool trail = showCallTrail && hasHistory;
        chipsRoot.gameObject.SetActive(trail);
        if (trail) BuildChips(history);
        // tanpa deret panggilan, pelajaran naik mengisi ruang kosong
        lessonRoot.anchoredPosition = new Vector2(0f, trail ? 0f : 60f);

        // satu pelajaran utama: kesalahan pertama, atau tips umum kalau semua benar
        bool mistake = lessonIndex >= 0 && !string.IsNullOrEmpty(history[lessonIndex].lesson);
        string lesson = mistake ? history[lessonIndex].lesson : tip;
        lessonRoot.gameObject.SetActive(!string.IsNullOrEmpty(lesson));
        lessonHeader.text = mistake ? T("hud.keyLesson", "KEY LESSON") : T("hud.remember", "REMEMBER");
        lessonText.text = lesson;

        // rincian lengkap (di balik tombol Details)
        if (debriefList) debriefList.text = hasHistory ? BuildDebrief(history) : "";
        if (debriefHeader) debriefHeader.text = Loc.T("hud.debriefHeader");
        if (detailsButton) detailsButton.gameObject.SetActive(hasHistory);
        SetDetails(false);

        if (introRoutine != null) StopCoroutine(introRoutine);
        introRoutine = StartCoroutine(ResultIntro(score));
    }

    void BuildChips(IReadOnlyList<CallRecord> history)
    {
        for (int i = chipsRoot.childCount - 1; i >= 0; i--)
            Destroy(chipsRoot.GetChild(i).gameObject);

        if (history == null || history.Count == 0) return;

        int n = history.Count;
        float width = Mathf.Min(196f, 940f / n);
        for (int i = 0; i < n; i++)
        {
            CallRecord record = history[i];
            RectTransform chip = CreateGroup("Chip" + (i + 1), chipsRoot);
            Place(chip, new Vector2(width, 40f), new Vector2((i - (n - 1) * 0.5f) * width, -5f));

            Image dot = CreateImage("Dot", chip, record.correct ? OkColor : BadColor);
            Place((RectTransform)dot.transform, new Vector2(14f, 14f), new Vector2(-width * 0.5f + 12f, 0f));

            TMP_Text label = CreateText("Name", chip, 24f, Ivory);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.enableAutoSizing = true;
            label.fontSizeMin = 16f;
            label.fontSizeMax = 24f;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.text = record.caller;
            Place(label.rectTransform, new Vector2(width - 30f, 40f), new Vector2(10f, 0f));
        }
    }

    // Muncul pelan (fade), perisai satu per satu, skor naik dari 0. Memakai waktu asli,
    // jadi tetap jalan walau Time.timeScale = 0.
    IEnumerator ResultIntro(int score)
    {
        CanvasGroup group = panelResult.GetComponent<CanvasGroup>();
        if (!group) group = panelResult.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        const float fadeTime = 0.45f;
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.SmoothStep(0f, 1f, t / fadeTime);
            yield return null;
        }
        group.alpha = 1f;

        StartCoroutine(PopIcon(shieldIcon, 0f));

        if (score <= 0)
        {
            scoreValue.text = "0";
            yield break;
        }

        float duration = Mathf.Clamp(score * 0.04f, 0.3f, 1.2f);
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            scoreValue.text = Mathf.RoundToInt(Mathf.Lerp(0f, score, t / duration)).ToString();
            yield return null;
        }
        scoreValue.text = score.ToString();
    }

    IEnumerator PopIcon(Image icon, float delay)
    {
        icon.rectTransform.localScale = Vector3.zero;
        yield return new WaitForSecondsRealtime(delay);

        const float time = 0.25f;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            float k = t / time;
            float s = k < 0.7f
                ? Mathf.Lerp(0f, 1.2f, k / 0.7f)
                : Mathf.Lerp(1.2f, 1f, (k - 0.7f) / 0.3f);
            icon.rectTransform.localScale = Vector3.one * s;
            yield return null;
        }
        icon.rectTransform.localScale = Vector3.one;
    }

    public void OnReplay()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
    }

    public void OnMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(menuSceneName, LoadSceneMode.Single);
    }

    // ---------- Tes cepat dari Inspector (hanya saat Play) ----------
    // Dikunci: kalau dijalankan di Edit mode, tes ini membuat objek UI yang tersimpan di scene.
    bool PlayOnly()
    {
        if (Application.isPlaying) return true;
        Debug.LogWarning("Tes ini hanya boleh dijalankan saat Play. Tekan Play dulu, baru klik kanan komponen.");
        return false;
    }

    [ContextMenu("Test Seated")] void TestSeated() { if (PlayOnly()) ShowSeated(); }
    [ContextMenu("Test Lose 1")] void TestLose1() { if (PlayOnly()) { SetShields(2); SetScore(10); } }
    [ContextMenu("Test Menang")] void TestWin() { if (PlayOnly()) ShowResult(true, 30, 2, "Jangan pernah berikan OTP."); }
    [ContextMenu("Test Kalah")] void TestLose() { if (PlayOnly()) ShowResult(false, 10, 0, "Verifikasi lewat nomor resmi."); }
}