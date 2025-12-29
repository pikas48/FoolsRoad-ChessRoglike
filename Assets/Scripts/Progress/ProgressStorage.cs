using System.IO;
using UnityEngine;

public static class ProgressStorage
{
    private const string FileName = "progress.json";

    private static string GetPath()
    {
        return Path.Combine(Application.persistentDataPath, FileName);
    }

    public static void Save(ProgressData data)
    {
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(GetPath(), json);
        #if UNITY_EDITOR
        DLog.EditorAndDev("[ProgressStorage] Saved to: " + GetPath());
        #endif
    }

    public static ProgressData Load()
    {
        string path = GetPath();

        if (!File.Exists(path))
        {
            #if UNITY_EDITOR
            DLog.EditorAndDev("[ProgressStorage] No file, creating new ProgressData with defaults.");
            #endif
            // Create default data and save it so file exists
            ProgressData newData = new ProgressData();
            Save(newData);
            return newData;
        }

        string json = File.ReadAllText(path);
        ProgressData data = JsonUtility.FromJson<ProgressData>(json);

        // Safety: if something was null/broken, fall back
        if (data == null)
        {
            data = new ProgressData();
        }

        return data;
    }

    public static bool SaveExists()
    {
        return File.Exists(GetPath());
    }
}
