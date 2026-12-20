using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using UnityEngine.Tilemaps;
public class MapGenerator : MonoBehaviour
{
    public enum Grid
    {
        GRASS, 
        TOMBSTONE,
        CHEST,
        TRUNK,
        IVY,
        EMPTY
    }

    [System.NonSerialized] public Grid[,] gridHandler;
    private GameObject[,] placedObjects;
    private readonly List<InteractiveGrave> graves = new List<InteractiveGrave>();
    private readonly List<InteractiveChest> chests = new List<InteractiveChest>();
    public bool IsGenerated { get; private set; }
    public IReadOnlyList<InteractiveGrave> Graves => graves;
    public Tilemap tileMap;
    public GameObject Tombstone;
    [SerializeField] private GameObject skeleton;
    [SerializeField] private GameObject mushroom;
    [SerializeField, Range(0, 100), Tooltip("Percentage of grave enemies that spawn as skeletons. The rest are mushrooms.")]
    private int skeletonSpawnPercent = 60;
    public Tile Grass;
    [SerializeField] private TileBase southWall;
    [SerializeField] private TileBase northWall;
    [SerializeField] private TileBase westWall;
    [SerializeField] private TileBase eastWall;
    [SerializeField] private TileBase northWestCorner;
    [SerializeField] private TileBase northEastCorner;
    [SerializeField] private TileBase southWestCorner;
    [SerializeField] private TileBase southEastCorner;
    [SerializeField] private GameObject gateLantern;
    [SerializeField] private Transform player;
    public GameObject Chest;
    public GameObject Trunk;
    public GameObject Ivy;
    [Min(3)] public int MapWidth = 16;
    [Min(3)] public int MapHeight = 16;

