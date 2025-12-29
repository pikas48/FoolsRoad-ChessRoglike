using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CLASSUITT : MonoBehaviour
{
    public static CLASSUITT Instance;

    [Header("UI")]
    public RectTransform panel; 
    public TMP_Text text;          

    [Header("Data (10 slots for indices 0-9)")]
    [TextArea(2,6)] public string[] descriptions = new string[10];

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (panel != null) panel.gameObject.SetActive(false); // hidden by default
    }

    public void ShowByIndex(int index)
    {
        if (panel == null || text == null) return;
        if (index < 0 || index >= descriptions.Length) return;

        string s = descriptions[index];
        if (string.IsNullOrWhiteSpace(s))
        {
            Hide();
            return; // no tooltip for empty entries
        }

        text.text = s;
        panel.gameObject.SetActive(true);

        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
    }

    public void Hide()
    {
        if (panel != null) panel.gameObject.SetActive(false);
    }
}
