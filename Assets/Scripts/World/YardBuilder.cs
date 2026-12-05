/*********************************************************************************************
 * COMPONENT OF: none (helper used by RocketeeGame and Tools > Rocketee Man > Build Everything)
 * REQUIRED DEPENDENCIES: the ground Tilemap (with a Tilemap Collider 2D) painted with your
 *                        sand tiles, YardGround, Factory, LaunchPad, PartPickup, YardPlayer,
 *                        sprites for the decorations and lamp_post
 * DESCRIPTION: Makes the yard a big flat strip of ground (96 tiles wide) with your own tiles:
 *              the top row uses the tiles you painted on top, the rows below the deeper tiles.
 *              Then it places the factory with its conveyor, the launch pad right next to it,
 *              your cacti, the starter parts (a seat and two colas), street lamps that glow in
 *              the evening light, and desert decorations to explore.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.1
 * VERSION 2.0: Bigger yard to explore, factory instead of the shop, street lamps.
 * VERSION 2.1: Longer conveyor (factory moved left), room for the fishing pond. Decorations made
 *              in the editor are not saved in the scene (less Git noise).
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

public static class YardBuilder
{
    // Ground cells from Left to Right - 1 (96 tiles wide)
    public const int Left = -48;
    public const int Right = 48;
    public const int DeepRows = 4;

    // Where things go (world x)
    public const float FactoryX = -13f;
    // The fishing pond on the far left (the dock is on its right side)
    public const float PondX = -42f;
    public const float PlayerX = -1.5f;
    public const float PadX = 4f;

    public static readonly float[] CactusX = { 14f, 16.5f };
    public const float CactusScale = 2f;

    // At the start you only have a seat and two colas, lying right next to the launch pad
    public static readonly (string id, PartType type, float x)[] StarterParts =
    {
        ("starter_seat", PartType.Seat, 7.6f),
        ("starter_cola_1", PartType.Cola, 9.1f),
        ("starter_cola_2", PartType.Cola, 10.6f),
    };

    public static readonly float[] LampX = { -30.5f, -20.5f, 0.8f, 18.8f, 26f, 40f };

    public static readonly (string sprite, float x, int w, int h, float scale)[] Decorations =
    {
        ("rock_1", -35.5f, 32, 16, 1.5f),
        ("skull", -28f, 16, 16, 1.5f), ("rock_2", -25.5f, 16, 16, 1.5f), ("small_cactus", -23.5f, 16, 32, 2f),
        ("sign_shop", -18f, 32, 32, 1.5f), ("sign_launch", 12.3f, 32, 32, 1.5f), ("rock_2", 20.5f, 16, 16, 1.5f),
        ("bush", 22.5f, 32, 24, 1.75f), ("rock_1", 27.8f, 32, 16, 1.5f), ("small_cactus", 30f, 16, 32, 2f),
        ("skull", 33f, 16, 16, 1.5f), ("bush", 37f, 32, 24, 1.75f), ("rock_1", 44f, 32, 16, 1.5f),
    };

    public const string DecorationsName = "Yard Decorations";

    public static Tilemap Ground()
    {
        TilemapCollider2D collider = Object.FindAnyObjectByType<TilemapCollider2D>();
        return collider != null ? collider.GetComponent<Tilemap>() : null;
    }

    // Makes the flat ground. Returns how many tiles were added or removed (0 = already right).
    public static int MakeSimpleGround(Tilemap map)
    {
        if (map == null)
            return 0;

        BoundsInt bounds = map.cellBounds;
        int topRow = GroundTopRow(map);
        if (topRow == int.MinValue)
            return 0;

        // Which tiles you used on top and underneath (each as often as you used it)
        List<TileBase> topTiles = new List<TileBase>();
        List<TileBase> deepTiles = new List<TileBase>();
        foreach (Vector3Int cell in bounds.allPositionsWithin)
        {
            TileBase tile = map.GetTile(cell);
            if (tile == null || cell.y > topRow)
                continue;
            if (cell.y == topRow)
                topTiles.Add(tile);
            else
                deepTiles.Add(tile);
        }
        if (deepTiles.Count == 0)
            deepTiles.AddRange(topTiles);

        int changed = 0;
        foreach (Vector3Int cell in bounds.allPositionsWithin)
        {
            if (!map.HasTile(cell))
                continue;
            bool floating = cell.y > topRow;
            bool outside = (cell.x < Left || cell.x >= Right) && cell.y >= topRow - DeepRows;
            if (floating || outside)
            {
                map.SetTile(cell, null);
                changed++;
            }
        }

        for (int x = Left; x < Right; x++)
        {
            for (int y = topRow - DeepRows; y <= topRow; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                if (map.HasTile(cell))
                    continue;
                map.SetTile(cell, Pick(y == topRow ? topTiles : deepTiles, x, y));
                changed++;
            }
        }

        if (changed > 0)
            map.CompressBounds();
        TilemapCollider2D collider = map.GetComponent<TilemapCollider2D>();
        if (changed > 0 && collider != null && Application.isPlaying)
            collider.ProcessTilemapChanges();
        return changed;
    }

    static TileBase Pick(List<TileBase> tiles, int x, int y)
    {
        int hash = (x * 73856093) ^ (y * 19349663);
        return tiles[Mathf.Abs(hash) % tiles.Count];
    }

    // The top row of the ground is the highest row that is mostly full
    static int GroundTopRow(Tilemap map)
    {
        Dictionary<int, int> tilesInRow = new Dictionary<int, int>();
        int fullest = 0;
        foreach (Vector3Int cell in map.cellBounds.allPositionsWithin)
        {
            if (!map.HasTile(cell))
                continue;
            tilesInRow.TryGetValue(cell.y, out int count);
            tilesInRow[cell.y] = count + 1;
            fullest = Mathf.Max(fullest, count + 1);
        }

        int topRow = int.MinValue;
        foreach (var row in tilesInRow)
        {
            if (fullest > 0 && row.Value * 2 >= fullest)
                topRow = Mathf.Max(topRow, row.Key);
        }
        return topRow;
    }

    // Your cacti: objects named "cactus..." at the top of the scene
    static List<SpriteRenderer> Cacti()
    {
        List<SpriteRenderer> cacti = new List<SpriteRenderer>();
        foreach (SpriteRenderer renderer in Object.FindObjectsByType<SpriteRenderer>())
        {
            if (renderer.gameObject.name.ToLower().StartsWith("cactus") && renderer.transform.parent == null)
                cacti.Add(renderer);
        }
        cacti.Sort((a, b) => string.CompareOrdinal(a.gameObject.name, b.gameObject.name));
        return cacti;
    }

    // Puts the factory, launch pad, cacti, starter parts and player at their spots
    public static void PlaceYardObjects(float left, float right)
    {
        Factory factory = Object.FindAnyObjectByType<Factory>();
        if (factory != null)
        {
            OnGround(factory.transform, Clamp(FactoryX, left, right), 0f);
            factory.FixSize();
        }

        LaunchPad pad = Object.FindAnyObjectByType<LaunchPad>();
        if (pad != null)
            OnGround(pad.transform, Clamp(PadX, left, right), 0f);

        foreach (PartPickup pickup in Object.FindObjectsByType<PartPickup>())
        {
            bool known = false;
            foreach (var starter in StarterParts)
            {
                if (starter.id != pickup.id)
                    continue;
                known = true;
                pickup.type = starter.type;
                OnGround(pickup.transform, Clamp(starter.x, left, right), 0f);
            }
            // Old starter parts (crates) are not used any more
            if (!known)
            {
                if (Application.isPlaying)
                    Object.Destroy(pickup.gameObject);
                else
                    Object.DestroyImmediate(pickup.gameObject);
            }
        }

        YardPlayer player = Object.FindAnyObjectByType<YardPlayer>();
        if (player != null)
            OnGround(player.transform, Clamp(PlayerX, left, right), 0.8f);

        ArrangeCacti(left, right);
    }

    // Starter parts that are missing (for example in an old scene) are made
    public static void AddMissingStarterParts(float left, float right)
    {
        List<string> have = new List<string>();
        foreach (PartPickup pickup in Object.FindObjectsByType<PartPickup>())
            have.Add(pickup.id);
        foreach (var starter in StarterParts)
        {
            if (!have.Contains(starter.id))
                PartPickup.Create(starter.id, starter.type, Clamp(starter.x, left, right));
        }
    }

    public static void ArrangeCacti(float left, float right)
    {
        List<SpriteRenderer> cacti = Cacti();
        for (int i = 0; i < cacti.Count && i < CactusX.Length; i++)
        {
            Transform cactus = cacti[i].transform;
            if (Mathf.Abs(cactus.localScale.y) < CactusScale - 0.01f)
                cactus.localScale = new Vector3(CactusScale, CactusScale, 1f);
            float x = Clamp(CactusX[i], left, right);
            cactus.position = new Vector3(x, cactus.position.y, cactus.position.z);
            cactus.position += Vector3.up * (YardGround.TopAt(x) - cacti[i].bounds.min.y);
        }
    }

    // Rocks, signs, bushes and street lamps (made again each time so they match the yard).
    // withLights = the lamps glow (only while playing, with Lights on).
    public static GameObject Decorate(float left, float right, bool withLights)
    {
        GameObject old = GameObject.Find(DecorationsName);
        if (old != null)
        {
            if (Application.isPlaying)
                Object.Destroy(old);
            else
                Object.DestroyImmediate(old);
        }

        GameObject holder = new GameObject(DecorationsName);
        // In the editor (Build Everything) you can see them, but they are not saved in the scene:
        // they are made again every time you play. Saving them gave every object a new ID each
        // time, so the scene file changed a lot and caused Git merges between the two computers.
        if (!Application.isPlaying)
            holder.hideFlags = HideFlags.DontSaveInEditor;
        foreach (var decoration in Decorations)
        {
            if (!SpriteLib.Has(decoration.sprite))
                continue;
            float x = Clamp(decoration.x, left, right);
            Sprite sprite = SpriteLib.Get(decoration.sprite, Color.gray, decoration.w, decoration.h);
            Vector2 size = SpriteLib.UnitSize(sprite) * decoration.scale;
            SpriteRenderer look = SpriteLib.Show(holder.transform, decoration.sprite, sprite, size, -1);
            look.transform.position = new Vector3(x, YardGround.TopAt(x) + size.y * 0.5f, 0f);
        }

        Sprite lamp = SpriteLib.Get("lamp_post", new Color(0.3f, 0.3f, 0.35f), 16, 64);
        foreach (float lampX in LampX)
        {
            float x = Clamp(lampX, left, right);
            Vector2 size = SpriteLib.UnitSize(lamp) * 1.5f;
            SpriteRenderer post = SpriteLib.Show(holder.transform, "Street Lamp", lamp, size, 0);
            post.transform.position = new Vector3(x, YardGround.TopAt(x) + size.y * 0.5f, 0f);
            if (withLights)
                Lighting.AddLight(post.transform, new Vector2(0f, size.y * 0.42f), new Color(1f, 0.78f, 0.45f), 7f, 1.3f);
        }
        return holder;
    }

    static float Clamp(float x, float left, float right)
    {
        return Mathf.Clamp(x, left + 1f, right - 1f);
    }

    static void OnGround(Transform thing, float x, float lift)
    {
        thing.position = new Vector3(x, YardGround.TopAt(x) + lift, thing.position.z);
    }
}
