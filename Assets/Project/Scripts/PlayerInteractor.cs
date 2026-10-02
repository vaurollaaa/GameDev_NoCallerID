using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInteractor : MonoBehaviour
{
    public Transform cameraTransform;
    public TMP_Text promptText;
    public float interactDistance = 2.5f;
    public float closeDistance = 2.5f;   // jarak maksimal untuk menutup pintu yang terbuka

    DoorController currentDoor;
    DoorController[] doors;

    void Start()
    {
        if (cameraTransform == null)
            cameraTransform = GetComponentInChildren<Camera>().transform;

        doors = FindObjectsByType<DoorController>();

        if (promptText != null)
            promptText.gameObject.SetActive(false);
    }

    void Update()
    {
        currentDoor = null;

        // 1) pintu yang sedang ditatap (SphereCast lebih toleran untuk objek tipis)
        if (Physics.SphereCast(cameraTransform.position, 0.15f, cameraTransform.forward,
                               out RaycastHit hit, interactDistance,
                               ~0, QueryTriggerInteraction.Ignore))
        {
            currentDoor = hit.collider.GetComponentInParent<DoorController>();
        }

        // 2) cadangan: pintu yang sudah terbuka dan dekat dengan pemain bisa ditutup
        if (currentDoor == null)
        {
            foreach (var d in doors)
            {
                if (d.IsOpen &&
                    Vector3.Distance(transform.position, d.transform.position) < closeDistance)
                {
                    currentDoor = d;
                    break;
                }
            }
        }

        if (promptText != null)
        {
            promptText.gameObject.SetActive(currentDoor != null);
            if (currentDoor != null)
                promptText.text = currentDoor.IsOpen
                    ? "Tekan [E] untuk menutup pintu"
                    : "Tekan [E] untuk membuka pintu";
        }

        if (currentDoor != null && Keyboard.current != null
            && Keyboard.current.eKey.wasPressedThisFrame)
        {
            currentDoor.Toggle();
        }
    }
}