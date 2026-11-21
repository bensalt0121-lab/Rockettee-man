/*********************************************************************************************
 * COMPONENT OF: none (shared data used by the whole game)
 * REQUIRED DEPENDENCIES: sprites in Assets/Resources/Sprites (colored boxes are used if missing)
 * DESCRIPTION: Every rocket part you can build with and every upgrade in the shop: price,
 *              weight, push, how much cola it holds (in litres), how many hits a part can
 *              take, how big it is on the grid, and from which stage it is sold
 *              (stage 1 = Earth to Moon, 2 = Moon to Mars, 3 = Mars to the Sun).
 *              Change the numbers here to balance the game.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.3
 * VERSION 1.1: Crates are full of spare cola (colas touching them spray longer).
 * VERSION 1.2: More parts (tanks, Mentos booster, wing, coin magnet, titanium crate, bubble
 *              shield, cooler, heat shield) and more upgrades (8 in total).
 * VERSION 1.3: Cola is measured in litres. Stronger colas. Big parts that fill several grid
 *              cells (Giant Tank, Mega Cola, Big Wing, Big Nose Cone). Nitrogen engine with
 *              nitrogen tanks and batteries, oxygen tanks. Bubble shield, heat shield, cooler
 *              and Mentos are now upgrades (they took too much room on the grid), plus the
 *              radar and the meteor zapper.
 *********************************************************************************************/
using UnityEngine;

// New parts are always added at the END so old saves still work
public enum PartType
{
    Seat, Cola, BigCola, Crate, MetalCrate, Fin, Nose,
    Tank, BigTank, TitaniumCrate, Cooler, HeatShield, Mentos, Wing, Magnet, BubbleShield,
    GiantTank, MegaCola, BigWing, BigNose, NitroEngine, NitroTank, Battery, OxygenTank
}

// New upgrades are always added at the END so old saves still work
public enum UpgradeType
{
    Thrust, Fuel, Grid, Helmet, LuckyCoins, Steering, Sponsor, ToughCrates,
    Bubble, HeatShield, IceBox, Mentos, Radar, Zapper
}

public class PartInfo
{
    public PartType type;
    public string name;
    // File name in Assets/Resources/Sprites (without .png)
    public string sprite;
    // Color of the box that is drawn if the sprite is missing
    public Color color;
    public int price;
    // Every one you already own makes the next one cost this much more (1.2 = 20% more)
    public float priceGrowth = 1.1f;
    public float mass;
    // Size on the build grid in cells
    public int width = 1;
    public int height = 1;
    // Push while spraying (colas)
    public float thrust;
    // Litres of cola in its own bottle
    public float litres;
    // Litres it sprays per second
    public float burn = 0.3f;
    // How many hits the part can take
    public int hits = 1;
    // Less spinning (fins, wings)
    public float stability;
    // Less air drag, 0 to 1 (nose cones)
    public float dragCut;
    // Less gravity while flying, 0 to 1 (wings)
    public float lift;
    // Crates are full of spare cola: every cola touching this part (on its left, right or
    // top) gets this many more litres
    public float fuelBonus;
    // Tanks: litres of spare cola that all colas can drink when their own bottle is empty
    public float tankLitres;
    // Nitrogen tank: seconds of nitrogen boost. Battery: seconds of electricity.
    public float nitrogen;
    public float power;
    // Nitrogen engine: all colas push this many times harder (needs nitrogen and electricity)
    public float nitroBoost;
    // Oxygen tank: seconds of extra air for the pilot (Moon and Mars stages)
    public float oxygen;
    // Coin magnet: pulls coins from this far away (units)
    public float magnetRange;
    // Counts as a crate for the Tougher Crates upgrade
    public bool isCrate;
    // Only one of these on a rocket (seat, nitrogen engine)
    public bool onlyOne;
    // Old parts that became upgrades: not sold and not on the grid any more
    public bool retired;
    // First stage this part is sold in (0 = stage 1)
    public int unlockStage;
    public string description;

    public bool IsEngine => thrust > 0f;
    public bool HoldsCola => IsEngine || tankLitres > 0f;
    public bool IsBig => width > 1 || height > 1;
}

public class UpgradeInfo
{
    public UpgradeType type;
    public string name;
    public string description;
    // Picture next to the name in the shop
    public string sprite;
    // One price per level
    public int[] prices;
    // First stage this upgrade is sold in (0 = stage 1)
    public int unlockStage;
}

