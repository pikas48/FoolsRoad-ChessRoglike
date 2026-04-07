using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A simple IMGUI info button + window for a single class.
/// Add one instance per class, parent each to the matching class UI so visibility
/// is controlled by the parent GameObject.
///
/// Setup: assign sprites/fonts in the Inspector and fill in "Window Text".
/// The button opens/closes the window; the × button closes it.
/// </summary>
public class ClassInfoIMGUI : MonoBehaviour
{
    // ----- Button -----
    [Header("Info Button")]
    [SerializeField] private Rect infoButtonRect = new(0, 0, 180, 48);
    [SerializeField] private UIAnchor infoButtonAnchor = UIAnchor.TopRight;
    [SerializeField] private Vector2 infoButtonAnchorOffset = new Vector2(-14f, 140f);
    [SerializeField] private Sprite infoButtonSprite;
    [SerializeField] private string infoButtonText = "Class Info";

    [SerializeField] private Font infoButtonFont;
    [SerializeField] private int infoButtonFontSize = 22;
    [SerializeField] private FontStyle infoButtonFontStyle = FontStyle.Bold;
    [SerializeField] private TextAnchor infoButtonTextAlignment = TextAnchor.MiddleCenter;
    [SerializeField] private Color infoButtonTextColor = Color.white;

    // ----- Window -----
    [Header("Info Window")]
    [SerializeField] private Rect infoWindowRect = new(80, 80, 520, 420);
    [SerializeField] private Sprite infoWindowSprite;

    [SerializeField] private Font infoWindowFont;
    [SerializeField] private int infoWindowFontSize = 18;
    [SerializeField] private FontStyle infoWindowFontStyle = FontStyle.Normal;
    [SerializeField] private Color infoWindowTextColor = Color.white;

    [SerializeField] private Vector2 infoWindowPadding = new Vector2(16f, 50f);
    [SerializeField] private float infoLineSpacing = 8f;
    [SerializeField] private Vector2 infoWindowCenterOffset = Vector2.zero;
    [SerializeField] private Vector2 infoWindowTextOffset = Vector2.zero;

    [Header("Close Button")]
    [SerializeField] private bool showCloseButton = true;
    [SerializeField] private Vector2 closeButtonSize = new Vector2(28f, 28f);
    [SerializeField] private Vector2 closeButtonOffset = new Vector2(-8f, 8f);
    [SerializeField] private string closeButtonText = "×";
    [SerializeField] private Color closeButtonTint = Color.white;
    [SerializeField] private Color closeButtonTextColor = Color.black;
    [SerializeField] private Sprite closeButtonSprite;

    // ----- Content -----
    [Header("Content")]
    [SerializeField, TextArea(4, 20)] private string windowText = "";

    // ----- Scene uGUI button (optional) -----
    [Header("Scene UI (uGUI)")]
    [SerializeField] private Button infoSceneButton;

    // ---- runtime ----
    private bool windowOpen = false;
    private bool draggingWindow = false;
    private Vector2 windowDragOffset;
    private GUIStyle _closeBtnStyle;

    public enum UIAnchor
    {
        TopLeft, TopCenter, TopRight,
        MiddleLeft, MiddleCenter, MiddleRight,
        BottomLeft, BottomCenter, BottomRight
    }

    // -----------------------------------------------------------------------
    private void Awake()
    {
        if (infoSceneButton != null)
            infoSceneButton.onClick.AddListener(ToggleWindow);
    }

    private void OnDestroy()
    {
        if (infoSceneButton != null)
            infoSceneButton.onClick.RemoveListener(ToggleWindow);
    }

    private void ToggleWindow() => windowOpen = !windowOpen;

    private void LateUpdate()
    {
        if (!windowOpen) { draggingWindow = false; return; }

        if (Input.GetMouseButtonUp(0))
            draggingWindow = false;

        if (draggingWindow && Input.GetMouseButton(0))
        {
            Vector2 mouse = Input.mousePosition;
            mouse.y = Screen.height - mouse.y;
            infoWindowRect.x = mouse.x - windowDragOffset.x;
            infoWindowRect.y = mouse.y - windowDragOffset.y;
        }
    }

    private void OnGUI()
    {
        // Draw the IMGUI button only when no scene button is wired up
        if (infoSceneButton == null)
            DrawInfoButton();

        if (windowOpen)
            DrawInfoWindow();
    }

    // -----------------------------------------------------------------------
    private void DrawInfoButton()
    {
        Rect r = AnchorRect(infoButtonRect, infoButtonAnchor, infoButtonAnchorOffset);
        DrawSprite(r, infoButtonSprite);
        if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            windowOpen = !windowOpen;
        GUI.Label(r, infoButtonText, MakeTextStyle(infoButtonFont, infoButtonFontSize,
            infoButtonFontStyle, infoButtonTextAlignment, infoButtonTextColor));
    }

