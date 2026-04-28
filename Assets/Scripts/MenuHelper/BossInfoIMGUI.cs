using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;


public class BossInfoIMGUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameController game; // drag your GameController here
    [SerializeField] private bool autoFindGameController = true;

    [Header("General")]
    [SerializeField] private bool showBossUI = true;
    [SerializeField] private bool autoOpenBossInfoOnBossRound = true;

    // ----- Challenge banner -----
    [Header("Challenge Banner")]
    [SerializeField] private float challengeBannerDuration = 1.75f;
    [SerializeField] private string challengeBannerText = "challenge time";
    [SerializeField] private Rect challengeBannerRect = new Rect(0, 0, 800, 100);
    [SerializeField] private Vector2 challengeBannerCenterOffset = new Vector2(0f, -40f);

    [SerializeField] private Font challengeFont;
    [SerializeField] private int challengeFontSize = 48;
    [SerializeField] private FontStyle challengeFontStyle = FontStyle.Bold;
    [SerializeField] private TextAnchor challengeAlignment = TextAnchor.MiddleCenter;
    [SerializeField] private Color challengeTextColor = Color.white;

    // ----- Boss Info button -----
    [Header("Boss Info Button")]
    [SerializeField] private Rect bossInfoButtonRect = new Rect(0, 0, 180, 48);
    [SerializeField] private Vector2 bossInfoButtonAnchorOffset = new Vector2(-14f, 140f); // top-right anchored
    [SerializeField] private Sprite bossInfoButtonSprite;
    [SerializeField] private string bossInfoButtonText = "Boss Info";

    [SerializeField] private Font bossInfoButtonFont;
    [SerializeField] private int bossInfoButtonFontSize = 22;
    [SerializeField] private FontStyle bossInfoButtonFontStyle = FontStyle.Bold;
    [SerializeField] private TextAnchor bossInfoButtonTextAlignment = TextAnchor.MiddleCenter;
    [SerializeField] private Color bossInfoButtonTextColor = Color.white;

    // ----- Boss Info window -----
    [Header("Boss Info Window")]
    [SerializeField] private Rect bossInfoWindowRect = new Rect(80, 80, 520, 420);
    [SerializeField] private Sprite bossInfoWindowSprite;

    [SerializeField] private Font bossInfoWindowFont;
    [SerializeField] private int bossInfoWindowFontSize = 18;
    [SerializeField] private FontStyle bossInfoWindowFontStyle = FontStyle.Normal;
    [SerializeField] private Color bossInfoWindowTextColor = Color.white;

    [SerializeField] private Vector2 bossInfoWindowPadding = new Vector2(16f, 50f);
    [SerializeField] private float bossInfoLineSpacing = 8f;

    [Header("Close Button (Boss Info Window)")]
    [SerializeField] private bool showCloseButton = true;
    [SerializeField] private Vector2 closeButtonSize = new Vector2(28f, 28f);
    [SerializeField] private Vector2 closeButtonOffset = new Vector2(-8f, 8f); // from top-right inside window
    [SerializeField] private string closeButtonText = "×";
    [SerializeField] private Color closeButtonTint = Color.white;
    [SerializeField] private Color closeButtonTextColor = Color.black;
    [SerializeField] private Sprite closeButtonSprite; 
    private GUIStyle _closeBtnStyle;

    [Header("Anchors")]
    [SerializeField] private Vector2 bossWindowCenterOffset = Vector2.zero;  // offset from exact center
    [SerializeField] private Vector2 bossInfoButtonTopRightOffset = new Vector2(-14f, 140f); // from top-right

    private float challengeBannerUntil = -1f;
    private bool bossInfoWindowOpen = false;
    [SerializeField] private Vector2 bossInfoWindowTextOffset = Vector2.zero; // px inside the window content area

    [Header("Scene UI (uGUI)")]
    [SerializeField] private Button bossInfoSceneButton; // drag your Canvas Button here
    [SerializeField] private bool hideSceneButtonWhenNotInBossBattle = true;


    // Manual drag
    private bool draggingBossWindow = false;
    private Vector2 bossWindowDragOffset;

    // Change detection fallback (if you don't add the event)
    private int lastBattleCount = -1;
    private string lastBossSignature = "";

    public enum UIAnchor
    {
        TopLeft,
        TopCenter,
        TopRight,
        MiddleLeft,
        MiddleCenter,
        MiddleRight,
        BottomLeft,
        BottomCenter,
        BottomRight
    }

    [Header("Boss Info Button Anchoring")]
    [SerializeField] private UIAnchor bossInfoButtonAnchor = UIAnchor.TopRight;
    private Rect AnchorRect(Rect rect, UIAnchor anchor, Vector2 offset)
    {
        float x = 0f, y = 0f;

        switch (anchor)
        {
            case UIAnchor.TopLeft:
                x = 0f; y = 0f; break;
            case UIAnchor.TopCenter:
                x = (Screen.width * 0.5f) - (rect.width * 0.5f); y = 0f; break;
            case UIAnchor.TopRight:
                x = Screen.width - rect.width; y = 0f; break;

            case UIAnchor.MiddleLeft:
                x = 0f; y = (Screen.height * 0.5f) - (rect.height * 0.5f); break;
            case UIAnchor.MiddleCenter:
                x = (Screen.width * 0.5f) - (rect.width * 0.5f);
                y = (Screen.height * 0.5f) - (rect.height * 0.5f);
                break;
            case UIAnchor.MiddleRight:
                x = Screen.width - rect.width;
                y = (Screen.height * 0.5f) - (rect.height * 0.5f);
                break;

            case UIAnchor.BottomLeft:
                x = 0f; y = Screen.height - rect.height; break;
            case UIAnchor.BottomCenter:
                x = (Screen.width * 0.5f) - (rect.width * 0.5f);
                y = Screen.height - rect.height;
                break;
            case UIAnchor.BottomRight:
                x = Screen.width - rect.width;
                y = Screen.height - rect.height;
                break;
        }

        rect.x = x + offset.x;
        rect.y = y + offset.y;
        return rect;
    }
    private void Awake()
    {
        if (autoFindGameController && game == null)
            game = FindObjectOfType<GameController>();
        if (game != null)
            game.OnBossesSelected += HandleBossesSelected;
        if (bossInfoSceneButton != null)
            bossInfoSceneButton.onClick.AddListener(ToggleBossInfoWindow);
    }
    private void OnDestroy()
    {
        if (game != null)
            game.OnBossesSelected -= HandleBossesSelected;
        if (bossInfoSceneButton != null)
            bossInfoSceneButton.onClick.RemoveListener(ToggleBossInfoWindow);
    }
    private void ToggleBossInfoWindow()
    {
        if (!showBossUI) return;
        if (game == null) return;
        if (!game.BossBattleActive) return;

        bossInfoWindowOpen = !bossInfoWindowOpen;
    }

    private void HandleBossesSelected(int battleCount, IReadOnlyList<GameController.BossBattleType> bosses)
    {
        if (!showBossUI) return;
        if (bosses == null || bosses.Count == 0) return;

        challengeBannerUntil = Time.unscaledTime + challengeBannerDuration;
        string bossSignature = string.Join(",", bosses.Select(b => b.ToString()));
        bool isNewBossRound = battleCount != lastBattleCount || bossSignature != lastBossSignature;
        bossInfoWindowOpen = autoOpenBossInfoOnBossRound && isNewBossRound;
        lastBattleCount = battleCount;
        lastBossSignature = bossSignature;

        // Ensure window keeps its inspector-set size
        bossInfoWindowRect.width = Mathf.Max(50, bossInfoWindowRect.width);
        bossInfoWindowRect.height = Mathf.Max(50, bossInfoWindowRect.height);
    }
    private void LateUpdate()
    {
        if (bossInfoSceneButton != null && hideSceneButtonWhenNotInBossBattle)
        {
            bool shouldShow = showBossUI && game != null && game.BossBattleActive;
            if (bossInfoSceneButton.gameObject.activeSelf != shouldShow)
                bossInfoSceneButton.gameObject.SetActive(shouldShow);
        }
        if (game == null || !showBossUI) return;
        PollBossBattleChange();
        if (!bossInfoWindowOpen)
        {
            draggingBossWindow = false;
            return;
        }

        if (Input.GetMouseButtonUp(0))
            draggingBossWindow = false;

        if (draggingBossWindow && Input.GetMouseButton(0))
        {
            Vector2 mouse = Input.mousePosition;
            mouse.y = Screen.height - mouse.y;
            bossInfoWindowRect.x = mouse.x - bossWindowDragOffset.x;
            bossInfoWindowRect.y = mouse.y - bossWindowDragOffset.y;
        }
    }
    private void PollBossBattleChange()
    {
        if (game == null) return;

        bool active = game.BossBattleActive;
        int bc = game.CurrentBattleCount;
        var bosses = game.ActiveBosses;

        string sig = active && bosses != null ? string.Join(",", bosses.Select(b => b.ToString())) : "";

        if (active && (bc != lastBattleCount || sig != lastBossSignature))
        {
            // treat as entering/new boss set
            challengeBannerUntil = Time.unscaledTime + challengeBannerDuration;
            bossInfoWindowOpen = autoOpenBossInfoOnBossRound;
        }

        lastBattleCount = bc;
        lastBossSignature = sig;
    }
    private void OnGUI()
    {
        if (!showBossUI) return;
        if (game == null) return;
        if (!game.BossBattleActive) return;

        DrawChallengeBanner();

        if (bossInfoWindowOpen)
            DrawBossInfoWindow();
    }
    private void DrawChallengeBanner()
    {
        if (Time.unscaledTime > challengeBannerUntil) return;

        Rect r = challengeBannerRect;
        r.x = (Screen.width * 0.5f) - (r.width * 0.5f) + challengeBannerCenterOffset.x;
        r.y = (Screen.height * 0.5f) - (r.height * 0.5f) + challengeBannerCenterOffset.y;

        var style = MakeTextStyle(challengeFont, challengeFontSize, challengeFontStyle, challengeAlignment, challengeTextColor);
        GUI.Label(r, challengeBannerText, style);
    }
    private void DrawBossInfoButton()
    {
        Rect r = bossInfoButtonRect;
        r = AnchorRect(r, bossInfoButtonAnchor, bossInfoButtonAnchorOffset);
        DrawSprite(r, bossInfoButtonSprite);
        if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            bossInfoWindowOpen = !bossInfoWindowOpen;
        DrawSprite(r, bossInfoButtonSprite);
        if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            bossInfoWindowOpen = !bossInfoWindowOpen;
        var textStyle = MakeTextStyle(bossInfoButtonFont, bossInfoButtonFontSize, bossInfoButtonFontStyle,
            bossInfoButtonTextAlignment, bossInfoButtonTextColor);
        GUI.Label(r, bossInfoButtonText, textStyle);
    }
    private void DrawBossInfoWindow()
    {
        Rect r = bossInfoWindowRect;
        r.x = (Screen.width * 0.5f) - (r.width * 0.5f) + bossWindowCenterOffset.x;
        r.y = (Screen.height * 0.5f) - (r.height * 0.5f) + bossWindowCenterOffset.y;

        DrawSprite(r, bossInfoWindowSprite);

        // Close button (top-right of the boss info window)
        if (showCloseButton)
        {
            EnsureCloseStyle();
            var closeRect = new Rect(
                r.x + r.width - closeButtonSize.x + closeButtonOffset.x,
                r.y + closeButtonOffset.y,
                closeButtonSize.x, closeButtonSize.y
            );
            
            // Draw sprite background
            var prevGuiColor = GUI.color;
            GUI.color = closeButtonTint;
            DrawSprite(closeRect, closeButtonSprite);
            GUI.color = prevGuiColor;

            // Invisible button for click
            if (GUI.Button(closeRect, GUIContent.none, GUIStyle.none))
                bossInfoWindowOpen = false;

            // Draw the "×" text on top
            var prevContentColor = GUI.contentColor;
            GUI.contentColor = closeButtonTextColor;
            GUI.Label(closeRect, closeButtonText, _closeBtnStyle);
            GUI.contentColor = prevContentColor;

        }

        // Content area
        Rect content = new Rect(
        r.x + bossInfoWindowPadding.x + bossInfoWindowTextOffset.x,
        r.y + bossInfoWindowPadding.y + bossInfoWindowTextOffset.y,
        r.width - bossInfoWindowPadding.x * 2f - bossInfoWindowTextOffset.x,
        r.height - bossInfoWindowPadding.y - bossInfoWindowPadding.x - bossInfoWindowTextOffset.y
    );

        var textStyle = MakeTextStyle(bossInfoWindowFont, bossInfoWindowFontSize, bossInfoWindowFontStyle,
            TextAnchor.UpperLeft, bossInfoWindowTextColor);

        int bc = game.CurrentBattleCount;

        float y = content.y + 54f;

        foreach (var boss in game.ActiveBosses)
        {
            string block = $"•{GetBossInfoText(boss)}";
            float h = textStyle.CalcHeight(new GUIContent(block), content.width);
            GUI.Label(new Rect(content.x, y, content.width, h), block, textStyle);
            y += h + bossInfoLineSpacing;
        }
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
            fontSize = 18,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0)
        };
    }
    private GUIStyle MakeTextStyle(Font font, int size, FontStyle style, TextAnchor align, Color color)
    {
        var s = new GUIStyle(GUI.skin.label);
        s.font = font;
        s.fontSize = size;
        s.fontStyle = style;
        s.alignment = align;
        s.normal.textColor = color;
        s.wordWrap = true;
        s.normal.textColor   = color;
        s.hover.textColor    = color;
        s.active.textColor   = color;
        s.focused.textColor  = color;

        return s;
    }
    private string GetBossInfoText(GameController.BossBattleType boss)
    {
        switch (boss)
        {
            case GameController.BossBattleType.Bandits:
                return "They just never end. Every 8 turns Black spawns a random piece...";
            case GameController.BossBattleType.Tempo:
                return "Black has happy feet. Every 5th turn Black plays twice.";
            case GameController.BossBattleType.Deathrattle:
                return "they wont go down alone. when you capture the capturer is also destroyed.";
            case GameController.BossBattleType.Disarm:
                return "your soldiers feels dizzy. Every 3 turns one random piece loose its speciality.";
            case GameController.BossBattleType.Durable:
                return "they wont die easy. Captured pieces return to battle in 5 to 9 turns after being captured.";
            case GameController.BossBattleType.Morale:
                return "Your soldiers are scared. If you loose a piece on 2 consecutive turns, 1 random piece flees from the field.";
            case GameController.BossBattleType.Zealots:
                return "Black has 6 zealot bishops. Any piece captured by Black bishops converts into their ranks.";
            case GameController.BossBattleType.Zerg:
                return "their strenght comes from numbers, Black ranks filled with pawns.";
            default:
                return "";
        }
    }
}
