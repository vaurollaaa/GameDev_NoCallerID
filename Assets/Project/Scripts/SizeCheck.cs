using UnityEngine;

public class SizeCheck : MonoBehaviour
{
    [ContextMenu("Print Size")]
    void Print()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            Vector3 s = Vector3.Scale(r.localBounds.size, r.transform.lossyScale);
            Debug.Log(r.name + " ukuran: " + s.x + " x " + s.y + " x " + s.z);
        }
    }
}