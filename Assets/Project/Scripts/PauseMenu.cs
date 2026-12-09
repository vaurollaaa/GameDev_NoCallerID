using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Menu jeda (Esc) yang dibangun lewat kode, jadi tidak perlu mengubah scene.
// Jalan sebelum MaleChara, supaya kontrol pemain sudah mati sebelum ia membaca Esc yang sama.
[DefaultExecutionOrder(-100)]
public class PauseMenu : MonoBehaviour
{
    const int SortingOrder = 900;

    static readonly Color PanelColor = new Color(0.035f, 0.045f, 0.06f, 1f);
    static readonly Color ButtonColor = new Color32(40, 48, 58, 255);
    static readonly Color AccentColor = new Color(0.62f, 0.16f, 0.2f, 1f);

    GameObject root;
    TMP_Text musicVolumeLabel;
    TMP_Text musicValueLabel;
    TMP_Text sfxVolumeLabel;
    TMP_Text sfxValueLabel;
    bool paused;
    bool restorePending;
    CursorLockMode savedLock;
    bool savedVisible;
    readonly List<MonoBehaviour> frozen = new List<MonoBehaviour>();
    readonly List<(TMP_Text text, string key)> localized = new List<(TMP_Text, string)>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        TrySpawn(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Mode additive = scene dipakai sebagai latar main menu, bukan gameplay
        if (mode == LoadSceneMode.Single) TrySpawn(scene);
    }

    static void TrySpawn(Scene scene)
    {
        if (!HasPhoneCallManager(scene)) return;
        var host = new GameObject("PauseMenu");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<PauseMenu>();
    }

