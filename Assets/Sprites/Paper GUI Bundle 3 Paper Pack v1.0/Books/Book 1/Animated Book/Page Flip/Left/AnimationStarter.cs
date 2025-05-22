using UnityEngine;

public class AnimationStarter : MonoBehaviour
{
    [Tooltip("Drag PlayerSprite's Animator here")]
    public Animator targetAnimator;

    // Hook this to your button
    public void PlayAnimation()
    {
        if (targetAnimator != null)
            targetAnimator.SetTrigger("PlayAnim");
    }
}
