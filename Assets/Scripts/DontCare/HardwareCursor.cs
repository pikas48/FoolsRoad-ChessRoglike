using UnityEngine;

public class HardwareCursor : MonoBehaviour
{
    public Sprite idleSprite;
    public Sprite clickSprite;
    public Sprite dragSprite;

    [Header("Cursor scale (integer for pixel art)")]
    [Min(1)] public int scale = 2;

    [Header("Hotspot in pixels for the ORIGINAL sprite size")]
    public Vector2 hotspot = Vector2.zero;

    // Use ForceSoftware for crisp pixel cursor
    public CursorMode mode = CursorMode.ForceSoftware;

    Texture2D idleTex, clickTex, dragTex;
    Texture2D current;

    void Awake()
    {
        idleTex  = idleSprite  ? MakeCursorTex(idleSprite)  : null;
        clickTex = clickSprite ? MakeCursorTex(clickSprite) : null;
        dragTex  = dragSprite  ? MakeCursorTex(dragSprite)  : null;
    }

    void Start()
    {
        Cursor.visible = true;
        Set(idleTex);
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0)) Set(clickTex);
        else if (Input.GetMouseButton(0)) Set(dragTex);
        else if (Input.GetMouseButtonUp(0)) Set(idleTex);
    }

    void Set(Texture2D tex)
    {
        if (!tex || tex == current) return; // avoid spamming SetCursor
        current = tex;

        Vector2 scaledHotspot = hotspot * scale;
        Cursor.SetCursor(tex, scaledHotspot, mode);
    }

    Texture2D MakeCursorTex(Sprite sprite)
    {
        var tex = SpriteToTexture(sprite);
        if (scale > 1) tex = UpscaleNearest(tex, scale);
        return tex;
    }

    static Texture2D SpriteToTexture(Sprite sprite)
    {
        var rect = sprite.rect;
        var src = sprite.texture;

        var pixels = src.GetPixels(
            Mathf.RoundToInt(rect.x),
            Mathf.RoundToInt(rect.y),
            Mathf.RoundToInt(rect.width),
            Mathf.RoundToInt(rect.height)
        );

        var tex = new Texture2D(
            Mathf.RoundToInt(rect.width),
            Mathf.RoundToInt(rect.height),
            TextureFormat.RGBA32,
            false
        );

        tex.SetPixels(pixels);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.anisoLevel = 0;
        tex.Apply(false, false);

        return tex;
    }

    static Texture2D UpscaleNearest(Texture2D src, int s)
    {
        int w = src.width * s;
        int h = src.height * s;

        var dst = new Texture2D(w, h, TextureFormat.RGBA32, false);
        dst.filterMode = FilterMode.Point;
        dst.wrapMode = TextureWrapMode.Clamp;
        dst.anisoLevel = 0;

        var srcPx = src.GetPixels32();
        var dstPx = new Color32[w * h];

        for (int y = 0; y < h; y++)
        {
            int sy = y / s;
            int srcRow = sy * src.width;
            int dstRow = y * w;

            for (int x = 0; x < w; x++)
            {
                int sx = x / s;
                dstPx[dstRow + x] = srcPx[srcRow + sx];
            }
        }

        dst.SetPixels32(dstPx);
        dst.Apply(false, false);
        return dst;
    }
}
