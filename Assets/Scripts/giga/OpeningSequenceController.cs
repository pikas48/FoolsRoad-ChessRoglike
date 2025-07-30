using UnityEngine;
using UnityEngine.UI;
using Cinemachine;
using System.Collections;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;



public class OpeningSequenceController : MonoBehaviour
{
    #region
    [Header("Initial Fade-In")]
    public Image fadeOverlay;
    public float fadeInDuration = 3f;


    [Header("Animation & Timing")]
    public Animator bookAnimator;
    public float pageFlipDuration = 0.3f;    // match your clip length
    public float camBlendDuration = 2f;    // same as your CinemachineBrain blend

    [Header("Roadmap Display")]
    public float roadmapDisplayTime = 2.3f;  // Customize how long the roadmap is shown
    public TextMeshProUGUI roadmapText;


    [Header("Cameras")]
    public CinemachineVirtualCamera idleCam;
    public CinemachineVirtualCamera battleCam;
    public CinemachineVirtualCamera bottomCam;
    public CinemachineVirtualCamera selectClassCam;

    [Header("Class Selection")]
    public GameObject chooseText;
    public GameObject[] classButtons;

    [Header("UI Buttons")]
    public Button startButton;        // “Play”
    public Button battleButton;       // middle-page
    public Button backButton;         // bottom-page

    public GameObject roadMapObject;

    [Header("Battle Start")]
    public Button startBattleButton;       // your new StartBattleButton
    public GameObject boardObject;         // the “board” sprite you want to show
    public Animator fadeEffectAnimator;    // Animator on your fade-sprite GameObject
    public float fadeDuration = 1f;        // length of your fade animation

    [Header("Stamp Effect")]
    public Animator stampAnimator;          // Animator with stamp animation
    public GameObject stampSpriteObject;    // Static stamp sprite GameObject

    private int currentRoadmapIndex = 2;


    public GameObject title;

