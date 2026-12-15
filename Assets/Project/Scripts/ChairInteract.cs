using UnityEngine;
using UnityEngine.InputSystem;

public class ChairInteract : MonoBehaviour
{
    [Header("Referensi Objek")]
    public Transform sitPoint;
    public GameObject interactUI;

    [Header("Syarat Duduk")]
    [Tooltip("Pemain harus menatap kursi (kursi butuh collider biasa, bukan trigger)")]
    public bool requireLookAt = true;
    public float lookDistance = 3f;

    [Header("Setelan Posisi Kamera Saat Duduk")]
    public Vector3 sittingCamOffset = new Vector3(0f, 0.65f, 0.20f);

    [Header("Setelan Rotasi Kamera Saat Duduk")]
    public Vector3 sittingCamRotationOffset = new Vector3(8f, 0f, 0f);

    [Header("Alur Game")]
    [Tooltip("Kalau true, pemain tidak bisa berdiri lagi setelah duduk (sesuai alur: kamera terkunci)")]
    public bool lockSeatAfterSit = true;
    [Tooltip("Mulai panggilan telepon otomatis begitu pemain duduk")]
    public bool startPhoneGameOnSit = true;

    [Header("Alur Malam")]
    [Tooltip("Empty GameObject di dalam kios, dekat kursi, tempat pemain berdiri saat bangun dari kursi (hadapkan ke pintu)")]
    public Transform standPoint;
    [HideInInspector] public System.Func<bool> sitGate;

    [Header("Berdiri di DALAM kios (dipakai saat lampu padam Night 2)")]
    [Tooltip("Opsional. Kosong = otomatis memakai tempat pemain berdiri waktu pertama kali duduk sendiri (selalu di dalam kios)")]
    public Transform insideStandPoint;
    [Tooltip("Cadangan terakhir: mundur sekian meter dari kursi")]
    public float standBackDistance = 0.9f;

    [Header("Audio Interaksi")]
    public AudioClip interactionSound;
    [Range(0f, 1f)] public float interactionSoundVolume = 1f;

    private Transform playerRoot;
    private CharacterController playerController;
    private Animator playerAnimator;
    private MaleChara maleCharaScript;
    private AudioSource audioSource;
    private bool isSitting = false;
    private bool gameStarted = false;

    public bool IsSitting => isSitting;
    public bool StandUpAnimationComplete => playerAnimator == null
        || (!playerAnimator.IsInTransition(0)
            && playerAnimator.GetCurrentAnimatorStateInfo(0).IsName("Breathing Idle"));

    private Vector3 originalPos;
    private Quaternion originalRot;
    private Vector3 originalCamLocalPos;
    private bool enteredByForce;

