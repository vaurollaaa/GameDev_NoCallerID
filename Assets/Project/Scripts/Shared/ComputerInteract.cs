using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[Serializable]
public class NightWork
{
    public bool enabled;
    public int beforeCall;
    public float duration = 10f;
    public string[] startKeys;
    public string[] doneKeys;
}

public class ComputerInteract : MonoBehaviour
{
    public static ComputerInteract Instance { get; private set; }

    public bool WorkDone { get; private set; }
    public bool IsWorking => working;
    public bool CctvAllowed => GameState.Night == 3;
    public event Action OnWorkFinished;

    [SerializeField]
    private Key workKey = Key.E;

    [SerializeField]
    private float zoomTime = 1f;

    [SerializeField]
    private Transform cameraPoint;

    [SerializeField]
    private Behaviour[] lockWhileWorking;

    [SerializeField]
    private AudioClip typingClip;

    [Range(0f, 1f)]
    [SerializeField]
    private float typingVolume = 0.6f;

    [SerializeField]
    private float promptY = 220f;

    [SerializeField]
    private int sortingOrder = 150;

    [SerializeField]
    private NightWork[] nights =
    {
        new NightWork
        {
            enabled = true,
            beforeCall = 1,
            duration = 10f,
            startKeys = new[] { "mono.n1.workStart" },
            doneKeys = new string[0],
        },
        new NightWork
        {
            enabled = true,
            beforeCall = 1,
            duration = 10f,
            startKeys = new string[0],
            doneKeys = new string[0],
        },
        new NightWork
        {
            enabled = true,
            beforeCall = 1,
            duration = 10f,
            startKeys = new string[0],
            doneKeys = new string[0],
        },
    };

    private readonly List<Behaviour> locked = new List<Behaviour>();
    private TMP_Text promptText;
    private TMP_Text workLabel;
    private GameObject workRoot;
    private RectTransform fillRect;
    private AudioSource typingSource;
    private bool working;
    private bool unlocked;
    private bool uiReady;
    private bool night3CctvUnlocked;

    void Awake()
    {
        Instance = this;
        WorkDone = false;

        if (cameraPoint == null && GameState.Night != 3)
            Debug.LogError("ComputerInteract: Camera Point belum diisi", this);

        EnsureTypingSource();
    }

    void Start()
    {
        BuildUI();
    }

    NightWork Current()
    {
        if (nights == null || nights.Length == 0)
            return null;
        return nights[Mathf.Clamp(GameState.Night - 1, 0, nights.Length - 1)];
    }

    public IEnumerator RequireWork(int callInNight)
    {
        NightWork n = Current();
        if (n == null || !n.enabled || WorkDone || n.beforeCall != callInNight)
            yield break;

        unlocked = true;
        ObjectiveBar.Set(() => Loc.T("obj.work"));
        yield return new WaitUntil(() => WorkDone);
        unlocked = false;
        ObjectiveBar.Hide();
    }

    public void ConfigureNight3(
        Transform workCameraPoint,
        AudioClip workTypingClip,
        float workTypingVolume
    )
    {
        if (GameState.Night != 3)
            return;
        if (!workCameraPoint)
        {
            Debug.LogError("ComputerInteract requires a work camera point for Night 3.", this);
            return;
        }

        cameraPoint = workCameraPoint;
        typingClip = workTypingClip;
        typingVolume = Mathf.Clamp01(workTypingVolume);
        EnsureTypingSource();
        workKey = Key.E;
        CCTVSystem cctv = CCTVSystem.Instance;
        lockWhileWorking =
            cctv != null && cctv.player != null
                ? new Behaviour[] { cctv.player }
                : Array.Empty<Behaviour>();
        if (nights == null)
            nights = new NightWork[GameState.TotalNights];
        else if (nights.Length < GameState.TotalNights)
            Array.Resize(ref nights, GameState.TotalNights);

        nights[2] = new NightWork
        {
            enabled = true,
            beforeCall = 0,
            duration = 10f,
            startKeys = Array.Empty<string>(),
            doneKeys = Array.Empty<string>(),
        };
        WorkDone = false;
        night3CctvUnlocked = false;
    }

