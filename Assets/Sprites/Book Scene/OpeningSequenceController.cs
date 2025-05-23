using UnityEngine;
using UnityEngine.UI;
using Cinemachine;
using System.Collections;

public class OpeningSequenceController : MonoBehaviour
{
    [Header("Animation & Timing")]
    public Animator bookAnimator;
    public float pageFlipDuration = 0.3f;    // match your clip length
    public float camBlendDuration = 2f;    // same as your CinemachineBrain blend

    [Header("Cameras")]
    public CinemachineVirtualCamera idleCam;
    public CinemachineVirtualCamera charCam;
    public CinemachineVirtualCamera battleCam;
    public CinemachineVirtualCamera bottomCam;

    [Header("UI Buttons")]
    public Button startButton;        // “Play”
    public Button charSelectButton;   // top-page
    public Button battleButton;       // middle-page
    public Button backButton;         // bottom-page

    [Header("Battle Start")]
    public Button startBattleButton;       // your new StartBattleButton
    public GameObject boardObject;         // the “board” sprite you want to show
    public Animator fadeEffectAnimator;    // Animator on your fade-sprite GameObject
    public float fadeDuration = 1f;        // length of your fade animation


    void Start()
    {
        // hook up listeners
        startButton.onClick.AddListener(OnStartClicked);
        charSelectButton.onClick.AddListener(OnCharSelected);
        battleButton.onClick.AddListener(OnBattleClicked);
        backButton.onClick.AddListener(OnBackClicked);

        // only Start is hidden at first
        charSelectButton.gameObject.SetActive(false);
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
        StartCoroutine(AfterFlip());
    }

    IEnumerator AfterFlip()
    {
        yield return new WaitForSeconds(pageFlipDuration);

        // show and enable CharSelect
        charSelectButton.gameObject.SetActive(true);
        charSelectButton.interactable = true;
        ActivateCam(charCam);
    }

    void OnCharSelected()
    {
        // disable CharSelect so it can’t be spammed
        charSelectButton.interactable = false;

        // show and enable Battle
        battleButton.gameObject.SetActive(true);
        battleButton.interactable = true;

        startBattleButton.gameObject.SetActive(true);
        startBattleButton.interactable = true;

        ActivateCam(battleCam);
        StartCoroutine(ShowAfterBlend(startBattleButton.gameObject));
        StartCoroutine(DeactivateAfterBlend(charSelectButton.gameObject));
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
        idleCam.Priority = charCam.Priority = battleCam.Priority = bottomCam.Priority = 0;
        // elevate the one you want
        cam.Priority = 10;
    }
}