    static bool hasInsideStand;
    static Vector3 insideStandPos;
    static float insideStandYaw;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || playerRoot == null || maleCharaScript == null) return;

        if (!isSitting)
        {
            bool closeDoorObjective = GameState.Night == 2 && NightFlow.Instance != null
                && NightFlow.Instance.Night2ObjectiveStage == 9;
            bool canSit = !closeDoorObjective && (!requireLookAt || IsLookingAtChair()) && (sitGate == null || sitGate());

            if (interactUI != null && interactUI.activeSelf != canSit)
                interactUI.SetActive(canSit);

            if (canSit && kb.eKey.wasPressedThisFrame)
            {
                SitDown();
            }
        }
        else
        {
            if (interactUI != null && interactUI.activeSelf)
                interactUI.SetActive(false);

            if (lockSeatAfterSit) return;

            if (kb.eKey.wasPressedThisFrame)
            {
                StandUp();
            }
        }
    }

    bool IsLookingAtChair()
    {
        Transform cam = maleCharaScript.cameraTransform;
        if (cam == null) return false;

        if (!Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, lookDistance, ~0, QueryTriggerInteraction.Ignore))
            return false;

        return hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerRoot = other.transform.root;
        playerController = playerRoot.GetComponentInChildren<CharacterController>();
        playerAnimator = playerRoot.GetComponentInChildren<Animator>();
        maleCharaScript = playerRoot.GetComponentInChildren<MaleChara>();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (interactUI != null) interactUI.SetActive(false);
        if (!isSitting) playerRoot = null;
    }

    public void ForceSit()
    {
        if (isSitting) return;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (!player) return;
        playerRoot = player.transform.root;
        playerController = playerRoot.GetComponentInChildren<CharacterController>();
        playerAnimator = playerRoot.GetComponentInChildren<Animator>();
        maleCharaScript = playerRoot.GetComponentInChildren<MaleChara>();
        if (!maleCharaScript) return;
        enteredByForce = true;
        SitDown();
    }

    void SitDown()
    {
        isSitting = true;
        PlayInteractionSound();
        originalPos = playerRoot.position;
        originalRot = playerRoot.rotation;

        if (!enteredByForce)
        {
            hasInsideStand = true;
            insideStandPos = originalPos;
            insideStandYaw = originalRot.eulerAngles.y;
        }

        if (interactUI != null) interactUI.SetActive(false);
        if (playerController != null) playerController.enabled = false;

        float seatYaw = sitPoint.eulerAngles.y;
        playerRoot.SetPositionAndRotation(sitPoint.position, Quaternion.Euler(0f, seatYaw, 0f));

        if (maleCharaScript.cameraTransform != null)
        {
            originalCamLocalPos = maleCharaScript.cameraTransform.localPosition;
            maleCharaScript.cameraTransform.localPosition = sittingCamOffset;
            maleCharaScript.isSitting = true;
            maleCharaScript.SetSittingCameraView(new Vector3(sittingCamRotationOffset.x, sittingCamRotationOffset.y, 0f));
        }

        if (playerAnimator != null) playerAnimator.SetBool("isSitting", true);

        if (startPhoneGameOnSit && !gameStarted && PhoneCallManager.Instance != null)
        {
            gameStarted = true;
            PhoneCallManager.Instance.BeginGame();
        }
    }

    public void StandUp()
    {
        if (standPoint)
        {
            StandUpAt(standPoint.position, standPoint.eulerAngles.y);
            return;
        }
        if (enteredByForce)
        {
            StandUpInside();
            return;
        }
        StandUpAt(originalPos, originalRot.eulerAngles.y);
    }

    public void StandUpInside()
    {
        if (insideStandPoint)
        {
            StandUpAt(insideStandPoint.position, insideStandPoint.eulerAngles.y);
            return;
        }
        if (hasInsideStand)
        {
            StandUpAt(insideStandPos, insideStandYaw);
            return;
        }
        Vector3 back = sitPoint ? -sitPoint.forward : -transform.forward;
        back.y = 0f;
        Vector3 basePos = sitPoint ? sitPoint.position : transform.position;
        float yaw = (sitPoint ? sitPoint.eulerAngles.y : transform.eulerAngles.y) + 180f;
        StandUpAt(basePos + back.normalized * standBackDistance, yaw);
    }

    void StandUpAt(Vector3 position, float yaw)
    {
        isSitting = false;
        PlayInteractionSound();
        playerRoot.position = position;
        playerRoot.rotation = Quaternion.Euler(0f, yaw, 0f);

        if (maleCharaScript.cameraTransform != null)
        {
            maleCharaScript.cameraTransform.localPosition = originalCamLocalPos;
            maleCharaScript.isSitting = false;
            maleCharaScript.ResetToStandingView();
        }

        if (playerController != null) playerController.enabled = true;
        if (playerAnimator != null) playerAnimator.SetBool("isSitting", false);
    }

    void PlayInteractionSound()
    {
        if (!interactionSound) return;

        if (!audioSource)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 1f;
            audioSource.maxDistance = 12f;
        }

        audioSource.PlayOneShot(interactionSound, interactionSoundVolume);
    }
}
