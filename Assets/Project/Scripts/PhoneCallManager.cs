using System.Collections;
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

public class PhoneCallManager : MonoBehaviour
{
    public static PhoneCallManager Instance;

    [Header("Telepon")]
    public Transform phone;              // objek Telepon (untuk bergetar)
    public AudioSource ringAudio;
    [Range(0f, 1f)] public float lowShieldRingVolume = 0.2f;

    [Header("Kamera")]
    public Camera cam;
    public Transform phoneViewPoint;
    public MonoBehaviour[] disableDuringCall;   // mis. Male_chara
    public MonoBehaviour[] disableWhileSeated;  // mis. PlayerInteractor

    [Header("UI")]
    public TMP_Text promptText;          // TextTelepon
    public GameObject panelCall;
    public TMP_FontAsset callFont;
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
    float ringBaseVolume;

    void Awake()
    {
        Instance = this;
        if (ringAudio) ringBaseVolume = ringAudio.volume;
        if (promptText) promptText.gameObject.SetActive(false);
        if (panelCall) panelCall.SetActive(false);
    }

    void Start()
    {
        btnGive.onClick.AddListener(() => Choose(0));
        btnVerify.onClick.AddListener(() => Choose(1));
        btnClose.onClick.AddListener(() => Choose(2));
        btnContinue.onClick.AddListener(() => continuePressed = true);
        ApplyCallUiStyle();
    }

    void ApplyCallUiStyle()
    {
        if (callFont)
        {
            foreach (TMP_Text text in panelCall.GetComponentsInChildren<TMP_Text>(true))
                text.font = callFont;
        }

        callerText.color = new Color32(224, 184, 137, 255);
        dialogText.color = new Color32(238, 232, 218, 255);
        tipText.color = new Color32(190, 210, 185, 255);
        callerText.alignment = TextAlignmentOptions.Center;
        dialogText.alignment = TextAlignmentOptions.Center;
        tipText.alignment = TextAlignmentOptions.Center;

        Image panelImage = panelCall.GetComponent<Image>();
        if (panelImage)
        {
            panelImage.color = new Color32(15, 19, 24, 248);

            Outline outline = panelCall.GetComponent<Outline>();
            if (!outline) outline = panelCall.AddComponent<Outline>();
            outline.effectColor = new Color32(152, 67, 55, 255);
            outline.effectDistance = new Vector2(4f, 4f);
            outline.useGraphicAlpha = false;

            Shadow shadow = panelCall.GetComponent<Shadow>();
            if (!shadow) shadow = panelCall.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(0f, -9f);
            shadow.useGraphicAlpha = true;

            GameObject accent = new GameObject("CallPanelAccent",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform accentRect = accent.GetComponent<RectTransform>();
            accentRect.SetParent(panelCall.transform, false);
            accentRect.anchorMin = new Vector2(0.04f, 0.91f);
            accentRect.anchorMax = new Vector2(0.96f, 0.92f);
            accentRect.offsetMin = Vector2.zero;
            accentRect.offsetMax = Vector2.zero;
            Image accentImage = accent.GetComponent<Image>();
            accentImage.color = new Color32(164, 75, 58, 230);
            accentImage.raycastTarget = false;
            accentRect.SetAsFirstSibling();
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
        if (env) env.SetShield(3, 0f);   // reset lingkungan ke kondisi normal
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
                HUDManager.Instance.ShowResult(false, score, 0, lastTip);
                yield break;
            }
        }

        if (env) yield return StartCoroutine(env.PlayWin());
        HUDManager.Instance.ShowResult(true, score, shields, lastTip);
    }

    IEnumerator RingUntilAnswered()
    {
        ringing = true;
        answered = false;
        ringAudio.volume = shields == 1
            ? ringBaseVolume * lowShieldRingVolume
            : ringBaseVolume;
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
        ringAudio.volume = ringBaseVolume;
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
        callerText.text = call.callerName;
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

        Button chosen = choice == 0 ? btnGive : choice == 1 ? btnVerify : btnClose;
        chosen.image.color = correct ? new Color(0.2f, 0.75f, 0.3f) : new Color(0.85f, 0.2f, 0.2f);

        if (correct)
            score += 10;
        else
            shields = Mathf.Max(0, shields - 1);

        HUDManager.Instance.SetScore(score);
        HUDManager.Instance.SetShields(shields);
        if (env) env.SetHorrorAudio(shields);

        string wrongTip = call.tipWrong;
        if (choice == 0 && !string.IsNullOrEmpty(call.tipGiveWrong))   wrongTip = call.tipGiveWrong;
        if (choice == 1 && !string.IsNullOrEmpty(call.tipVerifyWrong)) wrongTip = call.tipVerifyWrong;
        if (choice == 2 && !string.IsNullOrEmpty(call.tipCloseWrong))  wrongTip = call.tipCloseWrong;
        lastTip = correct ? call.tipCorrect : wrongTip;
        tipText.text = lastTip;
        tipText.gameObject.SetActive(true);
        btnContinue.gameObject.SetActive(true);

        yield return new WaitUntil(() => continuePressed);

        // tutup telepon, kamera kembali
        panelCall.SetActive(false);
        yield return StartCoroutine(MoveCamera(camPos, camRot, 0.6f));

        foreach (var m in disableDuringCall) if (m) m.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Choose(int c)
    {
        if (choice >= 0) return;   // abaikan klik kedua
        choice = c;
    }

    void ResetButtons()
    {
        btnGive.image.color = Color.white;
        btnVerify.image.color = Color.white;
        btnClose.image.color = Color.white;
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