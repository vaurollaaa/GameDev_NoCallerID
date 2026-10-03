using UnityEngine;
using UnityEngine.InputSystem;

public class LightSwitch : MonoBehaviour
{
    [Header("Referensi Lampu")]
    public Light ceilingLight;

    [Header("UI Interaksi")]
    public GameObject interactUI;

    [Header("Syarat Harus Duduk (Khusus Lampu Meja)")]
    [Tooltip("Centang jika lampu ini HANYA bisa dinyalakan saat player duduk")]
    public bool requiresSitting = false;
    [Tooltip("Masukkan script MaleChara / Player ke sini")]
    public MaleChara playerScript;

    private bool isPlayerNearby = false;
    private bool hasBeenTurnedOn = false; // Flag untuk menandai lampu sudah pernah dinyalakan

    void Start()
    {
        if (interactUI != null) interactUI.SetActive(false);

        if (playerScript == null)
        {
            playerScript = Object.FindAnyObjectByType<MaleChara>();
        }
    }

    void Update()
    {
        // JIKA LAMPU SUDAH NYALA: Matikan UI & jangan lakukan logika interaksi lagi sama sekali
        if (hasBeenTurnedOn)
        {
            if (interactUI != null && interactUI.activeSelf)
            {
                interactUI.SetActive(false);
            }
            return; // Berhenti di sini agar tombol E bebas dipakai untuk berdiri
        }

        // Cek input tombol E
        bool eKeyPressed = false;
        if (Keyboard.current != null)
            eKeyPressed = Keyboard.current.eKey.wasPressedThisFrame;
        else
            eKeyPressed = Input.GetKeyDown(KeyCode.E);

        // Jika butuh duduk tapi player sedang TIDAK duduk, sembunyikan UI
        if (requiresSitting && (playerScript == null || !playerScript.isSitting))
        {
            if (interactUI != null && interactUI.activeSelf) 
                interactUI.SetActive(false);
            return;
        }

        // Tampilkan UI HANYA jika lampu BELUM pernah dinyalakan
        if (isPlayerNearby && interactUI != null)
        {
            bool shouldShowUI = !requiresSitting || (playerScript != null && playerScript.isSitting);
            if (interactUI.activeSelf != shouldShowUI)
            {
                interactUI.SetActive(shouldShowUI);
            }
        }

        // Eksekusi Tekan E
        if (isPlayerNearby && eKeyPressed)
        {
            if (!requiresSitting || (playerScript != null && playerScript.isSitting))
            {
                TurnOnLightOnce();
            }
        }
    }

    void TurnOnLightOnce()
    {
        // Nyalakan lampu
        if (ceilingLight != null)
        {
            ceilingLight.enabled = true;
        }

        // Tandai bahwa lampu sudah berhasil dinyalakan
        hasBeenTurnedOn = true;

        // Langsung hilangkan UI teks "Tekan E"
        if (interactUI != null)
        {
            interactUI.SetActive(false);
        }

        // Cegah script kursi membaca tombol E khusus pada FRAME SAAT INI saja
        PreventStandUpThisFrame();
    }

    void PreventStandUpThisFrame()
    {
        ChairInteract chair = Object.FindAnyObjectByType<ChairInteract>();
        if (chair != null && chair.enabled)
        {
            StartCoroutine(DisableChairScriptTemporarily(chair));
        }
    }

    System.Collections.IEnumerator DisableChairScriptTemporarily(ChairInteract chair)
    {
        chair.enabled = false;
        yield return new WaitForSeconds(0.15f); // Tahan sebentar saja pas frame tekan E
        chair.enabled = true;  // Langsung nyalakan kembali agar tombol E selanjutnya bisa untuk berdiri
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNearby = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNearby = false;
            if (interactUI != null) interactUI.SetActive(false);
        }
    }
}