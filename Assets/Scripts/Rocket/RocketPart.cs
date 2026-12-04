/*********************************************************************************************
 * COMPONENT OF: every part of the rocket (made by Rocket.Rebuild)
 * REQUIRED DEPENDENCIES: Box Collider 2D, Rocket on the parent, sprite "flame" (rocket engines)
 * DESCRIPTION: One block of the rocket (big parts fill several cells). Remembers what is
 *              inside it (litres of fuel, seconds of nitrogen, electricity or air), how many
 *              hits it can still take, and which tanks are piped to it (engines). Engines show
 *              a flame (rocket fuel) and light up while they fire. When a part breaks it falls
 *              off; if the seat breaks the rocket crashes.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: Weight includes the fuel inside, pipes, flames and engine lights, rocket skins.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class RocketPart : MonoBehaviour
{
    public PartInfo Info { get; private set; }
    // Bottom-left cell of the part on the build grid
    public Vector2Int Cell { get; private set; }
    public Rocket Rocket { get; private set; }
    public int HitsLeft { get; private set; }
    // What is inside: litres of fuel (engines and tanks), seconds of nitrogen, electricity or air
    public float Fuel { get; set; }
    public float MaxFuel { get; private set; }
    public SpriteRenderer Look { get; private set; }
    // Engines: the tanks piped to this engine
    public readonly List<RocketPart> Tanks = new List<RocketPart>();
    // Pipe lines touching this part (removed when it breaks)
    public readonly List<GameObject> PipeLines = new List<GameObject>();

    private float flashTimer;
    private Color normalColor = Color.white;
    private SpriteRenderer flame;
    private Light2D glow;
    private float firingUntil;

    public void Setup(Rocket rocket, PartInfo info, Vector2Int cell, SpriteRenderer look, GameSave save)
    {
        Rocket = rocket;
        Info = info;
        Cell = cell;
        Look = look;
        HitsLeft = info.hits + save.ExtraHits(info);
        normalColor = Settings.SkinColor;
        Look.color = normalColor;

        if (info.IsEngine || info.IsTank)
            MaxFuel = (info.litres + info.tankLitres) * save.FuelMultiplier;
        else if (info.nitrogen > 0f)
            MaxFuel = info.nitrogen;
        else if (info.power > 0f)
            MaxFuel = info.power;
        else if (info.oxygen > 0f)
            MaxFuel = info.oxygen;
        else if (info.type == PartType.Seat)
            MaxFuel = save.SeatOxygen;
        Fuel = MaxFuel;

        if (info.IsEngine)
            MakeFlame();
    }

    // Weight right now: the part plus the fuel inside it
    public float Mass => Info.mass + ((Info.IsEngine || Info.IsTank) ? Fuel * PartCatalog.FuelWeight(Info.fuel) : 0f);

    public bool IsEngine => Info.IsEngine;
    public bool IsTank => Info.IsTank;

    // Bottom middle of the part: where the engine sprays out
    public Vector2 Nozzle => transform.TransformPoint(new Vector3(0f, -Info.height * 0.5f, 0f));

    // Fuel this engine can still get: its own bottle, then the tanks piped to it
    public bool HasFuel
    {
        get
        {
            if (!Info.IsEngine)
                return false;
            if (Fuel > 0f)
                return true;
            foreach (RocketPart tank in Tanks)
            {
                if (tank != null && tank.Fuel > 0f)
                    return true;
            }
            return false;
        }
    }

    // Red tint for parts that are not connected to the seat (they stay behind)
    public void SetLoose(bool loose)
    {
        normalColor = loose ? new Color(1f, 0.35f, 0.35f, 0.65f) : Settings.SkinColor;
        if (Look != null)
            Look.color = normalColor;
    }

    // The flame under rocket fuel engines and the light every engine makes
    void MakeFlame()
    {
        if (Info.fuel == FuelKind.Rocket)
        {
            float width = 0.55f * Info.width;
            flame = SpriteLib.Show(transform, "Flame", SpriteLib.Get("flame", new Color(1f, 0.6f, 0.15f), 16, 32), new Vector2(width, width * 2f), 4);
            flame.transform.localPosition = new Vector3(0f, -Info.height * 0.5f - width, 0f);
            flame.enabled = false;
        }

        // Only real rocket engines light things up (a cola does not glow)
        if (Settings.Lights && Info.fuel == FuelKind.Rocket)
        {
            GameObject lightObject = new GameObject("Engine Light");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = new Vector3(0f, -Info.height * 0.5f - 0.3f, 0f);
            glow = lightObject.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = Info.fuel == FuelKind.Rocket ? new Color(1f, 0.6f, 0.25f) : new Color(1f, 0.75f, 0.5f);
            glow.pointLightOuterRadius = (Info.fuel == FuelKind.Rocket ? 5f : 2.5f) * Mathf.Sqrt(Info.width);
            glow.pointLightInnerRadius = 0.2f;
            glow.intensity = 0f;
        }
    }

    // Called by the rocket every physics step this engine pushes
    public void Fire()
    {
        firingUntil = Time.time + 0.08f;
    }

    public bool Firing => Time.time < firingUntil;

    public void TakeHit(int damage)
    {
        // Only during a flight (not on the results screen while the rocket falls back down)
        RocketeeGame game = RocketeeGame.Instance;
        if (Rocket == null || Rocket.Crashed || !Rocket.Flying || game == null || game.State != GameState.Flight)
            return;

        // The bubble shield takes the hit instead
        if (Rocket.TryBlockHit(transform.position))
            return;

        HitsLeft -= damage;
        flashTimer = 0.15f;
        CameraRig.Shake(0.3f);

        if (HitsLeft <= 0)
        {
            Break();
            return;
        }

        Sfx.PlayAt("hit", transform.position, 0.8f);
        if (Info.type == PartType.Seat)
            game.UI.Say(HitsLeft == 1 ? "Your seat got hit! One more hit and you crash!" : "Your seat got hit! " + HitsLeft + " hits left.", 2.5f);
    }

    void Break()
    {
        if (Info.type == PartType.Seat)
        {
            Rocket.Crash("A hit broke your seat.");
            return;
        }

        bool wooden = Info.type == PartType.Crate || Info.type == PartType.Fin || Info.type == PartType.Nose
            || Info.type == PartType.Wing || Info.type == PartType.BigWing || Info.type == PartType.BigNose;
        Sfx.PlayAt(wooden ? "crate_break" : Sfx.Has("metal_hit") ? "metal_hit" : "explosion", transform.position, 0.8f);
        if (RocketeeGame.Instance != null)
            RocketeeGame.Instance.Effects.Burst(transform.position, Info.color, 10 + 6 * Info.width * Info.height);

        foreach (GameObject line in PipeLines)
        {
            if (line != null)
                Destroy(line);
        }
        Rocket.LosePart(this);
    }

    void Update()
    {
        if (Look == null)
            return;

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            Look.color = flashTimer > 0f ? new Color(1f, 0.6f, 0.6f) : normalColor;
        }

        bool firing = Firing;
        if (flame != null)
        {
            flame.enabled = firing;
            if (firing)
            {
                float width = 0.55f * Info.width;
                float flicker = Random.Range(0.85f, 1.25f);
                SpriteLib.Fit(flame, new Vector2(width * Random.Range(0.9f, 1.05f), width * 2f * flicker));
                flame.transform.localPosition = new Vector3(0f, -Info.height * 0.5f - width * flicker, 0f);
            }
        }
        if (glow != null)
            glow.intensity = Mathf.MoveTowards(glow.intensity, firing ? Random.Range(1.3f, 2f) : 0f, Time.deltaTime * 12f);
    }
}
