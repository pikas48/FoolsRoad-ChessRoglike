using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Two display modes:
///
///   Show()            — Act-start route SELECTION. Shows all 3 routes as clickable
///                       lanes. Player picks one then hits Confirm.
///
///   ShowNodeConfirm() — Mid-act NODE CONFIRM. Shows only the selected route with
///                       node states (completed / current / upcoming). Confirm is
///                       always enabled; clicking it proceeds to the next encounter
///                       (shop or battle).
/// </summary>
public class RouteMapUI : MonoBehaviour
{
    // ── Inspector ────────────────────────────────────────────────────────────

    [Header("Root")]
    [SerializeField] private GameObject panel;

    [Header("Route Rows  (length must be 3)")]
    [SerializeField] private Button[] routeRowButtons;

    [Header("Node Icon Prefab")]
    [Tooltip("Prefab with an Image (+ optional child TMP 'Label'). Created per node.")]
    [SerializeField] private GameObject nodeIconPrefab;

    [Header("Node Icon Size  (fallback, when no prefab)")]
    [SerializeField] private float nodeIconSize = 64f;

    [Header("Node Sprites  (leave null for colour fallback)")]
    [SerializeField] private Sprite normalBattleSprite;
    [SerializeField] private Sprite recruitSprite;
    [SerializeField] private Sprite trainingSprite;
    [SerializeField] private Sprite bossSprite;

    [Header("Node Fallback Colours")]
    [SerializeField] private Color normalBattleColor = new Color(0.55f, 0.55f, 0.55f);
    [SerializeField] private Color recruitColor      = new Color(0.25f, 0.75f, 0.35f);
    [SerializeField] private Color trainingColor     = new Color(0.25f, 0.50f, 0.90f);
    [SerializeField] private Color bossColor         = new Color(0.80f, 0.20f, 0.20f);

    [Header("Node State Colours  (NodeConfirm mode)")]
    [SerializeField] private Color completedNodeColor = new Color(0.30f, 0.30f, 0.30f, 0.50f);
    [SerializeField] private Color currentNodeColor   = new Color(1.00f, 0.90f, 0.20f, 1.00f);

    [Header("Row Highlight  (Selection mode)")]
    [SerializeField] private Color selectedRowColor   = new Color(1f, 0.85f, 0.20f, 0.35f);
    [SerializeField] private Color unselectedRowColor = new Color(1f, 1f,    1f,    0.10f);

    [Header("Confirm Button")]
    [SerializeField] private Button confirmButton;

    // ── Runtime ──────────────────────────────────────────────────────────────

    private int    _selectedIndex = -1;
    private bool   _nodeConfirmMode;
    private Action _onConfirmed;

    private readonly List<GameObject>[] _spawnedIcons =
        new List<GameObject>[RouteMapManager.RouteCount];

    // ── Unity ────────────────────────────────────────────────────────────────

