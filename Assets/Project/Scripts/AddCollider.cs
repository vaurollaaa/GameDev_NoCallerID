using UnityEngine;

public class AddCollider : MonoBehaviour
{
    [ContextMenu("Add Colliders")]
    void Add()
    {
        foreach (var mf in GetComponentsInChildren<MeshFilter>())
        {
            if (mf.GetComponent<Collider>() == null)
                mf.gameObject.AddComponent<MeshCollider>();
        }
    }
}