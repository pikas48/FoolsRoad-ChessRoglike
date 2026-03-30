using UnityEngine;

[RequireComponent(typeof(Animator))]
public class Cat : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 1.2f;
    public float leftBound = -8f;
    public float rightBound = 8f;

    [Header("Behavior Timing")]
    public float minStateDuration = 2f;
    public float maxStateDuration = 6f;

    private enum CatState { Still, Walk, Sleep, Lick }

    private CatState currentState;
    private Animator animator;
    private float stateTimer;
    private int moveDirection; // -1 or 1

    private static readonly int AnimStill = Animator.StringToHash("CatStill");
    private static readonly int AnimWalk  = Animator.StringToHash("CatWalk");
    private static readonly int AnimSleep = Animator.StringToHash("CatSleep");
    private static readonly int AnimIdle  = Animator.StringToHash("CatIdle");

    void Start()
    {
        animator = GetComponent<Animator>();
        PickNewState();
    }

    void Update()
    {
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
            PickNewState();

        if (currentState == CatState.Walk)
        {
            float newX = transform.position.x + moveDirection * moveSpeed * Time.deltaTime;

            // Bounce off bounds
            if (newX <= leftBound || newX >= rightBound)
            {
                moveDirection *= -1;
                newX = Mathf.Clamp(newX, leftBound, rightBound);
            }

            transform.position = new Vector3(newX, transform.position.y, transform.position.z);
            SetFacing(moveDirection);
        }
    }

    void PickNewState()
    {
        // Sleep is rare and only chosen when currently still/licking
        CatState[] options;
        if (currentState == CatState.Sleep)
            options = new[] { CatState.Still, CatState.Walk, CatState.Lick };
        else
            options = new[] { CatState.Still, CatState.Walk, CatState.Walk, CatState.Lick, CatState.Sleep };

        currentState = options[Random.Range(0, options.Length)];
        stateTimer = Random.Range(minStateDuration, maxStateDuration);

        // Sleep lasts longer
        if (currentState == CatState.Sleep)
            stateTimer *= 3f;

        if (currentState == CatState.Walk)
            moveDirection = Random.value < 0.5f ? -1 : 1;

        PlayAnimation();
    }

    void PlayAnimation()
    {
        // Reset all triggers first
        animator.ResetTrigger(AnimStill);
        animator.ResetTrigger(AnimWalk);
        animator.ResetTrigger(AnimSleep);
        animator.ResetTrigger(AnimIdle);

        switch (currentState)
        {
            case CatState.Still: animator.SetTrigger(AnimStill); break;
            case CatState.Walk:  animator.SetTrigger(AnimWalk);  break;
            case CatState.Sleep: animator.SetTrigger(AnimSleep); break;
            case CatState.Lick:  animator.SetTrigger(AnimIdle);  break;
        }
    }

    void SetFacing(int dir)
    {
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * dir;
        transform.localScale = s;
    }
}
