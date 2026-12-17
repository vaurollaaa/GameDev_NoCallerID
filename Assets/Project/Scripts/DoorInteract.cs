using System.Collections.Generic;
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

        List<DoorController> foundDoors = new List<DoorController>(
            FindObjectsByType<DoorController>()
        );
        DoorController entranceDoor = NightFlow.Instance ? NightFlow.Instance.entranceDoor : null;
        if (entranceDoor && !foundDoors.Contains(entranceDoor))
            foundDoors.Add(entranceDoor);
        doors = foundDoors.ToArray();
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
            currentDoor = FindNearbyDoor();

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

    DoorController FindNearbyDoor()
    {
        DoorController nearestDoor = null;
        float nearestDistance = float.MaxValue;
        Vector3 playerPosition = transform.position;

        foreach (DoorController door in doors)
        {
            if (!door || door.IsMoving)
                continue;

            Bounds bounds = new Bounds(door.transform.position, Vector3.zero);
            foreach (Renderer renderer in door.GetComponentsInChildren<Renderer>())
                bounds.Encapsulate(renderer.bounds);
            foreach (Collider collider in door.GetComponentsInChildren<Collider>())
                if (collider.enabled && !collider.isTrigger)
                    bounds.Encapsulate(collider.bounds);

            float distance = Vector3.Distance(playerPosition, bounds.ClosestPoint(playerPosition));
            float maxDistance = door.IsOpen ? closeDistance : interactDistance;
            if (distance > maxDistance || distance >= nearestDistance)
                continue;

            nearestDoor = door;
            nearestDistance = distance;
        }

        return nearestDoor;
    }
}
