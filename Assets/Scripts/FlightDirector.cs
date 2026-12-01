/*********************************************************************************************
 * COMPONENT OF: Rocketee Game (added by the game)
 * REQUIRED DEPENDENCIES: RocketeeGame, Rocket, Meteor, SkyCoin, Stages, sprites cloud_1-3 and
 *                        the goal sprite of each stage (moon, mars, sun_big)
 * DESCRIPTION: Everything that happens during a flight in the current stage. It puts meteors
 *              (and fireballs near the Sun), space junk and coins in your way, places the
 *              clouds and the goal (Moon, Mars or Sun), and decides when the flight is over:
 *              when you crash, when you run out of cola and start falling, or when you reach
 *              the goal. (Sky colors, stars, sun, planets and hills are in Scenery.)
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.3
 * VERSION 1.1: Easier: meteors start higher and are farther apart, coins are worth more.
 * VERSION 1.2: Stages: each stage has its own goal, meteor storm, space junk and fireballs.
 * VERSION 1.3: Fewer meteors spread wider, made far enough ahead for the radar to see them,
 *              junk comes from off screen, the Meteor Zapper upgrade, a glow around the Sun.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class FlightDirector : MonoBehaviour
{
    // How far left and right of the rocket meteors appear
    public float spawnWidth = 13f;
    // Space junk starts this far to the side (off screen)
    public float junkSide = 26f;
    public float coinGap = 16f;

    public float Height { get; private set; }
    public float MaxHeight { get; private set; }
    public int CoinMoney { get; private set; }
    public int CoinCount { get; private set; }
    public bool Active { get; private set; }

    private RocketeeGame game;
    private StageInfo stage;
    private readonly List<GameObject> spawned = new List<GameObject>();
    private float nextMeteor;
    private float nextCoin;
    private float nextJunk;
    private float endTimer;
    private float flightTime;
    private float zapTimer;
    private SpriteRenderer beam;
    private float beamTimer;

    void Start()
    {
        game = RocketeeGame.Instance;
        stage = game.Data.Stage;
        if (stage.clouds)
            MakeClouds();
        MakeGoal();
    }

    public void Begin()
    {
        Clear();
        stage = game.Data.Stage;
        Active = true;
        Height = 0f;
        MaxHeight = 0f;
        CoinMoney = 0;
        CoinCount = 0;
        endTimer = 0f;
        flightTime = 0f;
        zapTimer = 1f;
        nextMeteor = stage.firstMeteor;
        nextCoin = 12f;
        nextJunk = stage.junkGap > 0f ? stage.firstMeteor + stage.junkGap : float.MaxValue;
    }

    // Removes this flight's meteors and coins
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
    }

    public void AddCoin(int value)
    {
        CoinMoney += value;
        CoinCount++;
    }

    void Update()
    {
        Rocket rocket = game != null ? game.Rocket : null;
        if (!Active || rocket == null)
            return;

        flightTime += Time.deltaTime;
        Height = rocket.Height;
        MaxHeight = Mathf.Max(MaxHeight, Height);

        SpawnAhead(rocket);
        UpdateZapper(rocket);

        // A crashed rocket that coasts past the goal does not count
        if (Height >= stage.goalHeight && !rocket.Crashed)
        {
            Active = false;
            game.ReachGoal();
            return;
        }

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && !game.Paused)
        {
            Finish(false);
            return;
        }

        CheckEnd(rocket);
    }

    // Puts meteors, junk and coins above the rocket before you get there (far enough ahead
    // that the radar can show them)
    void SpawnAhead(Rocket rocket)
    {
        float lookAhead = Height + Mathf.Max(40f, game.Data.RadarRange + 10f);
        float x = rocket.transform.position.x;
        float goal = stage.goalHeight;

        while (nextMeteor < lookAhead && nextMeteor < goal - 10f)
        {
            float t = Mathf.InverseLerp(stage.firstMeteor, goal, nextMeteor);
            Vector2 spot = new Vector2(x + Random.Range(-spawnWidth, spawnWidth), rocket.LaunchHeight + nextMeteor);

            if (Random.value < stage.fireballChance)
            {
                spawned.Add(Meteor.SpawnFireball(spot).gameObject);
            }
            else
            {
                int size = Random.value < Mathf.Lerp(0.05f, stage.bigMeteorChance, t) ? 3 : Random.value < 0.5f ? 2 : 1;
                spawned.Add(Meteor.Spawn(spot, size).gameObject);
            }
            nextMeteor += Mathf.Lerp(stage.meteorGapLow, stage.meteorGapHigh, t) * Random.Range(0.7f, 1.3f);
        }

        // Space junk comes in from the side of the screen
        while (nextJunk < lookAhead && nextJunk < goal - 10f)
        {
            float direction = Random.value < 0.5f ? -1f : 1f;
            Vector2 spot = new Vector2(x - direction * junkSide, rocket.LaunchHeight + nextJunk);
            spawned.Add(Meteor.SpawnJunk(spot, direction).gameObject);
            nextJunk += stage.junkGap * Random.Range(0.6f, 1.4f);
        }

        while (nextCoin < lookAhead && nextCoin < goal)
        {
            // Coins are worth more the higher they are
            int value = 6 + Mathf.FloorToInt(nextCoin / 100f) * 3;
            int count = Random.Range(2, 5);
            float startX = x + Random.Range(-4f, 4f);
            for (int i = 0; i < count; i++)
            {
                Vector2 spot = new Vector2(startX + i * 0.9f, rocket.LaunchHeight + nextCoin);
                spawned.Add(SkyCoin.Spawn(spot, value).gameObject);
            }
            nextCoin += coinGap * Random.Range(0.7f, 1.3f);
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
        if (wait <= 0f || !rocket.Flying || rocket.Crashed || rocket.Seat == null)
            return;

        zapTimer -= Time.deltaTime;
        if (zapTimer > 0f)
            return;

        // Reaches farther when you go fast, so it still has time to shoot
        Vector2 from = rocket.Seat.transform.position;
        float reach = PartCatalog.ZapperRange + rocket.Body.linearVelocity.magnitude * 0.4f;
        Meteor target = null;
        float best = float.MaxValue;
        foreach (Meteor meteor in Meteor.All)
        {
            if (meteor == null || meteor.Used)
                continue;
            Vector2 offset = (Vector2)meteor.transform.position - from;
            if (offset.y < -1f || offset.y > reach || Mathf.Abs(offset.x) > 6f + rocket.Radius)
                continue;
            if (offset.y < best)
            {
                best = offset.y;
                target = meteor;
            }
        }
        if (target == null)
            return;

        zapTimer = wait;
        Vector2 to = target.transform.position;
        ShowBeam(rocket, from, to);
        game.Effects.Sparks(to, new Color(1f, 0.5f, 0.5f), 12);
        Sfx.Play(Sfx.Get("zap") != null ? "zap" : "hit", 0.7f);
        target.Zap();
    }

    // A red laser line that moves with the rocket and fades out
    void ShowBeam(Rocket rocket, Vector2 from, Vector2 to)
    {
        if (beam != null)
            Destroy(beam.gameObject);

        Vector2 line = to - from;
        beam = SpriteLib.Show(rocket.transform, "Zapper Beam", SpriteLib.Solid(Color.white), new Vector2(line.magnitude, 0.14f), 9);
        beam.transform.position = (from + to) * 0.5f;
        beam.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
        beam.color = new Color(1f, 0.25f, 0.35f);
        beamTimer = 0.15f;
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
            // Fell below the ground somehow
            over = true;
        }
        else if (!rocket.HasFuel && rocket.Body.linearVelocity.y < -0.5f)
        {
            // Out of cola and falling back down
            over = true;
        }
        else if (!rocket.HasFuel && flightTime > 2f && rocket.Body.linearVelocity.magnitude < 0.1f)
        {
            // Out of cola and not moving (landed or never took off)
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

    void MakeClouds()
    {
        Transform holder = new GameObject("Clouds").transform;
        float centerX = game.Pad != null ? game.Pad.transform.position.x : 0f;
        string[] names = { "cloud_1", "cloud_2", "cloud_3" };
        int[] widths = { 64, 96, 48 };
        int[] heights = { 32, 40, 24 };
        // Mars has thin orange dust clouds
        Color tint = game.Data.stage == 0 ? new Color(1f, 1f, 1f, 0.9f) : new Color(1f, 0.75f, 0.55f, 0.6f);

        for (float height = 6f; height < 260f; height += Random.Range(5f, 11f))
        {
            int pick = Random.Range(0, names.Length);
            Sprite sprite = SpriteLib.Get(names[pick], Color.white, widths[pick], heights[pick]);
            SpriteRenderer cloud = SpriteLib.Show(holder, "Cloud", sprite, SpriteLib.UnitSize(sprite), -50);
            cloud.transform.position = new Vector3(centerX + Random.Range(-25f, 25f), game.GroundY + height, 0f);
            cloud.color = tint;
        }
    }

    // The Moon, Mars or the Sun, waiting at the top
    void MakeGoal()
    {
        float centerX = game.Pad != null ? game.Pad.transform.position.x : 0f;
        Sprite sprite = SpriteLib.Get(stage.goalSprite, new Color(0.8f, 0.8f, 0.78f), 256, 256);
        SpriteRenderer goal = SpriteLib.Show(null, "Goal - " + stage.goalName, sprite, Vector2.one * stage.goalSize, -40);
        goal.transform.position = new Vector3(centerX, game.GroundY + stage.goalHeight + stage.goalSize * 0.6f, 0f);

        // The Sun shines: a soft glow behind it
        if (stage.heat && SpriteLib.Has("sun_glow"))
        {
            SpriteRenderer glow = SpriteLib.Show(null, "Sun Glow", SpriteLib.Get("sun_glow", Color.yellow, 128, 128), Vector2.one * stage.goalSize * 1.9f, -41);
            glow.transform.position = goal.transform.position;
        }
    }
}
