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
    public BoardLayout whiteBoardLayout;
    public ShopStateData shopState;
}

[Serializable]
public class ShopStateData
{
    public bool isInShopPhase;
    public List<string> storeSlotPrefabNames = new List<string>();
}
