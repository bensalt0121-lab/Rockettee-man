/*********************************************************************************************
 * COMPONENT OF: meteors, fireballs and space junk (made by FlightDirector during a flight)
 * REQUIRED DEPENDENCIES: Rigidbody 2D (kinematic), Circle Collider 2D (trigger), RocketPart,
 *                        sprites meteor_small/med/big, fireball, debris
 * DESCRIPTION: Something dangerous flying around in the sky:
 *              - meteors fall slowly and spin (a big one hits twice as hard)
 *              - fireballs (near the Sun) fall faster and hit twice as hard
 *              - space junk (Moon to Mars and later) flies fast sideways and hits twice as hard
 *              If it touches the rocket it damages the part it hit and slows the rocket down a
 *              little (it does not throw the rocket around any more). A small meteor hit at high
 *              speed gets crushed: no slow down, but the part it hits takes more damage.
 *              The radar and the meteor zapper use the list of all of them (Meteor.All).
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.2
 * VERSION 1.1: Fireballs and space junk.
 * VERSION 1.2: No more bump (only a small slow down), crushing small meteors at high speed,
 *              the zapper can blow them up, list for the radar.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;

public enum HazardKind { Meteor, Fireball, Junk }

public class Meteor : MonoBehaviour
{
    // Every meteor, fireball and piece of junk in the sky right now
    public static readonly List<Meteor> All = new List<Meteor>();

    public int damage = 1;
    // 1 = small, 2 = medium, 3 = big
    public int size = 2;
    public HazardKind kind = HazardKind.Meteor;
    public string hitSound = "hit";
    public Color burstColor = new Color(0.55f, 0.45f, 0.35f);

    private Rigidbody2D body;
    private bool used;

    public bool Used => used;

    // A falling space rock: 1 = small, 2 = medium, 3 = big
    public static Meteor Spawn(Vector2 position, int size)
    {
        string spriteName = size == 1 ? "meteor_small" : size == 2 ? "meteor_med" : "meteor_big";
        int pixels = size == 1 ? 16 : size == 2 ? 32 : 64;
        float diameter = size == 1 ? 0.6f : size == 2 ? 1.1f : 2f;

        // Slow enough to see coming and steer around
        Vector2 velocity = new Vector2(Random.Range(-1f, 1f), Random.Range(-2f, -0.4f));
        Meteor meteor = Make(position, spriteName, pixels, diameter, velocity, size >= 3 ? 2 : 1, new Color(0.5f, 0.4f, 0.32f));
        meteor.size = size;
        meteor.body.angularVelocity = Random.Range(-90f, 90f);
        return meteor;
    }

    // A solar fireball: faster and hits twice as hard
    public static Meteor SpawnFireball(Vector2 position)
    {
        Vector2 velocity = new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(-4f, -2f));
        Meteor fireball = Make(position, "fireball", 32, 1.2f, velocity, 2, new Color(1f, 0.6f, 0.1f));
        fireball.kind = HazardKind.Fireball;
        fireball.burstColor = new Color(1f, 0.55f, 0.1f);
        fireball.hitSound = "explosion";
        return fireball;
    }

    // Space junk flying sideways (direction -1 = to the left, 1 = to the right)
    public static Meteor SpawnJunk(Vector2 position, float direction)
    {
        Vector2 velocity = new Vector2(direction * Random.Range(6f, 9f), Random.Range(-0.5f, 0.5f));
        Meteor junk = Make(position, "debris", 32, 1.1f, velocity, 2, new Color(0.6f, 0.62f, 0.66f));
        junk.kind = HazardKind.Junk;
        junk.body.angularVelocity = Random.Range(-200f, 200f);
        junk.burstColor = new Color(0.7f, 0.72f, 0.75f);
        junk.hitSound = Sfx.Get("metal_hit") != null ? "metal_hit" : "hit";
        return junk;
    }

    static Meteor Make(Vector2 position, string spriteName, int pixels, float diameter, Vector2 velocity, int damage, Color fallback)
    {
        GameObject go = new GameObject(spriteName);
        go.transform.position = position;
        SpriteLib.Show(go.transform, "Look", SpriteLib.Get(spriteName, fallback, pixels, pixels), Vector2.one * diameter, 7);

        // A trigger: it only tells us it touched the rocket, it does not push it
        CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
        circle.radius = diameter * 0.42f;
        circle.isTrigger = true;

        Meteor meteor = go.AddComponent<Meteor>();
        meteor.damage = damage;
        meteor.body = go.AddComponent<Rigidbody2D>();
        meteor.body.bodyType = RigidbodyType2D.Kinematic;
        meteor.body.linearVelocity = velocity;
        return meteor;
    }

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        RocketPart part = other.GetComponent<RocketPart>();
        if (part != null)
            HitRocket(part);
    }

    // Touched the rocket (from the trigger, or found by the rocket's sweep at high speed)
    public void HitRocket(RocketPart part)
    {
        if (part == null || used || part.Rocket == null || !part.Rocket.Flying || part.Rocket.Crashed)
            return;

        // Only hits one part, even if it touches two at the same time
        used = true;
        GetComponent<Collider2D>().enabled = false;

        RocketeeGame game = RocketeeGame.Instance;
        Rocket rocket = part.Rocket;
        float speed = rocket.Body.linearVelocity.magnitude;

        // Fast enough: small meteors get crushed. No slow down, but the part takes more damage.
        bool crushed = game != null && kind == HazardKind.Meteor && size == 1 && speed >= game.crushSpeed;
        if (crushed)
        {
            part.TakeHit(game.crushDamage);
            if (game.UI != null)
                game.UI.Say("CRUSHED IT!", 0.8f);
            Sfx.Play(Sfx.Get("crush") != null ? "crush" : "crate_break", 0.8f);
        }
        else
        {
            part.TakeHit(damage);
            if (game != null)
                rocket.SlowDown(game.hitSlowdown * (size >= 3 || damage >= 2 ? 1.6f : 1f));
            Sfx.Play(hitSound);
        }

        if (game != null)
            game.Effects.Burst(transform.position, burstColor, crushed ? 16 : 10);
        Destroy(gameObject);
    }

    // Blown up by the meteor zapper
    public void Zap()
    {
        if (used)
            return;
        used = true;
        GetComponent<Collider2D>().enabled = false;
        if (RocketeeGame.Instance != null)
            RocketeeGame.Instance.Effects.Burst(transform.position, burstColor, 14);
        Destroy(gameObject);
    }

    void Update()
    {
        // Cleans up things far away from the camera
        Camera cam = Camera.main;
        if (cam == null)
            return;
        Vector3 offset = transform.position - cam.transform.position;
        if (offset.y < -60f || Mathf.Abs(offset.x) > 80f)
            Destroy(gameObject);
    }
}