public static class PartCatalog
{
    // Same order as PartType
    public static readonly PartInfo[] Parts =
    {
        new PartInfo { type = PartType.Seat, name = "Seat", sprite = "seat", color = new Color(0.75f, 0.25f, 0.2f),
            price = 10, priceGrowth = 1f, mass = 1.5f, hits = 2, onlyOne = true, description = "You sit here. Two hits and you crash!" },
        new PartInfo { type = PartType.Cola, name = "Cola", sprite = "cola", color = new Color(0.85f, 0.1f, 0.1f),
            price = 22, priceGrowth = 1.12f, mass = 0.6f, thrust = 40f, litres = 1f, description = "Engine with 1 L of cola. Hold Space to spray." },
        new PartInfo { type = PartType.BigCola, name = "2L Cola", sprite = "cola_big", color = new Color(0.55f, 0.05f, 0.08f),
            price = 100, priceGrowth = 1.12f, mass = 1.1f, thrust = 64f, litres = 2f, description = "Bigger engine: more push and 2 L of cola." },
        new PartInfo { type = PartType.Crate, name = "Crate", sprite = "crate", color = new Color(0.65f, 0.45f, 0.2f),
            price = 8, priceGrowth = 1.04f, mass = 0.25f, fuelBonus = 0.4f, isCrate = true, description = "Spare cola: colas touching it get +0.4 L. Blocks 1 hit." },
        new PartInfo { type = PartType.MetalCrate, name = "Metal Crate", sprite = "crate_metal", color = new Color(0.55f, 0.6f, 0.65f),
            price = 30, priceGrowth = 1.04f, mass = 0.6f, hits = 3, fuelBonus = 0.4f, isCrate = true, description = "Spare cola too, and strong: blocks 3 hits." },
        new PartInfo { type = PartType.Fin, name = "Fin", sprite = "fin", color = new Color(0.9f, 0.3f, 0.2f),
            price = 15, mass = 0.3f, stability = 2f, description = "Stops your rocket from spinning." },
        new PartInfo { type = PartType.Nose, name = "Nose Cone", sprite = "nose", color = new Color(0.95f, 0.95f, 0.95f),
            price = 40, priceGrowth = 1.3f, mass = 0.4f, dragCut = 0.4f, description = "Cuts through the air: 40% less drag." },

        // Tanks feed every cola through pipes once the cola's own bottle is empty
        new PartInfo { type = PartType.Tank, name = "Cola Tank", sprite = "tank", color = new Color(0.8f, 0.15f, 0.15f),
            price = 120, priceGrowth = 1.1f, mass = 0.5f, tankLitres = 2f, description = "2 L of spare cola for all your colas." },
        new PartInfo { type = PartType.BigTank, name = "4L Tank", sprite = "tank_big", color = new Color(0.5f, 0.06f, 0.08f),
            price = 300, priceGrowth = 1.1f, mass = 0.9f, hits = 2, tankLitres = 4f, description = "4 L of spare cola. Takes 2 hits." },

        // Stage 2 (Moon to Mars): space junk flies around
        new PartInfo { type = PartType.TitaniumCrate, name = "Titanium", sprite = "crate_titanium", color = new Color(0.45f, 0.55f, 0.7f),
            price = 250, priceGrowth = 1.05f, mass = 0.5f, hits = 6, fuelBonus = 0.4f, isCrate = true, unlockStage = 1, description = "Space armor: blocks 6 hits. Spare cola inside too." },

        // These are upgrades now (they took too much room on the grid)
        new PartInfo { type = PartType.Cooler, name = "Cooler", sprite = "cooler", color = new Color(0.3f, 0.6f, 0.95f), retired = true, mass = 0.4f },
        new PartInfo { type = PartType.HeatShield, name = "Heat Shield", sprite = "heat_shield", color = new Color(1f, 0.6f, 0.15f), retired = true, mass = 0.6f },
        new PartInfo { type = PartType.Mentos, name = "Mentos", sprite = "mentos", color = new Color(0.95f, 0.95f, 0.85f), retired = true, mass = 0.4f },

        new PartInfo { type = PartType.Wing, name = "Wing", sprite = "wing", color = new Color(0.85f, 0.85f, 0.9f),
            price = 50, priceGrowth = 1.08f, mass = 0.3f, stability = 1f, lift = 0.05f, description = "Less spinning and a little lift (5% less gravity)." },
        new PartInfo { type = PartType.Magnet, name = "Coin Magnet", sprite = "magnet", color = new Color(0.85f, 0.2f, 0.25f),
            price = 80, priceGrowth = 1.2f, mass = 0.4f, magnetRange = 6f, description = "Pulls coins into your rocket from far away." },
        new PartInfo { type = PartType.BubbleShield, name = "Bubble", sprite = "bubble_shield", color = new Color(0.5f, 0.85f, 1f), retired = true, mass = 0.5f },

        // Big parts: they fill more than one cell of the grid
        new PartInfo { type = PartType.GiantTank, name = "Giant Tank", sprite = "giant_tank", color = new Color(0.7f, 0.12f, 0.12f),
            price = 1200, priceGrowth = 1.15f, mass = 3f, width = 1, height = 3, hits = 4, tankLitres = 64f, unlockStage = 1,
            description = "1 wide, 3 tall. 64 L of spare cola for all your colas!" },
        new PartInfo { type = PartType.MegaCola, name = "Mega Cola", sprite = "cola_mega", color = new Color(0.6f, 0.05f, 0.05f),
            price = 1500, priceGrowth = 1.2f, mass = 4f, width = 3, height = 2, hits = 3, thrust = 520f, litres = 6f, burn = 8f, unlockStage = 1,
            description = "3 wide, 2 tall. HUGE push, but sprays 8 L every second. Feed it with tanks!" },
        new PartInfo { type = PartType.BigWing, name = "Big Wing", sprite = "wing_big", color = new Color(0.8f, 0.8f, 0.88f),
            price = 180, priceGrowth = 1.1f, mass = 1f, width = 2, height = 2, hits = 2, stability = 3f, lift = 0.12f,
            description = "2x2. Much less spinning and more lift (12% less gravity)." },
        new PartInfo { type = PartType.BigNose, name = "Big Nose Cone", sprite = "nose_big", color = new Color(0.92f, 0.92f, 0.95f),
            price = 220, priceGrowth = 1.3f, mass = 1.2f, width = 3, height = 2, hits = 2, dragCut = 0.6f,
            description = "3 wide, 2 tall. 60% less drag for wide rockets." },

        // Nitrogen boost: needs the engine, a nitrogen tank AND a battery on the rocket
        new PartInfo { type = PartType.NitroEngine, name = "Nitro Engine", sprite = "nitro_engine", color = new Color(0.55f, 0.8f, 1f),
            price = 700, priceGrowth = 1.2f, mass = 0.6f, nitroBoost = 1.7f, onlyOne = true, unlockStage = 1,
            description = "All colas push x1.7 while you spray! Needs a Nitrogen Tank and a Battery." },
        new PartInfo { type = PartType.NitroTank, name = "Nitrogen Tank", sprite = "nitro_tank", color = new Color(0.35f, 0.55f, 0.95f),
            price = 220, priceGrowth = 1.12f, mass = 0.5f, nitrogen = 12f, unlockStage = 1,
            description = "12 seconds of nitrogen for the Nitro Engine." },
        new PartInfo { type = PartType.Battery, name = "Battery", sprite = "battery", color = new Color(0.95f, 0.8f, 0.2f),
            price = 160, priceGrowth = 1.12f, mass = 0.4f, power = 20f, unlockStage = 1,
            description = "20 seconds of electricity for the Nitro Engine." },
        new PartInfo { type = PartType.OxygenTank, name = "Oxygen Tank", sprite = "oxygen_tank", color = new Color(0.4f, 0.85f, 0.5f),
            price = 120, priceGrowth = 1.1f, mass = 0.4f, oxygen = 15f, unlockStage = 1,
            description = "+15 seconds of air. There is no air on the way to Mars and the Sun!" },
    };

