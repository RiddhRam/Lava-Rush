using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class UpgradesDelegator : MonoBehaviour, IDataPersistence
{
    private static UpgradesDelegator _instance;
    public static UpgradesDelegator Instance
    {
        get
        {
            if (_instance == null)
            {
                // Try to find an existing one in the scene
                _instance = FindFirstObjectByType<UpgradesDelegator>();
            }
            return _instance;
        }
    }

    private Transform playerVehicle;
    [SerializeField] private GameObject explosionEffect;
    [SerializeField] private GameObject[] powerPanels;
    public GameObject[] powerLockedPanels;

    readonly HashSet<Vector2Int> tilesToDestroy = new();

    [Header("Lava")]
    public SpriteRenderer lavaBody;
    public SpriteRenderer driedBottomLava;
    public GameObject[] lavaParticleEffects;

    [Header("Prefabs")]
    public GameObject explosiveChargeItem;
    public GameObject freezeLavaItem;
    public GameObject doubleCashItem;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip audioClip;
    public AudioSource powerUpSoundEffectsSource;
    public AudioClip explosiveChargeAudio;
    public AudioClip freezeLavaAudio;
    public AudioClip doubleCashAudio;

    [Header("UI")]
    public GameObject doubleCashIconImportantInfo;
    public TextMeshProUGUI pointsMultiplierText;

    // Cache
    Vector3Int spriteTilePos;

    ExplosionController explosionController;

    public List<Powers> powers = new();

    [Header("Upgrades")]
    [SerializeField] private SerializableDictionary<string, int> powerUpgradeLevels;

    // Explosive Charge
    public int destroyRadius;
    // Increase Profit
    public float profitMultiplier;
    // Slow lava
    public float lavaBoost;
    // Speed duration
    public float speedBoost;
    // Freeze Lava
    public float freezeDuration;
    // Double Cash
    public float doubleCashDuration;
    // Score multiplier
    public float pointsMultiplier;

    // Object pool for pick-up powerups
    // string: power name, Queue<GameObject>: pools
    private Dictionary<string, Queue<GameObject>> powerUpPools = new();
    public List<string> pickUpPowerNames = new();

    private Coroutine freezeLavaCoroutine;
    private Coroutine doubleCashCoroutine;

    // Length: 20
    // Sum: 8,151,000
    /*private readonly int[] upgradeCashPrices = {
        30000,
        55000,
        96000,
        140000,
        180000,
        220000,
        260000,
        300000,
        340000,
        390000,
        430000,
        470000,
        510000,
        550000,
        590000,
        630000,
        680000,
        720000,
        760000,
        800000
    };*/
    private readonly int[] upgradeCashPrices = {
        15000,
        23000,
        32000,
        42000,
        53000,
        65000,
        78000,
        92000,
        110000,
        130000,
        150000,
        170000,
        200000,
        230000,
        260000,
        290000,
        320000,
        350000,
        380000,
        400000
    };

    void Start()
    {
        playerVehicle = PlayerMovement.Instance.transform;

        // Pre instantiate objects
        GameObject explosionEffectGO = Instantiate(explosionEffect, playerVehicle.position, new());
        explosionController = explosionEffectGO.GetComponent<ExplosionController>();
    }

    // Destroy surrounding ores
    [ContextMenu("Explosive Charge")]
    private void ExplosiveCharge()
    {
        // Very similar to what is used in Driller Controller

        // Show explosion
        explosionController.transform.position = playerVehicle.position;
        explosionController.SetupAndTrigger(destroyRadius);

        Bounds boxBounds = new Bounds(playerVehicle.position, new Vector3(destroyRadius * 2, destroyRadius * 2, 0));

        foreach (Tilemap tilemap in MineRenderer.Instance.tilemapsDictionary.Values)
        {
            BoundsInt cellBounds = tilemap.cellBounds;

            // convert those cell‐coords to world‐space bounds
            Vector3Int minCell = cellBounds.min;
            Vector3Int maxCell = cellBounds.max;
            // note: max is exclusive, so subtract one cell if you want inclusive
            Vector3 worldMin = tilemap.CellToWorld(minCell);
            Vector3 worldMax = tilemap.CellToWorld(maxCell);
            // adjust for cell size so that worldMax actually sits at the far edge
            Vector3 cellSize = tilemap.cellSize;
            worldMax += new Vector3(cellSize.x, cellSize.y, 0);

            Bounds tilemapWorldBounds = new Bounds(
                (worldMin + worldMax) * 0.5f,
                worldMax - worldMin
            );

            if (!boxBounds.Intersects(tilemapWorldBounds))
            {
                continue;
            }

            spriteTilePos = tilemap.WorldToCell(playerVehicle.position);

            tilesToDestroy.Clear();
            // Iterate over nearby tiles within the radius
            for (int x = -destroyRadius; x <= destroyRadius; x++)
            {
                for (int y = -destroyRadius; y <= destroyRadius; y++)
                {
                    if (x * x + y * y <= destroyRadius * destroyRadius) // Check if inside circle
                    {
                        CheckToDestroyTile(spriteTilePos + new Vector3Int(x, y, 0), tilemap);
                    }
                }
            }

            MineRenderer.Instance.DestroyTiles(tilesToDestroy.ToList(), false, playerVehicle.position);

            Vector3Int[] tilesToOutline = new Vector3Int[tilesToDestroy.Count];
            TileBase[] outlineTileBases = new TileBase[tilesToDestroy.Count];

            int count = 0;

            foreach (var tilePos in tilesToDestroy)
            {
                tilesToOutline[count] = new(tilePos.x, tilePos.y);
                outlineTileBases[count] = MineRenderer.Instance.OutlineTile;

                count++;
            }
            
            MineRenderer.Instance.OutlineTiles(tilesToOutline, outlineTileBases);
        }

        AudioDelegator.Instance.PlayAudio(powerUpSoundEffectsSource, explosiveChargeAudio, 1);

        AnalyticsDelegator.Instance.UsePower("EXPLOSIVE CHARGE");
    }

    private void CheckToDestroyTile(Vector3Int currentTilePos, Tilemap tilemap)
    {

        // Check if the tile exists
        if (!tilemap.HasTile(currentTilePos))
        {
            return;
        }

        TileBase tileToDestroy = tilemap.GetTile(currentTilePos);

        // If it's an obstacle tile, we must also move the colliders and particle effects
        if (MineRenderer.Instance.GetTileIndex(tileToDestroy) >= 2)
        {
            // Get world position of the tile center
            Vector3 worldPos = tilemap.GetCellCenterWorld(currentTilePos);

            Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);

            // Find the obstacle tile collider
            foreach (Collider2D hit in hits)
            {
                if (!hit.CompareTag("Obstacle Tile"))
                {
                    continue;
                }

                // No need to return object to the pool, just disable it for now to hide the physics and particles
                hit.gameObject.SetActive(false);
            }
        }

        tilesToDestroy.Add(new(currentTilePos.x, currentTilePos.y));
    }

    [ContextMenu("Freeze Lava")]
    private void FreezeLava()
    {
        // Freeze the lava, and make it look frozen too
        LavaManager.Instance.freezeLava = true;
        LavaManager.Instance.lavaAudioSource.volume = 0;

        lavaBody.color = new(0, 103 / 255f, 1);
        driedBottomLava.color = new(0, 219 / 255f, 1);
        for (int i = 0; i != lavaParticleEffects.Length; i++)
        {
            lavaParticleEffects[i].SetActive(false);
        }

        if (freezeLavaCoroutine != null)
        {
            StopCoroutine(freezeLavaCoroutine);
        }

        freezeLavaCoroutine = StartCoroutine(WaitForLavaUnfreeze());

        AudioDelegator.Instance.PlayAudio(powerUpSoundEffectsSource, freezeLavaAudio, 1);

        AnalyticsDelegator.Instance.UsePower("FREEZE LAVA");
    }

    private IEnumerator WaitForLavaUnfreeze()
    {
        yield return new WaitForSeconds(freezeDuration);

        // Back to normal
        LavaManager.Instance.freezeLava = false;

        lavaBody.color = Color.white;
        driedBottomLava.color = Color.white;
        for (int i = 0; i != lavaParticleEffects.Length; i++)
        {
            lavaParticleEffects[i].SetActive(true);
        }

        freezeLavaCoroutine = null;
    }

    [ContextMenu("Double Cash")]
    private void DoubleCash()
    {
        profitMultiplier += 100;
        doubleCashIconImportantInfo.SetActive(true);

        if (doubleCashCoroutine != null)
        {
            StopCoroutine(doubleCashCoroutine);
        }

        doubleCashCoroutine = StartCoroutine(WaitForCashTimer());
        
        AudioDelegator.Instance.PlayAudio(powerUpSoundEffectsSource, doubleCashAudio, 1);

        AnalyticsDelegator.Instance.UsePower("DOUBLE CASH");
    }

    private IEnumerator WaitForCashTimer()
    {
        yield return new WaitForSeconds(doubleCashDuration);

        profitMultiplier -= 100;
        doubleCashIconImportantInfo.SetActive(false);

        doubleCashCoroutine = null;
    }

    public void UpgradePower(string powerName)
    {
        int powerIndex = 0;

        foreach (var power in powers)
        {
            if (powerName == power.Name)
            {
                powerIndex = power.Index;
                break;
            }
        }

        int powerLevel = GetPowerLevel(powerName);

        if (!PlayerState.Instance.VerifyEnoughCash(powers[powerIndex].Prices[powerLevel]))
        {
            UIDelegation.Instance.ShowError("NOT ENOUGH CASH!");
            return;
        }

        PlayerState.Instance.SubtractCash(powers[powerIndex].Prices[powerLevel]);
        powerUpgradeLevels[powerName] = powerLevel + 1;
        SetUpgradePriceAndLevel(powerIndex);

        powers[powerIndex].UpdatePower();

        AudioDelegator.Instance.PlayAudio(audioSource, audioClip, 0.5f);

        AnalyticsDelegator.Instance.TechLabUpgrade(powerName);
    }

    public void UpdateLavaBoost()
    {
        Powers power = powers[0];
        lavaBoost = power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name);
    }

    public void UpdateProfitBoost()
    {
        Powers power = powers[1];
        profitMultiplier = power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name);
    }

    public void UpdateExplosive()
    {
        Powers power = powers[2];
        destroyRadius = (int)(power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name));
    }

    public void UpdatePointsMultiplier()
    {
        Powers power = powers[3];
        pointsMultiplier = power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name);
    }

    public void UpdateFreezeLava()
    {
        Powers power = powers[4];
        freezeDuration = power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name);
    }

    public void UpdateSpeedBoost()
    {
        Powers power = powers[5];
        speedBoost = power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name);
    }

    public void UpdateDoubleCash()
    {
        Powers power = powers[6];
        doubleCashDuration = power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name);
    }

    public int GetPowerLevel(string powerName)
    {
        int powerLevel = 0;

        if (powerUpgradeLevels.ContainsKey(powerName))
        {
            powerLevel = powerUpgradeLevels[powerName];
        }

        return powerLevel;
    }

    public void SetUpgradePriceAndLevel(int powerIndex)
    {
        Powers power = powers[powerIndex];

        int powerLevel = GetPowerLevel(power.Name);

        // Name and description
        powerPanels[powerIndex].transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = GetLocalizedValue(power.Name);
        powerPanels[powerIndex].transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = GetLocalizedValue(power.Description);

        // Level
        powerPanels[powerIndex].transform.GetChild(2).GetComponent<TextMeshProUGUI>().text = GetLocalizedValue("LEVEL {0}", powerLevel);
        // Upgrade Progress Slider
        Transform slider = powerPanels[powerIndex].transform.GetChild(3);
        slider.GetComponent<Slider>().value = (float)powerLevel / power.Prices.Length;
        slider.GetChild(2).GetComponent<TextMeshProUGUI>().text = GetLocalizedValue(power.MainValueKey, power.Level0Value + power.UpgradeValue * powerLevel);

        // Upgrade button
        Transform upgradeButton = powerPanels[powerIndex].transform.GetChild(7);
        // Max level
        if (powerLevel >= powers[powerIndex].Prices.Length)
        {
            upgradeButton.GetComponent<Button>().interactable = false;
            upgradeButton.GetComponent<Image>().color = new(1, 0, 0);

            upgradeButton.GetChild(0).GetChild(0).gameObject.SetActive(false);
            upgradeButton.GetChild(0).GetChild(1).GetComponent<TextMeshProUGUI>().text = "MAX";

            if (upgradeButton.TryGetComponent<ButtonAffordability>(out ButtonAffordability buttonAffordability))
            {
                Destroy(buttonAffordability);
            }
        }
        else
        {
            // Update price
            upgradeButton.GetChild(0).GetChild(1).GetComponent<TextMeshProUGUI>().text = PlayerState.Instance.FormatPrice(power.Prices[powerLevel]);
            upgradeButton.GetComponent<ButtonAffordability>().price = power.Prices[powerLevel];
        }
    }

    public void SetPointsMultiplierText()
    {
        pointsMultiplierText.text = pointsMultiplier + "x";
    }

    private string GetLocalizedValue(string key, params object[] args)
    {
        var table = LocalizationSettings.StringDatabase.GetTable("UI Tables");

        StringTableEntry entry = table.GetEntry(key); ;

        // If no translation, just return the key
        if (entry == null)
        {
            return string.Format(key, args);
        }

        // Use string.Format to replace placeholders with arguments
        return string.Format(entry.LocalizedValue, args);
    }

    public void UpdateAllPowerPanels(int alltimeLowestDepth)
    {
        // If 200, then the value wasn't passed in so we need to get it now
        if (alltimeLowestDepth == 200) {
            alltimeLowestDepth = DataPersistenceManager.Instance.GetGameData().alltimeLowestDepth;
        }

        foreach (var power in powers)
        {
            power.UpdatePower();
            SetUpgradePriceAndLevel(power.Index);

            if (powerLockedPanels[power.Index] == null)
            {
                continue;
            }

            // Power has not been unlocked yet
            if (alltimeLowestDepth > -power.DepthUnlock)
            {
                powerPanels[power.Index].SetActive(false);
                powerLockedPanels[power.Index].SetActive(true);

                // Tell player how to unlock, and how far they are
                Transform lockedPanelTransform = powerLockedPanels[power.Index].transform;
                lockedPanelTransform.GetChild(2).GetComponent<TextMeshProUGUI>().text = GetLocalizedValue("REACH {0} POINTS TO UNLOCK", power.DepthUnlock);
                float progress = (float)-alltimeLowestDepth / power.DepthUnlock;
                lockedPanelTransform.GetChild(3).GetComponent<Slider>().value = progress;
                lockedPanelTransform.GetChild(3).GetChild(2).GetComponent<TextMeshProUGUI>().text = MathF.Floor(progress * 100) + "%";
            }
            // Power has been unlocked
            else
            {
                powerPanels[power.Index].SetActive(true);
                powerLockedPanels[power.Index].SetActive(false);
            }
        }
    }

    public float GetPointsMultiplier()
    {
        return pointsMultiplier;
    }

    public void ReturnToPowerPool(PickUpPowerUp pickUpPowerUp)
    {
        pickUpPowerUp.gameObject.SetActive(false);
        powerUpPools[pickUpPowerUp.powerName].Enqueue(pickUpPowerUp.gameObject);
    }

    public GameObject GetFromPowerPool(string powerName)
    {
        if (powerUpPools[powerName].Count > 0)
        {
            return powerUpPools[powerName].Dequeue();
        }

        foreach (var power in powers)
        {
            if (power.Name != powerName)
            {
                continue;
            }

            return SetUpNewPickUpPowerUp(power.PickUpPrefab, power.GetPowerFunction(), power.Name);
        }

        return null;
    }

    public GameObject SetUpNewPickUpPowerUp(GameObject pickUpItem, Action powerFunction, string powerName)
    {
        GameObject newPickUpItem = Instantiate(pickUpItem);

        newPickUpItem.SetActive(false);

        PickUpPowerUp pickUpPowerUp = newPickUpItem.GetComponent<PickUpPowerUp>();
        pickUpPowerUp.powerUpFunction = powerFunction;
        pickUpPowerUp.powerName = powerName;

        return newPickUpItem;
    }

    public void LoadData(GameData data)
    {
        powers.Add(new(() => { }, "SLOW LAVA", "LAVA MOVES SLOWER", 0, upgradeCashPrices, "{0}%", 0, 1.5f, () => UpdateLavaBoost(), null, 0));
        powers.Add(new(() => { }, "INCREASE PROFIT", "EXTRA PROFIT BOOST", 1, upgradeCashPrices, "{0}%", 0, 5f, () => UpdateProfitBoost(), null, 0));
        powers.Add(new(() => ExplosiveCharge(), "EXPLOSIVE CHARGE", "DESTROYS NEARBY BLOCKS", 2, upgradeCashPrices, "{0} BLOCKS", 8, 1f, () => UpdateExplosive(), explosiveChargeItem, 0));
        powers.Add(new(() => { }, "POINTS MULTIPLIER", "INCREASES YOUR RUN'S SCORE", 3, upgradeCashPrices, "{0}x", 1, 0.1f, () => UpdatePointsMultiplier(), null, 1000));
        powers.Add(new(() => FreezeLava(), "FREEZE LAVA", "TEMPORARILY STOPS THE LAVA", 4, upgradeCashPrices, "{0}s", 1, 0.1f, () => UpdateFreezeLava(), freezeLavaItem, 8000));
        powers.Add(new(() => { }, "SPEED DURATION", "SPEED BOOST LASTS LONGER", 5, upgradeCashPrices, "{0}s", 1, 0.1f, () => UpdateSpeedBoost(), null, 25000));
        powers.Add(new(() => DoubleCash(), "DOUBLE CASH", "TEMPORARILY GIVES MORE CASH", 6, upgradeCashPrices, "{0}s", 3, 0.3f, () => UpdateDoubleCash(), doubleCashItem, 70000));

        this.powerUpgradeLevels = data.powerUpgradeLevels;

        // Create all prefabs if the power up is a pickup type
        foreach (var power in powers)
        {
            // If not a pickup type, or player hasn't unlocked this yet
            if (power.PickUpPrefab == null || data.alltimeLowestDepth > -power.DepthUnlock)
            {
                continue;
            }

            Queue<GameObject> newPool = new();
            for (int i = 0; i != 2; i++)
            {
                newPool.Enqueue(SetUpNewPickUpPowerUp(power.PickUpPrefab, power.GetPowerFunction(), power.Name));
            }
            powerUpPools.Add(power.Name, newPool);

            pickUpPowerNames.Add(power.Name);
        }

        UpdateAllPowerPanels(data.alltimeLowestDepth);
    }

    public void SaveData(ref GameData data)
    {
        data.powerUpgradeLevels = this.powerUpgradeLevels;
    }
    
}