    private void Awake()
    {
        for (int i = 0; i < _spawnedIcons.Length; i++)
            _spawnedIcons[i] = new List<GameObject>();
        if (panel != null) panel.SetActive(false);
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>
    /// ACT-START mode: show all 3 routes as selectable lanes.
    /// Player picks one, then hits Confirm.
    /// </summary>
    public void Show(Route[] routes, Action onConfirmed)
    {
        if (routes == null || routes.Length == 0)
        {
            DLog.EditorAndDev("[RouteMapUI] Show() — null/empty routes, skipping.");
            onConfirmed?.Invoke();
            return;
        }

        _onConfirmed     = onConfirmed;
        _selectedIndex   = -1;
        _nodeConfirmMode = false;

        if (confirmButton != null) confirmButton.interactable = false;

        for (int i = 0; i < routeRowButtons.Length && i < routes.Length; i++)
            BuildRow(i, routes[i], nodeStateIndex: -1); // -1 = no progress tinting

        ApplyRowHighlights();
        if (panel != null) panel.SetActive(true);
    }

    /// <summary>
    /// MID-ACT mode: show only the selected route with node progress.
    /// Nodes before <paramref name="currentNodeIndex"/> are dimmed (completed).
    /// The node AT <paramref name="currentNodeIndex"/> is highlighted (current).
    /// Confirm is always enabled — player clicks it to proceed to the shop/battle.
    /// </summary>
    public void ShowNodeConfirm(Route[] routes, int selectedRouteIndex, int currentNodeIndex, Action onConfirmed)
    {
        if (routes == null || selectedRouteIndex < 0 || selectedRouteIndex >= routes.Length)
        {
            DLog.EditorAndDev("[RouteMapUI] ShowNodeConfirm() — invalid state, skipping.");
            onConfirmed?.Invoke();
            return;
        }

        _onConfirmed     = onConfirmed;
        _selectedIndex   = selectedRouteIndex;
        _nodeConfirmMode = true;

        // Rebuild all rows: selected route shows progress, others fade back.
        for (int i = 0; i < routeRowButtons.Length && i < routes.Length; i++)
        {
            int stateIdx = (i == selectedRouteIndex) ? currentNodeIndex : -2; // -2 = dim whole row
            BuildRow(i, routes[i], nodeStateIndex: stateIdx);

            // Disable row click in confirm mode.
            if (routeRowButtons[i] != null)
            {
                routeRowButtons[i].onClick.RemoveAllListeners();
                routeRowButtons[i].interactable = false;
            }
        }

        ApplyRowHighlights(); // selected row stays highlighted
        if (confirmButton != null) confirmButton.interactable = true;
        if (panel != null) panel.SetActive(true);
    }

    public void Hide()
    {
        // Re-enable row buttons so they work next time Show() is called.
        foreach (var btn in routeRowButtons)
            if (btn != null) btn.interactable = true;

        if (panel != null) panel.SetActive(false);
    }

    // ── Confirm Button (wire OnClick in Inspector) ───────────────────────────

    public void OnConfirmClicked()
    {
        if (_nodeConfirmMode)
        {
            // Progress mode — no selection needed, just proceed.
            DLog.EditorAndDev($"[RouteMapUI] NodeConfirm proceed — node {RouteMapManager.CurrentNodeIndex}");
            Hide();
            _onConfirmed?.Invoke();
            return;
        }

        // Selection mode — must have picked a route.
        DLog.EditorAndDev($"[RouteMapUI] Confirm — selectedIndex={_selectedIndex}");
        if (_selectedIndex < 0)
        {
            DLog.EditorAndDev("[RouteMapUI] Blocked: no route selected.");
            return;
        }
        RouteMapManager.SelectRoute(_selectedIndex);
        Hide();
        _onConfirmed?.Invoke();
    }

    // ── Private ──────────────────────────────────────────────────────────────

    /// <param name="nodeStateIndex">
    ///   -1  = no tinting (selection mode, all nodes normal colour)
    ///   -2  = dim entire row (non-selected route in confirm mode)
    ///   ≥0  = progress index: nodes &lt; index are dimmed, node == index is bright
    /// </param>
    private void BuildRow(int rowIndex, Route route, int nodeStateIndex)
    {
        Button btn = routeRowButtons[rowIndex];
        if (btn == null) return;

        Transform rowTransform = btn.transform;

        if (_spawnedIcons[rowIndex] == null)
            _spawnedIcons[rowIndex] = new List<GameObject>();

        foreach (var old in _spawnedIcons[rowIndex])
            if (old != null) Destroy(old);
        _spawnedIcons[rowIndex].Clear();

        for (int n = 0; n < route.NodeCount; n++)
        {
            NodeType nodeType = route.GetNode(n);
            Color    tint     = ResolveNodeTint(nodeType, n, nodeStateIndex);
            GameObject icon   = SpawnNodeIcon(rowTransform, nodeType, tint);
            _spawnedIcons[rowIndex].Add(icon);
        }

        // Wire row-click only in selection mode.
        btn.onClick.RemoveAllListeners();
        if (!_nodeConfirmMode)
        {
            int captured = rowIndex;
            btn.onClick.AddListener(() => OnRowClicked(captured));
        }
    }

    private Color ResolveNodeTint(NodeType type, int nodeIndex, int stateIndex)
    {
        if (stateIndex == -2)
            // Whole row dimmed (non-selected route in confirm mode).
            return completedNodeColor;

        if (stateIndex >= 0)
        {
            if (nodeIndex < stateIndex)  return completedNodeColor; // already visited
            if (nodeIndex == stateIndex) return currentNodeColor;   // current node
            // nodeIndex > stateIndex → upcoming, use normal colour
        }

        return GetFallbackColor(type);
    }

    private GameObject SpawnNodeIcon(Transform parent, NodeType nodeType, Color tint)
    {
        GameObject icon;
        if (nodeIconPrefab != null)
        {
            icon = Instantiate(nodeIconPrefab, parent);
        }
        else
        {
            icon = new GameObject("NodeIcon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(parent, false);
            // sizeDelta is overridden by layout groups, so also add a LayoutElement
            // with explicit preferred size so VerticalLayoutGroup honours it.
            var rt = icon.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(nodeIconSize, nodeIconSize);
            var le = icon.AddComponent<LayoutElement>();
            le.preferredWidth  = nodeIconSize;
            le.preferredHeight = nodeIconSize;
            le.minWidth        = nodeIconSize;
            le.minHeight       = nodeIconSize;
        }

        var img = icon.GetComponent<Image>();
        if (img != null)
        {
            Sprite s = GetSprite(nodeType);
            if (s != null)
            {
                img.sprite = s;
                // State tints (dim / highlight) are applied to the sprite.
                // For normal / selection mode, keep the sprite's natural colours.
                img.color = IsStateTint(tint) ? tint : Color.white;
            }
            else
            {
                // No sprite — use the tint as a flat colour fallback.
                img.color = tint;
            }
        }

        var label = icon.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null) label.text = NodeLabel(nodeType);

        return icon;
    }

    /// <summary>Returns true for the two state-override tints (dim / highlight).</summary>
    private bool IsStateTint(Color c) =>
        c == completedNodeColor || c == currentNodeColor;

    private void OnRowClicked(int index)
    {
        _selectedIndex = index;
        ApplyRowHighlights();
        if (confirmButton != null) confirmButton.interactable = true;
    }

    private void ApplyRowHighlights()
    {
        for (int i = 0; i < routeRowButtons.Length; i++)
        {
            if (routeRowButtons[i] == null) continue;
            var img = routeRowButtons[i].GetComponent<Image>();
            if (img != null)
                img.color = (i == _selectedIndex) ? selectedRowColor : unselectedRowColor;
        }
    }

    private Sprite GetSprite(NodeType type) => type switch
    {
        NodeType.Recruit  => recruitSprite,
        NodeType.Training => trainingSprite,
        NodeType.Boss     => bossSprite,
        _                 => normalBattleSprite,
    };

    private Color GetFallbackColor(NodeType type) => type switch
    {
        NodeType.Recruit  => recruitColor,
        NodeType.Training => trainingColor,
        NodeType.Boss     => bossColor,
        _                 => normalBattleColor,
    };

    private static string NodeLabel(NodeType type) => type switch
    {
        NodeType.Recruit  => "R",
        NodeType.Training => "T",
        NodeType.Boss     => "!",
        _                 => "B",
    };
}
