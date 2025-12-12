using UnityEngine;

public class FirstRunInitializer : MonoBehaviour
{
    private const string InitVersionKey = "InitializedVersion";

    private void Awake()
    {
        // Only do this in real builds, not in the editor
        #if !UNITY_EDITOR
        string currentVersion = Application.version;
        string initializedVersion = PlayerPrefs.GetString(InitVersionKey, "");

        // If this is a new build version OR no version saved yet
        if (initializedVersion != currentVersion)
        {
            // 1. Overwrite old prefs with your defaults
            ProgressTracker.ResetUnlocksToDefault();

            // 2. Mark this version as initialized
            PlayerPrefs.SetString(InitVersionKey, currentVersion);
            PlayerPrefs.Save();
        }
        #endif
    }
}
