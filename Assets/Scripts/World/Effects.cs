/*********************************************************************************************
 * COMPONENT OF: Rocketee Game (added by the game)
 * REQUIRED DEPENDENCIES: sprites "spray", "foam", "feather", "spark" (round dots are used if
 *                        they are missing)
 * DESCRIPTION: Little flying dots: the cola spray under the rocket, Mentos foam, nitrogen
 *              spray, rocket smoke, feathers, launch pad steam, zapper sparks and the bits that fly off when
 *              something breaks. The dots are reused instead of made new each time, so it
 *              stays fast.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.2
 * VERSION 1.1: Mentos foam and candy, nitrogen spray, feathers, steam, sparks.
 * VERSION 1.2: Rocket engine smoke (behind the rocket).
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;

public class Effects : MonoBehaviour
{
    public int maxDots = 600;

    private class Dot
    {
        public SpriteRenderer renderer;
        public Vector2 velocity;
        public float life;
        public float maxLife;
        public float size;
        public float gravity;
        public bool grows;
        public float spin;
        public Color color;
    }

    private readonly List<Dot> active = new List<Dot>();
    private readonly Stack<Dot> spare = new Stack<Dot>();
    private Sprite spraySprite;
    private Sprite plainSprite;
    private Sprite foamSprite;
    private Sprite featherSprite;
    private Sprite sparkSprite;
    private Transform holder;

    void Awake()
    {
        spraySprite = SpriteLib.Get("spray", new Color(0.75f, 0.55f, 0.35f), 8, 8);
        plainSprite = SpriteLib.Circle(8, Color.white);
        foamSprite = SpriteLib.Has("foam") ? SpriteLib.Get("foam", Color.white, 16, 16) : plainSprite;
        featherSprite = SpriteLib.Has("feather") ? SpriteLib.Get("feather", Color.white, 16, 16) : plainSprite;
        sparkSprite = SpriteLib.Has("spark") ? SpriteLib.Get("spark", Color.white, 8, 8) : plainSprite;
        holder = new GameObject("Effect Dots").transform;
    }

    // One drop of cola spray
    public void Spray(Vector2 position, Vector2 velocity)
    {
        Add(position, velocity, spraySprite, Color.white, Random.Range(0.35f, 0.6f), Random.Range(0.18f, 0.3f), 2f);
    }

    // Rocket engine smoke: grey puffs that grow (they fade fast in thin air)
    public void Smoke(Vector2 position, Vector2 velocity, float air)
    {
        if (Random.value > 0.35f + air * 0.65f)
            return;
        float grey = Random.Range(0.75f, 0.95f);
        Add(position + Random.insideUnitCircle * 0.2f, velocity + Random.insideUnitCircle * 1.5f, plainSprite, new Color(grey, grey, grey, 0.55f),
            Random.Range(0.4f, 0.6f) + air * 1.2f, Random.Range(0.35f, 0.6f), -0.4f * air, true, 0f, 3);
        // A few hot sparks right at the nozzle
        if (Random.value < 0.4f)
            Add(position, velocity * 1.4f + Random.insideUnitCircle, plainSprite, new Color(1f, 0.75f, 0.3f), Random.Range(0.1f, 0.2f), Random.Range(0.12f, 0.2f), 0f);
    }

    // A puff of bits flying out in all directions
    public void Burst(Vector2 position, Color color, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = Random.insideUnitCircle.normalized * Random.Range(2f, 6f);
            Add(position, velocity, plainSprite, color, Random.Range(0.4f, 0.8f), Random.Range(0.12f, 0.25f), 6f);
        }
    }

    // White Mentos foam bubbling out
    public void Foam(Vector2 position, Vector2 velocity, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 spread = Random.insideUnitCircle * 2f;
            Add(position + Random.insideUnitCircle * 0.15f, velocity + spread, foamSprite, Color.white, Random.Range(0.5f, 0.9f), Random.Range(0.25f, 0.45f), 3f);
        }
    }

    // A Mentos candy dropping into a bottle (carry = the rocket's speed, so it keeps up)
    public void DropCandy(Vector2 from, Vector2 to, Vector2 carry)
    {
        Add(from, (to - from) / 0.2f + carry, plainSprite, Color.white, 0.2f, 0.3f, 0f);
    }

    // Icy blue nitrogen spray
    public void Nitro(Vector2 position, Vector2 velocity)
    {
        Add(position, velocity + Random.insideUnitCircle * 1.5f, plainSprite, new Color(0.7f, 0.9f, 1f, 0.9f), Random.Range(0.25f, 0.45f), Random.Range(0.2f, 0.35f), 0f);
    }

    // Feathers floating down after a bird gets bumped
    public void Feathers(Vector2 position, Vector2 carry, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = carry + Random.insideUnitCircle * 3f;
            Add(position, velocity, featherSprite, Color.white, Random.Range(1f, 1.8f), Random.Range(0.3f, 0.45f), 1.5f, false, Random.Range(-360f, 360f));
        }
    }

    // White steam puffs that grow and rise (launch pad)
    public void Steam(Vector2 position, Vector2 velocity, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 spread = new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(-0.3f, 0.6f));
            Add(position + Random.insideUnitCircle * 0.2f, velocity + spread, plainSprite, new Color(0.95f, 0.95f, 0.95f, 0.75f),
                Random.Range(0.6f, 1.1f), Random.Range(0.5f, 0.9f), -1f, true);
        }
    }

    // Bright sparks (meteor zapper)
    public void Sparks(Vector2 position, Color color, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = Random.insideUnitCircle.normalized * Random.Range(3f, 8f);
            Add(position, velocity, sparkSprite, color, Random.Range(0.2f, 0.45f), Random.Range(0.15f, 0.3f), 0f);
        }
    }

    void Add(Vector2 position, Vector2 velocity, Sprite sprite, Color color, float life, float size, float gravity, bool grows = false, float spin = 0f, int order = 8)
    {
        if (active.Count >= maxDots)
            return;

        Dot dot = spare.Count > 0 ? spare.Pop() : NewDot();
        dot.renderer.gameObject.SetActive(true);
        dot.renderer.sprite = sprite;
        dot.renderer.sortingOrder = order;
        dot.renderer.transform.SetPositionAndRotation(position, Quaternion.identity);
        dot.velocity = velocity;
        dot.life = life;
        dot.maxLife = life;
        dot.size = size;
        dot.gravity = gravity;
        dot.grows = grows;
        dot.spin = spin;
        dot.color = color;
        active.Add(dot);
    }

    Dot NewDot()
    {
        GameObject go = new GameObject("Dot");
        go.transform.SetParent(holder, false);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = 8;
        return new Dot { renderer = renderer };
    }

    void Update()
    {
        float dt = Time.deltaTime;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Dot dot = active[i];
            dot.life -= dt;

            if (dot.life <= 0f)
            {
                dot.renderer.gameObject.SetActive(false);
                active.RemoveAt(i);
                spare.Push(dot);
                continue;
            }

            dot.velocity += Vector2.down * dot.gravity * dt;
            Transform t = dot.renderer.transform;
            t.position += (Vector3)(dot.velocity * dt);
            if (dot.spin != 0f)
                t.Rotate(0f, 0f, dot.spin * dt);

            float left = dot.life / dot.maxLife;
            float scale = dot.size * (dot.grows ? 1.6f - 0.6f * left : 0.5f + 0.5f * left);
            SpriteLib.Fit(dot.renderer, new Vector2(scale, scale));

            Color color = dot.color;
            color.a *= left;
            dot.renderer.color = color;
        }
    }
}