    public void ConfigureNight2Work()
    {
        if (GameState.Night != 2)
            return;
        if (nights == null || nights.Length < 2)
            Array.Resize(ref nights, 2);
        nights[1] = new NightWork
        {
            enabled = true,
            beforeCall = int.MaxValue,
            duration = 10f,
            startKeys = Array.Empty<string>(),
            doneKeys = Array.Empty<string>(),
        };
        WorkDone = false;
        unlocked = false;
    }

    public void UnlockNight2Work()
    {
        if (
            GameState.Night == 2
            && NightFlow.Instance != null
            && NightFlow.Instance.Night2ObjectiveStage == 6
        )
            unlocked = true;
    }

    void EnsureTypingSource()
    {
        if (!typingClip)
            return;
        if (!typingSource)
            typingSource = gameObject.AddComponent<AudioSource>();
        typingSource.clip = typingClip;
        typingSource.loop = true;
        typingSource.playOnAwake = false;
        typingSource.spatialBlend = 0f;
        typingSource.volume = typingVolume;
    }

    public void UnlockNight3Cctv()
    {
        night3CctvUnlocked = true;
    }

    public void LockNight3Cctv()
    {
        if (GameState.Night == 3)
            night3CctvUnlocked = false;
    }

    public void UnlockNight3WorkAgain()
    {
        if (GameState.Night != 3)
            return;

        WorkDone = false;
        unlocked = true;
    }

    public void LockNight3WorkAgain()
    {
        if (GameState.Night == 3)
            unlocked = false;
    }

    void BuildUI()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("ComputerCanvas", sortingOrder);
        canvas.transform.SetParent(transform, false);

        promptText = RuntimeUI.CreateText(
            canvas.transform,
            "Prompt",
            new Vector2(0.5f, 0f),
            new Vector2(0f, promptY),
            new Vector2(1400f, 80f),
            40f,
            false
        );
        promptText.gameObject.SetActive(false);

        workRoot = new GameObject("Work", typeof(RectTransform));
        workRoot.transform.SetParent(canvas.transform, false);
        RuntimeUI.Stretch((RectTransform)workRoot.transform, 0f, 0f, 0f, 0f);

        workLabel = RuntimeUI.CreateText(
            workRoot.transform,
            "Label",
            new Vector2(0.5f, 0f),
            new Vector2(0f, 130f),
            new Vector2(1000f, 50f),
            32f,
            false
        );
        workLabel.text = Loc.T("computer.working");

        Image bar = RuntimeUI.CreateImage(
            workRoot.transform,
            "Bar",
            new Vector2(0.5f, 0f),
            new Vector2(0f, 90f),
            new Vector2(700f, 28f),
            new Color(0.08f, 0.08f, 0.08f, 0.85f)
        );

        RectTransform track = RuntimeUI.CreateRect(
            bar.transform,
            "Track",
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero
        );
        RuntimeUI.Stretch(track, 4f, 4f, 4f, 4f);

