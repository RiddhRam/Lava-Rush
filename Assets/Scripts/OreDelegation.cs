using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Tilemaps;
using UnityEngine.Localization.Tables;
using UnityEngine.Localization.Settings;
using System.Collections;
using System;

public class OreDelegation : MonoBehaviour
{
    private static OreDelegation _instance;
    public static OreDelegation Instance
    {
        get
        {
            if (_instance == null)
            {
                // Try to find an existing one in the scene
                _instance = FindFirstObjectByType<OreDelegation>();
            }
            return _instance;
        }
    }

    [Header("Important Values")]
    public string[] materialNames;
    // The price of each material, before boosts
    // Aligns with materialCount's index from HaulerController
    [SerializeField] private int[] materialPrices;
    public Sprite[] materialHighResSprites;
    public TileBase[] oreTileValues;
    public Color[] oreTileColours;

    [Header("UI")]
    public GameObject oreMaterialPanel;
    public GameObject contentGO;

    public int[] GetOriginalMaterialPrices()
    {
        return materialPrices;
    }

}