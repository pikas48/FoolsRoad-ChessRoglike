using System.Collections;
using UnityEngine;
using Cinemachine;

public class BookSequenceController : MonoBehaviour
{
    [Header("Animation")]
    public Animator bookAnimator;    // drag your book's Animator here
    [Header("Cameras")]
    public CinemachineVirtualCamera IdleCam;
    public CinemachineVirtualCamera TopCam;
    public CinemachineVirtualCamera BattleCam;
    public CinemachineVirtualCamera BottomCam;
    [Header("Battle")]
    public BattleManager battleManager; // your battle logic entrypoint

    // Called by your Play button
    public void StartSequence()
    {
        // 1) fire the page-flip
        bookAnimator.SetTrigger("PlayAnim");
        // 2) begin coroutine to wait for animation→battle→camera switch
        StartCoroutine(SequenceCoroutine());
    }

    private IEnumerator SequenceCoroutine()
    {
        // 1. Wait until the PlayAnim clip finishes
        //    (assumes it's on Layer 0 and named "PageFlip" in your Animator)
        while (true)
        {
            var state = bookAnimator.GetCurrentAnimatorStateInfo(0);
            if (state.IsName("PageFlip") && state.normalizedTime >= 1f)
                break;
            yield return null;
        }

        // 2. Switch to the battle camera
        ActivateCam(BattleCam);

        // 3. Kick off your battle logic
        battleManager.StartBattle();

        // 4. Wait until battleManager signals end
        yield return new WaitUntil(() => battleManager.IsBattleOver);

        // 5. Switch to the below-book view
        ActivateCam(BottomCam);
    }

    private void ActivateCam(CinemachineVirtualCamera cam)
    {
        // set all to low priority, then this one high
        IdleCam.Priority = 0;
        TopCam.Priority = 0;
        BattleCam.Priority = 0;
        BottomCam.Priority = 0;
        cam.Priority = 10;
    }
}