    // Balance tested with a flight simulator: the first rocket (seat, 2 colas, 2 crates next to
    // them) reaches about 150 m; 6 colas, 6 crates and a nose cone reach the Moon. That rocket
    // only gets about half way to Mars, so you need tanks and upgrades; the Sun needs even
    // more, plus heat protection.
    // Same order as UpgradeType
    public static readonly UpgradeInfo[] Upgrades =
    {
        new UpgradeInfo { type = UpgradeType.Thrust, name = "Shake It Harder", sprite = "spray", description = "+17% push for every cola",
            prices = new[] { 80, 170, 340, 640, 1000, 1700, 2500, 3800 } },
        new UpgradeInfo { type = UpgradeType.Fuel, name = "Bigger Bottles", sprite = "cola_big", description = "+22% more cola in colas and tanks",
            prices = new[] { 70, 150, 300, 600, 950, 1500, 2400, 3600 } },
        new UpgradeInfo { type = UpgradeType.Grid, name = "Bigger Launch Pad", sprite = "launch_pad", description = "More room to build",
            prices = new[] { 130, 380, 1250 } },
        new UpgradeInfo { type = UpgradeType.Helmet, name = "Space Helmet", sprite = "seat", description = "Your seat survives one more hit, +4 s of air",
            prices = new[] { 340, 1000 }, unlockStage = 1 },
        new UpgradeInfo { type = UpgradeType.LuckyCoins, name = "Lucky Coins", sprite = "coin", description = "+30% money from every coin",
            prices = new[] { 85, 210, 500 } },
        new UpgradeInfo { type = UpgradeType.Steering, name = "Better Steering", sprite = "fin", description = "+25% faster turning with A/D",
            prices = new[] { 70, 170, 380 } },
        new UpgradeInfo { type = UpgradeType.Sponsor, name = "Sponsor Deal", sprite = "sign_launch", description = "+15% money for every meter",
            prices = new[] { 130, 340, 760, 1700 } },
        new UpgradeInfo { type = UpgradeType.ToughCrates, name = "Tougher Crates", sprite = "crate_metal", description = "Every crate takes 1 more hit",
            prices = new[] { 250, 760 }, unlockStage = 1 },

        new UpgradeInfo { type = UpgradeType.Bubble, name = "Bubble Shield", sprite = "bubble_shield", description = "A bubble around your rocket blocks hits. +1 bubble per level",
            prices = new[] { 300, 750, 1600 } },
        new UpgradeInfo { type = UpgradeType.HeatShield, name = "Heat Shield", sprite = "heat_shield", description = "Your rocket heats up 20% slower near the Sun",
            prices = new[] { 300, 650, 1300 }, unlockStage = 2 },
        new UpgradeInfo { type = UpgradeType.IceBox, name = "Ice Box", sprite = "cooler", description = "Keeps your cola cold: it boils away a lot less near the Sun",
            prices = new[] { 250, 600, 1200 }, unlockStage = 2 },
        new UpgradeInfo { type = UpgradeType.Mentos, name = "Mentos", sprite = "mentos", description = "SHIFT in flight: x2 push for 2.5 s (uses cola x1.5). +1 Mentos per flight per level",
            prices = new[] { 60, 220, 550 } },
        new UpgradeInfo { type = UpgradeType.Radar, name = "Long Radar", sprite = "radar", description = "Your radar sees meteors farther ahead",
            prices = new[] { 120, 400 } },
        new UpgradeInfo { type = UpgradeType.Zapper, name = "Meteor Zapper", sprite = "zapper", description = "A laser zaps meteors in front of you. Faster every level",
            prices = new[] { 450, 1100, 2400 } },
    };

