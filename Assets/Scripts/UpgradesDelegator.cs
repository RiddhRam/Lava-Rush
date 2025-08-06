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
    private MineRenderer mineRenderer;
    [SerializeField] private GameObject explosionEffect;
    [SerializeField] private GameObject[] powerPanels;

    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Color surveyRadarColor;

    readonly HashSet<Vector2Int> tilesToDestroy = new();
    readonly HashSet<Vector2Int> tilesToReveal = new();

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip audioClip;

    // Cache
    Tilemap tilemap;
    Vector3Int spriteTilePos;
    readonly List<Vector3> tileWorldPositions = new();
    readonly List<TileBase> tileBasesToDestroy = new();

    ExplosionController explosionController;

    private List<Powers> powers = new();

    [Header("Upgrades")]
    [SerializeField] private SerializableDictionary<string, int> powerUpgradeLevels;

    // Increase Rewards
    public float crateMultiplier;
    // Survey Radar
    public int surveyVisionRadius;
    // Explosive Charge
    public int destroyRadius;
    // Increase Profits
    public float profitMultiplier;
    public float lavaBoost;
    public float speedBoost;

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
        mineRenderer = MineRenderer.Instance;
        playerVehicle = PlayerMovement.Instance.transform;

        //GameObject explosionEffectGO = Instantiate(explosionEffect, playerVehicle.position, new());
        //explosionController = explosionEffectGO.GetComponent<ExplosionController>();
    }

    // Reveal surrounding ores, no rocks, just ores
    [ContextMenu("Survey Radar")]
    private void SurveyRadar() {
        StartCoroutine(SurveyAnimation());
        tilesToReveal.Clear();

        Vector2Int playerPos = new((int) playerVehicle.position.x, (int) playerVehicle.position.y);

        for (int x = -surveyVisionRadius; x <= surveyVisionRadius; x++)
        {
            for (int y = -surveyVisionRadius; y <= surveyVisionRadius; y++)
            {
                if (x * x + y * y <= surveyVisionRadius * surveyVisionRadius) // Check if inside circle
                {
                    AddTileIfOre(new(playerPos.x + x, playerPos.y - y));
                }
            }
        }

        mineRenderer.RevealTiles(tilesToReveal);
    }

    private void AddTileIfOre(Vector2Int newTileToReveal) {
        int tilemapPos = mineRenderer.CalculateTileMapPos(newTileToReveal);
        
        if (tilemapPos < 0)
        {
            return;
        }
        
        if (!mineRenderer.unplacedTilemapsTileValues[tilemapPos].ContainsKey(newTileToReveal))
        {
            return;
        }

        // tile index 1 and up is an ore
        if (mineRenderer.unplacedTilemapsTileValues[tilemapPos][newTileToReveal] > 0)
        {
            tilesToReveal.Add(newTileToReveal);
        }
    }

    private GameObject CreateCircle(float radius, Color circleColor, int positionCount)
    {
        GameObject circleObject = new GameObject("Circle");
        LineRenderer circle = circleObject.AddComponent<LineRenderer>();
        float radiusToUse = radius;

        // Outer ring
        if (circleColor == surveyRadarColor) {
            circle.startWidth = 1f;
            circle.endWidth = 1f;
        } 
        // Inner ring
        else {
            circle.startWidth = radius;
            circle.endWidth = radius;
            radiusToUse /= 2;
        }
        
        circle.loop = true;
        circle.positionCount = positionCount;
        circle.material = defaultMaterial;
        circle.startColor = circleColor;
        circle.endColor = circleColor;
        circle.sortingOrder = 3;

        float multplier = 360f / positionCount;

        for (int i = 0; i < positionCount; i++)
        {
            float angle = i * multplier * Mathf.Deg2Rad;

            float x = Mathf.Cos(angle) * radiusToUse;
            float y = Mathf.Sin(angle) * radiusToUse;

            circle.SetPosition(i, new Vector3(x, y, 0) + playerVehicle.position);
        }
        return circleObject;
    }

    private IEnumerator SurveyAnimation() {

        GameObject outerCircle = CreateCircle(surveyVisionRadius, surveyRadarColor, 40);
        GameObject innerCircle = CreateCircle(surveyVisionRadius, new(surveyRadarColor.r, surveyRadarColor.g, surveyRadarColor.b, 0.4f), 1000);

        float angle = 180;
        GameObject scanner = new GameObject("ScannerLine");
        LineRenderer scannerLine = scanner.AddComponent<LineRenderer>();
        scannerLine.startWidth = 1f;
        scannerLine.endWidth = 1f;
        scannerLine.material = defaultMaterial;
        scannerLine.startColor = Color.white;
        scannerLine.endColor = Color.white;
        scannerLine.positionCount = 2;
        scannerLine.sortingOrder = 3;

        Vector3 start = playerVehicle.position;
        scannerLine.SetPosition(0, start);

        while (angle > -270f)
        {
            angle -= 200f * Time.deltaTime; // 200f = degrees per second
            float rad = angle * Mathf.Deg2Rad;
            
            Vector3 end = start + new Vector3(Mathf.Cos(rad) * surveyVisionRadius, Mathf.Sin(rad) * surveyVisionRadius, 0);
            scannerLine.SetPosition(1, end);
            yield return null;
        }
        
        Destroy(scanner);
        Destroy(outerCircle);
        Destroy(innerCircle);
    }

    // Destroy surrounding ores
    [ContextMenu("Explosive Charge")]
    private void ExplosiveCharge() {
        // If the radius is very large, there's a chance that some ungenerated tiles will be destroyed
        // This gameobject activates any generation triggers if needed

        // Set off any generation triggers first
        // Create a new GameObject for the collider
        GameObject colliderObject = new("GroundCollider");
        Rigidbody2D rb = colliderObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        // Add BoxCollider2D to the new GameObject
        BoxCollider2D boxCollider = colliderObject.AddComponent<BoxCollider2D>();
        boxCollider.isTrigger = true;

        boxCollider.size = new(1, destroyRadius);
        boxCollider.transform.position = new(playerVehicle.position.x, playerVehicle.position.y - destroyRadius/2);
        boxCollider.transform.rotation = new();
        
        StartCoroutine(DestroyGroundCollider(colliderObject));

        // OUTDATED, WE USe A NEW ALGORITHM NOW WHICH DOES NOT USE PHYSICS
        // Very similar to what is used in Driller Controller
        // Have to multiply size by 2.5f, because for some reason it misses tilemaps sometimes
        Collider2D[] colliders = Physics2D.OverlapBoxAll(playerVehicle.position, new(destroyRadius * 2.5f, destroyRadius * 2.5f), 0);

        spriteTilePos = new((int) playerVehicle.position.x, (int) playerVehicle.position.y, (int) playerVehicle.position.z);

        // Show explosion
        explosionController.transform.position = playerVehicle.position;
        explosionController.SetupAndTrigger(destroyRadius);

        foreach (Collider2D collision in colliders) {
            if (!collision.CompareTag("Mine Tag")) {
                continue;
            }

            // OUTDATED, WE USe A NEW ALGORITHM NOW WHICH DOES NOT USE PHYSICS
            //tilemap = mineRenderer.tilemapsDictionary[collision.name];

            tilesToDestroy.Clear();
            // Iterate over nearby tiles within the radius
            for (int x = -destroyRadius; x <= destroyRadius; x++)
            {
                for (int y = -destroyRadius; y <= destroyRadius; y++)
                {
                    if (x * x + y * y <= destroyRadius * destroyRadius) // Check if inside circle
                    {
                        CheckToDestroyTile(spriteTilePos + new Vector3Int(x, y, 0));
                    }
                }
            }

            mineRenderer.DestroyTiles(tilesToDestroy.ToList(), false, playerVehicle.position, true);
        }

        tileWorldPositions.Clear();
        tileBasesToDestroy.Clear();
    }

    private IEnumerator DestroyGroundCollider(GameObject colliderGameObject) {
        yield return new WaitForSeconds(4);

        Destroy(colliderGameObject);
    }

    private void CheckToDestroyTile(Vector3Int currentTilePos) {

        // Check if the tile exists
        if (!tilemap.HasTile(currentTilePos)) {
            return;
        }

        // Have to get the tile index first and then using tileValues array, rather than getting the tilebase from the tilemap
        // otherwise unknown tiles will be destroyed
        int tilemapPos = mineRenderer.CalculateTileMapPos(new(currentTilePos.x, currentTilePos.y));

        if (tilemapPos < 0)
        {
            return;
        }

        tilesToDestroy.Add(new(currentTilePos.x, currentTilePos.y));
        tileBasesToDestroy.Add(tilemap.GetTile(currentTilePos));
        tileWorldPositions.Add(tilemap.GetCellCenterWorld(currentTilePos));
    }

    public void UpgradePower(string powerName) {
        int powerIndex = 0;

        foreach (var power in powers) {
            if (powerName == power.Name) {
                powerIndex = power.Index;
                break;
            }
        }

        int powerLevel = GetPowerLevel(powerName);

        if (!PlayerState.Instance.VerifyEnoughCash(powers[powerIndex].Prices[powerLevel])) {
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
    /*
        public void UpdateRadar() {
            Powers power = powers[0];
            surveyVisionRadius = (int)(power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name));
        }

        public void UpdateExplosive() {
            Powers power = powers[1];
            destroyRadius = (int)(power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name));
        }
    

    public void UpdateRewardBoost()
    {
        Powers power = powers[4];
        crateMultiplier = power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name);
    }*/

    public void UpdateLavaBoost() {
        Powers power = powers[0];
        lavaBoost = power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name);
    }
    
    public void UpdateProfitBoost() {
        Powers power = powers[1];
        profitMultiplier = power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name);
    }

    public void UpdateSpeedBoost() {
        Powers power = powers[2];
        speedBoost = power.Level0Value + power.UpgradeValue * GetPowerLevel(power.Name);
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

    public void SetUpgradePriceAndLevel(int powerIndex) {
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

            if (upgradeButton.TryGetComponent<ButtonAffordability>(out ButtonAffordability buttonAffordability)) {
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

    public void UpdateAllPowerPanels()
    {
        foreach (var power in powers)
        {
            power.UpdatePower();
            SetUpgradePriceAndLevel(power.Index);
        }
    }

    public void LoadData(GameData data)
    {
        powers.Add(new(() => { }, "SLOW LAVA", "LAVA MOVES SLOWER", 0, upgradeCashPrices, false, true, "{0}%", 0, 1.5f, () => UpdateLavaBoost()));
        powers.Add(new(() => { }, "INCREASE PROFIT", "EXTRA PROFIT BOOST", 1, upgradeCashPrices, false, true, "{0}%", 0, 5f, () => UpdateProfitBoost()));
        powers.Add(new(() => { }, "SPEED DURATION", "SPEED BOOST LASTS LONGER", 2, upgradeCashPrices, false, true, "{0}s", 1, 0.1f, () => UpdateSpeedBoost()));

        this.powerUpgradeLevels = data.powerUpgradeLevels;

        UpdateAllPowerPanels();
    }

    public void SaveData(ref GameData data)
    {
        data.powerUpgradeLevels = this.powerUpgradeLevels;
    }
}