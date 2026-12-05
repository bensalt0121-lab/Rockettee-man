/*********************************************************************************************
 * COMPONENT OF: coins, gems and refills in the sky (made by FlightDirector during a flight)
 * REQUIRED DEPENDENCIES: Circle Collider 2D (Is Trigger), RocketPart, FlightDirector (combo),
 *                        FloatText, sprites "coin", "mars_crystal" (gem) and "cola" (refill)
 * DESCRIPTION: Things floating in the sky. Fly the rocket through them:
 *              - Coin: money at the end of the flight. Coins higher up are worth more.
 *              - Space gem (above 10 km): worth a lot, but they float near the meteors.
 *              - Fizz refill: a glowing cola that puts 15% fuel back in all your engines
 *                and tanks.
 *              Coins and gems one after the other make a COMBO (x2, x3 ... x5 money).
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.2
 * VERSION 1.1: Also caught by very fast rockets.
 * VERSION 1.2: Space gems, fuel refills, coin combo.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;

public enum SkyThing { Coin, Gem, Refill }

public class SkyCoin : MonoBehaviour
{
    // Every coin in the sky right now (for the radar)
    public static readonly List<SkyCoin> All = new List<SkyCoin>();

    // How much fuel a refill gives back (part of the full amount)
    public const float RefillAmount = 0.15f;

    public int value = 5;
    public SkyThing kind = SkyThing.Coin;

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    private Transform look;
    private bool spins;
    // One glow picture for every refill (not a new texture each time)
    private static Sprite glowSprite;

    public static SkyCoin Spawn(Vector2 position, int value, SkyThing kind = SkyThing.Coin)
    {
        GameObject go = new GameObject(kind == SkyThing.Coin ? "Coin" : kind == SkyThing.Gem ? "Space Gem" : "Fizz Refill");
        go.transform.position = position;
        SpriteRenderer renderer;
        float radius = 0.45f;
        if (kind == SkyThing.Gem)
        {
            Sprite gem = SpriteLib.Get("mars_crystal", new Color(0.4f, 0.9f, 1f), 16, 24);
            renderer = SpriteLib.Show(go.transform, "Look", gem, FitHeight(gem, 1f), 7);
            renderer.color = new Color(0.55f, 0.95f, 1f);
            radius = 0.6f;
            Lighting.AddLight(go.transform, Vector2.zero, new Color(0.4f, 0.9f, 1f), 3f, 0.9f);
        }
        else if (kind == SkyThing.Refill)
        {
            Sprite cola = SpriteLib.Get("cola", new Color(0.4f, 0.25f, 0.1f), 32, 32);
            renderer = SpriteLib.Show(go.transform, "Look", cola, FitHeight(cola, 1.1f), 7);
            // A bright ring behind it so you can see it from far away
            if (glowSprite == null)
                glowSprite = SpriteLib.Circle(32, new Color(0.5f, 1f, 0.5f, 0.35f));
            SpriteRenderer ring = SpriteLib.Show(go.transform, "Glow", glowSprite, Vector2.one * 1.6f, 6);
            ring.transform.localPosition = Vector3.zero;
            radius = 0.75f;
            Lighting.AddLight(go.transform, Vector2.zero, new Color(0.5f, 1f, 0.55f), 3.5f, 1f);
        }
        else
        {
            renderer = SpriteLib.Show(go.transform, "Look", SpriteLib.Get("coin", new Color(1f, 0.82f, 0.1f), 16, 16), Vector2.one * 0.6f, 7);
        }

        CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = radius;

        SkyCoin coin = go.AddComponent<SkyCoin>();
        coin.value = value;
        coin.kind = kind;
        coin.look = renderer.transform;
        coin.spins = kind == SkyThing.Coin;
        return coin;
    }

    // The picture's own shape, this tall
    static Vector2 FitHeight(Sprite sprite, float height)
    {
        Vector2 size = SpriteLib.UnitSize(sprite);
        return size.y > 0f ? size * (height / size.y) : Vector2.one * height;
    }

    void Update()
    {
        if (look != null)
        {
            if (spins)
            {
                // Spins like a flipping coin
                Vector3 scale = look.localScale;
                scale.x = Mathf.Abs(scale.y) * Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(Time.time * 4f)));
                look.localScale = scale;
            }
            else
            {
                // Gems and refills bob and wobble
                look.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 3f + transform.position.x) * 0.15f, 0f);
                look.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2f) * 12f);
            }
        }

        // The coin magnet pulls coins and gems to the rocket
        RocketeeGame game = RocketeeGame.Instance;
        Rocket rocket = game != null ? game.Rocket : null;
        if (kind != SkyThing.Refill && rocket != null && rocket.Flying && !rocket.Crashed && rocket.MagnetRange > 0f && rocket.Seat != null)
        {
            Vector3 target = rocket.Seat.transform.position;
            if (Vector2.Distance(transform.position, target) < rocket.MagnetRange)
                transform.position = Vector3.MoveTowards(transform.position, target, 14f * Time.deltaTime);
        }

        Camera cam = Camera.main;
        if (cam != null && transform.position.y < cam.transform.position.y - 40f)
            Destroy(gameObject);
    }

    private bool taken;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<RocketPart>() != null)
            Collect();
    }

    // Touched by the rocket (from the trigger, or found by the rocket's sweep at high speed)
    public void Collect()
    {
        if (taken)
            return;

        // Counted only once, even if it touches two parts
        taken = true;
        GetComponent<Collider2D>().enabled = false;

        RocketeeGame game = RocketeeGame.Instance;
        Vector2 here = transform.position;
        if (kind == SkyThing.Refill)
        {
            if (game != null && game.Rocket != null)
            {
                game.Rocket.Refuel(RefillAmount);
                game.Effects.Burst(here, new Color(0.5f, 1f, 0.5f), 10);
            }
            FloatText.Show(here + Vector2.up * 0.8f, "+FUEL", new Color(0.5f, 1f, 0.55f), 0.6f, 1.2f);
            Sfx.PlayAt(Sfx.Has("fizz") ? "fizz" : "pickup", here, 0.8f);
            Destroy(gameObject);
            return;
        }

        int combo = 1;
        if (game != null)
        {
            // The Lucky Coins upgrade makes every coin worth more; the combo multiplies it
            int paid = game.Flight.AddCoin(Mathf.RoundToInt(value * game.Data.CoinMultiplier), out combo);
            Color color = kind == SkyThing.Gem ? new Color(0.5f, 0.95f, 1f) : new Color(1f, 0.85f, 0.2f);
            game.Effects.Burst(here, color, kind == SkyThing.Gem ? 12 : 6);
            string text = "+$" + paid + (combo > 1 ? "  x" + combo : "");
            FloatText.Show(here + Vector2.up * 0.7f, text, color, combo > 1 || kind == SkyThing.Gem ? 0.55f : 0.4f, 0.9f);
        }

        // Each coin in a combo sounds a little higher
        Sfx.PlayAt(kind == SkyThing.Gem && Sfx.Has("pickup") ? "pickup" : "coin", here, 1f, 1f + (combo - 1) * 0.08f);
        Destroy(gameObject);
    }
}
