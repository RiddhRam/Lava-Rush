using System;
using UnityEngine;

public class Powers
{
    private Action PowerFunction;
    public string Name;
    public string Description;
    public int Index;
    public int[] Prices;
    public bool IsEquipped;
    public bool IsPassive;
    public string MainValueKey;
    public float Level0Value;
    public float UpgradeValue;
    private Action UpdateFunction;

    public Powers(Action powerFunction, string powerName, string description,
                  int index, int[] prices, bool isEquipped, bool isPassive,
                  string mainValueKey, float level0Value, float upgradeValue,
                  Action updateFunction)
    {
        PowerFunction = powerFunction;
        Name = powerName;
        Description = description;
        Index = index;
        Prices = prices;
        IsEquipped = isEquipped;
        IsPassive = isPassive;
        MainValueKey = mainValueKey;
        Level0Value = level0Value;
        UpgradeValue = upgradeValue;
        UpdateFunction = updateFunction;
    }

    public void ActivatePower()
    {
        PowerFunction?.Invoke();
    }

    public void UpdatePower() {
        UpdateFunction?.Invoke();
    }
}