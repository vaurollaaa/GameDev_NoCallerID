using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>Night 2 return-to-kiosk event: reveal a seated anomaly, blackout, relight, then monologue.</summary>
public sealed class AnomalySit : MonoBehaviour
{
    [SerializeField] private GameObject anomaly;
    [SerializeField] private Material anomalyBlackMaterial;
    [SerializeField] private MaleChara player;
    [SerializeField] private Light[] lights;
    [SerializeField, Range(0f, 1f)] private float dimLevel = 0.25f;
    [SerializeField, Min(0f)] private float dimDuration = 0.8f;
    [SerializeField, Min(0f)] private float appearDelay = 0.3f;
    [SerializeField, Min(0f)] private float visibleTime = 1.4f;
    [SerializeField, Min(0f)] private float flickerDuration = 0.45f;
    [SerializeField, Min(0f)] private float blackoutTime = 1.5f;
    [SerializeField, Min(0f)] private float relightDuration = 0.15f;
    [SerializeField, Min(0f)] private float monologueDelay = 0.8f;
    [Header("Audio Saat Pintu Dibuka")]
    [SerializeField] private AudioClip doorOpenClip;
    [SerializeField, Range(0f, 1f)] private float doorOpenVolume = 0.7f;
    [Header("Audio Blackout / Relight")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip blackoutClip;
    [SerializeField] private AudioClip relightClip;
    [SerializeField] private bool playOnce = true;
    [SerializeField] private UnityEvent onAppear = new UnityEvent();
    [SerializeField] private UnityEvent onBlackout = new UnityEvent();
    [SerializeField] private UnityEvent onRelight = new UnityEvent();
    [SerializeField] private UnityEvent onMonologue = new UnityEvent();

    private float[] originalIntensities;
    private bool[] originalEnabled;
    private bool armed;
    private bool played;
    private bool monologueComplete;
    private bool preparationStarted;
    private bool anomalyRevealed;
    private bool doorOpened;
    private bool continuationStarted;
    private bool playerWasEnabled;
    private bool controllerWasEnabled;
    private bool playerLockActive;
    private CharacterController playerController;

    public bool SequenceCompleted { get; private set; }
    public bool CanPrepareBeforeDoorOpens => armed && !(played && playOnce) && !preparationStarted;

    private void Awake()
    {
        if (lights == null)
            lights = new Light[0];
        if (!player) player = FindAnyObjectByType<MaleChara>();
        if (player) playerController = player.GetComponent<CharacterController>();
        originalIntensities = new float[lights.Length];
        originalEnabled = new bool[lights.Length];
        for (int i = 0; i < lights.Length; i++)
        {
            if (!lights[i]) continue;
            originalIntensities[i] = lights[i].intensity;
            originalEnabled[i] = lights[i].enabled;
        }

        if (anomaly)
        {
            ApplyAnomalyMaterial();
            anomaly.SetActive(false);
        }
    }

    private void ApplyAnomalyMaterial()
    {
        if (!anomaly || !anomalyBlackMaterial) return;

        Renderer[] renderers = anomaly.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
                materials[i] = anomalyBlackMaterial;
            renderer.sharedMaterials = materials;
        }
    }

    /// <summary>Called by the Night 2 expedition quest when the player starts returning to the kiosk.</summary>
    public void Arm()
    {
        if (playOnce && played) return;
        armed = true;
    }

    /// <summary>Restores this Night 2 sequence to its initial state for the F10 debug shortcut.</summary>
    public void ResetForDebug()
    {
        StopAllCoroutines();
        armed = false;
        played = false;
        monologueComplete = false;
        SequenceCompleted = false;
        preparationStarted = false;
        anomalyRevealed = false;
        doorOpened = false;
        continuationStarted = false;
        SetPlayerLocked(false);

        if (anomaly) anomaly.SetActive(false);
        for (int i = 0; i < lights.Length; i++)
        {
            if (!lights[i]) continue;
            lights[i].intensity = originalIntensities[i];
            lights[i].enabled = originalEnabled[i];
        }
    }

