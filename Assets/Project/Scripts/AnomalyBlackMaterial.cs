using UnityEngine;

public class AnomalyBlackMaterial : MonoBehaviour
{
    [SerializeField]
    private Material blackMaterial;

    [SerializeField]
    private Material eyeMaterial;

    [SerializeField]
    private string eyeKeyword = "Eyeball";

    private void Awake()
    {
        foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Material chosen = r.name.Contains(eyeKeyword) ? eyeMaterial : blackMaterial;
            Material[] mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++)
                mats[i] = chosen;
            r.sharedMaterials = mats;
        }
    }
}
