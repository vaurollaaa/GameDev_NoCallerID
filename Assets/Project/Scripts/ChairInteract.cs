using UnityEngine;
using UnityEngine.InputSystem;

public class ChairInteract : MonoBehaviour
{
    [Header("Referensi Objek")]
    public Transform sitPoint;
    public GameObject interactUI;

    [Header("Setelan Posisi Kamera Saat Duduk")]
    [Tooltip("Offset posisi kamera lokal dari karakter saat duduk")]
    public Vector3 sittingCamOffset = new Vector3(0f, 0.65f, 0.20f);

    [Header("Setelan Rotasi Kamera Saat Duduk (World Relative)")]
    [Tooltip("X = Nunduk (+)/Dongak (-), Y = Geser Kanan (+)/Kiri (-), Z = Tilt Miring")]
    public Vector3 sittingCamRotationOffset = new Vector3(8f, 15f, 0f);

    private Transform playerRoot;
    private CharacterController playerController;
    private Animator playerAnimator;
    private MaleChara maleCharaScript;

    private bool isSitting = false;
    private Vector3 originalPos;
    private Quaternion originalRot;
    private Vector3 originalCamLocalPos;

    void Update()
    {
        bool eKeyPressed = false;
        if (Keyboard.current != null)
            eKeyPressed = Keyboard.current.eKey.wasPressedThisFrame;
        else
            eKeyPressed = Input.GetKeyDown(KeyCode.E);

        if (eKeyPressed && playerRoot != null)
        {
            if (!isSitting) SitDown();
            else StandUp();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerRoot = other.transform.root;
            playerController = playerRoot.GetComponentInChildren<CharacterController>();
            playerAnimator = playerRoot.GetComponentInChildren<Animator>();
            maleCharaScript = playerRoot.GetComponentInChildren<MaleChara>();

            if (interactUI != null && !isSitting)
            {
                interactUI.SetActive(true);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (interactUI != null) interactUI.SetActive(false);
            if (!isSitting) playerRoot = null;
        }
    }

    void SitDown()
    {
        isSitting = true;

        // 1. Simpan posisi & rotasi berdiri asal (sebelum duduk)
        originalPos = playerRoot.position;
        originalRot = playerRoot.rotation;

        if (interactUI != null) interactUI.SetActive(false);
        if (playerController != null) playerController.enabled = false;

        // 2. Pindahkan playerRoot ke SitPoint
        playerRoot.position = sitPoint.position;
        playerRoot.rotation = sitPoint.rotation;

        // 3. HITUNG DAN PASANG ROTASI KAMERA SAAT DUDUK
        if (maleCharaScript != null && maleCharaScript.cameraTransform != null)
        {
            // Simpan posisi lokal asli saat berdiri
            originalCamLocalPos = maleCharaScript.cameraTransform.localPosition;

            // Pindahkan posisi lokal kamera duduk
            maleCharaScript.cameraTransform.localPosition = sittingCamOffset;

            // Aktifkan mode duduk di script karakter
            maleCharaScript.isSitting = true;

            // Netralkan rotasi miring SitPoint khusus untuk kamera agar kamera pandangan lurus
            Quaternion counterRotation = Quaternion.Inverse(sitPoint.rotation);
            Quaternion targetWorldRotation = Quaternion.Euler(sittingCamRotationOffset);
            Vector3 finalLocalEuler = (counterRotation * targetWorldRotation).eulerAngles;

            maleCharaScript.SetSittingCameraView(finalLocalEuler);
        }

        if (playerAnimator != null)
        {
            playerAnimator.SetBool("isSitting", true);
        }
    }

    void StandUp()
    {
        isSitting = false;

        // 1. KEMBALIKAN POSISI SAMA DENGAN SEBELUM DUDUK
        playerRoot.position = originalPos;

        // 2. PAKSA ROTASI BERDIRI TEGAP LURUS (Netralkan X dan Z jadi 0!)
        // Ambil hanya arah horizontal (Y) dari rotasi asal atau sitPoint agar badan tidak miring sama sekali
        float targetEulerY = originalRot.eulerAngles.y;
        playerRoot.rotation = Quaternion.Euler(0f, targetEulerY, 0f);

        // 3. KEMBALIKAN KAMERA KE NORMAL (TEGAP 100%)
        if (maleCharaScript != null && maleCharaScript.cameraTransform != null)
        {
            maleCharaScript.cameraTransform.localPosition = originalCamLocalPos;
            maleCharaScript.isSitting = false;
            maleCharaScript.ResetToStandingView();
        }

        if (playerController != null) playerController.enabled = true;
        if (playerAnimator != null) playerAnimator.SetBool("isSitting", false);
        if (interactUI != null) interactUI.SetActive(true);
    }
}