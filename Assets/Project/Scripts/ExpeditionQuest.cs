using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public static class Notebook
{
    public const string Resi = "ARK-729104";
    public const int ResiIndex = 0;
}

public class ExpeditionQuest : MonoBehaviour
{
    public static ExpeditionQuest Instance;

    [Header("Referensi Scene")]
    public ChairInteract chair;
    public MaleChara player;
    public Transform officer;
    public GameObject marker;

    [Header("Interaksi")]
    public float talkDistance = 3f;
    public float talkAngle = 35f;
    public float officerHeadHeight = 1.5f;
    public float faceYawOffset = 0f;

    [Header("UI")]
    public TMP_Text promptText;
    public GameObject panelOfficer;
    public CanvasGroup panelGroup;
    public TMP_Text nameText;
    public TMP_Text lineText;
    public Button btnShow;
    public Button btnLeave;
    [Tooltip("Area dialog yang bisa diklik untuk lanjut.")]
    public Button dialogueNextButton;
    [Tooltip("Penanda bahwa dialog bisa diklik, misalnya ▼ atau ».")]
    public TMP_Text dialogueNextIndicator;
    public GameObject panelNotebook;
    public Button[] noteButtons;
    public float openTime = 0.4f;

    [Header("Audio")]
    public AudioSource sfx;
    public AudioClip clickClip;
    public AudioClip wrongClip;
    public AudioClip doneClip;
    [Header("Audio Suara Petugas")]
    public AudioClip Voice;
    [Range(0f, 1f)] public float voiceVolume = 1f;
    [Min(0f)] public float dialogueCharDelay = 0.03f;

    [Header("Tata letak panel petugas")]
    [Tooltip("ON = tata letak diatur kode saat Play. OFF = pakai persis yang ada di scene (bebas kamu edit)")]
    public bool layoutFromCode = true;

    int menuPick = -1;
    int notePick = -1;
    bool solved;
    bool dialogueNextPressed;
    bool waitingDialogue;
    AudioSource voiceSource;

    void Awake()
    {
        Instance = this;
        if (promptText) promptText.gameObject.SetActive(false);
        if (panelOfficer) panelOfficer.SetActive(false);
        if (panelNotebook) panelNotebook.SetActive(false);
        if (marker) marker.SetActive(false);
    }

    void Start()
    {
        if (layoutFromCode) ApplyOfficerUiStyle();
        btnShow.onClick.AddListener(() => menuPick = 0);
        btnLeave.onClick.AddListener(() => menuPick = 1);
        for (int i = 0; i < noteButtons.Length; i++)
        {
            int index = i;
            noteButtons[i].onClick.AddListener(() => notePick = index);
        }
        if (dialogueNextButton) dialogueNextButton.onClick.AddListener(AdvanceDialogue);
    }