    private void DrawInfoWindow()
    {
        Rect r = infoWindowRect;
        r.x = (Screen.width  * 0.5f) - (r.width  * 0.5f) + infoWindowCenterOffset.x;
        r.y = (Screen.height * 0.5f) - (r.height * 0.5f) + infoWindowCenterOffset.y;

        if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
        {
            draggingWindow = true;
            windowDragOffset = Event.current.mousePosition - new Vector2(r.x, r.y);
        }

        DrawSprite(r, infoWindowSprite);

        // Close button
        if (showCloseButton)
        {
            EnsureCloseStyle();
            Rect closeRect = new(
                r.x + r.width  - closeButtonSize.x + closeButtonOffset.x,
                r.y            + closeButtonOffset.y,
                closeButtonSize.x, closeButtonSize.y);

            Color prev = GUI.color;
            GUI.color = closeButtonTint;
            DrawSprite(closeRect, closeButtonSprite);
            GUI.color = prev;

            if (GUI.Button(closeRect, GUIContent.none, GUIStyle.none))
                windowOpen = false;

            Color prevCC = GUI.contentColor;
            GUI.contentColor = closeButtonTextColor;
            GUI.Label(closeRect, closeButtonText, _closeBtnStyle);
            GUI.contentColor = prevCC;
        }

        // Content area
        Rect content = new Rect(
            r.x + infoWindowPadding.x + infoWindowTextOffset.x,
            r.y + infoWindowPadding.y + infoWindowTextOffset.y,
            r.width  - infoWindowPadding.x * 2f - infoWindowTextOffset.x,
            r.height - infoWindowPadding.y - infoWindowPadding.x - infoWindowTextOffset.y);

        var textStyle = MakeTextStyle(infoWindowFont, infoWindowFontSize,
            infoWindowFontStyle, TextAnchor.UpperLeft, infoWindowTextColor);

        float y = content.y;
        string block = windowText;
        float h = textStyle.CalcHeight(new GUIContent(block), content.width);
        GUI.Label(new Rect(content.x, y, content.width, h), block, textStyle);
    }

    // -----------------------------------------------------------------------
    private Rect AnchorRect(Rect rect, UIAnchor anchor, Vector2 offset)
    {
        float x = 0f, y = 0f;
        switch (anchor)
        {
            case UIAnchor.TopLeft:      x = 0f;                                       y = 0f; break;
            case UIAnchor.TopCenter:    x = Screen.width * 0.5f - rect.width * 0.5f; y = 0f; break;
            case UIAnchor.TopRight:     x = Screen.width - rect.width;                y = 0f; break;
            case UIAnchor.MiddleLeft:   x = 0f; y = Screen.height * 0.5f - rect.height * 0.5f; break;
            case UIAnchor.MiddleCenter:
                x = Screen.width  * 0.5f - rect.width  * 0.5f;
                y = Screen.height * 0.5f - rect.height * 0.5f; break;
            case UIAnchor.MiddleRight:
                x = Screen.width - rect.width;
                y = Screen.height * 0.5f - rect.height * 0.5f; break;
            case UIAnchor.BottomLeft:   x = 0f;                                       y = Screen.height - rect.height; break;
            case UIAnchor.BottomCenter:
                x = Screen.width * 0.5f - rect.width * 0.5f;
                y = Screen.height - rect.height; break;
            case UIAnchor.BottomRight:
                x = Screen.width - rect.width;
                y = Screen.height - rect.height; break;
        }
        rect.x = x + offset.x;
        rect.y = y + offset.y;
        return rect;
    }

    private void DrawSprite(Rect rect, Sprite sprite)
    {
        if (sprite == null) return;
        var tex = sprite.texture;
        if (tex == null) return;
        Rect tr = sprite.textureRect;
        Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
        GUI.DrawTextureWithTexCoords(rect, tex, uv, alphaBlend: true);
    }

    private void EnsureCloseStyle()
    {
        if (_closeBtnStyle != null) return;
        _closeBtnStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize  = 18,
            padding   = new RectOffset(0, 0, 0, 0),
            margin    = new RectOffset(0, 0, 0, 0)
        };
    }

    private GUIStyle MakeTextStyle(Font font, int size, FontStyle style, TextAnchor align, Color color)
    {
        var s = new GUIStyle(GUI.skin.label)
        {
            font      = font,
            fontSize  = size,
            fontStyle = style,
            alignment = align,
            wordWrap  = true
        };
        s.normal.textColor  = color;
        s.hover.textColor   = color;
        s.active.textColor  = color;
        s.focused.textColor = color;
        return s;
    }
}
