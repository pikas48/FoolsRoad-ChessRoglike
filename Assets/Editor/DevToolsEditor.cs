// Assets/Editor/DevToolsEditor.cs
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DevTools))]
public class DevToolsEditor : Editor
{
    bool showUnlocks = true;

    public override void OnInspectorGUI()
    {
        // Draw the usual DevTools inspector first
        base.OnInspectorGUI();

        var dev = (DevTools)target;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        showUnlocks = EditorGUILayout.Foldout(showUnlocks, "Class Unlocks (Dev)");
        if (!showUnlocks) return;

        using (new EditorGUI.IndentLevelScope())
        {
            EditorGUILayout.HelpBox(
                "Live view of unlocked classes. Click Refresh to read from save, " +
                "toggle any entries, then Apply to write back.", MessageType.Info);

            // Controls row
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Refresh from Save")) { dev.RefreshUnlockView(); Repaint(); }
                if (GUILayout.Button("Apply to Save"))     { dev.ApplyUnlockViewToSave(); }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Unlock All")) { dev.UnlockAllClasses(); dev.RefreshUnlockView(); Repaint(); }
                if (GUILayout.Button("Lock All"))   { dev.LockAllClasses();   dev.RefreshUnlockView(); Repaint(); }
                if (GUILayout.Button("Reset Default (only 2)")) { dev.ResetUnlocksToDefault(); Repaint(); }
            }

            // Optional: let you override count in case auto-detect can’t see your arrays
            dev.classCountOverride = EditorGUILayout.IntField(new GUIContent("Class Count Override (-1 = auto)"),
                                                              dev.classCountOverride);

            // Draw the toggles list
            var names   = dev.GetUnlockNames();
            var toggles = dev.GetUnlockToggles();

            if (names != null && toggles != null && names.Count == toggles.Count)
            {
                EditorGUILayout.Space(4);
                for (int i = 0; i < names.Count; i++)
                {
                    bool v = EditorGUILayout.ToggleLeft($"[{i}] {names[i]}", toggles[i]);
                    if (v != toggles[i])
                    {
                        // mutate the serialized list via SerializedObject so Unity tracks changes
                        var so = new SerializedObject(dev);
                        var listProp = so.FindProperty("unlockToggles");
                        listProp.GetArrayElementAtIndex(i).boolValue = v;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }
            else
            {
                EditorGUILayout.HelpBox("Click Refresh to populate unlocks.", MessageType.Warning);
                if (GUILayout.Button("Refresh Now")) { dev.RefreshUnlockView(); Repaint(); }
            }

            // Show current mask for quick debugging
            EditorGUILayout.Space(6);
            int mask = ProgressTracker.UnlockedClassMask;
            EditorGUILayout.LabelField("Current Mask", $"Dec {mask}  |  Hex 0x{mask:X}  |  Bin {System.Convert.ToString(mask, 2)}");
        }
    }
}
#endif
