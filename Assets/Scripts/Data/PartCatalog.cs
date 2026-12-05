/*********************************************************************************************
 * COMPONENT OF: none (shared data used by the whole game)
 * REQUIRED DEPENDENCIES: sprites in Assets/Resources/Sprites (colored boxes are used if missing),
 *                        Research (which research unlocks each part and upgrade)
 * DESCRIPTION: Every rocket part you can build with and every upgrade the factory makes:
 *              price, weight, push, fuel, how many hits it takes, how big it is on the grid,
 *              and which research you need first. You start with only the seat and the cola.
 *              Fuel weighs something (cola 0.5 kg per litre, rocket fuel 0.8 kg), so a full
 *              rocket is heavy and gets faster as it burns its fuel, like a real rocket.
 *              Change the numbers here to balance the game.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: Rewritten for the long climb: rocket fuel engines and tanks, pipes, research.
 *********************************************************************************************/
using UnityEngine;

public enum PartType
{
    Seat, Cola, BigCola, Crate, MetalCrate, Titanium, Fin, Wing, BigWing, Nose, BigNose,
    ColaTank, BigColaTank, FuelEngine, FuelTank, BigFuelTank, GiantTank, MegaEngine,
    NitroEngine, NitroTank, Battery, OxygenTank, Magnet
}

public enum FuelKind { None, Cola, Rocket }

public enum UpgradeType
{
    Thrust, Fuel, BuildSpace, Steering, LuckyCoins, Sponsor, Helmet, ToughCrates,
    Bubble, Mentos, Radar, Zapper, HeatShield, IceBox, FishingRod
}

public class PartInfo
{
    public PartType type;
    public string name;
    public string sprite;
    public Color color;
    public int price;
    // Every one you already own makes the next one cost this much more (1.1 = 10% more)
    public float priceGrowth = 1.08f;
    // Weight without fuel (kg)
    public float mass;
    // Size on the build grid in cells
    public int width = 1;
    public int height = 1;
    // Engines: push (newtons), which fuel, litres in its own bottle, litres used per second
    public float thrust;
    public FuelKind fuel;
    public float litres;
    public float burn;
    // Tanks: litres of fuel for the engines they are piped to
    public float tankLitres;
    public int hits = 1;
    // Less spinning (fins, wings) and less gravity (wings)
    public float stability;
    public float lift;
    // Nose cones: the rocket's air drag is multiplied by this (smaller = less drag)
    public float shape = 1f;
    // Nitro engine, nitrogen tank, battery, oxygen tank, coin magnet
    public float nitroBoost;
    public float nitrogen;
    public float power;
    public float oxygen;
    public float magnetRange;
    public bool isCrate;
    public bool onlyOne;
    // Research you need before the factory can make it ("" = from the start)
    public string research = "";
    public string description;

    public bool IsEngine => thrust > 0f;
    public bool IsTank => tankLitres > 0f;
    public bool IsBig => width > 1 || height > 1;
}

public class UpgradeInfo
{
    public UpgradeType type;
    public string name;
    public string sprite;
    public string description;
    public int[] prices;
    public string research = "";
}

public static class PartCatalog
{
    // Kilograms per litre
    public const float ColaWeight = 0.5f;
    public const float RocketFuelWeight = 0.8f;

    public static float FuelWeight(FuelKind kind) => kind == FuelKind.Rocket ? RocketFuelWeight : kind == FuelKind.Cola ? ColaWeight : 0f;

