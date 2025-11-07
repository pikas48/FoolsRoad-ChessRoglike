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
    public Vector2 arrowSize = new Vector2(28, 24);
    public Vector2 numberSize = new Vector2(28, 24);
    public int numberFontSize = 16;

    [Header("Tooltip")]
    public float tooltipWidth = 260f;
    public Vector2 tooltipOffset = new Vector2(12, 12);
    public Color tooltipBg = new Color(0f, 0f, 0f, 0.75f);
    public Color tooltipText = Color.white;
    public int tooltipTitleSize = 16, tooltipBodySize = 14;

    [Header("Data")]
    public List<AchievementEntry> items = new List<AchievementEntry>();

    int page = 0;            // 0-based page index
    int hoverIndex = -1;     // absolute index (in items)

    void Update()
    {
        if (Input.GetKeyDown(toggleKey)) show = !show;
    }

    void OnGUI()
    {
        if (!show) return;
        GUI.depth = guiDepth;

        // anchor top-left (like your sketch)
        Rect panel = new Rect(offset.x, offset.y, size.x, size.y);
        GUI.Box(panel, GUIContent.none); // simple background

        // Draw grid of 6 (3x2)
        int perPage = columns * rows; // 6
        int total = items.Count;
        int pages = Mathf.Max(1, Mathf.CeilToInt(total / (float)perPage));
        page = Mathf.Clamp(page, 0, pages - 1);

        // grid top-left inside panel
        float gx = panel.x + gridPadding.x;
        float gy = panel.y + gridPadding.y;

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
            GUI.Label(inner, string.IsNullOrEmpty(a.title) ? a.id : a.title, lbl);
        }

        GUI.color = old;
    }

    void DrawPagingBar(Rect panel, int pages)
    {
        float y = panel.yMax - pagingYFromBottom;

        // left arrow
        Rect left = new Rect(panel.x + 24, y, arrowSize.x, arrowSize.y);
        if (GUI.Button(left, "<")) { page = Mathf.Max(0, page - 1); }

        // page numbers
        var numStyle = new GUIStyle(GUI.skin.button) { fontSize = numberFontSize };
        float nx = left.xMax + 10f;
        for (int p = 0; p < pages; p++)
        {
            Rect n = new Rect(nx, y, numberSize.x, numberSize.y);
            // bold/current page look: draw as label with angle brackets like <1>
            if (p == page)
            {
                GUI.Label(n, "<" + (p + 1).ToString() + ">", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = numberFontSize });
            }
            else
            {
                if (GUI.Button(n, (p + 1).ToString(), numStyle)) page = p;
            }
            nx += numberSize.x + 6f;
        }

        // right arrow
        Rect right = new Rect(nx + 10f, y, arrowSize.x, arrowSize.y);
        if (GUI.Button(right, ">")) { page = Mathf.Min(pages - 1, page + 1); }
    }

    void DrawTooltip(AchievementEntry a)
    {
        string title = string.IsNullOrEmpty(a.title) ? a.id : a.title;
        string body  = a.description ?? "";

        float w = tooltipWidth;
        Vector2 m = Event.current.mousePosition + tooltipOffset;

        var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = tooltipTitleSize, fontStyle = FontStyle.Bold, wordWrap = true };
        var bodyStyle  = new GUIStyle(GUI.skin.label) { fontSize = tooltipBodySize,  wordWrap = true };

        float th = titleStyle.CalcHeight(new GUIContent(title), w - 16);
        float bh = bodyStyle.CalcHeight(new GUIContent(body), w - 16);
        float h = 12 + th + 4 + bh + 12;

        float x = m.x, y = m.y;
        if (x + w > Screen.width)  x = Screen.width  - w - 6;
        if (y + h > Screen.height) y = Screen.height - h - 6;

        // background
        var old = GUI.color;
        GUI.color = tooltipBg;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = old;

        // text
        Rect inner = new Rect(x + 8, y + 8, w - 16, h - 16);
        titleStyle.normal.textColor = tooltipText;
        bodyStyle.normal.textColor  = tooltipText;

        GUI.Label(new Rect(inner.x, inner.y, inner.width, th), title, titleStyle);
        GUI.Label(new Rect(inner.x, inner.y + th + 4, inner.width, bh), body, bodyStyle);
    }

    // Public helpers so your other menus can open/close
    public void Open()  { show = true; }
    public void Close() { show = false; }
    public void Toggle(){ show = !show; }
}