    // Build grid width and height for each Bigger Launch Pad level
    public static readonly int[] GridSizes = { 5, 7, 9, 11 };

    public const float ThrustPerLevel = 0.17f;
    public const float FuelPerLevel = 0.22f;
    public const float CoinsPerLevel = 0.3f;
    public const float SteeringPerLevel = 0.25f;
    public const float SponsorPerLevel = 0.15f;

    // Bubble shield: seconds for one bubble to come back, for each level
    public static readonly float[] BubbleRecharge = { 8f, 8f, 7f, 6f };
    // Heat shield: how much slower you heat up per level
    public const float HeatCutPerLevel = 0.2f;
    // Ice box: how much less cola boils away, for each level (1 = none)
    public static readonly float[] IceBoxCut = { 0f, 0.35f, 0.7f, 1f };
    // Mentos: how long one lasts, how much harder colas push and how much faster they spray
    public const float MentosTime = 2.5f;
    public const float MentosPush = 2f;
    public const float MentosBurn = 1.5f;
    // Radar: meters it sees ahead for each Long Radar level
    public static readonly float[] RadarRange = { 80f, 120f, 170f };
    // Meteor zapper: seconds between zaps for each level (0 = no zapper) and how far it reaches
    public static readonly float[] ZapperWait = { 0f, 4f, 2.8f, 1.8f };
    public const float ZapperRange = 22f;
    // Air for the pilot (Moon and Mars stages): seconds in the seat, more per helmet level
    public const float BaseOxygen = 12f;
    public const float OxygenPerHelmet = 4f;

    public static int Count => Parts.Length;

    public static PartInfo Get(PartType type)
    {
        return Parts[(int)type];
    }

    public static UpgradeInfo Get(UpgradeType type)
    {
        return Upgrades[(int)type];
    }
}
