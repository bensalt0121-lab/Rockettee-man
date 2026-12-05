/*********************************************************************************************
 * COMPONENT OF: Rocket (made by the game)
 * REQUIRED DEPENDENCIES: Rigidbody 2D, RocketPart, RocketeeGame, LaunchPad, World,
 *                        Input System package
 * DESCRIPTION: The rocket you built on the grid, flying with simple real-world physics:
 *              - Weight: every part weighs something and so does the fuel inside, so a full
 *                rocket starts slow and gets faster as it burns its fuel.
 *              - Push: every engine pushes along the rocket from its nozzle (put engines on one
 *                side and it spins). Engines use their own bottle first, then the tanks piped
 *                to them.
 *              - Gravity always pulls down, a bit weaker the higher you are.
 *              - Air drag grows with speed squared and with how wide the rocket is to the air
 *                (flying sideways is slow!). The air gets thinner higher up. Nose cones cut it.
 *              - Fins and wings turn the rocket into the wind like an arrow.
 *              Space: hold to spray, A/D tilt, SHIFT Mentos. Above 4,000 m the pilot needs
 *              oxygen; near the Sun it gets hot. Bubble shield, nitro boost, coin magnet.
 *              P: autopilot (after the research). It fires the engines, keeps the nose up and
 *              steers around the meteors it can see (farther with a radar).
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.1
 * VERSION 2.1: Autopilot.
 * VERSION 2.0: Real-world style physics (weight with fuel, gravity by height, air drag),
 *              pipes from tanks to engines, flames and engine lights.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Rocket : MonoBehaviour
{
    [Header("Steering")]
    public float tiltPower = 3f;
    // How strongly it turns back upright when you let go of A/D
    public float selfRight = 3f;
    public float selfRightDamping = 3.5f;
    // How strongly fins turn the rocket into the wind
    public float weathervane = 0.0015f;
    public float spinDrag = 1.5f;

    [Header("Autopilot")]
    // How far it turns to get out of the way of a meteor (degrees)
    public float dodgeAngle = 28f;
    // How far it looks for meteors without a radar (meters)
    public float autopilotSight = 45f;

    [Header("Heat (near the Sun)")]
    public float heatLow = 0.01f;
    public float heatHigh = 0.08f;
    public float boilHeat = 0.4f;
    // Litres lost per second by every engine and tank at full heat
    public float boilRate = 0.3f;

    public Rigidbody2D Body { get; private set; }
    public readonly List<RocketPart> Parts = new List<RocketPart>();
    public RocketPart Seat { get; private set; }
    public bool Flying { get; private set; }
    public bool Crashed { get; private set; }
    public string CrashReason { get; private set; } = "";
    public bool Spraying { get; private set; }
    public float LaunchHeight { get; private set; }
    public float Heat { get; private set; }
    public float MagnetRange { get; private set; }

    public int Bubbles { get; private set; }
    public int MaxBubbles { get; private set; }
    public int MentosLeft { get; private set; }
    public bool MentosActive => mentosTimer > 0f;
    public bool HasNitroEngine { get; private set; }
    public bool NitroActive { get; private set; }
    // The autopilot stays on from flight to flight until you press P again
    public bool Autopilot { get; private set; }
    // -1 = dodging to the right, 1 = to the left, 0 = flying straight up
    public int AutopilotDodge { get; private set; }

    // For the HUD and the dev info
    public float Mass { get; private set; }
    public float ThrustNow { get; private set; }
    public float DragNow { get; private set; }
    public float GravityNow { get; private set; }
    // Size in grid cells (wide rockets have more air drag)
    public int CellsWide { get; private set; } = 1;
    public int CellsTall { get; private set; } = 1;

    public Vector2 Center => Body.worldCenterOfMass;
    // Where the rocket is drawn (smoothed), for the camera so it does not shake
    public Vector2 DrawnCenter => transform.TransformPoint(Body.centerOfMass);
    public float Radius { get; private set; } = 1f;

    private SpriteRenderer pilot;
    private SpriteRenderer bubble;
    private Transform pipesHolder;
    private AudioSource sprayLoop;
    private AudioSource engineLoop;
    private AudioSource windLoop;
    private AudioSource fireLoop;
    private AudioSource hissLoop;
    private AudioSource rumbleLoop;
    private bool wasFiring;
    private float quietTime;
    private float tiltInput;
    private bool sprayHeld;
    private bool mentosPressed;
    private float bubbleTimer;
    private float mentosTimer;
    private bool heatWarned;
    private bool oxygenWarned;
    private float shape = 1f;
    private float lift;
    private float stability;
    private float autoAngle;
    private float autoLook;
    private readonly List<SpaceRock> autoRocks = new List<SpaceRock>();
    private readonly RaycastHit2D[] castHits = new RaycastHit2D[32];
    private ContactFilter2D castFilter;

    static RocketeeGame Game => RocketeeGame.Instance;

    public static Rocket Create()
    {
        return new GameObject("Rocket").AddComponent<Rocket>();
    }

    void Awake()
    {
        Body = gameObject.AddComponent<Rigidbody2D>();
        Body.bodyType = RigidbodyType2D.Kinematic;
        Body.useAutoMass = false;
        Body.gravityScale = 0f;
        Body.linearDamping = 0f;
        Body.interpolation = RigidbodyInterpolation2D.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        sprayLoop = MakeLoop("spray_loop");
        engineLoop = MakeLoop("engine_loop");
        windLoop = MakeLoop("wind_loop");
        fireLoop = MakeLoop("fire_loop");
        hissLoop = MakeLoop("hiss");
        rumbleLoop = MakeLoop("rumble_loop");

        castFilter = new ContactFilter2D();
        castFilter.useTriggers = true;
        castFilter.SetLayerMask(Physics2D.AllLayers);
    }

    // Each loop has its own object and muffle filter (sound is muffled in thin air and space)
    AudioSource MakeLoop(string clip)
    {
        GameObject go = new GameObject("Sound - " + clip);
        go.transform.SetParent(transform, false);
        AudioSource source = go.AddComponent<AudioSource>();
        go.AddComponent<AudioLowPassFilter>().cutoffFrequency = 22000f;
        source.clip = Sfx.Get(clip);
        source.loop = true;
        source.playOnAwake = false;
        source.volume = 0f;
        return source;
    }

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
        Body.position = pad.GridOrigin;
        Body.rotation = 0f;
        transform.SetPositionAndRotation(pad.GridOrigin, Quaternion.identity);
        StopSounds();
    }

    // Makes the parts again from the saved layout. flyingOnly = leave out loose parts.
    public void Rebuild(GameSave save, bool flyingOnly)
    {
        foreach (RocketPart part in Parts)
        {
            if (part == null)
                continue;
            part.gameObject.SetActive(false);
            Destroy(part.gameObject);
        }
        Parts.Clear();
        Seat = null;
        pilot = null;
        if (bubble != null)
            Destroy(bubble.gameObject);
        bubble = null;
        // Taken off right away (Destroy waits until the end of the frame)
        if (pipesHolder != null)
        {
            pipesHolder.SetParent(null);
            Destroy(pipesHolder.gameObject);
        }
        pipesHolder = null;

        HashSet<Vector2Int> connected = ConnectedCells(save.layout);
        float seatX = 0f;
        foreach (PlacedPart placed in save.layout)
        {
            if (placed.type == PartType.Seat)
                seatX = placed.x;
        }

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
            pilot = SpriteLib.Show(Seat.transform, "Pilot", Settings.PlayerSprite("sit"), new Vector2(0.75f, 1.125f), 7);
            pilot.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            pilot.color = Settings.PlayerColor;
            pilot.enabled = false;
        }

        ConnectPipes(save);
        SetUpGadgets(save);
        UpdateMass();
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

        SpriteRenderer look = SpriteLib.Show(go.transform, "Look", SpriteLib.Get(info.sprite, info.color, 32 * info.width, 32 * info.height), size, 5);
        bool wingLike = info.type == PartType.Fin || info.type == PartType.Wing || info.type == PartType.BigWing;
        if (wingLike && go.transform.localPosition.x > seatX + 0.01f)
            look.flipX = true;

        RocketPart part = go.AddComponent<RocketPart>();
        part.Setup(this, info, cell, look, save);
        return part;
    }

    public static Vector2 PartCenter(PartInfo info, Vector2Int cell)
    {
        return CellToLocal(cell) + new Vector2((info.width - 1) * 0.5f, (info.height - 1) * 0.5f);
    }

    public static Vector2 CellToLocal(Vector2Int cell)
    {
        return new Vector2(cell.x, cell.y + 0.5f);
    }

    // Engines drink from the tanks piped to them; the pipes are drawn as metal lines
    void ConnectPipes(GameSave save)
    {
        Dictionary<Vector2Int, RocketPart> byCell = new Dictionary<Vector2Int, RocketPart>();
        foreach (RocketPart part in Parts)
            byCell[part.Cell] = part;

        Transform holder = new GameObject("Pipes").transform;
        holder.SetParent(transform, false);
        pipesHolder = holder;

        foreach (Pipe pipe in save.pipes)
        {
            if (!byCell.TryGetValue(new Vector2Int(pipe.tankX, pipe.tankY), out RocketPart tank))
                continue;
            if (!byCell.TryGetValue(new Vector2Int(pipe.engineX, pipe.engineY), out RocketPart engine))
                continue;
            if (!GameSave.CanPipe(tank.Info.type, engine.Info.type))
                continue;

            engine.Tanks.Add(tank);
            Vector2 from = tank.transform.localPosition;
            Vector2 to = engine.transform.localPosition;
            Color color = tank.Info.fuel == FuelKind.Rocket ? new Color(1f, 0.6f, 0.2f) : new Color(0.85f, 0.25f, 0.2f);
            GameObject line = DrawPipe(holder, from, to, color);
            tank.PipeLines.Add(line);
            engine.PipeLines.Add(line);
        }
    }

    public static GameObject DrawPipe(Transform holder, Vector2 from, Vector2 to, Color color)
    {
        GameObject pipe = new GameObject("Pipe");
        pipe.transform.SetParent(holder, false);
        SpriteLib.Line(pipe.transform, "Outline", from, to, 0.2f, new Color(0.1f, 0.1f, 0.12f), 6);
        SpriteLib.Line(pipe.transform, "Pipe", from, to, 0.11f, color, 7);
        SpriteRenderer end1 = SpriteLib.Show(pipe.transform, "Joint", SpriteLib.Circle(16, new Color(0.75f, 0.77f, 0.8f)), Vector2.one * 0.26f, 8);
        end1.transform.localPosition = from;
        SpriteRenderer end2 = SpriteLib.Show(pipe.transform, "Joint", SpriteLib.Circle(16, new Color(0.75f, 0.77f, 0.8f)), Vector2.one * 0.26f, 8);
        end2.transform.localPosition = to;
        return pipe;
    }

    void SetUpGadgets(GameSave save)
    {
        MagnetRange = 0f;
        HasNitroEngine = false;
        shape = 1f;
        lift = 0f;
        stability = 0f;
        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (RocketPart part in Parts)
        {
            if (part.Info.magnetRange > 0f)
                MagnetRange = MagnetRange <= 0f ? part.Info.magnetRange : MagnetRange + 2f;
            HasNitroEngine |= part.Info.nitroBoost > 0f;
            shape = Mathf.Min(shape, part.Info.shape);
            lift += part.Info.lift;
            stability += part.Info.stability;
            minX = Mathf.Min(minX, part.Cell.x);
            maxX = Mathf.Max(maxX, part.Cell.x + part.Info.width - 1);
            minY = Mathf.Min(minY, part.Cell.y);
            maxY = Mathf.Max(maxY, part.Cell.y + part.Info.height - 1);
        }
        CellsWide = Parts.Count > 0 ? maxX - minX + 1 : 1;
        CellsTall = Parts.Count > 0 ? maxY - minY + 1 : 1;
        lift = Mathf.Min(0.3f, lift);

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
            UpdateBubbleLook();
        }
    }

    void UpdateBubbleLook()
    {
        if (bubble == null)
            return;
        bubble.enabled = Flying && !Crashed && Bubbles > 0;
        bubble.color = new Color(0.55f, 0.9f, 1f, 0.12f + 0.08f * Bubbles);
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

    // Weight, balance point and how hard it is to spin, worked out from the parts and the
    // fuel left in them (it changes as the fuel burns)
    void UpdateMass()
    {
        float mass = 0f;
        Vector2 middle = Vector2.zero;
        foreach (RocketPart part in Parts)
        {
            if (part == null)
                continue;
            float m = part.Mass;
            mass += m;
            middle += (Vector2)part.transform.localPosition * m;
        }
        if (mass <= 0f)
        {
            Mass = 1f;
            return;
        }
        middle /= mass;

        float inertia = 0f;
        foreach (RocketPart part in Parts)
        {
            if (part == null)
                continue;
            float m = part.Mass;
            Vector2 r = (Vector2)part.transform.localPosition - middle;
            inertia += m * (r.sqrMagnitude + (part.Info.width * part.Info.width + part.Info.height * part.Info.height) / 12f);
        }

        Mass = mass;
        Body.mass = mass;
        Body.centerOfMass = middle;
        Body.inertia = Mathf.Max(0.05f, inertia);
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
        return "Your rocket needs an engine (a cola) touching the seat to fly!";
    }

    // ---------- Flying ----------

    public void Launch(GameSave save, float kick)
    {
        Rebuild(save, true);
        LaunchHeight = transform.position.y;
        CameraRig.Shake(0.15f);
        Flying = true;
        Crashed = false;
        CrashReason = "";
        Heat = 0f;
        heatWarned = false;
        oxygenWarned = false;
        mentosTimer = 0f;
        MentosLeft = save.MentosPerFlight;
        Body.bodyType = RigidbodyType2D.Dynamic;
        UpdateMass();
        Body.linearVelocity = Vector2.up * kick;
        Body.angularVelocity = 0f;

        if (pilot != null)
            pilot.enabled = true;
        UpdateBubbleLook();
    }

    // Height above the launch pad (meters)
    public float Height => Mathf.Max(0f, transform.position.y - LaunchHeight);
    public float Speed => Body.linearVelocity.magnitude;

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        bool control = Flying && !Crashed && keyboard != null && Game != null && Game.State == GameState.Flight && !Game.Paused && !Game.Demo;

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
            if (keyboard.pKey.wasPressedThisFrame)
                SetAutopilot(!Autopilot);
        }

        // Autopilot: fires by itself and steers (A/D still work, it takes over again when you let go)
        if (Autopilot && Game != null && !Game.Data.HasAutopilot)
            Autopilot = false;
        if (control && Autopilot)
        {
            sprayHeld = true;
            if (tiltInput == 0f)
                UpdateAutopilot();
        }

        if (mentosPressed)
        {
            mentosPressed = false;
            UseMentos();
        }

        if (Flying && !Crashed && Bubbles < MaxBubbles)
        {
            bubbleTimer -= Time.deltaTime;
            if (bubbleTimer <= 0f)
            {
                Bubbles++;
                bubbleTimer = Game != null ? Game.Data.BubbleRecharge : 10f;
                UpdateBubbleLook();
                Sfx.Play("pickup", 0.6f);
            }
        }

        if (mentosTimer > 0f)
            mentosTimer -= Time.deltaTime;

        UpdateSounds();
    }

    public void SetAutopilot(bool on)
    {
        if (on && (Game == null || !Game.Data.HasAutopilot))
        {
            if (Game != null)
                Game.UI.Say("Research the Autopilot at the factory first!", 2f);
            Sfx.Play("error", 0.6f);
            return;
        }
        Autopilot = on;
        autoAngle = 0f;
        AutopilotDodge = 0;
        Sfx.Play(on ? "pickup" : "click", 0.7f);
        if (Game != null && Game.UI != null)
            Game.UI.Say(on ? "AUTOPILOT ON - it flies by itself (P to stop)" : "Autopilot off", 1.5f);
    }

    // Looks for meteors that will hit the rocket soon and picks a side to dodge to
    void UpdateAutopilot()
    {
        autoLook -= Time.deltaTime;
        if (autoLook > 0f)
            return;
        autoLook = 0.12f;
        autoAngle = 0f;
        AutopilotDodge = 0;
        MeteorField field = Game != null ? Game.Field : null;
        if (field == null)
            return;

        float range = Game.Data.HasRadar ? Mathf.Max(autopilotSight, Game.Data.RadarRange) : autopilotSight;
        Vector2 me = Center;
        field.Near(me, range, autoRocks);
        float clock = field.Clock;
        float soonest = 4f;
        foreach (SpaceRock rock in autoRocks)
        {
            Vector2 rockNow = rock.PositionAt(clock);
            Vector2 rockVelocity = (rock.PositionAt(clock + 0.1f) - rockNow) / 0.1f;
            Vector2 offset = rockNow - me;
            Vector2 closing = rockVelocity - Body.linearVelocity;
            float closingSquared = closing.sqrMagnitude;
            if (closingSquared < 0.01f)
                continue;
            // When it is closest, and how close it gets
            float time = -Vector2.Dot(offset, closing) / closingSquared;
            if (time < 0f || time > soonest)
                continue;
            Vector2 closest = offset + closing * time;
            if (closest.magnitude > Radius + rock.size * 0.5f + 1.5f)
                continue;
            soonest = time;
            // It passes on our right: go left (and the other way round)
            AutopilotDodge = closest.x >= 0f ? 1 : -1;
        }
        autoAngle = AutopilotDodge * dodgeAngle * Mathf.Deg2Rad;
    }

    void UseMentos()
    {
        if (MentosLeft <= 0)
        {
            if (Game != null && Game.Data.MentosPerFlight == 0)
                Game.UI.Say("Research Mentos and buy them at the factory to use SHIFT!", 2f);
            else
                Sfx.Play("error", 0.6f);
            return;
        }
        if (MentosActive)
            return;

        MentosLeft--;
        mentosTimer = PartCatalog.MentosTime;
        CameraRig.Shake(0.3f);
        Sfx.Play(Sfx.Get("fizz") != null ? "fizz" : "launch");
        if (Game == null)
            return;
        Game.UI.Say("MENTOS! +50% push!", 1.5f);
        Vector2 carry = Body.linearVelocity;
        foreach (RocketPart part in Parts)
        {
            if (part == null || !part.IsEngine)
                continue;
            Vector2 top = part.transform.TransformPoint(new Vector3(0f, part.Info.height * 0.5f, 0f));
            Game.Effects.DropCandy(top + (Vector2)transform.up * 1.2f, top, carry);
            Game.Effects.Foam(top, (Vector2)transform.up * 3f + carry, 6 * part.Info.width);
        }
    }

    void UpdateSounds()
    {
        float sound = Settings.SoundVolume;
        bool cola = false, fuel = false;
        if (Spraying)
        {
            foreach (RocketPart part in Parts)
            {
                if (part == null || !part.Firing)
                    continue;
                cola |= part.Info.fuel == FuelKind.Cola;
                fuel |= part.Info.fuel == FuelKind.Rocket;
            }
        }
        float air = World.AirDensity(Height);

        // Ignition: a roar when the engines start (again)
        bool firing = (cola || fuel) && Flying;
        if (firing && !wasFiring && quietTime > 0.6f)
            Sfx.PlayAt(Sfx.Has("ignition") ? "ignition" : "launch", Center, fuel ? 1f : 0.6f);
        quietTime = firing ? 0f : quietTime + Time.deltaTime;
        wasFiring = firing;

        // The engines roar higher and louder the harder they push (for their weight)
        float push = Mass > 0f ? Mathf.Clamp01(ThrustNow / (Mass * World.Gravity * 3f)) : 0f;
        engineLoop.pitch = Mathf.Lerp(engineLoop.pitch, 0.85f + push * 0.35f + (MentosActive ? 0.1f : 0f), Time.deltaTime * 4f);
        sprayLoop.pitch = MentosActive ? 1.15f : 1f;
        SetLoop(sprayLoop, cola && Flying ? 0.55f * sound : 0f, 10f);
        SetLoop(engineLoop, fuel && Flying ? (0.5f + push * 0.35f) * sound : 0f, 6f);
        SetLoop(rumbleLoop, fuel && Flying ? (0.3f + push * 0.5f) * sound : 0f, 4f);

        // Thin air and space muffle the sounds (you still hear your own rocket through the seat)
        float muffle = Flying ? 1f - Mathf.Clamp01(air * 1.5f) : 0f;
        Sfx.Muffle = muffle;
        float cutoff = Mathf.Lerp(22000f, 1500f, muffle);
        foreach (AudioSource loop in new[] { sprayLoop, engineLoop, rumbleLoop, fireLoop, hissLoop })
        {
            AudioLowPassFilter filter = loop.GetComponent<AudioLowPassFilter>();
            if (filter != null)
                filter.cutoffFrequency = cutoff;
        }

        // Wind: loud in thick air, quiet in space
        SetLoop(windLoop, Flying ? Mathf.Clamp01(Speed / 60f) * Mathf.Clamp01(air * 3f) * sound : 0f, 0.8f);
        SetLoop(fireLoop, Flying && !Crashed ? Heat * 0.8f * sound : 0f, 1f);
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
        Sfx.Muffle = 0f;
        wasFiring = false;
        quietTime = 1f;
        foreach (AudioSource source in new[] { sprayLoop, engineLoop, windLoop, fireLoop, hissLoop, rumbleLoop })
        {
            source.volume = 0f;
            if (source.isPlaying)
                source.Stop();
        }
    }

    void FixedUpdate()
    {
        if (!Flying || Body.bodyType != RigidbodyType2D.Dynamic)
            return;

        float height = Height;
        float air = World.AirDensity(height);
        UpdateMass();
        Spraying = false;
        NitroActive = false;
        ThrustNow = 0f;

        if (!Crashed && sprayHeld)
            Spray();

        // Gravity: always down, weaker high up (wings give a little lift in thick air)
        GravityNow = World.Gravity * World.GravityFactor(height);
        Body.AddForce(Vector2.down * Mass * GravityNow * (1f - lift * air));

        // Air drag: speed squared, how wide the rocket is to the air, nose cone shape
        Vector2 velocity = Body.linearVelocity;
        float speed = velocity.magnitude;
        DragNow = 0f;
        if (speed > 0.01f)
        {
            Vector2 direction = velocity / speed;
            float along = Mathf.Abs(Vector2.Dot(direction, transform.up));
            float across = Mathf.Abs(Vector2.Dot(direction, transform.right));
            float area = CellsWide * along + CellsTall * across;
            float noseFirst = Vector2.Dot(direction, transform.up) > 0.7f ? shape : 1f;
            DragNow = World.AirDrag * air * area * noseFirst * speed * speed;
            Body.AddForce(-direction * DragNow);
        }

        if (Crashed)
            return;

        if (Game != null && Game.State == GameState.Flight)
        {
            UpdateHeat(height);
            UpdateOxygen(height);
            CatchFastThings();
        }

        // Steering: A/D turns; with no A/D it slowly turns back upright. In the air, fins
        // turn the nose into the wind like an arrow.
        float steering = Game != null ? Game.Data.SteeringMultiplier : 1f;
        float angle = Mathf.DeltaAngle(0f, Body.rotation) * Mathf.Deg2Rad;
        float spin = Body.angularVelocity * Mathf.Deg2Rad;
        bool autoSteer = Autopilot && tiltInput == 0f && Game != null && Game.State == GameState.Flight;
        float target = autoSteer ? autoAngle : 0f;
        float turn = tiltInput != 0f ? tiltInput * tiltPower * steering : -(angle - target) * selfRight * (autoSteer ? 1.6f : 1f) - spin * selfRightDamping;
        if (speed > 5f && stability > 0f)
        {
            float windAngle = Vector2.SignedAngle(transform.up, velocity) * Mathf.Deg2Rad;
            turn += windAngle * air * speed * stability * weathervane * 60f;
        }
        Body.AddTorque(turn * Body.inertia);
        Body.angularDamping = spinDrag + stability * air;
    }

    void Spray()
    {
        GameSave save = Game != null ? Game.Data : null;
        float push = save != null ? save.ThrustMultiplier : 1f;
        bool infinite = Game != null && Game.InfiniteFuel;
        Effects effects = Game != null ? Game.Effects : null;
        float dt = Time.fixedDeltaTime;

        bool mentos = MentosActive;
        if (mentos)
            push *= PartCatalog.MentosPush;
        float burn = mentos ? PartCatalog.MentosBurn : 1f;

        bool nitro = HasNitroEngine && HasStock(p => p.Info.nitrogen > 0f) && HasStock(p => p.Info.power > 0f);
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

        foreach (RocketPart engine in Parts)
        {
            if (engine == null || !engine.IsEngine)
                continue;

            float need = engine.Info.burn * burn * dt;
            if (engine.Fuel > 0f)
            {
                if (!infinite)
                    engine.Fuel = Mathf.Max(0f, engine.Fuel - need);
            }
            else if (!DrinkFromTanks(engine, need, infinite))
            {
                continue;
            }

            float thrust = engine.Info.thrust * push * (nitro ? nitroBoost : 1f);
            ThrustNow += thrust;
            Spraying = true;
            engine.Fire();
            Body.AddForceAtPosition((Vector2)transform.up * thrust, engine.Nozzle);

            if (effects != null)
            {
                for (int i = 0; i < engine.Info.width; i++)
                {
                    Vector2 spot = engine.Nozzle + (Vector2)transform.right * Random.Range(-0.3f, 0.3f) * engine.Info.width;
                    Vector2 velocity = -(Vector2)transform.up * Random.Range(5f, 8f) + Random.insideUnitCircle * 1.2f;
                    Vector2 carry = Body.linearVelocity * 0.5f;
                    if (engine.Info.fuel == FuelKind.Rocket)
                        effects.Smoke(spot, velocity * 0.6f + carry, World.AirDensity(Height));
                    else
                        effects.Spray(spot, velocity + carry);
                    if (mentos)
                        effects.Foam(spot, velocity * 0.8f + carry, 1);
                }
            }
        }

        if (nitro && Spraying)
        {
            NitroActive = true;
            ThrustNow *= 1f;
            if (!infinite)
            {
                Drain(p => p.Info.nitrogen > 0f, dt);
                Drain(p => p.Info.power > 0f, dt);
            }
            if (effects != null && nitroEngine != null)
                effects.Nitro(nitroEngine.Nozzle, -(Vector2)transform.up * Random.Range(7f, 10f) + Body.linearVelocity * 0.5f);
        }
    }

    // An engine drinks from the tanks piped to it (the fullest one first)
    static bool DrinkFromTanks(RocketPart engine, float litres, bool infinite)
    {
        RocketPart best = null;
        foreach (RocketPart tank in engine.Tanks)
        {
            if (tank != null && tank.Fuel > 0f && (best == null || tank.Fuel > best.Fuel))
                best = tank;
        }
        if (best == null)
            return false;
        if (!infinite)
            best.Fuel = Mathf.Max(0f, best.Fuel - litres);
        return true;
    }

    bool HasStock(System.Predicate<RocketPart> match)
    {
        foreach (RocketPart part in Parts)
        {
            if (part != null && match(part) && part.Fuel > 0f)
                return true;
        }
        return false;
    }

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

    // Near the Sun: heat goes up, fuel boils, and at full heat you are cooked
    void UpdateHeat(float height)
    {
        if (height < World.HeatHeight)
        {
            Heat = Mathf.Max(0f, Heat - Time.fixedDeltaTime * 0.05f);
            return;
        }

        float shieldCut = Mathf.Min(0.85f, Game.Data.HeatCut);
        float closer = Mathf.InverseLerp(World.HeatHeight, World.SunHeight, height);
        Heat = Mathf.Min(1f, Heat + Mathf.Lerp(heatLow, heatHigh, closer) * (1f - shieldCut) * Time.fixedDeltaTime);

        if (Heat >= 0.75f && !heatWarned)
        {
            heatWarned = true;
            Sfx.Play("alarm");
            Game.UI.Say("TOO HOT! Research the Heat Shield and Ice Box!", 2.5f);
        }

        float boilLeft = 1f - Game.Data.BoilCut;
        if (Heat > boilHeat && boilLeft > 0f && !Game.InfiniteFuel)
        {
            float boil = boilRate * boilLeft * Mathf.InverseLerp(boilHeat, 1f, Heat) * Time.fixedDeltaTime;
            foreach (RocketPart part in Parts)
            {
                if (part != null && (part.IsEngine || part.IsTank) && part.Fuel > 0f)
                    part.Fuel = Mathf.Max(0f, part.Fuel - boil);
            }
        }

        if (Heat >= 1f && !Game.GodMode)
            Crash("You got too hot near the Sun!");
    }

    // Above 4,000 m there is no air: the pilot breathes from the oxygen tanks, then the seat
    void UpdateOxygen(float height)
    {
        if (height < World.OxygenHeight || Game.GodMode)
            return;

        float dt = Time.fixedDeltaTime;
        if (!Drain(p => p.Info.oxygen > 0f, dt))
            Drain(p => p.Info.type == PartType.Seat, dt);

        float left = Oxygen;
        if (left <= 8f && !oxygenWarned)
        {
            oxygenWarned = true;
            Sfx.Play("alarm", 0.8f);
            Game.UI.Say("LOW OXYGEN! Research Life Support for Oxygen Tanks!", 2.5f);
        }
        if (left <= 0f)
            Crash("You ran out of oxygen!");
    }

    public float Oxygen => Sum(p => p.Info.oxygen > 0f || p.Info.type == PartType.Seat, false);
    public float MaxOxygen => Sum(p => p.Info.oxygen > 0f || p.Info.type == PartType.Seat, true);

    float Sum(System.Predicate<RocketPart> match, bool max)
    {
        float total = 0f;
        foreach (RocketPart part in Parts)
        {
            if (part != null && match(part))
                total += max ? part.MaxFuel : part.Fuel;
        }
        return total;
    }

    public float NitroFraction
    {
        get
        {
            float n = Sum(p => p.Info.nitrogen > 0f, false), nMax = Sum(p => p.Info.nitrogen > 0f, true);
            float e = Sum(p => p.Info.power > 0f, false), eMax = Sum(p => p.Info.power > 0f, true);
            if (nMax <= 0f || eMax <= 0f)
                return 0f;
            return Mathf.Min(n / nMax, e / eMax);
        }
    }

    // A Fizz refill: every engine and tank gets this part of its full amount back
    public void Refuel(float fraction)
    {
        foreach (RocketPart part in Parts)
        {
            if (part == null || !(part.IsEngine || part.IsTank) || part.MaxFuel <= 0f)
                continue;
            part.Fuel = Mathf.Min(part.MaxFuel, part.Fuel + part.MaxFuel * fraction);
        }
        if (Game != null && Game.UI != null)
            Game.UI.Say("FIZZ REFILL! +" + Mathf.RoundToInt(fraction * 100f) + "% fuel", 1.2f);
    }

    public bool HasFuel
    {
        get
        {
            foreach (RocketPart part in Parts)
            {
                if (part != null && part.HasFuel)
                    return true;
            }
            return false;
        }
    }

    public float FuelLitres => Sum(p => p.IsEngine || p.IsTank, false);
    public float FuelFraction
    {
        get
        {
            float max = Sum(p => p.IsEngine || p.IsTank, true);
            return max > 0f ? FuelLitres / max : 0f;
        }
    }

    // Very fast rockets can jump over a meteor or coin between two physics steps. This sweeps
    // the rocket's shape along the way it moves and catches everything in the way.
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

    // A meteor slows the rocket down a little and knocks it a bit
    public void SlowDown(float amount)
    {
        if (!Flying || Crashed)
            return;
        Body.linearVelocity *= 1f - Mathf.Clamp01(amount);
        Body.angularVelocity += Random.Range(-60f, 60f) * amount * 4f;
    }

    public bool TryBlockHit(Vector3 where)
    {
        if (Game != null && Game.GodMode)
            return true;
        if (Bubbles <= 0 || !Flying)
            return false;

        if (Bubbles == MaxBubbles)
            bubbleTimer = Game != null ? Game.Data.BubbleRecharge : 10f;
        Bubbles--;
        UpdateBubbleLook();
        Sfx.Play("hit", 0.5f);
        if (Game != null)
            Game.Effects.Burst(where, new Color(0.55f, 0.9f, 1f), 12);
        return true;
    }

    // Holds the rocket still in the air (dev demo, reaching the Sun)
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

    // Dev tool: puts the rocket at a height, flying straight up
    public void Teleport(float height, float upSpeed)
    {
        Body.position = new Vector2(Body.position.x, LaunchHeight + height);
        transform.position = Body.position;
        Body.rotation = 0f;
        Body.linearVelocity = Vector2.up * upSpeed;
        Body.angularVelocity = 0f;
    }

    public void LosePart(RocketPart part)
    {
        Parts.Remove(part);
        if (part.Info.nitroBoost > 0f)
            HasNitroEngine = false;
        part.gameObject.SetActive(false);
        Destroy(part.gameObject);
    }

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