    // Same order as PartType
    public static readonly PartInfo[] Parts =
    {
        new PartInfo { type = PartType.Seat, name = "Seat", sprite = "seat", color = new Color(0.75f, 0.25f, 0.2f), price = 10, priceGrowth = 1f,
            mass = 2f, hits = 2, onlyOne = true, description = "You sit here. Two hits and you crash!" },
        new PartInfo { type = PartType.Cola, name = "Cola", sprite = "cola", color = new Color(0.85f, 0.1f, 0.1f), price = 15, priceGrowth = 1.06f,
            mass = 0.4f, thrust = 30f, fuel = FuelKind.Cola, litres = 1f, burn = 0.25f, description = "Engine with 1 L of cola. Sprays for 4 s." },
        new PartInfo { type = PartType.BigCola, name = "2L Cola", sprite = "cola_big", color = new Color(0.55f, 0.05f, 0.08f), price = 70, priceGrowth = 1.06f,
            mass = 0.7f, thrust = 48f, fuel = FuelKind.Cola, litres = 2.5f, burn = 0.35f, research = "bigcola", description = "Bigger engine: more push, sprays for 7 s." },
        new PartInfo { type = PartType.Crate, name = "Crate", sprite = "crate", color = new Color(0.65f, 0.45f, 0.2f), price = 8, priceGrowth = 1.03f,
            mass = 0.3f, isCrate = true, research = "crates", description = "Cheap armor: blocks 1 hit." },
        new PartInfo { type = PartType.MetalCrate, name = "Metal Crate", sprite = "crate_metal", color = new Color(0.55f, 0.6f, 0.65f), price = 60, priceGrowth = 1.04f,
            mass = 0.7f, hits = 3, isCrate = true, research = "metal", description = "Strong armor: blocks 3 hits." },
        new PartInfo { type = PartType.Titanium, name = "Titanium", sprite = "crate_titanium", color = new Color(0.45f, 0.55f, 0.7f), price = 900, priceGrowth = 1.05f,
            mass = 0.6f, hits = 6, isCrate = true, research = "titanium", description = "Space armor: blocks 6 hits and is light." },
        new PartInfo { type = PartType.Fin, name = "Fin", sprite = "fin", color = new Color(0.9f, 0.3f, 0.2f), price = 20,
            mass = 0.3f, stability = 2f, research = "fins", description = "Keeps the rocket pointing where it flies." },
        new PartInfo { type = PartType.Wing, name = "Wing", sprite = "wing", color = new Color(0.85f, 0.85f, 0.9f), price = 60,
            mass = 0.35f, stability = 1f, lift = 0.05f, research = "wings", description = "Steadier, and a little lift in the air." },
        new PartInfo { type = PartType.BigWing, name = "Big Wing", sprite = "wing_big", color = new Color(0.8f, 0.8f, 0.88f), price = 1200,
            mass = 1.1f, width = 2, height = 2, hits = 2, stability = 3f, lift = 0.12f, research = "bigaero", description = "2x2. Much steadier, more lift." },
        new PartInfo { type = PartType.Nose, name = "Nose Cone", sprite = "nose", color = new Color(0.95f, 0.95f, 0.95f), price = 80, priceGrowth = 1.3f,
            mass = 0.4f, shape = 0.55f, research = "nose", description = "Cuts through the air: 45% less drag. Put it on top!" },
        new PartInfo { type = PartType.BigNose, name = "Big Nose Cone", sprite = "nose_big", color = new Color(0.92f, 0.92f, 0.95f), price = 1500, priceGrowth = 1.3f,
            mass = 1.2f, width = 3, height = 2, hits = 2, shape = 0.4f, research = "bigaero", description = "3x2. 60% less drag for wide rockets." },
        new PartInfo { type = PartType.ColaTank, name = "Cola Tank", sprite = "tank", color = new Color(0.8f, 0.15f, 0.15f), price = 120,
            mass = 0.5f, fuel = FuelKind.Cola, tankLitres = 4f, research = "tanks", description = "4 L of cola. Pipe it to your colas!" },
        new PartInfo { type = PartType.BigColaTank, name = "Big Cola Tank", sprite = "tank_big", color = new Color(0.5f, 0.06f, 0.08f), price = 400,
            mass = 0.9f, hits = 2, fuel = FuelKind.Cola, tankLitres = 10f, research = "bigtanks", description = "10 L of cola for the colas it is piped to." },
        new PartInfo { type = PartType.FuelEngine, name = "Fuel Engine", sprite = "fuel_engine", color = new Color(0.6f, 0.62f, 0.68f), price = 400, priceGrowth = 1.1f,
            mass = 0.8f, thrust = 140f, fuel = FuelKind.Rocket, burn = 0.5f, research = "fuel", description = "Real rocket engine: big push. Needs a fuel tank piped to it." },
        new PartInfo { type = PartType.FuelTank, name = "Fuel Tank", sprite = "fuel_tank", color = new Color(0.95f, 0.6f, 0.2f), price = 250,
            mass = 0.6f, fuel = FuelKind.Rocket, tankLitres = 6f, research = "fuel", description = "6 L of rocket fuel for the engines it is piped to." },
        new PartInfo { type = PartType.BigFuelTank, name = "Big Fuel Tank", sprite = "fuel_tank", color = new Color(0.9f, 0.45f, 0.15f), price = 900,
            mass = 1.2f, hits = 2, fuel = FuelKind.Rocket, tankLitres = 16f, research = "bigtanks", description = "16 L of rocket fuel." },
        new PartInfo { type = PartType.GiantTank, name = "Giant Tank", sprite = "giant_tank", color = new Color(0.7f, 0.12f, 0.12f), price = 6000, priceGrowth = 1.15f,
            mass = 3f, width = 1, height = 3, hits = 4, fuel = FuelKind.Rocket, tankLitres = 64f, research = "giant", description = "1x3. 64 L of rocket fuel!" },
        new PartInfo { type = PartType.MegaEngine, name = "Mega Engine", sprite = "cola_mega", color = new Color(0.6f, 0.05f, 0.05f), price = 20000, priceGrowth = 1.2f,
            mass = 4f, width = 3, height = 2, hits = 3, thrust = 600f, fuel = FuelKind.Rocket, burn = 3f, research = "mega",
            description = "3x2. Huge push, but drinks 3 L of rocket fuel every second." },
        new PartInfo { type = PartType.NitroEngine, name = "Nitro Engine", sprite = "nitro_engine", color = new Color(0.55f, 0.8f, 1f), price = 4000, priceGrowth = 1.2f,
            mass = 0.6f, nitroBoost = 1.7f, onlyOne = true, research = "nitro", description = "All engines push x1.7 while you spray. Needs a Nitrogen Tank and a Battery." },
        new PartInfo { type = PartType.NitroTank, name = "Nitrogen Tank", sprite = "nitro_tank", color = new Color(0.35f, 0.55f, 0.95f), price = 800,
            mass = 0.5f, nitrogen = 12f, research = "nitro", description = "12 seconds of nitrogen for the Nitro Engine." },
        new PartInfo { type = PartType.Battery, name = "Battery", sprite = "battery", color = new Color(0.95f, 0.8f, 0.2f), price = 600,
            mass = 0.4f, power = 20f, research = "nitro", description = "20 seconds of electricity for the Nitro Engine." },
        new PartInfo { type = PartType.OxygenTank, name = "Oxygen Tank", sprite = "oxygen_tank", color = new Color(0.4f, 0.85f, 0.5f), price = 300,
            mass = 0.4f, oxygen = 60f, research = "oxygen", description = "+60 s of air. There is no air above 4,000 m!" },
        new PartInfo { type = PartType.Magnet, name = "Coin Magnet", sprite = "magnet", color = new Color(0.85f, 0.2f, 0.25f), price = 300, priceGrowth = 1.2f,
            mass = 0.4f, magnetRange = 8f, research = "magnet", description = "Pulls coins into your rocket." },
    };