    [ContextMenu("Apply Officer Layout (Preview di scene)")]
    void ApplyOfficerLayoutPreview()
    {
        ApplyOfficerUiStyle();
        if (panelOfficer) panelOfficer.SetActive(true);
        if (nameText) nameText.text = "Petugas Ekspedisi";
        if (lineText) lineText.text = "Selamat malam. Ada yang bisa saya bantu?";
        layoutFromCode = false;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    void ApplyOfficerUiStyle()
    {
        if (!panelOfficer) return;

        CanvasScaler scaler = panelOfficer.GetComponentInParent<CanvasScaler>(true);
        if (scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        RectTransform panel = (RectTransform)panelOfficer.transform;
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.sizeDelta = new Vector2(1100f, 340f);
        panel.anchoredPosition = new Vector2(0f, 60f);
        panel.localScale = Vector3.one;

        if (nameText)
        {
            Place(nameText.rectTransform, new Vector2(1000f, 44f), new Vector2(0f, 128f));
            nameText.alignment = TextAlignmentOptions.MidlineLeft;
            nameText.enableAutoSizing = false;
            nameText.fontSize = 34f;
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
        }

        if (lineText)
        {
            Place(lineText.rectTransform, new Vector2(1000f, 140f), new Vector2(0f, 30f));
            if (TMP_Settings.defaultFontAsset) lineText.font = TMP_Settings.defaultFontAsset;
            lineText.alignment = TextAlignmentOptions.TopLeft;
            lineText.enableAutoSizing = true;
            lineText.fontSizeMin = 24f;
            lineText.fontSizeMax = 32f;
            lineText.margin = Vector4.zero;
            lineText.textWrappingMode = TextWrappingModes.Normal;
        }

        StyleButton(btnShow, new Vector2(440f, 64f), new Vector2(-240f, -112f));
        StyleButton(btnLeave, new Vector2(440f, 64f), new Vector2(240f, -112f));

        if (panelNotebook)
        {
            Place((RectTransform)panelNotebook.transform, new Vector2(1000f, 230f), new Vector2(0f, -15f));
            float step = 70f;
            float top = (noteButtons.Length - 1) * 0.5f * step;
            for (int i = 0; i < noteButtons.Length; i++)
                StyleButton(noteButtons[i], new Vector2(940f, 62f), new Vector2(0f, top - i * step));
        }
    }

    static void Place(RectTransform r, Vector2 size, Vector2 pos)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = pos;
        r.localScale = Vector3.one;
    }

    static void StyleButton(Button button, Vector2 size, Vector2 pos)
    {
        if (!button) return;
        Place((RectTransform)button.transform, size, pos);
        foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
        {
            RectTransform lr = label.rectTransform;
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(12f, 0f);
            lr.offsetMax = new Vector2(-12f, 0f);
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 20f;
            label.fontSizeMax = 28f;
            label.color = new Color(0.1f, 0.1f, 0.1f, 1f);
        }
    }

    public IEnumerator Run()
    {
        solved = false;
        if (HUDManager.Instance != null) HUDManager.Instance.ShowExplore();

        ObjectiveBar.Set(() => Loc.T("ark.obj.verifyTrack") + "\n" + Loc.T("ark.obj.standUp"));
        SetPrompt(Loc.T("quest.promptStand"));
        Action refreshStandPrompt = () => { if (promptText && promptText.gameObject.activeSelf) promptText.text = Loc.T("quest.promptStand"); };
        Loc.Changed += refreshStandPrompt;
        yield return new WaitUntil(() => Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame);
        Loc.Changed -= refreshStandPrompt;
        SetPrompt(null);
        chair.StandUp();

        if (marker) marker.SetActive(true);
        ObjectiveBar.Set(() => Loc.T("ark.obj.goOffice"));

        while (!solved)
        {
            bool near = LookingAtOfficer();
            SetPrompt(near ? Loc.T("quest.promptTalk") : null);
            if (near && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                yield return StartCoroutine(Dialogue());
            yield return null;
        }

        SetPrompt(null);
        if (marker) marker.SetActive(false);
        ObjectiveBar.Set(() => Loc.T("ark.obj.backKiosk"));
        if (NightFlow.Instance)
            NightFlow.Instance.ShowBanner(
                () => Loc.T("ark.banner.doneTitle"),
                () => Loc.T("ark.banner.doneBody"), 5f);

        yield return new WaitUntil(() => chair.IsSitting);

        GameState.ExpeditionDone = true;
        ObjectiveBar.Hide();
        if (HUDManager.Instance != null) HUDManager.Instance.ShowSeated();
        yield return new WaitForSeconds(0.5f);
    }

    bool LookingAtOfficer()
    {
        if (officer == null || player == null || player.cameraTransform == null) return false;
        Transform cam = player.cameraTransform;
        Vector3 to = officer.position + Vector3.up * officerHeadHeight - cam.position;
        return to.magnitude < talkDistance && Vector3.Angle(cam.forward, to) < talkAngle;
    }

    void SetPrompt(string text)
    {
        if (promptText == null) return;
        promptText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        if (!string.IsNullOrEmpty(text)) promptText.text = text;
    }

    IEnumerator Dialogue()
    {
        player.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetPrompt(null);
        if (marker) marker.SetActive(false);
        FaceOfficer();

        Action refreshDialogue = RefreshDialogueTexts;
        refreshDialogue();
        Loc.Changed += refreshDialogue;
        ObjectiveBar.Set(() => Loc.T("ark.obj.talkOfficer"));

        yield return StartCoroutine(OpenPanel());
        yield return StartCoroutine(Say(() => Loc.T("officer.greet"), 0.6f, Voice));

        bool leave = false;
        while (!solved && !leave)
        {
            SetMenu(true);
            lineText.gameObject.SetActive(true);
            menuPick = -1;
            yield return new WaitUntil(() => menuPick >= 0);
            Click();

            if (menuPick == 1)
            {
                leave = true;
                break;
            }

            SetMenu(false);
            lineText.gameObject.SetActive(false);
            panelNotebook.SetActive(true);
            notePick = -1;
            yield return new WaitUntil(() => notePick >= 0);
            Click();
            panelNotebook.SetActive(false);
            lineText.gameObject.SetActive(true);

            if (notePick != Notebook.ResiIndex)
            {
                if (sfx && wrongClip) sfx.PlayOneShot(wrongClip);
                yield return StartCoroutine(Say(() => Loc.T("officer.wrong"), 2.2f, Voice));
                continue;
            }

            yield return StartCoroutine(Say(() => Loc.T("officer.checking", Notebook.Resi), 1.6f, Voice));
            if (sfx && doneClip) sfx.PlayOneShot(doneClip);
            yield return StartCoroutine(Say(() => Loc.T("ark.officer.notFound"), 3f, Voice));
            yield return StartCoroutine(Say(() => Loc.T("ark.officer.noPhonePay"), 3.5f, Voice));
            yield return StartCoroutine(Say(() => Loc.T("ark.officer.useOfficial"), 4f, Voice));
            solved = true;
        }

        Loc.Changed -= refreshDialogue;
        lineProvider = null;
        waitingDialogue = false;
        if (dialogueNextIndicator) dialogueNextIndicator.gameObject.SetActive(false);
        SetMenu(false);
        yield return StartCoroutine(ClosePanel());

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        player.enabled = true;
        if (!solved && marker) marker.SetActive(true);
    }

    Func<string> lineProvider;

    IEnumerator Say(Func<string> text, float hold, AudioClip voice = null)
    {
        lineProvider = text;
        waitingDialogue = true;
        lineText.text = text() + "  ▼";
        lineText.maxVisibleCharacters = 0;
        lineText.ForceMeshUpdate();
        int characterCount = lineText.textInfo.characterCount;
        if (voice)
        {
            if (!voiceSource)
            {
                voiceSource = gameObject.AddComponent<AudioSource>();
                voiceSource.playOnAwake = false;
                voiceSource.spatialBlend = 0f;
            }
            voiceSource.clip = voice;
            voiceSource.volume = voiceVolume;
            voiceSource.Play();
        }

        if (dialogueNextIndicator) dialogueNextIndicator.gameObject.SetActive(true);
        dialogueNextPressed = false;
        float elapsed = 0f;
        bool skipped = false;
        for (int visible = 1; visible <= characterCount; visible++)
        {
            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                dialogueNextPressed = true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !dialogueNextButton)
                dialogueNextPressed = true;
            if (dialogueNextPressed)
            {
                skipped = true;
                break;
            }

            lineText.maxVisibleCharacters = visible;
            float charElapsed = 0f;
            while (charElapsed < dialogueCharDelay)
            {
                if ((Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                    || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !dialogueNextButton))
                {
                    skipped = true;
                    break;
                }
                charElapsed += Time.deltaTime;
                yield return null;
            }
            if (skipped) break;
        }

        if (!skipped)
        {
            if (voiceSource && voiceSource.isPlaying) voiceSource.Stop();
            elapsed = 0f;
            while (elapsed < hold && !dialogueNextPressed)
            {
                if (Keyboard.current != null &&
                    (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                    dialogueNextPressed = true;
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !dialogueNextButton)
                    dialogueNextPressed = true;
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        if (voiceSource && voiceSource.isPlaying) voiceSource.Stop();
        waitingDialogue = false;
        if (dialogueNextIndicator) dialogueNextIndicator.gameObject.SetActive(false);
    }

    void AdvanceDialogue() => dialogueNextPressed = true;

    void RefreshDialogueTexts()
    {
        SetText(btnShow, Loc.T("quest.show"));
        SetText(btnLeave, Loc.T("quest.leave"));
        for (int i = 0; i < noteButtons.Length; i++)
            if (Loc.Has("note." + i)) SetText(noteButtons[i], Loc.T("note." + i));
        if (nameText) nameText.text = Loc.T("officer.name");
        if (noteButtons.Length > Notebook.ResiIndex)
            SetText(noteButtons[Notebook.ResiIndex], Loc.T("ark.note.tracking", Notebook.Resi));
        if (lineProvider != null && lineText) lineText.text = lineProvider() + (waitingDialogue ? "  ▼" : "");
    }

    void Click()
    {
        if (sfx && clickClip) sfx.PlayOneShot(clickClip);
    }

    void SetMenu(bool on)
    {
        btnShow.gameObject.SetActive(on);
        btnLeave.gameObject.SetActive(on);
    }

    static void SetText(Button button, string text)
    {
        if (!button) return;
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label) label.text = text;
    }

    void FaceOfficer()
    {
        if (officer == null || player == null) return;

        Vector3 dir = player.transform.position - officer.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;

        Vector3 fwd = Quaternion.Euler(0f, faceYawOffset, 0f) * officer.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) return;

        float delta = Vector3.SignedAngle(fwd, dir, Vector3.up);
        officer.rotation = Quaternion.AngleAxis(delta, Vector3.up) * officer.rotation;
    }

    IEnumerator OpenPanel()
    {
        panelOfficer.SetActive(true);
        panelGroup.alpha = 0f;
        iTween.Stop(panelOfficer);
        iTween.ValueTo(panelOfficer, iTween.Hash(
            "from", 0f, "to", 1f, "time", openTime,
            "easetype", iTween.EaseType.easeOutCubic,
            "onupdate", "OnPanelT", "onupdatetarget", gameObject));
        yield return new WaitForSeconds(openTime);
    }

    IEnumerator ClosePanel()
    {
        iTween.Stop(panelOfficer);
        iTween.ValueTo(panelOfficer, iTween.Hash(
            "from", 1f, "to", 0f, "time", openTime,
            "easetype", iTween.EaseType.easeInCubic,
            "onupdate", "OnPanelT", "onupdatetarget", gameObject));
        yield return new WaitForSeconds(openTime);
        panelOfficer.SetActive(false);
    }

    void OnPanelT(float t)
    {
        panelGroup.alpha = t;
        panelOfficer.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, t);
    }
}
