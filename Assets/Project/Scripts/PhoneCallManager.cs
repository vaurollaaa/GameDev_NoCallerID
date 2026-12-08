using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

[System.Serializable]
public class CallData
{
    public string callerName = "Nomor tidak dikenal";
    [TextArea(2, 5)] public string dialog;
    public bool giveIsCorrect = false;
    public bool verifyIsCorrect = true;
    public bool closeIsCorrect = true;
    [TextArea(1, 3)] public string tipCorrect;
    [TextArea(1, 3)] public string tipWrong;
    [TextArea(1, 3)] public string tipGiveWrong;
    [TextArea(1, 3)] public string tipVerifyWrong;
    [TextArea(1, 3)] public string tipCloseWrong;
}

public struct CallRecord
{
    public string caller;
    public bool correct;
    public string lesson;
    public int flagsFound;
    public int flagsTotal;
}

public class PhoneCallManager : MonoBehaviour
{
    const string OfficialNumber = "1500-280";
    const float VerifyDialSeconds = 1.6f;
    static readonly Color32 VerifyTextColor = new Color32(170, 210, 230, 255);

    public static PhoneCallManager Instance;

    [Header("Telepon")]
    public Transform phone;
    public AudioSource ringAudio;

    [Header("Kamera")]
    public Camera cam;
    public Transform phoneViewPoint;
    public MonoBehaviour[] disableDuringCall;
    public MonoBehaviour[] disableWhileSeated;

    [Header("UI")]
    public TMP_Text promptText;
    public GameObject panelCall;
    public TMP_FontAsset callFont;
    public TMP_FontAsset callerFont;
    public TMP_Text callerText;
    public TMP_Text dialogText;
    public TMP_Text tipText;
    public Button btnGive, btnVerify, btnClose, btnContinue;

    [Header("Alur")]
    public bool callsEnabled = true;
    public float afterCctvDelay = 1.5f;
    public float phoneLookDistance = 3.5f;
    public float phoneAimPadding = 0.12f;
    public float firstCallDelay = 4f;
    public float betweenCallDelay = 3f;
    public CallData[] calls;

    [Header("Lingkungan (Perisai)")]
    public ShieldEnvironment env;

    int shields { get => GameState.Shield; set => GameState.Shield = value; }
    int score { get => GameState.Score; set => GameState.Score = value; }
    int choice = -1;
    bool continuePressed;
    bool ringing, answered;
    string lastTip = "";
    List<CallRecord> history => GameState.History;
    DreadFeedback dread;
    RedFlagDialog redFlags;
    int currentCall = -1;
    bool choosing;

    public bool IsRinging => ringing;
    public bool InCall => currentCall >= 0;

    static readonly Color32 CallPanelColor = new Color32(15, 19, 24, 248);
    static readonly Color32 CallButtonColor = new Color32(40, 48, 58, 255);

    void Awake()
    {
        Instance = this;
        if (promptText) promptText.gameObject.SetActive(false);
        if (panelCall) panelCall.SetActive(false);
    }

    void Start()
    {
        if (btnGive) btnGive.onClick.AddListener(() => Choose(0));
        if (btnVerify) btnVerify.onClick.AddListener(() => Choose(1));
        if (btnClose) btnClose.onClick.AddListener(() => Choose(2));
        if (btnContinue) btnContinue.onClick.AddListener(() => continuePressed = true);
        ApplyCallUiStyle();
        dread = gameObject.AddComponent<DreadFeedback>();
        redFlags = gameObject.AddComponent<RedFlagDialog>();
        redFlags.Init(dialogText, CreateFlagCounter(), AddPoints);
        Loc.Changed += RefreshCallTexts;
    }

    void OnDestroy() => Loc.Changed -= RefreshCallTexts;

