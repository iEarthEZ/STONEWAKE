using System.Collections.Generic;
using UnityEngine;

public class TerrainGeneration : MonoBehaviour
{
    [Header("Lighting")]
    public Texture2D worldTilesMap;
    public Material lightShader;
    public float lightRadius = 7f;
    List<Vector2Int> unlitBlocks = new List<Vector2Int>();

    public PlayerController player;

    public GameObject tileDrop;
    public ParticleSystem blockBreakParticles;

    [Header("Mining")]
    public Sprite[] miningCracks;
    private GameObject miningCrackObject;
    private SpriteRenderer miningCrackRenderer;

    [Header("Tile Atlas")]
    public TileAtlas tileAtlas;

    [Header("Addons")]
    public int tallGrassChance = 10;

    [Header("Trees")]
    public int treeChance = 10;
    public int minTreeHeight = 3;
    public int maxTreeHeight = 5;

    [Header("Generation Settings")]
    public int chunkSize = 16;
    public int worldSize = 100;
    public bool generateCaves = true;
    public int dirtLayerHeight = 5;
    public float surfaceValue = 0.25f;
    public float heightMultiplier = 4f;
    public int heightAddition = 25;
    
    [Header("Noise Settings")]
    public float caveFreq = 0.05f;
    public float terrainFreq = 0.05f;
    public float seed;
    public Texture2D caveNoiseTexture;

    [Header("Ore Settings")]
    public OreClass[] ores;

    private GameObject[] worldChunks;
    private List<GameObject> worldTileObjects = new List<GameObject>();
    private List<Vector2> worldTiles = new List<Vector2>();
    private List<TileClass> worldTileClasses = new List<TileClass>();
    private List<bool> worldTileNaturallyPlaced = new List<bool>();

    private void Start()
    {
        worldTilesMap = new Texture2D(worldSize, worldSize);
        worldTilesMap.filterMode = FilterMode.Bilinear;
        lightShader.SetTexture("_ShadowTex", worldTilesMap);

        for (int x = 0; x < worldSize; x++)
        {
            for (int y = 0; y < worldSize; y++)
            {
                worldTilesMap.SetPixel(x, y, Color.white);
            }
        }
        worldTilesMap.Apply();

        // generate terrian stuff
        seed = Random.Range(-10000f, 10000f);
        
        caveNoiseTexture = new Texture2D(worldSize, worldSize);
        ores[0].spreadTexture = new Texture2D(worldSize, worldSize);
        ores[1].spreadTexture = new Texture2D(worldSize, worldSize);
        ores[2].spreadTexture = new Texture2D(worldSize, worldSize);
        ores[3].spreadTexture = new Texture2D(worldSize, worldSize);

        GenerateNoiseTexture(caveFreq, surfaceValue, caveNoiseTexture);
        // ores
        GenerateNoiseTexture(ores[0].rarity, ores[0].size, ores[0].spreadTexture);
        GenerateNoiseTexture(ores[1].rarity, ores[1].size, ores[1].spreadTexture);
        GenerateNoiseTexture(ores[2].rarity, ores[2].size, ores[2].spreadTexture);
        GenerateNoiseTexture(ores[3].rarity, ores[3].size, ores[3].spreadTexture);

        CreateChunks();
        GenerateTerrain();

        for (int x = 0; x < worldSize; x++)
        {
            for (int y = 0; y < worldSize; y++)
            {
                if (worldTilesMap.GetPixel(x, y) == Color.white)
                    LightBlock(x, y, 1f, 0);
            }
        }
        worldTilesMap.Apply();
        
        player.Spawn();
    }

    private void Update()
    {
        RefreshChunks();
    }

    void RefreshChunks()
    {
        for (int i = 0; i < worldChunks.Length; i++)
        {
            if (Vector2.Distance(new Vector2((i * chunkSize) + (chunkSize / 2), 0), new Vector2(player.transform.position.x, 0)) > Camera.main.orthographicSize * 4f)
                worldChunks[i].SetActive(false);
            else
                worldChunks[i].SetActive(true);
        }
    }

    public void CreateChunks()
    {
        int numChunks = Mathf.CeilToInt((float)worldSize / chunkSize);
        worldChunks = new GameObject[numChunks];

        for (int i = 0; i < numChunks; i++)
        {
            GameObject newChunk = new GameObject(i.ToString());
            newChunk.transform.parent = this.transform;
            worldChunks[i] = newChunk;
        }
    }

