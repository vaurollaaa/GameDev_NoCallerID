using System;
using System.Collections.Generic;
using UnityEngine;

// Teks per bahasa dari Resources/Lang/<kode>.json.
// "strings" dipakai kode lewat kunci; "scene" menerjemahkan teks bawaan scene berdasarkan teks aslinya.
// Kunci yang tidak ada di bahasa aktif jatuh ke bahasa Indonesia, lalu ke kunci itu sendiri.
public static class Loc
{
    public const string Indonesian = "id";
    public const string English = "en";
    const string LanguageKey = "nocallerid.language";
    static readonly string[] Languages = { Indonesian, English };

    [Serializable] class Entry { public string k; public string v; }
    [Serializable] class Table { public Entry[] strings; public Entry[] scene; }

    static Dictionary<string, string> strings;
    static Dictionary<string, string> fallback;
    static Dictionary<string, string> scene;
    static string language;

    public static event Action Changed;

    public static string Language
    {
        get { EnsureLoaded(); return language; }
    }

    public static string T(string key)
    {
        EnsureLoaded();
        if (strings.TryGetValue(key, out string value)) return value;
        return fallback.TryGetValue(key, out value) ? value : key;
    }

    public static string T(string key, params object[] args) => string.Format(T(key), args);

    public static bool Has(string key)
    {
        EnsureLoaded();
        return strings.ContainsKey(key) || fallback.ContainsKey(key);
    }

    // Terjemahan untuk teks yang ditulis langsung di scene, atau null bila tidak ada
    public static string SceneText(string source)
    {
        EnsureLoaded();
        return scene.TryGetValue(Normalize(source), out string value) ? value : null;
    }

    public static void Toggle()
    {
        int next = (Array.IndexOf(Languages, Language) + 1) % Languages.Length;
        Set(Languages[next]);
    }

    public static void Set(string code)
    {
        if (Array.IndexOf(Languages, code) < 0) code = Indonesian;
        PlayerPrefs.SetString(LanguageKey, code);
        PlayerPrefs.Save();
        Load(code);
        Changed?.Invoke();
    }

    static void EnsureLoaded()
    {
        if (strings == null) Load(PlayerPrefs.GetString(LanguageKey, Indonesian));
    }

    static void Load(string code)
    {
        if (Array.IndexOf(Languages, code) < 0) code = Indonesian;
        language = code;
        Table active = ReadTable(code);
        Table backup = code == Indonesian ? active : ReadTable(Indonesian);
        strings = ToDictionary(active.strings, false);
        fallback = ToDictionary(backup.strings, false);
        scene = ToDictionary(active.scene, true);
    }

    static Table ReadTable(string code)
    {
        TextAsset asset = Resources.Load<TextAsset>("Lang/" + code);
        if (!asset)
        {
            Debug.LogError($"Missing language file Resources/Lang/{code}.json");
            return new Table();
        }
        return JsonUtility.FromJson<Table>(asset.text) ?? new Table();
    }

    static Dictionary<string, string> ToDictionary(Entry[] entries, bool normalizeKeys)
    {
        var map = new Dictionary<string, string>();
        if (entries == null) return map;
        foreach (Entry entry in entries)
            if (!string.IsNullOrEmpty(entry.k))
                map[normalizeKeys ? Normalize(entry.k) : entry.k] = entry.v ?? "";
        return map;
    }

    // Scene texts pad columns with spaces and tabs, so keys match on words, not spacing.
    static readonly System.Text.RegularExpressions.Regex Spaces = new System.Text.RegularExpressions.Regex(@"[ \t]+");

    static string Normalize(string text) => Spaces.Replace((text ?? "").Replace("\r", ""), " ").Trim();
}
