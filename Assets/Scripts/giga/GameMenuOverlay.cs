using UnityEngine;
using UnityEngine.SceneManagement;

public class GameMenuOverlay : MonoBehaviour
{
    [Header("Toggle & Behavior")]
    public bool showMenu = true;                 // start visible
    public KeyCode toggleKey = KeyCode.Escape;   // toggle at runtime
    [Tooltip("Name or build-index string (e.g. \"1\").")]
    public string mainMenuScene = "Scene1";      // scene to load

    public enum Anchor { TopLeft, TopRight, BottomLeft, BottomRight, Center }
    [Header("Placement (Screen Pixels)")]
    public Anchor anchor = Anchor.TopLeft;
    public Vector2 offset = new Vector2(10, 10); // margin from anchor
    public Vector2 size = new Vector2(220, 170);
    public int guiDepth = 0;                     // lower = on top

    [Header("State")]
    public bool tutorialsEnabled = true;         // runtime toggle (saved)
    const string TutorialsKey = "tutorials_enabled";

    [Header("Theming (Optional)")]
    public Font font;                            // IMGUI font
    [Range(10, 36)] public int fontSize = 16;

    [Tooltip("Background image for the whole menu panel.")]
    public Sprite panelSprite;

    [Tooltip("Normal/Hover/Active button sprites. Any missing will fallback to default GUI skin.")]
    public Sprite buttonNormal;
    public Sprite buttonHover;
    public Sprite buttonActive;

    [Header("Text Colors")]
    public Color textColor = Color.black;
    public Color hoverColor = Color.gray;
    public Color activeColor = Color.black;

    [Header("Text Alignment")]
    public TextAnchor buttonTextAlignment = TextAnchor.MiddleCenter;
    public TextAnchor toggleTextAlignment = TextAnchor.MiddleLeft;
    public TextAnchor labelTextAlignment = TextAnchor.UpperCenter;

    // -------- Layout Controls ----------
    public enum LayoutMode { AutoVertical, Absolute }
    [Header("Layout")]
    public LayoutMode layout = LayoutMode.AutoVertical;

    [System.Serializable]
    public class AutoLayout
    {
        [Tooltip("Inner padding of the panel (pixels).")]
        public float padding = 12f;
        [Tooltip("Vertical space between items (pixels).")]
        public float spacing = 6f;
        [Tooltip("Height of each button/toggle (pixels).")]
        public float itemHeight = 28f;

        [Tooltip("Optional extra indent for buttons/toggles.")]
        public float contentIndent = 0f;

        [Tooltip("Title alignment within the panel width.")]
        public TextAnchor titleAlignment = TextAnchor.UpperLeft;

        [Tooltip("Button/toggle alignment within the panel width.")]
        public TextAnchor itemAlignment = TextAnchor.UpperLeft;
    }
    public AutoLayout auto = new AutoLayout();

    [System.Serializable]
    public class AbsoluteLayout
    {
        [Tooltip("Size used for all buttons/toggles (pixels).")]
        public Vector2 elementSize = new Vector2(196, 28);

        [Tooltip("Title position relative to panel top-left.")]
        public Vector2 titlePos = new Vector2(12, 10);

        [Tooltip("Toggle position (Tutorials).")]
        public Vector2 tutorialsPos = new Vector2(12, 40);

        [Tooltip("Options button position.")]
        public Vector2 optionsPos = new Vector2(12, 74);

        [Tooltip("Main Menu button position.")]
        public Vector2 mainMenuPos = new Vector2(12, 108);

        [Tooltip("Quit button position.")]
        public Vector2 quitPos = new Vector2(12, 142);
    }
    public AbsoluteLayout absolute = new AbsoluteLayout();
    // -----------------------------------

    // computed GUI styles (created once)
    GUIStyle _panel, _button, _label, _toggle;
    bool _inited;