    static bool HasPhoneCallManager(Scene scene)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.GetComponentInChildren<PhoneCallManager>(true)) return true;
        return false;
    }

    void Awake()
    {
        BuildUi();
        root.SetActive(false);
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            SetPaused(!paused);
    }

    // Kontrol pemain dinyalakan lagi setelah semua Update, supaya MaleChara tidak ikut membaca Esc yang sama
    void LateUpdate()
    {
        if (!restorePending) return;
        restorePending = false;
        Unfreeze();
    }

    void OnDestroy()
    {
        Loc.Changed -= RefreshTexts;
        if (paused || restorePending) Unfreeze();
    }

    void SetPaused(bool value)
    {
        if (paused == value) return;
        paused = value;
        if (paused) Freeze();
        else restorePending = true;
        root.SetActive(paused);
    }

    void Freeze()
    {
        savedLock = Cursor.lockState;
        savedVisible = Cursor.visible;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        // Matikan kontrol pemain supaya klik di menu tidak mengunci kursor atau menggerakkan kamera
        frozen.Clear();
        foreach (MaleChara player in FindObjectsByType<MaleChara>())
        {
            if (!player.enabled) continue;
            player.enabled = false;
            frozen.Add(player);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Unfreeze()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        foreach (MonoBehaviour behaviour in frozen)
            if (behaviour) behaviour.enabled = true;
        frozen.Clear();
        Cursor.lockState = savedLock;
        Cursor.visible = savedVisible;
    }

    void RefreshVolumeLabels()
    {
        if (musicVolumeLabel) musicVolumeLabel.text = Loc.T("menu.musicVolume");
        if (musicValueLabel) musicValueLabel.text = Mathf.RoundToInt(AudioVolumeSettings.MusicVolume * 100f) + "%";
        if (sfxVolumeLabel) sfxVolumeLabel.text = Loc.T("menu.sfxVolume");
        if (sfxValueLabel) sfxValueLabel.text = Mathf.RoundToInt(AudioVolumeSettings.SfxVolume * 100f) + "%";
    }

    void RefreshTexts()
    {
        foreach (var (text, key) in localized) if (text) text.text = Loc.T(key);
        RefreshVolumeLabels();
    }

    void GoToMenu()
    {
        SetPaused(false);
        restorePending = false;
        Unfreeze();
        if (HUDManager.Instance) HUDManager.Instance.OnMenu();
        else SceneManager.LoadScene("MainMenu");
    }

    // ---------- UI ----------
    void BuildUi()
    {
        var canvasObject = new GameObject("PauseCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root = canvasObject;

        Image dim = CreateImage("Dim", canvasObject.transform, new Color(0f, 0f, 0f, 0.7f));
        Stretch((RectTransform)dim.transform);
        dim.raycastTarget = true;

        Image panel = CreateImage("Panel", canvasObject.transform, PanelColor);
        Place((RectTransform)panel.transform, new Vector2(560f, 650f), Vector2.zero);
        Outline outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.42f, 0.46f, 0.52f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        TMP_Text title = CreateText("Title", panel.transform, Loc.T("pause.title"), 60f, DisplayFont());
        Place(title.rectTransform, new Vector2(500f, 80f), new Vector2(0f, 245f));
        localized.Add((title, "pause.title"));

        CreateButton(panel.transform, "pause.resume", new Vector2(360f, 70f), new Vector2(0f, 150f), () => SetPaused(false));

        BuildVolumeSliderRow(panel.transform, "menu.musicVolume", AudioVolumeSettings.MusicVolume, 72f, AudioVolumeSettings.SetMusicVolume, true);
        BuildVolumeSliderRow(panel.transform, "menu.sfxVolume", AudioVolumeSettings.SfxVolume, -8f, AudioVolumeSettings.SetSfxVolume, false);

        CreateButton(panel.transform, "lang.toggle", new Vector2(360f, 70f), new Vector2(0f, -150f), Loc.Toggle);
        CreateButton(panel.transform, "pause.menu", new Vector2(360f, 70f), new Vector2(0f, -245f), GoToMenu);
        Loc.Changed += RefreshTexts;
    }

    void BuildVolumeSliderRow(Transform parent, string labelKey, float value, float y, UnityEngine.Events.UnityAction<float> onChanged, bool music)
    {
        TMP_Text label = CreateText(labelKey, parent, Loc.T(labelKey), 24f, InterfaceFont());
        Place(label.rectTransform, new Vector2(390f, 32f), new Vector2(0f, y));
        label.alignment = TextAlignmentOptions.Left;

        TMP_Text percent = CreateText(labelKey + "Value", parent, Mathf.RoundToInt(value * 100f) + "%", 24f, InterfaceFont());
        Place(percent.rectTransform, new Vector2(90f, 32f), new Vector2(210f, y));
        percent.alignment = TextAlignmentOptions.Right;

        Slider slider = CreateSlider(labelKey + "Slider", parent, new Vector2(0f, y - 38f));
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(volume =>
        {
            onChanged(volume);
            percent.text = Mathf.RoundToInt(volume * 100f) + "%";
        });

        if (music)
        {
            musicVolumeLabel = label;
            musicValueLabel = percent;
        }
        else
        {
            sfxVolumeLabel = label;
            sfxValueLabel = percent;
        }
    }

    static Slider CreateSlider(string name, Transform parent, Vector2 position)
    {
        var sliderObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Slider));
        sliderObject.transform.SetParent(parent, false);
        RectTransform sliderRect = (RectTransform)sliderObject.transform;
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.sizeDelta = new Vector2(390f, 20f);
        sliderRect.anchoredPosition = position;

        Image background = sliderObject.GetComponent<Image>();
        background.color = new Color(0.18f, 0.19f, 0.2f, 1f);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        RectTransform fillAreaRect = (RectTransform)fillArea.transform;
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(7f, 3f);
        fillAreaRect.offsetMax = new Vector2(-7f, -3f);

        var fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(fillArea.transform, false);
        RectTransform fillRect = (RectTransform)fillObject.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image fill = fillObject.GetComponent<Image>();
        fill.color = AccentColor;
        fill.raycastTarget = false;

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObject.transform, false);
        RectTransform handleAreaRect = (RectTransform)handleArea.transform;
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(7f, 0f);
        handleAreaRect.offsetMax = new Vector2(-7f, 0f);

        var handleObject = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObject.transform.SetParent(handleArea.transform, false);
        RectTransform handleRect = (RectTransform)handleObject.transform;
        handleRect.sizeDelta = new Vector2(18f, 18f);
        Image handle = handleObject.GetComponent<Image>();
        handle.color = new Color32(232, 229, 219, 255);

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        return slider;
    }

    static TMP_FontAsset DisplayFont() => HUDManager.Instance ? HUDManager.Instance.displayFont : null;
    static TMP_FontAsset InterfaceFont() => HUDManager.Instance ? HUDManager.Instance.interfaceFont : null;

    // label berupa kunci bahasa ("pause.menu") atau simbol apa adanya ("+")
    void CreateButton(Transform parent, string label, Vector2 size, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        Image image = CreateImage("Btn_" + label, parent, ButtonColor);
        image.raycastTarget = true;
        Place((RectTransform)image.transform, size, position);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        bool isKey = Loc.Has(label);
        TMP_Text text = CreateText("Label", image.transform, isKey ? Loc.T(label) : label, 28f, InterfaceFont());
        Stretch(text.rectTransform);
        if (isKey) localized.Add((text, label));
    }

    static Image CreateImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static TMP_Text CreateText(string name, Transform parent, string value, float size, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        if (font) text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = new Color32(232, 229, 219, 255);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }
}
