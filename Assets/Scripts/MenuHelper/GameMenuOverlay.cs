using UnityEngine;
using UnityEngine.SceneManagement;

public class GameMenuOverlay : MonoBehaviour
{
    #region -- Configurable in Inspector --
    [Header("Save / Load")]
    public GameController gameController; 

    [Header("Helper Text")]
    public string helperText = "Game is auto saved after each set of \npieces get generated in shop";

    [Tooltip("Position offset for helper text (pixels from panel origin).")]
    public Vector2 helperTextOffset = new Vector2(115, -345);
    [Tooltip("Font used for the helper text. Leave empty to use default GUI font.")]
    public Font helperTextFont;
    [Tooltip("Color of the helper text.")]
    public Color helperTextColor = Color.white;
    [Range(8, 36)]
    [Tooltip("Font size of the helper text.")]
    public int helperTextFontSize = 14;

    [Header("Toggle & Behavior")]
    public bool showMenu = true;                
    public KeyCode toggleKey = KeyCode.Escape;   // toggle at runtime
    [Tooltip("Name or build-index string (e.g. \"1\").")]
    public string mainMenuScene = "Scene1";      // scene to load

    public enum Anchor { TopLeft, TopRight, BottomLeft, BottomRight, Center }

    [Header("Placement (Screen Pixels)")]
    public Anchor anchor = Anchor.TopLeft;
    public Vector2 offset = new Vector2(10, 10); // margin from anchor
    public Vector2 size = new Vector2(220, 170);
    public int guiDepth = 0;     

    [Header("State")]
    public bool tutorialsEnabled = true;         // runtime toggle 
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

    [Header("Button Text Offset")]
    [Tooltip("Pixel offset applied to all button labels (X/Y). Use negative Y to move text up.")]
    public Vector2 buttonTextOffset = Vector2.zero;
    bool _inited;

    [Header("Close Button")]
    public bool showCloseButton = true;
    public Vector2 closeButtonSize = new Vector2(22, 22);
    public Vector2 closeButtonOffset = new Vector2(0, 0); // offset from panel's top-right corner
    [Tooltip("Background sprite used for the close button only.")]
    public Sprite closeButtonSprite;
    public Color closeButtonTextColor = Color.black;
    public Color closeButtonTint = Color.white;

    [Tooltip("Pixel offset applied to the close button label (X/Y).")]
    public Vector2 closeButtonTextOffset = Vector2.zero;

    [Tooltip("Optional close glyph (e.g. \"×\" or \"X\").")]
    public string closeButtonText = "×";

    #endregion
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
        [Tooltip("Save Game button position.")]
        public Vector2 savePos = new Vector2(12, 74);

        [Tooltip("Size used for all buttons/toggles (pixels).")]
        public Vector2 elementSize = new Vector2(196, 28);

        [Tooltip("Title position relative to panel top-left.")]
        public Vector2 titlePos = new Vector2(12, 10);

        [Tooltip("Toggle position (Tutorials).")]
        public Vector2 tutorialsPos = new Vector2(12, 40);

        [Tooltip("Main Menu button position.")]
        public Vector2 mainMenuPos = new Vector2(12, 108);

        [Tooltip("Quit button position.")]
        public Vector2 quitPos = new Vector2(12, 142);
        [Tooltip("Options button position.")]
        public Vector2 optionsPos = new Vector2(12, 40);
        // Options page positions
        public Vector2 optTitlePos = new Vector2(12, 10);
        public Vector2 optFullscreenPos = new Vector2(12, 44);
        public Vector2 optResTitlePos = new Vector2(12, 78);
        public Vector2 optResListPos = new Vector2(12, 102);
        public Vector2 optMasterPos = new Vector2(12, 250);
        public Vector2 optMusicPos = new Vector2(12, 284);
        public Vector2 optBackPos = new Vector2(12, 320);
        [Tooltip("Label position for 'Fullscreen'.")]
        public Vector2 optFullscreenLabelPos = new Vector2(44, 44);
        [Tooltip("Checkbox position for 'Fullscreen'.")]
        public Vector2 optFullscreenTogglePos = new Vector2(12, 44);
        [Tooltip("Size of the fullscreen checkbox.")]
        public Vector2 optFullscreenToggleSize = new Vector2(24, 24);

