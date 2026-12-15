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
    [Header("Label tombol Give (kosong = label bawaan)")]
    public string giveLabel;
    public string giveLabelEn;
    [TextArea(1, 3)] public string tipCorrect;
    [TextArea(1, 3)] public string tipWrong;
    [TextArea(1, 3)] public string tipGiveWrong;
    [TextArea(1, 3)] public string tipVerifyWrong;
    [TextArea(1, 3)] public string tipCloseWrong;
}

[System.Serializable]
public struct CallRecord
{
    public int index;
    public bool correct;
    public int flagsFound;
    public int flagsTotal;

    public string caller => PhoneCallManager.CallerFor(index);
    public string lesson => PhoneCallManager.LessonFor(index);
}

public partial class PhoneCallManager : MonoBehaviour
{
    const string OfficialNumber = "1500-280";
    const float VerifyDialSeconds = 1.6f;
    static readonly Color32 VerifyTextColor = new Color32(170, 210, 230, 255);

    public static PhoneCallManager Instance;
    static CallData[] cachedCalls;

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
    [Tooltip("ON = kelima telepon adalah penipuan: Give salah, Verify benar, Hang Up benar (sesuai alur). Mengabaikan centang di tiap Call")]
    public bool allCallsAreScams = true;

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
    string defaultGiveLabel;
    string defaultVerifyLabel;
    string defaultCloseLabel;

    public bool IsRinging => ringing;
    public bool InCall => currentCall >= 0;

    public static bool IsCallAudio(AudioSource source) =>
        Instance != null && Instance.ringAudio == source;

    static readonly Color32 CallPanelColor = new Color32(15, 19, 24, 248);
    static readonly Color32 CallButtonColor = new Color32(40, 48, 58, 255);

    void Awake()
    {
        Instance = this;
        cachedCalls = calls;
        if (promptText) promptText.gameObject.SetActive(false);
        if (panelCall) panelCall.SetActive(false);
    }

    void Start()
    {
        if (allCallsAreScams && calls != null)
        {
            for (int i = 0; i < calls.Length; i++)
            {
                CallData c = calls[i];
                if (c == null)
                {
                    Debug.LogError($"PhoneCallManager: call entry {i} is not configured.", this);
                    continue;
                }
                c.giveIsCorrect = false;
                c.verifyIsCorrect = true;
                c.closeIsCorrect = true;
            }
        }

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

}
