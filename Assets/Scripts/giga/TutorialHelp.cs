using UnityEngine;

public class TutorialHelp : MonoBehaviour
{
    public enum Anchor
    {
        TopLeft, TopCenter, TopRight,
        LeftCenter, Center, RightCenter,
        BottomLeft, BottomCenter, BottomRight
    }

    public enum PositionMode { Anchored, Custom }
    public enum IconTextLayout { IconOnly, IconLeftTextRight, TextLeftIconRight }

    [Header("Toggle (Icon + Text, DevGUI-style)")]
    public bool showIcon = true;
    public PositionMode iconPositionMode = PositionMode.Anchored;
    public Anchor iconAnchor = Anchor.TopRight;
    public Vector2 iconOffset = new Vector2(-52, 16);
    public Rect iconRect = new Rect(16, 16, 36, 36); // used if Custom

    [Tooltip("How icon and label are laid out.")]
    public IconTextLayout iconLayout = IconTextLayout.IconLeftTextRight;

    [Tooltip("Sprite for the DevGUI-style dot (assign same as DevGUI).")]
    public Texture2D iconTexture;
    public Vector2 iconTexSize = new Vector2(18, 18);
    public Color iconTexTint = Color.white;

    [Tooltip("Label next to the icon; click anywhere on the block to toggle.")]
    public string iconLabel = "Help";
    public int iconLabelFontSize = 16;
    public Font iconLabelFont;
    public Color iconLabelColor = Color.white;

    [Tooltip("Pixels between icon and text.")]
    public float iconTextSpacing = 6f;

    [Tooltip("Extra padding around the whole clickable block (L,R,T,B). Keep small for DevGUI look.")]
    public int iconPadLeft = 2, iconPadRight = 2, iconPadTop = 2, iconPadBottom = 2;

    [Tooltip("Optional subtle bg behind the block (normally OFF for DevGUI look).")]
    public bool drawIconBlockBg = false;
    public Texture2D iconBlockBg;
    public int iconBlockBgLeft = 8, iconBlockBgRight = 8, iconBlockBgTop = 8, iconBlockBgBottom = 8;

    public KeyCode toggleKey = KeyCode.F1;

    [Header("Window")]
    public bool showHelp = false;
    public PositionMode windowPositionMode = PositionMode.Anchored;
    public Anchor windowAnchor = Anchor.TopLeft;
    public Vector2 windowOffset = new Vector2(120, 80);
    public Rect windowRect = new Rect(120, 80, 460, 360);
    public bool allowDrag = true;
    public bool clampWindowToScreen = true;

    [Header("Body Only")]
    [TextArea(4, 12)]
    public string helpText =
@"• Left-click an item to preview.
• Right-click to buy/sell (if allowed).
• Hover for stats and rarity color.
• Use scroll wheel to change pages.
• Press ESC to close the shop, F1 for help.";

    public bool bodyRichText = false;
    public int bodyFontSize = 14;
    public Font bodyFont;
    public Color bodyColor = new Color(0.92f, 0.92f, 0.92f, 1f);

    [Header("Body Positioning")]
    [Tooltip("Extra pixels from the window's top padding to where the body starts.")]
    public float bodyTopOffset = 0f;

    [Header("Look & Feel")]
    public bool tintUI = true;
    public Color uiTint = new Color(1f, 1f, 1f, 0.95f);

    [Header("Window Background (9-slice)")]
    [Tooltip("Optional: set a custom background for the window. Leave null to use default skin.")]
    public Texture2D windowBackground;
    public int windowBgLeft = 16, windowBgRight = 16, windowBgTop = 16, windowBgBottom = 16;

    [Header("Window Padding (inside content)")]
    public int windowPadLeft = 10, windowPadRight = 10, windowPadTop = 10, windowPadBottom = 10;

    [Header("Close Button")]
    public bool showCloseButton = true;
    public Vector2 closeButtonSize = new Vector2(22, 22);

    // Internals
    private int _winId;
    private Vector2 _scroll;
    private bool _stylesReady;

    private GUIStyle _iconLabelStyle;
    private GUIStyle _bodyStyle;
    private GUIStyle _closeBtn;
    private GUIStyle _windowStyle;
    private GUIStyle _iconBlockBgStyle;

    // Cached RectOffsets built at IMGUI time
    private RectOffset _windowBgBorder;
    private RectOffset _windowPadding;
    private RectOffset _iconBlockBgBorder;
    private RectOffset _iconBlockPadding;

