using UnityEngine;
using System.Diagnostics;

public static class DLog
{
    // Development Build ONLY
    [Conditional("DEVELOPMENT_BUILD")]
    public static void DevOnly(string msg)
    {
#if !UNITY_EDITOR
        UnityEngine.Debug.Log(msg);
#endif
    }

    // Editor + Development Build
    public static void EditorAndDev(string msg)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        UnityEngine.Debug.Log(msg);
#endif
    }
}
