using UnityEditor;
using UnityEngine;

public static class AddCollidersTool
{
    [MenuItem("Tools/Add Mesh Colliders to Selected")]
    static void Add()
    {
        int count = 0;
        foreach (var go in Selection.gameObjects)
        {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;           // lewati yang tanpa mesh
                if (mf.GetComponent<Collider>() != null) continue; // lewati yang sudah punya collider

                var mc = Undo.AddComponent<MeshCollider>(mf.gameObject);
                mc.sharedMesh = mf.sharedMesh;
                count++;
            }
        }
        Debug.Log("Mesh Collider ditambahkan: " + count);
    }
}