    bool IsPlayerOverlappingTile(int x, int y)
    {
        if (player == null)
            return false;
        
        // lets say our player has multiple colliders
        Collider2D[] playerColliders = player.GetComponentsInChildren<Collider2D>();

        foreach (Collider2D playerCollider in playerColliders)
        {
            if (playerCollider == null)
                continue;
            
            Bounds bounds = playerCollider.bounds;

            bool overlapsX = bounds.min.x < x + 1f && bounds.max.x > x;
            bool overlapsY = bounds.min.y < y + 1f && bounds.max.y > y;

            if (overlapsX && overlapsY)
                return true;
        }

        return false;
    }

    public void GenerateTerrain()
    {
        for (int x = 0; x < worldSize - 1; x++)
        {
            float height = Mathf.PerlinNoise((x + seed) * terrainFreq, seed * terrainFreq) * heightMultiplier + heightAddition;
            if (x == worldSize / 2)
                player.spawnPos = new Vector2(x, height + 2);

            for (int y = 0; y < height; y++)
            {
                TileClass tileClass;
                if (y < height - dirtLayerHeight)
                {
                    tileClass = tileAtlas.stone;

                    if (ores[0].spreadTexture.GetPixel(x, y).r > 0.5f && height - y > ores[0].maxSpawnHeight)
                        tileClass = tileAtlas.coal;
                    if (ores[1].spreadTexture.GetPixel(x, y).r > 0.5f && height - y > ores[1].maxSpawnHeight)
                        tileClass = tileAtlas.iron;
                    if (ores[2].spreadTexture.GetPixel(x, y).r > 0.5f && height - y > ores[2].maxSpawnHeight)
                        tileClass = tileAtlas.gold;
                    if (ores[3].spreadTexture.GetPixel(x, y).r > 0.5f && height - y > ores[3].maxSpawnHeight)
                        tileClass = tileAtlas.diamond;
                        
                }
                else if (y < height - 1)
                {
                    tileClass = tileAtlas.dirt;
                }
                else
                {
                    // top layer of our terrian
                    tileClass = tileAtlas.grass;
                }

                if (y == 0)
                    tileClass = tileAtlas.bedrock;

                if(generateCaves && y > 0)
                {
                    if (caveNoiseTexture.GetPixel(x, y).r > 0.5f)
                    {
                        PlaceTile(tileClass, x, y, true);
                    }
                    else if (tileClass.wallVarient != null)
                    {
                        PlaceTile(tileClass.wallVarient, x, y, true);
                    }
                }
                else
                {
                    PlaceTile(tileClass, x, y, true);
                }

                if (y >= height - 1)
                {
                    int t = Random.Range(0, treeChance);
                    if (t == 1)
                    {
                        // generate tree
                        if (worldTiles.Contains(new Vector2(x, y)))
                        {
                            GenerateTree(x, y + 1);
                        }
                    }
                    else
                    {
                        // generate tall grass
                        int i = Random.Range(0, tallGrassChance);
                        if (i == 1)
                        {
                            if (worldTiles.Contains(new Vector2(x, y)))
                            {
                                PlaceTile(tileAtlas.tallGrass, x, y + 1, true);
                            }
                        }
                    }
                }
            }
        }

        worldTilesMap.Apply();
    }

    public void GenerateNoiseTexture(float frequency, float limit, Texture2D noiseTexture)
    {
        for (int x = 0; x < noiseTexture.width; x++)
        {
            for (int y = 0; y < noiseTexture.height; y++)
            {
                float v = Mathf.PerlinNoise((x + seed) * frequency, (y + seed) * frequency);
                if (v > limit)
                    noiseTexture.SetPixel(x, y, Color.white);
                else
                    noiseTexture.SetPixel(x, y, Color.black);
            }
        }

        noiseTexture.Apply();
    }

