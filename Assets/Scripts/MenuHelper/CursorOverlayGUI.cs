using UnityEngine;

// Draws a UI copy of the current cursor (from SpriteRendererCursor) ABOVE IMGUI,
// without hiding the original world-space sprite.
public class CursorOverlayGUI : MonoBehaviour
{
    [Header("Source (required)")]
    public SpriteRendererCursor source;   // drag your existing SpriteRendererCursor here

    [Header("Visual")]
    [Tooltip("Extra scale for the overlay copy (1 = same pixel size as sprite source).")]
    public float scale = 1f;
    [Header("Visibility Gates")]
    public bool onlyWhenAnyMenuOpen = true; // (set true in Inspector)
    [Tooltip("Pivot within the overlay sprite (0..1). 0.5,0.5 is center.")]
    public Vector2 pivot01 = new Vector2(0.5f, 0.5f);

    [Tooltip("If true, only draw the overlay when the menu is open.")]
    public bool onlyWhenMenuOpen = false;

    void OnGUI()
    {
        if (!source || !source.cursorRenderer || !source.cursorRenderer.sprite) return;
        if (onlyWhenAnyMenuOpen && !(GameMenuOverlay.InputLocked || AchievementsOverlayPaged.InputLocked))
        return;

        // Draw on top of other IMGUI
        GUI.depth = -10000;

        var spr = source.cursorRenderer.sprite;
        var tex = spr.texture;
        if (!tex) return;

        // Mouse position in GUI space
        Vector2 mp = Event.current.mousePosition;

        // Use the sprite's rect in its texture (supports atlases)
        Rect tr = spr.textureRect; // pixel rect within the texture
        Vector2 size = tr.size * scale; // pixel size

        // Position with pivot
        Rect r = new Rect(mp.x - size.x * pivot01.x, mp.y - size.y * pivot01.y, size.x, size.y);

        // UVs for the sprite region
        Rect uv = new Rect(
            tr.x / tex.width,
            tr.y / tex.height,
            tr.width / tex.width,
            tr.height / tex.height
        );

        // Draw the sprite region as a texture (supports alpha)
        GUI.DrawTextureWithTexCoords(r, tex, uv, true);
    }
}
