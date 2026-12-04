/*********************************************************************************************
 * COMPONENT OF: Launch Pad (made by the game, or by Tools > Rocketee Man > Build Everything)
 * REQUIRED DEPENDENCIES: RocketeeGame, sprite "launch_pad", sound "hiss" (optional)
 * DESCRIPTION: The metal platform where you build your rocket. E = build mode,
 *              F = climb into the seat and fly. The build grid sits on top of the pad.
 *              When you take off, the pad's steam pistons throw the rocket up (a free head
 *              start). The player walks in front of the pad, so they can't get stuck on it.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.2
 * VERSION 1.1: 1.5 times bigger, so a 5 wide rocket fits on it.
 * VERSION 1.2: Steam launch (throws the rocket up), the player can't bump into it any more.
 *********************************************************************************************/
using UnityEngine;

public class LaunchPad : Interactable
{
    // The 96x16 pixel picture at 1.5 times size
    public const float Width = 4.5f;
    public const float Height = 0.75f;

    private Transform look;
    private float bounceTimer;
    private float steamTimer;

    // Middle of the top of the pad: the bottom middle of the build grid
    public Vector2 GridOrigin => (Vector2)transform.position + Vector2.up * Height;

    public override Vector2 InteractPoint => (Vector2)transform.position + Vector2.up * 0.9f;

    public override string Prompt
    {
        get
        {
            RocketeeGame game = RocketeeGame.Instance;
            if (game != null && game.Data.Placed(PartType.Seat) > 0)
                return "E: Build your rocket     F: Get in and fly!";
            return "E: Build your rocket";
        }
    }

    public override void Interact()
    {
        if (RocketeeGame.Instance != null)
            RocketeeGame.Instance.EnterBuild();
    }

    public override void AltInteract()
    {
        if (RocketeeGame.Instance != null)
            RocketeeGame.Instance.BoardRocket();
    }

    // Makes a launch pad standing on the ground at x
    public static LaunchPad Create(float x)
    {
        GameObject go = new GameObject("Launch Pad");
        go.transform.position = new Vector3(x, YardGround.TopAt(x), 0f);
        LaunchPad pad = go.AddComponent<LaunchPad>();
        pad.FixSize();
        return pad;
    }

    // Makes the picture and the solid box the right size (also fixes pads made before it got bigger)
    public void FixSize()
    {
        Sprite sprite = SpriteLib.Get("launch_pad", new Color(0.5f, 0.52f, 0.55f), 96, 16);

        Transform lookTransform = transform.Find("Look");
        SpriteRenderer renderer = lookTransform != null ? lookTransform.GetComponent<SpriteRenderer>() : null;
        if (renderer == null)
            renderer = SpriteLib.Show(transform, "Look", sprite, new Vector2(Width, Height), 2);
        SpriteLib.Fit(renderer, new Vector2(Width, Height));
        renderer.transform.localPosition = new Vector3(0f, Height * 0.5f, 0f);
        look = renderer.transform;

        // Solid for the rocket (it lands on it), but not for the player (see IgnorePlayer)
        BoxCollider2D solid = GetComponent<BoxCollider2D>();
        if (solid == null)
            solid = gameObject.AddComponent<BoxCollider2D>();
        solid.size = new Vector2(Width, Height);
        solid.offset = new Vector2(0f, Height * 0.5f);

        range = 2.8f;
    }

    // The player walks in front of the pad (no bumping into it or getting stuck under it)
    public void IgnorePlayer(YardPlayer player)
    {
        Collider2D solid = GetComponent<Collider2D>();
        if (player != null && player.Collider != null && solid != null)
            Physics2D.IgnoreCollision(solid, player.Collider, true);
    }

    // Take off: the pistons push the rocket up with a big puff of steam
    public void Launch()
    {
        bounceTimer = 0.35f;
        steamTimer = 0.6f;
        CameraRig.Shake(0.25f);
        Sfx.Play(Sfx.Get("hiss") != null ? "hiss" : "jump", 0.8f);

        RocketeeGame game = RocketeeGame.Instance;
        if (game != null)
        {
            game.Effects.Steam(transform.position + new Vector3(-Width * 0.4f, Height, 0f), new Vector2(-2f, 1f), 10);
            game.Effects.Steam(transform.position + new Vector3(Width * 0.4f, Height, 0f), new Vector2(2f, 1f), 10);
        }
    }

    private UnityEngine.Rendering.Universal.Light2D leftLight;
    private UnityEngine.Rendering.Universal.Light2D rightLight;

    void Start()
    {
        // Blinking red and green lights on the corners of the pad
        leftLight = Lighting.AddLight(transform, new Vector2(-Width * 0.45f, Height + 0.1f), new Color(1f, 0.25f, 0.2f), 2.2f, 1.2f);
        rightLight = Lighting.AddLight(transform, new Vector2(Width * 0.45f, Height + 0.1f), new Color(0.3f, 1f, 0.4f), 2.2f, 1.2f);
    }

    void Update()
    {
        if (leftLight != null)
            leftLight.intensity = Mathf.FloorToInt(Time.time * 1.5f) % 2 == 0 ? 1.4f : 0.3f;
        if (rightLight != null)
            rightLight.intensity = Mathf.FloorToInt(Time.time * 1.5f + 1f) % 2 == 0 ? 1.4f : 0.3f;

        if (look == null)
            return;

        // The pad squashes down and springs back
        if (bounceTimer > 0f)
        {
            bounceTimer -= Time.deltaTime;
            float squash = Mathf.Sin(Mathf.Clamp01(1f - bounceTimer / 0.35f) * Mathf.PI) * 0.35f;
            look.localPosition = new Vector3(0f, Height * 0.5f * (1f - squash), 0f);
            SpriteRenderer renderer = look.GetComponent<SpriteRenderer>();
            SpriteLib.Fit(renderer, new Vector2(Width * (1f + squash * 0.2f), Height * (1f - squash)));
        }

        // A little more steam while the rocket leaves
        if (steamTimer > 0f)
        {
            steamTimer -= Time.deltaTime;
            RocketeeGame game = RocketeeGame.Instance;
            if (game != null && Random.value < 0.5f)
                game.Effects.Steam(transform.position + new Vector3(Random.Range(-Width, Width) * 0.45f, Height * 0.5f, 0f), Vector2.up * 1.5f, 1);
        }
    }
}
