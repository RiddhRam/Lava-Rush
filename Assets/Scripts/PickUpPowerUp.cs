using System;
using UnityEngine;

public class PickUpPowerUp : MonoBehaviour
{

    public Action powerUpFunction;
    public string powerName;

    void OnTriggerEnter2D(Collider2D collision)
    {
        powerUpFunction?.Invoke();

        MineRenderer.Instance.currentPickUpItem = null;
        UpgradesDelegator.Instance.ReturnToPowerPool(this);
    }

}