    /// <summary>DoorController.onOpened calls this. Early Night 2 door openings are ignored until armed.</summary>
    public void Trigger()
    {
        if (preparationStarted)
        {
            doorOpened = true;
            PlayDoorOpenClip();
            StartContinuation();
            return;
        }
        if (!armed || (played && playOnce)) return;
        armed = false;
        played = true;
        monologueComplete = false;
        SequenceCompleted = false;
        preparationStarted = true;
        doorOpened = true;
        SetPlayerLocked(true);
        PlayDoorOpenClip();
        StartCoroutine(PrepareAnomaly());
        StartContinuation();
    }

    /// <summary>DoorController calls this before its opening motion, so the anomaly is visible first.</summary>
    public void PrepareBeforeDoorOpens()
    {
        if (!armed || (played && playOnce) || preparationStarted) return;

        armed = false;
        played = true;
        monologueComplete = false;
        SequenceCompleted = false;
        preparationStarted = true;
        SetPlayerLocked(true);
        StartCoroutine(PrepareAnomaly());
    }

    private void SetPlayerLocked(bool locked)
    {
        if (!player) return;

        if (locked)
        {
            if (playerLockActive) return;
            playerWasEnabled = player.enabled;
            if (playerController) controllerWasEnabled = playerController.enabled;
            playerLockActive = true;
            player.enabled = false;
            if (playerController) playerController.enabled = false;
            return;
        }

        if (!playerLockActive) return;
        playerLockActive = false;
        player.enabled = playerWasEnabled;
        if (playerController) playerController.enabled = controllerWasEnabled;
    }

    private IEnumerator PrepareAnomaly()
    {
        yield return StartCoroutine(FadeLights(1f, dimLevel, dimDuration));
        if (appearDelay > 0f) yield return new WaitForSeconds(appearDelay);

        if (anomaly) anomaly.SetActive(true);
        anomalyRevealed = true;
        if (onAppear != null) onAppear.Invoke();
    }

    private void PlayDoorOpenClip()
    {
        if (doorOpenClip)
            AudioSource.PlayClipAtPoint(doorOpenClip, transform.position, doorOpenVolume);
    }

    private void StartContinuation()
    {
        if (continuationStarted) return;
        continuationStarted = true;
        StartCoroutine(ContinueSequence());
    }

    private IEnumerator ContinueSequence()
    {
        yield return new WaitUntil(() => doorOpened && anomalyRevealed);
        if (visibleTime > 0f) yield return new WaitForSeconds(visibleTime);

        yield return StartCoroutine(FlickerLights());

        SetLights(0f);
        if (anomaly) anomaly.SetActive(false);
        if (sfxSource && blackoutClip) sfxSource.PlayOneShot(blackoutClip);
        if (onBlackout != null) onBlackout.Invoke();

        if (blackoutTime > 0f) yield return new WaitForSeconds(blackoutTime);
        if (sfxSource && relightClip) sfxSource.PlayOneShot(relightClip);
        yield return StartCoroutine(FadeLights(0f, 1f, relightDuration));
        if (onRelight != null) onRelight.Invoke();

        if (monologueDelay > 0f) yield return new WaitForSeconds(monologueDelay);
        if (onMonologue != null) onMonologue.Invoke();
        yield return new WaitUntil(() => monologueComplete);
        SetPlayerLocked(false);
    }

    /// <summary>Called after both Night 2 anomaly monologues have finished.</summary>
    public void MarkMonologueComplete()
    {
        monologueComplete = true;
        SequenceCompleted = true;
    }

    private void SetLights(float factor)
    {
        for (int i = 0; i < lights.Length; i++)
        {
            if (!lights[i]) continue;
            lights[i].enabled = factor > 0f;
            lights[i].intensity = originalIntensities[i] * factor;
        }
    }

    private IEnumerator FlickerLights()
    {
        float elapsed = 0f;
        while (elapsed < flickerDuration)
        {
            SetLights(Random.value < 0.5f ? 0f : dimLevel);
            float pause = Random.Range(0.04f, 0.11f);
            yield return new WaitForSeconds(pause);
            elapsed += pause;
        }
    }

    private IEnumerator FadeLights(float from, float to, float duration)
    {
        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.01f, duration);
        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            SetLights(Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / safeDuration)));
            yield return null;
        }
        SetLights(to);
    }

}
