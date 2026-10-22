using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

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

    Coroutine objectiveRoutine;

    void Start()
    {
        ShowObjective("Masuk ke kios.", 6f);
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
        cardRect.sizeDelta = new Vector2(820f, 580f);
        card.raycastTarget = false;

        Outline outline = card.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.42f, 0.46f, 0.52f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        Color accent = new Color(0.62f, 0.16f, 0.2f, 1f);
        AddFrameBar(card.transform, "TopAccent", accent, new Vector2(150f, 4f), new Vector2(0f, 286f));
        AddFrameBar(card.transform, "BottomAccent", accent, new Vector2(90f, 3f), new Vector2(0f, -286f));
        AddCornerBars(card.transform, "TopLeft", accent, new Vector2(-402f, 282f), new Vector2(70f, 3f), new Vector2(3f, 70f));
        AddCornerBars(card.transform, "TopRight", accent, new Vector2(402f, 282f), new Vector2(70f, 3f), new Vector2(3f, 70f), true);
        AddCornerBars(card.transform, "BottomLeft", accent, new Vector2(-402f, -282f), new Vector2(70f, 3f), new Vector2(3f, 70f), false, true);
        AddCornerBars(card.transform, "BottomRight", accent, new Vector2(402f, -282f), new Vector2(70f, 3f), new Vector2(3f, 70f), true, true);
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
        if (scoreText) scoreText.text = "Skor: " + score;
    }

    public void SetShields(int count)
    {
        for (int i = 0; i < shieldIcons.Length; i++)
            shieldIcons[i].color = i < count ? shieldOn : shieldOff;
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
    public void ShowResult(bool win, int score, int shields, string tip)
    {
        hudSeated.SetActive(false);
        panelResult.SetActive(true);

        resultTitle.text = win ? "MENANG" : "KALAH";
        resultTitle.color = win ? new Color(0.86f, 0.77f, 0.57f) : new Color(0.82f, 0.28f, 0.31f);
        resultScore.text = "Skor: " + score;
        resultShield.text = "Perisai tersisa: " + shields;
        resultTip.text = tip;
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