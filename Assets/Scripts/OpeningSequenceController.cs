using UnityEngine;
using UnityEngine.UI;
using Cinemachine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System;
public class OpeningSequenceController : MonoBehaviour
{
    #region Inspector Fields
    [Header("Dev Fast Timings")]
    [SerializeField] private bool useDevFastTimings = false;
    [SerializeField] private float devFastTimingSeconds = 0.2f;

    [Header("Initial Fade-In")]
    public Image fadeOverlay; // UI image for fade effect
    public float fadeInDuration = 3f; // Duration of fade-in

    [Header("Animation & Timing")]
    public Animator bookAnimator; // Animator for book flipping
    public float pageFlipDuration = 0.3f; // Duration of page flip animation
    public float camBlendDuration = 2f; // Camera blend duration

    [Header("Roadmap Display")]
    public float roadmapDisplayTime = 2.3f; // How long roadmap is shown (middle chapters)
    public float roadmapDisplayTimeLong = 4f; // How long roadmap is shown (first & last chapter of each act)
    public TextMeshProUGUI roadmapText; // Roadmap text UI
    public GameObject roadMapObject; // Roadmap UI object

    [Header("Roadmap - Acts")]
    [SerializeField] private GameObject act1Object;
    [SerializeField] private TMP_Text act1Text;
    [SerializeField] private GameObject act2Object;
    [SerializeField] private TMP_Text act2Text;
    [SerializeField] private GameObject act3Object;
    [SerializeField] private TMP_Text act3Text;
    [SerializeField] private GameObject act4Object;
    [SerializeField] private TMP_Text act4Text;
    [SerializeField] private GameObject act5Object;
    [SerializeField] private TMP_Text act5Text;
    [SerializeField] private GameObject act6Object;
    [SerializeField] private TMP_Text act6Text;


    [Header("Cameras")]
    public CinemachineVirtualCamera idleCam; // Idle camera
    public CinemachineVirtualCamera battleCam; // Battle camera
    public CinemachineVirtualCamera bottomCam; // Bottom camera
    public CinemachineVirtualCamera selectClassCam; // Class selection camera

    [Header("Class Selection")]
    public GameObject chooseText; // "Choose your class" text
    public GameObject[] classButtons; // Array of class selection buttons

    [Header("UI Buttons")]
    public Button startButton; // "Play" button
    public Button gotoshopButton; // Shop button
    public Button nextBattleButton; // Next Battle button
    public TooltipUI tooltipUI; // Assign this in the Inspector
    public Button optionsButton;
    public Button achievementsButton;
    public Button quitButton;
    public Button continueButton;

    [Header("Battle Start")]
    public Button startBattleButton; // Start battle button
    public GameObject boardObject; // Board sprite object
    public Cat cat;

    [Header("Burn Anim")]
    public Animator fadeEffectAnimator; // Animator for fade effect
    public float fadeDuration = 1f; // Fade animation duration

    [Header("Stamp Effect")]
    public Animator stampAnimator; // Animator for stamp effect
    public GameObject stampSpriteObject; // Static stamp sprite  

    [Header("Rev Burn")]
    public Animator revburnAnimator; // Animator for stamp effect
    public GameObject revburnSpriteObject; // Static stamp sprite 
    public Animator revburn2Animator; // Animator for stamp effect
    public GameObject revburn2SpriteObject; // Static stamp sprite 

    [Header("GameController")]
    public GameController gameController; // Reference to GameController for loading scenes
    [Header("SimpleConfirmUI")]
    public SimpleConfirmUI SimpleConfirmUI; // Reference to SimpleConfirmUI for confirmation dialogs

    [Header("idk")]
    public GameObject title; // Title UI object
    public TextMeshProUGUI battleCountText; // Battle count display

    [Header("Class Loadouts")]
    public GameObject[] classLayouts;             // Drag Class0Layout, Class1Layout, etc.
    public GameObject whitePiecesRoot;            // Assign "White Pieces" object
    private int selectedClassIndex = 0;           // Stores current class choice 

    [Header("Menu Music")]
    public MainMenuMusicCrossfader menuMusic;
    public GameMusicDirector musicDirector;
    [Header("SFX - Transitions")]
    [SerializeField] private AudioClip[] goToShopTransitionClips;
    [Header("SFX - Page Flip")]
    [SerializeField] private AudioClip[] pageFlipClips;
    [Header("SFX - Start Battle")]
    [SerializeField] private AudioClip[] startBattleClips;

