using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenu : MonoBehaviour
{
    public GameObject panelHowTo;
    public RectTransform logoUMN;
    public string gameSceneName = "Night1";
    public string backdropSceneName = "NoCallerID";
    public Camera backdropCamera;
    public GameObject staticBackground;

    [Header("Efek judul (opsional)")]
    public TMP_Text title;
    public Color titleColor = new Color(0.91f, 0.91f, 0.91f);
    public Color flickerColor = new Color(0.45f, 0.1f, 0.1f);

    [Header("Horror Ambience (opsional)")]
    public AudioClip ambienceClip;
    [Range(0f, 1f)] public float ambienceVolume = 0.5f;
    public float ambienceFadeIn = 3f;
    public float ambienceFadeOut = 1f;

    [Header("Suara Telepon (opsional)")]
    public AudioClip phoneRingClip;
    [Range(0f, 1f)] public float phoneVolume = 0.8f;
    public float phoneFirstDelay = 4f;
    public Vector2 phoneInterval = new Vector2(8f, 16f);

    [Header("Kabut Menu (opsional)")]
    public FogController fog;
    public float fogDistance = 6f;
    public float fogHeightOffset = -1.5f;

    float nextFlicker;
    System.Action refreshLanguage;
    float flickerEnd;
    Scene loadedBackdrop;
    bool backdropReady;
    float nextMuteSweep;
    AudioSource ambienceSource;
    AudioSource phoneSource;
    Coroutine phoneRoutine;
    bool leaving;
    GameObject settingsPanel;
    TMP_Text settingsTitle;
    TMP_Text musicVolumeValue;
    TMP_Text sfxVolumeValue;
    TMP_Text continueLabel;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (panelHowTo) panelHowTo.SetActive(false);
        if (staticBackground) staticBackground.SetActive(false);
        if (backdropCamera)
        {
            foreach (AudioListener listener in backdropCamera.GetComponents<AudioListener>())
                listener.enabled = false;
        }
        AnimateUMNLogo();
        nextFlicker = Time.time + Random.Range(2f, 5f);
        GameState.LoadProgress();
        BuildLanguageButton();
        BuildSettingsUI();
        BuildContinueButton();
        Loc.Changed += OnLanguageChanged;
        StartAmbience();
        StartPhone();
        if (!string.IsNullOrWhiteSpace(backdropSceneName))
            StartCoroutine(LoadBackdrop());
        else
            PlaceFogInFrontOfCamera();
    }

    void StartAmbience()
    {
        if (!ambienceClip) return;

        ambienceSource = gameObject.AddComponent<AudioSource>();
        ambienceSource.clip = ambienceClip;
        ambienceSource.loop = true;
        ambienceSource.playOnAwake = false;
        ambienceSource.spatialBlend = 0f;
        ambienceSource.volume = 0f;
        ambienceSource.ignoreListenerPause = true;
        ambienceSource.Play();
        StartCoroutine(FadeAmbience(ambienceVolume, ambienceFadeIn, false));
    }

    IEnumerator FadeAmbience(float target, float duration, bool stopAtEnd)
    {
        if (!ambienceSource) yield break;
        float start = ambienceSource.volume;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            ambienceSource.volume = Mathf.Lerp(start, target, t / duration);
            yield return null;
        }
        ambienceSource.volume = target;
        if (stopAtEnd) ambienceSource.Stop();
    }

    void StartPhone()
    {
        if (!phoneRingClip) return;

        phoneSource = gameObject.AddComponent<AudioSource>();
        phoneSource.playOnAwake = false;
        phoneSource.loop = false;
        phoneSource.spatialBlend = 0f;
        phoneSource.ignoreListenerPause = true;
        phoneRoutine = StartCoroutine(PhoneLoop());
    }

    IEnumerator PhoneLoop()
    {
        yield return new WaitForSecondsRealtime(phoneFirstDelay);
        while (true)
        {
            phoneSource.PlayOneShot(phoneRingClip, phoneVolume);
            float gap = Random.Range(phoneInterval.x, phoneInterval.y);
            yield return new WaitForSecondsRealtime(phoneRingClip.length + gap);
        }
    }

    void StopPhone()
    {
        if (phoneRoutine != null) StopCoroutine(phoneRoutine);
        phoneRoutine = null;
        if (phoneSource) phoneSource.Stop();
    }

    void PlaceFogInFrontOfCamera()
    {
        if (!fog) return;

        Camera cam = backdropCamera ? backdropCamera : Camera.main;
        if (cam)
        {
            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();
            fog.transform.position = cam.transform.position + forward * fogDistance + Vector3.up * fogHeightOffset;
        }
        fog.StartFog();
    }

    void AnimateUMNLogo()
    {
        if (!logoUMN) return;
        logoUMN.localScale = Vector3.zero;
        iTween.ScaleTo(logoUMN.gameObject, iTween.Hash(
            "scale", Vector3.one,
            "time", 0.75f,
            "easetype", iTween.EaseType.easeOutBack
        ));
    }

    IEnumerator LoadBackdrop()
    {
        var load = SceneManager.LoadSceneAsync(backdropSceneName, LoadSceneMode.Additive);
        if (load == null)
        {
            Debug.LogError($"Could not load menu backdrop scene '{backdropSceneName}'.");
            yield break;
        }

        while (!load.isDone)
            yield return null;

        Scene backdropScene = SceneManager.GetSceneByName(backdropSceneName);
        if (!backdropScene.IsValid() || !backdropScene.isLoaded)
        {
            Debug.LogError($"Menu backdrop scene '{backdropSceneName}' did not load.");
            yield break;
        }

        loadedBackdrop = backdropScene;
        backdropReady = true;
        MuteBackdropAudio();

        if (!SceneManager.SetActiveScene(backdropScene))
            Debug.LogError($"Could not activate menu backdrop scene '{backdropSceneName}'.");

        yield return null;

        Camera sceneCamera = null;
        ShieldEnvironment environment = null;
        GameObject player = null;

        foreach (GameObject root in backdropScene.GetRootGameObjects())
        {
            foreach (Camera sceneCameraComponent in root.GetComponentsInChildren<Camera>(true))
            {
                if (sceneCameraComponent.CompareTag("MainCamera"))
                    sceneCamera = sceneCameraComponent;
                sceneCameraComponent.enabled = false;
            }

            foreach (AudioListener listener in root.GetComponentsInChildren<AudioListener>(true))
                listener.enabled = false;

            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                canvas.enabled = false;

            foreach (EventSystem eventSystem in root.GetComponentsInChildren<EventSystem>(true))
                eventSystem.enabled = false;

            foreach (AudioSource source in root.GetComponentsInChildren<AudioSource>(true))
            {
                source.Stop();
                source.mute = true;
                source.enabled = false;
            }

            foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component is ShieldEnvironment shieldEnvironment)
                {
                    environment = shieldEnvironment;
                    continue;
                }

                if (component is DoorController || component is SilhouetteIdle)
                    continue;

                component.StopAllCoroutines();
                component.enabled = false;
            }

            if (!player)
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.CompareTag("Player"))
                    {
                        player = child.gameObject;
                        break;
                    }
                }
            }
        }

        if (player)
        {
            foreach (Renderer renderer in player.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
        }

        if (sceneCamera && backdropCamera)
        {
            backdropCamera.transform.position = sceneCamera.transform.position;
            backdropCamera.transform.rotation = sceneCamera.transform.rotation;
            backdropCamera.fieldOfView = sceneCamera.fieldOfView;
            backdropCamera.enabled = true;
            foreach (Camera camera in FindObjectsByType<Camera>())
            {
                if (camera != backdropCamera)
                    camera.enabled = false;
            }

            if (environment && environment.farPoint)
            {
                Vector3 target = environment.farPoint.position + Vector3.up;
                backdropCamera.transform.rotation =
                    Quaternion.LookRotation(target - backdropCamera.transform.position, Vector3.up);
            }
        }
        else
        {
            Debug.LogError("The menu needs both a gameplay camera and a backdrop camera.");
        }

        if (environment)
        {
            environment.SetShield(2, 0f);
        }
        else
        {
            Debug.LogError($"Menu backdrop scene '{backdropSceneName}' is missing ShieldEnvironment.");
        }

        if (!SceneManager.SetActiveScene(gameObject.scene))
            Debug.LogError("Could not restore the main menu as the active scene.");

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ShowShieldBadge();
        PlaceFogInFrontOfCamera();
    }

    void MuteBackdropAudio()
    {
        if (!backdropReady || !loadedBackdrop.IsValid() || !loadedBackdrop.isLoaded) return;

        foreach (GameObject root in loadedBackdrop.GetRootGameObjects())
        {
            foreach (AudioSource source in root.GetComponentsInChildren<AudioSource>(true))
            {
                source.playOnAwake = false;
                source.mute = true;
                if (source.isPlaying) source.Stop();
            }
        }
    }

    void ShowShieldBadge()
    {
        if (!title) return;

        GameObject badge = new GameObject("MenuShieldBadge", typeof(RectTransform), typeof(Image));
        badge.transform.SetParent(transform, false);
        RectTransform badgeRect = (RectTransform)badge.transform;
        badgeRect.anchorMin = Vector2.one;
        badgeRect.anchorMax = Vector2.one;
        badgeRect.pivot = Vector2.one;
        badgeRect.anchoredPosition = new Vector2(-72f, -124f);
        badgeRect.sizeDelta = new Vector2(330f, 58f);

        Image background = badge.GetComponent<Image>();
        background.color = new Color(0.025f, 0.03f, 0.035f, 0.82f);
        background.raycastTarget = false;

        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(badge.transform, false);
        RectTransform labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(12f, 0f);
        labelRect.offsetMax = new Vector2(-12f, 0f);

        TMP_Text label = labelObject.GetComponent<TMP_Text>();
        label.font = title.font;
        label.fontSize = 24f;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color(0.92f, 0.76f, 0.7f);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.text = Loc.T("menu.shieldBadge");
        refreshLanguage += () => label.text = Loc.T("menu.shieldBadge");
    }

    void OnDestroy() => Loc.Changed -= OnLanguageChanged;

    void OnLanguageChanged() => refreshLanguage?.Invoke();

    void BuildContinueButton()
    {
        if (!GameState.HasSavedProgress) return;

        Transform playTransform = transform.Find("Btn_Play");
        Button playButton = playTransform ? playTransform.GetComponent<Button>() : null;
        RectTransform playRect = playButton ? (RectTransform)playButton.transform : null;
        Transform parent = playButton ? playButton.transform.parent : transform;

        GameObject buttonObject = new GameObject("Btn_Continue", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform continueRect = (RectTransform)buttonObject.transform;
        if (playRect)
        {
            continueRect.anchorMin = playRect.anchorMin;
            continueRect.anchorMax = playRect.anchorMax;
            continueRect.pivot = playRect.pivot;
            continueRect.sizeDelta = playRect.sizeDelta;
            continueRect.anchoredPosition = playRect.anchoredPosition + new Vector2(0f, -90f);
            playRect.anchoredPosition += new Vector2(0f, 45f);
        }
        else
        {
            continueRect.anchorMin = continueRect.anchorMax = new Vector2(0f, 0.5f);
            continueRect.pivot = new Vector2(0f, 0.5f);
            continueRect.sizeDelta = new Vector2(420f, 70f);
            continueRect.anchoredPosition = new Vector2(140f, -250f);
        }

        Image image = buttonObject.GetComponent<Image>();
        image.color = playButton && playButton.image
            ? playButton.image.color
            : new Color(0.08f, 0.08f, 0.08f, 0.9f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        if (playButton)
        {
            button.transition = playButton.transition;
            button.colors = playButton.colors;
        }
        button.onClick.AddListener(OnContinue);

        continueLabel = CreateSettingsText("Label", buttonObject.transform, "", 26f);
        StretchSettingsRect((RectTransform)continueLabel.transform);
        refreshLanguage += RefreshContinueLabel;
        RefreshContinueLabel();

        ShiftMenuButton("Btn_HowTo", -90f);
        ShiftMenuButton("Btn_Quit", -90f);
    }

    void ShiftMenuButton(string objectName, float offset)
    {
        Transform button = transform.Find(objectName);
        if (!button) return;
        RectTransform rect = button as RectTransform;
        if (rect) rect.anchoredPosition += new Vector2(0f, offset);
    }

    void RefreshContinueLabel()
    {
        if (continueLabel)
            continueLabel.text = Loc.Language == Loc.English
                ? "CONTINUE NIGHT " + GameState.Night
                : "LANJUTKAN MALAM " + GameState.Night;
    }

    void OnContinue()
    {
        if (leaving) return;
        leaving = true;
        StartCoroutine(ContinueRoutine());
    }

    IEnumerator ContinueRoutine()
    {
        Time.timeScale = 1f;
        if (fog) fog.StopFog();
        StopPhone();
        if (ambienceSource)
            yield return StartCoroutine(FadeAmbience(0f, ambienceFadeOut, true));

        if (!GameState.LoadProgress())
        {
            Debug.LogWarning("Continue was requested, but no valid saved progress is available.");
            leaving = false;
            yield break;
        }

        SceneLoader.LoadNight(GameState.Night);
    }

    TMP_FontAsset MenuFont()
    {
        foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
            if (text != title && text.font) return text.font;
        return null;
    }

    void BuildLanguageButton()
    {
        GameObject buttonObject = new GameObject("LanguageButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(transform, false);
        RectTransform rect = (RectTransform)buttonObject.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(72f, -54f);
        rect.sizeDelta = new Vector2(330f, 58f);

        Image background = buttonObject.GetComponent<Image>();
        background.color = new Color(0.025f, 0.03f, 0.035f, 0.82f);

        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        TMP_Text label = labelObject.GetComponent<TMP_Text>();
        label.font = MenuFont() ?? label.font;
        label.fontSize = 24f;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color(0.92f, 0.91f, 0.88f);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.text = Loc.T("lang.toggle");

        buttonObject.GetComponent<Button>().onClick.AddListener(Loc.Toggle);
        refreshLanguage += () => label.text = Loc.T("lang.toggle");
    }

    void BuildSettingsUI()
    {
        GameObject buttonObject = new GameObject("SettingsButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(transform, false);
        RectTransform buttonRect = (RectTransform)buttonObject.transform;
        buttonRect.anchorMin = new Vector2(0f, 1f);
        buttonRect.anchorMax = new Vector2(0f, 1f);
        buttonRect.pivot = new Vector2(0f, 1f);
        buttonRect.anchoredPosition = new Vector2(72f, -124f);
        buttonRect.sizeDelta = new Vector2(330f, 58f);

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.025f, 0.03f, 0.035f, 0.82f);
        Button settingsButton = buttonObject.GetComponent<Button>();
        settingsButton.targetGraphic = buttonImage;

        TMP_Text buttonLabel = CreateSettingsText("Label", buttonObject.transform, "", 24f);
        StretchSettingsRect((RectTransform)buttonLabel.transform);
        settingsButton.onClick.AddListener(() =>
            settingsPanel.SetActive(!settingsPanel.activeSelf));

        GameObject panelObject = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(transform, false);
        RectTransform panelRect = (RectTransform)panelObject.transform;
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(72f, -194f);
        panelRect.sizeDelta = new Vector2(420f, 250f);
        panelObject.GetComponent<Image>().color = new Color(0.025f, 0.03f, 0.035f, 0.9f);
        settingsPanel = panelObject;
        settingsPanel.SetActive(false);

        settingsTitle = CreateSettingsText("Title", panelObject.transform, "", 24f);
        SetSettingsTextRect(settingsTitle, new Vector2(18f, -12f), new Vector2(384f, 34f), TextAlignmentOptions.Left);

        TMP_Text musicTitle = CreateSettingsText("MusicLabel", panelObject.transform, "", 19f);
        SetSettingsTextRect(musicTitle, new Vector2(18f, -55f), new Vector2(300f, 26f), TextAlignmentOptions.Left);
        musicVolumeValue = CreateSettingsText("MusicValue", panelObject.transform, "", 19f);
        SetSettingsTextRect(musicVolumeValue, new Vector2(338f, -55f), new Vector2(64f, 26f), TextAlignmentOptions.Right);
        Slider musicSlider = CreateMenuSlider("MusicVolumeSlider", panelObject.transform, new Vector2(20f, -86f));
        musicSlider.SetValueWithoutNotify(AudioVolumeSettings.MusicVolume);
        musicSlider.onValueChanged.AddListener(value =>
        {
            AudioVolumeSettings.SetMusicVolume(value);
            RefreshSettingsLabels();
        });

        TMP_Text sfxTitle = CreateSettingsText("SfxLabel", panelObject.transform, "", 19f);
        SetSettingsTextRect(sfxTitle, new Vector2(18f, -130f), new Vector2(300f, 26f), TextAlignmentOptions.Left);
        sfxVolumeValue = CreateSettingsText("SfxValue", panelObject.transform, "", 19f);
        SetSettingsTextRect(sfxVolumeValue, new Vector2(338f, -130f), new Vector2(64f, 26f), TextAlignmentOptions.Right);
        Slider sfxSlider = CreateMenuSlider("SfxVolumeSlider", panelObject.transform, new Vector2(20f, -161f));
        sfxSlider.SetValueWithoutNotify(AudioVolumeSettings.SfxVolume);
        sfxSlider.onValueChanged.AddListener(value =>
        {
            AudioVolumeSettings.SetSfxVolume(value);
            RefreshSettingsLabels();
        });

        refreshLanguage += () =>
        {
            buttonLabel.text = Loc.T("menu.settings");
            settingsTitle.text = Loc.T("menu.settings");
            musicTitle.text = Loc.T("menu.musicVolume");
            sfxTitle.text = Loc.T("menu.sfxVolume");
            RefreshSettingsLabels();
        };
        refreshLanguage?.Invoke();
    }

    TMP_Text CreateSettingsText(string objectName, Transform parent, string value, float size)
    {
        GameObject labelObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(parent, false);
        TMP_Text label = labelObject.GetComponent<TMP_Text>();
        label.font = MenuFont() ?? label.font;
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color(0.92f, 0.91f, 0.88f);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.text = value;
        return label;
    }

    static void SetSettingsTextRect(TMP_Text label, Vector2 position, Vector2 size, TextAlignmentOptions alignment)
    {
        RectTransform rect = (RectTransform)label.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        label.alignment = alignment;
    }

    static void StretchSettingsRect(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    Slider CreateMenuSlider(string objectName, Transform parent, Vector2 position)
    {
        GameObject sliderObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Slider));
        sliderObject.transform.SetParent(parent, false);
        RectTransform sliderRect = (RectTransform)sliderObject.transform;
        sliderRect.anchorMin = new Vector2(0f, 1f);
        sliderRect.anchorMax = new Vector2(0f, 1f);
        sliderRect.pivot = new Vector2(0f, 1f);
        sliderRect.anchoredPosition = position;
        sliderRect.sizeDelta = new Vector2(380f, 20f);

        Image background = sliderObject.GetComponent<Image>();
        background.color = new Color(0.18f, 0.19f, 0.2f, 1f);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        RectTransform fillAreaRect = (RectTransform)fillArea.transform;
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(7f, 3f);
        fillAreaRect.offsetMax = new Vector2(-7f, -3f);

        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(fillArea.transform, false);
        RectTransform fillRect = (RectTransform)fillObject.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image fill = fillObject.GetComponent<Image>();
        fill.color = new Color(0.62f, 0.16f, 0.2f, 1f);
        fill.raycastTarget = false;

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObject.transform, false);
        RectTransform handleAreaRect = (RectTransform)handleArea.transform;
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(7f, 0f);
        handleAreaRect.offsetMax = new Vector2(-7f, 0f);

        GameObject handleObject = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObject.transform.SetParent(handleArea.transform, false);
        RectTransform handleRect = (RectTransform)handleObject.transform;
        handleRect.sizeDelta = new Vector2(18f, 18f);
        Image handle = handleObject.GetComponent<Image>();
        handle.color = new Color(0.92f, 0.91f, 0.88f, 1f);

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        return slider;
    }

    void RefreshSettingsLabels()
    {
        if (musicVolumeValue)
            musicVolumeValue.text = Mathf.RoundToInt(AudioVolumeSettings.MusicVolume * 100f) + "%";
        if (sfxVolumeValue)
            sfxVolumeValue.text = Mathf.RoundToInt(AudioVolumeSettings.SfxVolume * 100f) + "%";
    }

    void Update()
    {
        if (backdropReady && Time.unscaledTime >= nextMuteSweep)
        {
            nextMuteSweep = Time.unscaledTime + 0.25f;
            MuteBackdropAudio();
        }

        if (title == null) return;

        if (Time.time >= nextFlicker)
        {
            flickerEnd = Time.time + Random.Range(0.08f, 0.25f);
            nextFlicker = Time.time + Random.Range(2f, 6f);
        }
        title.color = Time.time < flickerEnd && Random.value > 0.3f ? flickerColor : titleColor;
    }

    public void OnPlay()
    {
        if (leaving) return;
        leaving = true;
        StartCoroutine(PlayRoutine());
    }

    IEnumerator PlayRoutine()
    {
        Time.timeScale = 1f;
        if (fog) fog.StopFog();
        StopPhone();
        if (ambienceSource)
            yield return StartCoroutine(FadeAmbience(0f, ambienceFadeOut, true));
        GameState.NewGame();
        GameState.SaveProgress();
        SceneLoader.LoadNight(1);
    }

    public void OnHowTo() => panelHowTo.SetActive(true);
    public void OnCloseHowTo() => panelHowTo.SetActive(false);

    public void OnQuit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}