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
    const string VolumeKey = "nocallerid.volume";
    const float DefaultVolume = 0.8f;
    const float VolumeStep = 0.1f;
    const int SortingOrder = 900;

    static readonly Color PanelColor = new Color(0.035f, 0.045f, 0.06f, 1f);
    static readonly Color ButtonColor = new Color32(40, 48, 58, 255);
    static readonly Color AccentColor = new Color(0.62f, 0.16f, 0.2f, 1f);

    GameObject root;
    TMP_Text volumeLabel;
    bool paused;
    bool restorePending;
    CursorLockMode savedLock;
    bool savedVisible;
    readonly List<MonoBehaviour> frozen = new List<MonoBehaviour>();
    readonly List<(TMP_Text text, string key)> localized = new List<(TMP_Text, string)>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, DefaultVolume);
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

    void ChangeVolume(float delta)
    {
        float volume = Mathf.Clamp01(Mathf.Round((AudioListener.volume + delta) * 10f) / 10f);
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat(VolumeKey, volume);
        PlayerPrefs.Save();
        RefreshVolumeLabel();
    }

    void RefreshVolumeLabel() => volumeLabel.text = Loc.T("pause.volume", Mathf.RoundToInt(AudioListener.volume * 100f));

    void RefreshTexts()
    {
        foreach (var (text, key) in localized) if (text) text.text = Loc.T(key);
        RefreshVolumeLabel();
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
        Place((RectTransform)panel.transform, new Vector2(560f, 570f), Vector2.zero);
        Outline outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.42f, 0.46f, 0.52f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);
        Image accent = CreateImage("Accent", panel.transform, AccentColor);
        Place((RectTransform)accent.transform, new Vector2(150f, 4f), new Vector2(0f, 281f));

        TMP_Text title = CreateText("Title", panel.transform, Loc.T("pause.title"), 60f, DisplayFont());
        Place(title.rectTransform, new Vector2(500f, 80f), new Vector2(0f, 205f));
        localized.Add((title, "pause.title"));

        CreateButton(panel.transform, "pause.resume", new Vector2(360f, 70f), new Vector2(0f, 100f), () => SetPaused(false));

        CreateButton(panel.transform, "-", new Vector2(70f, 60f), new Vector2(-180f, 5f), () => ChangeVolume(-VolumeStep));
        volumeLabel = CreateText("Volume", panel.transform, "", 28f, InterfaceFont());
        Place(volumeLabel.rectTransform, new Vector2(260f, 60f), new Vector2(0f, 5f));
        CreateButton(panel.transform, "+", new Vector2(70f, 60f), new Vector2(180f, 5f), () => ChangeVolume(VolumeStep));
        RefreshVolumeLabel();

        CreateButton(panel.transform, "lang.toggle", new Vector2(360f, 70f), new Vector2(0f, -90f), Loc.Toggle);
        CreateButton(panel.transform, "pause.menu", new Vector2(360f, 70f), new Vector2(0f, -185f), GoToMenu);
        Loc.Changed += RefreshTexts;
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
