/*********************************************************************************************
 * COMPONENT OF: none (shared data used by the whole game)
 * REQUIRED DEPENDENCIES: none
 * DESCRIPTION: The world you fly through, in one long climb from the Earth's ground:
 *                   0 m   the yard on Earth
 *               4,000 m   the air gets too thin to breathe (you need oxygen)
 *              10,000 m   space starts (meteors from here on)
 *              20,000 m   you pass Mars
 *             100,000 m   the Sun (the end of the game)
 *              Also the simple "real world" physics: gravity gets weaker the higher you are,
 *              the air gets thinner (less drag), and the colors of the sky and the light.
 *              (Not exactly like real life, but it works the same way and is easy to change.)
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: One long climb (Earth -> space -> Mars -> Sun) instead of three stages.
 *********************************************************************************************/
using UnityEngine;

public static class World
{
    // ---------- Heights (meters) ----------
    public const float OxygenHeight = 4000f;
    public const float SpaceHeight = 10000f;
    public const float MarsHeight = 20000f;
    public const float SunHeight = 100000f;
    // It starts to get hot from here on (near the Sun)
    public const float HeatHeight = 60000f;

    // ---------- Physics ----------
    // Gravity on the ground (m/s^2). Higher up it gets weaker, but never below GravityMin of it.
    // (Real Earth is 9.81; 7 makes the first flights less hard. Change it here.)
    public const float Gravity = 7f;
    public const float GravityRadius = 60000f;
    public const float GravityMin = 0.3f;
    // The air halves about every 2,800 m (thinner air = less drag)
    public const float AirScale = 4000f;
    // Drag = AirDrag x air thickness x width x shape x speed^2
    public const float AirDrag = 0.02f;

    // How strong gravity is at this height (1 = like on the ground)
    public static float GravityFactor(float height)
    {
        float f = 1f / Mathf.Pow(1f + Mathf.Max(0f, height) / GravityRadius, 2f);
        return Mathf.Max(GravityMin, f);
    }

    // How thick the air is at this height (1 = on the ground, almost 0 in space)
    public static float AirDensity(float height)
    {
        return Mathf.Exp(-Mathf.Max(0f, height) / AirScale);
    }

    // ---------- Places ----------
    public static string ZoneName(float height)
    {
        if (height < 1500f) return "Lower sky";
        if (height < OxygenHeight) return "Upper sky";
        if (height < SpaceHeight) return "Thin air (no oxygen)";
        if (height < MarsHeight) return "Space";
        if (height < HeatHeight) return "Deep space (past Mars)";
        return "Near the Sun (hot!)";
    }

    // One-time money bonus the first time you get past each height
    public static readonly (float height, string name, int bonus)[] Milestones =
    {
        (250f, "250 m", 30), (500f, "500 m", 60), (1000f, "1,000 m", 120), (2000f, "2,000 m", 200),
        (4000f, "4,000 m (no more air!)", 300), (7000f, "7,000 m", 500), (10000f, "SPACE (10,000 m)", 1000),
        (15000f, "15,000 m", 1500), (20000f, "MARS (20,000 m)", 3000), (35000f, "35,000 m", 4000),
        (50000f, "50,000 m", 6000), (75000f, "75,000 m", 9000), (100000f, "THE SUN (100,000 m)", 20000),
    };

    // ---------- Colors by height ----------
    // Sky color at the bottom and top of the screen, from the evening sky on the ground,
    // through deep blue, to black space, a red glow near Mars and an orange glow near the Sun
    static readonly (float height, Color bottom, Color top)[] Sky =
    {
        (0f, new Color(1f, 0.62f, 0.42f), new Color(0.28f, 0.36f, 0.72f)),
        (1500f, new Color(0.95f, 0.7f, 0.6f), new Color(0.2f, 0.32f, 0.7f)),
        (4000f, new Color(0.35f, 0.45f, 0.85f), new Color(0.08f, 0.12f, 0.4f)),
        (9000f, new Color(0.08f, 0.1f, 0.3f), new Color(0.02f, 0.02f, 0.08f)),
        (12000f, new Color(0.03f, 0.03f, 0.09f), new Color(0.01f, 0.01f, 0.03f)),
        (20000f, new Color(0.12f, 0.04f, 0.05f), new Color(0.02f, 0.01f, 0.03f)),
        (30000f, new Color(0.03f, 0.03f, 0.08f), new Color(0.01f, 0.01f, 0.03f)),
        (70000f, new Color(0.12f, 0.06f, 0.04f), new Color(0.02f, 0.01f, 0.03f)),
        (100000f, new Color(1f, 0.55f, 0.2f), new Color(0.6f, 0.2f, 0.08f)),
    };

    // The light on everything: warm evening light on the ground, dim blue in space, bright
    // orange near the Sun
    static readonly (float height, Color color, float intensity)[] Light =
    {
        (0f, new Color(1f, 0.86f, 0.74f), 0.85f),
        (4000f, new Color(0.85f, 0.9f, 1f), 0.9f),
        (10000f, new Color(0.7f, 0.75f, 1f), 0.7f),
        (20000f, new Color(1f, 0.8f, 0.75f), 0.72f),
        (60000f, new Color(1f, 0.85f, 0.7f), 0.8f),
        (100000f, new Color(1f, 0.7f, 0.45f), 1.25f),
    };

    public static void SkyColors(float height, out Color bottom, out Color top)
    {
        for (int i = 0; i < Sky.Length - 1; i++)
        {
            if (height <= Sky[i + 1].height)
            {
                float t = Mathf.InverseLerp(Sky[i].height, Sky[i + 1].height, height);
                bottom = Color.Lerp(Sky[i].bottom, Sky[i + 1].bottom, t);
                top = Color.Lerp(Sky[i].top, Sky[i + 1].top, t);
                return;
            }
        }
        bottom = Sky[Sky.Length - 1].bottom;
        top = Sky[Sky.Length - 1].top;
    }

    public static void LightAt(float height, out Color color, out float intensity)
    {
        for (int i = 0; i < Light.Length - 1; i++)
        {
            if (height <= Light[i + 1].height)
            {
                float t = Mathf.InverseLerp(Light[i].height, Light[i + 1].height, height);
                color = Color.Lerp(Light[i].color, Light[i + 1].color, t);
                intensity = Mathf.Lerp(Light[i].intensity, Light[i + 1].intensity, t);
                return;
            }
        }
        color = Light[Light.Length - 1].color;
        intensity = Light[Light.Length - 1].intensity;
    }

    // "12,345 m" or "12.3 km"
    public static string Meters(float meters)
    {
        if (meters >= 10000f)
            return (meters / 1000f).ToString("0.0") + " km";
        return Mathf.RoundToInt(meters).ToString("N0") + " m";
    }
}
