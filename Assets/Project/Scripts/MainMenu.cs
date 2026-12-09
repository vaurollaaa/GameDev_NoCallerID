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
    public string gameSceneName = "NoCallerID";
    public string backdropSceneName = "NoCallerID";
    public Camera backdropCamera;
    public GameObject staticBackground;

    [Header("Efek judul (opsional)")]
    public TMP_Text title;
    public Color titleColor = new Color(0.91f, 0.91f, 0.91f);
    public Color flickerColor = new Color(0.45f, 0.1f, 0.1f);

    float nextFlicker;
    System.Action refreshLanguage;
    float flickerEnd;
    Scene loadedBackdrop;
    bool backdropReady;
    float nextMuteSweep;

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
        BuildLanguageButton();
        Loc.Changed += OnLanguageChanged;
        if (!string.IsNullOrWhiteSpace(backdropSceneName))
            StartCoroutine(LoadBackdrop());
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
        Time.timeScale = 1f;
        GameState.NewGame();
        SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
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