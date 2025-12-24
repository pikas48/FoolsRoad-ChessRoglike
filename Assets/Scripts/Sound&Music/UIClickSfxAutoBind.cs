using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIClickSfxAutoBind : MonoBehaviour
{
    // Track what we already wired so we don't add duplicate listeners.
    private readonly HashSet<int> _boundButtonIds = new HashSet<int>();

    private void OnEnable()
    {
        BindAllButtonsInChildren();
    }

    // If you spawn UI dynamically at runtime and need rebinding, you can call this manually.
    public void BindAllButtonsInChildren()
    {
        var buttons = GetComponentsInChildren<Button>(true); // true = includes inactive
        foreach (var b in buttons)
        {
            if (b == null) continue;
            if (b.name == "NextBattleButton") continue;

            int id = b.GetInstanceID();
            if (_boundButtonIds.Contains(id)) continue;

            _boundButtonIds.Add(id);

            // Capture a stable reference
            b.onClick.AddListener(() =>
            {
                if (UIClickSfx.Instance != null)
                    UIClickSfx.Instance.PlayUGui();
            });
        }
    }
}