    // Same order as UpgradeType
    public static readonly UpgradeInfo[] Upgrades =
    {
        new UpgradeInfo { type = UpgradeType.Thrust, name = "Shake It Harder", sprite = "spray", description = "+15% push for every engine",
            prices = new[] { 120, 300, 650, 1300, 2400, 4200, 7000, 11000 } },
        new UpgradeInfo { type = UpgradeType.Fuel, name = "Bigger Bottles", sprite = "cola_big", description = "+20% fuel in every engine and tank",
            prices = new[] { 100, 260, 560, 1100, 2000, 3500, 6000, 9500 } },
        new UpgradeInfo { type = UpgradeType.BuildSpace, name = "Big Hangar", sprite = "launch_pad", description = "Build 7 wide and as tall as you like",
            prices = new[] { 1000 } },
        new UpgradeInfo { type = UpgradeType.Steering, name = "Better Steering", sprite = "fin", description = "+25% faster turning",
            prices = new[] { 100, 300, 700 } },
        new UpgradeInfo { type = UpgradeType.LuckyCoins, name = "Lucky Coins", sprite = "coin", description = "+30% money from coins",
            prices = new[] { 150, 450, 1200 } },
        new UpgradeInfo { type = UpgradeType.Sponsor, name = "Sponsor Deal", sprite = "sign_launch", description = "+15% money for every meter",
            prices = new[] { 300, 900, 2500, 6000 } },
        new UpgradeInfo { type = UpgradeType.Helmet, name = "Space Helmet", sprite = "oxygen_tank", description = "The seat takes 1 more hit, +15 s of air",
            prices = new[] { 1500, 4000 }, research = "oxygen" },
        new UpgradeInfo { type = UpgradeType.ToughCrates, name = "Tougher Crates", sprite = "crate_metal", description = "Every crate takes 1 more hit",
            prices = new[] { 800, 2400 }, research = "metal" },
        new UpgradeInfo { type = UpgradeType.Bubble, name = "Bubble Shield", sprite = "bubble_shield", description = "A bubble blocks one hit and comes back. +1 bubble per level",
            prices = new[] { 6000, 12000, 20000 }, research = "bubble" },
        new UpgradeInfo { type = UpgradeType.Mentos, name = "Mentos", sprite = "mentos", description = "SHIFT in flight: +50% push for 3 s. +1 per flight per level",
            prices = new[] { 300, 900, 2200 }, research = "mentos" },
        new UpgradeInfo { type = UpgradeType.Radar, name = "Long Radar", sprite = "radar", description = "The radar sees farther ahead",
            prices = new[] { 3000, 8000 }, research = "radar" },
        new UpgradeInfo { type = UpgradeType.Zapper, name = "Meteor Zapper", sprite = "zapper", description = "A laser zaps meteors in front of you. Faster every level",
            prices = new[] { 8000, 16000, 30000 }, research = "zapper" },
        new UpgradeInfo { type = UpgradeType.HeatShield, name = "Heat Shield", sprite = "heat_shield", description = "Heats up 20% slower near the Sun",
            prices = new[] { 10000, 20000, 35000 }, research = "heat" },
        new UpgradeInfo { type = UpgradeType.IceBox, name = "Ice Box", sprite = "cooler", description = "Fuel boils away less near the Sun",
            prices = new[] { 8000, 16000, 30000 }, research = "ice" },
        new UpgradeInfo { type = UpgradeType.FishingRod, name = "Better Fishing Rod", sprite = "rod", description = "Fish bite faster, you have more time, rare fish come more often",
            prices = new[] { 150, 500, 1500 } },
    };

