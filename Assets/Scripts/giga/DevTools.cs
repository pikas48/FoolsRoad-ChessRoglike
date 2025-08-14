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
    [Header("AI Toggle")]
    public GameController gameController;          // <-- assign in Inspector
    public bool showAIToggle = true;
    public Vector2 aiTogglePos = new Vector2(10, 36); // just under the dev checkbox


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
        if (showAIToggle && devMode)
        {
            // Read current value safely even if reference not assigned yet
            bool currentAI = gameController != null && gameController.BlackIsAI;
            var aiRect = new Rect(aiTogglePos.x, aiTogglePos.y, w, h);
            string label = currentAI ? "Black AI" : "Black AI";
            bool newAI = GUI.Toggle(aiRect, currentAI, label);

            if (gameController != null && newAI != currentAI)
            {
                gameController.BlackIsAI = newAI;

                // Optional quality-of-life: if you turn AI ON while it's already Black's turn,
                // kick the AI immediately so you don't have to end turn manually.
                if (newAI && !gameController.WhiteTurn && !gameController.IsInShopPhase)
                {
                    // Starts GameController.DoAIMove() coroutine by name.
                    gameController.StartCoroutine("DoAIMove");
                }
            }

            if (gameController == null)
            {
                // Tiny hint if you forget to wire the reference
                GUI.Label(new Rect(aiRect.x + w + 6, aiRect.y, 180f, h), "<- assign GameController");
            }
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