    void GenerateTree(int x, int y)
    {
        // generate log
        int treeHeight = Random.Range(minTreeHeight, maxTreeHeight + 1);
        for (int i = 0; i < treeHeight; i++)
        {
            PlaceTile(tileAtlas.log, x, y + i, true);
        }

        // generate leaves
        PlaceTile(tileAtlas.leaf, x, y + treeHeight + 3, true);

        PlaceTile(tileAtlas.leaf, x, y + treeHeight + 2, true);
        PlaceTile(tileAtlas.leaf, x - 1, y + treeHeight + 2, true);
        PlaceTile(tileAtlas.leaf, x + 1, y + treeHeight + 2, true);

        PlaceTile(tileAtlas.leaf, x, y + treeHeight + 1, true);
        PlaceTile(tileAtlas.leaf, x - 1, y + treeHeight + 1, true);
        PlaceTile(tileAtlas.leaf, x + 1, y + treeHeight + 1, true);

        PlaceTile(tileAtlas.leaf, x, y + treeHeight, true);
        PlaceTile(tileAtlas.leaf, x - 1, y + treeHeight, true);
        PlaceTile(tileAtlas.leaf, x + 1, y + treeHeight, true);
        PlaceTile(tileAtlas.leaf, x - 2, y + treeHeight, true);
        PlaceTile(tileAtlas.leaf, x + 2, y + treeHeight, true);
    }

    public bool BreakTile(int x, int y, ItemClass item)
    {
        // break blocks according to tools

        if (x < 0 || x >= worldSize || y < 0 || y >= worldSize)
            return false;

        TileClass tile = GetTileFromWorld(x, y);

        if (tile == null)
            return false;

        if (tile.toolToBreak == ItemClass.ToolType.unbreakable)
            return false;

        if (tile.toolToBreak == ItemClass.ToolType.none)
        {
            RemoveTile(x, y);
            return true;
        }
        else
        {
            if (item != null && item.itemType == ItemClass.ItemType.tool)
            {
                if (tile.toolToBreak == item.toolType)
                {
                    RemoveTile(x, y);
                    return true;
                }
            }
        }

        return false;
    }

    public void RemoveTile(int x, int y)
    {
        if (x < 0 || x >= worldSize || y < 0 || y >= worldSize)
            return;

        int tileIndex = -1;

        for (int i = worldTiles.Count - 1; i >= 0; i--)
        {
            if (worldTiles[i] == new Vector2(x, y) &&
                !worldTileClasses[i].inBackground)
            {
                tileIndex = i;
                break;
            }
        }

        // If no foreground tile exists, find background tile
        if (tileIndex == -1)
        {
            for (int i = worldTiles.Count - 1; i >= 0; i--)
            {
                if (worldTiles[i] == new Vector2(x, y) &&
                    worldTileClasses[i].inBackground)
                {
                    tileIndex = i;
                    break;
                }
            }
        }

        if (tileIndex == -1)
            return;

        if (worldTileClasses[tileIndex] == tileAtlas.grass)
        {
            int aboveIndex = worldTiles.IndexOf(new Vector2(x, y + 1));

            if (aboveIndex != -1 && worldTileClasses[aboveIndex] == tileAtlas.tallGrass)
            {
                RemoveTile(x, y + 1);

                tileIndex = worldTiles.IndexOf(new Vector2(x, y));

                if (tileIndex == -1)
                    return;
            }
        }
        
        TileClass tile = worldTileClasses[tileIndex];

        bool wasNaturallyPlaced = worldTileNaturallyPlaced[tileIndex];

        Sprite tileSprite = worldTileObjects[tileIndex].GetComponent<SpriteRenderer>().sprite;

        if(blockBreakParticles != null)
        {
            ParticleSystem particles = Instantiate(blockBreakParticles, new Vector3(x + 0.5f, y + 0.5f, 0f), Quaternion.identity);

            ParticleSystem.TextureSheetAnimationModule textureSheet = particles.textureSheetAnimation;
            textureSheet.AddSprite(tileSprite);

            ParticleSystem.MainModule main = particles.main;
            main.stopAction = ParticleSystemStopAction.Destroy;

            particles.Play();
        }

        if (tile.wallVarient != null && wasNaturallyPlaced)
        {
            PlaceTile(tile.wallVarient, x,  y, true);
        }

        Destroy(worldTileObjects[tileIndex]);
        worldTilesMap.SetPixel(x, y, Color.white);
        LightBlock(x, y, 1f, 0);

        if (tile.tileDrop)
        {
            GameObject newTileDrop = Instantiate(tileDrop, new Vector2(x + 0.5f, y), Quaternion.identity);
            newTileDrop.GetComponent<SpriteRenderer>().sprite = tile.tileDrop.tileSprites[0];
            ItemClass tileDropItem = new ItemClass(tile.tileDrop);
            newTileDrop.GetComponent<TileDropController>().item = tileDropItem;
        }

        worldTileObjects.RemoveAt(tileIndex);
        worldTileClasses.RemoveAt(tileIndex);
        worldTileNaturallyPlaced.RemoveAt(tileIndex);
        worldTiles.RemoveAt(tileIndex);

        worldTilesMap.Apply();
    }

