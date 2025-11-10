using UnityEngine;
using System.Collections.Generic;

public class AchievementsOverlayPaged : MonoBehaviour
{
    [System.Serializable]
    public class AchievementEntry
    {
        // Must match your AchievementIds constant name, e.g., "POWER_OF_MANY"
        public string id;
        public string title;              // shown on hover; fallback to id if empty
        [TextArea(2,6)] public string description;
        public Texture2D icon;            // optional; draws a label if null
    }

    [Header("Open / Close")]
    public bool show = false;
    public KeyCode toggleKey = KeyCode.F3;

    [Header("Background")]
    public Sprite backgroundSprite;    // assign a sprite in Inspector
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
        // ---------------- FONTS (Inspector) ----------------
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
    // ---- cached GUIStyles so we don’t recreate every frame ----
    GUIStyle _cellTitle, _pageNumberBtn, _pageNumberLbl, _tooltipTitle, _tooltipBody;
    bool _stylesReady;
    [Header("Paging — Active page lift")]
    public float activeLift = 6f;          // how many pixels to raise the active page
    public float activeExtraHeight = 4f;   // extra height so it won’t clip

    int page = 0;            // 0-based page index
    int hoverIndex = -1;     // absolute index (in items)
    public static bool InputLocked { get; private set; }  // like GameMenuOverlay
    void Update()
    {
        if (Input.GetKeyDown(toggleKey)) show = !show;
        InputLocked = show;
    }
    void OnDisable()
    {
        InputLocked = false;         // safety
    }
    void OnGUI()
    {
        if (!show) return;
        EnsureStyles();
        GUI.depth = guiDepth;

        Rect panel = CenterRect(size);
        panel.x += offset.x;
        panel.y += offset.y;
        DrawBackground(panel);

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

        // paging bar like: "<1> 2 3" (numbers clickable) with arrows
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

        // hit area for hover
        if (r.Contains(Event.current.mousePosition)) hoverIndex = absoluteIndex;

        // small inner rect for icon “button look”
        Rect inner = new Rect(r.x, r.y, r.width, r.height);
        GUI.Box(inner, GUIContent.none);

        // draw icon or fallback text
        var old = GUI.color;
        GUI.color = unlocked ? Color.white : lockedTint;

        if (a.icon)
        {
            // center the icon
            Rect iconRect = new Rect(
                inner.x + 8, inner.y + 8,
                inner.width - 16, inner.height - 16
            );
            GUI.DrawTexture(iconRect, a.icon, ScaleMode.ScaleToFit, true);
        }
        else
        {
            // simple label if no icon
            var lbl = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            GUI.Label(inner, string.IsNullOrEmpty(a.title) ? a.id : a.title, _cellTitle);
        }

        GUI.color = old;
    }
    void DrawPagingBar(Rect panel, int pages)
    {
        // Compute total width of the paging group to center it if requested
        float totalNumbersWidth = pages * numberSize.x + (pages - 1) * 6f; // numbers + gaps
        float totalWidth = arrowSize.x + 10f + totalNumbersWidth + 10f + arrowSize.x;

        float startX = centerPagingHorizontally
            ? panel.x + (panel.width - totalWidth) * 0.5f
            : panel.x + pagingXFromLeft;
        float y = panel.yMax - pagingYFromBottom;

        // Left arrow at editable X
        Rect left = new Rect(startX, y, arrowSize.x, arrowSize.y);
        if (GUI.Button(left, "<")) { page = Mathf.Max(0, page - 1); }

        // Page numbers start after left arrow
        float nx = left.xMax + 10f;
        for (int p = 0; p < pages; p++)
        {
            Rect n = new Rect(nx, y, numberSize.x, numberSize.y);
            if (p == page)
            {
                // expand and lift the rect so the glyph isn't cut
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
                if (GUI.Button(n, (p + 1).ToString(), _pageNumberBtn)) page = p;
                GUI.color = old;
            }
            nx += numberSize.x + 6f;
        }

        // Right arrow after the last number
        Rect right = new Rect(nx + 10f, y, arrowSize.x, arrowSize.y);
        if (GUI.Button(right, ">")) { page = Mathf.Min(pages - 1, page + 1); }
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

        // Cell title (used when icon is missing)
        _cellTitle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            fontSize = gridTitleSize
        };
        _cellTitle.normal.textColor = gridTitleColor;
        if (gridTitleFont) _cellTitle.font = gridTitleFont;

        // Page numbers (buttons for inactive pages)
        _pageNumberBtn = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = pageNumberSize
        };
        if (pageNumberFont) _pageNumberBtn.font = pageNumberFont;

        // Page number label (active page "<1>")
        _pageNumberLbl = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = pageNumberSize,
            fontStyle = FontStyle.Bold
        };
        _pageNumberLbl.normal.textColor = pageNumberActiveColor;
        _pageNumberLbl.clipping = TextClipping.Overflow;   // don’t crop the top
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
    }
    // Public helpers so your other menus can open/close
    public void Open()  { show = true; }
    public void Close() { show = false; }
    public void Toggle(){ show = !show; }
}