        [Header("Resolution stepper (Absolute)")]
        [Tooltip("Left arrow button position for the resolution stepper.")]
        public Vector2 optResLeftPos = new Vector2(12, 102);

        [Tooltip("Right arrow button position for the resolution stepper.")]
        public Vector2 optResRightPos = new Vector2(260, 102);

        [Tooltip("Label position for the resolution text (between arrows).")]
        public Vector2 optResLabelPos = new Vector2(44, 102);

        [Tooltip("Size of the < and > arrow buttons.")]
        public Vector2 optResArrowSize = new Vector2(28, 28);

        [Tooltip("Width of the resolution label.")]
        public float optResLabelWidth = 220f;

        [Header("Volume sliders (Absolute)")]
        [Tooltip("Master label position.")]
        public Vector2 optMasterLabelPos = new Vector2(12, 250);
        [Tooltip("Master slider top-left.")]
        public Vector2 optMasterSliderPos = new Vector2(12, 270);
        [Tooltip("Master slider size (w,h).")]
        public Vector2 optMasterSliderSize = new Vector2(300, 18);

        [Tooltip("Music label position.")]
        public Vector2 optMusicLabelPos = new Vector2(12, 300);
        [Tooltip("Music slider top-left.")]
        public Vector2 optMusicSliderPos = new Vector2(12, 320);
        [Tooltip("Music slider size (w,h).")]
        public Vector2 optMusicSliderSize = new Vector2(300, 18);
    }
    public AbsoluteLayout absolute = new AbsoluteLayout();

    GUIStyle _panel, _button, _label, _toggle, _closeButton;

    [Tooltip("Panel size when Options page is open (tweak if items clip).")]
    public Vector2 optionsSize = new Vector2(360, 360);
    const string FullscreenKey = "opt_fullscreen";
    const string ResIndexKey = "opt_res_index";
    const string MasterVolKey = "opt_master_vol";
    const string MusicVolKey = "opt_music_vol";
    enum Page { Main, Options }
    Page _page = Page.Main;
    // Options runtime state
    bool _fullscreen;
    int _resIndex;
    float _master = 1f;
    float _music = 1f;
    // 16:9 presets from 2K -> 240p
    static readonly (int w, int h, string label)[] _res =
    {
        (2560,1440,"2560×1440"),
        (1920,1080,"1920×1080"),
        (1600, 900,"1600×900"),
        (1280, 720,"1280×720"),
        ( 960, 540,"960×540"),
        ( 854, 480,"854×480"),
        ( 640, 360,"640×360"),
        ( 426, 240,"426×240"),
    };
    bool _resDropdownOpen = false;
    Vector2 _resScroll;
    public float dropdownMaxHeight = 140f; 
    static bool _inputLocked;
    private void PlayClick()
    {
        if (UIClickSfx.Instance != null)
            UIClickSfx.Instance.PlayImgui();
    }
    public static bool InputLocked
    {
        get => _inputLocked;
        private set
        {
            if (_inputLocked == value) return;
            _inputLocked = value;
            DLog.DevOnly("[Menu] InputLocked = " + value);
        }
    }
    void Awake()
    {
        tutorialsEnabled = PlayerPrefs.GetInt(TutorialsKey, 1) == 1;
        _fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        _resIndex = Mathf.Clamp(PlayerPrefs.GetInt(ResIndexKey, GuessCurrentResIndex()), 0, _res.Length - 1);
        _master = PlayerPrefs.GetFloat(MasterVolKey, 1f);
        _music = PlayerPrefs.GetFloat(MusicVolKey, 1f);
        AudioListener.volume = Mathf.Clamp01(_master);
        ApplyResolution(_resIndex, _fullscreen);
    }
    void Update()
    {
        InputLocked = showMenu;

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
        // Close button style: copy base button styling but allow overrides
        _closeButton = new GUIStyle(_button);

        // Optional: different background sprite just for close button
        var cn = TexFromSprite(closeButtonSprite);
        if (cn != null)
        {
            _closeButton.normal.background = cn;
            _closeButton.hover.background = cn;
            _closeButton.active.background = cn;
            _closeButton.onNormal.background = cn;
            _closeButton.onHover.background = cn;
            _closeButton.onActive.background = cn;
        }
        // Text alignment + offset for the X
        _closeButton.alignment = TextAnchor.MiddleCenter;
        _closeButton.contentOffset = closeButtonTextOffset;

        // Panel background
        var panelTex = TexFromSprite(panelSprite);
        if (panelTex != null)
        {
            _panel.normal.background = panelTex;
            _panel.padding = new RectOffset(12, 12, 12, 12);
            _panel.border = new RectOffset(12, 12, 12, 12); 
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
        _label.hover.textColor = textColor;
        _label.active.textColor = textColor;
        _label.focused.textColor = textColor;

        _toggle.normal.textColor = textColor;
        _toggle.onNormal.textColor = textColor;
        _toggle.hover.textColor = textColor;
        _toggle.onHover.textColor = textColor;
        _toggle.active.textColor = textColor;
        _toggle.onActive.textColor = textColor;

        // Buttons (keep hover/active color change)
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
        // Text offset inside button
        _button.contentOffset = buttonTextOffset;
    }
    void OnGUI()
    {
        InputLocked = showMenu;
        if (!showMenu) return;

        EnsureStyles();
        GUI.depth = guiDepth;
        // Grow the panel when Options is open
        var currentSize = (_page == Page.Options) ? optionsSize : size;
        var r = GetAnchoredRect(currentSize, anchor, offset);
        DrawOutsideClickBlockers(r);

        if (showCloseButton)
        {
            Rect closeRect = new Rect(
                r.x + r.width - closeButtonSize.x + closeButtonOffset.x,
                r.y + closeButtonOffset.y,
                closeButtonSize.x,
                closeButtonSize.y
            );
            Color prevGuiColor = GUI.color;               // affects button background (sprite tint)
            Color prevContentColor = GUI.contentColor;    // affects text color ("X")

            GUI.color = closeButtonTint;                  // e.g. Color.white = no tint
            GUI.contentColor = closeButtonTextColor;      // color of the "X"
            if (GUI.Button(closeRect, closeButtonText, _closeButton))
            {
                PlayClick();
                showMenu = false;
                _page = Page.Main;
            }
            GUI.color = prevGuiColor;
            GUI.contentColor = prevContentColor;
        }
        // Panel area (for background & clipping)
        GUILayout.BeginArea(r, GUIContent.none, _panel);
        if (layout == LayoutMode.AutoVertical) DrawAutoLayout(r);
        else DrawAbsoluteLayout(r);
        GUILayout.EndArea();
        // Draw helper text (simple, static color, adjustable size)
        if (!string.IsNullOrEmpty(helperText))
        {
            GUIStyle helperStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = helperTextFontSize,
                alignment = TextAnchor.UpperCenter 
            };

            // Apply custom font and color (static, no hover tint)
            if (helperTextFont != null)
                helperStyle.font = helperTextFont;

            helperStyle.normal.textColor =
            helperStyle.hover.textColor =
            helperStyle.active.textColor =
            helperStyle.focused.textColor = helperTextColor;

            float lineHeight = helperTextFontSize + 6;
            int lineCount = helperText.Split('\n').Length;
            float totalHeight = lineHeight * lineCount;

            GUI.Label(
                new Rect(
                    r.x + helperTextOffset.x,
                    r.yMax + helperTextOffset.y,
                    r.width,
                    totalHeight
                ),
                helperText,
                helperStyle
            );
        }
    }
    void OnDisable()
    {
        InputLocked = false; // safety if this component gets disabled/destroyed
    }
    // ---------- Layout Implementations ----------
    void DrawAutoLayout(Rect panelRect)
    {
        float x0 = auto.padding;
        float y = auto.padding;
        float width = panelRect.width - auto.padding * 2f;
        var itemW = width - auto.contentIndent;
        float ix = AlignX(x0 + auto.contentIndent, itemW, itemW, auto.itemAlignment);
        if (_page == Page.Main)
        {
            // Options
            if (GUI.Button(new Rect(ix, y, itemW, auto.itemHeight), "Options", _button))
            {
                PlayClick();
                _page = Page.Options;
            }
                
            y += auto.itemHeight + auto.spacing;

            bool inShop = gameController != null && gameController.IsInShopPhase;

            // Save Game (enabled only in shop)
            GUI.enabled = inShop;
            if (GUI.Button(new Rect(ix, y, itemW, auto.itemHeight), "Save Game", _button))
            {
                PlayClick();
                TrySaveGame();
            }
            y += auto.itemHeight + auto.spacing;

            // Restore enabled state for the rest of the buttons
            GUI.enabled = true;

            // Back to Main Menu
            if (GUI.Button(new Rect(ix, y, itemW, auto.itemHeight), "Back to Main Menu", _button))
            {
                PlayClick();
                LoadMainMenu();
            }
            y += auto.itemHeight + auto.spacing;

            // Quit
            if (GUI.Button(new Rect(ix, y, itemW, auto.itemHeight), "Quit Game", _button))
            {
                PlayClick();
                QuitGame();
            }

        }
        else // Options page
        {
            // Fullscreen toggle
            bool fs = GUI.Toggle(new Rect(ix, y, itemW, auto.itemHeight), _fullscreen, " Fullscreen", _toggle);
            if (fs != _fullscreen)
            {
                _fullscreen = fs;
                ApplyResolution(_resIndex, _fullscreen);
                SaveOpt(FullscreenKey, _fullscreen ? 1 : 0);
            }
            y += auto.itemHeight + auto.spacing;

            // Resolution label
            GUI.Label(new Rect(ix, y, itemW, auto.itemHeight), "Resolution (16:9):", _label);
            y += auto.itemHeight + 2;

            // < > selector (replaces dropdown)
            Rect selector = new Rect(ix, y, itemW, auto.itemHeight);
            DrawResolutionSelector(selector);
            y += auto.itemHeight + auto.spacing;
            // If dropdown is open, reserve its space so controls below don’t overlap
            if (_resDropdownOpen)
            {
                float itemH = Mathf.Max(22f, _button.fixedHeight > 0 ? _button.fixedHeight : 22f);
                float totalH = _res.Length * itemH;
                float listH = Mathf.Min(dropdownMaxHeight, totalH) + 2f; // +2 for the tiny gap
                y += listH + auto.spacing;
            }

            // Master Volume
            GUI.Label(new Rect(ix, y, itemW, auto.itemHeight), $"Master Volume: {(int)Mathf.Round(_master * 100)}%", _label);
            y += auto.itemHeight - 8f;
            float m = GUI.HorizontalSlider(new Rect(ix, y, itemW, 18f), _master, 0f, 1f);
            if (!Mathf.Approximately(m, _master))
            {
                _master = m;
                AudioListener.volume = Mathf.Clamp01(_master);
                SaveOpt(MasterVolKey, _master);
            }
            y += 22f + auto.spacing;

            // Music Volume
            GUI.Label(new Rect(ix, y, itemW, auto.itemHeight), $"Music Volume: {(int)Mathf.Round(_music * 100)}%", _label);
            y += auto.itemHeight - 8f;
            float mu = GUI.HorizontalSlider(new Rect(ix, y, itemW, 18f), _music, 0f, 1f);
            if (!Mathf.Approximately(mu, _music))
            {
                _music = mu;
                SaveOpt(MusicVolKey, _music);
            }
            y += 22f + auto.spacing;

            // Back
            if (GUI.Button(new Rect(ix, y, itemW, auto.itemHeight), "Back", _button))
            {
                _page = Page.Main;
                PlayClick();
            }
        }
    }
    void DrawAbsoluteLayout(Rect panelRect)
    {
        var s = absolute.elementSize;
        if (_page == Page.Main)
        {
            var rOpt = new Rect(absolute.optionsPos.x, absolute.optionsPos.y, s.x, s.y);
            if (GUI.Button(rOpt, "Options", _button))
            {
                PlayClick();
                _page = Page.Options;
            }
            bool inShop = gameController != null && gameController.IsInShopPhase;

            // Restore default enabled
            GUI.enabled = true;

            var rMain = new Rect(absolute.mainMenuPos.x, absolute.mainMenuPos.y, s.x, s.y);
            if (GUI.Button(rMain, "Back to Main Menu", _button))
            {
                PlayClick();
                LoadMainMenu();
            } 

            var rQuit = new Rect(absolute.quitPos.x, absolute.quitPos.y, s.x, s.y);
            if (GUI.Button(rQuit, "Quit Game", _button))
            {
                PlayClick();
                QuitGame();
            }
        }
        else // Options page (absolute)
        {
            var rFSToggle = new Rect(
            absolute.optFullscreenTogglePos.x,
            absolute.optFullscreenTogglePos.y,
            absolute.optFullscreenToggleSize.x,
            absolute.optFullscreenToggleSize.y);
            bool fs = GUI.Toggle(rFSToggle, _fullscreen, GUIContent.none, _toggle);
            if (fs != _fullscreen)
            {
                _fullscreen = fs;
                ApplyResolution(_resIndex, _fullscreen);
                SaveOpt(FullscreenKey, _fullscreen ? 1 : 0);
            }
            // Draw the "Fullscreen" text at its own editable position
            GUI.Label(
                new Rect(absolute.optFullscreenLabelPos.x, absolute.optFullscreenLabelPos.y, 300f, absolute.elementSize.y),
                "Fullscreen",
                _label
            );

            // Resolution title
            GUI.Label(
                new Rect(absolute.optResTitlePos.x, absolute.optResTitlePos.y,
                        absolute.elementSize.x + 140f, absolute.elementSize.y),
                "Resolution:", _label);
            // Left arrow (<)
            Rect resLeft = new Rect(
                absolute.optResLeftPos.x, absolute.optResLeftPos.y,
                absolute.optResArrowSize.x, absolute.optResArrowSize.y);
            if (GUI.Button(resLeft, "<", _button))
            {
                _resIndex = (_resIndex + 1) % _res.Length;
                ApplyResolution(_resIndex, _fullscreen);
                SaveOpt(ResIndexKey, _resIndex);
                PlayClick();
            }
            // Label (current resolution)
            GUI.Label(
                new Rect(absolute.optResLabelPos.x, absolute.optResLabelPos.y,
                        absolute.optResLabelWidth, absolute.elementSize.y),
                _res[_resIndex].label, _label);
            // Right arrow (>)
            Rect resRight = new Rect(
                absolute.optResRightPos.x, absolute.optResRightPos.y,
                absolute.optResArrowSize.x, absolute.optResArrowSize.y);
            if (GUI.Button(resRight, ">", _button))
            {
                _resIndex = (_resIndex - 1 + _res.Length) % _res.Length;
                ApplyResolution(_resIndex, _fullscreen);
                SaveOpt(ResIndexKey, _resIndex);
                PlayClick();
            }
            // Master
            GUI.Label(
                new Rect(absolute.optMasterLabelPos.x, absolute.optMasterLabelPos.y, 400f, s.y),
                $"Master: {(int)Mathf.Round(_master * 100)}%", _label);
            float m = GUI.HorizontalSlider(
                new Rect(absolute.optMasterSliderPos.x, absolute.optMasterSliderPos.y,
                        absolute.optMasterSliderSize.x, absolute.optMasterSliderSize.y), _master, 0f, 1f);
            if (!Mathf.Approximately(m, _master))
            {
                _master = m;
                AudioListener.volume = Mathf.Clamp01(_master);
                SaveOpt(MasterVolKey, _master);
            }
            // Music
            GUI.Label(new Rect(absolute.optMusicLabelPos.x, absolute.optMusicLabelPos.y, 400f, s.y),
                $"Music: {(int)Mathf.Round(_music * 100)}%", _label);
            float mu = GUI.HorizontalSlider(
                new Rect(absolute.optMusicSliderPos.x, absolute.optMusicSliderPos.y,
                        absolute.optMusicSliderSize.x, absolute.optMusicSliderSize.y), _music, 0f, 1f);
            if (!Mathf.Approximately(mu, _music))
            {
                _music = mu;
                SaveOpt(MusicVolKey, _music);
            }
            // Back
            var rBack = new Rect(absolute.optBackPos.x, absolute.optBackPos.y, s.x, s.y);
            if (GUI.Button(rBack, "Back", _button))
            {
                PlayClick();
                _page = Page.Main;
            }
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
            case Anchor.TopLeft: x = off.x; y = off.y; break;
            case Anchor.TopRight: x = Screen.width - sz.x - off.x; y = off.y; break;
            case Anchor.BottomLeft: x = off.x; y = Screen.height - sz.y - off.y; break;
            case Anchor.BottomRight: x = Screen.width - sz.x - off.x; y = Screen.height - sz.y - off.y; break;
            case Anchor.Center: x = (Screen.width - sz.x) * 0.5f; y = (Screen.height - sz.y) * 0.5f; break;
        }
        return new Rect(x, y, sz.x, sz.y);
    }
    Texture2D TexFromSprite(Sprite s)
    {
        if (s == null) return null;
        return s.texture;
    }
    void LoadMainMenu()
    {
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
    void ApplyResolution(int idx, bool fullscreen)
    {
        idx = Mathf.Clamp(idx, 0, _res.Length - 1);
        var r = _res[idx];
        Screen.SetResolution(r.w, r.h, fullscreen);
    }
    int GuessCurrentResIndex()
    {
        int best = 0;
        int cw = Screen.width, ch = Screen.height;
        int bestDiff = int.MaxValue;
        for (int i = 0; i < _res.Length; i++)
        {
            int d = Mathf.Abs(_res[i].w - cw) + Mathf.Abs(_res[i].h - ch);
            if (d < bestDiff) { best = i; bestDiff = d; }
        }
        return best;
    }
    GUIContent[] GetResLabels()
    {
        var a = new GUIContent[_res.Length];
        for (int i = 0; i < _res.Length; i++) a[i] = new GUIContent(_res[i].label);
        return a;
    }
    void DrawResolutionSelector(Rect area)
    {
        float arrowW = 28f;
        float spacing = 4f;
        float labelW = area.width - (arrowW * 2 + spacing * 2);
        float x = area.x;

        // Left arrow
        Rect left = new Rect(x, area.y, arrowW, area.height);
        if (GUI.Button(left, "<", _button))
        {
            _resIndex = (_resIndex - 1 + _res.Length) % _res.Length;
            ApplyResolution(_resIndex, _fullscreen);
            SaveOpt(ResIndexKey, _resIndex);
        }
        x += arrowW + spacing;

        // Label (current resolution)
        Rect label = new Rect(x, area.y, labelW, area.height);
        GUI.Label(label, _res[_resIndex].label, _label);
        x += labelW + spacing;

        // Right arrow
        Rect right = new Rect(x, area.y, arrowW, area.height);
        if (GUI.Button(right, ">", _button))
        {
            _resIndex = (_resIndex + 1) % _res.Length;
            ApplyResolution(_resIndex, _fullscreen);
            SaveOpt(ResIndexKey, _resIndex);
        }
    }
    void SaveOpt(string key, int value) { PlayerPrefs.SetInt(key, value); PlayerPrefs.Save(); }
    void SaveOpt(string key, float value) { PlayerPrefs.SetFloat(key, value); PlayerPrefs.Save(); }
    void DrawOutsideClickBlockers(Rect panelRect)
    {
        Rect top = new Rect(0, 0, Screen.width, Mathf.Max(0, panelRect.y));
        Rect left = new Rect(0, panelRect.y, Mathf.Max(0, panelRect.x), panelRect.height);
        Rect right = new Rect(panelRect.xMax, panelRect.y, Mathf.Max(0, Screen.width - panelRect.xMax), panelRect.height);
        Rect bottom = new Rect(0, panelRect.yMax, Screen.width, Mathf.Max(0, Screen.height - panelRect.yMax));

        GUIStyle none = GUIStyle.none;
        GUI.Button(top, GUIContent.none, none);
        GUI.Button(left, GUIContent.none, none);
        GUI.Button(right, GUIContent.none, none);
        GUI.Button(bottom, GUIContent.none, none);
    }
    public void OpenMenuFromMain()
    {
        showMenu = true;
    }
    void TrySaveGame()
    {
        if (gameController == null)
        {
            DLog.EditorAndDev("[Menu] Cannot save: GameController reference not set on GameMenuOverlay.");
            return;
        }

        gameController.OnSaveButtonClicked();
    }
}

