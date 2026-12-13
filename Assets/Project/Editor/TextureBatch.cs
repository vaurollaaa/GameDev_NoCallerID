using System.IO;
using UnityEditor;
using UnityEngine;

public static class TextureBatch
{
    static readonly string[] NearKeys =
    {
        "reception_desk", "desktop_computer", "antique_desk", "old_leather_office_chair",
        "door_wooden", "document_clipboard", "toko_paket", "box_package",
        "abandoned_building__modular_environment_kit"
    };

    [MenuItem("Tools/Kompres Tekstur Hasil Ekstrak")]
    static void Run()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Project" });
        int found = 0;
        int changed = 0;
        int skipped = 0;

        try
        {
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                string lowerPath = path.ToLowerInvariant();
                if (!lowerPath.Contains("_ext/") && !lowerPath.Contains("/models/package/")) continue;

                found++;
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!importer) continue;

                string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                bool isNormal = name.Contains("normal");
                bool isSpecularColor = name.Contains("specularcolor");
                bool isData = name.Contains("metallicroughness") ||
                    name.Contains("occlusion") ||
                    name.Contains("clearcoat") ||
                    name.Contains("transmission") ||
                    (name.Contains("specular") && !isSpecularColor);
                bool isColor = name.Contains("basecolor") ||
                    name.Contains("diffuse") ||
                    name.Contains("emissive") ||
                    isSpecularColor;

                if (!isNormal && !isData && !isColor)
                {
                    Debug.LogWarning("TextureBatch: role tekstur tidak dikenal, dilewati: " + path);
                    skipped++;
                    continue;
                }

                bool near = lowerPath.Contains("/models/package/");
                foreach (string key in NearKeys)
                {
                    if (lowerPath.Contains(key))
                    {
                        near = true;
                        break;
                    }
                }

                TextureImporterType textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool sRGB = !isNormal && !isData;
                int maxSize = isColor && near ? 1024 : 512;
                bool buildingColor = lowerPath.Contains("abandoned_building__modular_environment_kit_ext/") && isColor;
                bool crunch = !isNormal && !buildingColor;

                if (importer.textureType == textureType &&
                    importer.sRGBTexture == sRGB &&
                    importer.isReadable == false &&
                    importer.textureCompression == TextureImporterCompression.Compressed &&
                    importer.crunchedCompression == crunch &&
                    importer.compressionQuality == 50 &&
                    importer.maxTextureSize == maxSize)
                {
                    continue;
                }

                importer.textureType = textureType;
                importer.sRGBTexture = sRGB;
                importer.isReadable = false;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.crunchedCompression = crunch;
                importer.compressionQuality = 50;
                importer.maxTextureSize = maxSize;
                importer.SaveAndReimport();
                changed++;

                EditorUtility.DisplayProgressBar(
                    "Kompres Tekstur Hasil Ekstrak",
                    path,
                    (float)(i + 1) / guids.Length);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        Debug.Log("Tekstur ditemukan: " + found + ", diubah: " + changed + ", dilewati: " + skipped);
    }
}
