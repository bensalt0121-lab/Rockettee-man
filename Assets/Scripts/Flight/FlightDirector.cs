/*********************************************************************************************
 * COMPONENT OF: Rocketee Game (added by the game)
 * REQUIRED DEPENDENCIES: RocketeeGame, Rocket, MeteorField, SkyCoin, World
 * DESCRIPTION: Everything that happens during one flight: coins in the sky (between 100 m
 *              and space, in rows and columns), the coin COMBO (grab coins one after the
 *              other within 2.5 s: x2, x3 ... x5 money), glowing Fizz refills (more fuel),
 *              space gems above 10 km, messages when you pass a height for the first time (space, Mars,
 *              ...), the Meteor Zapper, and when the flight is over: you crash, you run out of
 *              fuel and start falling, you give up (R), or you reach the Sun.
 *              Also the teacher demo (dev mode): the rocket floats in space and meteors of
 *              different sizes move around it in different directions.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.1
 * VERSION 2.0: The long climb (one flight from Earth to the Sun), meteor field, demo.
 * VERSION 2.1: Coin combo, coin columns, fuel refills, space gems.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class FlightDirector : MonoBehaviour
{
    // Meters between groups of coins
    public float coinGap = 70f;
    // Meters between fuel refills (they get rarer higher up)
    public float refillGap = 450f;
    // Meters between space gems (above 10 km)
    public float gemGap = 650f;
    // Seconds you have to grab the next coin to keep the combo
    public const float ComboTime = 2.5f;
    public const int MaxCombo = 5;

    public float Height { get; private set; }
    public float MaxHeight { get; private set; }
    public int CoinMoney { get; private set; }
    public int CoinCount { get; private set; }
    public bool Active { get; private set; }
    public float FlightTime { get; private set; }
    public int Combo { get; private set; }
    public float ComboLeft => comboTimer;

    private RocketeeGame game;
    private readonly List<GameObject> spawned = new List<GameObject>();
    private float nextCoin;
    private float nextRefill;
    private float nextGem;
    private float comboTimer;
    private float endTimer;
    private float zapTimer;
    private SpriteRenderer beam;
    private float beamTimer;
    private int nextMilestone;
    private readonly List<SpaceRock> nearby = new List<SpaceRock>();

    void Start()
    {
        game = RocketeeGame.Instance;
    }

    public void Begin()
    {
        Clear();
        if (game == null)
            game = RocketeeGame.Instance;
        Active = true;
        Height = 0f;
        MaxHeight = 0f;
        CoinMoney = 0;
        CoinCount = 0;
        endTimer = 0f;
        FlightTime = 0f;
        zapTimer = 1f;
        nextCoin = 100f;
        nextRefill = 250f;
        nextGem = World.SpaceHeight + 300f;
        Combo = 0;
        comboTimer = 0f;
        nextMilestone = 0;
        while (nextMilestone < World.Milestones.Length && World.Milestones[nextMilestone].height <= game.Data.best)
            nextMilestone++;
        MeteorField.Instance.Begin(game.Rocket.LaunchHeight);
        DevLog.Log(DevLog.Flight, "Flight " + (game.Data.flights + 1) + " started, mass " + game.Rocket.Mass.ToString("0.0") + " kg");
    }

    // Removes this flight's coins
    public void Clear()
    {
        foreach (GameObject go in spawned)
        {
            if (go != null)
                Destroy(go);
        }
        spawned.Clear();
        Active = false;
        if (beam != null)
            Destroy(beam.gameObject);
        beam = null;
        if (MeteorField.Instance != null)
            MeteorField.Instance.Clear();
    }

    // A coin or gem was grabbed: returns the money with the combo (and the combo)
    public int AddCoin(int value, out int combo)
    {
        // Coins dropped in the yard by the debug tools are not part of a flight
        if (!Active || game == null || game.Demo)
        {
            combo = 1;
            return value;
        }
        Combo = comboTimer > 0f ? Mathf.Min(Combo + 1, MaxCombo) : 1;
        comboTimer = ComboTime;
        combo = Combo;
        int paid = value * Combo;
        CoinMoney += paid;
        CoinCount++;
        if (Combo > game.Data.bestCombo)
        {
            game.Data.bestCombo = Combo;
            if (Combo >= 3)
                game.UI.Say("NEW BEST COMBO: x" + Combo + "!", 1.5f);
        }
        return paid;
    }

    void Update()
    {
        Rocket rocket = game != null ? game.Rocket : null;
        if (!Active || rocket == null)
            return;
        if (game.Demo)
        {
            UpdateZapper(rocket);
            return;
        }

        FlightTime += Time.deltaTime;
        if (comboTimer > 0f)
        {
            comboTimer -= Time.deltaTime;
            if (comboTimer <= 0f)
                Combo = 0;
        }
        Height = rocket.Height;
        MaxHeight = Mathf.Max(MaxHeight, Height);

        SpawnCoins(rocket);
        SpawnRefills(rocket);
        SpawnGems(rocket);
        UpdateZapper(rocket);
        CheckMilestones();

        if (Height >= World.SunHeight && !rocket.Crashed)
        {
            Active = false;
            game.ReachSun();
            return;
        }

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && !game.Paused)
        {
            Finish(false);
            return;
        }

        CheckEnd(rocket);
    }

    // Big messages the first time you pass a height
    void CheckMilestones()
    {
        while (nextMilestone < World.Milestones.Length && MaxHeight >= World.Milestones[nextMilestone].height)
        {
            var milestone = World.Milestones[nextMilestone];
            game.UI.Banner(milestone.name + "!", "+$" + milestone.bonus + " the first time");
            Sfx.Play("win", 0.6f);
            nextMilestone++;
        }
    }

    // A few coins on the way up, until space (worth more the higher they are)
    void SpawnCoins(Rocket rocket)
    {
        float ahead = Height + 60f + rocket.Speed * 1.5f;
        float x = rocket.transform.position.x;
        // After a jump (dev teleport) don't make all the coins below at once
        if (nextCoin < Height - 50f)
            nextCoin = Height + 50f;
        while (nextCoin < ahead && nextCoin < World.SpaceHeight)
        {
            int value = 3 + Mathf.FloorToInt(nextCoin / 400f);
            int count = Random.Range(2, 6);
            float startX = x + Random.Range(-5f, 5f) + rocket.Body.linearVelocity.x * 0.5f;
            // A row across, a column straight up (easy combo) or a slanted line
            int shape = Random.Range(0, 3);
            Vector2 step = shape == 0 ? new Vector2(0.9f, 0f) : shape == 1 ? new Vector2(0f, 1.8f) : new Vector2(Random.value < 0.5f ? 1.2f : -1.2f, 1.6f);
            for (int i = 0; i < count; i++)
            {
                Vector2 spot = new Vector2(startX, rocket.LaunchHeight + nextCoin) + step * i;
                spawned.Add(SkyCoin.Spawn(spot, value).gameObject);
            }
            nextCoin += coinGap * Random.Range(0.6f, 1.4f) * (1f + nextCoin / 3000f);
        }
    }

    // Glowing Fizz refills, a bit off to the side: steer to them for more fuel (below space)
    void SpawnRefills(Rocket rocket)
    {
        float ahead = Height + 60f + rocket.Speed * 1.5f;
        if (nextRefill < Height - 50f)
            nextRefill = Height + 150f;
        while (nextRefill < ahead && nextRefill < World.SpaceHeight)
        {
            float side = Random.Range(3f, 7f) * (Random.value < 0.5f ? -1f : 1f);
            Vector2 spot = new Vector2(rocket.transform.position.x + side + rocket.Body.linearVelocity.x * 0.5f, rocket.LaunchHeight + nextRefill);
            spawned.Add(SkyCoin.Spawn(spot, 0, SkyThing.Refill).gameObject);
            nextRefill += refillGap * Random.Range(0.8f, 1.3f) * (1f + nextRefill / 4000f);
        }
    }

    // Space gems above 10 km: worth a lot, often near meteors
    void SpawnGems(Rocket rocket)
    {
        float ahead = Height + 80f + rocket.Speed * 1.5f;
        if (nextGem < Height)
            nextGem = Height + 100f;
        while (nextGem < ahead && nextGem < World.SunHeight - 500f)
        {
            int value = 25 + Mathf.FloorToInt(nextGem / 1000f);
            int count = Random.Range(1, 4);
            float startX = rocket.transform.position.x + Random.Range(-10f, 10f) + rocket.Body.linearVelocity.x * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Vector2 spot = new Vector2(startX, rocket.LaunchHeight + nextGem + i * 2.5f);
                spawned.Add(SkyCoin.Spawn(spot, value, SkyThing.Gem).gameObject);
            }
            nextGem += gemGap * Random.Range(0.7f, 1.3f);
        }
    }

    // Meteor Zapper upgrade: a laser on the seat zaps the next meteor in front of the rocket
    void UpdateZapper(Rocket rocket)
    {
        if (beam != null)
        {
            beamTimer -= Time.deltaTime;
            beam.color = new Color(1f, 0.25f, 0.35f, Mathf.Clamp01(beamTimer / 0.15f));
            if (beamTimer <= 0f)
            {
                Destroy(beam.gameObject);
                beam = null;
            }
        }

        float wait = game.Data.ZapperWait;
        if (wait <= 0f || rocket.Seat == null || rocket.Crashed || (!rocket.Flying && !game.Demo))
            return;

        zapTimer -= Time.deltaTime;
        if (zapTimer > 0f)
            return;

        Vector2 from = rocket.Seat.transform.position;
        Vector2 velocity = rocket.Body.linearVelocity;
        Vector2 forward = velocity.sqrMagnitude > 1f ? velocity.normalized : (Vector2)rocket.transform.up;
        float reach = PartCatalog.ZapperRange + rocket.Speed * 0.3f;
        MeteorField.Instance.Near(from, reach, nearby);

        SpaceRock target = null;
        float best = float.MaxValue;
        foreach (SpaceRock rock in nearby)
        {
            if (rock.view == null || rock.kind == HazardKind.Dust)
                continue;
            Vector2 offset = rock.view.transform.position - (Vector3)from;
            float along = Vector2.Dot(offset, forward);
            float sideways = Mathf.Abs(Vector2.Dot(offset, new Vector2(-forward.y, forward.x)));
            if (along < -1f || sideways > 6f + rocket.Radius)
                continue;
            if (along < best)
            {
                best = along;
                target = rock;
            }
        }
        if (target == null)
            return;

        zapTimer = wait;
        Vector2 to = target.view.transform.position;
        if (beam != null)
            Destroy(beam.gameObject);
        beam = SpriteLib.Line(null, "Zapper Beam", from, to, 0.14f, new Color(1f, 0.25f, 0.35f), 9);
        beamTimer = 0.15f;
        game.Effects.Sparks(to, new Color(1f, 0.5f, 0.5f), 12);
        Sfx.Play(Sfx.Get("zap") != null ? "zap" : "hit", 0.7f);
        target.view.Zap();
        // The teacher demo does not count for the quests
        if (!game.Demo)
            game.Data.meteorsDodged++;
    }

    void CheckEnd(Rocket rocket)
    {
        bool over = false;
        float wait = 1.5f;

        if (rocket.Crashed)
        {
            over = true;
            wait = 2.5f;
        }
        else if (rocket.transform.position.y < game.GroundY - 5f)
        {
            over = true;
        }
        else if (!rocket.HasFuel && rocket.Body.linearVelocity.y < -1f)
        {
            // Out of fuel and falling back down
            over = true;
        }
        else if (!rocket.HasFuel && FlightTime > 2f && rocket.Speed < 0.2f)
        {
            over = true;
        }

        if (!over)
        {
            endTimer = 0f;
            return;
        }

        endTimer += Time.deltaTime;
        if (endTimer >= wait)
            Finish(rocket.Crashed);
    }

    void Finish(bool crashed)
    {
        Active = false;
        game.EndFlight(MaxHeight, CoinMoney, CoinCount, crashed);
    }

    // ---------- Teacher demo (dev mode) ----------

    public void StartDemo()
    {
        Clear();
        Active = true;
        Rocket rocket = game.Rocket;
        MeteorField.Instance.Begin(rocket.LaunchHeight);
        rocket.Teleport(World.SpaceHeight + 2000f, 0f);
        rocket.Stop();
        Camera cam = Camera.main;
        float halfHeight = 11f;
        float halfWidth = halfHeight * (cam != null ? cam.aspect : 1.78f);
        MeteorField.Instance.StartDemo((Vector2)rocket.transform.position + Vector2.up * 3f, halfWidth - 1f, halfHeight - 1f);
    }
}