    TMP_Text CreateFlagCounter()
    {
        var go = new GameObject("FlagCounter", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(panelCall.transform, false);
        TMP_Text counter = go.GetComponent<TMP_Text>();
        if (callFont) counter.font = callFont;
        counter.fontSize = 26f;
        counter.alignment = TextAlignmentOptions.Center;
        counter.raycastTarget = false;
        SetCallElementLayout(counter.rectTransform, new Vector2(800f, 100f), new Vector2(0f, -160f));
        return counter;
    }

    void AddPoints(int delta)
    {
        score = Mathf.Max(0, score + delta);
        if (HUDManager.Instance != null) HUDManager.Instance.SetScore(score);
        if (delta > 0 && dread) dread.Good();
    }

    static string CallText(int index, string field, string inspectorValue)
    {
        string key = $"call.{index}.{field}";
        return Loc.Has(key) ? Loc.T(key) : inspectorValue;
    }

    string CallerLabel(int index)
    {
        string name = CallText(index, "caller", calls[index].callerName);
        return string.IsNullOrWhiteSpace(name) ? Loc.T("call.unknownCaller") : name.ToUpperInvariant();
    }

    string TipFor(int index, int pick, bool correct)
    {
        CallData call = calls[index];
        if (correct) return CallText(index, "tipCorrect", call.tipCorrect);
        string specific = pick == 0 ? CallText(index, "tipGiveWrong", call.tipGiveWrong)
                        : pick == 1 ? CallText(index, "tipVerifyWrong", call.tipVerifyWrong)
                        : CallText(index, "tipCloseWrong", call.tipCloseWrong);
        return string.IsNullOrEmpty(specific) ? CallText(index, "tipWrong", call.tipWrong) : specific;
    }

    string TipWithFlags(string tip) => tip + "\n<size=80%>" + redFlags.Summary() + "</size>";

    void RefreshCallTexts()
    {
        if (currentCall < 0 || !panelCall || !panelCall.activeSelf) return;
        callerText.text = CallerLabel(currentCall);
        if (choosing)
        {
            redFlags.SetSource(CallText(currentCall, "dialog", calls[currentCall].dialog));
            return;
        }
        if (choice < 0 || !tipText.gameObject.activeSelf) return;
        bool correct = history.Count > 0 && history[history.Count - 1].correct;
        lastTip = TipFor(currentCall, choice, correct);
        tipText.text = TipWithFlags(lastTip);
    }

    void ApplyCallUiStyle()
    {
        if (!panelCall) return;

        if (callFont)
        {
            foreach (TMP_Text text in panelCall.GetComponentsInChildren<TMP_Text>(true))
                text.font = callFont;
        }

        Image panelImage = panelCall.GetComponent<Image>();
        if (panelImage)
        {
            panelImage.color = CallPanelColor;
            panelImage.raycastTarget = false;

            Outline outline = panelCall.GetComponent<Outline>();
            if (!outline) outline = panelCall.AddComponent<Outline>();
            outline.effectColor = new Color32(117, 66, 59, 230);
            outline.effectDistance = new Vector2(2f, 2f);
            outline.useGraphicAlpha = false;

            Shadow shadow = panelCall.GetComponent<Shadow>();
            if (!shadow) shadow = panelCall.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(0f, -9f);
            shadow.useGraphicAlpha = true;
        }

        if (callerText)
        {
            if (callerFont) callerText.font = callerFont;
            callerText.color = new Color32(217, 166, 126, 255);
            callerText.alignment = TextAlignmentOptions.Center;
            callerText.fontSize = 38f;
            callerText.enableAutoSizing = true;
            callerText.fontSizeMin = 28f;
            callerText.fontSizeMax = 40f;
            callerText.characterSpacing = 2f;
            callerText.fontStyle = FontStyles.Bold;
            callerText.textWrappingMode = TextWrappingModes.NoWrap;
            SetCallElementLayout(callerText.rectTransform, new Vector2(780f, 60f), new Vector2(0f, 265f));
        }

        if (dialogText)
        {
            dialogText.color = new Color32(238, 232, 218, 255);
            dialogText.alignment = TextAlignmentOptions.MidlineLeft;
            dialogText.fontSize = 34f;
            dialogText.enableAutoSizing = true;
            dialogText.fontSizeMin = 26f;
            dialogText.fontSizeMax = 34f;
            dialogText.characterSpacing = 0f;
            dialogText.margin = new Vector4(30f, 18f, 30f, 18f);
            dialogText.textWrappingMode = TextWrappingModes.Normal;
            SetCallElementLayout(dialogText.rectTransform, new Vector2(800f, 190f), new Vector2(0f, 105f));
        }

        if (tipText)
        {
            tipText.color = new Color32(190, 210, 185, 255);
            tipText.alignment = TextAlignmentOptions.MidlineLeft;
            tipText.fontSize = 26f;
            tipText.enableAutoSizing = true;
            tipText.fontSizeMin = 21f;
            tipText.fontSizeMax = 27f;
            tipText.margin = new Vector4(24f, 12f, 24f, 12f);
            tipText.textWrappingMode = TextWrappingModes.Normal;
            SetCallElementLayout(tipText.rectTransform, new Vector2(800f, 100f), new Vector2(0f, -160f));
        }

        SetCallDecoration("CallMessageBacking", new Vector2(820f, 210f), new Vector2(0f, 105f),
            new Color32(24, 29, 35, 255));
        SetCallDecoration("CallTipBacking", new Vector2(820f, 110f), new Vector2(0f, -160f),
            new Color32(28, 37, 34, 255));
        SetCallDecoration("CallPanelAccent", new Vector2(720f, 3f), new Vector2(0f, 220f),
            new Color32(164, 75, 58, 230));

        StyleCallButton(btnGive, new Vector2(-275f, -45f));
        StyleCallButton(btnVerify, new Vector2(0f, -45f));
        StyleCallButton(btnClose, new Vector2(275f, -45f));
        if (btnContinue)
        {
            SetCallElementLayout(btnContinue.GetComponent<RectTransform>(), new Vector2(280f, 62f), new Vector2(0f, -263f));
            if (btnContinue.image) btnContinue.image.color = new Color32(107, 57, 51, 255);
            foreach (TMP_Text label in btnContinue.GetComponentsInChildren<TMP_Text>(true))
                label.color = Color.white;
        }
    }

    void SetCallElementLayout(RectTransform rect, Vector2 size, Vector2 position)
    {
        if (!rect) return;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    void SetCallDecoration(string objectName, Vector2 size, Vector2 position, Color color)
    {
        Transform existing = panelCall.transform.Find(objectName);
        GameObject decoration = existing
            ? existing.gameObject
            : new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        RectTransform rect = decoration.GetComponent<RectTransform>();
        if (!existing) rect.SetParent(panelCall.transform, false);
        SetCallElementLayout(rect, size, position);

        Image image = decoration.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        rect.SetAsFirstSibling();
    }

    void StyleCallButton(Button button, Vector2 position)
    {
        if (!button) return;
        SetCallElementLayout(button.GetComponent<RectTransform>(), new Vector2(240f, 72f), position);
        if (button.image) button.image.color = CallButtonColor;

        foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
        {
            label.color = new Color32(232, 229, 219, 255);
            label.fontSize = 26f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 20f;
            label.fontSizeMax = 28f;
        }
    }

    void Update()
    {
        if (!ringing || answered) return;

        bool aimed = LookingAtPhone();
        if (promptText && promptText.gameObject.activeSelf != aimed)
            promptText.gameObject.SetActive(aimed);

        if (aimed && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            answered = true;
    }

    bool LookingAtPhone()
    {
        if (!phone || !cam) return false;
        Renderer[] renderers = phone.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return false;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        bounds.Expand(phoneAimPadding);

        Transform view = cam.transform;
        return bounds.IntersectRay(new Ray(view.position, view.forward), out float d) && d <= phoneLookDistance;
    }

    IEnumerator WaitCctvClosed()
    {
        while (CCTVSystem.Instance != null && CCTVSystem.Instance.IsOpen)
        {
            yield return null;
            if (!CCTVSystem.Instance.IsOpen) yield return new WaitForSeconds(afterCctvDelay);
        }
    }

    public void BeginGame()
    {
        StopAllCoroutines();
        foreach (var m in disableWhileSeated) if (m) m.enabled = false;
        GameState.MarkNightStartOnce();
        if (env) env.SetShield(shields, 0f);
        if (HUDManager.Instance != null)
            HUDManager.Instance.ShowSeated();
        if (callsEnabled) StartCoroutine(GameLoop());
    }

    [ContextMenu("Test BeginGame")]
    void TestBegin() => BeginGame();

    IEnumerator GameLoop()
    {
        int first = GameState.FirstCallIndex;
        int last = Mathf.Min(first + GameState.CallCount, calls.Length);
        for (int i = first; i < last; i++)
        {
            yield return new WaitForSeconds(i == first ? firstCallDelay : betweenCallDelay);
            yield return StartCoroutine(WaitCctvClosed());
            yield return StartCoroutine(RingUntilAnswered());

            int shieldsBefore = shields;
            yield return StartCoroutine(RunCall(i));

            if (env && shields > 0 && shields != shieldsBefore)
                env.SetShield(shields);

            if (shields <= 0)
            {
                if (env) yield return StartCoroutine(env.PlayLose());
                ShowResultSafely(false);
                GameState.RegisterDream();
                yield break;
            }
        }

        if (!GameState.IsLastNight)
        {
            GameState.NextNight();
            yield return new WaitForSeconds(1f);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            yield break;
        }

        if (env) yield return StartCoroutine(env.PlayWin());
        ShowResultSafely(true);
    }

    void ShowResultSafely(bool win)
    {
        foreach (var m in disableDuringCall) if (m) m.enabled = false;
        foreach (var m in disableWhileSeated) if (m) m.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (HUDManager.Instance != null)
            HUDManager.Instance.ShowResult(win, score, win ? shields : 0, lastTip, new List<CallRecord>(history));
        if (win) GameState.NewGame();
    }

    IEnumerator RingUntilAnswered()
    {
        ringing = true;
        answered = false;
        ringAudio.Play();

        Quaternion startRot = phone.localRotation;
        while (!answered)
        {
            float shake = Mathf.Sin(Time.time * 70f) * 2.5f;
            phone.localRotation = startRot * Quaternion.Euler(0f, 0f, shake);
            yield return null;
        }
        phone.localRotation = startRot;

        ringing = false;
        ringAudio.Stop();
        promptText.gameObject.SetActive(false);
    }

    IEnumerator RunCall(int index)
    {
        CallData call = calls[index];
        currentCall = index;
        foreach (var m in disableDuringCall) if (m) m.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Vector3 camPos = cam.transform.position;
        Quaternion camRot = cam.transform.rotation;

        yield return StartCoroutine(MoveCamera(phoneViewPoint.position, phoneViewPoint.rotation, 0.6f));

        ResetButtons();
        callerText.text = CallerLabel(index);
        tipText.gameObject.SetActive(false);
        btnContinue.gameObject.SetActive(false);
        panelCall.SetActive(true);
        redFlags.Begin(CallText(index, "dialog", call.dialog));

        choice = -1;
        continuePressed = false;
        choosing = true;
        yield return new WaitUntil(() => choice >= 0);
        choosing = false;
        redFlags.End(true);

        if (index == 0 && choice == 1 && !GameState.ExpeditionDone && ExpeditionQuest.Instance != null)
        {
            panelCall.SetActive(false);
            yield return StartCoroutine(MoveCamera(camPos, camRot, 0.6f));
            foreach (var m in disableDuringCall) if (m) m.enabled = true;
            foreach (var m in disableWhileSeated) if (m) m.enabled = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            yield return StartCoroutine(ExpeditionQuest.Instance.Run());

            foreach (var m in disableWhileSeated) if (m) m.enabled = false;
            foreach (var m in disableDuringCall) if (m) m.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            camPos = cam.transform.position;
            camRot = cam.transform.rotation;
            yield return StartCoroutine(MoveCamera(phoneViewPoint.position, phoneViewPoint.rotation, 0.6f));
            panelCall.SetActive(true);
        }

        bool correct = choice == 0 ? call.giveIsCorrect
                     : choice == 1 ? call.verifyIsCorrect
                     : call.closeIsCorrect;

        if (choice == 1)
            yield return StartCoroutine(PlayVerification(call));

        Button chosen = choice == 0 ? btnGive : choice == 1 ? btnVerify : btnClose;
        chosen.image.color = correct ? new Color(0.2f, 0.75f, 0.3f) : new Color(0.85f, 0.2f, 0.2f);
        if (dread)
        {
            if (correct) dread.Good();
            else dread.Bad(cam, env ? env.heartbeat : null);
        }

        if (correct)
        {
            score += 10;
            GameState.Correct++;
        }
        else
            shields = Mathf.Max(0, shields - 1);

        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.SetScore(score);
            HUDManager.Instance.SetShields(shields);
        }
        if (env) env.SetHorrorAudio(shields);

        lastTip = TipFor(index, choice, correct);
        history.Add(new CallRecord
        {
            caller = callerText.text,
            correct = correct,
            lesson = Lesson(TipFor(index, choice, true)),
            flagsFound = redFlags.Found,
            flagsTotal = redFlags.Total
        });
        if (tipText) tipText.text = TipWithFlags(lastTip);
        if (tipText) tipText.gameObject.SetActive(true);
        if (btnContinue) btnContinue.gameObject.SetActive(true);

        yield return new WaitUntil(() => continuePressed);

        panelCall.SetActive(false);
        currentCall = -1;
        yield return StartCoroutine(MoveCamera(camPos, camRot, 0.6f));

        foreach (var m in disableDuringCall) if (m) m.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    IEnumerator PlayVerification(CallData call)
    {
        Color normalColor = dialogText.color;
        dialogText.color = VerifyTextColor;
        string dialing = call.verifyIsCorrect && IsLegitCaller(call)
            ? Loc.T("verify.checkCustomer")
            : Loc.T("verify.dialOfficial", OfficialNumber);

        for (float t = 0f; t < VerifyDialSeconds; t += Time.deltaTime)
        {
            int dots = 1 + (int)(t * 3f) % 3;
            dialogText.text = dialing + new string('.', dots);
            yield return null;
        }

        dialogText.text = VerificationResult(call);
        dialogText.color = normalColor;
    }

    static bool IsLegitCaller(CallData call) => call.giveIsCorrect || !call.closeIsCorrect;

    static string VerificationResult(CallData call)
    {
        if (!call.verifyIsCorrect) return Loc.T("verify.hidden");
        if (IsLegitCaller(call)) return Loc.T("verify.legit");
        return Loc.T("verify.scam");
    }

    static string Lesson(string tip)
    {
        string prefix = Loc.T("call.correctPrefix");
        if (string.IsNullOrEmpty(tip)) return "";
        return tip.StartsWith(prefix) ? tip.Substring(prefix.Length).Trim() : tip;
    }

    void Choose(int c)
    {
        if (choice >= 0) return;
        choice = c;
    }

    void ResetButtons()
    {
        btnGive.image.color = CallButtonColor;
        btnVerify.image.color = CallButtonColor;
        btnClose.image.color = CallButtonColor;
    }

    IEnumerator MoveCamera(Vector3 pos, Quaternion rot, float duration)
    {
        Vector3 p0 = cam.transform.position;
        Quaternion r0 = cam.transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            cam.transform.position = Vector3.Lerp(p0, pos, e);
            cam.transform.rotation = Quaternion.Slerp(r0, rot, e);
            yield return null;
        }
        cam.transform.position = pos;
        cam.transform.rotation = rot;
    }
}