    void Awake()
    {
        _winId = GetInstanceID();
        _stylesReady = false;
    }

    void OnValidate()
    {
        _stylesReady = false; // styles rebuilt next OnGUI
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
            showHelp = !showHelp;

        if (showHelp && Input.GetKeyDown(KeyCode.Escape))
            showHelp = false;
    }

    void OnGUI()
    {
        if (!_stylesReady)
        {
            BuildStylesSafe();
            _stylesReady = true;
        }

        var oldColor = GUI.color;
        if (tintUI) GUI.color = uiTint;

        DrawIconBlock();
        DrawWindow();

        GUI.color = oldColor;
    }

    // ---------- Icon Block (icon + text button) ----------
    void DrawIconBlock()
    {
        if (!showIcon) return;

        // Base rect from anchor/custom
        Rect startRect = iconPositionMode == PositionMode.Anchored
            ? GetAnchoredRect(iconAnchor, iconOffset, iconRect.size)
            : iconRect;

        // Measure text
        Vector2 labelSize = string.IsNullOrEmpty(iconLabel)
            ? Vector2.zero
            : _iconLabelStyle.CalcSize(new GUIContent(iconLabel));

        float iW = iconTexture ? iconTexSize.x : 0f;
        float iH = iconTexture ? iconTexSize.y : 0f;

        // Compute block size (icon + spacing + label)
        float w = 0f, h = 0f;

        if (iW > 0f)
        {
            w += iW;
            h = Mathf.Max(h, iH);
            if (labelSize.x > 0f) w += iconTextSpacing;
        }

        if (labelSize.x > 0f)
        {
            w += labelSize.x;
            h = Mathf.Max(h, labelSize.y);
        }

        // Add padding
        w += _iconBlockPadding.left + _iconBlockPadding.right;
        h += _iconBlockPadding.top + _iconBlockPadding.bottom;

        // Final block rect
        Rect blockRect = new Rect(startRect.x, startRect.y, w, h);

        // Optional background
        if (drawIconBlockBg && _iconBlockBgStyle != null)
            GUI.Box(blockRect, GUIContent.none, _iconBlockBgStyle);

        // Inner rect (after padding)
        Rect inner = new Rect(
            blockRect.x + _iconBlockPadding.left,
            blockRect.y + _iconBlockPadding.top,
            blockRect.width - _iconBlockPadding.left - _iconBlockPadding.right,
            blockRect.height - _iconBlockPadding.top - _iconBlockPadding.bottom
        );

        // Layout: [icon][text]
        float x = inner.x;
        float midY = inner.y + inner.height * 0.5f;

        Rect iconR = new Rect(x, midY - iH * 0.5f, iW, iH);
        if (iW > 0f && iconTexture)
        {
            var old = GUI.color;
            GUI.color = iconTexTint;
            GUI.DrawTexture(iconR, iconTexture, ScaleMode.ScaleToFit, true);
            GUI.color = old;
            x += iW + (labelSize.x > 0f ? iconTextSpacing : 0f);
        }

        Rect textR = new Rect(x, inner.y, Mathf.Max(0, inner.xMax - x), inner.height);
        if (!string.IsNullOrEmpty(iconLabel) && textR.width > 0f)
            GUI.Label(textR, iconLabel, _iconLabelStyle);

        // Click anywhere on the block toggles open/close
        if (GUI.Button(blockRect, GUIContent.none, GUIStyle.none))
            showHelp = !showHelp;
    }

    // ---------- Window (body with close button) ----------
    void DrawWindow()
    {
        if (!showHelp) return;

        if (windowPositionMode == PositionMode.Anchored)
        {
            var size = new Vector2(windowRect.width, windowRect.height);
            var posRect = GetAnchoredRect(windowAnchor, windowOffset, size);
            windowRect.x = posRect.x;
            windowRect.y = posRect.y;
        }

        if (_windowStyle != null)
            windowRect = GUI.ModalWindow(_winId, windowRect, DrawBodyOnly, GUIContent.none, _windowStyle);
        else
            windowRect = GUI.ModalWindow(_winId, windowRect, DrawBodyOnly, GUIContent.none);

        if (clampWindowToScreen)
        {
            windowRect.x = Mathf.Clamp(windowRect.x, 0, Screen.width - windowRect.width);
            windowRect.y = Mathf.Clamp(windowRect.y, 0, Screen.height - windowRect.height);
        }
    }

