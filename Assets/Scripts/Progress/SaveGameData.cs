using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveGameData
{
    // Progress
    public int battleCount;
    public int coins;
    public int unlockedClassMask;

    // Achievements
    public List<string> unlockedAchievementIds = new List<string>();

    // Board
    public BoardLayout whiteBoardLayout;

    // --- SHOP STATE (for “no free rerolls”) ---
    public ShopStateData shopState;
}

[Serializable]
public class ShopStateData
{
    // Were we in shop phase when we saved?
    public bool isInShopPhase;

    // Names of prefabs currently in the Store slots (3 slots)
    public List<string> storeSlotPrefabNames = new List<string>();
}
