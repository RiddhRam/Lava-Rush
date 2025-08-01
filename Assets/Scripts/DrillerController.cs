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
    // 40 should be more enough for drilling
    private readonly Collider2D[] colliders = new Collider2D[40];
    private Tilemap tilemap;
    private Vector3Int spriteTilePos;
    private TileBase tileToDestroy;
    readonly List<Vector2Int> currentTilePositions = new();

    void Start()
    {
        originalPlayerSpeed = playerSpeed;

        mineRenderer = MineRenderer.Instance;

        boxCollider2D = GetComponent<BoxCollider2D>();
        // Get the bounds of the BoxCollider2D
        rotatedOffset = boxCollider2D.offset;

        radius = Mathf.RoundToInt(GetComponent<BoxCollider2D>().size.x);
    }

    // Can't use OverlapBoxNonAlloc anymore in Unity 6 and higher
    void FixedUpdate()
    {
        size = boxCollider2D.bounds.size;

        // Calculate the corrected offset
        Vector3 correctedOffset = transform.rotation * rotatedOffset;

        // Check if the game object's collider is touching a tilemap with "Mine Tag"
        int colliderCount = Physics2D.OverlapBoxNonAlloc(transform.position + correctedOffset, size, 0, colliders);

        // Destroy tiles
        for (int i = 0; i < colliderCount; i++)
        {
            if (!colliders[i].CompareTag("Mine Tag"))
            {
                continue;
            }

            tilemap = mineRenderer.tilemapsDictionary[colliders[i].name];

            spriteTilePos = tilemap.WorldToCell(transform.position);

            currentTilePositions.Clear();
            // Iterate over nearby tiles within the radius
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    if (x * x + y * y <= radius * radius) // Check if inside circle
                    {
                        CheckToDestroyTile(spriteTilePos + new Vector3Int(x, y, 0));
                    }
                }
            }

            if (currentTilePositions.Count > 0)
            {
                mineRenderer.DestroyTiles(currentTilePositions, false, (transform.position + transform.parent.position) / 2, true);
            }
        }
    }

    public void CheckToDestroyTile(Vector3Int currentTilePos)
    {
        // Check if the tile exists
        if (!tilemap.HasTile(currentTilePos))
        {
            return;
        }

        tileToDestroy = tilemap.GetTile(currentTilePos);

        if (MineRenderer.Instance.GetTileIndex(tileToDestroy) == 2)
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
