using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;

public class MineRenderer : MonoBehaviour, IDataPersistence
{
    private static MineRenderer _instance;
    public static MineRenderer Instance
    {
        get
        {
            if (_instance == null)
            {
                // Try to find an existing one in the scene
                _instance = FindFirstObjectByType<MineRenderer>();
            }
            return _instance;
        }
    }

    [Header("Tilemaps")]
    // Have to change through hierarchy not through here
    [SerializeField] private int visionRadius;
    public GameObject mineTilemapPrefab;  // Reference to the Tilemap component
    public TileBase unknownTile;
    public TileBase rockTile;

    // These are used to reveal which tile is at a position, includes base rock tile, and ores
    public TileBase cashTile;

    public TileBase verticalObstacleTile;
    public TileBase verticalRightObstacleTile;
    public TileBase verticalLeftObstacleTile;
    public TileBase horizontalObstacleTile;
    public TileBase horizontalLeftObstacleTile;
    public TileBase horizontalRightObstacleTile;
    public TileBase loneObstacleTile;

    public TileBase OutlineTile;
    public Tilemap outlineTilemap;

    // MUST BE AN EVEN NUMBER
    private const int maxTilemapsAtOnce = 10;
    // Half the width of the map, measured in tiles
    private readonly Vector2Int gridSize = new(36, 12);
    // Array of tile values for each chunk in each tilemap (row)
    // [chunk row] [tile world x-coordinate] [tile world y-coordinate]
    // Tiles will start in unplaced, then are copied (but not removed) to revealed when revealed, then remove from unplaced and revealed and placed in destroyed when destroyed
    // destroyed and revealed are used to save the game
    public Dictionary<int, SerializableDictionary<Vector2Int, int>> unplacedTilemapsTileValues = new();
    private Dictionary<int, SerializableDictionary<Vector2Int, int>> revealedTilemapsTileValues = new();
    // This doesn't need to be a dictionary, just a list, because we already know the tile value
    // If a tile is destroyed, it will be set to null
    // It's going to stay as a list as a future anti cheat measure
    // We can see if the user is creating materials out of nowhere or has made more money than possible from this mine
    private Dictionary<int, SerializableDictionary<Vector2Int, int>> destroyedTilemapsTileValues = new();
    // Use this to get a tilemap rather than calling GetComponent each time a tilemap is being mined
    // string = tilemap gameobject name
    // public so DrillerController can easily use it
    public Dictionary<string, Tilemap> tilemapsDictionary = new();
    // Array of the tilemap Game objects, same as above, but in a 2d array rather than a dictionary with the string as the key
    public Dictionary<int, Tilemap> tilemaps = new();
    readonly List<int> tilemapsNeeded = new List<int>();

    public GameObject obstacleTilePrefab;

    public Transform mapEdgeBorders;

    private int alltimeLowestDepth;

    private const string cashTileName = "Cash Tile";
    const int cashPrice = 10;

    [SerializeField] private int seed;
    public int highestRow = 0;

    // 0 = Not created
    // 1 = in the process of initializing
    // 2 = initialized
    public int mineInitialization = 0;

    [Header("Displays")]
    public TextMeshProUGUI currentMineValueText;
    public TextMeshProUGUI bestScoreMenuText;
    public TextMeshProUGUI bestScoreGameText;
    public Transform bestScoreTransform;
    public GameObject askForReviewScreen;

    private Dictionary<string, int> quantities = new();
    [SerializeField] ParticleSystem vacuumPrefab;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip audioClip;

    [Header("Cache")]
    private readonly Queue<ParticleSystem> particlePool = new();
    private readonly Queue<GameObject> tileObstacles = new();
    // string = tilemap name, HashSet<GameObject> = hashset of all tile obstacles for that tilemap
    private readonly Dictionary<string, HashSet<GameObject>> tileObstaclesForTilemaps = new();
    private List<GameObject> mineTilemaps = new();
    private readonly List<Vector2Int> initializeTiles = new() { new(-4, -4), new(-3, -4), new(-2, -4), new(-1, -4), new(0, -4), new(1, -4), new(2, -4), new(3, -4) };

    public Volume volume; // Assign in Inspector or find via script
    private Vignette vignette;

    // Precompute reusable values
    float invGridHeight; // Precompute inverse for division
    int mapHalfLength;
    System.Random rng = new();

    GameObject obj;
    private int tilemapPos;
    private Tilemap tilemap;
    private TileBase tileMined;
    private int tileValue;
    private bool oreMined;
    private int tilemapRow;
    readonly List<Tilemap> destroyTilemapsToEdit = new();
    readonly List<List<Vector3Int>> destroyTilesForTilemaps = new();
    readonly HashSet<Vector2Int> tilesToReveal = new();
    readonly List<Tilemap> revealTilemapsToEdit = new();
    readonly List<List<Vector3Int>> revealTilesForTilemaps = new();
    int tilemapIndex;
    int identifiedTile;
    SerializableDictionary<Vector2Int, int> unplacedTilemapsTileValueDictionary;
    int oresMined;
    int size;
    Vector3Int[] tilesToSet;
    TileBase[] tilesBeingRevealed;
    Vector3Int vectorValue;
    Tilemap mineTilemap;
    private bool cloudLoading = false;
    // Actually current blocks mined, not ores. And its lifetime ores, not the current run
    public System.Numerics.BigInteger blocksMined = 0;
    public double currentMineValue = 0;
    public int minVeinRadius;
    public int maxVeinRadius;
    public int minVeinCount;
    public int maxVeinCount;

