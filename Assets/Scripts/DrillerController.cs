using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class DrillerController : MonoBehaviour
{
    [Header("Scripts")]
    private MineRenderer mineRenderer;

    [SerializeField] private float playerSpeed;
    private float originalPlayerSpeed;
    [SerializeField] private int drillTier;
    // Does nothing, just for showing the user in the Garage
    public int width;
    [SerializeField] private long price;

    [Header("Upgrade Bay Info")]
    public int drillerIndex; // Position in the garage
    public int drillTypeIndex; // Corresponds to sprite's position in allNormalDrills in VehicleUpgradeBayManager
    
    [Header("Drilling")]
    private BoxCollider2D boxCollider2D;
    private Vector2 size;
    Vector2 rotatedOffset;
    private int radius;

    [Header("Cache")]
    private Vector3Int spriteTilePos;
    private TileBase tileToDestroy;
    readonly List<Vector2Int> currentTilePositions = new();

    void Start()
    {
        originalPlayerSpeed = playerSpeed;

        mineRenderer = MineRenderer.Instance;

        boxCollider2D = GetComponent<BoxCollider2D>();
        rotatedOffset = boxCollider2D.offset;
        size = boxCollider2D.bounds.size;
        radius = Mathf.RoundToInt(boxCollider2D.size.x);
    }

    // Can't use OverlapBoxNonAlloc anymore in Unity 6 and higher
    void FixedUpdate()
    {
        // Calculate the corrected offset
        Vector3 correctedOffset = transform.rotation * rotatedOffset;

        Vector3 boxCenter = transform.position + correctedOffset;

        Bounds boxBounds = new Bounds(boxCenter, new Vector3(size.x, size.y, 0));

        // now iterate every Tilemap in your dictionary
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

            spriteTilePos = tilemap.WorldToCell(transform.position);

            currentTilePositions.Clear();
            // Iterate over nearby tiles within the radius
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    if (x * x + y * y <= radius * radius) // Check if inside circle
                    {
                        CheckToDestroyTile(spriteTilePos + new Vector3Int(x, y, 0), tilemap);
                    }
                }
            }

            if (currentTilePositions.Count > 0)
            {
                mineRenderer.DestroyTiles(currentTilePositions, false, (transform.position + transform.parent.position) / 2, true);
            }
        }
    }

    public void CheckToDestroyTile(Vector3Int currentTilePos, Tilemap tilemap)
    {
        // Check if the tile exists
        if (!tilemap.HasTile(currentTilePos))
        {
            return;
        }

        tileToDestroy = tilemap.GetTile(currentTilePos);

        // Can't destroy obstacle tiles
        if (MineRenderer.Instance.GetTileIndex(tileToDestroy) >= 2)
        {
            return;
        }

        currentTilePositions.Add(new(currentTilePos.x, currentTilePos.y));
    }

    public float GetOriginalPlayerSpeed()
    {
        return originalPlayerSpeed;
    }

    public float GetPlayerSpeed()
    {
        return playerSpeed;
    }

    public long GetPrice()
    {
        return price;
    }

}