    void DrawBodyOnly(int id)
    {
        // Close button (top-right)
        if (showCloseButton)
        {
            var closeRect = new Rect(windowRect.width - closeButtonSize.x - 8,
                                     8,
                                     closeButtonSize.x, closeButtonSize.y);
            if (GUI.Button(closeRect, "×", _closeBtn))
                showHelp = false;
        }

        // Body area: top padding + adjustable offset
        float topStart = _windowPadding.top + bodyTopOffset;

        GUILayout.BeginArea(new Rect(
            _windowPadding.left, topStart,
            windowRect.width - _windowPadding.left - _windowPadding.right,
            windowRect.height - topStart - _windowPadding.bottom
        ));
        _scroll = GUILayout.BeginScrollView(_scroll);
        GUILayout.Label(helpText, _bodyStyle);
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        if (allowDrag)
            GUI.DragWindow(new Rect(0, 0, windowRect.width, 24)); // small drag strip
    }

    // ---------- Styles ----------
    void BuildStylesSafe()
    {
        // Build RectOffsets from inspector ints (safe at IMGUI time)
        _windowBgBorder    = new RectOffset(windowBgLeft, windowBgRight, windowBgTop, windowBgBottom);
        _windowPadding     = new RectOffset(windowPadLeft, windowPadRight, windowPadTop, windowPadBottom);
        _iconBlockBgBorder = new RectOffset(iconBlockBgLeft, iconBlockBgRight, iconBlockBgTop, iconBlockBgBottom);
        _iconBlockPadding  = new RectOffset(iconPadLeft, iconPadRight, iconPadTop, iconPadBottom);

        // Icon label
        _iconLabelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = iconLabelFontSize,
            richText = true
        };
        _iconLabelStyle.normal.textColor = iconLabelColor;
        if (iconLabelFont) _iconLabelStyle.font = iconLabelFont;

        // Body
        _bodyStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
            fontSize = bodyFontSize,
            richText = bodyRichText
        };
        _bodyStyle.normal.textColor = bodyColor;
        if (bodyFont) _bodyStyle.font = bodyFont;

        // Close button
        _closeBtn = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            fixedWidth = closeButtonSize.x,
            fixedHeight = closeButtonSize.y,
            padding = new RectOffset(0, 0, 0, 0)
        };

        // Window style
        if (windowBackground != null)
        {
            _windowStyle = new GUIStyle(GUI.skin.window)
            {
                padding = _windowPadding,
                border  = _windowBgBorder
            };
            _windowStyle.normal.background = windowBackground;
            _windowStyle.onNormal = _windowStyle.normal;
            _windowStyle.active   = _windowStyle.normal;
            _windowStyle.hover    = _windowStyle.normal;
            _windowStyle.focused  = _windowStyle.normal;
        }
        else
        {
            _windowStyle = new GUIStyle(GUI.skin.window)
            {
                padding = _windowPadding
            };
        }

        // Icon block background
        if (iconBlockBg != null)
        {
            _iconBlockBgStyle = new GUIStyle(GUI.skin.box)
            {
                border = _iconBlockBgBorder
            };
            _iconBlockBgStyle.normal.background = iconBlockBg;
        }
        else
        {
            _iconBlockBgStyle = new GUIStyle(GUI.skin.box);
        }
    }

    // ---------- Helpers ----------
    Rect GetAnchoredRect(Anchor anchor, Vector2 offset, Vector2 size)
    {
        float x = 0f, y = 0f;

        switch (anchor)
        {
            case Anchor.TopLeft:      x = 0; y = 0; break;
            case Anchor.TopCenter:    x = (Screen.width - size.x) * 0.5f; y = 0; break;
            case Anchor.TopRight:     x = Screen.width - size.x; y = 0; break;
            case Anchor.LeftCenter:   x = 0; y = (Screen.height - size.y) * 0.5f; break;
            case Anchor.Center:       x = (Screen.width - size.x) * 0.5f; y = (Screen.height - size.y) * 0.5f; break;
            case Anchor.RightCenter:  x = Screen.width - size.x; y = (Screen.height - size.y) * 0.5f; break;
            case Anchor.BottomLeft:   x = 0; y = Screen.height - size.y; break;
            case Anchor.BottomCenter: x = (Screen.width - size.x) * 0.5f; y = Screen.height - size.y; break;
            case Anchor.BottomRight:  x = Screen.width - size.x; y = Screen.height - size.y; break;
        }

        x += offset.x;
        y += offset.y;
        return new Rect(x, y, size.x, size.y);
    }
}
