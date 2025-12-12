using UnityEngine;
using UnityEngine.SceneManagement;

public class SettingsBootstrapper : MonoBehaviour
{
    const string FullscreenKey = "opt_fullscreen";
    const string ResIndexKey   = "opt_res_index";

    // Match your preset array from GameMenuOverlay
    static readonly (int w, int h)[] Res16x9 = {
        (2560,1440),(1920,1080),(1600,900),(1280,720),(960,540),(854,480),(640,360),(426,240)
    };

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        SceneManager.activeSceneChanged += OnSceneChanged;
        ApplySaved(); // also apply for the first scene
    }

    void OnDestroy() => SceneManager.activeSceneChanged -= OnSceneChanged;

    void OnSceneChanged(Scene _, Scene __) => ApplySaved();

    static void ApplySaved()
    {
        int idx = Mathf.Clamp(PlayerPrefs.GetInt(ResIndexKey, 1), 0, Res16x9.Length - 1);
        bool fs = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;

        var r = Res16x9[idx];
        Screen.SetResolution(r.w, r.h, fs);
    }
}
