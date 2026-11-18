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

    [Header("Scene")]
    public string gameSceneName = "NoCallerID";
    public string menuSceneName = "MainMenu";

    static readonly Vector2 ResultCardSize = new Vector2(1080f, 920f);
    static readonly Color Accent = new Color(0.62f, 0.16f, 0.2f, 1f);

    Coroutine objectiveRoutine;
    TMP_Text debriefHeader;
    TMP_Text debriefList;
    int lastScore;
    int lastShields = 3;

    void Start()
    {
        ShowObjective(Loc.T("hud.objective.enter"), 6f);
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

    void BuildResultFrame()
    {
        if (!panelResult || panelResult.transform.Find("ResultBackdrop")) return;

        Image backdrop = CreateImage("ResultBackdrop", panelResult.transform, new Color(0.015f, 0.02f, 0.03f, 0.82f));
        RectTransform backdropRect = (RectTransform)backdrop.transform;
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;
        backdrop.transform.SetAsFirstSibling();

        Image card = CreateImage("ResultFrame", backdrop.transform, new Color(0.035f, 0.045f, 0.06f, 0.97f));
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
        float edge = ResultCardSize.y * 0.5f - 4f;
        AddFrameBar(card.transform, "TopAccent", Accent, new Vector2(150f, 4f), new Vector2(0f, edge));
        AddFrameBar(card.transform, "BottomAccent", Accent, new Vector2(90f, 3f), new Vector2(0f, -edge));
        AddCornerBars(card.transform, "TopLeft", Accent, new Vector2(-hx, hy), new Vector2(70f, 3f), new Vector2(3f, 70f));
        AddCornerBars(card.transform, "TopRight", Accent, new Vector2(hx, hy), new Vector2(70f, 3f), new Vector2(3f, 70f), true);
        AddCornerBars(card.transform, "BottomLeft", Accent, new Vector2(-hx, -hy), new Vector2(70f, 3f), new Vector2(3f, 70f), false, true);
        AddCornerBars(card.transform, "BottomRight", Accent, new Vector2(hx, -hy), new Vector2(70f, 3f), new Vector2(3f, 70f), true, true);

        LayoutDebrief();
    }

    // Kartu hasil diperbesar supaya muat debrief semua telepon
    void LayoutDebrief()
    {
        Transform box = resultTitle ? resultTitle.transform.parent : null;
        if (!box) return;

        ((RectTransform)box).sizeDelta = ResultCardSize - new Vector2(20f, 20f);
        Place(resultTitle ? resultTitle.rectTransform : null, new Vector2(900f, 80f), new Vector2(0f, 385f));
        Place(resultScore ? resultScore.rectTransform : null, new Vector2(900f, 44f), new Vector2(0f, 312f));
        Place(resultShield ? resultShield.rectTransform : null, new Vector2(900f, 40f), new Vector2(0f, 268f));
        if (resultScore) resultScore.fontSize = 34f;
        if (resultShield) resultShield.fontSize = 28f;

        foreach (Button button in box.GetComponentsInChildren<Button>(true))
        {
            RectTransform rect = (RectTransform)button.transform;
            Place(rect, rect.sizeDelta, new Vector2(rect.anchoredPosition.x, -375f));
        }

        debriefHeader = CreateText("DebriefHeader", box, 24f, Accent * 1.5f);
        debriefHeader.text = Loc.T("hud.debriefHeader");
        debriefHeader.alignment = TextAlignmentOptions.Center;
        debriefHeader.characterSpacing = 6f;
        Place(debriefHeader.rectTransform, new Vector2(900f, 36f), new Vector2(0f, 212f));

        debriefList = CreateText("DebriefList", box, 30f, new Color(0.93f, 0.91f, 0.86f));
        debriefList.alignment = TextAlignmentOptions.TopLeft;
        debriefList.enableAutoSizing = true;
        debriefList.fontSizeMin = 18f;
        debriefList.fontSizeMax = 30f;
        debriefList.paragraphSpacing = 6f;
        Place(debriefList.rectTransform, new Vector2(940f, 450f), new Vector2(0f, -55f));

        StyleResultButtons(box);
    }

    // Tombol hasil disamakan dengan gaya tombol telepon (gelap, teks terang)
    void StyleResultButtons(Transform box)
    {
        foreach (Button button in box.GetComponentsInChildren<Button>(true))
        {
            if (button.image) button.image.color = new Color32(40, 48, 58, 255);
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                label.color = new Color32(232, 229, 219, 255);
                if (interfaceFont) label.font = interfaceFont;
            }
        }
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
        SetScore(0);
        SetShields(3);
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

    // ---------- Hasil ----------
    public void ShowResult(bool win, int score, int shields, string tip, IReadOnlyList<CallRecord> history = null)
    {
        hudSeated.SetActive(false);
        panelResult.SetActive(true);

        resultTitle.text = Loc.T(win ? "hud.win" : "hud.lose");
        resultTitle.color = win ? new Color(0.86f, 0.77f, 0.57f) : new Color(0.82f, 0.28f, 0.31f);
        resultScore.text = Loc.T("hud.score", score);
        resultShield.text = Loc.T("hud.shieldsLeft", shields);
        resultTip.text = tip;
        bool hasDebrief = history != null && history.Count > 0 && debriefList;
        resultTip.gameObject.SetActive(!hasDebrief);
        if (debriefHeader) debriefHeader.gameObject.SetActive(hasDebrief);
        if (debriefList)
        {
            debriefList.gameObject.SetActive(hasDebrief);
            if (hasDebrief) debriefList.text = BuildDebrief(history);
        }
        resultTitle.alignment = TextAlignmentOptions.Center;
        resultScore.alignment = TextAlignmentOptions.Center;
        resultShield.alignment = TextAlignmentOptions.Center;
        resultTip.alignment = TextAlignmentOptions.Center;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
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

    // ---------- Tes cepat dari Inspector (Play mode) ----------
    [ContextMenu("Test Seated")] void TestSeated() { ShowSeated(); }
    [ContextMenu("Test Lose 1")] void TestLose1() { SetShields(2); SetScore(10); }
    [ContextMenu("Test Menang")] void TestWin() { ShowResult(true, 30, 2, "Jangan pernah berikan OTP."); }
    [ContextMenu("Test Kalah")] void TestLose() { ShowResult(false, 10, 0, "Verifikasi lewat nomor resmi."); }
}