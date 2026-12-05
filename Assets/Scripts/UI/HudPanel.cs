/*********************************************************************************************
 * COMPONENT OF: none (part of GameUI)
 * REQUIRED DEPENDENCIES: RocketeeGame, Rocket, MeteorField, MapView (heights on the bar), UIKit
 * DESCRIPTION: What you see while flying:
 *              - height, speed and where you are (top)
 *              - meters: fuel (litres), air (above 4 km), heat (near the Sun), nitro
 *              - the RADAR (after the Radar research): the meteors, dust and coins ahead. It sees
 *                farther the faster you fly, and flashes red + beeps when something is in your way.
 *              - the mini map on the right: your progress to the Sun (4 km, space, Mars, the
 *                Sun), your best height and an arrow showing which way you are flying.
 *                The small button hides it; M opens the big map.
 *              - Mentos and bubbles left, and the autopilot (P)
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.1
 * VERSION 1.1: Autopilot line in the gadget box (the box grows with its lines).
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HudPanel
{
    static readonly Color RadarGreen = new Color(0.35f, 1f, 0.55f);

    class Meter
    {
        public GameObject root;
        public RectTransform rect;
        public Image fill;
        public Text label;
    }

    private readonly RocketeeGame game;
    private readonly GameObject panel;
    private readonly Text heightText;
    private readonly Text speedText;
    private readonly Text zoneText;
    private readonly Meter fuel, air, heat, nitro;
    private readonly GameObject gadgetBox;
    private readonly RectTransform gadgetRect;
    private readonly Text gadgetText;

    private readonly Image radarBack;
    private readonly RectTransform radarArea;
    private readonly RectTransform radarRocket;
    private readonly Text radarTitle;
    private readonly Text noRadar;
    private readonly List<Image> dots = new List<Image>();
    private readonly List<SpaceRock> rocks = new List<SpaceRock>();
    private readonly Sprite dotSprite;
    private float beepTimer;

    private readonly GameObject miniMap;
    private readonly RectTransform miniRocket;
    private readonly RectTransform miniBest;
    private readonly Button miniButton;
    private bool miniHidden;

    public HudPanel(RocketeeGame game, RectTransform root)
    {
        this.game = game;
        panel = new GameObject("Flight HUD", typeof(RectTransform));
        RectTransform hud = (RectTransform)panel.transform;
        hud.SetParent(root, false);
        UIKit.Fill(hud);
        dotSprite = SpriteLib.Circle(16, Color.white);

        heightText = UIKit.Label(hud, "0 m", 46, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(heightText.rectTransform, new Vector2(0.3f, 1f), new Vector2(0.7f, 1f), new Vector2(0f, -70f), new Vector2(0f, -12f));
        speedText = UIKit.Label(hud, "", 18, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(speedText.rectTransform, new Vector2(0.3f, 1f), new Vector2(0.7f, 1f), new Vector2(0f, -96f), new Vector2(0f, -70f));
        zoneText = UIKit.Label(hud, "", 15, TextAnchor.MiddleCenter, UIKit.TextDim);
        UIKit.Place(zoneText.rectTransform, new Vector2(0.3f, 1f), new Vector2(0.7f, 1f), new Vector2(0f, -118f), new Vector2(0f, -96f));

        fuel = MakeMeter(hud, "Fuel", new Color(1f, 0.55f, 0.2f));
        air = MakeMeter(hud, "Air", new Color(0.4f, 0.85f, 1f));
        heat = MakeMeter(hud, "Heat", new Color(1f, 0.5f, 0.15f));
        nitro = MakeMeter(hud, "Nitro", new Color(0.45f, 0.65f, 1f));

        // Radar (bottom left)
        radarBack = UIKit.Slot(hud, "Radar", Color.white, 16f);
        UIKit.Place(radarBack.rectTransform, Vector2.zero, Vector2.zero, new Vector2(14f, 44f), new Vector2(204f, 330f));
        radarTitle = UIKit.Label(radarBack.transform, "RADAR", 14, TextAnchor.MiddleCenter, RadarGreen);
        UIKit.Place(radarTitle.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -28f), new Vector2(0f, -6f));
        Image screen = UIKit.Image(radarBack.transform, "Screen", new Color(0.03f, 0.2f, 0.1f, 0.95f));
        UIKit.Place(screen.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-10f, -30f));
        screen.gameObject.AddComponent<RectMask2D>();
        radarArea = screen.rectTransform;
        for (int i = 1; i < 4; i++)
        {
            Image line = UIKit.Image(radarArea, "Ring", new Color(RadarGreen.r, RadarGreen.g, RadarGreen.b, 0.16f));
            UIKit.Place(line.rectTransform, new Vector2(0f, i / 4f), new Vector2(1f, i / 4f), new Vector2(0f, -1f), new Vector2(0f, 1f));
        }
        Image middle = UIKit.Image(radarArea, "Line", new Color(RadarGreen.r, RadarGreen.g, RadarGreen.b, 0.16f));
        UIKit.Place(middle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(-1f, 0f), new Vector2(1f, 0f));
        Image mark = UIKit.IconImage(radarArea, "rocket", SpriteLib.Get("seat", Color.white));
        radarRocket = mark.rectTransform;
        radarRocket.sizeDelta = new Vector2(16f, 16f);
        noRadar = UIKit.Label(hud, "NO RADAR!\nResearch Radar to see\nmeteors coming.", 15, TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.5f));
        UIKit.Place(noRadar.rectTransform, Vector2.zero, Vector2.zero, new Vector2(14f, 44f), new Vector2(234f, 120f));

        // Mentos and bubbles (bottom right, above the music box)
        Image gadgets = UIKit.Slot(hud, "Gadgets", Color.white);
        UIKit.Place(gadgets.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-330f, 44f), new Vector2(-70f, 104f));
        gadgetBox = gadgets.gameObject;
        gadgetRect = gadgets.rectTransform;
        gadgetText = UIKit.Label(gadgets.transform, "", 15, TextAnchor.MiddleLeft, Color.white);
        UIKit.Fill(gadgetText.rectTransform, 12f);

        // Mini map (right side)
        Image bar = UIKit.Slot(hud, "Mini Map", Color.white, 10f);
        UIKit.Place(bar.rectTransform, new Vector2(1f, 0.2f), new Vector2(1f, 0.8f), new Vector2(-54f, 0f), new Vector2(-28f, 0f));
        miniMap = bar.gameObject;
        foreach (var marker in new[] { (World.OxygenHeight, new Color(0.5f, 0.85f, 1f)), (World.SpaceHeight, Color.white), (World.MarsHeight, new Color(1f, 0.45f, 0.3f)), (World.SunHeight, UIKit.Gold) })
        {
            Image tick = UIKit.Image(bar.transform, "Tick", marker.Item2);
            float y = MapView.MiniY(marker.Item1);
            UIKit.Place(tick.rectTransform, new Vector2(0f, y), new Vector2(1f, y), new Vector2(-4f, -1.5f), new Vector2(4f, 1.5f));
        }
        Image sunIcon = UIKit.IconImage(bar.transform, "heat", SpriteLib.Get("sun", Color.yellow, 48, 48));
        UIKit.Place(sunIcon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-16f, 4f), new Vector2(16f, 36f));
        Image marsIcon = UIKit.Image(bar.transform, "Mars", Color.white);
        marsIcon.sprite = SpriteLib.Get("mars", Color.red, 256, 256);
        float marsY = MapView.MiniY(World.MarsHeight);
        UIKit.Place(marsIcon.rectTransform, new Vector2(0f, marsY), new Vector2(0f, marsY), new Vector2(-26f, -10f), new Vector2(-6f, 10f));
        miniBest = UIKit.Image(bar.transform, "Best", UIKit.Gold).rectTransform;
        miniRocket = UIKit.Image(bar.transform, "You", Color.white).rectTransform;
        ((Image)miniRocket.GetComponent<Image>()).sprite = UIKit.Icon("next") != null ? UIKit.Icon("next") : dotSprite;
        miniRocket.sizeDelta = new Vector2(22f, 22f);
        miniButton = UIKit.Button(hud, "-", UIKit.Grey, () => { miniHidden = !miniHidden; miniMap.SetActive(!miniHidden); UIKit.SetButtonText(miniButton, miniHidden ? "+" : "-"); }, 18);
        UIKit.Place((RectTransform)miniButton.transform, new Vector2(1f, 0.2f), new Vector2(1f, 0.2f), new Vector2(-58f, -36f), new Vector2(-24f, -6f));

        panel.SetActive(false);
    }

    Meter MakeMeter(RectTransform parent, string name, Color color)
    {
        Image fill = UIKit.Bar(parent, name, color, out Image back);
        Meter meter = new Meter { root = back.gameObject, rect = back.rectTransform, fill = fill };
        meter.label = UIKit.Label(back.transform, name.ToUpper(), 15, TextAnchor.MiddleCenter, Color.white);
        UIKit.Fill(meter.label.rectTransform);
        return meter;
    }

    public void Show(bool show)
    {
        panel.SetActive(show);
        if (show)
            ArrangeMeters();
    }

    void ArrangeMeters()
    {
        Rocket rocket = game.Rocket;
        float height = rocket != null ? rocket.Height : 0f;
        air.root.SetActive(height > World.OxygenHeight * 0.75f);
        heat.root.SetActive(height > World.HeatHeight * 0.9f);
        nitro.root.SetActive(rocket != null && rocket.HasNitroEngine);
        float y = 44f;
        foreach (Meter meter in new[] { fuel, air, heat, nitro })
        {
            if (!meter.root.activeSelf)
                continue;
            UIKit.Place(meter.rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-220f, y), new Vector2(220f, y + 28f));
            y += 33f;
        }
    }

    public void Update()
    {
        if (!panel.activeSelf)
            return;
        Rocket rocket = game.Rocket;
        if (rocket == null)
            return;

        float height = rocket.Height;
        float speed = rocket.Speed;
        heightText.text = World.Meters(height);
        bool crush = speed >= game.crushAtSpeed && rocket.Flying && !rocket.Crashed && height > World.SpaceHeight;
        int combo = game.Flight != null ? game.Flight.Combo : 0;
        speedText.text = Mathf.RoundToInt(speed) + " m/s" + (crush ? "   <color=#ffaa44>CRUSH SPEED</color>" : "") +
            (combo >= 2 ? "   <color=#ffd54a>COIN COMBO x" + combo + "</color>" : "");
        zoneText.text = game.Demo ? "Teacher demo" : World.ZoneName(height) + "   -   " + Mathf.FloorToInt(Mathf.Clamp01(height / World.SunHeight) * 100f) + "% of the way to the Sun";

        bool airShown = height > World.OxygenHeight * 0.75f;
        bool heatShown = height > World.HeatHeight * 0.9f;
        if (air.root.activeSelf != airShown || heat.root.activeSelf != heatShown || nitro.root.activeSelf != rocket.HasNitroEngine)
            ArrangeMeters();

        SetMeter(fuel, rocket.FuelFraction, "FUEL  " + rocket.FuelLitres.ToString("0.0") + " L", new Color(1f, 0.55f, 0.2f));
        if (airShown)
        {
            float left = rocket.Oxygen;
            bool low = height > World.OxygenHeight && left <= 8f && Mathf.FloorToInt(Time.time * 4f) % 2 == 0;
            string label = height < World.OxygenHeight ? "AIR: fine below 4,000 m" : low ? "LOW AIR!" : "AIR  " + Mathf.CeilToInt(left) + " s";
            SetMeter(air, left / Mathf.Max(1f, rocket.MaxOxygen), label, low ? new Color(1f, 0.3f, 0.25f) : new Color(0.4f, 0.85f, 1f));
        }
        if (heatShown)
        {
            bool flash = rocket.Heat > 0.75f && Mathf.FloorToInt(Time.time * 4f) % 2 == 0;
            SetMeter(heat, rocket.Heat, flash ? "TOO HOT!" : "HEAT", Color.Lerp(new Color(1f, 0.8f, 0.2f), new Color(1f, 0.15f, 0.1f), rocket.Heat));
        }
        if (rocket.HasNitroEngine)
        {
            float left = rocket.NitroFraction;
            SetMeter(nitro, left, left <= 0f ? "NITRO (needs N2 tank + battery)" : rocket.NitroActive ? "NITRO x1.7!" : "NITRO", rocket.NitroActive ? new Color(0.6f, 0.95f, 1f) : new Color(0.45f, 0.65f, 1f));
        }

        string gadgets = "";
        if (game.Data.MentosPerFlight > 0)
            gadgets += (rocket.MentosActive ? "MENTOS FOAM!" : "MENTOS: " + rocket.MentosLeft + " / " + game.Data.MentosPerFlight + "   (SHIFT)") + "\n";
        if (rocket.MaxBubbles > 0)
            gadgets += "BUBBLES: " + rocket.Bubbles + " / " + rocket.MaxBubbles + "\n";
        if (game.Data.HasAutopilot && !game.Demo)
        {
            string dodge = rocket.AutopilotDodge > 0 ? "  dodging left" : rocket.AutopilotDodge < 0 ? "  dodging right" : "";
            gadgets += rocket.Autopilot ? "<color=#7dff9a>AUTOPILOT ON</color>" + dodge + "   (P)" : "AUTOPILOT: off   (P)";
        }
        gadgets = gadgets.TrimEnd('\n');
        gadgetBox.SetActive(gadgets.Length > 0);
        gadgetText.text = gadgets;
        // The box grows with its lines
        int lines = gadgets.Split('\n').Length;
        gadgetRect.offsetMax = new Vector2(gadgetRect.offsetMax.x, 44f + 18f + lines * 21f);

        UpdateMiniMap(rocket, height);
        UpdateRadar(rocket, height);
    }

    static void SetMeter(Meter meter, float fraction, string label, Color color)
    {
        meter.fill.fillAmount = Mathf.Clamp01(fraction);
        meter.fill.color = color;
        meter.label.text = label;
    }

    void UpdateMiniMap(Rocket rocket, float height)
    {
        if (miniHidden)
            return;
        float y = MapView.MiniY(height);
        miniRocket.anchorMin = miniRocket.anchorMax = new Vector2(0.5f, y);
        Vector2 velocity = rocket.Body.linearVelocity;
        float angle = velocity.sqrMagnitude > 1f ? Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg : 90f;
        miniRocket.localEulerAngles = new Vector3(0f, 0f, angle);
        float best = MapView.MiniY(game.Data.best);
        miniBest.anchorMin = new Vector2(0f, best);
        miniBest.anchorMax = new Vector2(1f, best);
        miniBest.offsetMin = new Vector2(-6f, -2f);
        miniBest.offsetMax = new Vector2(6f, 2f);
    }

    // Meteors, dust and coins ahead; the radar sees farther the faster you go
    void UpdateRadar(Rocket rocket, float height)
    {
        bool hasRadar = game.Data.HasRadar || game.Demo;
        radarBack.gameObject.SetActive(hasRadar);
        noRadar.gameObject.SetActive(!hasRadar && height > World.SpaceHeight - 3000f);
        if (!hasRadar)
            return;

        float speed = rocket.Speed;
        float ahead = Mathf.Max(game.Data.RadarRange, speed * 3f);
        float behind = ahead * 0.12f;
        float side = ahead * 0.35f;
        Vector2 center = rocket.Center;
        Vector2 velocity = rocket.Body.linearVelocity;
        Vector2 forward = speed > 1f ? velocity / speed : Vector2.up;
        float dangerDistance = 15f + speed * 2f;
        bool danger = false;
        int used = 0;

        radarRocket.anchorMin = radarRocket.anchorMax = new Vector2(0.5f, behind / (ahead + behind));
        radarTitle.text = "RADAR  " + World.Meters(ahead);

        MeteorField field = game.Field;
        if (field != null)
        {
            field.MarkSeen(center, ahead);
            field.Near(center + Vector2.up * (ahead - behind) * 0.5f, ahead, rocks);
            foreach (SpaceRock rock in rocks)
            {
                Vector2 offset = rock.PositionAt(field.Clock) - center;
                if (offset.y < -behind || offset.y > ahead || Mathf.Abs(offset.x) > side)
                    continue;
                Color color = rock.kind == HazardKind.Fireball ? new Color(1f, 0.45f, 0.15f)
                    : rock.kind == HazardKind.Dust ? new Color(0.8f, 0.85f, 0.9f, 0.7f)
                    : rock.size >= 2.5f ? new Color(1f, 0.35f, 0.25f) : new Color(0.95f, 0.75f, 0.45f);
                float size = rock.kind == HazardKind.Dust ? 3f : Mathf.Lerp(5f, 12f, rock.size / 3.8f);
                PlaceDot(used++, offset, ahead, behind, side, color, size);

                float along = Vector2.Dot(offset, forward);
                float sideways = Mathf.Abs(Vector2.Dot(offset, new Vector2(-forward.y, forward.x)));
                if (rock.kind != HazardKind.Dust && along > 0f && along < dangerDistance && sideways < rocket.Radius + rock.size * 0.5f + 1f)
                    danger = true;
            }
        }

        foreach (SkyCoin coin in SkyCoin.All)
        {
            if (coin == null)
                continue;
            Vector2 offset = (Vector2)coin.transform.position - center;
            if (offset.y < -behind || offset.y > ahead || Mathf.Abs(offset.x) > side)
                continue;
            // Coins gold, gems light blue, fuel refills green (and a bit bigger)
            Color color = coin.kind == SkyThing.Gem ? new Color(0.5f, 0.95f, 1f, 0.95f) : coin.kind == SkyThing.Refill ? new Color(0.45f, 1f, 0.5f, 0.95f) : new Color(1f, 0.85f, 0.2f, 0.85f);
            PlaceDot(used++, offset, ahead, behind, side, color, coin.kind == SkyThing.Coin ? 4f : 6f);
        }
        for (int i = used; i < dots.Count; i++)
            dots[i].enabled = false;

        bool flash = danger && Mathf.FloorToInt(Time.time * 8f) % 2 == 0;
        radarBack.color = flash ? new Color(1f, 0.45f, 0.45f) : Color.white;
        radarTitle.color = danger ? new Color(1f, 0.45f, 0.4f) : RadarGreen;
        beepTimer -= Time.deltaTime;
        if (danger && beepTimer <= 0f && rocket.Flying && !rocket.Crashed)
        {
            beepTimer = 0.8f;
            Sfx.Play(Sfx.Get("beep") != null ? "beep" : "click", 0.5f);
        }
    }

    void PlaceDot(int index, Vector2 offset, float ahead, float behind, float side, Color color, float size)
    {
        while (dots.Count <= index)
        {
            Image dot = UIKit.Image(radarArea, "Blip", Color.white);
            dot.sprite = dotSprite;
            dots.Add(dot);
        }
        Image blip = dots[index];
        blip.enabled = true;
        blip.color = color;
        blip.rectTransform.anchorMin = blip.rectTransform.anchorMax = new Vector2(0.5f + offset.x / side * 0.5f, (offset.y + behind) / (ahead + behind));
        blip.rectTransform.sizeDelta = new Vector2(size, size);
    }
}
