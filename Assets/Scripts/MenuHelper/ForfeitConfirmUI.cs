using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ForfeitConfirmUI : MonoBehaviour
{
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    private Action onYes, onNo;
    [Header("Optional UI Raycast Blocker")]
    [SerializeField] private CanvasGroup inputBlocker;
    private static bool _inputLocked;
    public static bool InputLocked
    {
        get => _inputLocked;
        private set
        {
            if (_inputLocked == value) return;
            _inputLocked = value;
            DLog.DevOnly("[ForfeitConfirmUI] InputLocked = " + value);
        }
    }

    void Awake()
    {
        gameObject.SetActive(false);
        SetBlocker(false);
        InputLocked = false;
    }
    private void OnEnable()
    {
        // Safety if enabled via inspector or animation
        InputLocked = true;
        SetBlocker(true);
    }

    private void OnDisable()
    {
        InputLocked = false;
        SetBlocker(false);
    }

    private void OnDestroy()
    {
        // Safety if destroyed while open
        InputLocked = false;
    }
    public void Show(string message, Action yes, Action no = null)
    {
        onYes = yes;
        onNo = no;

        if (!yesButton || !noButton)
        {
            DLog.EditorAndDev($"[ForfeitConfirmUI] Buttons not assigned on {name}. " +
                           $"yesButton={(yesButton ? "OK" : "NULL")} noButton={(noButton ? "OK" : "NULL")}");
            return;
        }

        if (messageText) messageText.text = message;
        gameObject.SetActive(true);

        yesButton.onClick.RemoveAllListeners();
        noButton.onClick.RemoveAllListeners();

        yesButton.onClick.AddListener(() =>
        {
            DLog.EditorAndDev("[ForfeitConfirmUI] YES clicked");
            Hide();
            onYes?.Invoke();
        });

        noButton.onClick.AddListener(() =>
        {
            DLog.EditorAndDev("[ForfeitConfirmUI] NO clicked");
            Hide();
            onNo?.Invoke();
        });
        InputLocked = true;
        SetBlocker(true);
    }
    private void Hide()
    {
        gameObject.SetActive(false);
        InputLocked = false;
        SetBlocker(false);
    }
    private void SetBlocker(bool on)
    {
        if (!inputBlocker) return;

        inputBlocker.blocksRaycasts = on;
        inputBlocker.interactable = on;

        // If you want a dim background, keep alpha > 0 when on.
        // If you want it invisible but still blocking clicks, set alpha to 0 even when on.
        if (!on) inputBlocker.alpha = 0f;
        else if (inputBlocker.alpha <= 0f) inputBlocker.alpha = 1f;
    }
}
