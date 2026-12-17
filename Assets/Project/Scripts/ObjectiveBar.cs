using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Objective di pojok kiri atas. Tampil saat berdiri maupun duduk.
// Pemakaian dari script mana saja:
//   ObjectiveBar.Set(() => teks)   <- DISARANKAN: teks disusun ulang otomatis kalau bahasa diganti di tengah game
//   ObjectiveBar.Set("teks")       <- teks tetap (tidak ikut berubah bahasa)
//   ObjectiveBar.Hide()
// Tampilannya = objek "Canvas_Objective" di scene (dibuat lewat NightFlow > klik kanan > Build UI Preview).
// Kalau objek itu tidak ada, UI dibuat otomatis lewat kode.
public static class ObjectiveBar
{
    static ObjectiveBarUI ui;
    static Func<string> provider;

    public static void Register(ObjectiveBarUI instance) { ui = instance; }

    public static void Set(string text)
    {
        provider = null;
        Show(text);
    }

    public static void Set(Func<string> textProvider)
    {
        provider = textProvider;
        Show(textProvider != null ? textProvider() : "");
    }

    static void Show(string text)
    {
        if (string.IsNullOrEmpty(text)) { Hide(); return; }
        if (ui == null) ui = ObjectiveBarUI.Create(false);
        ui.Show(text);
    }

    public static void Hide()
    {
        provider = null;
        if (ui == null) return;
        ui.HideBar();
    }

    public static void MarkCurrentDone()
    {
        if (ui == null) return;
        ui.MarkCurrentDone();
    }

    // Dipanggil ObjectiveBarUI saat bahasa berganti
    internal static void Refresh()
    {
        if (provider == null || ui == null) return;
        string text = provider();
        if (!string.IsNullOrEmpty(text)) ui.Show(text, false);
    }
}

public class ObjectiveBarUI : MonoBehaviour
{
    public CanvasGroup group;
    public RectTransform bg;
    public TMP_Text caption;
    public TMP_Text label;
    [Tooltip("ON = tinggi kotak mengikuti jumlah baris teks. OFF = ukuran kotak persis seperti di scene")]
    public bool autoSize = true;

    string current = "";
    Coroutine flashRoutine;
    public float doneFlashTime = 0.6f;

    static bool HasBoxes(string t) => t.Contains("[ ]") || t.Contains("[x]");

    static string Format(string t, bool done)
    {
        if (HasBoxes(t)) return t;
        int nl = t.IndexOf('\n');
        string first = nl < 0 ? t : t.Substring(0, nl);
        string rest = nl < 0 ? "" : t.Substring(nl);
        return (done ? "<color=#7FD18F>[x]</color> " : "[ ] ") + first + rest;
    }

    void Render(string formatted)
    {
        label.text = formatted;
        if (!autoSize) return;
        RectTransform lr = label.rectTransform;
        float w = lr.rect.width;
        if (w < 10f) w = Mathf.Max(100f, bg.sizeDelta.x - 40f);
        float h = label.GetPreferredValues(formatted, w, 0f).y;
        lr.sizeDelta = new Vector2(lr.sizeDelta.x, h);
        bg.sizeDelta = new Vector2(bg.sizeDelta.x, -lr.anchoredPosition.y + h + 18f);
    }

    void Awake()
    {
        ObjectiveBar.Register(this);
        if (group) group.alpha = 0f;
    }

    void OnEnable() => Loc.Changed += OnLanguageChanged;
    void OnDisable() => Loc.Changed -= OnLanguageChanged;

    void OnLanguageChanged()
    {
        if (caption) caption.text = Loc.T("objective.caption");
        ObjectiveBar.Refresh();
    }

    public void Show(string text, bool completePrevious = true)
    {
        if (!group || !label || !bg) return;
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        bool changed = text != current;
        if (completePrevious && changed && !string.IsNullOrEmpty(current)
            && group.alpha > 0.5f && !HasBoxes(current))
        {
            flashRoutine = StartCoroutine(CompleteThen(current, text));
            return;
        }
        Apply(text, changed);
    }