    public bool CheckTile(TileClass tile, int x, int y, bool isNaturallyPlaced)
    {
        if(x >= 0 && x < worldSize && y >= 0 && y < worldSize)
        {
            if (!isNaturallyPlaced && !tile.inBackground && IsPlayerOverlappingTile(x, y))
                return false;
            
            if(!worldTiles.Contains(new Vector2Int(x, y)))
            {
                RemoveLightSource(x, y);
                // place the tile regardless
                PlaceTile(tile, x, y, isNaturallyPlaced);
                if (!tile.inBackground || tile.name.ToUpper().Contains("WALL"))
                    LightPlacedTile(x, y);

                return true;
            }
            else
            {
                if (GetTileFromWorld(x, y).inBackground && !tile.inBackground)
                {
                    RemoveLightSource(x, y);
                    PlaceTile(tile, x, y, isNaturallyPlaced);

                    if (!tile.inBackground || tile.name.ToUpper().Contains("WALL"))
                        LightPlacedTile(x, y);

                    return true;
                }
            }
        }

        worldTilesMap.Apply();
        return false;
    }


    public void PlaceTile(TileClass tile, int x, int y, bool isNaturallyPlaced)
    {
        bool backgroundElement = tile.inBackground;

        if(x >= 0 && x < worldSize && y >= 0 && y < worldSize)
        {
            GameObject newTile = new GameObject();

            int chunkCoord = Mathf.RoundToInt(Mathf.Round(x / chunkSize) * chunkSize);
            chunkCoord /= chunkSize;

            newTile.transform.parent = worldChunks[chunkCoord].transform;

            int spriteIndex = Random.Range(0, tile.tileSprites.Length);
            SpriteRenderer renderer = newTile.AddComponent<SpriteRenderer>();
            renderer.sprite = tile.tileSprites[spriteIndex];

            if (tile.inBackground)
                renderer.sortingOrder = -10;
            else
                renderer.sortingOrder = -5;

            if (tile.name.ToUpper().Contains("WALL"))
            {
                renderer.color = new Color(0.5f, 0.5f, 0.5f);
                worldTilesMap.SetPixel(x, y, Color.black);
            }
            else if  (!tile.inBackground)
                worldTilesMap.SetPixel(x, y, Color.black);

            if(!backgroundElement)
            {
                newTile.AddComponent<BoxCollider2D>();
                newTile.GetComponent<BoxCollider2D>().size = Vector2.one;
                newTile.tag = "Ground";
            }

            newTile.name = tile.tileSprites[0].name;
            newTile.transform.position = new Vector2(x + 0.5f, y + 0.5f);
            
            worldTileNaturallyPlaced.Add(isNaturallyPlaced);
            worldTiles.Add(new Vector2(Mathf.RoundToInt(newTile.transform.position.x - 0.5f), Mathf.RoundToInt(newTile.transform.position.y - 0.5f)));
            worldTileObjects.Add(newTile);
            worldTileClasses.Add(tile);
        }
    }

    public TileClass GetTileFromWorld(int x, int y)
    {
        for (int i = worldTiles.Count - 1; i >= 0; i--)
        {
            if (worldTiles[i] == new Vector2(x, y) &&
                !worldTileClasses[i].inBackground)
            {
                return worldTileClasses[i];
            }
        }

        for (int i = worldTiles.Count - 1; i >= 0; i--)
        {
            if (worldTiles[i] == new Vector2(x, y) &&
                worldTileClasses[i].inBackground)
            {
                return worldTileClasses[i];
            }
        }

        return null;
    }