    public GameObject currentPickUpItem;

    public bool soloMineLoaded = false;
    int seedInUse;

    void Awake()
    {
        volume.profile.TryGet(out vignette);

        invGridHeight = 1f / -gridSize.y; // Precompute inverse for division
        mapHalfLength = gridSize.x / 2;

        for (int i = 0; i != maxTilemapsAtOnce; i++)
        {
            GameObject mineTilemapGameObject = Instantiate(mineTilemapPrefab);

            mineTilemapGameObject.transform.SetParent(transform);
            mineTilemapGameObject.name = "Row " + (i + 1);

            ReturnMineTilemapObject(mineTilemapGameObject);

            // Get the component once, then no need to do it again later
            Tilemap mineTilemap = mineTilemapGameObject.GetComponent<Tilemap>();
            tilemapsDictionary.Add(mineTilemapGameObject.name, mineTilemap);

            tilemapsNeeded.Add(-1);

            // 7 = minGapWidth, 2 = number of gaps, 36 = tilemap width. 22 = max number of obstacle tiles per tilemap. Only 1 in 3 tilemaps have obstacles so create about 9 per tilemap
            for (int j = 0; j != 9; j++)
            {
                GameObject obstacle = CreateNewObstacleTile();
                ReturnObstacleTile(obstacle);
            }
        }

        // Create particle object pool
        for (int i = 0; i != 30; i++)
        {
            var ps = Instantiate(vacuumPrefab, new(), Quaternion.identity);

            ps.gameObject.SetActive(false);
            particlePool.Enqueue(ps);

            UIDelegation.Instance.CreateCashPickUpObject();
        }
    }

    void Update() {
        int playerPos = (int)PlayerMovement.Instance.transform.position.y;
        // Map edge borders
        mapEdgeBorders.position = new(0, playerPos, 0);

        // Tilemaps
        int midway = maxTilemapsAtOnce / 2 - 1;

        // Find which tilemaps are no longer needed. Further down, get rid of them, then create new ones.
        for (int i = 0; i != maxTilemapsAtOnce; i++)
        {
            int modifier = 0;
            // 4 tilemaps below, 5 tilemaps above and 1 that the player is on
            if (i < midway)
            {
                modifier = gridSize.y * (midway - i);
            }
            else if (i > 4)
            {
                modifier = -gridSize.y * (i - midway);
            }

            tilemapsNeeded[i] = CalculateTileMapPos(new(0, playerPos + modifier));
        }

        // If key is no longer in the tilemapsNeeded list, then get rid of that tilemap.
        // Most of these are tilemaps that we passed, but if the player goes far down, then quickly back up, it gets rid of tilemaps we haven't reached yet too
        List<int> keysToRemove = new();

        // First find the keys
        foreach (var key in tilemaps.Keys)
        {
            if (!tilemapsNeeded.Contains(key))
            {
                keysToRemove.Add(key);
            }
        }

        // Now remove the keys from everything and get rid of the tilemap
        foreach (var key in keysToRemove)
        {
            // Return obstacles
            string tilemapName = tilemaps[key].name;
            if (tileObstaclesForTilemaps.ContainsKey(tilemapName))
            {

                HashSet<GameObject> tileObstacles = tileObstaclesForTilemaps[tilemaps[key].name];
                foreach (var obstacle in tileObstacles)
                {
                    ReturnObstacleTile(obstacle);
                }
                tileObstaclesForTilemaps.Remove(tilemaps[key].name);
            }

            BoundsInt bounds = tilemaps[key].cellBounds;

            // Set all outlines to be empty in this area because it's no longer needed
            int volume = bounds.size.x * bounds.size.y;
            TileBase[] tiles = new TileBase[volume];
            outlineTilemap.SetTilesBlock(bounds, tiles);

            // Then everything else
            ReturnMineTilemapObject(tilemaps[key].gameObject);

            tilemaps.Remove(key);
            unplacedTilemapsTileValues.Remove(key);
            revealedTilemapsTileValues.Remove(key);
            destroyedTilemapsTileValues.Remove(key);
        }

        // Create new tilemaps if needed
        for (int i = 0; i != maxTilemapsAtOnce; i++)
        {
            if (tilemapsNeeded[i] < 0)
            {
                continue;
            }

            if (!tilemaps.ContainsKey(tilemapsNeeded[i]))
            {
                CreateTiles(tilemapsNeeded[i] + 1);
            }
        }
    }

