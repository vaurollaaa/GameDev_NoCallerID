using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class CallData
{
    public string callerName = "Nomor tidak dikenal";
    [TextArea(2, 5)] public string dialog;
    public bool giveIsCorrect = false;    // pilihan "Berikan" benar?
    public bool verifyIsCorrect = true;   // pilihan "Verifikasi" benar?
    public bool closeIsCorrect = true;    // pilihan "Tutup" benar?
    [TextArea(1, 3)] public string tipCorrect;
    [TextArea(1, 3)] public string tipWrong;          // tip umum kalau salah
    [TextArea(1, 3)] public string tipGiveWrong;      // opsional: khusus salah di Berikan
    [TextArea(1, 3)] public string tipVerifyWrong;    // opsional: khusus salah di Verifikasi
    [TextArea(1, 3)] public string tipCloseWrong;     // opsional: khusus salah di Tutup
}

// Satu baris debrief: siapa yang menelepon, benar/salah, dan pelajarannya
public struct CallRecord
{
    public string caller;
    public bool correct;
    public string lesson;
}

public class PhoneCallManager : MonoBehaviour
{
    const string OfficialNumber = "1500-280";
    const float VerifyDialSeconds = 1.6f;
    static readonly Color32 VerifyTextColor = new Color32(170, 210, 230, 255);

    public static PhoneCallManager Instance;

    [Header("Telepon")]
    public Transform phone;              // objek Telepon (untuk bergetar)
    public AudioSource ringAudio;

    [Header("Kamera")]
    public Camera cam;
    public Transform phoneViewPoint;
    public MonoBehaviour[] disableDuringCall;   // mis. Male_chara
    public MonoBehaviour[] disableWhileSeated;  // mis. PlayerInteractor

    [Header("UI")]
    public TMP_Text promptText;          // TextTelepon
    public GameObject panelCall;
    public TMP_FontAsset callFont;
    public TMP_FontAsset callerFont;
    public TMP_Text callerText;
    public TMP_Text dialogText;
    public TMP_Text tipText;
    public Button btnGive, btnVerify, btnClose, btnContinue;

    [Header("Alur")]
    public float firstCallDelay = 4f;
    public float betweenCallDelay = 3f;
    public CallData[] calls;

    [Header("Lingkungan (Perisai)")]
    public ShieldEnvironment env;

    int shields = 3;
    int score = 0;
    int choice = -1;
    bool continuePressed;
    bool ringing, answered;
    string lastTip = "";
    readonly List<CallRecord> history = new List<CallRecord>();
    DreadFeedback dread;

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
        if (ringing && !answered && Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
            answered = true;
    }

    // Panggil ini begitu pemain selesai duduk
    public void BeginGame()
    {
        StopAllCoroutines();
        foreach (var m in disableWhileSeated) if (m) m.enabled = false;
        shields = 3;
        score = 0;
        history.Clear();
        if (env) env.SetShield(3, 0f);   // reset lingkungan ke kondisi normal
        if (HUDManager.Instance != null)
            HUDManager.Instance.ShowSeated();
        StartCoroutine(GameLoop());
    }

    [ContextMenu("Test BeginGame")]
    void TestBegin() => BeginGame();

    IEnumerator GameLoop()
    {
        for (int i = 0; i < calls.Length; i++)
        {
            yield return new WaitForSeconds(i == 0 ? firstCallDelay : betweenCallDelay);
            yield return StartCoroutine(RingUntilAnswered());

            int shieldsBefore = shields;
            yield return StartCoroutine(RunCall(calls[i]));

            // perisai berkurang -> lingkungan berubah setelah kamera kembali
            if (env && shields > 0 && shields != shieldsBefore)
                env.SetShield(shields);

            if (shields <= 0)
            {
                if (env) yield return StartCoroutine(env.PlayLose());
                ShowResultSafely(false);
                yield break;
            }
        }

        if (env) yield return StartCoroutine(env.PlayWin());
        ShowResultSafely(true);
    }

