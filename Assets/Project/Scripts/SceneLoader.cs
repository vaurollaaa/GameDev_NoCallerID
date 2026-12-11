using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneLoader
{
    public static string SceneNameForNight(int night)
    {
        switch (night)
        {
            case 1: return "Night1";
            case 2: return "Night2";
            case 3: return "Night3";
            default: throw new ArgumentOutOfRangeException(nameof(night), night, "Night must be between 1 and 3.");
        }
    }

    public static void LoadNight(int night)
    {
        Load(SceneNameForNight(night));
    }

    public static void Load(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("Cannot load a scene with an empty name.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Scene '{sceneName}' is not enabled in Build Settings.");
            return;
        }

        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }
}
