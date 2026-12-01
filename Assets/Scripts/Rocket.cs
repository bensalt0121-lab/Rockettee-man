/*********************************************************************************************
 * COMPONENT OF: Rocket (made by the game)
 * REQUIRED DEPENDENCIES: Rigidbody 2D, RocketPart, RocketeeGame, LaunchPad, Stages,
 *                        Input System package
 * DESCRIPTION: The rocket you built on the grid. Every part gets its own collider and weight,
 *              so the rocket balances like a real object: put the colas on one side and it
 *              spins. In flight, hold Space to spray all colas that still have cola, A/D to
 *              tilt; let go of A/D and it straightens itself.
 *              - Crates next to a cola give it spare cola; tanks feed all colas when their
 *                own bottle is empty. Cola is measured in litres.
 *              - Fins and wings stop spinning, wings add lift, nose cones cut air drag.
 *              - SHIFT drops a Mentos into every cola: twice the push for a few seconds.
 *              - A Nitro Engine (with a nitrogen tank and a battery) makes every cola push
 *                1.7 times harder while you spray.
 *              - The bubble shield blocks hits and comes back; the coin magnet pulls coins.
 *              - No air on the way to Mars and the Sun: the pilot uses oxygen.
 *              - High up the air gets thin and gravity weaker. Each stage has its own gravity.
 *              - Near the Sun the rocket heats up and the cola boils away.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.3
 * VERSION 1.1: Easier: self-straightening, tilting feels the same for big and small rockets,
 *              wind sound.
 * VERSION 1.2: Crate fuel bonus, tanks, heat, coolers, bubble shield, coin magnet, wings,
 *              Mentos, stage gravity, steering upgrade, god mode and infinite cola (dev mode).
 * VERSION 1.3: Big parts, cola in litres, Mentos boost key with foam, nitrogen boost, oxygen,
 *              bubble shield with several bubbles, heat shield and ice box upgrades, meteors
 *              and coins are found even at very high speed.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Rocket : MonoBehaviour
{
    [Header("Flying")]
    // How fast A/D turns the rocket
    public float tiltPower = 4f;
    // How strongly it turns back upright when you let go of A/D (0 = not at all)
    public float selfRight = 5f;
    public float selfRightDamping = 4.5f;
    // Air drag: the rocket has a top speed
    public float airDrag = 0.4f;
    public float spinDrag = 2f;

    [Header("Space (parts of the way to the goal)")]
    // The air gets thinner between these parts of the way (0.15 = 15%)
    public float thinAirStart = 0.15f;
    public float thinAirEnd = 0.5f;
    // How much drag is left in thin air (0.5 = half)
    public float thinAirDrag = 0.5f;
    // Gravity gets weaker between these parts of the way
    public float spaceStart = 0.42f;
    public float spaceEnd = 0.85f;
    public float spaceGravity = 0.68f;

    [Header("Heat (stage 3)")]
    // Heat gained per second near the start and near the Sun (1 = cooked)
    public float heatLow = 0.04f;
    public float heatHigh = 0.12f;
    // Heat at which colas start to boil
    public float boilHeat = 0.4f;
    // Litres lost per second by every cola and tank at full heat (the Ice Box upgrade helps)
    public float boilRate = 0.25f;

    public Rigidbody2D Body { get; private set; }
    public readonly List<RocketPart> Parts = new List<RocketPart>();
    public RocketPart Seat { get; private set; }
    public bool Flying { get; private set; }
    public bool Crashed { get; private set; }
    public string CrashReason { get; private set; } = "";
    public bool Spraying { get; private set; }
    public float LaunchHeight { get; private set; }
    // 0 to 1 (stage 3 only)
    public float Heat { get; private set; }
    public float MagnetRange { get; private set; }

    // Bubble shield
    public int Bubbles { get; private set; }
    public int MaxBubbles { get; private set; }
    // Mentos
    public int MentosLeft { get; private set; }
    public bool MentosActive => mentosTimer > 0f;
    // Nitrogen boost
    public bool HasNitroEngine { get; private set; }
    public bool NitroActive { get; private set; }
    // Oxygen (Moon and Mars stages)
    public bool NeedsOxygen { get; private set; }

    // Middle of the rocket and how far its parts reach from there (for birds and the radar)
    public Vector2 Center => Body.worldCenterOfMass;
    public float Radius { get; private set; } = 1f;

    private SpriteRenderer pilot;
    private SpriteRenderer bubble;
    private AudioSource sprayLoop;
    private AudioSource windLoop;
    private AudioSource fireLoop;
    private AudioSource hissLoop;
    private float tiltInput;
    private bool sprayHeld;
    private bool mentosPressed;
    private float bubbleTimer;
    private float mentosTimer;
    private bool alarmPlayed;
    private bool oxygenWarned;
    private readonly RaycastHit2D[] castHits = new RaycastHit2D[24];
    private ContactFilter2D castFilter;

    public static Rocket Create()
    {
        GameObject go = new GameObject("Rocket");
        return go.AddComponent<Rocket>();
    }

    void Awake()
    {
        Body = gameObject.AddComponent<Rigidbody2D>();
        Body.bodyType = RigidbodyType2D.Kinematic;
        Body.useAutoMass = true;
        Body.interpolation = RigidbodyInterpolation2D.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        sprayLoop = MakeLoop("spray_loop");
        windLoop = MakeLoop("wind_loop");
        fireLoop = MakeLoop("fire_loop");
        hissLoop = MakeLoop("hiss");

        castFilter = new ContactFilter2D();
        castFilter.useTriggers = true;
        castFilter.SetLayerMask(Physics2D.AllLayers);
    }

    AudioSource MakeLoop(string clip)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = Sfx.Get(clip);
        source.loop = true;
        source.playOnAwake = false;
        source.volume = 0f;
        return source;
    }

    static RocketeeGame Game => RocketeeGame.Instance;

    // ---------- Building ----------

    // Puts the rocket back on the launch pad, standing up, not moving
    public void PlaceOnPad(LaunchPad pad)
    {
        Flying = false;
        Crashed = false;
        CrashReason = "";
        Spraying = false;
        NitroActive = false;
        mentosTimer = 0f;
        Heat = 0f;
        Body.bodyType = RigidbodyType2D.Kinematic;
        Body.linearVelocity = Vector2.zero;
        Body.angularVelocity = 0f;
        // Moves the physics body too, so smoothing can't put it back where it was
        Body.position = pad.GridOrigin;
        Body.rotation = 0f;
        transform.SetPositionAndRotation(pad.GridOrigin, Quaternion.identity);
        StopSounds();
    }

    // Makes the parts again from the saved layout.
    // flyingOnly = true leaves out parts that do not touch the seat.
    public void Rebuild(GameSave save, bool flyingOnly)
    {
        foreach (RocketPart part in Parts)
        {
            if (part == null)
                continue;
            // Turned off right away so its collider and weight are gone this frame
            part.gameObject.SetActive(false);
            Destroy(part.gameObject);
        }
        Parts.Clear();
        Seat = null;
        pilot = null;
        if (bubble != null)
            Destroy(bubble.gameObject);
        bubble = null;

        HashSet<Vector2Int> connected = ConnectedCells(save.layout);
        float seatX = SeatCenterX(save);

        foreach (PlacedPart placed in save.layout)
        {
            Vector2Int cell = new Vector2Int(placed.x, placed.y);
            bool loose = !connected.Contains(cell);
            if (loose && flyingOnly)
                continue;

            RocketPart part = MakePart(PartCatalog.Get(placed.type), cell, save, seatX);
            part.SetLoose(loose);
            Parts.Add(part);

            if (placed.type == PartType.Seat)
                Seat = part;
        }

        if (Seat != null)
        {
            // Small enough that the pilot's head stays inside the seat's square
            pilot = SpriteLib.Show(Seat.transform, "Pilot", Settings.PlayerSprite("sit"), new Vector2(0.75f, 1.125f), 7);
            pilot.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            pilot.color = Settings.PlayerColor;
            pilot.enabled = false;
        }

        LinkNeighbors(save, !flyingOnly);
        SetUpGadgets(save);
        IgnorePlayer();
    }

    RocketPart MakePart(PartInfo info, Vector2Int cell, GameSave save, float seatX)
    {
        GameObject go = new GameObject("Part - " + info.name + " " + cell.x + "," + cell.y);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = PartCenter(info, cell);

        Vector2 size = new Vector2(info.width, info.height);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = size - new Vector2(0.04f, 0.04f);
        // With Use Auto Mass, the rocket's weight comes from the parts (big parts spread
        // their weight over all their cells)
        box.density = info.mass / (info.width * info.height);

        SpriteRenderer look = SpriteLib.Show(go.transform, "Look", SpriteLib.Get(info.sprite, info.color, 32 * info.width, 32 * info.height), size, 5);

        // Fins and wings on the right side face the other way
        bool wingLike = info.type == PartType.Fin || info.type == PartType.Wing || info.type == PartType.BigWing;
        if (wingLike && go.transform.localPosition.x > seatX + 0.01f)
            look.flipX = true;

        RocketPart part = go.AddComponent<RocketPart>();
        part.Setup(this, info, cell, look, save);
        return part;
    }

    // Middle of a part whose bottom-left cell is "cell"
    public static Vector2 PartCenter(PartInfo info, Vector2Int cell)
    {
        return CellToLocal(cell) + new Vector2((info.width - 1) * 0.5f, (info.height - 1) * 0.5f);
    }

    // Crates give spare cola to the colas they touch (left, right or top). In the yard and
    // build mode a green + shows each crate bonus.
    void LinkNeighbors(GameSave save, bool showBadges)
    {
        Dictionary<Vector2Int, RocketPart> byCell = new Dictionary<Vector2Int, RocketPart>();
        foreach (RocketPart part in Parts)
        {
            for (int dx = 0; dx < part.Info.width; dx++)
            {
                for (int dy = 0; dy < part.Info.height; dy++)
                    byCell[part.Cell + new Vector2Int(dx, dy)] = part;
            }
        }

        Sprite plus = showBadges ? SpriteLib.Plus(new Color(0.3f, 1f, 0.35f)) : null;

        foreach (RocketPart part in Parts)
        {
            if (!part.IsCola)
                continue;

            int badges = 0;
            HashSet<RocketPart> crates = new HashSet<RocketPart>();
            foreach (Vector2Int side in SidesAndTop(part.Info, part.Cell))
            {
                if (byCell.TryGetValue(side, out RocketPart neighbor) && neighbor.Info.fuelBonus > 0f)
                    crates.Add(neighbor);
            }

            foreach (RocketPart crate in crates)
            {
                part.AddFuel(crate.Info.fuelBonus * save.FuelMultiplier);
                if (plus != null && badges < 3)
                {
                    SpriteRenderer badge = SpriteLib.Show(part.transform, "Crate Bonus", plus, Vector2.one * 0.3f, 6);
                    badge.transform.localPosition = new Vector3(part.Info.width * 0.5f - 0.18f - badges * 0.3f, part.Info.height * 0.5f - 0.18f, 0f);
                    badges++;
                }
            }
        }
    }

    // Cells just left, right and above a part
    public static IEnumerable<Vector2Int> SidesAndTop(PartInfo info, Vector2Int cell)
    {
        for (int dy = 0; dy < info.height; dy++)
        {
            yield return new Vector2Int(cell.x - 1, cell.y + dy);
            yield return new Vector2Int(cell.x + info.width, cell.y + dy);
        }
        for (int dx = 0; dx < info.width; dx++)
            yield return new Vector2Int(cell.x + dx, cell.y + info.height);
    }

    // Bubble shield, coin magnet, nitro engine, how big the rocket is
    void SetUpGadgets(GameSave save)
    {
        MagnetRange = 0f;
        HasNitroEngine = false;
        foreach (RocketPart part in Parts)
        {
            // Every extra magnet reaches a bit farther
            if (part.Info.magnetRange > 0f)
                MagnetRange = MagnetRange <= 0f ? part.Info.magnetRange : MagnetRange + 2f;
            HasNitroEngine |= part.Info.nitroBoost > 0f;
        }

        MaxBubbles = save.Bubbles;
        Bubbles = MaxBubbles;
        bubbleTimer = 0f;

        Bounds bounds = PartBounds();
        Radius = Mathf.Max(0.6f, Mathf.Max(bounds.extents.x, bounds.extents.y));

        if (MaxBubbles > 0)
        {
            float size = Mathf.Max(bounds.size.x, bounds.size.y) + 1.2f;
            bubble = SpriteLib.Show(transform, "Bubble Shield", SpriteLib.Circle(64, Color.white), Vector2.one * size, 9);
            bubble.transform.position = bounds.center;
            bubble.enabled = false;
            UpdateBubbleLook();
        }
    }

    void UpdateBubbleLook()
    {
        if (bubble == null)
            return;
        bubble.enabled = Flying && !Crashed && Bubbles > 0;
        // More bubbles = a thicker, brighter shield
        bubble.color = new Color(0.55f, 0.9f, 1f, 0.14f + 0.08f * Bubbles);
    }

    Bounds PartBounds()
    {
        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        bool first = true;
        foreach (RocketPart part in Parts)
        {
            Bounds partBounds = new Bounds(part.transform.position, new Vector3(part.Info.width, part.Info.height, 1f));
            if (first)
                bounds = partBounds;
            else
                bounds.Encapsulate(partBounds);
            first = false;
        }
        return bounds;
    }

    // Middle of the seat, left to right (fins and wings right of it are mirrored)
    static float SeatCenterX(GameSave save)
    {
        foreach (PlacedPart placed in save.layout)
        {
            if (placed.type == PartType.Seat)
                return placed.x;
        }
        return 0f;
    }

    // Grid cell (x = left/right from the middle, y = rows up from the pad) to rocket position
    public static Vector2 CellToLocal(Vector2Int cell)
    {
        return new Vector2(cell.x, cell.y + 0.5f);
    }

    // Every cell (of every part) that is joined to the seat through touching parts
    public static HashSet<Vector2Int> ConnectedCells(List<PlacedPart> layout)
    {
        HashSet<Vector2Int> filled = new HashSet<Vector2Int>();
        Vector2Int? seat = null;

        foreach (PlacedPart placed in layout)
        {
            foreach (Vector2Int cell in GameSave.Cells(placed))
                filled.Add(cell);
            if (placed.type == PartType.Seat)
                seat = new Vector2Int(placed.x, placed.y);
        }

        HashSet<Vector2Int> connected = new HashSet<Vector2Int>();
        if (seat == null)
            return connected;

        Queue<Vector2Int> toVisit = new Queue<Vector2Int>();
        toVisit.Enqueue(seat.Value);
        connected.Add(seat.Value);

        Vector2Int[] sides = { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
        while (toVisit.Count > 0)
        {
            Vector2Int cell = toVisit.Dequeue();
            foreach (Vector2Int side in sides)
            {
                Vector2Int next = cell + side;
                if (filled.Contains(next) && connected.Add(next))
                    toVisit.Enqueue(next);
            }
        }
        return connected;
    }

    // The player walks through the rocket in the yard instead of bumping into it
    void IgnorePlayer()
    {
        if (Game == null || Game.Player == null || Game.Player.Collider == null)
            return;

        foreach (RocketPart part in Parts)
        {
            Collider2D collider = part.GetComponent<Collider2D>();
            if (collider != null)
                Physics2D.IgnoreCollision(collider, Game.Player.Collider, true);
        }
    }

    // ---------- Flying ----------

    // Why the rocket can't fly yet, or null if it can
    public static string ProblemWith(GameSave save)
    {
        if (save.Placed(PartType.Seat) == 0)
            return "Your rocket needs a seat! Press E at the launch pad to build.";

        HashSet<Vector2Int> connected = ConnectedCells(save.layout);
        foreach (PlacedPart placed in save.layout)
        {
            if (PartCatalog.Get(placed.type).IsEngine && connected.Contains(new Vector2Int(placed.x, placed.y)))
                return null;
        }
        return "Your rocket needs a cola touching the seat to fly!";
    }

    public void Launch(GameSave save, float kick)
    {
        Rebuild(save, true);
        LaunchHeight = transform.position.y;
        CameraRig.Shake(0.15f);
        Flying = true;
        Crashed = false;
        CrashReason = "";
        Heat = 0f;
        alarmPlayed = false;
        oxygenWarned = false;
        mentosTimer = 0f;
        MentosLeft = save.MentosPerFlight;
        NeedsOxygen = save.Stage.needsOxygen;
        Body.bodyType = RigidbodyType2D.Dynamic;
        // The launch pad throws the rocket up
        Body.linearVelocity = Vector2.up * kick;
        Body.angularVelocity = 0f;
        UpdateAir();

        if (pilot != null)
            pilot.enabled = true;
        UpdateBubbleLook();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        bool control = Flying && !Crashed && keyboard != null && Game != null && Game.State == GameState.Flight && !Game.Paused;

        sprayHeld = control && keyboard.spaceKey.isPressed;
        tiltInput = 0f;
        if (control)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                tiltInput += 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                tiltInput -= 1f;
            if (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame)
                mentosPressed = true;
        }

        if (mentosPressed)
        {
            mentosPressed = false;
            UseMentos();
        }

        // Bubbles coming back, one at a time
        if (Flying && !Crashed && Bubbles < MaxBubbles)
        {
            bubbleTimer -= Time.deltaTime;
            if (bubbleTimer <= 0f)
            {
                Bubbles++;
                bubbleTimer = Game != null ? Game.Data.BubbleRecharge : 8f;
                UpdateBubbleLook();
                Sfx.Play("pickup", 0.6f);
            }
        }

        if (mentosTimer > 0f)
            mentosTimer -= Time.deltaTime;

        UpdateSounds();
    }

    // Drops a Mentos into every cola: foam everywhere and twice the push for a few seconds
    void UseMentos()
    {
        if (MentosLeft <= 0)
        {
            if (Game != null && Game.Data.MentosPerFlight == 0)
                Game.UI.Say("Buy Mentos in the shop to use SHIFT!", 2f);
            else
                Sfx.Play("error", 0.6f);
            return;
        }
        if (MentosActive)
            return;

        MentosLeft--;
        mentosTimer = PartCatalog.MentosTime;
        CameraRig.Shake(0.35f);
        Sfx.Play(Sfx.Get("fizz") != null ? "fizz" : "launch");
        if (Game != null)
        {
            Game.UI.Say("MENTOS! x" + PartCatalog.MentosPush + " push!", 1.5f);
            foreach (RocketPart part in Parts)
            {
                if (part == null || !part.IsCola)
                    continue;
                // A candy drops into the bottle and the foam bursts out of the top
                Vector2 top = part.transform.TransformPoint(new Vector3(0f, part.Info.height * 0.5f, 0f));
                Vector2 carry = Body.linearVelocity;
                Game.Effects.DropCandy(top + (Vector2)transform.up * 1.2f, top, carry);
                Game.Effects.Foam(top, (Vector2)transform.up * 3f + carry, 8 * part.Info.width);
            }
        }
    }

    void UpdateSounds()
    {
        float sound = Settings.SoundVolume;
        SetLoop(sprayLoop, Spraying && Flying ? 0.6f * sound : 0f, 10f);
        // Wind gets louder the faster you go
        SetLoop(windLoop, Flying ? Mathf.Clamp01(Body.linearVelocity.magnitude / 35f) * sound : 0f, 0.8f);
        // Fire crackles louder the hotter it gets
        SetLoop(fireLoop, Flying && !Crashed ? Heat * 0.8f * sound : 0f, 1f);
        // Nitrogen hisses
        SetLoop(hissLoop, NitroActive && Flying ? 0.5f * sound : 0f, 6f);
    }

    static void SetLoop(AudioSource source, float target, float speed)
    {
        source.volume = Mathf.MoveTowards(source.volume, target, Time.deltaTime * speed);
        if (source.volume > 0.01f && !source.isPlaying && source.clip != null)
            source.Play();
        else if (source.volume <= 0.01f && source.isPlaying)
            source.Stop();
    }

    void StopSounds()
    {
        foreach (AudioSource source in new[] { sprayLoop, windLoop, fireLoop, hissLoop })
        {
            source.volume = 0f;
            if (source.isPlaying)
                source.Stop();
        }
    }

    void FixedUpdate()
    {
        if (!Flying)
            return;

        UpdateAir();
        Spraying = false;
        NitroActive = false;

        if (Crashed)
            return;

        if (sprayHeld)
            Spray();

        // Only during the flight itself (not while the rocket falls back on the results screen)
        if (Game != null && Game.State == GameState.Flight)
        {
            UpdateHeat();
            UpdateOxygen();
            CatchFastThings();
        }

        // A/D turns the rocket. With no A/D it slowly turns back upright on its own.
        // Times the rocket's inertia, so big and small rockets turn at the same speed.
        float steering = Game != null ? Game.Data.SteeringMultiplier : 1f;
        float angle = Mathf.DeltaAngle(0f, Body.rotation) * Mathf.Deg2Rad;
        float spin = Body.angularVelocity * Mathf.Deg2Rad;
        float turn = tiltInput != 0f ? tiltInput * tiltPower * steering : -angle * selfRight - spin * selfRightDamping;
        Body.AddTorque(turn * Body.inertia);
    }

    void Spray()
    {
        float push = Game != null ? Game.Data.ThrustMultiplier : 1f;
        bool infinite = Game != null && Game.InfiniteCola;
        Effects effects = Game != null ? Game.Effects : null;
        float dt = Time.fixedDeltaTime;

        bool mentos = MentosActive;
        bool nitro = HasNitroEngine && Has(p => p.Info.nitrogen > 0f) && Has(p => p.Info.power > 0f);
        if (mentos)
            push *= PartCatalog.MentosPush;
        float burn = mentos ? PartCatalog.MentosBurn : 1f;

        float nitroBoost = 1f;
        RocketPart nitroEngine = null;
        if (nitro)
        {
            foreach (RocketPart part in Parts)
            {
                if (part != null && part.Info.nitroBoost > 0f)
                {
                    nitroEngine = part;
                    nitroBoost = part.Info.nitroBoost;
                }
            }
        }

        foreach (RocketPart part in Parts)
        {
            if (part == null || !part.IsCola)
                continue;

            // Its own bottle first, then spare cola from a tank
            float need = part.Info.burn * burn * dt;
            if (part.Fuel > 0f)
            {
                if (!infinite)
                    part.Fuel = Mathf.Max(0f, part.Fuel - need);
            }
            else if (!DrinkFromTank(need, infinite))
            {
                continue;
            }

            Spraying = true;
            Body.AddForceAtPosition((Vector2)transform.up * part.Info.thrust * push * (nitro ? nitroBoost : 1f), part.Nozzle);

            if (effects != null)
            {
                // Big engines spray more
                int drops = part.Info.width;
                for (int i = 0; i < drops; i++)
                {
                    Vector2 spot = part.Nozzle + (Vector2)transform.right * Random.Range(-0.3f, 0.3f) * part.Info.width;
                    Vector2 spray = -(Vector2)transform.up * Random.Range(5f, 8f) * (mentos ? 1.4f : 1f) + Random.insideUnitCircle * 1.2f;
                    effects.Spray(spot, spray + Body.linearVelocity * 0.5f);
                    if (mentos)
                        effects.Foam(spot, spray * 0.8f + Body.linearVelocity * 0.5f, 1);
                }
            }
        }

        // The nitrogen and electricity are used while it boosts
        if (nitro && Spraying)
        {
            NitroActive = true;
            if (!infinite)
            {
                Drain(p => p.Info.nitrogen > 0f, dt);
                Drain(p => p.Info.power > 0f, dt);
            }
            if (effects != null && nitroEngine != null)
                effects.Nitro(nitroEngine.Nozzle, -(Vector2)transform.up * Random.Range(7f, 10f) + Body.linearVelocity * 0.5f);
        }
    }

    bool Has(System.Predicate<RocketPart> match)
    {
        foreach (RocketPart part in Parts)
        {
            if (part != null && match(part) && part.Fuel > 0f)
                return true;
        }
        return false;
    }

    // Uses up "amount" from the first matching part that still has some
    bool Drain(System.Predicate<RocketPart> match, float amount)
    {
        foreach (RocketPart part in Parts)
        {
            if (part == null || !match(part) || part.Fuel <= 0f)
                continue;
            part.Fuel = Mathf.Max(0f, part.Fuel - amount);
            return true;
        }
        return false;
    }

    bool DrinkFromTank(float litres, bool infinite)
    {
        if (infinite)
            return Has(p => p.IsTank);
        return Drain(p => p.IsTank, litres);
    }

    // Near the Sun: heat goes up, colas boil, and at full heat you are cooked
    void UpdateHeat()
    {
        StageInfo stage = Game != null ? Game.Data.Stage : null;
        if (stage == null || !stage.heat)
            return;

        float shieldCut = Mathf.Min(0.85f, Game.Data.HeatCut);
        float dt = Time.fixedDeltaTime;
        float progress = Mathf.Clamp01(Height / stage.goalHeight);
        Heat = Mathf.Min(1f, Heat + Mathf.Lerp(heatLow, heatHigh, progress) * (1f - shieldCut) * dt);

        if (Heat >= 0.75f && !alarmPlayed)
        {
            alarmPlayed = true;
            Sfx.Play("alarm");
            Game.UI.Say("TOO HOT! Buy the Heat Shield and Ice Box upgrades!", 2.5f);
        }

        // Colas and tanks boil away (the Ice Box keeps them cold)
        float boilLeft = 1f - Game.Data.BoilCut;
        if (Heat > boilHeat && boilLeft > 0f && !Game.InfiniteCola)
        {
            float boil = boilRate * boilLeft * Mathf.InverseLerp(boilHeat, 1f, Heat) * dt;
            foreach (RocketPart part in Parts)
            {
                if (part == null || !part.Info.HoldsCola || part.Fuel <= 0f)
                    continue;
                part.Fuel = Mathf.Max(0f, part.Fuel - boil);
                if (Random.value < 0.05f)
                    Game.Effects.Spray(part.transform.position + Vector3.up * 0.4f, new Vector2(Random.Range(-0.5f, 0.5f), 2f));
            }
        }

        if (Heat >= 1f && !Game.GodMode)
            Crash("You got too hot near the Sun!");
    }

    // No air on the way to Mars and the Sun: the pilot breathes from the oxygen tanks first,
    // then the little bottle in the seat
    void UpdateOxygen()
    {
        if (!NeedsOxygen || Game == null || Game.GodMode)
            return;

        float dt = Time.fixedDeltaTime;
        if (!Drain(p => p.Info.oxygen > 0f, dt))
            Drain(p => p.Info.type == PartType.Seat, dt);

        float left = Oxygen;
        if (left <= 5f && !oxygenWarned)
        {
            oxygenWarned = true;
            Sfx.Play("alarm", 0.8f);
            Game.UI.Say("LOW OXYGEN! Add Oxygen Tanks to your rocket!", 2.5f);
        }
        if (left <= 0f)
            Crash("You ran out of oxygen!");
    }

    // Seconds of air left (seat and oxygen tanks)
    public float Oxygen
    {
        get
        {
            float left = 0f;
            foreach (RocketPart part in Parts)
            {
                if (part != null && (part.Info.oxygen > 0f || part.Info.type == PartType.Seat))
                    left += part.Fuel;
            }
            return left;
        }
    }

    public float MaxOxygen
    {
        get
        {
            float max = 0f;
            foreach (RocketPart part in Parts)
            {
                if (part != null && (part.Info.oxygen > 0f || part.Info.type == PartType.Seat))
                    max += part.MaxFuel;
            }
            return max;
        }
    }

    // 0 to 1: nitrogen boost left (the nitrogen or the electricity, whichever runs out first)
    public float NitroFraction
    {
        get
        {
            float n = 0f, nMax = 0f, p = 0f, pMax = 0f;
            foreach (RocketPart part in Parts)
            {
                if (part == null)
                    continue;
                if (part.Info.nitrogen > 0f) { n += part.Fuel; nMax += part.MaxFuel; }
                if (part.Info.power > 0f) { p += part.Fuel; pMax += part.MaxFuel; }
            }
            if (nMax <= 0f || pMax <= 0f)
                return 0f;
            return Mathf.Min(n / nMax, p / pMax);
        }
    }

    // Very fast rockets can jump over a meteor or coin between two physics steps. This sweeps
    // the rocket's shape along the way it moved and catches everything it passed through.
    void CatchFastThings()
    {
        Vector2 velocity = Body.linearVelocity;
        float distance = velocity.magnitude * Time.fixedDeltaTime;
        if (distance < 0.3f)
            return;

        int count = Body.Cast(velocity.normalized, castFilter, castHits, distance);
        for (int i = 0; i < count; i++)
        {
            Collider2D other = castHits[i].collider;
            if (other == null)
                continue;

            Meteor meteor = other.GetComponent<Meteor>();
            if (meteor != null)
            {
                meteor.HitRocket(ClosestPart(castHits[i].point));
                continue;
            }
            SkyCoin coin = other.GetComponent<SkyCoin>();
            if (coin != null)
                coin.Collect();
        }
    }

    public RocketPart ClosestPart(Vector2 point)
    {
        RocketPart best = null;
        float bestDistance = float.MaxValue;
        foreach (RocketPart part in Parts)
        {
            if (part == null)
                continue;
            float distance = ((Vector2)part.transform.position - point).sqrMagnitude;
            if (distance < bestDistance)
            {
                best = part;
                bestDistance = distance;
            }
        }
        return best;
    }

    // A meteor slows the rocket down a little (it does not throw it around)
    public void SlowDown(float amount)
    {
        if (!Flying || Crashed)
            return;
        Body.linearVelocity *= 1f - Mathf.Clamp01(amount);
        Body.angularVelocity += Random.Range(-40f, 40f) * amount * 4f;
    }

    // Thinner air and weaker gravity the higher you go (measured as part of the way to the
    // goal, so it works the same in every stage). Fins, wings and the nose cone help.
    void UpdateAir()
    {
        StageInfo stage = Game != null ? Game.Data.Stage : Stages.Get(0);
        float way = Height / stage.goalHeight;
        float thinAir = Mathf.Lerp(1f, thinAirDrag, Mathf.InverseLerp(thinAirStart, thinAirEnd, way));
        float space = Mathf.InverseLerp(spaceStart, spaceEnd, way);

        float dragCut = 0f;
        float stability = 0f;
        float lift = 0f;
        foreach (RocketPart part in Parts)
        {
            if (part == null)
                continue;
            dragCut = Mathf.Max(dragCut, part.Info.dragCut);
            stability += part.Info.stability;
            lift += part.Info.lift;
        }

        Body.gravityScale = stage.gravity * Mathf.Lerp(1f, spaceGravity, space) * (1f - Mathf.Min(0.3f, lift));
        Body.linearDamping = airDrag * stage.air * (1f - dragCut) * thinAir;
        Body.angularDamping = spinDrag + stability;
    }

    // Height above where the rocket started, in units (meters)
    public float Height => Mathf.Max(0f, transform.position.y - LaunchHeight);

    public bool HasFuel
    {
        get
        {
            bool hasColaEngine = false;
            bool tankLeft = false;
            foreach (RocketPart part in Parts)
            {
                if (part == null)
                    continue;
                if (part.HasFuel)
                    return true;
                hasColaEngine |= part.IsCola;
                tankLeft |= part.IsTank && part.Fuel > 0f;
            }
            return hasColaEngine && tankLeft;
        }
    }

    // 0 to 1, for the cola meter (bottles and tanks together)
    public float FuelFraction
    {
        get
        {
            float left = 0f;
            float max = 0f;
            foreach (RocketPart part in Parts)
            {
                if (part == null || !part.Info.HoldsCola)
                    continue;
                left += part.Fuel;
                max += part.MaxFuel;
            }
            return max > 0f ? left / max : 0f;
        }
    }

    // Litres of cola left (bottles and tanks together)
    public float FuelLitres
    {
        get
        {
            float left = 0f;
            foreach (RocketPart part in Parts)
            {
                if (part != null && part.Info.HoldsCola)
                    left += part.Fuel;
            }
            return left;
        }
    }

    // Blocks a hit if a bubble is up
    public bool TryBlockHit(Vector3 where)
    {
        if (Game != null && Game.GodMode)
            return true;
        if (Bubbles <= 0 || !Flying)
            return false;

        if (Bubbles == MaxBubbles)
            bubbleTimer = Game != null ? Game.Data.BubbleRecharge : 8f;
        Bubbles--;
        UpdateBubbleLook();
        Sfx.Play("hit", 0.5f);
        if (Game != null)
            Game.Effects.Burst(where, new Color(0.55f, 0.9f, 1f), 12);
        return true;
    }

    // Stops the rocket where it is (you reached the goal)
    public void Stop()
    {
        Flying = false;
        Spraying = false;
        NitroActive = false;
        Body.bodyType = RigidbodyType2D.Kinematic;
        Body.linearVelocity = Vector2.zero;
        Body.angularVelocity = 0f;
        StopSounds();
        UpdateBubbleLook();
    }

    // A part was destroyed
    public void LosePart(RocketPart part)
    {
        Parts.Remove(part);
        if (part.Info.nitroBoost > 0f)
            HasNitroEngine = false;
        // Turned off right away so it can't be hit again this frame
        part.gameObject.SetActive(false);
        Destroy(part.gameObject);
    }

    // The pilot flies out and the rocket stops spraying
    public void Crash(string reason)
    {
        if (Crashed)
            return;

        Crashed = true;
        CrashReason = reason;
        Spraying = false;
        NitroActive = false;
        CameraRig.Shake(0.6f);
        Sfx.Play("explosion");
        Sfx.Play("fall", 0.8f);

        if (Game != null && Seat != null)
            Game.Effects.Burst(Seat.transform.position, new Color(1f, 0.6f, 0.2f), 24);
        UpdateBubbleLook();

        if (pilot != null)
        {
            pilot.enabled = false;
            ThrowPilot(pilot.transform.position);
        }
    }

    // A little pilot that tumbles away after a crash
    void ThrowPilot(Vector3 position)
    {
        GameObject go = new GameObject("Falling Pilot");
        go.transform.position = position;
        SpriteRenderer look = SpriteLib.Show(go.transform, "Look", Settings.PlayerSprite("jump"), new Vector2(1f, 1.5f), 9);
        look.color = Settings.PlayerColor;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.linearVelocity = Body.linearVelocity + new Vector2(Random.Range(-3f, 3f), 7f);
        body.angularVelocity = Random.Range(-400f, 400f);
        Destroy(go, 5f);
    }
}
