using UnityEngine;

public class SilhouetteMaker : MonoBehaviour
{
    public Material blackMaterial;

    [ContextMenu("Apply Silhouette")]
    void Apply()
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = blackMaterial;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}