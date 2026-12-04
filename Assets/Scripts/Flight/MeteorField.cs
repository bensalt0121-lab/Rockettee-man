/*********************************************************************************************
 * COMPONENT OF: Rocketee Game (added by the game)
 * REQUIRED DEPENDENCIES: Meteor, World, RocketeeGame, sprites meteor_1-4, fireball, space_dust
 * DESCRIPTION: All the space rocks above 10,000 m.
 *              - Made with a NOISE MAP: space is cut into squares (chunks) of 400 x 400 m. In each
 *                chunk a Perlin noise value is read every 20 m and scaled to 0..1 inside the chunk.
 *                Every spot where the value is 0.05 or less gets a meteor, so meteors come in
 *                little clusters (the low spots of the noise) with lots of empty space between.
 *                Squares with no really low spot (lowest raw value above 0.3) stay empty.
 *                The same spots every flight, so you can learn the way with the radar and map.
 *              - Every rock has a random size, drifts in a random direction and spins.
 *              - The rocks are only data. Just the ones near the camera are drawn and can hit you
 *                (far ones are not drawn at all, so no lag); the radar shows the far ones.
 *              - When you fly fast, space dust (tiny rocks) and groups of meteors show up ahead
 *                of you: watch the radar.
 *              - Near the Sun some of them are fireballs.
 *              Dev: the teacher demo fills the screen with rocks of different sizes moving in
 *              different directions.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;

// One space rock (plain data; it only gets a Meteor object when it is near the camera)
public class SpaceRock
{
    public Vector2 start;
    public Vector2 velocity;
    public float size;
    public float spin;
    public float startAngle;
    public int look;
    public HazardKind kind;
    public bool gone;
    // Made during the flight (dust, groups): counted from this time
    public float born;
    // Rocks of the noise map drift back and forth (so they never leave the area they were made in)
    public bool wanders;
    public const float WanderTime = 20f;
    public Meteor view;

    public Vector2 PositionAt(float time)
    {
        float t = time - born;
        if (wanders)
            t = Mathf.PingPong(t, WanderTime);
        return start + velocity * t;
    }
    public float AngleAt(float time) => startAngle + spin * (time - born);
    public int Damage => kind == HazardKind.Dust ? 1 : kind == HazardKind.Fireball ? 2 + Mathf.FloorToInt(size) : Mathf.CeilToInt(size);
    public Color Color => kind == HazardKind.Fireball ? new Color(1f, 0.55f, 0.1f) : new Color(0.55f, 0.47f, 0.4f);
}

public class MeteorField : MonoBehaviour
{
    public const float ChunkSize = 400f;
    public const float SampleStep = 20f;
    // Noise value (0..1 inside a chunk) at or below which a meteor is made
    public const float Threshold = 0.05f;
    public const float NoiseScale = 0.0045f;
    // Squares whose lowest raw noise value is above this stay empty (more space between meteors)
    public const float EmptyAbove = 0.3f;
    // Only rocks this close to the camera are drawn
    public float renderDistance = 70f;
    public int maxViews = 120;

    public static MeteorField Instance { get; private set; }

    // How many rocks exist / are drawn right now (dev info)
    public int Generated { get; private set; }
    public int Drawn { get; private set; }
    public float Clock => clock;

    private readonly Dictionary<Vector2Int, List<SpaceRock>> chunks = new Dictionary<Vector2Int, List<SpaceRock>>();
    // Chunks the radar has seen (shown on the map)
    public readonly HashSet<Vector2Int> Seen = new HashSet<Vector2Int>();
    private readonly List<SpaceRock> extra = new List<SpaceRock>();
    private readonly List<Meteor> pool = new List<Meteor>();
    private readonly List<Meteor> showing = new List<Meteor>();
    private Sprite[] rockSprites;
    private Sprite fireSprite;
    private Sprite dustSprite;
    private Transform holder;
    private float clock;
    private float dustTimer;
    private float groupTimer = 4f;
    private bool demo;
    private float groundY;
    private const int Seed = 1234;

    void Awake()
    {
        Instance = this;
        holder = new GameObject("Meteors").transform;
        List<Sprite> sprites = new List<Sprite>();
        for (int i = 1; i <= 4; i++)
        {
            if (SpriteLib.Has("meteor_" + i))
                sprites.Add(SpriteLib.Get("meteor_" + i, Color.gray, 48, 48));
        }
        if (sprites.Count == 0)
        {
            sprites.Add(SpriteLib.Get("meteor_med", new Color(0.5f, 0.4f, 0.32f), 32, 32));
            sprites.Add(SpriteLib.Get("meteor_big", new Color(0.5f, 0.4f, 0.32f), 64, 64));
        }
        rockSprites = sprites.ToArray();
        fireSprite = SpriteLib.Get("fireball", new Color(1f, 0.6f, 0.1f), 32, 32);
        dustSprite = SpriteLib.Has("space_dust") ? SpriteLib.Get("space_dust", Color.white, 8, 8) : SpriteLib.Get("meteor_small", Color.gray, 16, 16);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // A new flight: the rocks go back to where they started, dust and groups are cleared
    public void Begin(float ground)
    {
        groundY = ground;
        clock = 0f;
        demo = false;
        extra.Clear();
        HideAll();
        foreach (List<SpaceRock> rocks in chunks.Values)
        {
            foreach (SpaceRock rock in rocks)
            {
                rock.gone = false;
                rock.view = null;
            }
        }
    }

    public void Clear()
    {
        demo = false;
        extra.Clear();
        HideAll();
    }

    void HideAll()
    {
        foreach (Meteor meteor in showing)
        {
            if (meteor.Rock != null)
                meteor.Rock.view = null;
            meteor.Hide();
        }
        showing.Clear();
    }

    // ---------- Making the field from the noise map ----------

    List<SpaceRock> Chunk(Vector2Int key)
    {
        if (chunks.TryGetValue(key, out List<SpaceRock> rocks))
            return rocks;

        rocks = new List<SpaceRock>();
        chunks[key] = rocks;

        float bottom = key.y * ChunkSize;
        // No meteors below space
        if (bottom + ChunkSize < World.SpaceHeight)
            return rocks;

        int samples = Mathf.RoundToInt(ChunkSize / SampleStep);
        float[,] noise = new float[samples, samples];
        float min = float.MaxValue, max = float.MinValue;
        for (int i = 0; i < samples; i++)
        {
            for (int j = 0; j < samples; j++)
            {
                float x = key.x * ChunkSize + i * SampleStep;
                float y = bottom + j * SampleStep;
                float value = Mathf.PerlinNoise(x * NoiseScale + Seed, y * NoiseScale + Seed * 0.37f);
                noise[i, j] = value;
                min = Mathf.Min(min, value);
                max = Mathf.Max(max, value);
            }
        }

        // A square whose lowest noise is still high has no low spots at all: empty space
        if (min > EmptyAbove)
            return rocks;

        // The same random numbers for this chunk every time
        Random.State saved = Random.state;
        Random.InitState(Seed + key.x * 92821 + key.y * 68917);
        float range = Mathf.Max(0.0001f, max - min);
        for (int i = 0; i < samples; i++)
        {
            for (int j = 0; j < samples; j++)
            {
                float height = bottom + j * SampleStep;
                if (height < World.SpaceHeight || (noise[i, j] - min) / range > Threshold)
                    continue;

                Vector2 spot = new Vector2(key.x * ChunkSize + i * SampleStep, groundY + height) + Random.insideUnitCircle * SampleStep * 0.5f;
                bool fire = height > World.HeatHeight && Random.value < Mathf.InverseLerp(World.HeatHeight, World.SunHeight, height) * 0.6f;
                SpaceRock rock = NewRock(spot, RandomSize(), fire ? HazardKind.Fireball : HazardKind.Meteor, 0f);
                rock.wanders = true;
                rocks.Add(rock);
            }
        }
        Random.state = saved;
        Generated += rocks.Count;
        return rocks;
    }

    // Mostly small rocks, sometimes huge ones
    static float RandomSize()
    {
        float r = Random.value;
        return Mathf.Lerp(0.6f, 3.8f, r * r);
    }

    SpaceRock NewRock(Vector2 spot, float size, HazardKind kind, float born)
    {
        float speed = kind == HazardKind.Dust ? Random.Range(0f, 1f) : Random.Range(0.8f, 5f) / Mathf.Sqrt(size);
        return new SpaceRock
        {
            start = spot,
            velocity = Random.insideUnitCircle.normalized * speed,
            size = size,
            spin = Random.Range(-90f, 90f) / size,
            startAngle = Random.Range(0f, 360f),
            look = Random.Range(0, rockSprites.Length),
            kind = kind,
            born = born,
        };
    }

    static Vector2Int KeyFor(Vector2 world, float groundY)
    {
        return new Vector2Int(Mathf.FloorToInt(world.x / ChunkSize), Mathf.FloorToInt((world.y - groundY) / ChunkSize));
    }

    // Every rock within range of a point (for the radar, the zapper and the map)
    public void Near(Vector2 center, float range, List<SpaceRock> results)
    {
        results.Clear();
        // Rocks wander up to about 130 m from where they were made, so look a bit wider
        Vector2Int low = KeyFor(center - Vector2.one * (range + 150f), groundY);
        Vector2Int high = KeyFor(center + Vector2.one * (range + 150f), groundY);
        float rangeSquared = range * range;
        for (int x = low.x; x <= high.x; x++)
        {
            for (int y = low.y; y <= high.y; y++)
            {
                foreach (SpaceRock rock in Chunk(new Vector2Int(x, y)))
                {
                    if (!rock.gone && (rock.PositionAt(clock) - center).sqrMagnitude <= rangeSquared)
                        results.Add(rock);
                }
            }
        }
        foreach (SpaceRock rock in extra)
        {
            if (!rock.gone && (rock.PositionAt(clock) - center).sqrMagnitude <= rangeSquared)
                results.Add(rock);
        }
    }

    // The radar marks the chunks it can see, so the map can show them
    public void MarkSeen(Vector2 center, float range)
    {
        Vector2Int low = KeyFor(center - Vector2.one * range, groundY);
        Vector2Int high = KeyFor(center + Vector2.one * range, groundY);
        for (int x = low.x; x <= high.x; x++)
        {
            for (int y = low.y; y <= high.y; y++)
                Seen.Add(new Vector2Int(x, y));
        }
    }

    public List<SpaceRock> RocksIn(Vector2Int key) => Chunk(key);
    public float GroundY => groundY;

    // ---------- Every frame ----------

    private readonly List<SpaceRock> nearby = new List<SpaceRock>();

    void FixedUpdate()
    {
        RocketeeGame game = RocketeeGame.Instance;
        if (game == null || (game.State != GameState.Flight && game.State != GameState.Results))
            return;

        clock += Time.fixedDeltaTime;
        Rocket rocket = game.Rocket;
        Camera cam = Camera.main;
        if (cam == null || rocket == null)
            return;

        if (!demo && game.State == GameState.Flight && rocket.Flying && !rocket.Crashed)
            SpawnFastStuff(rocket, cam);

        // Draw only the rocks near the camera
        Vector2 center = cam.transform.position;
        float range = Mathf.Max(renderDistance, cam.orthographicSize * cam.aspect + 15f);
        Near(center, range, nearby);

        // Rocks that left the area give their picture back
        for (int i = showing.Count - 1; i >= 0; i--)
        {
            Meteor meteor = showing[i];
            SpaceRock rock = meteor.Rock;
            if (rock == null || rock.gone || (rock.PositionAt(clock) - center).sqrMagnitude > range * range * 1.2f)
            {
                if (rock != null)
                    rock.view = null;
                meteor.Hide();
                showing.RemoveAt(i);
            }
        }

        foreach (SpaceRock rock in nearby)
        {
            Vector2 position = rock.PositionAt(clock);
            float angle = rock.AngleAt(clock);
            if (rock.view != null)
            {
                rock.view.MoveTo(position, angle);
                continue;
            }
            if (showing.Count >= maxViews)
                continue;
            Meteor meteor = FreeView();
            rock.view = meteor;
            Sprite sprite = rock.kind == HazardKind.Dust ? dustSprite : rock.kind == HazardKind.Fireball ? fireSprite : rockSprites[rock.look % rockSprites.Length];
            meteor.Show(rock, sprite, position, angle);
            showing.Add(meteor);
        }
        Drawn = showing.Count;

        // Dust and groups far behind are thrown away
        extra.RemoveAll(rock => rock.gone || (rock.PositionAt(clock) - center).sqrMagnitude > 2000f * 2000f);
    }

    Meteor FreeView()
    {
        foreach (Meteor meteor in pool)
        {
            if (!meteor.gameObject.activeSelf)
                return meteor;
        }
        Meteor made = Meteor.Create(holder);
        pool.Add(made);
        return made;
    }

    // Fast in space: dust flies at you, and now and then a group of meteors waits ahead
    void SpawnFastStuff(Rocket rocket, Camera cam)
    {
        if (rocket.Height < World.SpaceHeight)
            return;

        Vector2 velocity = rocket.Body.linearVelocity;
        float speed = velocity.magnitude;
        if (speed < 1f)
            return;
        Vector2 forward = velocity / speed;
        Vector2 side = new Vector2(-forward.y, forward.x);
        float view = cam.orthographicSize * cam.aspect;

        if (speed > 200f)
        {
            dustTimer -= Time.fixedDeltaTime * Mathf.Min(12f, (speed - 200f) / 60f);
            while (dustTimer <= 0f)
            {
                dustTimer += 1f;
                Vector2 spot = rocket.Center + forward * (cam.orthographicSize + Random.Range(10f, 60f)) + side * Random.Range(-view, view);
                extra.Add(NewRock(spot, Random.Range(0.25f, 0.45f), HazardKind.Dust, clock));
            }
        }

        if (speed > 350f)
        {
            groupTimer -= Time.fixedDeltaTime;
            if (groupTimer <= 0f)
            {
                groupTimer = Random.Range(5f, 10f);
                float ahead = Mathf.Min(RocketeeGame.Instance.Data.RadarRange * 0.8f, speed * 2.5f);
                Vector2 middle = rocket.Center + forward * ahead;
                int count = Random.Range(6, 13);
                for (int i = 0; i < count; i++)
                {
                    Vector2 spot = middle + side * Random.Range(-40f, 40f) + forward * Random.Range(-15f, 15f);
                    extra.Add(NewRock(spot, Mathf.Lerp(0.8f, 3f, Random.value), HazardKind.Meteor, clock));
                }
                DevLog.Log(DevLog.Meteors, "Meteor group of " + count + " made " + Mathf.RoundToInt(ahead) + " m ahead");
            }
        }
    }

    // ---------- Teacher demo ----------

    // Fills the area around a point with rocks of different sizes moving in different
    // directions (they bounce back at the edges so they stay on screen)
    public void StartDemo(Vector2 center, float halfWidth, float halfHeight)
    {
        Clear();
        demo = true;
        for (int i = 0; i < 28; i++)
        {
            Vector2 spot = center + new Vector2(Random.Range(-halfWidth, halfWidth), Random.Range(-halfHeight, halfHeight));
            float size = Random.Range(0.5f, 4f);
            SpaceRock rock = NewRock(spot, size, i % 7 == 0 ? HazardKind.Fireball : HazardKind.Meteor, clock);
            rock.velocity = Random.insideUnitCircle.normalized * Random.Range(1.5f, 6f);
            extra.Add(rock);
        }
        demoCenter = center;
        demoHalf = new Vector2(halfWidth, halfHeight);
    }

    private Vector2 demoCenter;
    private Vector2 demoHalf;

    void Update()
    {
        if (!demo)
            return;
        // Rocks bounce off the edges of the screen
        foreach (SpaceRock rock in extra)
        {
            Vector2 position = rock.PositionAt(clock);
            Vector2 offset = position - demoCenter;
            bool bounce = false;
            if (Mathf.Abs(offset.x) > demoHalf.x && Mathf.Sign(offset.x) == Mathf.Sign(rock.velocity.x))
            {
                rock.velocity.x = -rock.velocity.x;
                bounce = true;
            }
            if (Mathf.Abs(offset.y) > demoHalf.y && Mathf.Sign(offset.y) == Mathf.Sign(rock.velocity.y))
            {
                rock.velocity.y = -rock.velocity.y;
                bounce = true;
            }
            if (bounce)
            {
                // Keep the path smooth: restart the motion from where it is now
                rock.start = position;
                rock.startAngle = rock.AngleAt(clock);
                rock.born = clock;
            }
        }
    }

    public void StopDemo()
    {
        Clear();
    }
}
