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
