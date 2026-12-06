using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menerjemahkan teks TMP yang ditulis langsung di scene, tanpa perlu mengubah file scene.
// Teks yang sudah diganti oleh kode dibiarkan, karena kode itu mengurus bahasanya sendiri.
public static class SceneTextLocalizer
{
    class Tracked
    {
        public TMP_Text text;
        public string source;
        public string written;
    }

    static readonly List<Tracked> tracked = new List<Tracked>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded += (scene, _) => Register(scene);
        Loc.Changed += ApplyAll;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            Register(SceneManager.GetSceneAt(i));
    }

    static void Register(Scene scene)
    {
        tracked.RemoveAll(t => !t.text);
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (tracked.Exists(t => t.text == text)) continue;
            var entry = new Tracked { text = text, source = text.text, written = text.text };
            tracked.Add(entry);
            Apply(entry);
        }
    }

    static void ApplyAll()
    {
        tracked.RemoveAll(t => !t.text);
        foreach (Tracked entry in tracked) Apply(entry);
    }

    static void Apply(Tracked entry)
    {
        if (string.IsNullOrEmpty(entry.source) || entry.text.text != entry.written) return;
        string value = Loc.SceneText(entry.source) ?? entry.source;
        entry.text.text = value;
        entry.written = value;
    }
}
