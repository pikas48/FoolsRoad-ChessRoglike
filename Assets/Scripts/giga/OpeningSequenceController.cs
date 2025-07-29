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


    public GameObject title;

    private int selectedClassIndex = 0;
    private string[] battleSceneNames = { "RegStart" };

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
    void OnStartClicked()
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
    public void OnClassSelected(int index)
    {
        selectedClassIndex = index;
        Debug.Log("Class selected: " + index);

        // Step 1: go to idle cam and show roadmap
        ActivateCam(idleCam);
        roadMapObject.SetActive(true);
        HighlightFirstRoadmapRow();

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
    IEnumerator StampAndContinue(Vector3 position)
    {
        yield return new WaitForSeconds(0.3f); // adjust to match your animation timing

        // Place static stamp
        stampSpriteObject.transform.position = position;
        stampSpriteObject.SetActive(true);
                
        StartCoroutine(FlipToBattle());
    }
    IEnumerator FlipToBattle()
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

        battleButton.gameObject.SetActive(true);
        battleButton.interactable = true;

        startBattleButton.gameObject.SetActive(true);
        startBattleButton.interactable = true;

        StartCoroutine(ShowAfterBlend(startBattleButton.gameObject));
    }
    void OnBattleClicked()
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
    void OnStartBattleClicked()
    {
        startBattleButton.interactable = false;

        // 1) turn on the board
        boardObject.SetActive(true);

        // 2) enable and play the fade-sprite Animator
        fadeEffectAnimator.gameObject.SetActive(true);
        fadeEffectAnimator.SetTrigger("Fade");

        // 3) disable the fade graphic when done
        StartCoroutine(DisableFadeAfter());

        string sceneToLoad = battleSceneNames[selectedClassIndex];
        StartCoroutine(LoadBattleSceneAdditive(sceneToLoad));
    }
    IEnumerator LoadBattleSceneAdditive(string sceneName)
    {
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        while (!asyncLoad.isDone)
            yield return null;

        Scene loadedScene = SceneManager.GetSceneByName(sceneName);
        GameObject[] rootObjects = loadedScene.GetRootGameObjects();

        foreach (GameObject obj in rootObjects)
        {
            if (obj.name == "BoardRoot") // Match the name from your scene
            {
                obj.transform.position = boardObject.transform.position;
                ChessUtils.InitializeBoardOrigin(obj.transform.position);
                break;
            }
        }
        boardObject.SetActive(false);
    }
    IEnumerator DisableFadeAfter()
    {
        yield return new WaitForSeconds(fadeDuration);
        fadeEffectAnimator.gameObject.SetActive(false);
    }
    void OnBackClicked()
    {
        backButton.interactable = false;
        backButton.gameObject.SetActive(false);
        startBattleButton.gameObject.SetActive(false);
        boardObject.SetActive(false);
        // blend back to IdleCam
        ActivateCam(idleCam);
        // after blend, flip & loop
        StartCoroutine(BackToFlip());
    }
    IEnumerator BackToFlip()
    {
        yield return new WaitForSeconds(camBlendDuration);
        bookAnimator.SetTrigger("Flip");
        StartCoroutine(AfterFlip());
    }
    IEnumerator DeactivateAfterBlend(GameObject go)
    {
        yield return new WaitForSeconds(camBlendDuration);
        go.SetActive(false);
    }
    IEnumerator ShowAfterBlend(GameObject go)
    {
        yield return new WaitForSeconds(camBlendDuration);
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
    void HighlightFirstRoadmapRow()
    {
        // Split the roadmap text by lines
        string[] lines = roadmapText.text.Split('\n');

        if (lines.Length > 0)
        {
            lines[2] = $"~~~{lines[2]}~~~";
            roadmapText.text = string.Join("\n", lines);  // Rebuild the full text
        }
    }
}
