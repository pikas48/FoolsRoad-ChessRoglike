// SimpleConfirmUI.cs
using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class SimpleConfirmUI : MonoBehaviour
{
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    Action onYes, onNo;

    void Awake() { gameObject.SetActive(false); }

    public void Show(string message, Action yes, Action no = null)
    {
        onYes = yes; onNo = no;
        if (messageText) messageText.text = message;
        gameObject.SetActive(true);
        if (!gameObject.activeSelf)   // Awake() may deactivate on first call
            gameObject.SetActive(true);

        yesButton.onClick.RemoveAllListeners();
        noButton.onClick.RemoveAllListeners();

        yesButton.onClick.AddListener(() => { gameObject.SetActive(false); onYes?.Invoke(); });
        noButton.onClick.AddListener(() => { gameObject.SetActive(false); onNo?.Invoke(); });
    }
    public void Hide()
    {
        gameObject.SetActive(false);
        onYes = null;
        onNo = null;

        yesButton.onClick.RemoveAllListeners();
        noButton.onClick.RemoveAllListeners();
    }
}
