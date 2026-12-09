#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Menu: Tools > Localization > Audit id.json vs en.json
// Hasilnya muncul di Console: kunci yang ada di satu bahasa tapi tidak di bahasa lainnya.
public static class LocAudit
{
    [MenuItem("Tools/Localization/Audit id.json vs en.json")]
    static void Run()
    {
        Debug.Log(Loc.Audit());
    }
}
#endif