    public void MarkCurrentDone()
    {
        if (string.IsNullOrEmpty(current)) return;
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }
        Render(Format(current, true));
    }

    void Apply(string text, bool changed)
    {
        current = text;
        if (caption) caption.text = Loc.T("objective.caption");
        Render(Format(text, false));

        if (group.alpha < 0.99f) FadeTo(1f);
        else if (changed)
            iTween.PunchScale(label.gameObject, iTween.Hash("amount", new Vector3(0.05f, 0.05f, 0f), "time", 0.45f));
    }

    IEnumerator CompleteThen(string previous, string next)
    {
        Render(Format(previous, true));
        yield return new WaitForSecondsRealtime(doneFlashTime);
        flashRoutine = null;
        Apply(next, true);
    }

    public void HideBar()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (group && group.alpha > 0.5f && !string.IsNullOrEmpty(current) && !HasBoxes(current))
        {
            flashRoutine = StartCoroutine(CompleteThenHide(current));
            return;
        }

        current = "";
        if (group && group.alpha > 0f) FadeTo(0f);
    }

    IEnumerator CompleteThenHide(string previous)
    {
        Render(Format(previous, true));
        yield return new WaitForSecondsRealtime(doneFlashTime);
        flashRoutine = null;
        current = "";
        FadeTo(0f);
    }

    void FadeTo(float to)
    {
        iTween.Stop(gameObject);
        iTween.ValueTo(gameObject, iTween.Hash(
            "from", group.alpha, "to", to, "time", 0.3f,
            "easetype", iTween.EaseType.easeOutQuad,
            "onupdate", "OnFade", "onupdatetarget", gameObject));
    }

    void OnFade(float a) { if (group) group.alpha = a; }

    // ------------------------------------------------------------------
    //  Membuat hierarki UI (dipakai tombol Build UI Preview dan fallback runtime)
    // ------------------------------------------------------------------
    public static ObjectiveBarUI Create(bool preview)
    {
        var root = new GameObject("Canvas_Objective", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup), typeof(ObjectiveBarUI));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        CanvasGroup group = root.GetComponent<CanvasGroup>();
        group.alpha = preview ? 1f : 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var bgObj = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(root.transform, false);
        var bg = (RectTransform)bgObj.transform;
        bg.anchorMin = bg.anchorMax = bg.pivot = new Vector2(0f, 1f);
        bg.anchoredPosition = new Vector2(48f, -48f);
        bg.sizeDelta = new Vector2(680f, 150f);
        Image bgImage = bgObj.GetComponent<Image>();
        bgImage.color = new Color(0.03f, 0.04f, 0.05f, 0.66f);
        bgImage.raycastTarget = false;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;   // Liberation Sans

        TMP_Text caption = MakeText(bg, "Caption", 20f, new Color(0.62f, 0.64f, 0.68f, 1f), new Vector2(24f, -12f), new Vector2(-40f, 26f), font);
        caption.characterSpacing = 6f;
        caption.text = "OBJECTIVE";

        TMP_Text label = MakeText(bg, "Label", 30f, new Color(0.93f, 0.91f, 0.86f, 1f), new Vector2(24f, -44f), new Vector2(-40f, 90f), font);
        label.text = "Siapkan tempat kerjamu\n<color=#7FD18F>[x]</color> Tutup pintu masuk\n[ ] Nyalakan lampu\n[ ] Duduk di mejamu";

        ObjectiveBarUI ui = root.GetComponent<ObjectiveBarUI>();
        ui.group = group;
        ui.bg = bg;
        ui.caption = caption;
        ui.label = label;
        return ui;
    }

    static TMP_Text MakeText(Transform parent, string name, float size, Color color, Vector2 pos, Vector2 sizeDelta, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = new Vector2(0f, 1f);
        r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = pos;
        r.sizeDelta = sizeDelta;

        TMP_Text t = go.GetComponent<TextMeshProUGUI>();
        if (font) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.TopLeft;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }
}