    private const int EntranceWidth = 3;
    private const int ChestCoinTotal = 29;
    private const int MinimumFreeGraveNeighbors = 2;
    private static readonly Vector2Int[] CardinalDirections =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };

    public IReadOnlyDictionary<Grid, int> MaxTileCounts { get; } =
        new ReadOnlyDictionary<Grid, int>(new Dictionary<Grid, int>
    {
        { Grid.TOMBSTONE, 10 },
        { Grid.CHEST, 3 },
        { Grid.TRUNK, 13 },
        { Grid.IVY, 162 }
    });

    void Start()
    {
        if (tileMap == null || Grass == null || southWall == null || northWall == null ||
            westWall == null || eastWall == null || northWestCorner == null ||
            northEastCorner == null || southWestCorner == null || southEastCorner == null)
        {
            Debug.LogError("Assign the tilemap, grass, and all wall side and corner tiles before generating the map.", this);
            return;
        }

        if (MapWidth < EntranceWidth || MapHeight < EntranceWidth)
        {
            Debug.LogError("Map Width and Map Height must be at least 3 to fit the entrance.", this);
            return;
        }

        InitializeGrid();
        Vector3Int entranceApproach = BuildStoneBorder();
        PlaceObjects(entranceApproach);
        IsGenerated = true;
    }

    void InitializeGrid()    
    {
        gridHandler = new Grid[MapWidth, MapHeight];
        placedObjects = new GameObject[MapWidth, MapHeight];
        for (int x = 0; x < gridHandler.GetLength(0); x++)
        {
            for (int y = 0; y < gridHandler.GetLength(1); y++)
            {
                gridHandler[x, y] = Grid.GRASS;
                Vector3Int curPos = new Vector3Int(x, y, 0);
                tileMap.SetTile(curPos, Grass); 
            }
        }

    }

    Vector3Int BuildStoneBorder()
    {
        // Keep wall collision separate from the grass tilemap.
        var wallObject = new GameObject("Stone Wall", typeof(Tilemap), typeof(TilemapRenderer));
        wallObject.layer = tileMap.gameObject.layer;
        wallObject.transform.SetParent(tileMap.transform, false);

        var wallMap = wallObject.GetComponent<Tilemap>();
        wallMap.tileAnchor = tileMap.tileAnchor;
        var groundRenderer = tileMap.GetComponent<TilemapRenderer>();
        if (groundRenderer != null)
        {
            var wallRenderer = wallObject.GetComponent<TilemapRenderer>();
            wallRenderer.sharedMaterial = groundRenderer.sharedMaterial;
            wallRenderer.sortingLayerID = groundRenderer.sortingLayerID;
            wallRenderer.sortingOrder = groundRenderer.sortingOrder;
        }

        int entranceSide = Random.Range(0, 4);
        bool horizontal = entranceSide < 2;
        int sideLength = horizontal ? MapWidth : MapHeight;
        int entranceStart = (sideLength - EntranceWidth) / 2;
        var entrance = horizontal
            ? new Vector3Int(entranceStart, entranceSide == 0 ? -1 : MapHeight, 0)
            : new Vector3Int(entranceSide == 2 ? -1 : MapWidth, entranceStart, 0);
        Vector3Int step = horizontal ? Vector3Int.right : Vector3Int.up;
        Vector3Int outward = entranceSide switch
        {
            0 => Vector3Int.down,
            1 => Vector3Int.up,
            2 => Vector3Int.left,
            _ => Vector3Int.right
        };

        for (int x = 0; x < MapWidth; x++)
        {
            SetWallTile(wallMap, x, -1, southWall);
            SetWallTile(wallMap, x, MapHeight, northWall);
        }

        for (int y = 0; y < MapHeight; y++)
        {
            SetWallTile(wallMap, -1, y, westWall);
            SetWallTile(wallMap, MapWidth, y, eastWall);
        }

        SetWallTile(wallMap, -1, -1, southWestCorner);
        SetWallTile(wallMap, MapWidth, -1, southEastCorner);
        SetWallTile(wallMap, -1, MapHeight, northWestCorner);
        SetWallTile(wallMap, MapWidth, MapHeight, northEastCorner);

        // The opening leads to a one-row forecourt enclosed by a second wall.
        Vector3Int forecourt = entrance + outward;
        Vector3Int backWall = forecourt + outward;
        TileBase backingTile = entranceSide switch
        {
            0 => southWall,
            1 => northWall,
            2 => westWall,
            _ => eastWall
        };
        for (int i = 0; i < EntranceWidth; i++)
        {
            Vector3Int offset = step * i;
            Vector3Int cell = entrance + offset;
            wallMap.SetTile(cell, null);
            tileMap.SetTile(cell, Grass);
            tileMap.SetTile(forecourt + offset, Grass);
            Vector3Int backingCell = backWall + offset;
            SetWallTile(wallMap, backingCell.x, backingCell.y, backingTile);
        }

        AddGateEnd(wallMap, entrance - step, outward, -step, horizontal ? westWall : southWall);
        AddGateEnd(wallMap, entrance + step * EntranceWidth, outward, step, horizontal ? eastWall : northWall);
        wallObject.AddComponent<TilemapCollider2D>();

        Vector3Int gateCenter = entrance + step * (EntranceWidth / 2);
        if (player != null)
        {
            Vector3 spawn = tileMap.GetCellCenterWorld(gateCenter + outward);
            spawn.z = player.position.z;
            player.position = spawn;
        }

        return gateCenter - outward;
    }

    private void AddGateEnd(Tilemap wallMap, Vector3Int jamb, Vector3Int outward, Vector3Int side, TileBase flankTile)
    {
        Vector3Int flank = jamb + outward;
        SetWallTile(wallMap, flank.x, flank.y, flankTile);
        Vector3Int corner = flank + outward;
        Vector3Int direction = outward + side;
        TileBase cornerTile = direction.y > 0
            ? (direction.x < 0 ? northWestCorner : northEastCorner)
            : (direction.x < 0 ? southWestCorner : southEastCorner);
        SetWallTile(wallMap, corner.x, corner.y, cornerTile);

        if (gateLantern != null)
            Instantiate(gateLantern, tileMap.GetCellCenterWorld(jamb), gateLantern.transform.rotation, transform);
    }

    private static void SetWallTile(Tilemap wallMap, int x, int y, TileBase tile)
    {
        var cell = new Vector3Int(x, y, 0);
        wallMap.SetTile(cell, tile);
        wallMap.SetColliderType(cell, Tile.ColliderType.Grid);
    }

    void PlaceObjects(Vector3Int entranceApproach)
    {
        var candidates = new List<Vector3Int>();
        var ivyCandidates = new List<Vector3Int>();
        for (int x = 0; x < MapWidth; x++)
        {
            for (int y = 0; y < MapHeight; y++)
            {
                if (Mathf.Abs(x - entranceApproach.x) <= 1 && Mathf.Abs(y - entranceApproach.y) <= 1)
                    continue;

                var cell = new Vector3Int(x, y, 0);
                ivyCandidates.Add(cell);
                if (x > 0 && x < MapWidth - 1 && y > 0 && y < MapHeight - 1)
                    candidates.Add(cell);
            }
        }

        PlacePrefab(Grid.CHEST, Chest, candidates);
        DistributeChestCoins();
        PlacePrefab(Grid.TOMBSTONE, Tombstone, candidates);
        PlacePrefab(Grid.TRUNK, Trunk, candidates);
        PlacePrefab(Grid.IVY, Ivy, ivyCandidates);
    }

    void PlacePrefab(Grid type, GameObject prefab, List<Vector3Int> candidates)
    {
        if (prefab == null)
            return;

        int remaining = MaxTileCounts[type];
        while (remaining > 0 && candidates.Count > 0)
        {
            int index = Random.Range(0, candidates.Count);
            Vector3Int cell = candidates[index];
            int last = candidates.Count - 1;
            candidates[index] = candidates[last];
            candidates.RemoveAt(last);

            if (!CanPlaceObject(type, cell.x, cell.y))
                continue;

            GameObject placed = Instantiate(prefab, tileMap.GetCellCenterWorld(cell), prefab.transform.rotation, transform);
            placedObjects[cell.x, cell.y] = placed;
            if (type == Grid.CHEST && placed.TryGetComponent(out InteractiveChest chest))
                chests.Add(chest);

            if (type == Grid.TOMBSTONE)
            {
                if (!placed.TryGetComponent(out InteractiveGrave grave))
                    grave = placed.AddComponent<InteractiveGrave>();

                grave.Initialize(this, cell);
                graves.Add(grave);
            }
            gridHandler[cell.x, cell.y] = type;
            remaining--;
        }
    }

    private void DistributeChestCoins()
    {
        if (chests.Count == 0)
            return;

        foreach (InteractiveChest chest in chests)
            chest.Coins = 1;

        for (int i = chests.Count; i < ChestCoinTotal; i++)
            chests[Random.Range(0, chests.Count)].Coins++;
    }

    public bool TrySpawnGraveEnemy(Vector3Int graveCell)
    {
        GameObject prefab = Random.Range(0, 100) < skeletonSpawnPercent ? skeleton : mushroom;
        if (prefab == null || !prefab.TryGetComponent(out BoxCollider2D footprint))
        {
            Debug.LogError("Grave enemy prefabs need a BoxCollider2D on their root.", this);
            return false;
        }

        Physics2D.SyncTransforms();
        var candidates = new List<Vector3>(CardinalDirections.Length);
        var overlaps = new List<Collider2D>();
        var solidOnly = new ContactFilter2D { useTriggers = false };
        Quaternion rotation = prefab.transform.rotation;
        Vector3 scale = Vector3.Scale(prefab.transform.localScale, transform.lossyScale);
        Vector2 size = new Vector2(footprint.size.x * Mathf.Abs(scale.x), footprint.size.y * Mathf.Abs(scale.y));
        Vector3 footprintOffset = rotation * Vector3.Scale(footprint.offset, scale);
        foreach (Vector2Int direction in CardinalDirections)
        {
            var cell = graveCell + new Vector3Int(direction.x, direction.y, 0);
            if (cell.x < 0 || cell.x >= MapWidth || cell.y < 0 || cell.y >= MapHeight)
                continue;

            // A live prop owns its cell even if its collider does not fill the tile.
            if (placedObjects[cell.x, cell.y] != null)
                continue;

            Vector3 center = tileMap.GetCellCenterWorld(cell);
            // Test the enemy's body, rather than the unused space around it in the tile.
            if (Physics2D.OverlapBox(center + footprintOffset, size, rotation.eulerAngles.z, solidOnly, overlaps) == 0)
                candidates.Add(center);
        }

        if (candidates.Count == 0)
            return false;

        Vector3 position = candidates[Random.Range(0, candidates.Count)];
        GameObject enemy = Instantiate(prefab, position, rotation, transform);
        if (enemy.TryGetComponent(out EnemyCombat combat))
            combat.BeginPursuit(this, player);
        return true;
    }

    public bool TryGetEnemyWaypoint(Vector2 position, Vector2 target, out Vector2 waypoint)
    {
        Vector3Int start = tileMap.WorldToCell(position);
        Vector3Int goal = tileMap.WorldToCell(target);
        Vector3Int closest = start;
        int closestDistance = Mathf.Abs(start.x - goal.x) + Mathf.Abs(start.y - goal.y);
        var frontier = new Queue<Vector3Int>();
        var firstStep = new Dictionary<Vector3Int, Vector3Int> { { start, start } };
        frontier.Enqueue(start);

        while (frontier.Count > 0 && closest != goal)
        {
            Vector3Int current = frontier.Dequeue();
            foreach (Vector2Int direction in CardinalDirections)
            {
                Vector3Int next = current + new Vector3Int(direction.x, direction.y, 0);
                if (firstStep.ContainsKey(next) || !IsEnemyWalkable(next))
                    continue;

                firstStep.Add(next, current == start ? next : firstStep[current]);
                frontier.Enqueue(next);
                int distance = Mathf.Abs(next.x - goal.x) + Mathf.Abs(next.y - goal.y);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = next;
                }
            }
        }

        waypoint = tileMap.GetCellCenterWorld(firstStep[closest]);
        return closest != start;
    }

    private bool IsEnemyWalkable(Vector3Int cell)
    {
        if (!tileMap.HasTile(cell))
            return false;

        bool inInterior = cell.x >= 0 && cell.x < MapWidth && cell.y >= 0 && cell.y < MapHeight;
        return !inInterior || placedObjects[cell.x, cell.y] == null;
    }

    bool CanPlaceObject(Grid type, int x, int y)
    {
        if (type == Grid.IVY)
            return gridHandler[x, y] == Grid.GRASS && KeepsGraveAccess(x, y);

        for (int cor_x = x-1; cor_x <= x+1; cor_x++)
        {
            for (int cor_y = y-1; cor_y <= y+1; cor_y++)
            {
                if (gridHandler[cor_x, cor_y] != Grid.GRASS)
                {
                    return false;
                }        
            }
        }
        return true;
    }

    private bool KeepsGraveAccess(int x, int y)
    {
        foreach (Vector2Int direction in CardinalDirections)
        {
            int graveX = x + direction.x;
            int graveY = y + direction.y;
            if (graveX < 0 || graveX >= MapWidth || graveY < 0 || graveY >= MapHeight ||
                gridHandler[graveX, graveY] != Grid.TOMBSTONE)
                continue;

            int freeNeighbors = 0;
            // Graves only spawn in the interior, so all four neighbors are in the grid.
            foreach (Vector2Int neighbor in CardinalDirections)
            {
                int neighborX = graveX + neighbor.x;
                int neighborY = graveY + neighbor.y;
                if ((neighborX != x || neighborY != y) && gridHandler[neighborX, neighborY] == Grid.GRASS)
                    freeNeighbors++;
            }

            if (freeNeighbors < MinimumFreeGraveNeighbors)
                return false;
        }

        return true;
    }

}
