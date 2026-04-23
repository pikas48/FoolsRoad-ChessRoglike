using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Cinemachine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.Reflection;
using System;

public class DevTools : MonoBehaviour
{
    #if UNITY_EDITOR || DEVELOPMENT_BUILD

    public OpeningSequenceController openingSequenceController;
    [Header("Dev Mode Settings")]
    public bool devMode = false;
    public List<GameObject> devUIObjects = new();
    [Header("On-Screen Toggle")]
    public bool showDevCheckbox = true;
    public Vector2 checkboxPos = new Vector2(10, 10);
    [Header("AI Toggle")]
    public GameController gameController;
    public bool showAIToggle = true;
    public Vector2 aiTogglePos = new Vector2(10, 36);public int classCountOverride = -1;
    [Header("Opening Timings")]
    public bool showOpeningTimingToggle = true;
    public Vector2 openingTimingTogglePos = new Vector2(10, 88);
    [SerializeField] private List<bool> unlockToggles = new List<bool>();
    [SerializeField] private List<string> unlockNames = new List<string>();
    [Header("Class Unlocks (Runtime GUI)")]
    public bool showUnlockGui = true;                 // show the panel when devMode is true
    public Vector2 unlockGuiPos = new Vector2(10, 122);
    public float unlockGuiWidth = 320f;
    void Start()
    {
        if (devMode) RefreshUnlockView();
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F2))
        {
            devMode = !devMode;
            ApplyDevModeVisibility();
            if (devMode) RefreshUnlockView();
        }
    }
    void OnGUI()
    {
        if (!showDevCheckbox) return;
        const float controlW = 140f, controlH = 24f;
        var rect = new Rect(checkboxPos.x, checkboxPos.y, controlW, controlH);
        bool newState = GUI.Toggle(rect, devMode, "sv_cheats 1");
        if (newState != devMode)
        {
            devMode = newState;
            ApplyDevModeVisibility();
            if (devMode) RefreshUnlockView();
        }
        if (showAIToggle && devMode)
        {
            bool currentAI = gameController != null && gameController.BlackIsAI;
            var aiRect = new Rect(aiTogglePos.x, aiTogglePos.y, controlW, controlH);
            string label = "Black AI";
            bool newAI = GUI.Toggle(aiRect, currentAI, label);
            if (gameController != null && newAI != currentAI)
            {
                gameController.BlackIsAI = newAI;
                if (newAI && !gameController.WhiteTurn && !gameController.IsInShopPhase)
                {
                    gameController.StartCoroutine("DoAIMove");
                }
            }
            if (gameController == null)
            {
                GUI.Label(new Rect(aiRect.x + controlW + 6, aiRect.y, 180f, controlH), "<- assign GameController");
            }
        }
        if (showOpeningTimingToggle && devMode)
        {
            bool currentFastTimings = openingSequenceController != null && openingSequenceController.UseDevFastTimings;
            var openingRect = new Rect(openingTimingTogglePos.x, openingTimingTogglePos.y, 220f, controlH);
            bool newFastTimings = GUI.Toggle(openingRect, currentFastTimings, "Fast Opening Timings");
            if (openingSequenceController != null && newFastTimings != currentFastTimings)
            {
                openingSequenceController.UseDevFastTimings = newFastTimings;
            }
            if (openingSequenceController == null)
            {
                GUI.Label(new Rect(openingRect.x + 226f, openingRect.y, 220f, controlH), "<- assign OpeningSequenceController");
            }
        }
        if (devMode && showUnlockGui)
        {
            int count = GetClassCount();
            float x = unlockGuiPos.x, y = unlockGuiPos.y, panelW = unlockGuiWidth;
            float line = 22f;
            // Background
            float boxH = 10 + 24 + count * line + 28; // header + toggles + buttons
            GUI.Box(new Rect(x - 6, y - 6, panelW + 12, boxH), "Dev • Class Unlocks");
            // Toggles
            for (int i = 0; i < count; i++)
            {
                if (i >= unlockToggles.Count) unlockToggles.Add(false);
                if (i >= unlockNames.Count)   unlockNames.Add($"Class {i}");
                unlockToggles[i] = GUI.Toggle(
                    new Rect(x, y, panelW - 10, 20),
                    unlockToggles[i],
                    $"[{i}] {unlockNames[i]}"
                );
                y += line;
            }
            // Buttons row
            float third = (panelW - 8) / 3f;
            if (GUI.Button(new Rect(x, y, third, 22), "Unlock All"))
            {
                UnlockAllClasses();
                RefreshUnlockView();
            }
            if (GUI.Button(new Rect(x + third + 4, y, third, 22), "Lock All"))
            {
                LockAllClasses();
                RefreshUnlockView();
            }
            if (GUI.Button(new Rect(x + 2 * (third + 4), y, third, 22), "Apply to Save"))
            {
                ApplyUnlockViewToSave();
                RefreshUnlockView();
            }
            if (GUI.Button(new Rect(x, y + 30, panelW, 22), "Reset Achievements"))
            {
                AchievementManager.ResetAll();
            }
        }
    }
    void Awake()
    {
        ApplyDevModeVisibility();
    }
    void OnValidate()
    {
        ApplyDevModeVisibility();
        if (!Application.isPlaying)
        RefreshUnlockView();
    }
    public void ApplyDevModeVisibility()
    {
        foreach (var obj in devUIObjects)
        {
            if (obj != null) obj.SetActive(devMode);
        }
    }
    public void FirstSkipToBattle()
    {
        StartCoroutine(FirstSkip());
    }
    public IEnumerator FirstSkip()
    {
        ProgressTracker.ResetBattleCount();
        openingSequenceController.UpdateBattleCountDisplay();
        openingSequenceController.OnStartClicked();
        yield return new WaitForSeconds(0.5f);
        openingSequenceController.OnClassSelected(0);
        yield return new WaitForSeconds(0.5f);
        openingSequenceController.OnStartBattleClicked();
    }
    public void RefreshUnlockView()
    {
        int count = GetClassCount();
        EnsureListSizes(count);
        FillUnlockNames(count);
        for (int i = 0; i < count; i++)
            unlockToggles[i] = ProgressTracker.IsClassUnlocked(i);
    }
    public void ApplyUnlockViewToSave()
    {
        int count = GetClassCount();
        int mask = 0;
        for (int i = 0; i < count; i++)
            if (unlockToggles[i]) mask |= (1 << i);
        ProgressTracker.UnlockedClassMask = mask;
        DLog.EditorAndDev($"[DevTools] Wrote UnlockedClassMask = {mask} (0x{mask:X})");
    }
    public void UnlockAllClasses()
    {
        int count = GetClassCount();
        for (int i = 0; i < count; i++) unlockToggles[i] = true;
        ApplyUnlockViewToSave();
    }
    public void LockAllClasses()
    {
        int count = GetClassCount();
        for (int i = 0; i < count; i++) unlockToggles[i] = false;
        ApplyUnlockViewToSave();
    }
    public void ResetUnlocksToDefault()
    {
        ProgressTracker.ResetUnlocksToDefault(); // default: only index 2
        RefreshUnlockView();
    }
    public IReadOnlyList<bool>  GetUnlockToggles() => unlockToggles;
    public IReadOnlyList<string> GetUnlockNames() => unlockNames;
    int GetClassCount()
    {
        if (classCountOverride > 0) return classCountOverride;
        if (openingSequenceController != null)
        {
            int n = GetArrayLengthViaReflection(openingSequenceController, "classLayouts");
            if (n <= 0) n = GetArrayLengthViaReflection(openingSequenceController, "classButtons");
            if (n > 0) return n;
        }
        return 9; // safe fallback (3 mains + 6 subclasses eventual target)
    }
    static int GetArrayLengthViaReflection(object obj, string fieldName)
    {
        var f = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f == null) return 0;
        var arr = f.GetValue(obj) as Array;
        return arr != null ? arr.Length : 0;
    }
    void EnsureListSizes(int count)
    {
        if (unlockToggles == null) unlockToggles = new List<bool>();
        if (unlockNames == null) unlockNames = new List<string>();
        while (unlockToggles.Count < count) unlockToggles.Add(false);
        while (unlockToggles.Count > count) unlockToggles.RemoveAt(unlockToggles.Count - 1);
        while (unlockNames.Count < count) unlockNames.Add("");
        while (unlockNames.Count > count) unlockNames.RemoveAt(unlockNames.Count - 1);
    }
    void FillUnlockNames(int count)
    {
        bool filled = false;
        if (openingSequenceController != null)
        {
            var type = openingSequenceController.GetType();
            var layoutsF = type.GetField("classLayouts", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (layoutsF != null)
            {
                var arr = layoutsF.GetValue(openingSequenceController) as Array;
                if (arr != null && arr.Length == count)
                {
                    for (int i = 0; i < count; i++)
                    {
                        string nm = $"Class {i}";
                        var go = arr.GetValue(i) as UnityEngine.Object;
                        if (go is GameObject g)
                        {
                            // Find a child that contains "King" to label the class
                            string kingName = null;
                            foreach (Transform t in g.transform)
                            {
                                if (t.name.IndexOf("King", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    kingName = t.name.Replace("(Clone)", "").Trim();
                                    break;
                                }
                            }
                            nm = !string.IsNullOrEmpty(kingName) ? kingName : g.name;
                        }
                        unlockNames[i] = nm;
                    }
                    filled = true;
                }
            }
        }
        if (!filled)
        {
            for (int i = 0; i < count; i++)
                unlockNames[i] = string.IsNullOrEmpty(unlockNames[i]) ? $"Class {i}" : unlockNames[i];
        }
    }
    #endif // UNITY_EDITOR || DEVELOPMENT_BUILD
}
