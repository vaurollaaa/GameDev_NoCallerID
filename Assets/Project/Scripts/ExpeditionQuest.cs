using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public static class Notebook
{
    public const string Resi = "ID-8842-7731";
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
    public GameObject panelNotebook;
    public Button[] noteButtons;
    public float openTime = 0.4f;

    [Header("Audio")]
    public AudioSource sfx;
    public AudioClip clickClip;
    public AudioClip wrongClip;
    public AudioClip doneClip;

    int menuPick = -1;
    int notePick = -1;
    bool solved;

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
        btnShow.onClick.AddListener(() => menuPick = 0);
        btnLeave.onClick.AddListener(() => menuPick = 1);
        for (int i = 0; i < noteButtons.Length; i++)
        {
            int index = i;
            noteButtons[i].onClick.AddListener(() => notePick = index);
        }
    }

    public IEnumerator Run()
    {
        solved = false;
        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.ShowExplore();
            HUDManager.Instance.ShowObjective(Loc.T("quest.stand"), 6f);
        }

        SetPrompt(Loc.T("quest.promptStand"));
        yield return new WaitUntil(() => Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame);
        SetPrompt(null);
        chair.StandUp();

        if (marker) marker.SetActive(true);
        if (HUDManager.Instance != null)
            HUDManager.Instance.ShowObjective(Loc.T("quest.goOffice"), 8f);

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
        if (HUDManager.Instance != null)
            HUDManager.Instance.ShowObjective(Loc.T("quest.goBack"), 8f);

        yield return new WaitUntil(() => chair.IsSitting);

        GameState.ExpeditionDone = true;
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

        SetText(btnShow, Loc.T("quest.show"));
        SetText(btnLeave, Loc.T("quest.leave"));
        for (int i = 0; i < noteButtons.Length; i++)
            SetText(noteButtons[i], Loc.T("note." + i));
        nameText.text = Loc.T("officer.name");

        yield return StartCoroutine(OpenPanel());
        yield return StartCoroutine(Say(Loc.T("officer.greet"), 0.6f));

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
                yield return StartCoroutine(Say(Loc.T("officer.wrong"), 2.2f));
                continue;
            }

            yield return StartCoroutine(Say(Loc.T("officer.checking", Notebook.Resi), 1.6f));
            if (sfx && doneClip) sfx.PlayOneShot(doneClip);
            yield return StartCoroutine(Say(Loc.T("officer.noResi"), 4f));
            nameText.text = "";
            yield return StartCoroutine(Say(Loc.T("officer.realize"), 3f));
            solved = true;
        }

        SetMenu(false);
        yield return StartCoroutine(ClosePanel());

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        player.enabled = true;
        if (!solved && marker) marker.SetActive(true);
    }

    IEnumerator Say(string text, float hold)
    {
        lineText.text = text;
        yield return new WaitForSeconds(hold);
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
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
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