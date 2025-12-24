using UnityEngine;
using UnityEngine.EventSystems;

public class EmptyClickDetector : MonoBehaviour
{
    [Header("Gameplay Tags (consume clicks)")]
    [SerializeField] private string[] gameplayTags =
    {
        "White",
        "Black",
        "Board",
        "HidingBush"
    };


    void Update()
    {
        if (!Input.GetMouseButtonDown(0))
            return;

        // 1️⃣ Block uGUI clicks
        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        // 2️⃣ Block IMGUI clicks
        if (GUIUtility.hotControl != 0)
            return;

        // 3️⃣ Block gameplay clicks (by tag)
        if (HitGameplayObject())
            return;

        // 4️⃣ Nothing handled it → empty click SFX
        UIClickSfx.Instance?.PlayEmpty();
    }
    private bool HitGameplayObject()
    {
        var cam = Camera.main;
        if (!cam) return false;

        // Convert mouse to a world point
        Vector3 world = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 point = new Vector2(world.x, world.y);

        // Point test is perfect for board/pieces clicks in 2D
        var hits = Physics2D.OverlapPointAll(point);

        if (hits == null || hits.Length == 0)
            return false;

        foreach (var c in hits)
        {
            if (c == null) continue;
            if (IsGameplayTagged(c.transform))
                return true;
        }

        return false;
    }

    private bool IsGameplayTagged(Transform hitTransform)
    {
        // Check self + parents
        for (Transform t = hitTransform; t != null; t = t.parent)
        {
            if (HasGameplayTag(t))
                return true;
        }

        // Also check children (covers collider-on-parent cases)
        foreach (Transform child in hitTransform.GetComponentsInChildren<Transform>(true))
        {
            if (HasGameplayTag(child))
                return true;
        }

        return false;
    }

    private bool HasGameplayTag(Transform t)
    {
        foreach (var tag in gameplayTags)
            if (t.CompareTag(tag))
                return true;
        return false;
    }

}