        Image fill = RuntimeUI.CreateImage(
            track,
            "Fill",
            new Vector2(0f, 0.5f),
            Vector2.zero,
            Vector2.zero,
            new Color(0.45f, 0.82f, 0.55f, 1f)
        );
        fillRect = fill.rectTransform;
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        workRoot.SetActive(false);
        uiReady = true;
    }

    void Update()
    {
        if (!uiReady)
            return;

        var cctv = CCTVSystem.Instance;
        bool aiming =
            cctv != null
            && cctv.player != null
            && cctv.player.isSitting
            && cctv.LookingAtComputer();
        NightWork n = Current();
        bool workAvailable = unlocked && n != null && n.enabled && !WorkDone;
        if (GameState.Night == 2)
            workAvailable &=
                NightFlow.Instance != null && NightFlow.Instance.Night2ObjectiveStage == 6;
        bool cctvAvailable = CctvAllowed && (GameState.Night != 3 || night3CctvUnlocked);
        bool canInteract = aiming && !working && !Busy() && (workAvailable || cctvAvailable);
        bool canWork = canInteract && workAvailable;

        if (promptText.gameObject.activeSelf != canInteract)
            promptText.gameObject.SetActive(canInteract);

        if (canInteract)
        {
            string s;
            if (workAvailable && cctvAvailable)
                s = WorkPrompt() + "      " + Loc.T("computer.cctv");
            else if (workAvailable)
                s = WorkPrompt();
            else
                s = Loc.T("computer.cctv");
            if (promptText.text != s)
                promptText.text = s;
        }

        var kb = Keyboard.current;
        if (
            GameState.Night == 3
            && canInteract
            && cctvAvailable
            && kb != null
            && kb.cKey.wasPressedThisFrame
        )
        {
            cctv.Open();
            return;
        }
        if (canWork && kb != null && kb[workKey].wasPressedThisFrame)
            StartCoroutine(Work());
    }

    string WorkPrompt() =>
        GameState.Night == 3 ? Loc.T("computer.work.night3") : Loc.T("computer.work");

    bool Busy()
    {
        var phone = PhoneCallManager.Instance;
        if (phone != null && (phone.IsRinging || phone.InCall))
            return true;
        var cctv = CCTVSystem.Instance;
        return cctv != null && cctv.IsOpen;
    }

    void SetFill(float p)
    {
        fillRect.anchorMax = new Vector2(Mathf.Clamp01(p), 1f);
    }

    IEnumerator Work()
    {
        if (CameraTransition.Instance == null || cameraPoint == null)
            yield break;

        NightWork n = Current();
        working = true;
        promptText.gameObject.SetActive(false);
        LockOthers();

        if (InnerMonologue.Instance != null && n != null)
            InnerMonologue.Instance.ShowMany(n.startKeys);

        yield return CameraTransition.Instance.ZoomIn(cameraPoint, zoomTime);

        workLabel.text = Loc.T("computer.working");
        SetFill(0f);
        workRoot.SetActive(true);
        if (typingSource != null)
            typingSource.Play();

        float duration = n != null ? n.duration : 10f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            SetFill(t / duration);
            yield return null;
        }

        if (typingSource != null)
            typingSource.Stop();
        workRoot.SetActive(false);

        yield return CameraTransition.Instance.ZoomOut(zoomTime);

        UnlockOthers();
        working = false;
        WorkDone = true;

        if (InnerMonologue.Instance != null && n != null)
            InnerMonologue.Instance.ShowMany(n.doneKeys);

        OnWorkFinished?.Invoke();
    }

    void LockOthers()
    {
        locked.Clear();
        AddLock(lockWhileWorking);
        AddLock(FindObjectsByType<ChairInteract>(FindObjectsInactive.Exclude));
        AddLock(FindObjectsByType<LightSwitch>(FindObjectsInactive.Exclude));
        AddLock(FindObjectsByType<DoorInteract>(FindObjectsInactive.Exclude));
        foreach (Behaviour b in locked)
            b.enabled = false;
    }

    void AddLock<T>(T[] items)
        where T : Behaviour
    {
        if (items == null)
            return;
        foreach (T item in items)
            if (item != null && item.enabled && !locked.Contains(item))
                locked.Add(item);
    }

    void AddLock(Behaviour[] items)
    {
        if (items == null)
            return;
        foreach (Behaviour b in items)
            if (b != null && b.enabled && !locked.Contains(b))
                locked.Add(b);
    }

    void UnlockOthers()
    {
        foreach (Behaviour b in locked)
            if (b != null)
                b.enabled = true;
        locked.Clear();
    }
}
