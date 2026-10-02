using UnityEngine;

public class add_collider : MonoBehaviour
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