    public const float ThrustPerLevel = 0.15f;
    public const float FuelPerLevel = 0.2f;
    public const float SteeringPerLevel = 0.25f;
    public const float CoinsPerLevel = 0.3f;
    public const float SponsorPerLevel = 0.15f;

    // Build grid: small at first, then the Big Hangar
    public const int SmallGridWidth = 5;
    public const int SmallGridHeight = 8;
    public const int BigGridWidth = 7;
    public const int BigGridHeight = 60;

    public static readonly float[] BubbleRecharge = { 10f, 10f, 9f, 8f };
    public const float HeatCutPerLevel = 0.2f;
    public static readonly float[] IceBoxCut = { 0f, 0.35f, 0.7f, 1f };
    public const float MentosTime = 3f;
    public const float MentosPush = 1.5f;
    public const float MentosBurn = 1.3f;
    // Radar: meters it sees ahead at least (it sees farther when you fly fast)
    public static readonly float[] RadarRange = { 300f, 500f, 800f };
    public static readonly float[] ZapperWait = { 0f, 4f, 2.8f, 1.8f };
    public const float ZapperRange = 30f;
    // Air in the seat (seconds) above 4,000 m
    public const float SeatOxygen = 20f;
    public const float OxygenPerHelmet = 15f;

    public static int Count => Parts.Length;

    public static PartInfo Get(PartType type) => Parts[(int)type];

    public static UpgradeInfo Get(UpgradeType type) => Upgrades[(int)type];

    // Seconds the factory needs to make something of this price
    public static float MakeTime(int price) => Mathf.Clamp(2f + Mathf.Sqrt(price) * 0.12f, 2f, 30f);
}
