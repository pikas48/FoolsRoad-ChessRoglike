using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// World-space bench display for Durable boss battles.
/// Shows captured black pieces and a countdown of how many white turns remain
/// before each piece returns to the board.
///
/// Setup:
///   1. Create a GameObject in the scene, assign your bench sprite to the
///      SpriteRenderer on this object (or on a child) and reference it in
///      the "Bench Background" field.
///   2. Optionally assign a "Slots Parent" transform where piece icons will be
///      placed (defaults to this transform if left empty).
///   3. Assign this component reference to GameController's "Durable Bench UI" field.
/// </summary>
public class DurableBenchUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("SpriteRenderer used as the bench background — shown/hidden with the queue")]
    [SerializeField] SpriteRenderer benchBackground;
    [Tooltip("Parent transform under which piece icon slots are spawned. Defaults to this transform.")]
    [SerializeField] Transform slotsParent;

    [Header("Layout")]
    [Tooltip("Local position of the first slot relative to slotsParent")]
    [SerializeField] Vector3 firstSlotLocalOffset = new Vector3(-1.5f, 0f, -0.1f);
    [Tooltip("Horizontal world-space distance between adjacent slots")]
    [SerializeField] float slotSpacing = 1.1f;
    [Tooltip("Local position of the countdown label relative to its slot icon")]
    [SerializeField] Vector3 labelLocalOffset = new Vector3(0f, -0.55f, -0.05f);

    [Header("Label Style")]
    [SerializeField] TMP_FontAsset font;
    [SerializeField] float fontSize = 4f;
    [SerializeField] Color countdownColor = Color.white;

    [Header("Sorting")]
    [SerializeField] int iconSortingOrder = 20;
    [SerializeField] int labelSortingOrder = 21;

    [Header("Background Scaling")]
    [Tooltip("How much the bench sprite width grows per slot (match this to Slot Spacing)")]
    [SerializeField] float spriteWidthPerSlot = 1.1f;
    [Tooltip("Extra horizontal padding added to both sides of the bench sprite")]
    [SerializeField] float spritePaddingX = 0.5f;

    public struct SlotData
    {
        public Sprite sprite;
        public int turnsLeft;
    }

    readonly List<GameObject> activeSlots = new List<GameObject>();
    Vector3 originalBgScale = Vector3.one;

    void Awake()
    {
        if (benchBackground != null)
            originalBgScale = benchBackground.transform.localScale;
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Rebuild the bench display from the provided slot data.
    /// Pass an empty/null list to hide the bench entirely.
    /// </summary>
    public void Refresh(List<SlotData> slots)
    {
        ClearSlots();

        bool hasEntries = slots != null && slots.Count > 0;
        gameObject.SetActive(hasEntries);

        if (!hasEntries) return;

        if (benchBackground != null)
        {
            float targetWidth = slots.Count * spriteWidthPerSlot + spritePaddingX;
            benchBackground.transform.localScale = new Vector3(
                targetWidth,
                originalBgScale.y,
                originalBgScale.z);
        }

        Transform parent = slotsParent != null ? slotsParent : transform;

        float halfSpan = (slots.Count - 1) * slotSpacing * 0.5f;
        for (int i = 0; i < slots.Count; i++)
        {
            SlotData data = slots[i];
            var slotGo = new GameObject($"BenchSlot_{i}");
            slotGo.transform.SetParent(parent, worldPositionStays: false);
            slotGo.transform.localPosition = firstSlotLocalOffset + Vector3.right * (i * slotSpacing - halfSpan);

            if (data.sprite != null)
            {
                var sr = slotGo.AddComponent<SpriteRenderer>();
                sr.sprite = data.sprite;
                sr.sortingOrder = iconSortingOrder;
            }

            // Countdown label
            var labelGo = new GameObject("TurnsLeft");
            labelGo.transform.SetParent(slotGo.transform, worldPositionStays: false);
            labelGo.transform.localPosition = labelLocalOffset;
            var tmp = labelGo.AddComponent<TextMeshPro>();
            tmp.text = data.turnsLeft.ToString();
            tmp.fontSize = fontSize;
            if (font != null) tmp.font = font;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = false;
            tmp.color = countdownColor;
            if (tmp.fontSharedMaterial != null)
                tmp.fontSharedMaterial = new Material(tmp.fontSharedMaterial);
            var mr = labelGo.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = labelSortingOrder;

            activeSlots.Add(slotGo);
        }
    }

    void OnDestroy() => ClearSlots();

    void ClearSlots()
    {
        foreach (var s in activeSlots)
            if (s != null) Destroy(s);
        activeSlots.Clear();
    }
}