    // Tampilkan result sambil memastikan kursor bebas dan script pemain tidak menguncinya lagi
    void ShowResultSafely(bool win)
    {
        foreach (var m in disableDuringCall) if (m) m.enabled = false;
        foreach (var m in disableWhileSeated) if (m) m.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (HUDManager.Instance != null)
            HUDManager.Instance.ShowResult(win, score, win ? shields : 0, lastTip, history);
    }

    IEnumerator RingUntilAnswered()
    {
        ringing = true;
        answered = false;
        ringAudio.Play();
        promptText.gameObject.SetActive(true);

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

    IEnumerator RunCall(CallData call)
    {
        foreach (var m in disableDuringCall) if (m) m.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Vector3 camPos = cam.transform.position;
        Quaternion camRot = cam.transform.rotation;

        // kamera mendekat + gagang terangkat
        yield return StartCoroutine(MoveCamera(phoneViewPoint.position, phoneViewPoint.rotation, 0.6f));

        // tampilkan panel
        ResetButtons();
        callerText.text = string.IsNullOrWhiteSpace(call.callerName)
            ? "NOMOR TIDAK DIKENAL"
            : call.callerName.ToUpperInvariant();
        dialogText.text = call.dialog;
        tipText.gameObject.SetActive(false);
        btnContinue.gameObject.SetActive(false);
        panelCall.SetActive(true);

        choice = -1;
        continuePressed = false;
        yield return new WaitUntil(() => choice >= 0);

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
            score += 10;
        else
            shields = Mathf.Max(0, shields - 1);

        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.SetScore(score);
            HUDManager.Instance.SetShields(shields);
        }
        if (env) env.SetHorrorAudio(shields);

        string wrongTip = call.tipWrong;
        if (choice == 0 && !string.IsNullOrEmpty(call.tipGiveWrong))   wrongTip = call.tipGiveWrong;
        if (choice == 1 && !string.IsNullOrEmpty(call.tipVerifyWrong)) wrongTip = call.tipVerifyWrong;
        if (choice == 2 && !string.IsNullOrEmpty(call.tipCloseWrong))  wrongTip = call.tipCloseWrong;
        lastTip = correct ? call.tipCorrect : wrongTip;
        history.Add(new CallRecord
        {
            caller = callerText.text,
            correct = correct,
            lesson = Lesson(call.tipCorrect)
        });
        if (tipText) tipText.text = lastTip;
        if (tipText) tipText.gameObject.SetActive(true);
        if (btnContinue) btnContinue.gameObject.SetActive(true);

        yield return new WaitUntil(() => continuePressed);

        // tutup telepon, kamera kembali
        panelCall.SetActive(false);
        yield return StartCoroutine(MoveCamera(camPos, camRot, 0.6f));

        foreach (var m in disableDuringCall) if (m) m.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Verifikasi = jalur lambat tapi benar: telepon balik nomor resmi atau cek data nasabah
    IEnumerator PlayVerification(CallData call)
    {
        Color normalColor = dialogText.color;
        dialogText.color = VerifyTextColor;
        string dialing = call.verifyIsCorrect && IsLegitCaller(call)
            ? "Mengecek data nasabah di sistem Arunika"
            : "Menelepon balik nomor resmi Arunika " + OfficialNumber;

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
        if (!call.verifyIsCorrect)
            return "Nomornya disembunyikan. Tidak ada yang bisa dicek, dan penelepon makin mendesak.";
        if (IsLegitCaller(call))
            return "Data cocok: penelepon terdaftar sebagai nasabah Arunika. Panggilannya asli.";
        return "Pusat Arunika: \"Kami tidak pernah meminta kata sandi, OTP, atau kode lewat telepon.\"";
    }

    // "Tepat. Petugas asli ..." -> "Petugas asli ..."
    static string Lesson(string tip)
    {
        const string Prefix = "Tepat.";
        if (string.IsNullOrEmpty(tip)) return "";
        return tip.StartsWith(Prefix) ? tip.Substring(Prefix.Length).Trim() : tip;
    }

    void Choose(int c)
    {
        if (choice >= 0) return;   // abaikan klik kedua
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