    void Awake()
    {
        // load saved tutorials flag
        tutorialsEnabled = PlayerPrefs.GetInt(TutorialsKey, 1) == 1;
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey)) showMenu = !showMenu;
    }

    void EnsureStyles()
    {
        if (_inited) return;
        _inited = true;

        // Label / Toggle base
        _label = new GUIStyle(GUI.skin.label);
        _toggle = new GUIStyle(GUI.skin.toggle);
        _button = new GUIStyle(GUI.skin.button);
        _panel = new GUIStyle(GUI.skin.box);

        if (font != null)
        {
            _label.font = _toggle.font = _button.font = _panel.font = font;
            _label.fontSize = _toggle.fontSize = _button.fontSize = _panel.fontSize = fontSize;
        }

        // Panel background
        var panelTex = TexFromSprite(panelSprite);
        if (panelTex != null)
        {
            _panel.normal.background = panelTex;
            _panel.padding = new RectOffset(12, 12, 12, 12);
            _panel.border = new RectOffset(12, 12, 12, 12); // nicer scaling if sprite is 9-sliced-like
        }

        // Button states
        var n = TexFromSprite(buttonNormal);
        var h = TexFromSprite(buttonHover);
        var a = TexFromSprite(buttonActive);
        if (n || h || a)
        {
            _button.padding = new RectOffset(8, 8, 6, 6);
            _button.alignment = TextAnchor.MiddleCenter;
            if (n) _button.normal.background = n;
            if (h) _button.hover.background = h;
            if (a) { _button.active.background = a; _button.onActive.background = a; }
        }

        // Apply text colors
        _label.normal.textColor = textColor;

        _toggle.normal.textColor = textColor;
        _toggle.onNormal.textColor = textColor;
        _toggle.hover.textColor = hoverColor;
        _toggle.onHover.textColor = hoverColor;

        _button.normal.textColor = textColor;
        _button.hover.textColor = hoverColor;
        _button.active.textColor = activeColor;
        _button.onNormal.textColor = textColor;
        _button.onHover.textColor = hoverColor;
        _button.onActive.textColor = activeColor;
        
        // Alignments
        _button.alignment = buttonTextAlignment;
        _toggle.alignment = toggleTextAlignment;
        _label.alignment = labelTextAlignment;

    }
    void OnGUI()
    {
        if (!showMenu) return;
        EnsureStyles();

        GUI.depth = guiDepth;

        var r = GetAnchoredRect(size, anchor, offset);

        // Panel area (for background & clipping)
        GUILayout.BeginArea(r, GUIContent.none, _panel);

        if (layout == LayoutMode.AutoVertical)
        {
            DrawAutoLayout(r);
        }
        else
        {
            DrawAbsoluteLayout(r);
        }

        GUILayout.EndArea();
    }

    // ---------- Layout Implementations ----------

    void DrawAutoLayout(Rect panelRect)
    {
        // manual layout inside the area so we can align items horizontally
        float x0 = auto.padding;
        float y  = auto.padding;
        float width = panelRect.width - auto.padding * 2f;

        /*/ Title
        var titleSize = _label.CalcSize(new GUIContent("Game Menu"));
        float tx = AlignX(x0, width, titleSize.x, auto.titleAlignment);
        GUI.Label(new Rect(tx, y, titleSize.x, titleSize.y), "Game Menu", _label);
        y += titleSize.y + auto.spacing;*/

        // Tutorials toggle
        var itemW = width - auto.contentIndent;
        float ix = AlignX(x0 + auto.contentIndent, itemW, itemW, auto.itemAlignment);
        /*tutorialsEnabled = GUI.Toggle(new Rect(ix, y, itemW, auto.itemHeight),
                                      tutorialsEnabled,
                                      $" Tutorials: {(tutorialsEnabled ? "On" : "Off")}",
                                      _toggle); */
        if (GUI.changed)
        {
            PlayerPrefs.SetInt(TutorialsKey, tutorialsEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }
        y += auto.itemHeight + auto.spacing;

        /*// Options
        if (GUI.Button(new Rect(ix, y, itemW, auto.itemHeight), "Options...", _button))
        {
            Debug.Log("[Menu] Options requested");
        }*/
        y += auto.itemHeight + auto.spacing;
        
        // Back to Main Menu
        if (GUI.Button(new Rect(ix, y, itemW, auto.itemHeight), "Back to Main Menu", _button))
        {
            LoadMainMenu();
        }
        y += auto.itemHeight + auto.spacing;

        // Quit
        if (GUI.Button(new Rect(ix, y, itemW, auto.itemHeight), "Quit Game", _button))
        {
            QuitGame();
        }
    }

    void DrawAbsoluteLayout(Rect panelRect)
    {
        // Title
        var tRect = new Rect(absolute.titlePos.x, absolute.titlePos.y, panelRect.width, 30f);
        //GUI.Label(tRect, "Game Menu", _label);

        // Tutorials
        var s = absolute.elementSize;
        var rTut = new Rect(absolute.tutorialsPos.x, absolute.tutorialsPos.y, s.x, s.y);
        /*bool newTut = GUI.Toggle(rTut, tutorialsEnabled,
            $" Tutorials: {(tutorialsEnabled ? "On" : "Off")}", _toggle);
        if (newTut != tutorialsEnabled)
        {
            tutorialsEnabled = newTut;
            PlayerPrefs.SetInt(TutorialsKey, tutorialsEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }*/

        // Options
        var rOpt = new Rect(absolute.optionsPos.x, absolute.optionsPos.y, s.x, s.y);
        /*if (GUI.Button(rOpt, "Options...", _button))
        {
            Debug.Log("[Menu] Options requested");
        }*/

        // Main Menu
        var rMain = new Rect(absolute.mainMenuPos.x, absolute.mainMenuPos.y, s.x, s.y);
        if (GUI.Button(rMain, "Back to Main Menu", _button))
        {
            LoadMainMenu();
        }

        // Quit
        var rQuit = new Rect(absolute.quitPos.x, absolute.quitPos.y, s.x, s.y);
        if (GUI.Button(rQuit, "Quit Game", _button))
        {
            QuitGame();
        }
    }

    float AlignX(float left, float containerWidth, float elementWidth, TextAnchor anchor)
    {
        switch (anchor)
        {
            case TextAnchor.UpperCenter:
            case TextAnchor.MiddleCenter:
            case TextAnchor.LowerCenter:
                return left + (containerWidth - elementWidth) * 0.5f;
            case TextAnchor.UpperRight:
            case TextAnchor.MiddleRight:
            case TextAnchor.LowerRight:
                return left + (containerWidth - elementWidth);
            default:
                return left;
        }
    }


    Rect GetAnchoredRect(Vector2 sz, Anchor anc, Vector2 off)
    {
        float x = 0, y = 0;
        switch (anc)
        {
            case Anchor.TopLeft:     x = off.x; y = off.y; break;
            case Anchor.TopRight:    x = Screen.width - sz.x - off.x; y = off.y; break;
            case Anchor.BottomLeft:  x = off.x; y = Screen.height - sz.y - off.y; break;
            case Anchor.BottomRight: x = Screen.width - sz.x - off.x; y = Screen.height - sz.y - off.y; break;
            case Anchor.Center:      x = (Screen.width - sz.x) * 0.5f; y = (Screen.height - sz.y) * 0.5f; break;
        }
        return new Rect(x, y, sz.x, sz.y);
    }

    Texture2D TexFromSprite(Sprite s)
    {
        if (s == null) return null;
        // Use the sprite's texture; if it's a sub-rect, we can still pass the texture to IMGUI
        // (advanced: copy the sub-rect into a new Texture2D if you need perfect cropping).
        return s.texture;
    }

    void LoadMainMenu()
    {
        // Accept name or build-index string
        if (int.TryParse(mainMenuScene, out int index)) SceneManager.LoadScene(index);
        else SceneManager.LoadScene(mainMenuScene);
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
