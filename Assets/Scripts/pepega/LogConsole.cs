using UnityEngine;
using UnityEngine.UI;
using System.Text;

public class LogConsole : MonoBehaviour
{
    public Text logText;
    public ScrollRect scrollRect;
    private StringBuilder logBuilder = new StringBuilder();

    private void OnEnable()
    {
        Application.logMessageReceived += HandleLog;
    }

    private void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;
    }

    void HandleLog(string logString, string stackTrace, LogType type)
    {
        logBuilder.AppendLine(logString);
        logText.text = logBuilder.ToString();

        // Auto-scroll to bottom
        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 0f;
    }
}
