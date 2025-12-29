using UnityEngine;

public class FirstRunInitializer : MonoBehaviour
{
    private const string InitVersionKey = "InitializedVersion";

    private void Awake()
    {
        #if !UNITY_EDITOR
        string currentVersion = Application.version;
        string initializedVersion = PlayerPrefs.GetString(InitVersionKey, "");

        if (initializedVersion != currentVersion)
        {
            ProgressTracker.ResetUnlocksToDefault();

            PlayerPrefs.SetString(InitVersionKey, currentVersion);
            PlayerPrefs.Save();
        }
        #endif
    }
}
