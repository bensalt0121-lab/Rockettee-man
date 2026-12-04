/*********************************************************************************************
 * COMPONENT OF: Rocketee Game (added by the game)
 * REQUIRED DEPENDENCIES: RocketeeGame, World, Lighting, sprites (bg_far_earth, bg_mountains,
 *                        bg_dunes, cloud_1-3, mars, sun_big, sun_glow, planet_1-2, bird_1-2,
 *                        feather, balloon, plane, satellite, ufo, tumbleweed), sound "bird"
 * DESCRIPTION: Everything you see around you on the long climb:
 *              - the sky: an evening sky on the ground that turns deep blue, then black space
 *                with stars, a red glow near Mars and an orange glow near the Sun. The sky is
 *                drawn behind everything and is not darkened by the lights.
 *              - three background layers in the yard (far mountains, hills, dunes) that move
 *                slower than the camera (parallax), and ground that goes on far to the sides
 *              - clouds from 400 m to 6,000 m
 *              - Mars as you fly past it at 20,000 m and the glowing Sun at 100,000 m
 *              - things flying past: birds (you can bump them, no damage), balloons, planes,
 *                satellites and a UFO; tumbleweeds in the yard
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: The long climb: sky by height, clouds, Mars, the Sun, stars that don't get
 *              darkened by the lights, layers that repeat without warnings.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Runs after the camera has moved, so the background never shakes
[DefaultExecutionOrder(100)]
public class Scenery : MonoBehaviour
{
    [Header("Parallax (1 = moves with the camera, 0 = stays still)")]
    public float farFollow = 0.94f;
    public float hillsFollow = 0.85f;
    public float dunesFollow = 0.6f;

    class CritterKind
    {
        public string name;
        public string spriteA;
        public string spriteB;
        public float low;
        public float high;
        public int max;
        public float slowest;
        public float fastest;
        public Vector2 size;
    }

    // Heights in meters
    static readonly CritterKind[] Kinds =
    {
        new CritterKind { name = "Bird", spriteA = "bird_1", spriteB = "bird_2", low = 4f, high = 600f, max = 6, slowest = 2f, fastest = 3.5f, size = new Vector2(0.6f, 0.6f) },
        new CritterKind { name = "Balloon", spriteA = "balloon", low = 200f, high = 2500f, max = 2, slowest = 0.3f, fastest = 0.8f, size = new Vector2(1.5f, 2.2f) },
        new CritterKind { name = "Plane", spriteA = "plane", low = 1500f, high = 7000f, max = 1, slowest = 25f, fastest = 40f, size = new Vector2(3f, 1.5f) },
        new CritterKind { name = "Satellite", spriteA = "satellite", low = 9000f, high = 16000f, max = 2, slowest = 1f, fastest = 3f, size = Vector2.one * 2f },
        new CritterKind { name = "UFO", spriteA = "ufo", low = 30000f, high = 70000f, max = 1, slowest = 8f, fastest = 15f, size = new Vector2(3f, 1.5f) },
    };

    class Critter
    {
        public CritterKind kind;
        public SpriteRenderer look;
        public Sprite a;
        public Sprite b;
        public float speed;
        public float baseY;
        public float phase;
        public bool bumped;
        public Vector2 velocity;
    }

    class Layer
    {
        public List<SpriteRenderer> copies = new List<SpriteRenderer>();
        public float width;
        public float follow;
        public float baseY;
        public float rise;
    }

    private RocketeeGame game;
    private Camera cam;
    private Transform camTransform;

    // Sky (a canvas behind everything: not darkened by the 2D lights)
    private Texture2D skyTexture;
    private RectTransform skyRoot;
    private readonly List<(Image dot, float phase)> stars = new List<(Image, float)>();
    private Image farSun;
    private float lastSkyHeight = -999f;

    private readonly List<Layer> layers = new List<Layer>();
    private readonly List<SpriteRenderer> clouds = new List<SpriteRenderer>();
    private Sprite[] cloudSprites;

    private readonly List<Critter> critters = new List<Critter>();
    private Transform critterHolder;
    private Sprite tumbleweedSprite;
    private float tumbleweedTimer = 4f;
    private float flockTimer = 0.5f;
    private Vector2 lastRocketCenter;
    private bool hadRocket;

    // Height of the camera above the ground (meters)
    float ViewHeight => Mathf.Max(0f, camTransform.position.y - game.GroundY);
    float HalfHeight => cam.orthographicSize;
    float HalfWidth => cam.orthographicSize * cam.aspect;

    void Start()
    {
        game = RocketeeGame.Instance;
        cam = Camera.main;
        if (cam == null)
            return;
        camTransform = cam.transform;
        critterHolder = new GameObject("Flying Things").transform;

        MakeSky();
        MakeLayers();
        MakeFarGround();
        MakePlanets();
        cloudSprites = new[]
        {
            SpriteLib.Get("cloud_1", Color.white, 64, 32), SpriteLib.Get("cloud_2", Color.white, 96, 40), SpriteLib.Get("cloud_3", Color.white, 48, 24),
        };
        if (SpriteLib.Has("tumbleweed"))
            tumbleweedSprite = SpriteLib.Get("tumbleweed", Color.gray, 24, 24);
    }

    void LateUpdate()
    {
        if (cam == null)
            return;
        float height = ViewHeight;
        UpdateSky(height);
        UpdateLayers();
        UpdateClouds(height);
        UpdateCritters(height);
        if (game.Light != null)
            game.Light.SetHeight(height);
    }

    // ---------- Sky ----------

    void MakeSky()
    {
        GameObject canvasObject = new GameObject("Sky (behind everything)");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 900f;
        canvas.sortingOrder = -1000;
        skyRoot = (RectTransform)canvasObject.transform;

        skyTexture = new Texture2D(1, 64, TextureFormat.RGBA32, false);
        skyTexture.wrapMode = TextureWrapMode.Clamp;
        skyTexture.filterMode = FilterMode.Bilinear;
        RawImage sky = new GameObject("Gradient", typeof(RectTransform)).AddComponent<RawImage>();
        sky.transform.SetParent(skyRoot, false);
        sky.texture = skyTexture;
        sky.raycastTarget = false;
        UIKit.Place(sky.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        Sprite dot = SpriteLib.Circle(8, Color.white);
        for (int i = 0; i < 160; i++)
        {
            Image star = new GameObject("Star", typeof(RectTransform)).AddComponent<Image>();
            star.transform.SetParent(skyRoot, false);
            star.sprite = dot;
            star.raycastTarget = false;
            float size = Random.Range(1.5f, 4.5f);
            star.rectTransform.anchorMin = star.rectTransform.anchorMax = new Vector2(Random.value, Random.value);
            star.rectTransform.sizeDelta = new Vector2(size, size);
            stars.Add((star, Random.value * 10f));
        }

        // The Sun far away: it grows as you get closer
        farSun = new GameObject("Far Sun", typeof(RectTransform)).AddComponent<Image>();
        farSun.transform.SetParent(skyRoot, false);
        farSun.sprite = SpriteLib.Get("sun", Color.yellow, 48, 48);
        farSun.raycastTarget = false;
        farSun.rectTransform.anchorMin = farSun.rectTransform.anchorMax = new Vector2(0.82f, 0.86f);
    }

    void UpdateSky(float height)
    {
        if (Mathf.Abs(height - lastSkyHeight) > 2f)
        {
            lastSkyHeight = height;
            World.SkyColors(height, out Color bottom, out Color top);
            for (int y = 0; y < 64; y++)
                skyTexture.SetPixel(0, y, Color.Lerp(bottom, top, y / 63f));
            skyTexture.Apply();
            cam.backgroundColor = top;
        }

        // Stars fade in above 5 km and twinkle; they drift slowly as you move sideways
        float starAlpha = Mathf.InverseLerp(5000f, 11000f, height);
        float drift = camTransform.position.x * 0.0004f;
        foreach (var star in stars)
        {
            star.dot.enabled = starAlpha > 0f;
            if (starAlpha <= 0f)
                continue;
            star.dot.color = new Color(1f, 1f, 1f, starAlpha * (0.6f + 0.4f * Mathf.Sin(Time.time * 2f + star.phase)));
        }

        // The far Sun: a dot in the corner that grows into a big ball
        float closer = Mathf.Clamp01(height / World.SunHeight);
        float sunSize = Mathf.Lerp(46f, 260f, closer * closer);
        farSun.rectTransform.sizeDelta = new Vector2(sunSize, sunSize);
        farSun.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.85f, 1f, closer));
        farSun.rectTransform.anchoredPosition = new Vector2(-drift * 40f, 0f);
    }

    // ---------- Background layers and far ground ----------

    void MakeLayers()
    {
        AddLayer("bg_far_earth", -49, farFollow, 1.6f, 0.96f);
        AddLayer("bg_mountains", -48, hillsFollow, 0.3f, 0.92f);
        AddLayer("bg_dunes", -46, dunesFollow, -1.2f, 0.8f);
    }

    // A picture that repeats side by side (separate copies, so no "tiling" warnings)
    void AddLayer(string spriteName, int order, float follow, float baseY, float rise)
    {
        if (!SpriteLib.Has(spriteName))
            return;
        Sprite sprite = SpriteLib.Get(spriteName, Color.gray);
        Vector2 size = SpriteLib.UnitSize(sprite) * 1.5f;
        Layer layer = new Layer { width = size.x, follow = follow, baseY = baseY, rise = rise };
        Transform holder = new GameObject("Layer " + spriteName).transform;
        int count = Mathf.CeilToInt(120f / size.x) + 2;
        for (int i = 0; i < count; i++)
            layer.copies.Add(SpriteLib.Show(holder, spriteName, sprite, size, order));
        layers.Add(layer);
    }

    void UpdateLayers()
    {
        float camX = camTransform.position.x;
        float rise = camTransform.position.y - (game.GroundY + game.Cam.yardHeight);
        foreach (Layer layer in layers)
        {
            float shift = camX * layer.follow;
            float first = Mathf.Floor((camX - shift) / layer.width) * layer.width + shift - layer.width * (layer.copies.Count / 2);
            float y = game.GroundY + layer.baseY + rise * layer.rise + layer.copies[0].bounds.size.y * 0.5f;
            for (int i = 0; i < layer.copies.Count; i++)
                layer.copies[i].transform.position = new Vector3(first + i * layer.width, y, 0f);
        }
    }

    // Ground that goes on far past the yard (same colors as the sand)
    void MakeFarGround()
    {
        Transform holder = new GameObject("Far Ground").transform;
        SpriteRenderer top = SpriteLib.Show(holder, "Top", SpriteLib.Solid(new Color(136f / 255f, 91f / 255f, 0f)), new Vector2(40000f, 1f), -44);
        top.transform.position = new Vector3(0f, game.GroundY - 0.5f, 0f);
        SpriteRenderer deep = SpriteLib.Show(holder, "Deep", SpriteLib.Solid(new Color(97f / 255f, 65f / 255f, 0f)), new Vector2(40000f, 200f), -44);
        deep.transform.position = new Vector3(0f, game.GroundY - 101f, 0f);
    }

    // Mars to the side at 20 km, the Sun above at 100 km (both glow)
    void MakePlanets()
    {
        float x = game.Pad != null ? game.Pad.transform.position.x : 0f;
        SpriteRenderer mars = SpriteLib.Show(null, "Mars", SpriteLib.Get("mars", new Color(0.8f, 0.35f, 0.2f), 256, 256), Vector2.one * 60f, -60);
        mars.transform.position = new Vector3(x + 75f, game.GroundY + World.MarsHeight, 0f);
        Lighting.AddLight(mars.transform, Vector2.zero, new Color(1f, 0.45f, 0.3f), 110f, 0.7f);

        SpriteRenderer sun = SpriteLib.Show(null, "The Sun", SpriteLib.Get("sun_big", new Color(1f, 0.8f, 0.2f), 256, 256), Vector2.one * 90f, -58);
        sun.transform.position = new Vector3(x, game.GroundY + World.SunHeight + 60f, 0f);
        if (SpriteLib.Has("sun_glow"))
        {
            SpriteRenderer glow = SpriteLib.Show(null, "Sun Glow", SpriteLib.Get("sun_glow", Color.yellow, 128, 128), Vector2.one * 190f, -59);
            glow.transform.position = sun.transform.position;
        }
        Lighting.AddLight(sun.transform, Vector2.zero, new Color(1f, 0.75f, 0.4f), 400f, 2.5f);
    }

    // ---------- Clouds (400 m to 6,000 m) ----------

    void UpdateClouds(float height)
    {
        bool cloudy = height > 150f && height < 6500f;
        float camX = camTransform.position.x;
        float camY = camTransform.position.y;
        float halfW = HalfWidth + 6f;
        float halfH = HalfHeight + 6f;

        for (int i = clouds.Count - 1; i >= 0; i--)
        {
            SpriteRenderer cloud = clouds[i];
            Vector3 position = cloud.transform.position;
            position.x += 0.6f * Time.deltaTime;
            cloud.transform.position = position;
            if (Mathf.Abs(position.x - camX) > halfW * 1.6f || Mathf.Abs(position.y - camY) > halfH * 2.5f)
            {
                Destroy(cloud.gameObject);
                clouds.RemoveAt(i);
            }
        }

        if (!cloudy || clouds.Count >= 14 || cloudSprites == null)
            return;
        // New clouds just outside the view (above when climbing)
        float y = camY + Random.Range(-halfH, halfH * 1.8f);
        float cloudHeight = y - game.GroundY;
        if (cloudHeight < 400f || cloudHeight > 6000f)
            return;
        Sprite sprite = cloudSprites[Random.Range(0, cloudSprites.Length)];
        float scale = Random.Range(2f, 5f);
        SpriteRenderer made = SpriteLib.Show(critterHolder, "Cloud", sprite, SpriteLib.UnitSize(sprite) * scale, Random.value < 0.5f ? -50 : 11);
        made.color = new Color(1f, 1f, 1f, Random.Range(0.55f, 0.85f));
        bool fromAbove = Random.value < 0.6f;
        made.transform.position = new Vector3(camX + Random.Range(-halfW, halfW) * (fromAbove ? 1f : 1.5f), fromAbove ? camY + halfH * Random.Range(1f, 1.8f) : y, 0f);
        clouds.Add(made);
    }

    // ---------- Things flying past ----------

    void UpdateCritters(float height)
    {
        float camX = camTransform.position.x;
        float camY = camTransform.position.y;
        float halfW = HalfWidth;
        float halfH = HalfHeight;

        foreach (CritterKind kind in Kinds)
        {
            if (Random.value > Time.deltaTime * 0.6f || Count(kind) >= kind.max || !SpriteLib.Has(kind.spriteA))
                continue;
            float low = Mathf.Max(game.GroundY + kind.low, camY - halfH);
            float high = Mathf.Min(game.GroundY + kind.high, camY + halfH);
            if (low >= high)
                continue;
            Spawn(kind, Random.value < 0.5f ? -1f : 1f, camX, halfW, Random.Range(low, high));
        }

        Rocket rocket = game.Rocket;
        bool flying = rocket != null && rocket.Flying && !rocket.Crashed && game.State == GameState.Flight;
        Vector2 rocketNow = flying ? rocket.Center : Vector2.zero;
        if (!hadRocket)
            lastRocketCenter = rocketNow;

        // Small flocks of birds right in the rocket's way while it climbs through them
        CritterKind birdKind = Kinds[0];
        if (flying && SpriteLib.Has(birdKind.spriteA) && rocket.Height < birdKind.high && rocket.Body.linearVelocity.y > 3f)
        {
            flockTimer -= Time.deltaTime;
            if (flockTimer <= 0f && Count(birdKind) < birdKind.max + 6)
            {
                flockTimer = Random.Range(0.6f, 1.2f);
                float direction = Random.value < 0.5f ? -1f : 1f;
                float y = rocketNow.y + Random.Range(10f, 16f) + rocket.Body.linearVelocity.y * 0.3f;
                float x = rocketNow.x + Random.Range(-2.5f, 2.5f);
                int count = Random.Range(2, 5);
                for (int i = 0; i < count; i++)
                    Spawn(birdKind, direction, camX, halfW, y + Random.Range(-0.6f, 0.6f), null, x + i * 0.9f * direction);
            }
        }

        tumbleweedTimer -= Time.deltaTime;
        if (tumbleweedTimer <= 0f)
        {
            tumbleweedTimer = Random.Range(6f, 14f);
            if (tumbleweedSprite != null && height < 6f)
            {
                CritterKind roll = new CritterKind { name = "Tumbleweed", slowest = 2.5f, fastest = 4f, size = Vector2.one * 0.75f };
                Spawn(roll, Random.value < 0.5f ? -1f : 1f, camX, halfW, 0f, tumbleweedSprite);
            }
        }

        for (int i = critters.Count - 1; i >= 0; i--)
        {
            Critter critter = critters[i];
            Transform t = critter.look.transform;

            if (critter.bumped)
            {
                critter.velocity += Vector2.down * 9f * Time.deltaTime;
                t.position += (Vector3)(critter.velocity * Time.deltaTime);
                t.Rotate(0f, 0f, 540f * Time.deltaTime);
                if (Mathf.Abs(t.position.x - camX) > halfW + 8f || Mathf.Abs(t.position.y - camY) > halfH * 3f)
                {
                    Destroy(t.gameObject);
                    critters.RemoveAt(i);
                }
                continue;
            }

            if (flying && critter.kind == birdKind && DistanceToSegment(t.position, lastRocketCenter, rocketNow) < rocket.Radius + 0.4f)
            {
                Bump(critter, rocket);
                continue;
            }

            Vector3 position = t.position + Vector3.right * critter.speed * Time.deltaTime;
            critter.phase += Time.deltaTime;
            if (critter.kind.name == "Tumbleweed")
            {
                position.y = YardGround.TopAt(position.x) + 0.38f + Mathf.Abs(Mathf.Sin(critter.phase * 4f)) * 0.35f;
                t.Rotate(0f, 0f, -critter.speed * 120f * Time.deltaTime);
            }
            else if (critter.kind.name == "Balloon" || critter.kind.name == "UFO")
            {
                position.y = critter.baseY + Mathf.Sin(critter.phase * 1.5f) * 0.3f;
            }
            else if (critter.kind.name == "Satellite")
            {
                t.Rotate(0f, 0f, 10f * Time.deltaTime);
            }
            if (critter.b != null)
                critter.look.sprite = Mathf.FloorToInt(critter.phase / 0.2f) % 2 == 0 ? critter.a : critter.b;
            t.position = position;

            if (Mathf.Abs(position.x - camX) > halfW + 10f || Mathf.Abs(position.y - camY) > halfH * 3f)
            {
                Destroy(t.gameObject);
                critters.RemoveAt(i);
            }
        }

        lastRocketCenter = rocketNow;
        hadRocket = flying;
    }

    // The rocket hit a bird: it squawks and tumbles away in a puff of feathers (no damage)
    void Bump(Critter critter, Rocket rocket)
    {
        Vector2 position = critter.look.transform.position;
        Vector2 away = position - rocket.Center;
        if (away.sqrMagnitude < 0.01f)
            away = Vector2.right;
        critter.bumped = true;
        critter.velocity = rocket.Body.linearVelocity * 0.35f + away.normalized * 7f + Vector2.up * 3f;
        critter.look.sprite = critter.a;
        game.Effects.Feathers(position, rocket.Body.linearVelocity * 0.25f, 8);
        Sfx.PlayAt(Sfx.Has("bird") ? "bird" : "pickup", position, 0.8f);
    }

    static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 line = b - a;
        float lengthSquared = line.sqrMagnitude;
        if (lengthSquared < 0.0001f)
            return Vector2.Distance(point, a);
        float t = Mathf.Clamp01(Vector2.Dot(point - a, line) / lengthSquared);
        return Vector2.Distance(point, a + line * t);
    }

    int Count(CritterKind kind)
    {
        int count = 0;
        foreach (Critter critter in critters)
            if (critter.kind == kind) count++;
        return count;
    }

    // Starts just outside the left or right edge of the screen (or at startAt) and moves across
    Critter Spawn(CritterKind kind, float direction, float camX, float halfW, float y, Sprite spriteOverride = null, float? startAt = null)
    {
        Sprite a = spriteOverride != null ? spriteOverride : SpriteLib.Get(kind.spriteA, Color.gray);
        Sprite b = kind.spriteB != null && SpriteLib.Has(kind.spriteB) ? SpriteLib.Get(kind.spriteB, Color.gray) : null;
        SpriteRenderer look = SpriteLib.Show(critterHolder, kind.name, a, kind.size, kind.name == "Bird" ? 4 : -40);
        float startX = startAt ?? camX - direction * (halfW + 2f);
        look.transform.position = new Vector3(startX, y, 0f);
        look.flipX = direction < 0f;
        Critter critter = new Critter { kind = kind, look = look, a = a, b = b, speed = direction * Random.Range(kind.slowest, kind.fastest), baseY = y, phase = Random.value * 5f };
        critters.Add(critter);
        return critter;
    }
}
