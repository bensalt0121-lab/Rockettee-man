/*********************************************************************************************
 * COMPONENT OF: Obstacle Demo (in the ObstacleDemo scene)
 * REQUIRED DEPENDENCIES: SpriteLib, UIKit, Lighting, sprites meteor_1-4, fireball, rocket parts
 * DESCRIPTION: A small scene for the class video: "obstacles of different sizes moving in
 *              different directions". Open Assets/Scenes/ObstacleDemo and press Play.
 *              Your cola rocket floats in space with its engines firing while meteors and
 *              fireballs of different sizes fly around it in different directions, spinning.
 *              They bounce off the edges of the screen (so they always stay in the video) and
 *              off the rocket. All the numbers can be changed in the Inspector.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class ObstacleDemo : MonoBehaviour
{
    [Header("Obstacles")]
    public int obstacles = 22;
    public float smallest = 0.5f;
    public float biggest = 4f;
    public float slowest = 1.5f;
    public float fastest = 6f;
    // Share of the obstacles that are glowing fireballs
    [Range(0f, 1f)] public float fireballs = 0.2f;

    [Header("View")]
    public float viewSize = 9f;
    public bool showTitle = true;

    class Obstacle
    {
        public Transform look;
        public Vector2 velocity;
        public float spin;
        public float radius;
    }

    private readonly List<Obstacle> rocks = new List<Obstacle>();
    private readonly List<(SpriteRenderer dot, float phase)> stars = new List<(SpriteRenderer, float)>();
    private readonly List<(SpriteRenderer flame, Vector3 scale)> flames = new List<(SpriteRenderer, Vector3)>();
    private readonly List<Light2D> engineLights = new List<Light2D>();
    private Transform rocket;
    private Camera cam;
    private const float RocketRadius = 2.3f;

    void Start()
    {
        cam = Camera.main;
        if (cam == null)
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = viewSize;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.07f);

        // Soft blue space light and a glow on bright things
        foreach (Light2D light in FindObjectsByType<Light2D>())
        {
            if (light.lightType == Light2D.LightType.Global)
            {
                light.color = new Color(0.8f, 0.85f, 1f);
                light.intensity = 0.85f;
            }
        }
        Lighting.AddGlow(cam, 1.1f);

        MakeSpace();
        MakeRocket();
        MakeObstacles();
        if (showTitle)
            MakeTitle();
    }

    float HalfWidth => cam.orthographicSize * cam.aspect;
    float HalfHeight => cam.orthographicSize;

    // ---------- Making the scene ----------

    void MakeSpace()
    {
        Sprite dot = SpriteLib.Circle(8, Color.white);
        for (int i = 0; i < 140; i++)
        {
            SpriteRenderer star = SpriteLib.Show(transform, "Star", dot, Vector2.one * Random.Range(0.05f, 0.14f), -90);
            star.transform.position = new Vector3(Random.Range(-HalfWidth, HalfWidth) * 1.1f, Random.Range(-HalfHeight, HalfHeight) * 1.1f, 0f);
            stars.Add((star, Random.value * 10f));
        }

        SpriteRenderer mars = SpriteLib.Show(transform, "Mars", SpriteLib.Get("mars", new Color(0.8f, 0.35f, 0.2f), 256, 256), Vector2.one * 7f, -60);
        mars.transform.position = new Vector3(-HalfWidth + 2.5f, HalfHeight - 2.5f, 0f);
        Lighting.AddLight(mars.transform, Vector2.zero, new Color(1f, 0.45f, 0.3f), 9f, 0.6f);
    }

    // The cola rocket in the middle, engines firing
    void MakeRocket()
    {
        rocket = new GameObject("Rocket").transform;
        rocket.SetParent(transform, false);
        (string sprite, float x, float y)[] parts =
        {
            ("nose", 0f, 2f), ("tank", 0f, 1f), ("cola", -1f, 0f), ("seat", 0f, 0f), ("cola", 1f, 0f),
            ("fin", -1f, -1f), ("fuel_engine", 0f, -1f), ("fin", 1f, -1f),
        };
        foreach (var part in parts)
        {
            SpriteRenderer look = SpriteLib.Show(rocket, part.sprite, SpriteLib.Get(part.sprite, Color.gray), Vector2.one, 5);
            look.transform.localPosition = new Vector3(part.x, part.y, 0f);
            look.flipX = part.sprite == "fin" && part.x > 0f;
        }
        SpriteRenderer pilot = SpriteLib.Show(rocket, "Pilot", Settings.PlayerSprite("sit"), new Vector2(0.75f, 1.125f), 7);
        pilot.transform.localPosition = new Vector3(0f, 0.08f, 0f);
        pilot.color = Settings.PlayerColor;

        // Flames under the engine and the two colas
        foreach (float x in new[] { -1f, 0f, 1f })
        {
            float width = x == 0f ? 0.6f : 0.4f;
            SpriteRenderer flame = SpriteLib.Show(rocket, "Flame", SpriteLib.Get("flame", new Color(1f, 0.6f, 0.15f), 16, 32), new Vector2(width, width * 2f), 4);
            flame.transform.localPosition = new Vector3(x, (x == 0f ? -1.5f : -0.5f) - width, 0f);
            flames.Add((flame, flame.transform.localScale));
        }
        Light2D glow = Lighting.AddLight(rocket, new Vector2(0f, -2f), new Color(1f, 0.6f, 0.25f), 6f, 1.6f);
        if (glow != null)
            engineLights.Add(glow);
    }

    void MakeObstacles()
    {
        List<Sprite> rockSprites = new List<Sprite>();
        for (int i = 1; i <= 4; i++)
        {
            if (SpriteLib.Has("meteor_" + i))
                rockSprites.Add(SpriteLib.Get("meteor_" + i, Color.gray, 48, 48));
        }
        if (rockSprites.Count == 0)
            rockSprites.Add(SpriteLib.Get("meteor_big", new Color(0.5f, 0.4f, 0.32f), 64, 64));
        Sprite fireball = SpriteLib.Get("fireball", new Color(1f, 0.6f, 0.1f), 32, 32);

        for (int i = 0; i < obstacles; i++)
        {
            // Sizes spread out from small to huge
            float size = Mathf.Lerp(smallest, biggest, i / Mathf.Max(1f, obstacles - 1f));
            bool fire = Random.value < fireballs;
            SpriteRenderer look = SpriteLib.Show(transform, fire ? "Fireball" : "Meteor", fire ? fireball : rockSprites[i % rockSprites.Count], Vector2.one * size, 7);

            // A spot on the screen that is not on the rocket
            Vector2 spot;
            do
            {
                spot = new Vector2(Random.Range(-HalfWidth + size, HalfWidth - size), Random.Range(-HalfHeight + size, HalfHeight - size));
            }
            while (spot.magnitude < RocketRadius + size);
            look.transform.position = spot;
            look.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            if (fire)
                Lighting.AddLight(look.transform, Vector2.zero, new Color(1f, 0.55f, 0.15f), size * 2.5f, 1.4f);

            // Every obstacle goes its own way, big ones slower
            float speed = Random.Range(slowest, fastest) / Mathf.Sqrt(Mathf.Max(1f, size));
            rocks.Add(new Obstacle
            {
                look = look.transform,
                velocity = Random.insideUnitCircle.normalized * speed,
                spin = Random.Range(-120f, 120f) / size,
                radius = size * 0.45f,
            });
        }
    }

    void MakeTitle()
    {
        GameObject canvas = new GameObject("Title");
        RectTransform root = UIKit.MakeCanvas(canvas, 10);
        Text title = UIKit.Label(root, "ROCKETEE MAN", 34, TextAnchor.UpperLeft, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -64f), new Vector2(-24f, -16f));
        Text info = UIKit.Label(root, "Obstacles: " + obstacles + " meteors and fireballs, sizes " + smallest + " to " + biggest + ", each moving in its own direction",
            16, TextAnchor.UpperLeft, Color.white);
        UIKit.Place(info.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, -92f), new Vector2(-24f, -64f));
    }

    // ---------- Every frame ----------

    void Update()
    {
        float dt = Time.deltaTime;
        float halfWidth = HalfWidth;
        float halfHeight = HalfHeight;

        foreach (Obstacle rock in rocks)
        {
            Vector2 position = (Vector2)rock.look.position + rock.velocity * dt;

            // Bounce off the edges of the screen
            if (Mathf.Abs(position.x) > halfWidth - rock.radius && Mathf.Sign(position.x) == Mathf.Sign(rock.velocity.x))
                rock.velocity.x = -rock.velocity.x;
            if (Mathf.Abs(position.y) > halfHeight - rock.radius && Mathf.Sign(position.y) == Mathf.Sign(rock.velocity.y))
                rock.velocity.y = -rock.velocity.y;

            // Bounce off the rocket
            Vector2 fromRocket = position - (Vector2)rocket.position;
            float distance = fromRocket.magnitude;
            if (distance < RocketRadius + rock.radius && Vector2.Dot(rock.velocity, fromRocket) < 0f)
                rock.velocity = Vector2.Reflect(rock.velocity, fromRocket / Mathf.Max(0.01f, distance));

            rock.look.position = position;
            rock.look.Rotate(0f, 0f, rock.spin * dt);
        }

        // The rocket hovers and its flames flicker
        rocket.position = new Vector3(Mathf.Sin(Time.time * 0.8f) * 0.3f, Mathf.Sin(Time.time * 1.3f) * 0.25f, 0f);
        rocket.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 0.9f) * 3f);
        foreach (var flame in flames)
            flame.flame.transform.localScale = new Vector3(flame.scale.x, flame.scale.y * Random.Range(0.8f, 1.25f), 1f);
        foreach (Light2D light in engineLights)
            light.intensity = Random.Range(1.3f, 1.9f);

        foreach (var star in stars)
            star.dot.color = new Color(1f, 1f, 1f, 0.55f + 0.45f * Mathf.Sin(Time.time * 2f + star.phase));
    }
}
