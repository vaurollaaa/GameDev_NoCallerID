using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class PosterQuest : MonoBehaviour
{
    const string BoardName = "notice_board_-_low_poly";
    const float ReadDistance = 3f;
    const float ReadAngle = 38f;

    MaleChara player;
    ChairInteract chair;
    PhoneCallManager phone;
    Transform board;
    Transform poster;
    TMP_Text promptText;
    TMP_Text titleText;
    TMP_Text brandText;
    TMP_Text iconText;
    TMP_Text panelTitle;
    TMP_Text panelBody;
    TMP_Text closeText;
    GameObject promptObject;
    GameObject infoPanel;
    Button closeButton;
    bool closeRequested;
    bool playerWasEnabled;
    bool chairWasEnabled;

    void OnEnable()
    {
        Loc.Changed += RefreshTexts;
    }

    void OnDisable()
    {
        Loc.Changed -= RefreshTexts;
    }

    public IEnumerator Run(MaleChara character, ChairInteract seat)
    {
        player = character;
        chair = seat;
        phone = PhoneCallManager.Instance;

        if (!player || !player.cameraTransform)
        {
            Debug.LogError("PosterQuest requires a player with a camera transform.");
            yield break;
        }

        if (!CreateWorldPoster())
            yield break;

        CreateUi();
        if (chair && chair.IsSitting)
            chair.StandUpInside();

        if (phone)
            phone.SetWalking(true);
        else if (player)
            player.enabled = true;

        ObjectiveBar.Set(() => Loc.T("poster.objectiveRead"));
        promptObject.SetActive(false);

        while (true)
        {
            bool canRead = CanReadPoster();
            promptObject.SetActive(canRead);
            Keyboard keyboard = Keyboard.current;
            if (canRead && keyboard != null && keyboard.eKey.wasPressedThisFrame)
                break;
            yield return null;
        }

        promptObject.SetActive(false);
        OpenInfoPanel();
        closeRequested = false;

        while (!closeRequested)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                closeRequested = true;
            yield return null;
        }

        CloseInfoPanel();
        ObjectiveBar.Set(() => Loc.T("ark.obj.backDesk"));
        yield return new WaitUntil(() => chair == null || chair.IsSitting);

        promptObject.SetActive(false);
        if (phone)
            phone.SetWalking(false);
        ObjectiveBar.Hide();
    }

    bool CreateWorldPoster()
    {
        GameObject boardObject = GameObject.Find(BoardName);
        if (!boardObject)
        {
            Debug.LogError($"PosterQuest could not find the in-kiosk board '{BoardName}'.");
            return false;
        }

        Renderer[] renderers = boardObject.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogError($"PosterQuest found '{BoardName}' but it has no renderers.");
            return false;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        board = boardObject.transform;
        Vector3 normal = board.forward;
        Vector3 playerPosition = player && player.cameraTransform
            ? player.cameraTransform.position
            : bounds.center + normal;
        if (Vector3.Dot(normal, playerPosition - bounds.center) < 0f)
            normal = -normal;

        Vector3 up = Vector3.ProjectOnPlane(board.up, normal);
        if (up.sqrMagnitude < 0.01f)
            up = Vector3.ProjectOnPlane(Vector3.up, normal);
        up.Normalize();
        Quaternion rotation = Quaternion.LookRotation(normal, up);
        Vector3 right = rotation * Vector3.right;
        float boardWidth = ProjectedExtent(bounds, right);
        float width = Mathf.Clamp(boardWidth * 0.38f, 0.42f, 0.62f);
        float height = Mathf.Clamp(ProjectedExtent(bounds, up) * 0.58f, 0.5f, 0.76f);

        GameObject posterObject = new GameObject("SecurityReminderPoster");
        poster = posterObject.transform;
        float sideOffset = boardWidth * 0.5f + width * 0.5f + 0.12f;
        poster.SetPositionAndRotation(bounds.center + normal * 0.04f + right * sideOffset, rotation);

        BoxCollider posterCollider = posterObject.AddComponent<BoxCollider>();
        posterCollider.size = new Vector3(width, height, 0.08f);
        posterCollider.center = new Vector3(0f, 0f, 0.02f);

        CreateWorldCanvas(width, height);
        RefreshTexts();
        return true;
    }

    static float ProjectedExtent(Bounds bounds, Vector3 axis)
    {
        Vector3 extents = bounds.extents;
        return 2f * (Mathf.Abs(axis.x) * extents.x
            + Mathf.Abs(axis.y) * extents.y
            + Mathf.Abs(axis.z) * extents.z);
    }

    void CreateWorldCanvas(float width, float height)
    {
        GameObject canvasObject = new GameObject(
            "PosterArtwork",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        canvasObject.transform.SetParent(poster, false);
        canvasObject.transform.localPosition = new Vector3(0f, 0f, 0.045f);

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(640f, 420f);
        canvasRect.localScale = new Vector3(width / 640f, height / 420f, width / 640f);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 20;
        canvas.worldCamera = Camera.main;
        canvasObject.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 8f;

        Image paper = canvasObject.AddComponent<Image>();
        paper.color = new Color32(231, 221, 193, 255);
        paper.raycastTarget = false;

        titleText = CreateText(canvasRect, "PosterTitle", new Vector2(0f, 126f),
            new Vector2(590f, 76f), 42f, FontStyles.Bold, TextAlignmentOptions.Center);
        brandText = CreateText(canvasRect, "PosterBrand", new Vector2(0f, 73f),
            new Vector2(560f, 42f), 22f, FontStyles.Bold, TextAlignmentOptions.Center);

        GameObject iconObject = new GameObject("WarningIcon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(canvasRect, false);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(72f, 72f);
        iconRect.anchoredPosition = new Vector2(0f, -106f);
        iconObject.GetComponent<Image>().color = new Color32(49, 72, 67, 255);
        iconText = CreateText(iconRect, "WarningMark", Vector2.zero,
            new Vector2(72f, 72f), 52f, FontStyles.Bold, TextAlignmentOptions.Center);
        iconText.text = "!";
        iconText.color = new Color32(245, 220, 160, 255);
    }

    void CreateUi()
    {
        if (promptObject)
            return;

        EnsureEventSystem();
        GameObject canvasObject = new GameObject(
            "SecurityPosterUI",
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 450;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        promptObject = new GameObject("ReadPosterPrompt", typeof(RectTransform), typeof(TextMeshProUGUI));
        promptObject.transform.SetParent(canvasObject.transform, false);
        RectTransform promptRect = promptObject.GetComponent<RectTransform>();
        StretchHorizontal(promptRect, new Vector2(0f, 105f), new Vector2(800f, 64f));
        promptText = promptObject.GetComponent<TMP_Text>();
        ConfigureText(promptText, 32f, FontStyles.Bold, TextAlignmentOptions.Center);
        promptText.color = Color.white;
        promptText.raycastTarget = false;
        promptObject.SetActive(false);

        infoPanel = new GameObject("PosterInformationPanel", typeof(RectTransform));
        infoPanel.transform.SetParent(canvasObject.transform, false);
        Stretch(infoPanel.GetComponent<RectTransform>());

        Image shade = infoPanel.AddComponent<Image>();
        shade.color = new Color(0f, 0f, 0f, 0.76f);

        GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(infoPanel.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        Place(cardRect, new Vector2(1050f, 650f), Vector2.zero);
        card.GetComponent<Image>().color = new Color32(18, 24, 30, 250);

        panelTitle = CreateText(cardRect, "Title", new Vector2(0f, 230f),
            new Vector2(900f, 78f), 52f, FontStyles.Bold, TextAlignmentOptions.Center);
        panelTitle.color = new Color32(232, 210, 157, 255);

        panelBody = CreateText(cardRect, "Guidance", new Vector2(0f, -5f),
            new Vector2(870f, 340f), 34f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        panelBody.textWrappingMode = TextWrappingModes.Normal;
        panelBody.margin = new Vector4(8f, 8f, 8f, 8f);
        panelBody.color = new Color32(238, 236, 228, 255);

        GameObject buttonObject = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(cardRect, false);
        Place(buttonObject.GetComponent<RectTransform>(), new Vector2(300f, 72f), new Vector2(0f, -260f));
        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color32(67, 82, 88, 255);
        closeButton = buttonObject.GetComponent<Button>();
        closeButton.targetGraphic = buttonImage;
        closeButton.onClick.AddListener(() => closeRequested = true);

        closeText = CreateText(buttonObject.transform, "Label", Vector2.zero,
            new Vector2(280f, 64f), 30f, FontStyles.Bold, TextAlignmentOptions.Center);
        closeText.color = Color.white;

        infoPanel.SetActive(false);
        RefreshTexts();
    }

    void EnsureEventSystem()
    {
        if (EventSystem.current)
            return;

        GameObject eventSystem = new GameObject(
            "PosterEventSystem",
            typeof(EventSystem),
            typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    TMP_Text CreateText(Transform parent, string name, Vector2 position, Vector2 size,
        float fontSize, FontStyles style, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        Place(textObject.GetComponent<RectTransform>(), size, position);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        ConfigureText(text, fontSize, style, alignment);
        return text;
    }

    static void ConfigureText(TMP_Text text, float fontSize, FontStyles style, TextAlignmentOptions alignment)
    {
        if (TMP_Settings.defaultFontAsset)
            text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.enableAutoSizing = true;
        text.fontSizeMin = fontSize * 0.75f;
        text.fontSizeMax = fontSize;
        text.color = new Color32(27, 38, 40, 255);
        text.raycastTarget = false;
    }

    void RefreshTexts()
    {
        if (titleText) titleText.text = Loc.T("poster.title");
        if (brandText) brandText.text = Loc.T("poster.brand");
        if (iconText && iconText.text != "!") iconText.text = "!";
        if (promptText) promptText.text = Loc.T("poster.prompt");
        if (panelTitle) panelTitle.text = Loc.T("poster.title");
        if (panelBody)
        {
            panelBody.text =
                "- " + Loc.T("poster.rule1") + "\n\n" +
                "- " + Loc.T("poster.rule2") + "\n\n" +
                "- " + Loc.T("poster.rule3");
        }
        if (closeText) closeText.text = Loc.T("poster.close");
    }

    bool CanReadPoster()
    {
        if (!player || !player.cameraTransform || !poster || !board)
            return false;

        Transform cameraTransform = player.cameraTransform;
        Vector3 toPoster = poster.position - cameraTransform.position;
        if (toPoster.sqrMagnitude > ReadDistance * ReadDistance
            || Vector3.Angle(cameraTransform.forward, toPoster) > ReadAngle)
            return false;

        RaycastHit[] hits = Physics.RaycastAll(
            cameraTransform.position,
            cameraTransform.forward,
            ReadDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform = hit.collider.transform;
            if (hitTransform == poster || hitTransform.IsChildOf(poster) || hitTransform.IsChildOf(board))
                return true;
        }

        return false;
    }

    void OpenInfoPanel()
    {
        playerWasEnabled = player && player.enabled;
        chairWasEnabled = chair && chair.enabled;
        if (player) player.enabled = false;
        if (chair) chair.enabled = false;
        infoPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseInfoPanel()
    {
        infoPanel.SetActive(false);
        if (player) player.enabled = playerWasEnabled;
        if (chair) chair.enabled = chairWasEnabled;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    static void Place(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void StretchHorizontal(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }
}
