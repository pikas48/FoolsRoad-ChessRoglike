using System;
using UnityEngine;

[Serializable]
public class ProgressData
{
    public int battleCount;
    public int unlockedClassMask;
    public int coins;

    public ProgressData()
    {
        battleCount = 0;
        unlockedClassMask = (1 << 2);  // only class index 2 unlocked
        coins = 0;
    }
}
