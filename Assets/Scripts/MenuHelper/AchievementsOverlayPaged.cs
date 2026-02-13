using UnityEngine;
using System.Collections.Generic;

public class AchievementsOverlayPaged : MonoBehaviour
{
    [System.Serializable]
    public class AchievementEntry
    {
        public string id;
        public string title;              // shown on hover; fallback to id if empty
        [TextArea(2,6)] public string description;
        public Texture2D icon;            // optional; draws a label if null
        [Tooltip("Sprite drawn as the cell background (atlas OK).")]
        public Sprite background;
        [Tooltip("Optional foreground icon drawn on top (centered).")]
        public Texture2D foregroundIcon;
        [Tooltip("Inset of content inside the background sprite (L,R,T,B).")]
        public Vector4 contentPadding = new Vector4(8, 8, 8, 8); // L,R,T,B
    }
    [Header("Open / Close")]
    public bool show = false;
    public KeyCode toggleKey = KeyCode.F3;
    
    [Header("Background")]
    public Sprite backgroundSprite;
    public Color backgroundColor = Color.white;
    
    [Header("Panel")]
    public Vector2 size = new Vector2(420, 360);
    public Vector2 offset = new Vector2(16, 16); // top-left offset
    public int guiDepth = 0;
    
    [Header("Grid (6 per page => 3x2)")]
    public int columns = 3;
    public int rows = 2;
    public Vector2 cellSize = new Vector2(96, 80); // width x height of each slot
    public Vector2 cellSpacing = new Vector2(12, 12);
    public Vector2 gridPadding = new Vector2(24, 24); // inside panel
    public Color lockedTint = new Color(1,1,1,0.35f);
    
    [Header("Paging Bar")]
    public float pagingYFromBottom = 36f;   // distance from panel bottom
    public float pagingXFromLeft = 24f;
    public Vector2 arrowSize = new Vector2(28, 24);
    public Vector2 numberSize = new Vector2(28, 24);
    public int numberFontSize = 16;
    
    [Header("Tooltip")]
    public float tooltipWidth = 260f;
    public Vector2 tooltipOffset = new Vector2(12, 12);
    public Color tooltipBg = new Color(0f, 0f, 0f, 0.75f);
    public Color tooltipText = Color.white;
    
    [Header("Fonts — Grid titles (cell label when no icon)")]
    public Font gridTitleFont;
    [Range(8, 48)] public int gridTitleSize = 14;
    public Color gridTitleColor = Color.white;
    
    [Header("Fonts — Page numbers")]
    public Font pageNumberFont;
    [Range(8, 48)] public int pageNumberSize = 16;
    public Color pageNumberColor = Color.white;      // for non-selected pages
    public Color pageNumberActiveColor = Color.yellow; // for current page label "<1>"
    
    [Header("Fonts — Tooltip")]
    public Font tooltipTitleFont;
    [Range(8, 48)] public int tooltipTitleSize = 16;
    public Color tooltipTitleColor = Color.white;
    public Font tooltipBodyFont;
    [Range(8, 48)] public int tooltipBodySize = 14;
    public Color tooltipBodyColor = Color.white;
    public bool centerPagingHorizontally = false;
    
    [Header("Data")]
    public List<AchievementEntry> items = new List<AchievementEntry>();

    [Header("Cell visuals")]
    public Color unlockedTint = Color.white;
    public bool drawOutline   = true;
    GUIStyle _cellTitle, _pageNumberBtn, _pageNumberLbl, _tooltipTitle, _tooltipBody, _helperStyle;
    bool _stylesReady;

    [Header("Paging — Active page lift")]
    public float activeLift = 6f;          // how many pixels to raise the active page
    public float activeExtraHeight = 4f;   // extra height so it won’t clip
    int page = 0;            // 0-based page index
    int hoverIndex = -1;     // absolute index (in items)
    static bool _inputLocked;
    public static bool InputLocked { get; private set; }

    [Header("Close Button")]
    public bool showCloseButton = true;
    public Vector2 closeButtonSize = new Vector2(22, 22);
    public Vector2 closeButtonOffset = new Vector2(0, 0); // offset from top-right corner

    [Tooltip("Glyph shown on the close button.")]
    public string closeButtonText = "×";
    public int closeButtonFontSize = 24;

    [Tooltip("Offset the close button text in pixels (x,y).")]
    public Vector2 closeButtonTextOffset = Vector2.zero;

    [Tooltip("Optional custom background just for the close button.")]
    public Texture2D closeButtonBackground;

    [Header("Close Button Color")]
    public Color closeButtonTint = Color.white;       // tints background/control
    public Color closeButtonTextColor = Color.black;  // color of the X

