using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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

    [Header("Night 2 anomaly return")]
    public AnomalySit night2SitAnomaly;
    public DoorController night2KioskDoor;

    [Header("Night 2 after-work door knocks")]
    public AudioClip night2KnockClip;
    [Range(0f, 1f)] public float night2FirstKnockVolume = 0.85f;
    [Range(0f, 1f)] public float night2SecondKnockVolume = 1f;
    [Range(1f, 1.5f)] public float night2SecondKnockPitch = 1.2f;
    [Min(2f)] public float night2FirstKnockDelay = 2.5f;
    [Min(2f)] public float night2SecondKnockDelay = 2.2f;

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

    [Header("Night 2 officer visit")]
    public AudioClip night2OfficerStingClip;
    [Range(0f, 1f)] public float night2OfficerStingVolume = 1f;
    [Min(0.5f)] public float night2OfficerWalkSpeed = 3f;
    public Transform[] night2OfficerReturnPath;
    [Min(0f)] public float night2OfficerAppearDelay = 0.6f;
    [Min(0.5f)] public float night2OfficerSpawnDistance = 2.2f;
    [Range(30f, 150f)] public float night2OfficerLookAwayAngle = 70f;
    [Min(1f)] public float night2OfficerLookAwayTimeout = 10f;
    [Min(0f)] public float night2OfficerSnapTime = 0.08f;

    [Header("Audio Suara Petugas")]
    public AudioClip Voice;
    public AudioClip night2OfficerLine07Clip;
    public AudioClip night2OfficerLine19Clip;

    [Range(0f, 1f)]
    public float voiceVolume = 1f;

    [Min(0f)]
    public float dialogueCharDelay = 0.03f;

    [Header("Tata letak panel petugas")]
    [Tooltip(
        "ON = tata letak diatur kode saat Play. OFF = pakai persis yang ada di scene (bebas kamu edit)"
    )]
    public bool layoutFromCode = true;

    int menuPick = -1;
    int notePick = -1;
    bool solved;
    bool dialogueNextPressed;
    bool waitingDialogue;
    bool night2PackageQuestRunning;
    bool night2ReturnSequenceRunning;
    bool waitingForNight2StandUp;
    bool debugStartNight2AtOffice;
    bool night2AnomalyMonologueRunning;
    bool night2PostWorkSequenceRunning;
    bool night2WorkCompleted;
    AudioSource voiceSource;
    AudioSource night2KnockSource;
    Func<string> speakerProvider;

    void Awake()
    {
        Instance = this;
        if (promptText)
            promptText.gameObject.SetActive(false);
        if (panelOfficer)
            panelOfficer.SetActive(false);
        if (panelNotebook)
            panelNotebook.SetActive(false);
        if (marker)
            marker.SetActive(false);
    }

    void Start()
    {
        if (ComputerInteract.Instance)
            ComputerInteract.Instance.OnWorkFinished += CompleteNight2Work;
        if (layoutFromCode)
            ApplyOfficerUiStyle();
        btnShow.onClick.AddListener(() => menuPick = 0);
        btnLeave.onClick.AddListener(() => menuPick = 1);
        for (int i = 0; i < noteButtons.Length; i++)
        {
            int index = i;
            noteButtons[i].onClick.AddListener(() => notePick = index);
        }
        if (dialogueNextButton)
            dialogueNextButton.onClick.AddListener(AdvanceDialogue);
    }

    [ContextMenu("Apply Officer Layout (Preview di scene)")]
    void ApplyOfficerLayoutPreview()
    {
        ApplyOfficerUiStyle();
        if (panelOfficer)
            panelOfficer.SetActive(true);
        if (nameText)
            nameText.text = "Petugas Ekspedisi";
        if (lineText)
            lineText.text = "Selamat malam. Ada yang bisa saya bantu?";
        layoutFromCode = false;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    void ApplyOfficerUiStyle()
    {
        if (!panelOfficer)
            return;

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
            if (TMP_Settings.defaultFontAsset)
                lineText.font = TMP_Settings.defaultFontAsset;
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
            Place(
                (RectTransform)panelNotebook.transform,
                new Vector2(1000f, 230f),
                new Vector2(0f, -15f)
            );
            float step = 70f;
            float top = (noteButtons.Length - 1) * 0.5f * step;
            for (int i = 0; i < noteButtons.Length; i++)
                StyleButton(
                    noteButtons[i],
                    new Vector2(940f, 62f),
                    new Vector2(0f, top - i * step)
                );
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
        if (!button)
            return;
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
        // Night 2 has its own package-sending quest; Night 1 keeps the tracking-number flow below.
        if (GameState.Night == 2)
        {
            yield return StartCoroutine(RunNight2PackageDelivery());
            yield break;
        }

        solved = false;
        if (HUDManager.Instance != null)
            HUDManager.Instance.ShowExplore();

        if (GameState.Night == 2 && NightFlow.Instance)
            NightFlow.Instance.SetNight2ObjectiveStage(
                2,
                Loc.T("ark.obj.verifyTrack") + "\n" + Loc.T("ark.obj.standUp")
            );
        else
            ObjectiveBar.Set(() => Loc.T("ark.obj.verifyTrack") + "\n" + Loc.T("ark.obj.standUp"));
        SetPrompt(Loc.T("quest.promptStand"));
        Action refreshStandPrompt = () =>
        {
            if (promptText && promptText.gameObject.activeSelf)
                promptText.text = Loc.T("quest.promptStand");
        };
        Loc.Changed += refreshStandPrompt;
        yield return new WaitUntil(() =>
            Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame
        );
        Loc.Changed -= refreshStandPrompt;
        SetPrompt(null);
        chair.StandUp();
        ObjectiveBar.MarkCurrentDone();
        yield return new WaitForSeconds(0.5f);

        if (marker)
            marker.SetActive(true);
        if (GameState.Night == 2 && NightFlow.Instance)
            NightFlow.Instance.SetNight2ObjectiveStage(2, Loc.T("ark.obj.goOffice"));
        else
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
        if (marker)
            marker.SetActive(false);
        ObjectiveBar.MarkCurrentDone();
        yield return new WaitForSeconds(0.5f);
        if (GameState.Night == 2 && NightFlow.Instance)
            NightFlow.Instance.SetNight2ObjectiveStage(3);
        else
            ObjectiveBar.Set(() => Loc.T("ark.obj.backKiosk"));
        if (NightFlow.Instance)
            NightFlow.Instance.ShowBanner(
                () => Loc.T("ark.banner.doneTitle"),
                () => Loc.T("ark.banner.doneBody"),
                5f
            );

        yield return new WaitUntil(() => chair.IsSitting);
        ObjectiveBar.MarkCurrentDone();
        yield return new WaitForSeconds(0.5f);

        GameState.ExpeditionDone = true;
        if (GameState.Night == 2 && NightFlow.Instance)
            NightFlow.Instance.SetNight2ObjectiveStage(4);
        else
            ObjectiveBar.Hide();
        if (HUDManager.Instance != null)
            HUDManager.Instance.ShowSeated();
        yield return new WaitForSeconds(0.5f);
    }

    public void DebugStartNight2AtExpedition()
    {
        if (GameState.Night != 2)
        {
            Debug.LogWarning("Debug skip ekspedisi hanya tersedia di Night 2.", this);
            return;
        }
        if (!player || !officer)
        {
            Debug.LogError("Debug skip ekspedisi butuh referensi Player dan Officer.", this);
            return;
        }

        StopAllCoroutines();
        DebugRecordNight2Calls();
        if (PhoneCallManager.Instance) PhoneCallManager.Instance.CancelForNight2Debug();
        night2PackageQuestRunning = false;
        night2ReturnSequenceRunning = false;
        night2PostWorkSequenceRunning = false;
        night2WorkCompleted = false;
        enabled = true;
        if (chair && chair.IsSitting)
            chair.StandUp();
        player.enabled = true;
        player.isSitting = false;

        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller)
            controller.enabled = false;

        Vector3 awayFromOfficer = player.transform.position - officer.position;
        awayFromOfficer.y = 0f;
        if (awayFromOfficer.sqrMagnitude < 0.001f)
            awayFromOfficer = -officer.forward;
        awayFromOfficer.Normalize();
        Vector3 spawnPosition = officer.position + awayFromOfficer * 2.5f;
        Quaternion spawnRotation = Quaternion.LookRotation(-awayFromOfficer, Vector3.up);
        player.transform.SetPositionAndRotation(spawnPosition, spawnRotation);

        if (controller)
            controller.enabled = true;

        GameState.ExpeditionDone = false;
        debugStartNight2AtOffice = !night2PackageQuestRunning || waitingForNight2StandUp;
        if (NightFlow.Instance)
            NightFlow.Instance.DebugSkipNight2StartupForTest();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (HUDManager.Instance)
            HUDManager.Instance.ShowExplore();

        if (!night2PackageQuestRunning)
            StartCoroutine(Run());
    }

    /// <summary>Debug shortcut: skip the expedition and start the return-to-kiosk phase.</summary>
    public void DebugSkipNight2ToReturn()
    {
        if (GameState.Night != 2)
        {
            Debug.LogWarning("Debug skip balik ke kios hanya tersedia di Night 2.", this);
            return;
        }
        if (!player || !night2SitAnomaly || !night2KioskDoor)
        {
            Debug.LogError("Debug skip balik ke kios membutuhkan Player, AnomalySit, dan DoorController kios.", this);
            return;
        }

        StopAllCoroutines();
        DebugRecordNight2Calls();
        if (PhoneCallManager.Instance) PhoneCallManager.Instance.CancelForNight2Debug();
        enabled = true;
        night2PackageQuestRunning = false;
        night2ReturnSequenceRunning = false;
        waitingForNight2StandUp = false;
        debugStartNight2AtOffice = false;
        night2AnomalyMonologueRunning = false;
        night2WorkCompleted = false;
        solved = true;
        lineProvider = null;
        speakerProvider = null;
        waitingDialogue = false;
        dialogueNextPressed = false;

        if (promptText) promptText.gameObject.SetActive(false);
        if (marker) marker.SetActive(false);
        if (panelNotebook) panelNotebook.SetActive(false);
        if (panelOfficer) panelOfficer.SetActive(false);
        if (dialogueNextIndicator) dialogueNextIndicator.gameObject.SetActive(false);
        if (chair && chair.IsSitting) chair.StandUp();
        player.enabled = true;
        player.isSitting = false;

        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller) controller.enabled = false;

        // Place the player just outside the kiosk door, facing its entrance.
        Vector3 spawn = night2KioskDoor.transform.position - night2KioskDoor.transform.forward * 2.5f;
        spawn.y = player.transform.position.y;
        Vector3 toDoor = night2KioskDoor.transform.position - spawn;
        toDoor.y = 0f;
        if (toDoor.sqrMagnitude > 0.001f)
            player.transform.SetPositionAndRotation(spawn, Quaternion.LookRotation(toDoor, Vector3.up));
        else
            player.transform.position = spawn;

        if (controller) controller.enabled = true;

        night2KioskDoor.MoveTo(0f, 0.01f);
        night2SitAnomaly.ResetForDebug();
        GameState.ExpeditionDone = false;
        if (NightFlow.Instance)
        {
            NightFlow.Instance.DebugSkipNight2StartupForTest();
            NightFlow.Instance.SetNight2ObjectiveStage(12);
        }
        if (HUDManager.Instance) HUDManager.Instance.ShowExplore();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        StartCoroutine(RunNight2ReturnSequence(true));
    }

    IEnumerator RunNight2PackageDelivery()
    {
        night2PackageQuestRunning = true;
        solved = false;
        if (HUDManager.Instance != null)
            HUDManager.Instance.ShowExplore();

        bool skipStandUp = debugStartNight2AtOffice;
        debugStartNight2AtOffice = false;
        if (!skipStandUp)
        {
            if (NightFlow.Instance)
                NightFlow.Instance.SetNight2ObjectiveStage(11);
            SetPrompt(Loc.T("quest.promptStand"));
            Action refreshStandPrompt = () =>
            {
                if (promptText && promptText.gameObject.activeSelf)
                    promptText.text = Loc.T("quest.promptStand");
            };
            Loc.Changed += refreshStandPrompt;
            waitingForNight2StandUp = true;
            yield return new WaitUntil(() =>
                debugStartNight2AtOffice
                || (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
            );
            waitingForNight2StandUp = false;
            Loc.Changed -= refreshStandPrompt;
            SetPrompt(null);
            skipStandUp = debugStartNight2AtOffice;
            debugStartNight2AtOffice = false;
            if (!skipStandUp)
            {
                chair.StandUp();
                yield return new WaitUntil(() => chair.StandUpAnimationComplete);
                ObjectiveBar.MarkCurrentDone();
                yield return new WaitForSeconds(0.5f);
            }
            if (PhoneCallManager.Instance) PhoneCallManager.Instance.SetWalking(true);
            if (player) player.enabled = true;
        }

        if (!skipStandUp && night2KioskDoor && NightFlow.Instance)
        {
            NightFlow.Instance.SetNight2ObjectiveStage(13);
            if (player)
            {
                yield return new WaitUntil(() => IsPlayerNearDoor(night2KioskDoor, 2.5f));
                ObjectiveBar.MarkCurrentDone();
                yield return new WaitForSeconds(0.5f);
            }

            NightFlow.Instance.SetNight2ObjectiveStage(12);
            yield return new WaitUntil(() => night2KioskDoor.IsOpen && !night2KioskDoor.IsMoving);
            ObjectiveBar.MarkCurrentDone();
            yield return new WaitForSeconds(0.5f);

            NightFlow.Instance.SetNight2ObjectiveStage(9);
            yield return new WaitUntil(() => night2KioskDoor.IsClosed);
            ObjectiveBar.MarkCurrentDone();
            yield return new WaitForSeconds(0.5f);
        }

        if (marker)
            marker.SetActive(true);
        if (NightFlow.Instance)
            NightFlow.Instance.SetNight2ObjectiveStage(3);

        while (!solved)
        {
            int stage = NightFlow.Instance ? NightFlow.Instance.Night2ObjectiveStage : 3;
            bool objectiveAllowsOfficer = NightFlow.Instance == null || stage == 3 || stage == 14;
            bool near = objectiveAllowsOfficer && LookingAtOfficer();
            if (near && NightFlow.Instance && stage == 3)
                NightFlow.Instance.SetNight2ObjectiveStage(14);
            SetPrompt(near ? Loc.T("quest.promptTalk") : null);
            if (near && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                yield return StartCoroutine(Night2SendingDialogue());
            yield return null;
        }

        ObjectiveBar.MarkCurrentDone();
        yield return new WaitForSeconds(0.5f);
        yield return StartCoroutine(RunNight2ReturnSequence());
    }

    bool IsPlayerNearDoor(DoorController door, float maxDistance)
    {
        if (!player || !door) return false;

        Vector3 doorPos = door.transform.position;
        Renderer[] renderers = door.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            doorPos = b.center;
        }

        Vector2 pXZ = new Vector2(player.transform.position.x, player.transform.position.z);
        Vector2 dXZ = new Vector2(doorPos.x, doorPos.z);
        return Vector2.Distance(pXZ, dXZ) <= maxDistance;
    }

    IEnumerator RunNight2ReturnSequence(bool startAtDoor = false)
    {
        if (night2ReturnSequenceRunning) yield break;
        night2ReturnSequenceRunning = true;
        night2PackageQuestRunning = true;
        solved = true;
        SetPrompt(null);
        if (marker) marker.SetActive(false);
        if (NightFlow.Instance)
            NightFlow.Instance.SetNight2ObjectiveStage(startAtDoor ? 12 : 4);

        // Start the return-thought as the objective switches back to the kiosk.
        if (!startAtDoor && InnerMonologue.Instance)
            InnerMonologue.Instance.Show("night2.returnThought");

        if (night2SitAnomaly)
        {
            night2SitAnomaly.Arm();
            yield return new WaitUntil(() => night2SitAnomaly.SequenceCompleted);
        }
        else
        {
            Debug.LogError("Night 2 return requires the AnomalySit sequence reference.", this);
        }

        if (chair)
            yield return new WaitUntil(() => chair.IsSitting);
        ObjectiveBar.MarkCurrentDone();
        yield return new WaitForSeconds(0.5f);
        GameState.ExpeditionDone = true;
        if (NightFlow.Instance) NightFlow.Instance.SetNight2ObjectiveStage(6);
        if (ComputerInteract.Instance) ComputerInteract.Instance.UnlockNight2Work();
        if (HUDManager.Instance) HUDManager.Instance.ShowSeated();
        yield return new WaitForSeconds(0.5f);
        night2PackageQuestRunning = false;
        night2ReturnSequenceRunning = false;

        // The knock sequence belongs after the Night 2 work phase. Keep the
        // expedition flow alive until the work system reports completion.
        night2WorkCompleted = false;
        yield return new WaitUntil(() => night2WorkCompleted);
        ObjectiveBar.MarkCurrentDone();
        yield return new WaitForSeconds(0.5f);
        yield return StartCoroutine(Night2PostWorkDoorKnocks());
    }

    /// <summary>Call from the Night 2 work completion event after the anomaly.</summary>
    public void CompleteNight2Work()
    {
        if (GameState.Night != 2 || night2WorkCompleted) return;
        night2WorkCompleted = true;
    }

    void DebugRecordNight2Calls()
    {
        int last = GameState.FirstCallIndex + GameState.CallCount;
        for (int i = 0; i < last; i++)
        {
            bool exists = false;
            foreach (CallRecord record in GameState.History)
            {
                if (record.index == i)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
                GameState.History.Add(new CallRecord { index = i, correct = true });
        }
        GameState.SaveProgress();
    }

    /// <summary>F7 test shortcut: start the post-work knock sequence from the kiosk chair.</summary>
    public void DebugStartNight2AfterWork()
    {
        if (GameState.Night != 2)
        {
            Debug.LogWarning("Debug after-work hanya tersedia di Night 2.", this);
            return;
        }
        if (!chair || !player || !night2KioskDoor)
        {
            Debug.LogError("Debug after-work membutuhkan Chair, Player, dan pintu kios.", this);
            return;
        }

        StopAllCoroutines();
        DebugRecordNight2Calls();
        if (PhoneCallManager.Instance) PhoneCallManager.Instance.CancelForNight2Debug();
        if (NightFlow.Instance)
        {
            NightFlow.Instance.StopAllCoroutines();
        }
        if (InnerMonologue.Instance) InnerMonologue.Instance.StopAllCoroutines();
        if (night2SitAnomaly) night2SitAnomaly.StopAllCoroutines();
        night2PackageQuestRunning = false;
        night2ReturnSequenceRunning = false;
        night2PostWorkSequenceRunning = false;
        waitingForNight2StandUp = false;
        debugStartNight2AtOffice = false;
        night2AnomalyMonologueRunning = false;
        night2WorkCompleted = true;
        solved = true;
        lineProvider = null;
        speakerProvider = null;
        waitingDialogue = false;
        dialogueNextPressed = false;
        if (promptText) promptText.gameObject.SetActive(false);
        if (marker) marker.SetActive(false);
        if (panelNotebook) panelNotebook.SetActive(false);
        if (panelOfficer) panelOfficer.SetActive(false);
        if (dialogueNextIndicator) dialogueNextIndicator.gameObject.SetActive(false);
        if (HUDManager.Instance)
        {
            HUDManager.Instance.hudExplore.SetActive(false);
            HUDManager.Instance.hudSeated.SetActive(false);
            HUDManager.Instance.panelResult.SetActive(false);
        }

        enabled = true;
        player.enabled = true;
        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller) controller.enabled = true;
        bool beginPhoneGameOnSit = chair.startPhoneGameOnSit;
        chair.startPhoneGameOnSit = false;
        chair.ForceSit();
        chair.startPhoneGameOnSit = beginPhoneGameOnSit;
        if (night2SitAnomaly) night2SitAnomaly.ResetForDebug();

        GameState.ExpeditionDone = true;
        if (NightFlow.Instance)
        {
            NightFlow.Instance.DebugSkipNight2StartupForTest();
            NightFlow.Instance.SetNight2ObjectiveStage(6);
        }
        if (HUDManager.Instance) HUDManager.Instance.ShowSeated();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1f;
        StartCoroutine(Night2PostWorkDoorKnocks());
    }

    IEnumerator Night2PostWorkDoorKnocks()
    {
        if (night2PostWorkSequenceRunning) yield break;
        night2PostWorkSequenceRunning = true;

        yield return StartCoroutine(CloseNight2Door());
        yield return new WaitForSeconds(night2FirstKnockDelay);
        PlayNight2Knock(night2FirstKnockVolume, 1f);
        yield return ShowNight2Monologue("night2.doorKnock.1.question");
        yield return StartCoroutine(Night2CheckOutsideAndReturnToChair());
        yield return ShowNight2Monologue("night2.doorKnock.1.empty");

        if (NightFlow.Instance) NightFlow.Instance.SetNight2ObjectiveStage(8);
        if (chair) yield return new WaitUntil(() => chair.IsSitting);
        ObjectiveBar.MarkCurrentDone();
        yield return new WaitForSeconds(0.5f);

        yield return StartCoroutine(CloseNight2Door());
        yield return new WaitForSeconds(night2SecondKnockDelay);
        PlayNight2Knock(night2SecondKnockVolume, night2SecondKnockPitch);
        yield return ShowNight2Monologue("night2.doorKnock.2.question");
        yield return StartCoroutine(Night2CheckOutsideAndReturnToChair());
        yield return StartCoroutine(Night2OfficerVisit());

        if (NightFlow.Instance) NightFlow.Instance.SetNight2ObjectiveStage(8);
        if (chair) yield return new WaitUntil(() => chair.IsSitting);
        ObjectiveBar.MarkCurrentDone();
        yield return new WaitForSeconds(0.5f);
        ObjectiveBar.Hide();

        // Closing monologue after returning to chair
        if (InnerMonologue.Instance)
            yield return StartCoroutine(InnerMonologue.Instance.ShowKeysAndWait(
                "night2.outro.1", "night2.outro.2", "night2.outro.3", "night2.outro.4"
            ));

        // Direct end-of-night transition (same path as Night 1 / old Night 2)
        if (NightFlow.Instance)
            yield return StartCoroutine(NightFlow.Instance.NightTransition(2));

        night2PostWorkSequenceRunning = false;
    }

    IEnumerator Night2OfficerVisit()
    {
        if (!officer || !player)
        {
            Debug.LogError("Night 2 officer visit membutuhkan Officer dan Player.", this);
            yield break;
        }

        Vector3 homePosition = officer.position;
        Quaternion homeRotation = officer.rotation;

        Vector3 refDir = player.transform.forward;
        refDir.y = 0f;
        refDir.Normalize();

        yield return new WaitForSeconds(night2OfficerAppearDelay);

        float waited = 0f;
        while (player.cameraTransform && waited < night2OfficerLookAwayTimeout)
        {
            Vector3 look = player.cameraTransform.forward;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f && Vector3.Angle(look, refDir) >= night2OfficerLookAwayAngle)
                break;
            waited += Time.deltaTime;
            yield return null;
        }

        Vector3 origin = player.transform.position;
        float dist = night2OfficerSpawnDistance;
        if (
            Physics.Raycast(
                origin + Vector3.up * 1.2f,
                refDir,
                out RaycastHit hit,
                dist + 0.5f,
                ~0,
                QueryTriggerInteraction.Ignore
            )
        )
            dist = Mathf.Max(1.2f, hit.distance - 0.6f);

        Vector3 spawnPos = origin + refDir * dist;
        spawnPos.y = origin.y;

        officer.SetPositionAndRotation(spawnPos, Quaternion.LookRotation(-refDir, Vector3.up));
        FaceOfficer();
        if (night2OfficerStingClip)
            PlayOfficerSting();

        player.enabled = false;
        if (player.anim) player.anim.SetFloat("Speed", 0f);

        yield return StartCoroutine(FacePlayerToOfficer(night2OfficerSnapTime));
        yield return new WaitForSeconds(0.6f);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetPrompt(null);
        SetMenu(false);
        if (panelNotebook) panelNotebook.SetActive(false);
        lineText.gameObject.SetActive(true);
        dialogueNextPressed = false;

        Action refreshDialogue = RefreshDialogueTexts;
        refreshDialogue();
        Loc.Changed += refreshDialogue;
        yield return StartCoroutine(OpenPanel());

        string[] keys =
        {
            "night2.haunt.01", "night2.haunt.02", "night2.haunt.03", "night2.haunt.04",
            "night2.haunt.05", "night2.haunt.06", "night2.haunt.07", "night2.haunt.08",
            "night2.haunt.09", "night2.haunt.10", "night2.haunt.11", "night2.haunt.12",
            "night2.haunt.13", "night2.haunt.14", "night2.haunt.15", "night2.haunt.16",
            "night2.haunt.17", "night2.haunt.18", "night2.haunt.19", "night2.haunt.20",
            "night2.haunt.21",
        };
        bool[] officerLines =
        {
            true, false, true, false,
            true, false, true, false,
            true, false, true, false,
            true, false, true, false,
            true, false, true, false,
            true,
        };

        for (int i = 0; i < keys.Length; i++)
            yield return StartCoroutine(SayNight2(keys[i], officerLines[i] ? "officer.name" : ""));

        Loc.Changed -= refreshDialogue;
        lineProvider = null;
        speakerProvider = null;
        waitingDialogue = false;
        if (dialogueNextIndicator)
            dialogueNextIndicator.gameObject.SetActive(false);
        lineText.fontStyle = FontStyles.Normal;
        yield return StartCoroutine(ClosePanel());

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (player) player.ResetToStandingView();
        if (player) player.enabled = true;

        yield return StartCoroutine(WalkOfficerBack(homePosition, homeRotation));
    }

    IEnumerator WalkOfficerBack(Vector3 homePosition, Quaternion homeRotation)
    {
        List<Vector3> points = new List<Vector3>();

        if (night2OfficerReturnPath != null && night2OfficerReturnPath.Length > 0)
        {
            foreach (Transform p in night2OfficerReturnPath)
                if (p) points.Add(p.position);
            points.Add(homePosition);
        }
        else
        {
            UnityEngine.AI.NavMeshPath path = new UnityEngine.AI.NavMeshPath();
            Vector3 start = officer.position;
            Vector3 end = homePosition;

            bool startOk = UnityEngine.AI.NavMesh.SamplePosition(
                start, out UnityEngine.AI.NavMeshHit sh, 5f, UnityEngine.AI.NavMesh.AllAreas);
            bool endOk = UnityEngine.AI.NavMesh.SamplePosition(
                end, out UnityEngine.AI.NavMeshHit eh, 5f, UnityEngine.AI.NavMesh.AllAreas);
            if (startOk) start = sh.position;
            if (endOk) end = eh.position;

            bool found = UnityEngine.AI.NavMesh.CalculatePath(
                start, end, UnityEngine.AI.NavMesh.AllAreas, path);

            Debug.Log(
                "[OfficerWalk] startOnMesh=" + startOk + " endOnMesh=" + endOk +
                " found=" + found + " status=" + path.status +
                " corners=" + path.corners.Length
            );

            if (found && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete && path.corners.Length > 1)
            {
                points.AddRange(path.corners);
                for (int i = 0; i < path.corners.Length - 1; i++)
                    Debug.DrawLine(path.corners[i], path.corners[i + 1], Color.red, 30f);
            }
            else
            {
                Debug.LogWarning("[OfficerWalk] Path tidak lengkap, jalan lurus.", this);
                points.Add(homePosition);
            }
        }

        Animator officerAnim = officer.GetComponent<Animator>();
        if (officerAnim)
        {
            officerAnim.speed = 1f;
            officerAnim.SetBool("Walk", true);
        }

        foreach (Vector3 corner in points)
        {
            Vector3 target = new Vector3(corner.x, homePosition.y, corner.z);
            while (true)
            {
                Vector3 flat = target - officer.position;
                flat.y = 0f;
                if (flat.magnitude <= 0.05f) break;

                Quaternion look = Quaternion.LookRotation(flat);
                officer.rotation = Quaternion.RotateTowards(officer.rotation, look, 360f * Time.deltaTime);
                officer.position = Vector3.MoveTowards(
                    officer.position,
                    target,
                    night2OfficerWalkSpeed * Time.deltaTime
                );
                yield return null;
            }
        }

        if (officerAnim) officerAnim.SetBool("Walk", false);
        officer.SetPositionAndRotation(homePosition, homeRotation);
    }

    IEnumerator FacePlayerToOfficer(float duration)
    {
        if (!player || !officer || !player.cameraTransform) yield break;

        if (player.anim) player.anim.SetFloat("Speed", 0f);

        Transform root = player.transform;
        Transform cam = player.cameraTransform;

        Vector3 flat = officer.position - root.position;
        flat.y = 0f;
        Quaternion rootFrom = root.rotation;
        Quaternion rootTo = flat.sqrMagnitude > 0.001f ? Quaternion.LookRotation(flat) : rootFrom;

        Vector3 toHead = (officer.position + Vector3.up * officerHeadHeight - cam.position).normalized;
        float pitch = -Mathf.Asin(Mathf.Clamp(toHead.y, -1f, 1f)) * Mathf.Rad2Deg;
        Quaternion camFrom = cam.localRotation;
        Quaternion camTo = Quaternion.Euler(pitch, 0f, 0f);

        float d = Mathf.Max(0.01f, duration);
        for (float t = 0f; t < 1f; t += Time.deltaTime / d)
        {
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 4f);
            root.rotation = Quaternion.Slerp(rootFrom, rootTo, e);
            cam.localRotation = Quaternion.Slerp(camFrom, camTo, e);
            yield return null;
        }
        root.rotation = rootTo;
        cam.localRotation = camTo;

        Vector3 basePos = cam.localPosition;
        for (float s = 0f; s < 0.25f; s += Time.deltaTime)
        {
            float fade = 1f - s / 0.25f;
            cam.localPosition = basePos + UnityEngine.Random.insideUnitSphere * 0.04f * fade;
            yield return null;
        }
        cam.localPosition = basePos;
    }

    void PlayOfficerSting()
    {
        if (!night2OfficerStingClip) return;

        GameObject go = new GameObject("OfficerSting");
        go.transform.position = officer.position;
        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = night2OfficerStingClip;
        src.spatialBlend = 0f;
        src.volume = Mathf.Min(1f, night2OfficerStingVolume);
        src.Play();

        int extra = Mathf.CeilToInt(Mathf.Max(0f, night2OfficerStingVolume - 1f));
        float remainder = night2OfficerStingVolume - 1f;
        for (int i = 0; i < extra; i++)
        {
            AudioSource layer = go.AddComponent<AudioSource>();
            layer.clip = night2OfficerStingClip;
            layer.spatialBlend = 0f;
            layer.volume = Mathf.Clamp01(remainder - i);
            layer.Play();
        }

        Destroy(go, night2OfficerStingClip.length + 0.5f);
    }

    IEnumerator CloseNight2Door()
    {
        if (!night2KioskDoor || !night2KioskDoor.IsOpen) yield break;
        float closeDuration = Mathf.Max(0.05f, night2KioskDoor.duration);
        night2KioskDoor.MoveTo(0f, closeDuration);
        yield return new WaitForSeconds(closeDuration);
    }

    IEnumerator Night2CheckOutsideAndReturnToChair()
    {
        if (NightFlow.Instance) NightFlow.Instance.SetNight2ObjectiveStage(11);
        if (chair && chair.IsSitting)
        {
            yield return new WaitUntil(() =>
                Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame
            );
            chair.StandUp();
            yield return new WaitUntil(() => chair.StandUpAnimationComplete);
            ObjectiveBar.MarkCurrentDone();
            yield return new WaitForSeconds(0.5f);
        }
        if (PhoneCallManager.Instance) PhoneCallManager.Instance.SetWalking(true);
        if (player) player.enabled = true;

        if (NightFlow.Instance) NightFlow.Instance.SetNight2ObjectiveStage(7);

        yield return WaitForPlayerToExitKiosk();
        ObjectiveBar.MarkCurrentDone();
        yield return new WaitForSeconds(0.5f);
    }

    IEnumerator WaitForPlayerToExitKiosk()
    {
        if (!player || !night2KioskDoor) yield break;

        Vector3 doorPosition = night2KioskDoor.transform.position;
        Vector3 outward = doorPosition - player.transform.position;
        outward.y = 0f;
        if (outward.sqrMagnitude < 0.001f)
        {
            Debug.LogError("Tidak bisa menentukan arah keluar kios untuk sequence ketukan Night 2.", this);
            yield break;
        }
        outward.Normalize();

        yield return new WaitUntil(() =>
        {
            Vector3 fromDoor = player.transform.position - doorPosition;
            fromDoor.y = 0f;
            return night2KioskDoor.IsOpen && Vector3.Dot(fromDoor, outward) > 0.8f;
        });
    }

    IEnumerator ShowNight2Monologue(string key)
    {
        if (InnerMonologue.Instance)
            yield return StartCoroutine(InnerMonologue.Instance.ShowKeysAndWait(key));
    }

    void PlayNight2Knock(float volume, float pitch)
    {
        if (!night2KnockClip || !night2KioskDoor) return;
        if (!night2KnockSource)
        {
            night2KnockSource = night2KioskDoor.gameObject.AddComponent<AudioSource>();
            night2KnockSource.playOnAwake = false;
            night2KnockSource.spatialBlend = 1f;
            night2KnockSource.minDistance = 1.5f;
            night2KnockSource.maxDistance = 22f;
            night2KnockSource.dopplerLevel = 0f;
        }

        night2KnockSource.pitch = pitch;
        night2KnockSource.PlayOneShot(night2KnockClip, volume);
    }

    /// <summary>Called by AnomalySit.onMonologue after the lights come back on.</summary>
    public void PlayNight2SitAnomalyMonologues()
    {
        if (GameState.Night != 2 || night2AnomalyMonologueRunning)
            return;
        StartCoroutine(Night2SitAnomalyMonologueRoutine());
    }

    IEnumerator Night2SitAnomalyMonologueRoutine()
    {
        night2AnomalyMonologueRunning = true;
        if (InnerMonologue.Instance)
            yield return StartCoroutine(
                InnerMonologue.Instance.ShowKeysAndWait("night2.anomaly.1", "night2.anomaly.2")
            );

        if (night2SitAnomaly)
            night2SitAnomaly.MarkMonologueComplete();

        if (NightFlow.Instance && night2KioskDoor)
        {
            NightFlow.Instance.SetNight2ObjectiveStage(9);
            yield return new WaitUntil(() => night2KioskDoor.IsClosed);
            ObjectiveBar.MarkCurrentDone();
            yield return new WaitForSeconds(0.5f);
        }

        if (NightFlow.Instance)
            NightFlow.Instance.SetNight2ObjectiveStage(5);
        night2AnomalyMonologueRunning = false;
    }

    // Night 2 only: send a package. The Night 1 tracking-number conversation remains in Dialogue().
    IEnumerator Night2SendingDialogue()
    {
        if (NightFlow.Instance && NightFlow.Instance.Night2ObjectiveStage != 3 && NightFlow.Instance.Night2ObjectiveStage != 14) yield break;
        player.enabled = false;
        if (player.anim) player.anim.SetFloat("Speed", 0f);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetPrompt(null);
        if (marker)
            marker.SetActive(false);
        FaceOfficer();
        SetMenu(false);
        if (panelNotebook)
            panelNotebook.SetActive(false);
        lineText.gameObject.SetActive(true);
        dialogueNextPressed = false;

        Action refreshDialogue = RefreshDialogueTexts;
        refreshDialogue();
        Loc.Changed += refreshDialogue;
        yield return StartCoroutine(OpenPanel());

        OfficerScene officerScene = officer ? officer.GetComponent<OfficerScene>() : null;

        string[] keys =
        {
            "night2.ship.01",
            "night2.ship.02",
            "night2.ship.03",
            "night2.ship.04",
            "night2.ship.05",
            "night2.ship.06",
            "night2.ship.07",
            "night2.ship.08",
            "night2.ship.09",
            "night2.ship.10",
            "night2.ship.11",
            "night2.ship.12",
            "night2.ship.13",
            "night2.ship.14",
            "night2.ship.15",
            "night2.ship.16",
            "night2.ship.17",
            "night2.ship.18",
            "night2.ship.19",
            "night2.ship.20",
            "night2.ship.21",
            "night2.ship.22",
            "night2.ship.23",
            "night2.ship.24",
        };
        // Explicit speaker map: the slogan and house-count warning are both Officer lines.
        bool[] officerLines =
        {
            true, false, true, false, true, false, true, false,
            true, false, true, false, true, false, true, false,
            true, false, true, false, true, true, false, true,
        };
        // Use the explicit speaker map above; Player lines keep a blank name label.
        for (int i = 0; i < keys.Length; i++)
        {
            bool officerSpeaking = officerLines[i];
            int currentLine = i;
            Action onLineComplete = officerScene
                ? () => officerScene.CompleteDialogueLine(currentLine)
                : null;
            if (officerScene)
                officerScene.BeginDialogueLine(i, Loc.T(keys[i]), dialogueCharDelay, officerSpeaking);

            yield return StartCoroutine(
                SayNight2(keys[i], officerSpeaking ? "officer.name" : "", false, onLineComplete)
            );
            // Leave a full beat after the player's "Huh?" before the final threat appears.
            if (i == 22)
                yield return new WaitForSeconds(1f);
        }

        if (officerScene)
            officerScene.EndConversation();

        solved = true;
        Loc.Changed -= refreshDialogue;
        lineProvider = null;
        speakerProvider = null;
        waitingDialogue = false;
        if (dialogueNextIndicator)
            dialogueNextIndicator.gameObject.SetActive(false);
        lineText.fontStyle = FontStyles.Normal;
        yield return StartCoroutine(ClosePanel());

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        player.enabled = true;

        // This thought plays after the officer conversation and panel have finished.
        if (InnerMonologue.Instance)
            yield return StartCoroutine(
                InnerMonologue.Instance.ShowKeysAndWait("night2.afterExpedition")
            );
    }

    IEnumerator SayNight2(
        string key,
        string speakerKey,
        bool narration = false,
        Action onLineComplete = null
    )
    {
        lineProvider = () => Loc.T(key);
        if (string.IsNullOrEmpty(speakerKey))
            speakerProvider = () => "";
        else
            speakerProvider = () => Loc.T(speakerKey);
        if (nameText)
            nameText.text = speakerProvider();
        waitingDialogue = true;
        lineText.fontStyle = narration ? FontStyles.Italic : FontStyles.Normal;
        lineText.text = lineProvider() + "  ▼";
        lineText.maxVisibleCharacters = 0;
        lineText.ForceMeshUpdate();
        int count = lineText.textInfo.characterCount;
        if (dialogueNextIndicator)
            dialogueNextIndicator.gameObject.SetActive(true);

        // Per-line voice override for specific Night 2 officer lines.
        // The clip plays after the line is fully typed out, and stops
        // automatically when the next line starts (voiceSource.Stop() below).
        bool isSpecialLine = key == "night2.haunt.07" || key == "night2.haunt.19";
        AudioClip specialClip = key == "night2.haunt.07" ? night2OfficerLine07Clip : night2OfficerLine19Clip;

        // Play the shared dialogue voice at the start of regular lines only.
        if (!isSpecialLine && Voice)
        {
            if (!voiceSource)
            {
                voiceSource = gameObject.AddComponent<AudioSource>();
                voiceSource.playOnAwake = false;
                voiceSource.spatialBlend = 0f;
            }
            voiceSource.clip = Voice;
            voiceSource.volume = voiceVolume;
            voiceSource.Play();
        }

        // First click reveals the current line; a later click advances to the next speaker.
        bool fastForwarded = false;
        for (int visible = 1; visible <= count; visible++)
        {
            if (DialogueAdvancePressed())
            {
                lineText.maxVisibleCharacters = count;
                fastForwarded = true;
                break;
            }

            lineText.maxVisibleCharacters = visible;
            float elapsed = 0f;
            while (elapsed < dialogueCharDelay)
            {
                if (DialogueAdvancePressed())
                {
                    lineText.maxVisibleCharacters = count;
                    fastForwarded = true;
                    break;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }
            if (fastForwarded)
                break;
        }

        if (voiceSource && voiceSource.isPlaying)
            voiceSource.Stop();

        // Play the per-line clip after the dialog line finishes.
        if (isSpecialLine && specialClip)
        {
            if (!voiceSource)
            {
                voiceSource = gameObject.AddComponent<AudioSource>();
                voiceSource.playOnAwake = false;
                voiceSource.spatialBlend = 0f;
            }
            voiceSource.clip = specialClip;
            voiceSource.volume = voiceVolume;
            voiceSource.Play();
        }

        onLineComplete?.Invoke();

        dialogueNextPressed = false;
        if (fastForwarded)
            yield return StartCoroutine(DrainNight2DialogueInput());
        while (!DialogueAdvancePressed())
            yield return null;
        dialogueNextPressed = false;
        yield return StartCoroutine(DrainNight2DialogueInput());
        waitingDialogue = false;
        if (dialogueNextIndicator)
            dialogueNextIndicator.gameObject.SetActive(false);
    }

    IEnumerator DrainNight2DialogueInput()
    {
        // Wait for the click/key that was just used to finish or advance this line
        // to be released, including the UI Button's onClick release event.
        while (
            (Mouse.current != null && Mouse.current.leftButton.isPressed)
            || (
                Keyboard.current != null
                && (Keyboard.current.spaceKey.isPressed || Keyboard.current.enterKey.isPressed)
            )
        )
            yield return null;
        yield return null;
        dialogueNextPressed = false;
    }

    bool DialogueAdvancePressed()
    {
        if (dialogueNextPressed)
            return true;
        var keyboard = Keyboard.current;
        if (
            keyboard != null
            && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
        )
            return true;
        return !dialogueNextButton
            && Mouse.current != null
            && Mouse.current.leftButton.wasPressedThisFrame;
    }

    bool LookingAtOfficer()
    {
        if (officer == null || player == null || player.cameraTransform == null)
            return false;
        Transform cam = player.cameraTransform;
        Vector3 to = officer.position + Vector3.up * officerHeadHeight - cam.position;
        return to.magnitude < talkDistance && Vector3.Angle(cam.forward, to) < talkAngle;
    }

    void SetPrompt(string text)
    {
        if (promptText == null)
            return;
        promptText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        if (!string.IsNullOrEmpty(text))
            promptText.text = text;
    }

    IEnumerator Dialogue()
    {
        player.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetPrompt(null);
        if (marker)
            marker.SetActive(false);
        FaceOfficer();

        Action refreshDialogue = RefreshDialogueTexts;
        refreshDialogue();
        Loc.Changed += refreshDialogue;
        if (GameState.Night == 2 && NightFlow.Instance)
            NightFlow.Instance.SetNight2ObjectiveStage(2, Loc.T("ark.obj.talkOfficer"));
        else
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
                if (sfx && wrongClip)
                    sfx.PlayOneShot(wrongClip);
                yield return StartCoroutine(Say(() => Loc.T("officer.wrong"), 2.2f, Voice));
                continue;
            }

            yield return StartCoroutine(
                Say(() => Loc.T("officer.checking", Notebook.Resi), 1.6f, Voice)
            );
            if (sfx && doneClip)
                sfx.PlayOneShot(doneClip);
            yield return StartCoroutine(Say(() => Loc.T("ark.officer.notFound"), 3f, Voice));
            if (GameState.Night == 2)
                yield return StartCoroutine(
                    Say(() => Loc.T("ark.officer.packageDetails"), 4f, Voice)
                );
            yield return StartCoroutine(Say(() => Loc.T("ark.officer.noPhonePay"), 3.5f, Voice));
            if (GameState.Night == 2)
                yield return StartCoroutine(Say(() => Loc.T("ark.officer.safeSteps"), 4f, Voice));
            yield return StartCoroutine(Say(() => Loc.T("ark.officer.useOfficial"), 4f, Voice));
            solved = true;
        }

        Loc.Changed -= refreshDialogue;
        lineProvider = null;
        waitingDialogue = false;
        if (dialogueNextIndicator)
            dialogueNextIndicator.gameObject.SetActive(false);
        SetMenu(false);
        yield return StartCoroutine(ClosePanel());

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        player.enabled = true;
        if (!solved && marker)
            marker.SetActive(true);
    }

    Func<string> lineProvider;

    IEnumerator Say(Func<string> text, float hold, AudioClip voice = null)
    {
        lineProvider = text;
        speakerProvider = null;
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

        if (dialogueNextIndicator)
            dialogueNextIndicator.gameObject.SetActive(true);
        dialogueNextPressed = false;
        float elapsed = 0f;
        bool skipped = false;
        for (int visible = 1; visible <= characterCount; visible++)
        {
            if (
                Keyboard.current != null
                && (
                    Keyboard.current.spaceKey.wasPressedThisFrame
                    || Keyboard.current.enterKey.wasPressedThisFrame
                )
            )
                dialogueNextPressed = true;
            if (
                Mouse.current != null
                && Mouse.current.leftButton.wasPressedThisFrame
                && !dialogueNextButton
            )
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
                if (
                    (
                        Keyboard.current != null
                        && (
                            Keyboard.current.spaceKey.wasPressedThisFrame
                            || Keyboard.current.enterKey.wasPressedThisFrame
                        )
                    )
                    || (
                        Mouse.current != null
                        && Mouse.current.leftButton.wasPressedThisFrame
                        && !dialogueNextButton
                    )
                )
                {
                    skipped = true;
                    break;
                }
                charElapsed += Time.deltaTime;
                yield return null;
            }
            if (skipped)
                break;
        }

        if (!skipped)
        {
            if (voiceSource && voiceSource.isPlaying)
                voiceSource.Stop();
            elapsed = 0f;
            while (elapsed < hold && !dialogueNextPressed)
            {
                if (
                    Keyboard.current != null
                    && (
                        Keyboard.current.spaceKey.wasPressedThisFrame
                        || Keyboard.current.enterKey.wasPressedThisFrame
                    )
                )
                    dialogueNextPressed = true;
                if (
                    Mouse.current != null
                    && Mouse.current.leftButton.wasPressedThisFrame
                    && !dialogueNextButton
                )
                    dialogueNextPressed = true;
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        if (voiceSource && voiceSource.isPlaying)
            voiceSource.Stop();
        waitingDialogue = false;
        if (dialogueNextIndicator)
            dialogueNextIndicator.gameObject.SetActive(false);
    }

    void AdvanceDialogue() => dialogueNextPressed = true;

    void RefreshDialogueTexts()
    {
        SetText(btnShow, Loc.T("quest.show"));
        SetText(btnLeave, Loc.T("quest.leave"));
        for (int i = 0; i < noteButtons.Length; i++)
            if (Loc.Has("note." + i))
                SetText(noteButtons[i], Loc.T("note." + i));
        if (nameText)
            nameText.text = speakerProvider != null ? speakerProvider() : Loc.T("officer.name");
        if (noteButtons.Length > Notebook.ResiIndex)
            SetText(noteButtons[Notebook.ResiIndex], Loc.T("ark.note.tracking", Notebook.Resi));
        if (lineProvider != null && lineText)
            lineText.text = lineProvider() + (waitingDialogue ? "  ▼" : "");
    }

    void Click()
    {
        if (sfx && clickClip)
            sfx.PlayOneShot(clickClip);
    }

    void SetMenu(bool on)
    {
        btnShow.gameObject.SetActive(on);
        btnLeave.gameObject.SetActive(on);
    }

    static void SetText(Button button, string text)
    {
        if (!button)
            return;
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label)
            label.text = text;
    }

    void FaceOfficer()
    {
        if (officer == null || player == null)
            return;

        Vector3 dir = player.transform.position - officer.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f)
            return;

        Vector3 fwd = Quaternion.Euler(0f, faceYawOffset, 0f) * officer.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f)
            return;

        float delta = Vector3.SignedAngle(fwd, dir, Vector3.up);
        officer.rotation = Quaternion.AngleAxis(delta, Vector3.up) * officer.rotation;
    }

    IEnumerator OpenPanel()
    {
        panelOfficer.SetActive(true);
        panelGroup.alpha = 0f;
        iTween.Stop(panelOfficer);
        iTween.ValueTo(
            panelOfficer,
            iTween.Hash(
                "from",
                0f,
                "to",
                1f,
                "time",
                openTime,
                "easetype",
                iTween.EaseType.easeOutCubic,
                "onupdate",
                "OnPanelT",
                "onupdatetarget",
                gameObject
            )
        );
        yield return new WaitForSeconds(openTime);
    }

    IEnumerator ClosePanel()
    {
        iTween.Stop(panelOfficer);
        iTween.ValueTo(
            panelOfficer,
            iTween.Hash(
                "from",
                1f,
                "to",
                0f,
                "time",
                openTime,
                "easetype",
                iTween.EaseType.easeInCubic,
                "onupdate",
                "OnPanelT",
                "onupdatetarget",
                gameObject
            )
        );
        yield return new WaitForSeconds(openTime);
        panelOfficer.SetActive(false);
    }

    void OnPanelT(float t)
    {
        panelGroup.alpha = t;
        panelOfficer.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, t);
    }
}
