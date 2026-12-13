using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;

public class PromptStyler : MonoBehaviour
{
    [SerializeField] private string[] nameContains = { "prompt" };
    [SerializeField] private float minWidth = 1400f;
    [SerializeField] private float[] passes = { 0.3f, 1.5f, 4f };

    IEnumerator Start()
    {
        float last = 0f;
        foreach (float p in passes)
        {
            yield return new WaitForSeconds(p - last);
            last = p;
            Apply();
        }
    }

    void Apply()
    {
        var names = new StringBuilder();
        foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!Match(t)) continue;

            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.alignment = TextAlignmentOptions.Center;

            RectTransform r = t.rectTransform;
            if (r.anchorMin == r.anchorMax && r.sizeDelta.x < minWidth)
                r.sizeDelta = new Vector2(minWidth, r.sizeDelta.y);

            names.Append(t.name).Append(", ");
        }
        Debug.Log("PromptStyler: " + names);
    }

    bool Match(TMP_Text t)
    {
        Transform tr = t.transform;
        for (int i = 0; i < 3 && tr != null; i++, tr = tr.parent)
        {
            string lower = tr.name.ToLowerInvariant();
            foreach (string n in nameContains)
                if (!string.IsNullOrEmpty(n) && lower.Contains(n.ToLowerInvariant())) return true;
        }
        return false;
    }
}
