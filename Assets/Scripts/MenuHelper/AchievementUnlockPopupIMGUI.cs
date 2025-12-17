using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class AchievementUnlockPopupIMGUI : MonoBehaviour
{
    [Header("Popup visuals")]
    public Sprite backgroundSprite;               // your popup background sprite
    public Color backgroundTint = Color.white;

    [Header("Layout")]
    public Vector2 size = new Vector2(360, 72);   // pixels
    public Vector2 offset = new Vector2(16, 16);  // pixels from corner
    public Anchor anchor = Anchor.TopRight;

    [Header("Text")]
    public Font font;
    [Range(8, 48)] public int fontSize = 18;
    public Color textColor = Color.white;
    public Vector4 textPadding = new Vector4(16, 16, 12, 12); // L,R,T,B

    [Header("Timing")]
    public float fadeIn = 0.15f;
    public float hold = 1.6f;
    public float fadeOut = 0.25f;

    [Header("Behavior")]
    public int guiDepth = -50; // draw above most things (smaller draws later)

    public enum Anchor { TopLeft, TopRight, BottomLeft, BottomRight }

    private readonly Queue<string> _queue = new Queue<string>();
    private string _currentId;
    private float _t0;
    private bool _showing;
    private GUIStyle _labelStyle;
    [Header("Debug")]
    public bool enableDebugHotkey = true;
    public KeyCode debugKey = KeyCode.F8;
    public string debugPopupText = "Popup Test Achievement";
    [Header("Text Anchor (Normalized)")]
    [Tooltip("0..1 inside the popup sprite where text should be centered")]
    public Vector2 textAnchor = new Vector2(0.5f, 0.5f); // middle


    private void Awake()
    {
        _labelStyle = new GUIStyle();
        _labelStyle.alignment = TextAnchor.MiddleLeft;
        _labelStyle.wordWrap = true;
        _labelStyle.fontSize = fontSize;
        if (font) _labelStyle.font = font;
        _labelStyle.normal.textColor = textColor;
    }

    private void OnEnable()
    {
        AchievementManager.OnAchievementUnlocked += OnUnlocked;
    }

    private void OnDisable()
    {
        AchievementManager.OnAchievementUnlocked -= OnUnlocked;
    }

    private void OnUnlocked(string id)
    {
        _queue.Enqueue(id);

        if (!_showing)
            StartNext();
    }

    private void StartNext()
    {
        if (_queue.Count == 0)
        {
            _showing = false;
            _currentId = null;
            return;
        }

        _showing = true;
        _currentId = _queue.Dequeue();
        _t0 = Time.unscaledTime;
    }
    #if UNITY_EDITOR
    [ContextMenu("TEST: Show Popup")]
    private void EditorTestShowPopup()
    {
        TestShow("TEST_ACHIEVEMENT");
    }
    #endif
    public void TestShow(string fakeIdOrName)
    {
        _queue.Enqueue(fakeIdOrName);
        if (!_showing) StartNext();
    }
    private void Update()
    {
        if (enableDebugHotkey && Input.GetKeyDown(debugKey))
        {
            TestShow(debugPopupText);
        }

        if (!_showing) return;

        float elapsed = Time.unscaledTime - _t0;
        float total = fadeIn + hold + fadeOut;

        if (elapsed >= total)
            StartNext();
    }

    private void OnGUI()
    {
        // Keep style updated while editing inspector values
        _labelStyle.fontSize = fontSize;
        if (font) _labelStyle.font = font;
        _labelStyle.normal.textColor = textColor;

        if (!_showing || string.IsNullOrEmpty(_currentId))
            return;

        GUI.depth = guiDepth;

        float elapsed = Time.unscaledTime - _t0;
        float a = EvaluateAlpha(elapsed);

        // fade whole popup
        Color old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, a);

        Rect r = GetAnchoredRect(size, offset, anchor);

        // Background sprite (atlas-safe)
        if (backgroundSprite != null)
        {
            DrawSprite(r, backgroundSprite, backgroundTint);
        }
        else
        {
            GUI.Box(r, GUIContent.none);
        }

        // --- TEXT CENTERED ON VISUAL ANCHOR ---

        // Find anchor position inside sprite rect
        Vector2 anchorPos = new Vector2(
            Mathf.Lerp(r.xMin, r.xMax, textAnchor.x),
            Mathf.Lerp(r.yMin, r.yMax, textAnchor.y)
        );

        // Define text box size (independent of sprite shape)
        float textWidth = r.width * 0.8f;
        float textHeight = r.height * 0.6f;

        // Center the text box on the anchor
        Rect textRect = new Rect(
            anchorPos.x - textWidth * 0.5f,
            anchorPos.y - textHeight * 0.5f,
            textWidth,
            textHeight
        );

        // Center the text itself
        _labelStyle.alignment = TextAnchor.MiddleCenter;
        // Optional: “Achievement Unlocked!” prefix
        string title = GetDisplayName(_currentId);
        GUI.Label(textRect, title, _labelStyle);

        GUI.color = old;
    }

    private float EvaluateAlpha(float elapsed)
    {
        if (elapsed < 0f) return 0f;

        if (elapsed < fadeIn)
            return Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, fadeIn));

        elapsed -= fadeIn;

        if (elapsed < hold)
            return 1f;

        elapsed -= hold;

        if (elapsed < fadeOut)
            return 1f - Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, fadeOut));

        return 0f;
    }

    private Rect GetAnchoredRect(Vector2 sz, Vector2 off, Anchor a)
    {
        float x = 0f, y = 0f;

        switch (a)
        {
            case Anchor.TopLeft:
                x = off.x;
                y = off.y;
                break;
            case Anchor.TopRight:
                x = Screen.width - sz.x - off.x;
                y = off.y;
                break;
            case Anchor.BottomLeft:
                x = off.x;
                y = Screen.height - sz.y - off.y;
                break;
            case Anchor.BottomRight:
                x = Screen.width - sz.x - off.x;
                y = Screen.height - sz.y - off.y;
                break;
        }

        return new Rect(x, y, sz.x, sz.y);
    }

    private Rect ApplyPadding(Rect r, Vector4 padLRBT)
    {
        // L,R,T,B
        return new Rect(
            r.x + padLRBT.x,
            r.y + padLRBT.z,
            r.width - (padLRBT.x + padLRBT.y),
            r.height - (padLRBT.z + padLRBT.w)
        );
    }

    private void DrawSprite(Rect target, Sprite sprite, Color tint)
    {
        Texture2D tex = sprite.texture;
        Rect tr = sprite.textureRect;

        Rect uv = new Rect(
            tr.x / tex.width,
            tr.y / tex.height,
            tr.width / tex.width,
            tr.height / tex.height
        );

        Color old = GUI.color;
        GUI.color = tint * old; // respect current fade alpha

        GUI.DrawTextureWithTexCoords(target, tex, uv, true);

        GUI.color = old;
    }

    // Same mapping style you already use elsewhere
    private string GetDisplayName(string id)
    {
        switch (id)
        {
            case AchievementIds.START_WITH_BASICS: return "Start With Basics";
            case AchievementIds.COMMANDER_MOMENT: return "Commander Moment";
            case AchievementIds.PICK_UP_THE_BLADE: return "Pick Up The Blade";
            case AchievementIds.STEALTH_OPTION_BEST_OPTION: return "Stealth Option Best Option";
            case AchievementIds.DOG_PERSON: return "Dog Person";
            case AchievementIds.IS_THIS_A_BUG: return "Is This A Bug?";
            case AchievementIds.NO_MAN_LEFT_BEHIND: return "No Man Left Behind";
            case AchievementIds.KNIGHT_ARMY: return "Knight Army";
            case AchievementIds.THEY_KNOW_WHAT_TO_DO: return "They Know What To Do";
            case AchievementIds.TOOK_THE_BLADE: return "Took The Blade";
            case AchievementIds.POWER_OF_MANY: return "Power Of Many";
            case AchievementIds.STEALTH_YOUR_WAY_TO_VICTORY: return "Stealth Your Way To Victory";
            case AchievementIds.CLOWNING_TIME: return "Clowning Time";
            case AchievementIds.THE_END: return "The End";
            case AchievementIds.BUSHMASTER: return "Bushmaster";
            case AchievementIds.RELEASE_THE_HOUNDS: return "Release The Hounds";
            case AchievementIds.VET_CLINIC: return "Vet Clinic";
            default: return id;
        }
    }
}
