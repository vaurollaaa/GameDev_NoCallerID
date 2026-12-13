using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public partial class NightFlow : MonoBehaviour
{
    GameObject night3Backdrop;
    Texture2D night3HazeTexture;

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

    static string CheckCctvText() => T("Periksa CCTV.", "Check the CCTV.");

    static string ExitCctvText() => T("Keluar dari CCTV.", "Exit the CCTV.");

    IEnumerator TitleCard(int night)
    {
        titleNight = Mathf.Clamp(night, 1, 3);
        titleLive = true;
        if (night3Backdrop) night3Backdrop.SetActive(titleNight == 3);
        ApplyTitleTexts();
        titleGroup.alpha = 0f;
        Play(nightStartClip);
        yield return StartCoroutine(Tween(titleObj, 0f, 1f, titleFadeIn, "OnTitleT", iTween.EaseType.easeOutCubic));
        yield return new WaitForSeconds(titleHold);
        yield return StartCoroutine(Tween(titleObj, 1f, 0f, titleFadeOut, "OnTitleT", iTween.EaseType.easeInCubic));
        if (night3Backdrop) night3Backdrop.SetActive(false);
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
        EnsureNight3TitleBackdrop();
        blackImage.color = new Color(0f, 0f, 0f, blackAlpha);
        titleGroup.alpha = 0f;
        if (cardObj) cardObj.SetActive(false);
        bannerObj.SetActive(false);
        uiReady = true;
    }

    void EnsureNight3TitleBackdrop()
    {
        if (night3Backdrop || !titleObj) return;

        night3Backdrop = new GameObject("Night3TitleBackdrop", typeof(RectTransform));
        night3Backdrop.transform.SetParent(titleObj.transform, false);
        Stretch((RectTransform)night3Backdrop.transform);
        night3Backdrop.transform.SetAsFirstSibling();

        RawImage baseTint = CreateTitleBackdropLayer("BaseTint", Texture2D.whiteTexture, night3Backdrop.transform);
        baseTint.color = new Color(0.005f, 0.002f, 0.004f, 0.98f);

        night3HazeTexture = CreateNight3HazeTexture();
        RawImage haze = CreateTitleBackdropLayer("RedHaze", night3HazeTexture, night3Backdrop.transform);
        haze.color = Color.white;

        night3Backdrop.SetActive(false);
    }

    static RawImage CreateTitleBackdropLayer(string objectName, Texture texture, Transform parent)
    {
        GameObject layer = new GameObject(objectName, typeof(RectTransform), typeof(RawImage));
        layer.transform.SetParent(parent, false);
        Stretch((RectTransform)layer.transform);
        RawImage image = layer.GetComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    static Texture2D CreateNight3HazeTexture()
    {
        const int width = 128;
        const int height = 72;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color[] pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            float v = (y + 0.5f) / height;
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width;
                float glow = Mathf.Exp(-((u - 0.77f) * (u - 0.77f) / 0.055f + (v - 0.48f) * (v - 0.48f) / 0.22f));
                float lowGlow = Mathf.Exp(-((u - 0.18f) * (u - 0.18f) / 0.08f + (v - 0.12f) * (v - 0.12f) / 0.11f));
                float alpha = Mathf.Clamp01(glow * 0.18f + lowGlow * 0.08f);
                pixels[y * width + x] = new Color(0.9f, 0.012f, 0.035f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    void ReleaseNight3TitleBackdrop()
    {
        if (night3HazeTexture) Destroy(night3HazeTexture);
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