    // Called when game first loads, and the RefineryController calls this when it's battery reaches 0
    public void InitializeMine()
    {
        // If mineInitialization == 1 then the user already saw the first few blocks before they left the game
        // Don't make a new seed, just use the last one
        if (mineInitialization < 2)
        {
            // My birthday: Dec 8
            System.DateTime epoch = new System.DateTime(2024, 12, 8, 0, 0, 0, System.DateTimeKind.Utc);

            seed = (int)(System.DateTime.UtcNow - epoch).TotalSeconds;

            Random.InitState(seed);
            seedInUse = seed;
        }

        // Clear all dictionaries in reveal and destroyed array
        unplacedTilemapsTileValueDictionary.Clear();
        destroyedTilemapsTileValues.Clear();
        revealedTilemapsTileValues.Clear();

        // Reveal the entry blocks, by calling destroy the tiles above the first few surface blocks
        // Even though there's no tiles here, it uses to vision radius to reveal other tiles around it
        // This is better than calling RevealTiles it doesn't just reveal the first few surface blocks
        DestroyTiles(initializeTiles, true);

        mineInitialization = 2;
        SaveGame();

        AnalyticsDelegator.Instance.InitializeMine(highestRow);
    }

    // Places tiles in a 25x12 rectangle, starting from (-mapHalfLength, -5) and going to the right and downward
    public void CreateTiles(int chunkRow)
    {
        if (tilemaps.ContainsKey(chunkRow - 1))
        {
            return;
        }

        if (chunkRow > highestRow)
        {
            highestRow = chunkRow;
        }

        // Generate new tilemap
        string tileMapName = GetMineTilemapObject().name;
        mineTilemap = tilemapsDictionary[tileMapName];

        // i = the x coordinate of the chunk;
        // (chunkRow - 1) * -gridSize.y - 5 - y = the y coordinate of the chunk

        // y = y coordinate of tile
        // x = x coordinate of tile
        SerializableDictionary<Vector2Int, int> unplacedTilemapsTileValue = new();

        List<Vector3Int> tilePositions = GetAllTilePositions(mineTilemap);

        int size = (gridSize.x * gridSize.y) + tilePositions.Count;

        Vector3Int[] tilesToSet = new Vector3Int[size];
        TileBase[] tilesBeingChanged = new TileBase[size];

        // Manually destroy all the previous tiles
        for (int i = 0; i != tilePositions.Count; i++)
        {
            tilesToSet[i] = tilePositions[i];
            tilesBeingChanged[i] = null;
        }

        // Pick off from this index
        int count = tilePositions.Count;

        // Set the base tiles of the chunk to unknown tile
        for (int y = 0; y < gridSize.y; y++)
        {
            for (int x = 0; x < gridSize.x; x++)
            {
                Vector3Int tilePosition = new(x - mapHalfLength, CalculateTileYPos(chunkRow, y), 0);

                // Add this coordinate, use a base tile
                // Level 1 base tile = 0, level 2 = 4, level 3 = 8
                unplacedTilemapsTileValue.Add(new(tilePosition.x, tilePosition.y), 0);

                tilesToSet[count] = tilePosition;
                tilesBeingChanged[count] = unknownTile;

                count++;
            }
        }

        mineTilemap.SetTiles(tilesToSet, tilesBeingChanged);
        HashSet<Vector2Int> tilesToReveal = new();

        // Now place ore veins and obstacles throughout the chunk
        GenerateOreVeins(ref unplacedTilemapsTileValue, ref tilesToReveal, chunkRow);

        // The obstacles will be revealed to the player, before they even reach it
        GenerateObstacles(ref unplacedTilemapsTileValue, ref tilesToReveal, chunkRow, tileMapName);

        GeneratePowers(chunkRow);

        // This makes it so frustum culling for the tilemap renderers is accurate and based on the position of the tiles,
        // not the tilemap
        // Also makes it easier to manually find each tile position
        mineTilemap.CompressBounds();

        tilemaps[chunkRow - 1] = mineTilemap;
        unplacedTilemapsTileValues[chunkRow - 1] = unplacedTilemapsTileValue;
        revealedTilemapsTileValues[chunkRow - 1] = new();
        destroyedTilemapsTileValues[chunkRow - 1] = new();

        RevealTiles(tilesToReveal);
    }