    // internal
    GUIStyle _closeBtn;

    [Header("Helper Text")]
    public string helperText = "F3 to Toggle During game";
    [Tooltip("Position offset for helper text (pixels from panel origin).")]
    public Vector2 helperTextOffset = new Vector2(115, -345);
    [Tooltip("Font used for the helper text. Leave empty to use default GUI font.")]
    public Font helperTextFont;
    [Tooltip("Color of the helper text.")]
    public Color helperTextColor = Color.white;
    [Range(8, 36)]
    [Tooltip("Font size of the helper text.")]
    public int helperTextFontSize = 14;
    GUIStyle _arrowBtn;
    private void OnValidate()
    {
        _stylesReady = false;
    }
    private void PlayClick()
    {
        if (UIClickSfx.Instance != null)
            UIClickSfx.Instance.PlayImgui();
    }
    void Update()
    {
        if (Input.GetKeyDown(toggleKey)) show = !show;
        InputLocked = show;
    }
    void OnDisable()
    {
        InputLocked = false;
    }
    void OnGUI()
    {
        InputLocked = show;
        if (!show) return;
        EnsureStyles();
        GUI.depth = guiDepth;
        Rect panel = CenterRect(size);
        panel.x += offset.x;
        panel.y += offset.y;
        DrawOutsideClickBlockers(panel);
        DrawBackground(panel);
        if (showCloseButton)
        {
            Rect closeRect = new Rect(
                panel.x + panel.width - closeButtonSize.x + closeButtonOffset.x,
                panel.y + closeButtonOffset.y,
                closeButtonSize.x,
                closeButtonSize.y
            );

            // Only tint/color the CLOSE button
            Color prevGuiColor = GUI.color;
            Color prevContentColor = GUI.contentColor;

            GUI.color = closeButtonTint;
            GUI.contentColor = closeButtonTextColor;

            if (GUI.Button(closeRect, closeButtonText, _closeBtn))
            {
                OnClosePressed();
            }

            GUI.color = prevGuiColor;
            GUI.contentColor = prevContentColor;
        }
        // Draw helper text (simple, static color, adjustable size)
        if (!string.IsNullOrEmpty(helperText))
        {
            float hx = panel.x + helperTextOffset.x;
            float hy = panel.yMax + helperTextOffset.y; // relative to bottom of panel

            GUI.Label(
                new Rect(hx, hy, panel.width, helperTextFontSize + 6),
                helperText,
                _helperStyle
            );
        }
        // Draw grid of 6 (3x2)
        int perPage = columns * rows; // 6
        int total = items.Count;
        int pages = Mathf.Max(1, Mathf.CeilToInt(total / (float)perPage));
        page = Mathf.Clamp(page, 0, pages - 1);
        // compute total grid size
        float gridWidth  = columns * cellSize.x + (columns - 1) * cellSpacing.x;
        float gridHeight = rows    * cellSize.y + (rows - 1) * cellSpacing.y;
        // centered inside the panel
        float gx = panel.x + (panel.width  - gridWidth)  * 0.5f;
        float gy = panel.y + (panel.height - gridHeight) * 0.5f;
        // compute start/end indices for this page
        int start = page * perPage;
        int end = Mathf.Min(start + perPage, total);
        hoverIndex = -1;
        for (int idx = start; idx < end; idx++)
        {
            int local = idx - start;
            int col = local % columns;
            int row = local / columns;
            float x = gx + col * (cellSize.x + cellSpacing.x);
            float y = gy + row * (cellSize.y + cellSpacing.y);
            Rect r = new Rect(x, y, cellSize.x, cellSize.y);
            DrawAchievementCell(r, idx);
        }
        // paging bar: "<1> 2 3" 
        DrawPagingBar(panel, pages);
        // tooltip (hover)
        if (hoverIndex >= 0 && hoverIndex < items.Count)
            DrawTooltip(items[hoverIndex]);
    }
    Rect CenterRect(Vector2 size)
    {
        float x = (Screen.width - size.x) * 0.5f;
        float y = (Screen.height - size.y) * 0.5f;
        return new Rect(x, y, size.x, size.y);
    }
    void DrawOutsideClickBlockers(Rect panelRect)
    {
        GUIStyle none = GUIStyle.none;

        // Top strip
        GUI.Button(new Rect(0, 0, Screen.width, Mathf.Max(0, panelRect.y)), GUIContent.none, none);
        // Left strip
        GUI.Button(new Rect(0, panelRect.y, Mathf.Max(0, panelRect.x), panelRect.height), GUIContent.none, none);
        // Right strip
        GUI.Button(new Rect(panelRect.xMax, panelRect.y, Mathf.Max(0, Screen.width - panelRect.xMax), panelRect.height), GUIContent.none, none);
        // Bottom strip
        GUI.Button(new Rect(0, panelRect.yMax, Screen.width, Mathf.Max(0, Screen.height - panelRect.yMax)), GUIContent.none, none);
    }
    void DrawBackground(Rect panel)
    {
        if (backgroundSprite == null)
        {
            GUI.Box(panel, GUIContent.none);
            return;
        }

        GUI.color = backgroundColor;
        GUI.DrawTexture(panel, backgroundSprite.texture, ScaleMode.StretchToFill, true);
        GUI.color = Color.white;
    }
    void DrawAchievementCell(Rect r, int absoluteIndex)
    {
        var a = items[absoluteIndex];
        bool unlocked = !string.IsNullOrEmpty(a.id) && AchievementManager.IsUnlocked(a.id);
        // Hover hit area
        if (r.Contains(Event.current.mousePosition)) hoverIndex = absoluteIndex;
        if (a.background != null)
        {
            DrawSprite(r, a.background, unlocked ? unlockedTint : lockedTint);
        }
        Rect inner = ApplyPadding(r, a.contentPadding);
        Color old = GUI.color;
        GUI.color = unlocked ? Color.white : lockedTint;

        if (a.foregroundIcon != null)
        {
            GUI.DrawTexture(inner, a.foregroundIcon, ScaleMode.ScaleToFit, true);
        }
        else
        {
            // fallback text if no icon provided
            GUI.Label(inner,
                string.IsNullOrEmpty(a.title) ? a.id : a.title,
                _cellTitle);
        }
        GUI.color = old;
    }
    Rect ApplyPadding(Rect r, Vector4 padLRBT)
    {
        // padLRBT = L,R,T,B
        return new Rect(
            r.x + padLRBT.x,
            r.y + padLRBT.z,
            r.width - (padLRBT.x + padLRBT.y),
            r.height - (padLRBT.z + padLRBT.w)
        );
    }
    void DrawSprite(Rect target, Sprite sprite, Color tint)
    {
        if (sprite == null) return;

        Texture2D tex = sprite.texture;
        Rect tr = sprite.textureRect;

        // Normalized UVs for atlas support
        Rect uv = new Rect(
            tr.x / tex.width,
            tr.y / tex.height,
            tr.width / tex.width,
            tr.height / tex.height
        );

        Color old = GUI.color;
        GUI.color = tint;

        GUI.DrawTextureWithTexCoords(target, tex, uv, true);

        GUI.color = old;
    }
    void DrawPagingBar(Rect panel, int pages)
    {
        float totalNumbersWidth = pages * numberSize.x + (pages - 1) * 6f; // numbers + gaps
        float totalWidth = arrowSize.x + 10f + totalNumbersWidth + 10f + arrowSize.x;

        float startX = centerPagingHorizontally
            ? panel.x + (panel.width - totalWidth) * 0.5f
            : panel.x + pagingXFromLeft;
        float y = panel.yMax - pagingYFromBottom;

        // Left arrow at editable X
        Rect left = new Rect(startX, y, arrowSize.x, arrowSize.y);
        if (GUI.Button(left, "<", _arrowBtn)) 
        { 
            PlayClick();
            page = Mathf.Max(0, page - 1); 
        }

        // Page numbers start after left arrow
        float nx = left.xMax + 10f;
        for (int p = 0; p < pages; p++)
        {
            Rect n = new Rect(nx, y, numberSize.x, numberSize.y);
            if (p == page)
            {
                Rect n2 = new Rect(
                    n.x,
                    n.y - activeLift,
                    n.width,
                    n.height + activeLift + activeExtraHeight
                );
                GUI.Label(n2, "<" + (p + 1).ToString() + ">", _pageNumberLbl);
            }
            else
            {
                Color old = GUI.color;
                GUI.color = pageNumberColor;
                if (GUI.Button(n, (p + 1).ToString(), _pageNumberBtn))
                {
                    if (page != p)
                    {
                        PlayClick();
                        page = p;
                    }
                }
                GUI.color = old;
            }
            nx += numberSize.x + 6f;
        }

        // Right arrow after the last number
        Rect right = new Rect(nx + 10f, y, arrowSize.x, arrowSize.y);
        if (GUI.Button(right, ">", _arrowBtn))
        { 
            PlayClick();
            page = Mathf.Min(pages - 1, page + 1); 
        }
    }
    void DrawTooltip(AchievementEntry a)
    {
        string title = string.IsNullOrEmpty(a.title) ? a.id : a.title;
        string body = a.description ?? "";

        float w = tooltipWidth;
        Vector2 m = Event.current.mousePosition + tooltipOffset;

        var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = tooltipTitleSize, fontStyle = FontStyle.Bold, wordWrap = true };
        var bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = tooltipBodySize, wordWrap = true };

        float th = _tooltipTitle.CalcHeight(new GUIContent(title), w - 16);
        float bh = _tooltipBody.CalcHeight(new GUIContent(body), w - 16);
        float h = 12 + th + 4 + bh + 12;

        float x = m.x, y = m.y;
        if (x + w > Screen.width) x = Screen.width - w - 6;
        if (y + h > Screen.height) y = Screen.height - h - 6;

        // background
        var old = GUI.color;
        GUI.color = tooltipBg;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = old;

        // text
        Rect inner = new Rect(x + 8, y + 8, w - 16, h - 16);
        titleStyle.normal.textColor = tooltipText;
        bodyStyle.normal.textColor = tooltipText;

        GUI.Label(new Rect(inner.x, inner.y, inner.width, th), title, _tooltipTitle);
        GUI.Label(new Rect(inner.x, inner.y + th + 4, inner.width, bh), body, _tooltipBody);
    }
    void EnsureStyles()
    {
        if (_stylesReady) return;
        _stylesReady = true;

        _closeBtn = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = closeButtonFontSize,
            padding = new RectOffset(0, 0, 0, 0),
            margin  = new RectOffset(0, 0, 0, 0),
            contentOffset = closeButtonTextOffset
        };

        if (closeButtonBackground != null)
        {
            _closeBtn.normal.background  = closeButtonBackground;
            _closeBtn.hover.background   = closeButtonBackground;
            _closeBtn.active.background  = closeButtonBackground;
            _closeBtn.focused.background = closeButtonBackground;
        }

        // Cell title 
        _cellTitle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            fontSize = gridTitleSize
        };
        _cellTitle.normal.textColor = gridTitleColor;
        _cellTitle.hover.textColor = gridTitleColor;
        _cellTitle.active.textColor = gridTitleColor;
        _cellTitle.focused.textColor = gridTitleColor;
        if (gridTitleFont) _cellTitle.font = gridTitleFont;

        // Page numbers - use LABEL style so there is never a button background
        _pageNumberBtn = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = pageNumberSize,
            padding = new RectOffset(0,0,0,0),
            margin  = new RectOffset(0,0,0,0),
        };
        if (pageNumberFont) _pageNumberBtn.font = pageNumberFont;

        // force same text color for all states
        _pageNumberBtn.normal.textColor  = pageNumberColor;
        _pageNumberBtn.hover.textColor   = pageNumberColor;
        _pageNumberBtn.active.textColor  = pageNumberColor;
        _pageNumberBtn.focused.textColor = pageNumberColor;

        // Arrows - same “text only” style
        _arrowBtn = new GUIStyle(_pageNumberBtn);

        // Page number label (active page "<1>")
        _pageNumberLbl = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = pageNumberSize,
        };
        _pageNumberLbl.normal.textColor = pageNumberActiveColor;
        _pageNumberLbl.clipping = TextClipping.Overflow;
        _pageNumberLbl.alignment = TextAnchor.MiddleCenter;
        if (pageNumberFont) _pageNumberLbl.font = pageNumberFont;

        // Tooltip title/body
        _tooltipTitle = new GUIStyle(GUI.skin.label)
        {
            fontSize = tooltipTitleSize,
            wordWrap = true
        };
        _tooltipTitle.normal.textColor = tooltipTitleColor;
        if (tooltipTitleFont) _tooltipTitle.font = tooltipTitleFont;

        _tooltipBody = new GUIStyle(GUI.skin.label)
        {
            fontSize = tooltipBodySize,
            wordWrap = true
        };
        _tooltipBody.normal.textColor = tooltipBodyColor;
        if (tooltipBodyFont) _tooltipBody.font = tooltipBodyFont;
        
        // Helper text style (static color, no hover tint)
        _helperStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = helperTextFontSize,
            alignment = TextAnchor.UpperCenter
        };

        if (helperTextFont != null)
            _helperStyle.font = helperTextFont;

        // Freeze all states to the same color so hover doesn't change it
        _helperStyle.normal.textColor  = helperTextColor;
        _helperStyle.hover.textColor   = helperTextColor;
        _helperStyle.active.textColor  = helperTextColor;
        _helperStyle.focused.textColor = helperTextColor;
    }
    private void OnClosePressed()
    {
        PlayClick();
        Close(); // uses your existing helper
    }

    // Public helpers so your other menus can open/close
    public void Open()  { show = true; }
    public void Close() { show = false; }
    public void Toggle(){ show = !show; }
}
