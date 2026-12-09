#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ArunikaAudit
{
    static readonly string[] PrimitiveNames = { "Cube", "Sphere", "Capsule", "Cylinder", "Plane", "Quad" };
    static readonly string[] EnglishHints = { "the", "press", "you", "your", "and", "to", "is", "of", "for", "with", "it", "this", "that", "call", "night", "back", "start", "settings", "volume", "menu", "play", "how" };

    [System.Serializable] class Entry { public string k; public string v; }
    [System.Serializable] class Table { public Entry[] strings; public Entry[] scene; }

    static string PathOf(Transform t)
    {
        string path = t.name;
        while (t.parent)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }

    static void Save(string fileName, string text)
    {
        string file = Path.Combine(Directory.GetCurrentDirectory(), fileName);
        File.WriteAllText(file, text, Encoding.UTF8);
        Debug.Log(text + "\n\nTersimpan juga di: " + file);
    }

    [MenuItem("Tools/Arunika/1. Audit Rubrik UAS (scene yang terbuka)")]
    static void Rubric()
    {
        Scene scene = SceneManager.GetActiveScene();
        var sb = new StringBuilder();
        sb.AppendLine("=== AUDIT RUBRIK UAS: scene '" + scene.name + "' ===");

        var primitives = new List<string>();
        var particles = new List<string>();
        var loops = new List<string>();
        var sources = new List<string>();
        var animators = new List<string>();
        var animations = new List<string>();
        int canvases = 0, buttons = 0, texts = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = mf.sharedMesh;
                if (!mesh) continue;
                if (AssetDatabase.GetAssetPath(mesh) != "Library/unity default resources") continue;
                if (System.Array.IndexOf(PrimitiveNames, mesh.name) < 0) continue;
                MeshRenderer r = mf.GetComponent<MeshRenderer>();
                bool visible = r && r.enabled && mf.gameObject.activeInHierarchy;
                primitives.Add((visible ? "[TERLIHAT] " : "[mati/disembunyikan] ") + PathOf(mf.transform) + "  (mesh: " + mesh.name + ")");
            }

            foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
                particles.Add(PathOf(ps.transform));

            foreach (AudioSource a in root.GetComponentsInChildren<AudioSource>(true))
            {
                if (!a.clip) continue;
                string line = PathOf(a.transform) + "  (clip: " + a.clip.name + ", loop: " + a.loop + ", playOnAwake: " + a.playOnAwake + ")";
                sources.Add(line);
                if (a.loop) loops.Add(line);
            }

            foreach (Animator an in root.GetComponentsInChildren<Animator>(true))
                if (an.runtimeAnimatorController) animators.Add(PathOf(an.transform) + "  (controller: " + an.runtimeAnimatorController.name + ")");

            foreach (Animation an in root.GetComponentsInChildren<Animation>(true))
                animations.Add(PathOf(an.transform));

            canvases += root.GetComponentsInChildren<Canvas>(true).Length;
            buttons += root.GetComponentsInChildren<Button>(true).Length;
            texts += root.GetComponentsInChildren<TMP_Text>(true).Length;
        }

        sb.AppendLine("\n[SOAL 2] Model primitif (Cube/Sphere/Capsule/Cylinder/Plane/Quad) di scene: " + primitives.Count);
        foreach (string p in primitives) sb.AppendLine("   - " + p);
        sb.AppendLine("   Ganti semua yang [TERLIHAT] dengan model 3D (FBX/prefab) atau hapus. Yang [mati] aman, tapi lebih baik dihapus juga.");

        sb.AppendLine("\n[SOAL 5] Particle System di scene: " + particles.Count + "  (DustParticles menambah 1 particle otomatis saat Play)");
        foreach (string p in particles) sb.AppendLine("   - " + p);

        sb.AppendLine("\n[SOAL 5] AudioSource ber-clip: " + sources.Count + "  | yang loop (kandidat background music): " + loops.Count);
        foreach (string p in loops) sb.AppendLine("   - LOOP: " + p);
        if (loops.Count == 0) sb.AppendLine("   !! Belum ada musik latar yang loop di scene ini. Pakai BackgroundMusic.cs (langkah di panduan).");

        sb.AppendLine("\n[SOAL 4] Animator ber-controller: " + animators.Count + "  | Animation: " + animations.Count);
        foreach (string p in animators) sb.AppendLine("   - " + p);
        foreach (string p in animations) sb.AppendLine("   - " + p);
        sb.AppendLine("   Animasi berbasis kode yang juga terhitung: pintu (DoorController), siluet (SilhouetteIdle), telepon bergetar (PhoneCallManager), UI iTween.");

        sb.AppendLine("\n[SOAL 3 dan 6] Canvas: " + canvases + " | Button: " + buttons + " | TMP_Text: " + texts);
        sb.AppendLine("   Popup/window di game: panel telepon, dialog petugas, CCTV, banner, jeda (Esc), result scene, main menu, how to play.");
        sb.AppendLine("   iTween dipakai di: ObjectiveBar, NightFlow, CCTVSystem, ExpeditionQuest, ResultScene, MainMenu.");

        Save("ArunikaAudit_Rubrik.txt", sb.ToString());
    }

    static string Normalize(string text)
    {
        text = (text ?? "").Replace("\r", "");
        text = System.Text.RegularExpressions.Regex.Replace(text, "[ \t]+", " ");
        return text.Trim();
    }

    static bool LooksEnglish(string source)
    {
        string[] words = source.ToLowerInvariant().Split(new[] { ' ', '\n', '\t', ',', '.', ':', ';', '!', '?', '-', '[', ']', '(', ')' }, System.StringSplitOptions.RemoveEmptyEntries);
        int hits = 0;
        foreach (string w in words)
            if (System.Array.IndexOf(EnglishHints, w) >= 0) hits++;
        return hits > 0 && hits * 3 >= words.Length;
    }

    static Dictionary<string, string> ToMap(Entry[] entries, bool normalize)
    {
        var map = new Dictionary<string, string>();
        if (entries == null) return map;
        foreach (Entry e in entries)
            if (!string.IsNullOrEmpty(e.k)) map[normalize ? Normalize(e.k) : e.k] = e.v ?? "";
        return map;
    }

    static Table Read(string code)
    {
        TextAsset asset = Resources.Load<TextAsset>("Lang/" + code);
        if (!asset) return new Table();
        return JsonUtility.FromJson<Table>(asset.text) ?? new Table();
    }

    static string Esc(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");

    [MenuItem("Tools/Arunika/2. Audit Teks Scene dan JSON Bahasa")]
    static void Texts()
    {
        Table id = Read("id");
        Table en = Read("en");
        Dictionary<string, string> idScene = ToMap(id.scene, true);
        Dictionary<string, string> enScene = ToMap(en.scene, true);
        Dictionary<string, string> idStrings = ToMap(id.strings, false);
        Dictionary<string, string> enStrings = ToMap(en.strings, false);

        var sb = new StringBuilder();
        sb.AppendLine("=== AUDIT TEKS: scene '" + SceneManager.GetActiveScene().name + "' ===");
        sb.AppendLine("id.json: " + idStrings.Count + " strings, " + idScene.Count + " scene | en.json: " + enStrings.Count + " strings, " + enScene.Count + " scene");

        var seen = new HashSet<string>();
        var missingEn = new List<string>();
        var missingId = new List<string>();

        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                string source = Normalize(t.text);
                if (string.IsNullOrEmpty(source) || !seen.Add(source)) continue;
                bool hasLetter = false;
                foreach (char c in source) if (char.IsLetter(c)) { hasLetter = true; break; }
                if (!hasLetter) continue;

                bool english = LooksEnglish(source);
                if (!english && !enScene.ContainsKey(source)) missingEn.Add(source + "   <- " + PathOf(t.transform));
                if (english && !idScene.ContainsKey(source)) missingId.Add(source + "   <- " + PathOf(t.transform));
            }
        }

        sb.AppendLine("\nTeks scene berbahasa Indonesia yang BELUM ada terjemahan Inggrisnya di en.json (bagian \"scene\"): " + missingEn.Count);
        foreach (string s in missingEn) sb.AppendLine("   - " + s);
        sb.AppendLine("\nTeks scene yang tampaknya berbahasa Inggris dan BELUM ada terjemahan Indonesianya di id.json (bagian \"scene\"): " + missingId.Count);
        foreach (string s in missingId) sb.AppendLine("   - " + s);

        sb.AppendLine("\nKunci \"strings\" yang hanya ada di satu bahasa:");
        foreach (string k in idStrings.Keys) if (!enStrings.ContainsKey(k)) sb.AppendLine("   - ada di id.json, TIDAK di en.json: " + k);
        foreach (string k in enStrings.Keys) if (!idStrings.ContainsKey(k)) sb.AppendLine("   - ada di en.json, TIDAK di id.json: " + k);

        sb.AppendLine("\nKunci panggilan (call.N.*) yang wajib ada di KEDUA bahasa:");
        string[] fields = { "caller", "dialog", "tipCorrect", "tipWrong" };
        for (int i = 0; i < 5; i++)
        {
            foreach (string f in fields)
            {
                string key = "call." + i + "." + f;
                if (!idStrings.ContainsKey(key)) sb.AppendLine("   - id.json kurang: " + key);
                if (!enStrings.ContainsKey(key)) sb.AppendLine("   - en.json kurang: " + key);
            }
        }

        sb.AppendLine("\nKunci note.N (isi Buku Catatan) per tombol:");
        for (int i = 0; i < 6; i++)
        {
            string key = "note." + i;
            bool a = idStrings.ContainsKey(key), b = enStrings.ContainsKey(key);
            if (a != b) sb.AppendLine("   - " + key + " hanya ada di " + (a ? "id.json" : "en.json"));
        }

        sb.AppendLine("\nSalin ke en.json bagian \"scene\" lalu isi \"v\" dengan terjemahan Inggris:");
        foreach (string s in missingEn)
            sb.AppendLine("    { \"k\": \"" + Esc(s.Substring(0, s.IndexOf("   <- "))) + "\", \"v\": \"\" },");

        sb.AppendLine("\n" + Loc.Audit());
        Save("ArunikaAudit_Teks.txt", sb.ToString());
    }
}
#endif
