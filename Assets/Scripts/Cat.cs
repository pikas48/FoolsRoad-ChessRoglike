using UnityEngine;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class Cat : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 1.2f;
    public float leftBound = -8f;
    public float rightBound = 8f;

    [Header("Behavior Timing")]
    public float minStateDuration = 2f;
    public float maxStateDuration = 6f;

    [Header("References")]
    public GameController gameController;

    [Header("Interaction")]
    [Tooltip("Scale multiplier while hovering over the cat")]
    public float hoverScaleMultiplier = 1.08f;
    [Tooltip("How many pets before the cat gets angry")]
    public int angerThreshold = 5;
    [Tooltip("Time window (seconds) in which pets count toward anger")]
    public float angerWindow = 4f;
    [Tooltip("How long the angry state lasts")]
    public float angerDuration = 3f;
    [Tooltip("Minimum time between registered pets")]
    public float petCooldown = 0.3f;
    [Tooltip("Speed (units/s) used for phase-change repositioning")]
    public float repositionSpeed = 8f;

    [Header("Sleep")]
    [Tooltip("How many units to shift the cat downward during the sleep animation (positive = lower)")]
    public float sleepYOffset = 0f;

    [Header("Hold Offset")]
    [Tooltip("X offset of cat relative to mouse while held")]
    public float holdOffsetX = 0f;
    [Tooltip("Y offset of cat relative to mouse while held")]
    public float holdOffsetY = 0f;

    [Header("Sprites")]
    [Tooltip("Sprite shown while moving upward during a throw (rotates)")]
    public Sprite risingSprite;
    [Tooltip("Sprite shown while falling downward during a throw")]
    public Sprite fallingSprite;
    [Tooltip("Degrees per second the cat spins while rising")]
    public float riseRotationSpeed = 360f;

    [Header("Throw Physics")]
    [Tooltip("Downward acceleration while airborne")]
    public float throwGravity = 25f;
    [Tooltip("Energy kept on each wall/ground bounce (0 = no bounce, 1 = perfect)")]
    public float bounceDamping = 0.45f;
    [Tooltip("Vertical speed below which bouncing stops")]
    public float minBounceVelocity = 2f;
    [Tooltip("Maximum launch speed on release")]
    public float maxThrowSpeed = 20f;

    private enum CatState { Still, Walk, Sleep, Lick, Held, Pet, Angry }

    private CatState currentState;
    private Animator animator;
    private float stateTimer;
    private int moveDirection = 1;

    // Components
    private SpriteRenderer spriteRenderer;

    // Scale / hover
    private Vector3 baseScale;
    private int facingDir = 1;
    private bool isHovered;

    // Dragging / throw
    private bool isHeld;
    private bool isThrown;
    private Vector3 dragOffset;
    private Vector2 throwVelocity;
    private Vector2 dragMouseVelocity;
    private Vector2 lastDragMousePos;
    private float posZ;

    // Repositioning between phases
    private bool isRepositioning;
    private bool lastShopPhase;

    // Petting / anger
    private int petCount;
    private float petWindowTimer;
    private float petCooldownTimer;
    private bool isAngry;
    private float angryTimer;

    private static readonly int AnimStill = Animator.StringToHash("CatStill");
    private static readonly int AnimWalk  = Animator.StringToHash("CatWalk");
    private static readonly int AnimSleep = Animator.StringToHash("CatSleep");
    private static readonly int AnimIdle  = Animator.StringToHash("CatIdle");
    private static readonly int AnimPet   = Animator.StringToHash("CatPet");
    private static readonly int AnimAngry = Animator.StringToHash("CatAngry");
    private static readonly int AnimHeld  = Animator.StringToHash("CatHeld");

    void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        baseScale = new Vector3(Mathf.Abs(transform.localScale.x),
                                transform.localScale.y,
                                transform.localScale.z);
        facingDir = transform.localScale.x >= 0 ? 1 : -1;
        posZ = transform.position.z;
        lastShopPhase = gameController != null && gameController.IsInShopPhase;

        Vector3 startPos = transform.position;
        startPos.y = GroundY;
        transform.position = startPos;

        PickNewState();
    }

    void Update()
    {
        // Pet timers always count down
        if (petCooldownTimer > 0f)
            petCooldownTimer -= Time.deltaTime;

        if (petCount > 0)
        {
            petWindowTimer -= Time.deltaTime;
            if (petWindowTimer <= 0f)
                petCount = 0;
        }

        // Phase change → slide to -12.2 when entering shop
        // (shop → battle is handled explicitly via ShowAtBattleY)
        bool shopPhase = gameController != null && gameController.IsInShopPhase;
        if (shopPhase != lastShopPhase)
        {
            lastShopPhase = shopPhase;
            if (shopPhase)
                isRepositioning = true;
        }

        // Angry blocks everything
        if (isAngry)
        {
            angryTimer -= Time.deltaTime;
            if (angryTimer <= 0f)
                EndAngry();
            return;
        }

        // Held: follow mouse and track drag velocity
        if (isHeld)
        {
            Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mouseWorld.z = posZ;
            transform.position = mouseWorld + dragOffset;

            Vector2 rawVel = Time.deltaTime > 0f
                ? ((Vector2)mouseWorld - lastDragMousePos) / Time.deltaTime
                : Vector2.zero;
            dragMouseVelocity = Vector2.Lerp(dragMouseVelocity, rawVel, 0.35f);
            lastDragMousePos = mouseWorld;
            return;
        }

        // Thrown: full physics simulation
        if (isThrown)
        {
            throwVelocity.y -= throwGravity * Time.deltaTime;

            Vector3 pos = transform.position;
            pos.x += throwVelocity.x * Time.deltaTime;
            pos.y += throwVelocity.y * Time.deltaTime;

            // Wall bounce
            if (pos.x < leftBound)
            {
                pos.x = leftBound;
                throwVelocity.x = Mathf.Abs(throwVelocity.x) * bounceDamping;
            }
            else if (pos.x > rightBound)
            {
                pos.x = rightBound;
                throwVelocity.x = -Mathf.Abs(throwVelocity.x) * bounceDamping;
            }

            // Ground
            if (pos.y <= GroundY)
            {
                pos.y = GroundY;

                if (Mathf.Abs(throwVelocity.y) < minBounceVelocity)
                {
                    throwVelocity = Vector2.zero;
                    isThrown = false;
                    ExitFallingSprite();
                    RegisterPet();
                }
                else
                {
                    throwVelocity.y = Mathf.Abs(throwVelocity.y) * bounceDamping;
                    throwVelocity.x *= bounceDamping;
                }
            }

            transform.position = pos;

            // Sprite and rotation based on vertical direction
            if (throwVelocity.y > 0)
            {
                if (risingSprite != null) spriteRenderer.sprite = risingSprite;
                transform.Rotate(0f, 0f, riseRotationSpeed * Time.deltaTime);
            }
            else
            {
                if (fallingSprite != null) spriteRenderer.sprite = fallingSprite;
                Vector3 euler = transform.eulerAngles;
                euler.z = 0f;
                transform.eulerAngles = euler;
            }

            if (Mathf.Abs(throwVelocity.x) > 0.1f)
                SetFacing(throwVelocity.x > 0 ? 1 : -1);

            return;
        }

        // Normal behavior
        // Smoothly reposition y on phase change (walk/idle continue uninterrupted)
        if (isRepositioning)
        {
            Vector3 pos = transform.position;
            pos.y = Mathf.MoveTowards(pos.y, GroundY, repositionSpeed * Time.deltaTime);
            transform.position = pos;
            if (Mathf.Approximately(pos.y, GroundY))
                isRepositioning = false;
        }

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
            PickNewState();

        if (currentState == CatState.Walk)
        {
            float newX = transform.position.x + moveDirection * moveSpeed * Time.deltaTime;
            if (newX <= leftBound || newX >= rightBound)
            {
                moveDirection *= -1;
                newX = Mathf.Clamp(newX, leftBound, rightBound);
            }
            transform.position = new Vector3(newX, transform.position.y, posZ);
            SetFacing(moveDirection);
        }
    }

    // ── Hover ─────────────────────────────────────────────────────────────────

    void OnMouseEnter()
    {
        if (isAngry) return;
        isHovered = true;
        ApplyScale();
    }

    void OnMouseExit()
    {
        isHovered = false;
        if (!isHeld)
            ApplyScale();
    }

    // ── Drag / throw ──────────────────────────────────────────────────────────

    void OnMouseDown()
    {
        if (isAngry) return;

        isThrown = false;
        ExitFallingSprite();
        isHeld = true;
        dragMouseVelocity = Vector2.zero;

        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = posZ;
        lastDragMousePos = mouseWorld;
        dragOffset = new Vector3(holdOffsetX, holdOffsetY, 0f);

        currentState = CatState.Held;
        PlayAnimation();
    }

    void OnMouseUp()
    {
        if (!isHeld) return;
        isHeld = false;
        isHovered = false;

        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, leftBound, rightBound);
        transform.position = pos;
        ApplyScale();

        throwVelocity = Vector2.ClampMagnitude(dragMouseVelocity, maxThrowSpeed);
        isThrown = true;
        dragMouseVelocity = Vector2.zero;
        EnterFallingSprite();
    }

    // ── Petting / anger ───────────────────────────────────────────────────────

    void RegisterPet()
    {
        if (isAngry) return;

        if (petCooldownTimer > 0f)
        {
            currentState = CatState.Still;
            stateTimer = Random.Range(minStateDuration, maxStateDuration);
            PlayAnimation();
            return;
        }

        petCount++;
        petCooldownTimer = petCooldown;

        if (petCount == 1)
            petWindowTimer = angerWindow;

        if (petCount >= angerThreshold)
        {
            TriggerAngry();
            return;
        }

        currentState = CatState.Pet;
        stateTimer = 1.2f;
        PlayAnimation();
    }

    void TriggerAngry()
    {
        isAngry = true;
        isHeld   = false;
        isThrown = false;
        ExitFallingSprite();
        petCount = 0;
        angryTimer = angerDuration;
        currentState = CatState.Angry;
        ApplyScale();
        PlayAnimation();
    }

    void EndAngry()
    {
        isAngry = false;
        PickNewState();
    }

    // ── State machine ─────────────────────────────────────────────────────────

    void PickNewState()
    {
        CatState[] options;
        if (currentState == CatState.Sleep)
            options = new[] { CatState.Still, CatState.Walk, CatState.Lick };
        else
            options = new[] { CatState.Still, CatState.Walk, CatState.Walk, CatState.Lick, CatState.Sleep };

        currentState = options[Random.Range(0, options.Length)];
        stateTimer = Random.Range(minStateDuration, maxStateDuration);

        if (currentState == CatState.Sleep)
            stateTimer *= 3f;

        if (currentState == CatState.Walk)
            moveDirection = Random.value < 0.5f ? -1 : 1;

        isRepositioning = true;
        PlayAnimation();
    }

    void PlayAnimation()
    {
        animator.ResetTrigger(AnimStill);
        animator.ResetTrigger(AnimWalk);
        animator.ResetTrigger(AnimSleep);
        animator.ResetTrigger(AnimIdle);
        animator.ResetTrigger(AnimPet);
        animator.ResetTrigger(AnimAngry);
        animator.ResetTrigger(AnimHeld);

        switch (currentState)
        {
            case CatState.Still:  animator.SetTrigger(AnimStill);  break;
            case CatState.Walk:   animator.SetTrigger(AnimWalk);   break;
            case CatState.Sleep:  animator.SetTrigger(AnimSleep);  break;
            case CatState.Lick:   animator.SetTrigger(AnimIdle);   break;
            case CatState.Pet:    animator.SetTrigger(AnimPet);    break;
            case CatState.Angry:  animator.SetTrigger(AnimAngry);  break;
            case CatState.Held:   animator.SetTrigger(AnimHeld);   break;
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    float GroundY
    {
        get
        {
            float baseY = (gameController != null && gameController.IsInShopPhase) ? -12.2f : -5.45f;
            return baseY - (currentState == CatState.Sleep ? sleepYOffset : 0f);
        }
    }

    void EnterFallingSprite()
    {
        if (risingSprite == null && fallingSprite == null) return;
        if (animator != null) animator.enabled = false;
    }

    void ExitFallingSprite()
    {
        if (risingSprite == null && fallingSprite == null) return;
        Vector3 euler = transform.eulerAngles;
        euler.z = 0f;
        transform.eulerAngles = euler;
        if (animator != null) animator.enabled = true;
    }

    void ApplyScale()
    {
        float mult = isHovered ? hoverScaleMultiplier : 1f;
        transform.localScale = new Vector3(
            baseScale.x * facingDir * mult,
            baseScale.y * mult,
            baseScale.z
        );
    }

    void SetFacing(int dir)
    {
        facingDir = dir;
        ApplyScale();
    }

    // ── Phase transition hooks (called by OpeningSequenceController) ──────────

    public void HideForTransition()
    {
        isThrown = false;
        ExitFallingSprite();
        isRepositioning = false;
        gameObject.SetActive(false);
    }

    public void ShowAtBattleY()
    {
        isThrown = false;
        ExitFallingSprite();
        throwVelocity = Vector2.zero;
        isRepositioning = false;
        Vector3 pos = transform.position;
        pos.y = -5.45f;
        transform.position = pos;
        lastShopPhase = false;
        gameObject.SetActive(true);
        PickNewState();
    }
}
