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
    public RouteMapState routeMapState = new RouteMapState();
}

[Serializable]
public class ShopStateData
{
    public bool isInShopPhase;
    public int shopMode; // 0 = Store, 1 = Upgrade
    public List<string> storeSlotPrefabNames = new List<string>();
}
