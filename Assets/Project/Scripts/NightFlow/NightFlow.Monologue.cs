using System.Collections;
using UnityEngine;

public partial class NightFlow : MonoBehaviour
{
    static readonly string[][] nightOutroKeys =
    {
        new[] { "mono.n1.end" },
        new string[0],
        new string[0]
    };

    IEnumerator NightOutro(int night)
    {
        int i = Mathf.Clamp(night - 1, 0, nightOutroKeys.Length - 1);
        if (InnerMonologue.Instance == null || nightOutroKeys[i].Length == 0) yield break;
        yield return InnerMonologue.Instance.ShowKeysAndWait(nightOutroKeys[i]);
    }
}
