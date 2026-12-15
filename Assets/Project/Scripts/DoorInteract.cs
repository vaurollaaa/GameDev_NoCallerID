using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class DoorInteract : MonoBehaviour
{
    public Transform cameraTransform;
    public TMP_Text promptText;
    public float interactDistance = 2.5f;
    public float closeDistance = 2.5f;
    public bool debug;

    DoorController currentDoor;
    DoorController[] doors;

    void Start()
    {
        if (cameraTransform == null)
            cameraTransform = GetComponentInChildren<Camera>().transform;

        doors = FindObjectsByType<DoorController>();
        if (debug) Debug.Log("DoorInteract: pintu ditemukan = " + doors.Length);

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
        NightFlow flow = NightFlow.Instance;
        bool closeKioskOnly = GameState.Night == 2 && flow != null && flow.Night2ObjectiveStage == 9;
        int stage = flow != null ? flow.Night2ObjectiveStage : -1;
        bool allowed = GameState.Night != 2 || flow == null || stage == 0 || stage == 3
            || stage == 4 || closeKioskOnly || stage == 7 || stage == 8 || stage == 11
            || stage == 12 || stage == 13 || stage == 14 || stage == 15;
        if (!allowed)
        {
            currentDoor = null;
            if (promptText != null) promptText.gameObject.SetActive(false);
            return;
        }
        currentDoor = null;
        string hitName = "-";

        // 1) pintu yang tepat ditatap
        if (Physics.SphereCast(cameraTransform.position, 0.15f, cameraTransform.forward,
                               out RaycastHit hit, interactDistance,
                               ~0, QueryTriggerInteraction.Ignore))
        {
            hitName = hit.collider.name;
            currentDoor = hit.collider.GetComponentInParent<DoorController>();
        }

        // 2) cadangan: pintu tertutup yang searah pandangan dan dekat
        if (currentDoor == null)
        {
            foreach (var d in doors)
            {
                if (d.IsOpen) continue;

                Bounds b = new Bounds(d.transform.position, Vector3.zero);
                foreach (var r in d.GetComponentsInChildren<Renderer>())
                    b.Encapsulate(r.bounds);

                Vector3 to = b.center - cameraTransform.position;
                if (to.magnitude < interactDistance + 0.5f &&
                    Vector3.Angle(cameraTransform.forward, to) < 25f)
                {
                    currentDoor = d;
                    break;
                }
            }
        }

        // 3) pintu terbuka yang dekat bisa ditutup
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

        if (GameState.Night == 2 && (stage == 0 || closeKioskOnly)
            && currentDoor != flow.entranceDoor)
            currentDoor = null;

        if (promptText != null)
        {
            promptText.gameObject.SetActive(currentDoor != null);
            if (currentDoor != null)
                promptText.text = currentDoor.IsOpen
                    ? Loc.T("door.close")
                    : Loc.T("door.open");
        }

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (debug) Debug.Log("E ditekan. Terkena: " + hitName +
                                 " | pintu: " + (currentDoor ? currentDoor.name : "tidak ada"));
            if (currentDoor != null && (!closeKioskOnly || currentDoor == flow.entranceDoor)
                && (!closeKioskOnly || currentDoor.IsOpen)) currentDoor.Toggle();
        }
    }
}
