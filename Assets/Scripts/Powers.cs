using System;
using UnityEngine;

public class Powers
{
    private Action PowerFunction;
    public string Name;
    public string Description;
    public int Index;
    public int[] Prices;
    public string MainValueKey;
    public float Level0Value;
    public float UpgradeValue;
    private Action UpdateFunction;
    public GameObject PickUpPrefab;
    public int DepthUnlock;

    public Powers(Action powerFunction, string powerName, string description,
                  int index, int[] prices, string mainValueKey, float level0Value,
                  float upgradeValue, Action updateFunction, GameObject pickUpPrefab, int depthUnlock)
    {
        PowerFunction = powerFunction;
        Name = powerName;
        Description = description;
        Index = index;
        Prices = prices;
        MainValueKey = mainValueKey;
        Level0Value = level0Value;
        UpgradeValue = upgradeValue;
        UpdateFunction = updateFunction;
        PickUpPrefab = pickUpPrefab;
        DepthUnlock = depthUnlock;
    }

    public void ActivatePower()
    {
        PowerFunction?.Invoke();
    }

    public Action GetPowerFunction()
    {
        return PowerFunction;
    }

    public void UpdatePower()
    {
        UpdateFunction?.Invoke();
    }
}