    private bool classSelectionLocked = false;
    private Coroutine classSelectFlow;
    #endregion

    public bool UseDevFastTimings
    {
        get => useDevFastTimings;
        set => useDevFastTimings = value;
    }

    public float DevFastTimingSeconds
    {
        get => devFastTimingSeconds;
        set => devFastTimingSeconds = value;
    }

    private float EffectiveTiming(float normalSeconds)
    {
        return useDevFastTimings ? Mathf.Max(0.01f, devFastTimingSeconds) : normalSeconds;
    }

    private float EffectiveFadeInDuration => EffectiveTiming(fadeInDuration);
    private float EffectivePageFlipDuration => EffectiveTiming(pageFlipDuration);
    private float EffectiveRoadmapDisplayTime => EffectiveTiming(roadmapDisplayTime);
    private float EffectiveRoadmapDisplayTimeLong => EffectiveTiming(roadmapDisplayTimeLong);
    private float EffectiveFadeDuration => EffectiveTiming(fadeDuration);
    private float EffectiveCamBlendDuration => EffectiveTiming(camBlendDuration);

    void Start()
    {
        UpdateBattleCountDisplay(); // Update battle count UI

        StartCoroutine(FadeIn()); // Start fade-in effect

        title.SetActive(true); // Show title

        // Add button listeners
        startButton.onClick.AddListener(OnStartClicked);
        gotoshopButton.onClick.AddListener(OnGoToShopClicked);
        nextBattleButton.onClick.AddListener(OnNextBattleClicked);
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueClicked);
            continueButton.gameObject.SetActive(SaveSystem.HasSave());
        }

        // Hide shop and next battle buttons initially
        gotoshopButton.gameObject.SetActive(false);
        nextBattleButton.gameObject.SetActive(false);

        // Setup battle start button
        startBattleButton.onClick.AddListener(OnStartBattleClicked);
        startBattleButton.gameObject.SetActive(false);

        boardObject.SetActive(false); // Hide board
        fadeEffectAnimator.gameObject.SetActive(false); // Hide fade effect

        ActivateCam(idleCam); // Set idle camera active
    }
    void Update()
    {
        
    }
    public void OnStartClicked()
    {
        if (GameMenuOverlay.InputLocked || AchievementsOverlayPaged.InputLocked) return;
        ProgressTracker.ResetBattleCount(); // Reset battle count
        ProgressTracker.Coins = 0;
        gameController.UpdateCoinUI();
        musicDirector?.ResetBattlePlaylistForNewRun();

        startButton.gameObject.SetActive(false); // Hide start button
        optionsButton.gameObject.SetActive(false); // Hide options button
        achievementsButton.gameObject.SetActive(false); // Hide achievements button
        quitButton.gameObject.SetActive(false); // Hide quit button
        continueButton.gameObject.SetActive(false); // Hide continue button

        bookAnimator.SetTrigger("Flip"); // Play book flip animation
        PlayPageFlipSfx();

        title.SetActive(false); // Hide title
        Destroy(title, 0.2f); // Destroy title after short delay

        StartCoroutine(AfterFlip()); // Continue after flip 
    }
    public void OnClassSelected(int index)
    {
        ProgressTracker.ResetBattleCount();
        if (classSelectionLocked) return; // already picked, ignore spam
        classSelectionLocked = true;
        foreach (var go in classButtons)
        {
            if (!go) continue;
            var b = go.GetComponent<Button>();
            if (b) b.interactable = false;
        }
        if (GameMenuOverlay.InputLocked || AchievementsOverlayPaged.InputLocked) return;
        if (!ProgressTracker.IsClassUnlocked(index))
        {
            DLog.EditorAndDev("[Unlocks] Class is locked.");
            return;
        }
        selectedClassIndex = index;
        DLog.EditorAndDev("Class selected: " + index); // Log selected class

        // Clear current white pieces
        foreach (Transform child in whitePiecesRoot.transform)
            Destroy(child.gameObject);

        // Load selected class layout
        if (selectedClassIndex >= 0 && selectedClassIndex < classLayouts.Length)
        {
            Transform template = classLayouts[selectedClassIndex].transform;

            foreach (Transform piece in template)
            {
                GameObject clone = Instantiate(piece.gameObject, whitePiecesRoot.transform);
                clone.SetActive(true);
            }
        }
        else
        {
            DLog.EditorAndDev("Invalid class index: " + selectedClassIndex);
        }
        gameController.SyncEngineNow();

        ActivateCam(idleCam); // Switch to idle camera
        roadMapObject.SetActive(true); // Show roadmap
        HighlightRoadmapRow(); // Highlight current roadmap row

        GameObject clicked = EventSystem.current.currentSelectedGameObject; // Get clicked button
        Vector3 buttonPos = clicked.transform.position; // Get button position

        // Offset for stamp animation
        Vector3 animPos = buttonPos;
        animPos.x -= 2f;
        animPos.y -= 2f;

        stampAnimator.transform.position = animPos; // Move stamp animator

        stampAnimator.gameObject.SetActive(true); // Show stamp animator
        stampAnimator.SetTrigger("Stamp"); // Play stamp animation
        
        if (classSelectFlow != null) StopCoroutine(classSelectFlow);
        classSelectFlow = StartCoroutine(StampAndContinue(buttonPos));

        menuMusic?.FadeOutAndStop();

    }
    public void OnStartBattleClicked()
    {
        if (GameMenuOverlay.InputLocked || AchievementsOverlayPaged.InputLocked) return;
        cat?.ShowAtBattleY();
        GameController gc = FindObjectOfType<GameController>();
        if (gc != null) gc.SyncVariantAfterClassSelection();

        gameController.SaveCurrentWhiteLayout(ProgressTracker.BattleCount);

        boardObject.SetActive(true); // Show board first so pieces are activeInHierarchy for the snapshot
        gameController.InitializeRandomSetup();

        startBattleButton.interactable = false; // Disable start battle button
        startBattleButton.gameObject.SetActive(false); // Hide start battle button
        PlayStartBattleSfx();
        fadeEffectAnimator.gameObject.SetActive(true); // Show fade effect
        fadeEffectAnimator.SetTrigger("Fade"); // Play fade animation
        StartCoroutine(DisableFadeAfter()); // Hide fade effect after animation
        musicDirector?.StartBattleFromBeginning();
    }
    public void OnGoToShopClicked()//GO TO SHOP = WIN
    {
        if (GameMenuOverlay.InputLocked || AchievementsOverlayPaged.InputLocked) return;
        gameController.IsInShopPhase = true;
        gameController.ClearMoveHighlights();

        gameController.LoadWhiteLayout(ProgressTracker.BattleCount);
        gameController.GoToShop(); // Load shop scene

        gotoshopButton.interactable = false; // Disable battle button
        startBattleButton.interactable = false; // Disable start battle button

        fadeEffectAnimator.gameObject.SetActive(false); // Hide fade effect

        nextBattleButton.interactable = true; // Enable back button
        nextBattleButton.gameObject.SetActive(true); // Show back button

        PlayGoToShopTransitionSfx();
        ActivateCam(bottomCam); // Switch to bottom camera
        StartCoroutine(DeactivateAfterBlend(gotoshopButton.gameObject)); // Hide battle button after blend

        tooltipUI.HideTooltip(); // Hide tooltip if visible
        musicDirector?.EnterShopFromBattle();

    }
    public void OnNextBattleClicked()
    {
        if (GameMenuOverlay.InputLocked || AchievementsOverlayPaged.InputLocked) return;
        cat?.HideForTransition();
        
        SimpleConfirmUI.Hide();
        gameController.ClearUpgradeSelectionHighlight(); // Clear upgrade selection highlights
        gameController.ClearUpgradeSlotHighlight();
        gameController.IsInShopPhase = false;
        gameController.HideUpgradeTooltip(); // Hide upgrade tooltip
        gameController.ResetCommandPointsToBase();
        gameController.ResetPerBattlePieceTrackers();
        gameController.UpdateCoinUI();
        ProgressTracker.IncrementBattle();
        if (ProgressTracker.BattleCount >= 20) ProgressTracker.UnlockClass(5);
        UpdateBattleCountDisplay();
        gameController.SaveCurrentWhiteLayout(ProgressTracker.BattleCount);   // Save new layout        

        StartCoroutine(DelayedHideUI(0.7f));

        ActivateCam(idleCam); // Switch to idle camera

        StartCoroutine(BackToFlip()); // Continue after blend
        HighlightRoadmapRow(); // Highlight roadmap
        roadMapObject.SetActive(true); // Show roadmap

        StartCoroutine(DelayedLoadLayout());
        musicDirector?.LeaveShopToNextBattle();

    }
    public void OnContinueClicked()
    {
        if (GameMenuOverlay.InputLocked || AchievementsOverlayPaged.InputLocked) return;

        if (!SaveSystem.HasSave())
        {
            DLog.EditorAndDev("[Continue] No save file found.");
            return;
        }
        musicDirector?.ResetBattlePlaylistForNewRun();
        startButton.gameObject.SetActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(false);
        optionsButton.gameObject.SetActive(false);
        achievementsButton.gameObject.SetActive(false);
        quitButton.gameObject.SetActive(false);

        if (title != null)
        {
            title.SetActive(false);
            Destroy(title, 0.2f);
        }
        boardObject.SetActive(true); 
        gameController.IsInShopPhase = true;

        gameController.GoToShop();

        // Make sure bottom camera is active
        ActivateCam(bottomCam);

        // Load saved progress, layout and shop state
        SaveSystem.LoadGame(gameController);

        // Update UI labels (battle count & coins) with loaded values
        UpdateBattleCountDisplay();
        gameController.UpdateCoinUI();

        nextBattleButton.gameObject.SetActive(true);
        nextBattleButton.interactable = true;

        // Buttons specific to battle are hidden in shop
        gotoshopButton.gameObject.SetActive(false);
        startBattleButton.gameObject.SetActive(false);

        DLog.EditorAndDev("[Continue] Loaded game and moved to shop.");

        menuMusic?.FadeOutAndStop();
        musicDirector?.StartShopFromContinue();


    }
    private IEnumerator DelayedLoadLayout()
    {
        yield return new WaitForSeconds(EffectiveTiming(0.5f));
        gameController.LoadWhiteLayout(ProgressTracker.BattleCount);
    }
    IEnumerator DelayedHideUI(float delay)
    {
        yield return new WaitForSeconds(EffectiveTiming(delay));
        nextBattleButton.interactable = false;
        nextBattleButton.gameObject.SetActive(false);
        startBattleButton.gameObject.SetActive(false);
        revburnAnimator.gameObject.SetActive(true);
        revburnAnimator.SetTrigger("reverseBurn");
        yield return new WaitForSeconds(EffectiveTiming(0.5f));
        boardObject.SetActive(false);
        revburnAnimator.gameObject.SetActive(false);
        gameController.ExitShop();
    }
    public void BackToMenu()
    {
        ProgressTracker.ResetBattleCount();
        ProgressTracker.Coins = 0;
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }
    [SerializeField] private Transform classSelectRoot;
    [SerializeField] private Transform buttonsParent;
    IEnumerator AfterFlip()
    {
        classSelectionLocked = false;
        yield return new WaitForSeconds(EffectivePageFlipDuration);
        ActivateCam(selectClassCam);
        chooseText.SetActive(true);

        // Resolve parents
        Transform root = classSelectRoot != null ? classSelectRoot : chooseText != null ? chooseText.transform : null;
        Transform btns = buttonsParent != null ? buttonsParent : (root != null ? root.Find("buttons") : null);

        if (btns == null)
        {
            yield break;
        }

        int classIndex = 0;
        for (int i = 0; i < btns.childCount; i++)
        {
            var child = btns.GetChild(i);
            var btn = child.GetComponent<Button>();
            if (btn == null) continue;

            var go = child.gameObject;
            go.SetActive(true);

            bool unlocked = ProgressTracker.IsClassUnlocked(classIndex);

            var lockChild = child.Find("LockOverlay");
            if (lockChild) lockChild.gameObject.SetActive(!unlocked);

            // Toggle interactable
            btn.interactable = unlocked;

            classIndex++;
        }
    }
    IEnumerator AfterSecondFlip()
    { 
        yield return new WaitForSeconds(EffectivePageFlipDuration); // Wait for flip animation
        ActivateCam(battleCam); // Switch to battle camera
        StartCoroutine(ShowAfterBlend(gotoshopButton.gameObject)); // Show battle button after blend
        StartCoroutine(ShowAfterBlend(startBattleButton.gameObject)); // Show start battle button after blend        
    }
    float GetRoadmapDisplayTime()
    {
        int pos = ProgressTracker.BattleCount % 5; // 0 = first, 4 = last of act
        return (pos == 0 || pos == 4) ? EffectiveRoadmapDisplayTimeLong : EffectiveRoadmapDisplayTime;
    }
    IEnumerator BackToFlip()
    {
        yield return new WaitForSeconds(GetRoadmapDisplayTime()); // Wait for roadmap display
        revburn2Animator.gameObject.SetActive(true);
        revburn2Animator.SetTrigger("reverseBurn2");
        yield return new WaitForSeconds(EffectiveTiming(0.5f));
        revburn2Animator.gameObject.SetActive(false);
        roadMapObject.SetActive(false); // Hide roadmap

        bookAnimator.SetTrigger("Flip"); // Play book flip animation
        PlayPageFlipSfx();

        StartCoroutine(AfterSecondFlip()); // Continue after flip
    }
    IEnumerator StampAndContinue(Vector3 position)
    {
        gameController.SyncEngineNow();
        yield return new WaitForSeconds(EffectiveTiming(0.3f)); // Wait for stamp animation

        stampSpriteObject.transform.position = position; // Move static stamp
        stampSpriteObject.SetActive(true); // Show static stamp

        StartCoroutine(FlipToBattle()); // Continue to battle
    }
    public IEnumerator FlipToBattle()
    {
        gameController.SyncEngineNow();
        stampAnimator.gameObject.SetActive(false); // Hide stamp animator

        yield return new WaitForSeconds(GetRoadmapDisplayTime()); // Wait for roadmap display
        bookAnimator.SetTrigger("Flip"); // Play book flip animation
        PlayPageFlipSfx();

        roadMapObject.SetActive(false); // Hide roadmap
        stampSpriteObject.SetActive(false); // Hide static stamp

        chooseText.SetActive(false); // Hide choose text
        foreach (var btn in classButtons)
            btn.SetActive(false); // Hide class buttons

        yield return new WaitForSeconds(EffectivePageFlipDuration); // Wait for flip animation

        ActivateCam(battleCam); // Switch to battle camera

        StartCoroutine(ShowAfterBlend(gotoshopButton.gameObject)); // Show battle button after blend
        StartCoroutine(ShowAfterBlend(startBattleButton.gameObject)); // Show start battle button after blend
    }
    IEnumerator DisableFadeAfter()
    {
        yield return new WaitForSeconds(EffectiveFadeDuration); // Wait for fade animation
        fadeEffectAnimator.gameObject.SetActive(false); // Hide fade effect
    }
    IEnumerator DeactivateAfterBlend(GameObject go)
    {
        yield return new WaitForSeconds(EffectiveCamBlendDuration); // Wait for blend
        go.SetActive(false); // Hide object
    }
    IEnumerator ShowAfterBlend(GameObject go)
    {
        yield return new WaitForSeconds(EffectiveCamBlendDuration); // Wait for blend
        go.SetActive(true); // Show object
        var btn = go.GetComponent<Button>();
        if (btn != null) btn.interactable = true; // Enable button if present
    }
    void ActivateCam(CinemachineVirtualCamera cam)
    {
        // Reset all camera priorities
        idleCam.Priority = battleCam.Priority = bottomCam.Priority = 0;
        cam.Priority = 10; // Set selected camera as active
    }
    IEnumerator FadeIn()
    {
        Color color = fadeOverlay.color; // Get overlay color
        color.a = 1f; // Set alpha to fully opaque
        fadeOverlay.color = color; // Apply color

        float fadeDurationSeconds = EffectiveFadeInDuration;
        float t = 0f;
        while (t < fadeDurationSeconds)
        {
            t += Time.deltaTime; // Increment time
            color.a = Mathf.Lerp(1f, 0f, t / fadeDurationSeconds); // Fade alpha
            fadeOverlay.color = color; // Apply color
            yield return null; // Wait for next frame
        }

        color.a = 0f; // Set alpha to transparent
        fadeOverlay.color = color; // Apply color
        fadeOverlay.gameObject.SetActive(false); // Hide overlay
    }
    static readonly string Marker = "~";
    void HighlightRoadmapRow()
    {
        int bc = ProgressTracker.BattleCount; // 0-based

        // Decide which act this battle belongs to
        int targetAct = GetActIndex(bc); // 0=Act I, 1=Act II, 2=Act III

        // 1) Hard-disable EVERYTHING first
        SetActActive(act1Object, false);
        SetActActive(act2Object, false);
        SetActActive(act3Object, false);
        SetActActive(act4Object, false);
        SetActActive(act5Object, false);
        SetActActive(act6Object, false);

        // Force UI to settle this frame
        Canvas.ForceUpdateCanvases();

        // 2) Compute chapter line inside the chosen act
        // lines[0] is the "Act X," header; chapters start at index 1
        int lineIndex = (bc % 5) + 1;
        if (targetAct == 6 && bc >= 25) lineIndex = 5; // clamp if beyond designed range

        // 3) Enable only the target act and highlight
        GameObject obj;
        TMP_Text txt;
        switch (targetAct)
        {
            case 0: obj = act1Object; txt = act1Text; break;
            case 1: obj = act2Object; txt = act2Text; break;
            case 2: obj = act3Object; txt = act3Text; break;
            case 3: obj = act4Object; txt = act4Text; break;
            case 4: obj = act5Object; txt = act5Text; break;
            default: obj = act6Object; txt = act6Text; break;
        }

        SetActActive(obj, true);
        HighlightActText(txt, lineIndex);

        Canvas.ForceUpdateCanvases();
    }
    int GetActIndex(int bc)
    {
        // Act I (0–4), Act II (5–9), Act III (10–14), Act IV (15+)
        if (bc >= 25) return 5;
        if (bc >= 20) return 4;
        if (bc >= 15) return 3;   // Act IV for the rest of the game
        if (bc >= 10) return 2;
        if (bc >= 5) return 1;
        return 0;                 // Only Act I shows at 0–4
    }
    void SetActActive(GameObject go, bool active)
    {
        if (!go) return;
        if (go.activeSelf != active) go.SetActive(active);
    }
    void HighlightActText(TMP_Text text, int highlightLineIndex)
    {
        if (text == null) return;

        var lines = text.text.Split('\n');

        // Clear previous markers
        for (int i = 0; i < lines.Length; i++)
            lines[i] = lines[i].Replace(Marker, "");

        highlightLineIndex = Mathf.Clamp(highlightLineIndex, 1, lines.Length - 1);
        lines[highlightLineIndex] = $"{Marker}{lines[highlightLineIndex]}{Marker}";

        text.text = string.Join("\n", lines);
    }
    public void UpdateBattleCountDisplay()
    {
        if (battleCountText != null)
            battleCountText.text = $"Battle #{ProgressTracker.BattleCount}"; // Update battle count UI
    }
    public void BattleIncr()
    {
        ProgressTracker.IncrementBattle(); // Increment battle count
        UpdateBattleCountDisplay(); // Update UI
    }
    public void AddCoins10()
    {
        AddCoins(10);
    }
    public void AddCoins(int amount)
    {
        ProgressTracker.Coins += amount;
        gameController.UpdateCoinUI();
        DLog.EditorAndDev($"[Coins] +{amount} (total: {ProgressTracker.Coins})");
    }
    static string CleanName(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw;
        raw = raw.Replace("(Clone)", "").Trim();
        int idx = raw.IndexOf(" (");
        if (idx >= 0) raw = raw.Substring(0, idx).Trim();
        return raw;
    }
    public int FindClassIndexByKingName(string kingName)
    {
        string target = CleanName(kingName);
        for (int i = 0; i < classLayouts.Length; i++)
        {
            var t = classLayouts[i].transform;
            foreach (Transform child in t)
            {
                var n = CleanName(child.name);
                if (n.Contains("King")) // the layout’s king
                {
                    if (n == target) return i;
                    break;
                }
            }
        }
        return -1;
    }
    private void PlayGoToShopTransitionSfx()
    {
        if (goToShopTransitionClips == null || goToShopTransitionClips.Length == 0)
            return;

        int idx = UnityEngine.Random.Range(0, goToShopTransitionClips.Length);
        AudioClip clip = goToShopTransitionClips[idx];

        if (UIClickSfx.Instance != null)
        {
            var src = UIClickSfx.Instance.GetComponent<AudioSource>();
            if (src != null)
                src.PlayOneShot(clip);
        }
        else
        {
            AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position);
        }
    }
    private void PlayPageFlipSfx()
    {
        if (pageFlipClips == null || pageFlipClips.Length == 0)
            return;

        AudioClip clip = pageFlipClips[UnityEngine.Random.Range(0, pageFlipClips.Length)];
        UIClickSfx.Instance?.GetComponent<AudioSource>()?.PlayOneShot(clip);
    }
    private void PlayStartBattleSfx()
    {
        if (startBattleClips == null || startBattleClips.Length == 0)
            return;

        if (UIClickSfx.Instance != null)
        {
            var src = UIClickSfx.Instance.GetComponent<AudioSource>();
            if (src != null)
                foreach (var clip in startBattleClips)
                    if (clip != null) src.PlayOneShot(clip);
        }
    }
}
