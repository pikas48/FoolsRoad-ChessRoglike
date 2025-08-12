using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Cinemachine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class DevTools : MonoBehaviour
{
    public OpeningSequenceController openingSequenceController;
    [Header("Dev Mode Settings")]
    public bool devMode = false;                    // Toggle in Inspector
    public List<GameObject> devUIObjects = new();    // Assign your buttons/texts here

    [Header("On-Screen Toggle")]
    public bool showDevCheckbox = true;          // show/hide the checkbox
    public Vector2 checkboxPos = new Vector2(10, 10);

    void OnGUI()
    {
        if (!showDevCheckbox) return;

        const float w = 140f, h = 24f;
        var rect = new Rect(checkboxPos.x, checkboxPos.y, w, h);

        bool newState = GUI.Toggle(rect, devMode, "sv_cheats 1");
        if (newState != devMode)
        {
            devMode = newState;
            ApplyDevModeVisibility();
        }
    }
    void Awake()
    {
        ApplyDevModeVisibility();
    }

    void OnValidate()
    {
        // This lets you see the effect instantly in the editor when toggling devMode
        ApplyDevModeVisibility();
    }

    public void ApplyDevModeVisibility()
    {
        foreach (var obj in devUIObjects)
        {
            if (obj != null)
                obj.SetActive(devMode);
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

}
