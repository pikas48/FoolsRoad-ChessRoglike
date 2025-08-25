using TMPro;
using UnityEngine;
using UnityEngine.UI;
// If you use TextMeshPro, uncomment the line below and replace 'Text' with 'TMP_Text'.
// using TMPro;

public class CLASSUITT : MonoBehaviour
{
    public static CLASSUITT Instance;

    [Header("UI")]
    public RectTransform panel; // Your tooltip panel placed in the Scene
    public TMP_Text text;           // Or TMP_Text text;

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

        // IMPORTANT: no position changes here — stays exactly where you set it in the editor
        // If you want auto-size: ensure Content Size Fitter on the panel or text.
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
    }

    public void Hide()
    {
        if (panel != null) panel.gameObject.SetActive(false);
    }
}