    public void ShowMiningCrack(int x, int y, float progress)
    {
        if (miningCracks == null || miningCracks.Length == 0)
            return;

        if (miningCrackObject == null)
        {
            miningCrackObject = new GameObject("Mining Crack Overlay");
            miningCrackRenderer = miningCrackObject.AddComponent<SpriteRenderer>();
            miningCrackRenderer.sortingOrder = 0;
        }

        int stage = Mathf.Clamp(
            Mathf.FloorToInt(progress * miningCracks.Length),
            0,
            miningCracks.Length - 1
        );

        miningCrackRenderer.sprite = miningCracks[stage];
        miningCrackObject.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);
    }

    public void ClearMiningCrack()
    {
        if (miningCrackRenderer != null)
            miningCrackRenderer.sprite = null;
    }

    public float GetMiningDuration(int x, int y, ItemClass item)
    {
        if (x < 0 || x >= worldSize || y < 0 || y >= worldSize)
            return -1f;

        TileClass tile = GetTileFromWorld(x, y);

        if (tile == null || tile.toolToBreak == ItemClass.ToolType.unbreakable)
            return -1f;

        if (tile.toolToBreak == ItemClass.ToolType.none)
            return Mathf.Max(0.01f, tile.miningTime);

        if (item == null || item.itemType != ItemClass.ItemType.tool)
            return -1f;

        if (item.toolType != tile.toolToBreak || item.tool == null)
            return -1f;

        if (item.tool.miningSpeed <= 0f)
            return -1f;

        return Mathf.Max(0.01f, tile.miningTime / item.tool.miningSpeed);
    }

    void LightBlock(int x, int y, float intensity, int iteration)
    {
        if (iteration < lightRadius)
        {
            worldTilesMap.SetPixel(x, y, Color.white * intensity);

            for (int nx = x - 1; nx < x + 2; nx++)
            {
                for (int ny = y - 1; ny < y + 2; ny++)
                {
                    if (nx != x || ny  != y)
                    {
                        float dist = Vector2.Distance(new Vector2(x, y), new Vector2(nx, ny));

                        float targetIntensity = Mathf.Pow(0.7f, dist) * intensity;
                        if (worldTilesMap.GetPixel(nx, ny) != null)
                        {
                            if (worldTilesMap.GetPixel(nx, ny).r < targetIntensity)
                            {
                                LightBlock(nx, ny, targetIntensity, iteration + 1);
                            }
                        }
                    }
                }
            }
        }
    }

    void LightPlacedTile(int x, int y)
    {
        float strongestIntensity = 0f;

        for (int nx = x - 1; nx <= x + 1; nx++)
        {
            for (int ny = y - 1; ny <= y + 1; ny++)
            {
                if (nx == x && ny == y)
                    continue;

                if (nx < 0 || nx >= worldSize || ny < 0 || ny >= worldSize)
                    continue;

                float neighborLight = worldTilesMap.GetPixel(nx, ny).r;

                float distance = Vector2.Distance(
                    new Vector2(x, y),
                    new Vector2(nx, ny)
                );

                float intensity = neighborLight * Mathf.Pow(0.7f, distance);

                if (intensity > strongestIntensity)
                    strongestIntensity = intensity;
            }
        }

        if (strongestIntensity > 0f)
            LightBlock(x, y, strongestIntensity, 0);
    }

    void RemoveLightSource(int x, int y)
    {
        unlitBlocks.Clear();
        UnLightBlock(x, y, x, y);

        List<Vector2Int> toRelight = new List<Vector2Int>();
        foreach (Vector2Int block in unlitBlocks)
        {
            for (int nx = block.x - 1; nx < block.x + 2; nx++)
            {
                for (int ny = block.y - 1; ny < block.y + 2; ny++)
                {
                    if (worldTilesMap.GetPixel(nx, ny) != null)
                    {
                        if (worldTilesMap.GetPixel(nx, ny).r > worldTilesMap.GetPixel(block.x, block.y).r)
                        {
                            if (!toRelight.Contains(new Vector2Int(nx, ny)))
                                toRelight.Add(new Vector2Int(nx, ny));
                        }
                    }
                }
            }
        }

        foreach (Vector2Int source in toRelight)
        {
            LightBlock(source.x, source.y, worldTilesMap.GetPixel(source.x, source.y).r, 0);
        }
    }

    void UnLightBlock(int x, int y, int ix, int iy)
    {
        if (Mathf.Abs(x - ix) >= lightRadius || Mathf.Abs(y - iy) >= lightRadius || unlitBlocks.Contains(new Vector2Int(x, y)))
            return;

        for (int nx = x -1; nx < x + 2; nx++)
        {
            for (int ny = y -1; ny < y + 2; ny++)
            {
                if (nx != x || ny != y)
                {
                    if (worldTilesMap.GetPixel(nx, ny) != null)
                    {
                        if (worldTilesMap.GetPixel(nx, ny).r < worldTilesMap.GetPixel(x, y).r)
                        {
                            UnLightBlock(nx, ny, ix, iy);
                        }
                    }
                }
            }
        }

        worldTilesMap.SetPixel(x, y, Color.black);
        unlitBlocks.Add(new Vector2Int(x, y));
    }
}