    #endregion
    void Start()
    {
        StartCoroutine(FadeIn());

        title.SetActive(true);
        // hook up listeners
        startButton.onClick.AddListener(OnStartClicked);
        battleButton.onClick.AddListener(OnBattleClicked);
        backButton.onClick.AddListener(OnBackClicked);

        // only Start is hidden at first
        battleButton.gameObject.SetActive(false);
        // keep Back always visible
        backButton.gameObject.SetActive(false);

        // Battle-start setup
        startBattleButton.onClick.AddListener(OnStartBattleClicked);
        startBattleButton.gameObject.SetActive(false);

        boardObject.SetActive(false);
        fadeEffectAnimator.gameObject.SetActive(false);

        ActivateCam(idleCam);
    }
    public void OnStartClicked()
    {
        startButton.gameObject.SetActive(false);
        bookAnimator.SetTrigger("Flip");

        title.SetActive(false);
        Destroy(title, 0.2f);

        StartCoroutine(AfterFlip());
    }
    IEnumerator AfterFlip()
    {
        yield return new WaitForSeconds(pageFlipDuration);
        // Show class selection instead
        ActivateCam(selectClassCam);
        chooseText.SetActive(true);
        foreach (var btn in classButtons)
            btn.SetActive(true);
    }
    IEnumerator AfterSecondFlip()
    {
        yield return new WaitForSeconds(pageFlipDuration);
        // Show class selection instead
        ActivateCam(battleCam);

        StartCoroutine(ShowAfterBlend(battleButton.gameObject));

        StartCoroutine(ShowAfterBlend(startBattleButton.gameObject));
    }
    public void OnClassSelected(int index)
    {        
        Debug.Log("Class selected: " + index);

        // Step 1: go to idle cam and show roadmap
        ActivateCam(idleCam);
        roadMapObject.SetActive(true);
        HighlightRoadmapRow();

        GameObject clicked = EventSystem.current.currentSelectedGameObject;
        Vector3 buttonPos = clicked.transform.position;

        // Offset animation only
        Vector3 animPos = buttonPos;
        animPos.x -= 2f;
        animPos.y -= 2f;

        stampAnimator.transform.position = animPos;

        stampAnimator.gameObject.SetActive(true);
        stampAnimator.SetTrigger("Stamp"); // Trigger your stamp animation

        // Step 2: play flip animation and then switch to battle cam
        StartCoroutine(StampAndContinue(buttonPos));
    }
    public void OnBackClicked()
    {
        backButton.interactable = false;
        backButton.gameObject.SetActive(false);
        startBattleButton.gameObject.SetActive(false);
        boardObject.SetActive(false);
        // blend back to IdleCam
        ActivateCam(idleCam);
        // after blend, flip & loop
        StartCoroutine(BackToFlip());
        currentRoadmapIndex += 2;
        HighlightRoadmapRow();
        roadMapObject.SetActive(true);
    }
    IEnumerator BackToFlip()
    {
        yield return new WaitForSeconds(camBlendDuration);
        roadMapObject.SetActive(false);
        bookAnimator.SetTrigger("Flip");
        StartCoroutine(AfterSecondFlip());
    }
    IEnumerator StampAndContinue(Vector3 position)
    {
        yield return new WaitForSeconds(0.3f); // adjust to match your animation timing

        // Place static stamp
        stampSpriteObject.transform.position = position;
        stampSpriteObject.SetActive(true);
                
        StartCoroutine(FlipToBattle());
    }
    public IEnumerator FlipToBattle()
    {
        stampAnimator.gameObject.SetActive(false);

        yield return new WaitForSeconds(roadmapDisplayTime); // wait for camera to blend
        bookAnimator.SetTrigger("Flip");

        roadMapObject.SetActive(false);
        
        stampSpriteObject.SetActive(false);

        // Hide class selection UI
        chooseText.SetActive(false);
        foreach (var btn in classButtons)
            btn.SetActive(false);

        yield return new WaitForSeconds(pageFlipDuration); // wait for flip animation

        ActivateCam(battleCam);

        /*battleButton.gameObject.SetActive(true);
        battleButton.interactable = true;

        startBattleButton.gameObject.SetActive(true);
        startBattleButton.interactable = true;*/
        StartCoroutine(ShowAfterBlend(battleButton.gameObject));

        StartCoroutine(ShowAfterBlend(startBattleButton.gameObject));
    }
    public void OnBattleClicked()
    {
        // disable Battle so it can’t be spammed
        battleButton.interactable = false;
        startBattleButton.interactable = false;        

        // 2) enable and play the fade-sprite Animator
        fadeEffectAnimator.gameObject.SetActive(false);

        backButton.interactable = true;
        backButton.gameObject.SetActive(true);

        // go to bottom cam (Back is already visible)
        ActivateCam(bottomCam);
        StartCoroutine(DeactivateAfterBlend(battleButton.gameObject));
    }
    public void OnStartBattleClicked()
    {
        startBattleButton.interactable = false;
        startBattleButton.gameObject.SetActive(false);

        // 1) turn on the board
        boardObject.SetActive(true);

        // 2) enable and play the fade-sprite Animator
        fadeEffectAnimator.gameObject.SetActive(true);
        fadeEffectAnimator.SetTrigger("Fade");

        // 3) disable the fade graphic when done
        StartCoroutine(DisableFadeAfter());        
    }
    IEnumerator DisableFadeAfter()
    {
        yield return new WaitForSeconds(fadeDuration);
        fadeEffectAnimator.gameObject.SetActive(false);
    }    
    IEnumerator DeactivateAfterBlend(GameObject go)
    {
        yield return new WaitForSeconds(2);
        go.SetActive(false);
    }
    IEnumerator ShowAfterBlend(GameObject go)
    {
        yield return new WaitForSeconds(2f);
        go.SetActive(true);
        var btn = go.GetComponent<Button>();
        if (btn != null) btn.interactable = true;
    }
    void ActivateCam(CinemachineVirtualCamera cam)
    {
        // reset all
        idleCam.Priority = battleCam.Priority = bottomCam.Priority = 0;
        // elevate the one you want
        cam.Priority = 10;
    }
    IEnumerator FadeIn()
    {
        Color color = fadeOverlay.color;
        color.a = 1f;
        fadeOverlay.color = color;

        float t = 0f;
        while (t < fadeInDuration)
        {
            t += Time.deltaTime;
            color.a = Mathf.Lerp(1f, 0f, t / fadeInDuration);
            fadeOverlay.color = color;
            yield return null;
        }

        color.a = 0f;
        fadeOverlay.color = color;
        fadeOverlay.gameObject.SetActive(false); // clean up if you want
    }
    void HighlightRoadmapRow()
    {
        string[] lines = roadmapText.text.Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            // Remove previous highlights if any
            lines[i] = lines[i].Replace("~~~", "");
        }

        if (currentRoadmapIndex < lines.Length)
        {
            lines[currentRoadmapIndex] = $"~~~{lines[currentRoadmapIndex]}~~~";
        }

        roadmapText.text = string.Join("\n", lines);
    }

}
