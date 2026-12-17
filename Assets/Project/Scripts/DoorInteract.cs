using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class DoorInteract : MonoBehaviour
{
    public Transform cameraTransform;
    public TMP_Text promptText;
    public float interactDistance = 2.5f;
    public float closeDistance = 2.5f;
    public float interactCooldown = 0.9f;
    public bool debug;

    DoorController currentDoor;
    DoorController[] doors;
    float lockedUntil;

    void Start()
    {
        if (cameraTransform == null)
            cameraTransform = GetComponentInChildren<Camera>().transform;

        doors = FindObjectsByType<DoorController>();
        if (debug)
            Debug.Log("DoorInteract: pintu ditemukan = " + doors.Length);

        if (promptText != null)
            promptText.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if (promptText != null)
            promptText.gameObject.SetActive(false);
    }

    void Update()
    {
        currentDoor = null;
        string hitName = "-";

        if (
            Physics.SphereCast(
                cameraTransform.position,
                0.15f,
                cameraTransform.forward,
                out RaycastHit hit,
                interactDistance,
                ~0,
                QueryTriggerInteraction.Ignore
            )
        )
        {
            hitName = hit.collider.name;
            currentDoor = hit.collider.GetComponentInParent<DoorController>();
        }

        if (currentDoor == null)
        {
            foreach (var d in doors)
            {
                if (d.IsOpen)
                    continue;

                Bounds b = new Bounds(d.transform.position, Vector3.zero);
                foreach (var r in d.GetComponentsInChildren<Renderer>())
                    b.Encapsulate(r.bounds);

                Vector3 to = b.center - cameraTransform.position;
                if (
                    to.magnitude < interactDistance + 0.5f
                    && Vector3.Angle(cameraTransform.forward, to) < 25f
                )
                {
                    currentDoor = d;
                    break;
                }
            }
        }

        if (currentDoor == null)
        {
            foreach (var d in doors)
            {
                if (
                    d.IsOpen
                    && Vector3.Distance(transform.position, d.transform.position) < closeDistance
                )
                {
                    currentDoor = d;
                    break;
                }
            }
        }

        bool locked = Time.unscaledTime < lockedUntil;

        if (promptText != null)
        {
            promptText.gameObject.SetActive(currentDoor != null && !locked);
            if (currentDoor != null)
                promptText.text = currentDoor.IsOpen ? Loc.T("door.close") : Loc.T("door.open");
        }

        if (locked)
            return;

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (debug)
                Debug.Log(
                    "E ditekan. Terkena: "
                        + hitName
                        + " | pintu: "
                        + (currentDoor ? currentDoor.name : "tidak ada")
                );
            if (currentDoor != null)
            {
                lockedUntil = Time.unscaledTime + interactCooldown;
                currentDoor.Toggle();
            }
        }
    }
}
