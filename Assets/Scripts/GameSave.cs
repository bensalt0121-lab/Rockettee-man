/*********************************************************************************************
 * COMPONENT OF: none (saved data, kept in PlayerPrefs)
 * REQUIRED DEPENDENCIES: PartCatalog, Stages
 * DESCRIPTION: Everything the game remembers between plays: money, which stage you are on,
 *              your best height in each stage, which parts you own, your upgrades, the rocket
 *              you built and the parts you already picked up in the yard.
 *              Tools > Rocketee Man > Reset Saved Progress (or Settings > Reset) clears it.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.2
 * VERSION 1.1: Stages (current stage, best height and milestones per stage), helmet level.
 * VERSION 1.2: Big parts fill several cells. Old bubble shields, heat shields, coolers and
 *              Mentos you owned become levels of the new upgrades.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PlacedPart
{
    public int x;
    public int y;
    public PartType type;
}

[System.Serializable]
public class GameSave
{
    // A little money to start with
    public int money = 20;
    public int flights;
    // Level of every upgrade (index = UpgradeType)
    public int[] upgrades = new int[0];

    // Old saves kept these separately; they are moved into the upgrades list
    public int thrustLevel;
    public int fuelLevel;
    public int gridLevel;

    // Stage you are on now (0 = Earth to Moon, 1 = Moon to Mars, 2 = Mars to the Sun)
    public int stage;
    // How many stages you finished (3 = you reached the Sun)
    public int stagesCleared;
    // Best height and paid milestones for each stage
    public float[] stageBest = new float[0];
    public int[] stageMilestones = new int[0];

    // Old saves (before stages) used these; they are moved into the stage lists
    public float bestHeight;
    public int milestones;
    public bool reachedMoon;

    // How many of each part you own (index = PartType)
    public int[] owned = new int[0];
    // The rocket you built: grid position and part type
    public List<PlacedPart> layout = new List<PlacedPart>();
    // Starter parts in the yard that were already picked up
    public List<string> collected = new List<string>();

    private const string SaveKey = "RocketeeMan.Save";

    public static GameSave Load()
    {
        GameSave save = null;

        if (PlayerPrefs.HasKey(SaveKey))
        {
            try
            {
                save = JsonUtility.FromJson<GameSave>(PlayerPrefs.GetString(SaveKey));
            }
            catch (System.Exception)
            {
                save = null;
            }
        }

        if (save == null)
            save = new GameSave();

        save.FixUp();
        return save;
    }

    public static void Delete()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }

    public void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

    // Makes old or broken saves safe to use
    void FixUp()
    {
        owned = Resize(owned, PartCatalog.Count);
        stageMilestones = Resize(stageMilestones, Stages.Count);
        upgrades = Resize(upgrades, PartCatalog.Upgrades.Length);

        // Moves old upgrade levels into the upgrades list
        upgrades[(int)UpgradeType.Thrust] = Mathf.Max(upgrades[(int)UpgradeType.Thrust], thrustLevel);
        upgrades[(int)UpgradeType.Fuel] = Mathf.Max(upgrades[(int)UpgradeType.Fuel], fuelLevel);
        upgrades[(int)UpgradeType.Grid] = Mathf.Max(upgrades[(int)UpgradeType.Grid], gridLevel);
        thrustLevel = 0;
        fuelLevel = 0;
        gridLevel = 0;
        for (int i = 0; i < upgrades.Length; i++)
            upgrades[i] = Mathf.Clamp(upgrades[i], 0, PartCatalog.Upgrades[i].prices.Length);

        if (stageBest == null || stageBest.Length != Stages.Count)
        {
            float[] best = new float[Stages.Count];
            if (stageBest != null)
                System.Array.Copy(stageBest, best, Mathf.Min(stageBest.Length, best.Length));
            stageBest = best;
        }

        // Moves an old save (before stages) into stage 1
        if (bestHeight > stageBest[0])
            stageBest[0] = bestHeight;
        if (milestones > stageMilestones[0])
            stageMilestones[0] = milestones;
        if (reachedMoon && stagesCleared == 0)
        {
            stagesCleared = 1;
            stage = 1;
        }
        bestHeight = 0f;
        milestones = 0;
        reachedMoon = false;

        if (layout == null)
            layout = new List<PlacedPart>();
        if (collected == null)
            collected = new List<string>();

        layout.RemoveAll(p => p == null || (int)p.type < 0 || (int)p.type >= PartCatalog.Count);
        RetireOldParts();
        stage = Mathf.Clamp(stage, 0, Stages.Count - 1);
        stagesCleared = Mathf.Clamp(stagesCleared, 0, Stages.Count);
    }

    // Bubble shields, heat shields, coolers and Mentos used to be blocks on the grid. Now they
    // are upgrades: every one you owned becomes one level (nothing you bought is lost).
    void RetireOldParts()
    {
        (PartType part, UpgradeType upgrade)[] moves =
        {
            (PartType.BubbleShield, UpgradeType.Bubble),
            (PartType.HeatShield, UpgradeType.HeatShield),
            (PartType.Cooler, UpgradeType.IceBox),
            (PartType.Mentos, UpgradeType.Mentos),
        };
        foreach (var move in moves)
        {
            int had = owned[(int)move.part];
            if (had <= 0)
                continue;
            int maxLevel = PartCatalog.Get(move.upgrade).prices.Length;
            upgrades[(int)move.upgrade] = Mathf.Clamp(Mathf.Max(upgrades[(int)move.upgrade], had), 0, maxLevel);
            owned[(int)move.part] = 0;
        }

        layout.RemoveAll(p => PartCatalog.Get(p.type).retired);

        // Never more on the rocket than you own, and no two parts in the same cell
        List<PlacedPart> kept = new List<PlacedPart>();
        int[] used = new int[PartCatalog.Count];
        foreach (PlacedPart part in layout)
        {
            if (used[(int)part.type] >= owned[(int)part.type])
                continue;
            bool overlaps = false;
            foreach (PlacedPart other in kept)
                overlaps |= Overlap(part.type, part.x, part.y, other);
            if (overlaps)
                continue;
            kept.Add(part);
            used[(int)part.type]++;
        }
        layout = kept;
    }

    static int[] Resize(int[] values, int length)
    {
        if (values != null && values.Length == length)
            return values;
        int[] resized = new int[length];
        if (values != null)
            System.Array.Copy(values, resized, Mathf.Min(values.Length, length));
        return resized;
    }

    public StageInfo Stage => Stages.Get(stage);

    // Best height in the stage you are on now
    public float Best
    {
        get => stageBest[stage];
        set => stageBest[stage] = value;
    }

    public int Level(UpgradeType type)
    {
        return upgrades[(int)type];
    }

    public int GridSize => PartCatalog.GridSizes[Mathf.Clamp(Level(UpgradeType.Grid), 0, PartCatalog.GridSizes.Length - 1)];

    public int Owned(PartType type)
    {
        return owned[(int)type];
    }

    public int Placed(PartType type)
    {
        int count = 0;
        foreach (PlacedPart part in layout)
        {
            if (part.type == type)
                count++;
        }
        return count;
    }

    // Owned parts that are not on the rocket yet
    public int Available(PartType type)
    {
        return Owned(type) - Placed(type);
    }

    // Sold in the shop at this stage?
    public bool Unlocked(PartInfo info)
    {
        return info.unlockStage <= stage;
    }

    // The part covering this grid cell (big parts cover more than one cell), or null
    public PlacedPart At(int x, int y)
    {
        foreach (PlacedPart part in layout)
        {
            if (Covers(part, x, y))
                return part;
        }
        return null;
    }

    // A placed part's spot (x, y) is its bottom-left cell; it covers width x height cells
    public static bool Covers(PlacedPart part, int x, int y)
    {
        PartInfo info = PartCatalog.Get(part.type);
        return x >= part.x && x < part.x + info.width && y >= part.y && y < part.y + info.height;
    }

    // Would a part of this type at (x, y) share a cell with the other part?
    public static bool Overlap(PartType type, int x, int y, PlacedPart other)
    {
        PartInfo a = PartCatalog.Get(type);
        PartInfo b = PartCatalog.Get(other.type);
        return x < other.x + b.width && other.x < x + a.width && y < other.y + b.height && other.y < y + a.height;
    }

    // Every cell a placed part covers
    public static IEnumerable<Vector2Int> Cells(PlacedPart part)
    {
        PartInfo info = PartCatalog.Get(part.type);
        for (int dx = 0; dx < info.width; dx++)
        {
            for (int dy = 0; dy < info.height; dy++)
                yield return new Vector2Int(part.x + dx, part.y + dy);
        }
    }

    public bool Unlocked(UpgradeInfo info)
    {
        return info.unlockStage <= stage;
    }

    public float ThrustMultiplier => 1f + Level(UpgradeType.Thrust) * PartCatalog.ThrustPerLevel;
    public float FuelMultiplier => 1f + Level(UpgradeType.Fuel) * PartCatalog.FuelPerLevel;
    public float CoinMultiplier => 1f + Level(UpgradeType.LuckyCoins) * PartCatalog.CoinsPerLevel;
    public float SteeringMultiplier => 1f + Level(UpgradeType.Steering) * PartCatalog.SteeringPerLevel;
    public float MoneyPerMeterMultiplier => 1f + Level(UpgradeType.Sponsor) * PartCatalog.SponsorPerLevel;
    // The Moon and Mars stages pay more
    public float StageMoney => Stage.money;

    public int Bubbles => Level(UpgradeType.Bubble);
    public float BubbleRecharge => PartCatalog.BubbleRecharge[Mathf.Clamp(Bubbles, 0, PartCatalog.BubbleRecharge.Length - 1)];
    public float HeatCut => Level(UpgradeType.HeatShield) * PartCatalog.HeatCutPerLevel;
    public float BoilCut => PartCatalog.IceBoxCut[Mathf.Clamp(Level(UpgradeType.IceBox), 0, PartCatalog.IceBoxCut.Length - 1)];
    public int MentosPerFlight => Level(UpgradeType.Mentos);
    public float RadarRange => PartCatalog.RadarRange[Mathf.Clamp(Level(UpgradeType.Radar), 0, PartCatalog.RadarRange.Length - 1)];
    public float ZapperWait => PartCatalog.ZapperWait[Mathf.Clamp(Level(UpgradeType.Zapper), 0, PartCatalog.ZapperWait.Length - 1)];
    // Seconds of air in the seat (the oxygen tanks on the rocket add more)
    public float SeatOxygen => PartCatalog.BaseOxygen + Level(UpgradeType.Helmet) * PartCatalog.OxygenPerHelmet;

    // Extra hits for the seat (helmet) and for crates (tougher crates)
    public int ExtraHits(PartInfo info)
    {
        if (info.type == PartType.Seat)
            return Level(UpgradeType.Helmet);
        return info.isCrate ? Level(UpgradeType.ToughCrates) : 0;
    }
}
