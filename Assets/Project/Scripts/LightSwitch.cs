using UnityEngine;
using UnityEngine.InputSystem;

public class LightSwitch : MonoBehaviour
{
    [Header("Referensi Lampu")]
    public Light ceilingLight;
    public AudioClip lightOnSound;
    public AudioClip lightOffSound;
    [Range(0f, 1f)] public float toggleSoundVolume = 0.9f;

    [Header("UI Interaksi")]
    public GameObject interactUI;

    [Header("Syarat Interaksi")]
    [Tooltip("Jarak maksimal pemain ke benda ini (meter)")]
    public float interactDistance = 2.5f;
    [Tooltip("Pemain harus menatap benda ini (butuh collider biasa, bukan trigger)")]
    public bool requireLookAt = true;

    [Header("Syarat Harus Duduk (Khusus Lampu Meja)")]
    public bool requiresSitting = false;
    public MaleChara playerScript;

    [Tooltip("Tambahan ukuran area bidik (meter)")]
    public float aimPadding = 0.1f;

    private bool isOn;
    public bool IsOn => isOn;
    private bool hasBounds;
    private Bounds lookBounds;
    private AudioSource audioSource;

    void Start()
    {
        if (playerScript == null)
            playerScript = Object.FindAnyObjectByType<MaleChara>();

        CacheBounds();
        if (ceilingLight != null) isOn = ceilingLight.enabled;
        if (interactUI != null) interactUI.SetActive(false);
    }

    void CacheBounds()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        lookBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) lookBounds.Encapsulate(renderers[i].bounds);
        lookBounds.Expand(aimPadding);
        hasBounds = true;
    }

    void Update()
    {
        if (playerScript == null) return;

        bool canInteract = CanInteract();

        if (interactUI != null && interactUI.activeSelf != canInteract)
            interactUI.SetActive(canInteract);

        bool fPressed = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        if (canInteract && fPressed)
            Toggle();
    }

    bool CanInteract()
    {
        if (requiresSitting && !playerScript.isSitting)
            return false;

        if (!requiresSitting && playerScript.isSitting)
            return false;

        if (Vector3.Distance(playerScript.transform.position, transform.position) > interactDistance)
            return false;

        if (requireLookAt)
        {
            Transform cam = playerScript.cameraTransform;
            if (cam == null) return false;

            if (hasBounds)
            {
                if (!lookBounds.IntersectRay(new Ray(cam.position, cam.forward), out float d) || d > interactDistance)
                    return false;
            }
            else if (Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, interactDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform != transform && !hit.collider.transform.IsChildOf(transform))
                    return false;
            }
            else
            {
                return false;
            }
        }

        return true;
    }

    public void SetOn(bool on)
    {
        isOn = on;
        if (ceilingLight != null) ceilingLight.enabled = on;
    }

    void Toggle()
    {
        isOn = !isOn;
        if (ceilingLight != null) ceilingLight.enabled = isOn;

        AudioClip sound = isOn ? lightOnSound : lightOffSound;
        if (sound)
        {
            if (!audioSource)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
                audioSource.priority = 32;
            }

            audioSource.PlayOneShot(sound, toggleSoundVolume);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }
}