using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class UpgradeTooltipEntry
{
    public string key;                 // e.g. "War King", "White Bishop+", etc.
    public string title;               // big title
    [TextArea(2, 6)] public string body;// custom text for the Upgrade screen
    public Sprite icon;                // optional icon
}
