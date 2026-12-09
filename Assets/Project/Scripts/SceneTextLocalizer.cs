using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneTextLocalizer
{
    class Tracked
    {
        public TMP_Text text;
        public string source;
        public string written;
    }

    static readonly List<Tracked> tracked = new List<Tracked>();
    static readonly HashSet<string> warned = new HashSet<string>();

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

    public static string Localized(TMP_Text text)
    {
        foreach (Tracked entry in tracked)
        {
            if (entry.text != text) continue;
            string translated = Loc.SceneText(entry.source) ?? Loc.TranslateValue(entry.source);
            return translated ?? entry.source;
        }
        return null;
    }

    static void ApplyAll()
    {
        tracked.RemoveAll(t => !t.text);
        foreach (Tracked entry in tracked) Apply(entry);
    }

    static void Apply(Tracked entry)
    {
        if (string.IsNullOrEmpty(entry.source) || entry.text.text != entry.written) return;

        string translated = Loc.SceneText(entry.source) ?? Loc.TranslateValue(entry.source);
        if (translated == null) WarnMissing(entry.source);

        string value = translated ?? entry.source;
        entry.text.text = value;
        entry.written = value;
    }

    static readonly string[] EnglishHints = { "the", "press", "you", "your", "and", "to", "is", "of", "for", "with", "it", "this", "that", "call", "night", "back", "start", "settings", "volume", "menu", "play", "how" };

    static bool LooksEnglish(string source)
    {
        string[] words = source.ToLowerInvariant().Split(new[] { ' ', '\n', '\t', ',', '.', ':', ';', '!', '?', '-', '[', ']', '(', ')' }, System.StringSplitOptions.RemoveEmptyEntries);
        int hits = 0;
        foreach (string w in words)
            if (System.Array.IndexOf(EnglishHints, w) >= 0) hits++;
        return hits > 0 && hits * 3 >= words.Length;
    }

    static void WarnMissing(string source)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool hasLetter = false;
        foreach (char c in source) if (char.IsLetter(c)) { hasLetter = true; break; }
        if (!hasLetter) return;

        bool english = Loc.Language == Loc.English;
        if (!english && !LooksEnglish(source)) return;

        string tag = (english ? "en|" : "id|") + source;
        if (warned.Add(tag))
            Debug.LogWarning("[Loc] Teks scene belum diterjemahkan ke " + (english ? "Inggris (tambahkan ke \"scene\" di en.json)" : "Indonesia (teks scene ini berbahasa Inggris, tambahkan ke \"scene\" di id.json)") + ": \"" + source.Replace("\n", "\\n") + "\"");
#endif
    }
}
