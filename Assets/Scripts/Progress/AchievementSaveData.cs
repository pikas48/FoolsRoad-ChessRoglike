using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class AchievementSaveData
{
    // List of unlocked achievement IDs
    public List<string> unlockedIds = new List<string>();

    public bool IsUnlocked(string id)
    {
        return unlockedIds.Contains(id);
    }

    public void Unlock(string id)
    {
        if (!unlockedIds.Contains(id))
            unlockedIds.Add(id);
    }

    public void Reset()
    {
        unlockedIds.Clear();
    }
}
