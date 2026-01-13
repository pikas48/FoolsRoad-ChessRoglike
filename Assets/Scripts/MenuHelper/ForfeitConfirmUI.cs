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

    void Awake()
    {
        gameObject.SetActive(false);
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
            gameObject.SetActive(false);
            onYes?.Invoke();
        });

        noButton.onClick.AddListener(() =>
        {
            DLog.EditorAndDev("[ForfeitConfirmUI] NO clicked");
            gameObject.SetActive(false);
            onNo?.Invoke();
        });
    }
}