    private void GenerateOreVeins(ref SerializableDictionary<Vector2Int, int> unplacedTilemapsTileValue, ref HashSet<Vector2Int> tilesToReveal, int chunkRow)
    {
        // None for the start
        if (chunkRow < 4)
        {
            return;
        }

        // We will reveal the ores before the player even reaches them, so they can stay engaged and actually mine things on purpose
        // If we don't reveal these, they will just feel like they are meant to avoid obstacles
        // This gives them constant rewards throughout the game and gives more decisions for the player to make

        Random.InitState(seedInUse + chunkRow);
        int veinCount = Random.Range(minVeinCount, maxVeinCount);

        int count = 0;

        for (int v = 0; v < veinCount; v++)
        {
            // Randomly choose the center position for each vein within the chunk
            int centerX = Random.Range(0, gridSize.x);
            int centerY = Random.Range(0, gridSize.y);
            int radius = Random.Range(minVeinRadius, maxVeinRadius); // Radius of 2-4 tiles for variation

            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    // Create a random offset to make the blob shape irregular
                    float distanceFromCenter = Mathf.Sqrt(x * x + y * y) + Random.Range(-0.5f, 0.5f);

                    // Only place tiles within the defined radius and randomness threshold
                    if (distanceFromCenter > radius)
                    {
                        continue;
                    }

                    int tileX = centerX + x;
                    int tileY = centerY + y;

                    // Ensure we stay within grid bounds
                    if (tileX < 0 || tileX >= gridSize.x || tileY < 0 || tileY >= gridSize.y)
                    {
                        continue;
                    }

                    // Get the position and place the ore in the SerializableDictionary
                    Vector2Int tilePosition = new(tileX - mapHalfLength, CalculateTileYPos(chunkRow, tileY));

                    unplacedTilemapsTileValue[tilePosition] = 1;
                    tilesToReveal.Add(tilePosition);
                    count++;
                }
            }
        }
    }

    public void GenerateObstacles(ref SerializableDictionary<Vector2Int, int> unplacedTilemapsTileValue, ref HashSet<Vector2Int> tilesToReveal, int chunkRow, string tileMapName) {
        // We will reveal the obstacles before the player even reaches them, so they can plan out a route

        // This ensures that the obstacles aren't too close to the edge
        // Why?
        // There is a (very rare) edge where the obstacle of one tilemap is placed at the very last row
        // and the next tilemap's obstacle is at the very first row. And none of the obstacles overlap
        // This means that there are no open gaps for the player to fit through, since the first obstacle's gap
        // will lead directly into the second obstacle
        // THIS EDGE CASE DOESN'T APPLY ANYMORE BECAUSE NOW NO CONSECUTIVE TILEMAPS HAVE OBSTACLES BUT I'M STILL LEAVING IT HERE
        int y = rng.Next(0, gridSize.y - 8);

        int globalY;

        // No obstacles for the start, or every 4th tilemap. Only edge obstacles
        if (chunkRow < 6 || chunkRow % 4 != 0)
        {
            globalY = -1;
        }
        else
        {
            globalY = CalculateTileYPos(chunkRow, y);
        }

        // Add borders to the edge of the map
        for (int i = CalculateTileYPos(chunkRow, 0); i != CalculateTileYPos(chunkRow, gridSize.y); i--)
        {
            Vector2Int leftTilePos = new(-1 - mapHalfLength, i);
            unplacedTilemapsTileValue[leftTilePos] = 5;

            Vector2Int rightTilePos = new(mapHalfLength, i);
            unplacedTilemapsTileValue[rightTilePos] = 5;

            if (i == globalY)
            {
                unplacedTilemapsTileValue[leftTilePos] = 7;
                unplacedTilemapsTileValue[rightTilePos] = 6;
            }

            tilesToReveal.Add(leftTilePos);
            tilesToReveal.Add(rightTilePos);
        }

        if (globalY == -1)
        {
            return;
        }

        // IF YOU CHANGE gaps OR minGapWidth, CHANGE THE CONSTANT IN Awake() TOO
        int gaps = 2;
        const int minGapWidth = 8;
        const int largeGapWidth = 9;
        int widthToUse = minGapWidth;

        // When further down, and 33% chance
        if (chunkRow > 120 && rng.NextDouble() < 0.33)
        {
            gaps = 1;
        }

        // Before 8000 (8000 / gridSize.y = 666.66) and 33% change
        if (chunkRow < 666 && rng.NextDouble() < 0.33)
        {
            widthToUse = largeGapWidth;
        }

        // X values of where the gaps are
        HashSet<int> gapXs = new();

        // Create gaps that do not overlap
        for (int i = 0; i < gaps; i++)
        {
            int startX;
            int attempts = 0;

            // find a start that doesn't overlap any existing occupied X
            do
            {
                startX = rng.Next(0, gridSize.x - widthToUse + 1);
                attempts++;
            }
            // check if any of the widthToUse cells collide, and cap attempts
            while (Enumerable.Range(startX, widthToUse).Any(x => gapXs.Contains(x))
                && attempts < 300);

            // if we gave up, skip this gap
            if (attempts >= 300)
                continue;

            // reserve all widthToUse cells for this gap
            foreach (var x in Enumerable.Range(startX, widthToUse))
                gapXs.Add(x);
        }

        HashSet<Vector2Int> obstacleTilePositions = new();

        // Choose the right obstacle tiles
        for (int i = 0; i != gridSize.x; i++)
        {
            Vector2Int obstacleTilePos = new(i - mapHalfLength, CalculateTileYPos(chunkRow, y));
            // Placeholder, and most common value
            // horizontalObstacleTile
            unplacedTilemapsTileValue[obstacleTilePos] = 2;

            // Determine if we need to use another tilebase
            // If none to the right or left
            if (gapXs.Contains(i - 1) && i != 0 && gapXs.Contains(i + 1) && i != gridSize.x - 1)
            {
                // loneObstacleTile
                unplacedTilemapsTileValue[obstacleTilePos] = 8;
            }
            // None to the left
            else if (gapXs.Contains(i - 1) && i != 0)
            {
                // One obstacle to the right
                if (!gapXs.Contains(i + 1))
                {
                    // horizontalLeftObstacleTile
                    unplacedTilemapsTileValue[obstacleTilePos] = 3;
                }
            }
            // None to the right
            else if (gapXs.Contains(i + 1) && i != gridSize.x - 1)
            {
                // One obstacle to the left
                if (!gapXs.Contains(i - 1))
                {
                    // horizontalRightObstacleTile
                    unplacedTilemapsTileValue[obstacleTilePos] = 4;
                }
            }

            tilesToReveal.Add(obstacleTilePos);
            obstacleTilePositions.Add(obstacleTilePos);
        }

        // Place gaps in the obstacles
        foreach (var gapX in gapXs)
        {
            Vector2Int gapTilePos = new(gapX - mapHalfLength, globalY);
            unplacedTilemapsTileValue[gapTilePos] = 0;

            tilesToReveal.Remove(gapTilePos);
            obstacleTilePositions.Remove(gapTilePos);
        }

        // Track the objects we get from the pool so we can return it later
        HashSet<GameObject> obstacleTilesForTilemap = new();

        // Place obstacles to where the remaining obstacle tiles are
        foreach (var obstacleTilePos in obstacleTilePositions)
        {
            GameObject obstacleTile = GetObstacleTile();
            obstacleTile.transform.position = new(obstacleTilePos.x + 0.5f, obstacleTilePos.y + 0.5f, 0);
            obstacleTile.SetActive(true);
            obstacleTilesForTilemap.Add(obstacleTile);
        }

        tileObstaclesForTilemaps[tileMapName] = obstacleTilesForTilemap;

        return;
    }

    public void GeneratePowers(int chunkRow)
    {
        // Only every 10th tilemap
        if (chunkRow % 10 != 0)
        {
            return;
        }

        // Only 1 active at a time
        if (currentPickUpItem != null)
        {
            UpgradesDelegator.Instance.ReturnToPowerPool(currentPickUpItem.GetComponent<PickUpPowerUp>());
        }

        string powerToUse = UpgradesDelegator.Instance.pickUpPowerNames[rng.Next(0, UpgradesDelegator.Instance.pickUpPowerNames.Count)];

        GameObject pickUpItem = UpgradesDelegator.Instance.GetFromPowerPool(powerToUse);

        // Don't place near the edges
        int x = rng.Next(-mapHalfLength + 8, mapHalfLength - 8);

        // Dont place on an obstacle tile (obstacle tiles will be placed before the power up in the grid)
        // This is only necessary on chunk rows that are common multiples of 4 and 10, because thats how often obstacle and power ups are spawned respectively
        int y = rng.Next(gridSize.y - 8, gridSize.y);

        pickUpItem.transform.position = new(x, CalculateTileYPos(chunkRow, y), 0);
        pickUpItem.SetActive(true);
        currentPickUpItem = pickUpItem;
    }

    public void RevealTiles(HashSet<Vector2Int> tilesToReveal)
    {
        revealTilemapsToEdit.Clear();
        revealTilesForTilemaps.Clear();

        foreach (Vector2Int tileToReveal in tilesToReveal)
        {
            // Get tilemap pos index from dictionary
            tilemapPos = CalculateTileMapPos(tileToReveal);

            if (tilemapPos < 0)
            {
                continue;
            }

            unplacedTilemapsTileValueDictionary = unplacedTilemapsTileValues[tilemapPos];

            if (unplacedTilemapsTileValueDictionary == null || !unplacedTilemapsTileValueDictionary.ContainsKey(tileToReveal))
            {
                continue;
            }

            // Save tilemap
            tilemap = tilemaps[tilemapPos];

            // Make sure that we know this tilemap will be edited later
            if (!revealTilemapsToEdit.Contains(tilemap))
            {
                revealTilemapsToEdit.Add(tilemap);
                revealTilesForTilemaps.Add(new());
            }

            // Get index of tilemap from list
            tilemapIndex = revealTilemapsToEdit.IndexOf(tilemap);

            // Find out what the tile is and set it as the z value to the vector 3
            tileValue = unplacedTilemapsTileValueDictionary[tileToReveal];

            revealTilesForTilemaps[tilemapIndex].Add(new(tileToReveal.x, tileToReveal.y, tileValue));

            // Save to revealedTilemapsTileValues
            revealedTilemapsTileValues[tilemapPos][tileToReveal] = tileValue;
        }

        // Finally reveal the tiles
        for (int i = 0; i != revealTilemapsToEdit.Count; i++)
        {
            size = revealTilesForTilemaps[i].Count;

            tilesToSet = new Vector3Int[size];
            tilesBeingRevealed = new TileBase[size];
            TileBase[] tilesBeingOutlined = new TileBase[size];

            for (int j = 0; j != size; j++)
            {
                vectorValue = revealTilesForTilemaps[i][j];
                tilesToSet[j] = new(vectorValue.x, vectorValue.y);
                tilesBeingRevealed[j] = GetTileBase(vectorValue.z);
                tilesBeingOutlined[j] = OutlineTile;
            }

            revealTilemapsToEdit[i].SetTiles(tilesToSet, tilesBeingRevealed);
            OutlineTiles(tilesToSet, tilesBeingOutlined);
        }

        outlineTilemap.CompressBounds();
    }

    public void OutlineTiles(Vector3Int[] tilesToOutline, TileBase[] outlineTileBases)
    {
        if (tilesToOutline.Length == 0)
        {
            return;
        }

        // If already provided for us, then we are already done
        if (outlineTileBases.Length != 0)
        {
            outlineTilemap.SetTiles(tilesToOutline, outlineTileBases);
            return;
        }
    }

    public void DestroyTiles(List<Vector2Int> tilesToDestroy, bool loading, Vector3 vehiclePos = new())
    {
        oresMined = 0;

        destroyTilemapsToEdit.Clear();
        destroyTilesForTilemaps.Clear();
        tilesToReveal.Clear();
        revealTilemapsToEdit.Clear();
        revealTilesForTilemaps.Clear();

        bool generateParticles = false;
        // If its not Vector3.zero, then it was initialized because there needs to be particles generated
        if (Vector3.Distance(vehiclePos, new()) > 0.1f)
        {
            generateParticles = true;
        }

        foreach (Vector3Int tileToDestroy in tilesToDestroy.Select(v => (Vector3Int)v))
        {
            tilemapPos = CalculateTileMapPos(new(tileToDestroy.x, tileToDestroy.y));

            if (tilemapPos < 0)
            {
                continue;
            }

            tilemap = tilemaps[tilemapPos];

            if (!destroyTilemapsToEdit.Contains(tilemap))
            {
                destroyTilemapsToEdit.Add(tilemap);
                destroyTilesForTilemaps.Add(new());
            }

            tilemapIndex = destroyTilemapsToEdit.IndexOf(tilemap);
            destroyTilesForTilemaps[tilemapIndex].Add(tileToDestroy);

            tileValue = 0;
            // Move tile to destroyed
            // fails when initializing because the first row that has DestroyTiles being called on it isn't actually part of the map
            // revealedTilemapsTileValues is a subset of unplacedTilemapsTileValues
            // it's just a quick way to reveal the first few tiles
            try
            {
                unplacedTilemapsTileValues[tilemapPos].Remove(new(tileToDestroy.x, tileToDestroy.y));
                revealedTilemapsTileValues[tilemapPos].Remove(new(tileToDestroy.x, tileToDestroy.y));
            }
            catch
            {
            }

            // Destroy the tile by setting to null and saving it
            destroyedTilemapsTileValues[tilemapPos][new(tileToDestroy.x, tileToDestroy.y)] = tileValue;

            // If the mine is being loaded from a save, don't reveal tiles, unless the top row
            if (loading && tileToDestroy.y != -4)
            {
                continue;
            }

            int visionBoost = 0;

            // Reveal new tiles
            // Search in a radius around tileToDestroy
            for (int x = 0; x <= visionRadius + visionBoost; x++)
            {
                int yLimit = visionRadius - x + visionBoost;
                for (int y = 0; y <= yLimit; y++)
                {
                    // Add all 4 quadrants
                    tilesToReveal.Add(new(tileToDestroy.x + x, tileToDestroy.y + y));
                    tilesToReveal.Add(new(tileToDestroy.x - x, tileToDestroy.y + y));
                    tilesToReveal.Add(new(tileToDestroy.x - x, tileToDestroy.y - y));
                    tilesToReveal.Add(new(tileToDestroy.x + x, tileToDestroy.y - y));
                }
            }

            // If one of the top row tiles, don't count towards stats
            if (tileToDestroy.y == -4 || loading)
            {
                continue;
            }

            tileMined = tilemap.GetTile(tileToDestroy);

            // Get tile index among the array of all tile values (including non ores)
            identifiedTile = GetTileIndex(tileMined);
            oreMined = true;

            // tile index 1 and up is an ore
            if (identifiedTile > 0)
            {
                if (generateParticles)
                {
                    SpawnVacuum(tileToDestroy, vehiclePos, new(157 / 255f, 253 / 255f, 254 / 255f));
                    UIDelegation.Instance.ShowCashPickUpPrefab(tileToDestroy);
                }
            }
            else
            {
                oreMined = false;
            }

            if (!oreMined)
            {
                continue;
            }

            oresMined++;

            // Increment number of ores (supports multiple types) we mined
            if (!quantities.ContainsKey(cashTileName))
            {
                quantities[cashTileName] = 1;
            }
            else
            {
                quantities[cashTileName]++;
            }
        }

        if (oresMined > 0)
        {
            FlashVignette();
            ShortSpeedBurst();
        }

        // Finally delete the tiles
        for (int i = 0; i != destroyTilemapsToEdit.Count; i++)
        {

            size = destroyTilesForTilemaps[i].Count;

            Vector3Int[] tilesToSet = new Vector3Int[size];
            TileBase[] tilesBeingChanged = new TileBase[size];

            // Set tiles being destroyed
            for (int j = 0; j != size; j++)
            {
                tilesToSet[j] = destroyTilesForTilemaps[i][j];
                // Leave tilesBeingChanged[j] and as null since we are destroying it
            }

            destroyTilemapsToEdit[i].SetTiles(tilesToSet, tilesBeingChanged);
        }

        // If not loading
        if (!loading)
        {
            blocksMined += tilesToDestroy.Count;
            PlayerState.Instance.NewBlockMined(oresMined, tilesToDestroy.Count);
        }

        // Track cash made so far, and pay the player too
        if (quantities.ContainsKey(cashTileName))
        {
            float currentPrice = GetCashPrice();
            double cashEarned = quantities[cashTileName] * currentPrice;

            currentMineValue += cashEarned;
            currentMineValueText.text = PlayerState.Instance.FormatPrice((System.Numerics.BigInteger)currentMineValue);

            // Reward player and update stats
            PlayerState.Instance.AddCash(cashEarned, true);
            DailyChallengeDelegator.Instance.CollectedCash(cashEarned);
        }

        quantities.Clear();

        // Reveal the tiles
        RevealTiles(tilesToReveal);
    }

    private Coroutine flashCoroutine;
    private Coroutine speedCoroutine;

    public void FlashVignette()
    {
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    public void ShortSpeedBurst()
    {
        if (speedCoroutine != null)
        {
            StopCoroutine(speedCoroutine);
        }
        speedCoroutine = StartCoroutine(SpeedRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        // Set to white
        vignette.color.Override(Color.white);
        //vignette.intensity.Override(0.4f);

        float duration = 0.5f; // Fade duration
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float progress = t / duration;
            vignette.color.value = Color.Lerp(Color.white, Color.black, progress);
            yield return null;
        }

        //vignette.intensity.Override(0.3f);
        // Ensure final color is black
        vignette.color.Override(Color.black);
        flashCoroutine = null;
    }

    private IEnumerator SpeedRoutine()
    {
        PlayerMovement playerMovement = PlayerMovement.Instance;

        float duration = UpgradesDelegator.Instance.speedBoost; // Wait duration
        float t = 0f;

        playerMovement.SetSpeed(playerMovement.GetOriginalSpeed() * 1.3f);

        PlaySpeedBoostAudio();

        while (t < duration)
        {
            t += Time.deltaTime;
            yield return null;
        }

        playerMovement.SetSpeed(playerMovement.GetOriginalSpeed());

        speedCoroutine = null;
    }

    public void SpawnVacuum(Vector3 from, Vector3 to, Color colour)
    {
        // Instantiate at source
        var ps = GetParticleFromPool();

        // No particle was available
        if (ps == null)
        {
            return;
        }

        ps.transform.position = from;
        ps.gameObject.SetActive(true);

        // Tint
        var main = ps.main;
        main.startColor = colour;

        // Compute direction and force so particles reach target ~75‑90 % of lifetime
        var dir = (to - from).normalized;
        var distance = Vector3.Distance(from, to);
        var forceMag = 2f * distance / main.startLifetime.constant;

        var fol = ps.forceOverLifetime;
        fol.enabled = true;
        fol.x = dir.x * forceMag;
        fol.y = dir.y * forceMag;
        fol.z = dir.z * forceMag;

        // orient swirl around travel axis
        var vol = ps.velocityOverLifetime;
        vol.enabled = true;
        vol.orbitalZ = new ParticleSystem.MinMaxCurve(6f);

        ps.Play();

        StartCoroutine(ReturnParticleToPool(ps));
    }

    private ParticleSystem GetParticleFromPool() {
        if (particlePool.Count > 0)
        {
            return particlePool.Dequeue();
        }
        return null;
    }

    private IEnumerator ReturnParticleToPool(ParticleSystem particle) {
        yield return new WaitForSeconds(particle.main.startLifetime.constant);

        particlePool.Enqueue(particle);
        particle.gameObject.SetActive(false);
    }

    // Get the index of the tile
    public int GetTileIndex(TileBase tileToIdentify) {
        // Compare the names only

        if (tileToIdentify.name == rockTile.name)
        {
            return 0;
        }

        // Cash tile
        if (tileToIdentify.name == cashTile.name)
        {
            return 1;
        }

        // Obstacle tiles
        if (tileToIdentify.name == loneObstacleTile.name)
        {
            return 8;
        }
        if (tileToIdentify.name == verticalRightObstacleTile.name)
        {
            return 7;
        }
        if (tileToIdentify.name == verticalLeftObstacleTile.name)
        {
            return 6;
        }
        if (tileToIdentify.name == verticalObstacleTile.name)
        {
            return 5;
        }
        if (tileToIdentify.name == horizontalRightObstacleTile.name)
        {
            return 4;
        }
        if (tileToIdentify.name == horizontalLeftObstacleTile.name)
        {
            return 3;
        }
        if (tileToIdentify.name == horizontalObstacleTile.name)
        {
            return 2;
        }

        // Anything else (should be impossible), treat it as a rock tile
        return 0;
    }

    private TileBase GetTileBase(int tileIndex) {

        switch (tileIndex)
        {
            case 8:
                return loneObstacleTile;
            case 7:
                return verticalRightObstacleTile;
            case 6:
                return verticalLeftObstacleTile;
            case 5:
                return verticalObstacleTile;
            case 4:
                return horizontalRightObstacleTile;
            case 3:
                return horizontalLeftObstacleTile;
            case 2:
                return horizontalObstacleTile;
            case 1:
                return cashTile;
            default:
                return rockTile;
        }
    }

    public void LoadData(GameData data)
    {
        // MINE IS INITIALIZED IN REFINERY CONTROLLER
        bool currentCloudLoadState = cloudLoading;

        this.blocksMined = System.Numerics.BigInteger.Parse(data.blocksMined);
        this.alltimeLowestDepth = data.alltimeLowestDepth;

        StartCoroutine(DisplayHighScore());

        if (alltimeLowestDepth <= -2000 && !data.askedForReview)
        {
            StartCoroutine(AskForReview());
        }

        // Initialize everything else
        DailyChallengeDelegator.Instance.Initialize();

        if (currentCloudLoadState == cloudLoading)
        {
            cloudLoading = true;
            try
            {
                StartCoroutine(LoadingScreen.Instance.IncrementLoadedItems(gameObject));
            }
            catch
            {
            }
        }

        soloMineLoaded = true;
    }

    public void SaveData(ref GameData data)
    {

        // if mine didn't load, then its probably because player quickly opened the game, then closed it before mine loaded
        if (!soloMineLoaded)
        {
            return;
        }

        data.blocksMined = this.blocksMined.ToString();
        data.alltimeLowestDepth = this.alltimeLowestDepth;
    }

    private IEnumerator DisplayHighScore()
    {
        // Wait for language and everything to load
        yield return new WaitUntil(() => LoadingScreen.Instance.loadedItems >= LoadingScreen.Instance.totalItems);

        bestScoreMenuText.text = PlayerState.Instance.GetLocalizedValue("BEST: {0}", -alltimeLowestDepth);

        yield return new WaitUntil(() => MenuManager.Instance.gameStarted);
        
        bestScoreGameText.text = PlayerState.Instance.GetLocalizedValue("BEST: {0}", -alltimeLowestDepth);
        if (alltimeLowestDepth < 0)
        {
            bestScoreTransform.transform.position = new(0, alltimeLowestDepth / UpgradesDelegator.Instance.GetPointsMultiplier(), 0);
        }
    }

    private IEnumerator AskForReview()
    {
        yield return new WaitUntil(() => LoadingScreen.Instance.loadedItems >= LoadingScreen.Instance.totalItems);

        // Only ask after tutorial
        if (!TutorialManager.Instance.finishedTutorial)
        {
            yield break;
        }

        DataPersistenceManager.Instance.GetGameDataRef().askedForReview = true;
        askForReviewScreen.SetActive(true);
        AnalyticsDelegator.Instance.ContinuedAfterTutorial();
    }

    // Get the tilemap's index number
    public int CalculateTileMapPos(Vector2Int tilePos) {
        // Mine is offset by 5, and factor in the grid height too
        // Calculate row and clamp

        tilemapRow = Mathf.FloorToInt((tilePos.y + 5) * invGridHeight);

        return tilemapRow;
    }

    // Gets the world y coordinate of a tile (not tilemap, a specific tile)
    public int CalculateTileYPos(int chunkRow, int localY) {
        return (chunkRow - 1) * -gridSize.y - 5 - localY;
    }

    private void PlaySpeedBoostAudio()
    {
        if (audioSource.isPlaying)
            return;

        AudioDelegator.Instance.PlayAudio(audioSource, audioClip, 0.5f);
    }

    private void SaveGame() {
        if (!DataPersistenceManager.Instance)
        {
            return;
        }

        DataPersistenceManager.Instance.SaveGame();
    }

    public GameObject CreateNewObstacleTile()
    {
        GameObject obstacle = Instantiate(obstacleTilePrefab);

        obstacle.SetActive(false);

        obstacle.transform.SetParent(transform);

        return obstacle;
    }

    public GameObject GetObstacleTile()
    {
        if (tileObstacles.Count > 0)
        {
            return tileObstacles.Dequeue();
        }

        return CreateNewObstacleTile();
    }

    public void ReturnObstacleTile(GameObject obj)
    {
        obj.SetActive(false);
        tileObstacles.Enqueue(obj);
    }

    public GameObject GetMineTilemapObject()
    {
        obj = mineTilemaps[0];
        mineTilemaps.RemoveAt(0);

        return obj;
    }

    public void ReturnMineTilemapObject(GameObject obj)
    {
        mineTilemaps.Insert(0, obj);
    }
    
    private List<Vector3Int> GetAllTilePositions(Tilemap tilemap)
    {
        List<Vector3Int> positions = new List<Vector3Int>();
        BoundsInt bounds = tilemap.cellBounds;

        for (int x = bounds.xMin; x < bounds.xMax; x++)
        {
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                Vector3Int pos = new Vector3Int(x, y, 0);
                if (tilemap.HasTile(pos))
                {
                    positions.Add(pos);
                }
            }
        }

        return positions;
    }

    public float GetCashPrice()
    {
        return cashPrice * (1 + UpgradesDelegator.Instance.profitMultiplier/100);
    }

    public void UpdateLowestDepth(int newDepth)
    {
        if (newDepth < alltimeLowestDepth)
        {
            alltimeLowestDepth = newDepth;
        }
    }

    public int GetAllTimeLowestDepth()
    {
        return alltimeLowestDepth;
    }

    public int GetVisionRadius() {
        return visionRadius;
    }

    public int GetSeed() {
        return seed;
    }

}