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
}
