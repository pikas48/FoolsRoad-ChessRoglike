using System.Collections;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    /// <summary>
    /// True once the current battle has completed.
    /// </summary>
    public bool IsBattleOver { get; private set; }

    /// <summary>
    /// Call this to kick off your battle logic.
    /// </summary>
    public void StartBattle()
    {
        // Reset flag
        IsBattleOver = false;

        // (Optional) enable your battle UI / systems here
        // battleUI.SetActive(true);

        // Simulate battle via coroutine
        StartCoroutine(MockBattleRoutine());
    }

    private IEnumerator MockBattleRoutine()
    {
        // Replace this with your actual battle sequence.
        // Here it's just a 3-second placeholder delay.
        yield return new WaitForSeconds(5f);

        // Mark battle as done
        IsBattleOver = true;

        // (Optional) tear down your battle UI / systems here
        // battleUI.SetActive(false);
    }
}
