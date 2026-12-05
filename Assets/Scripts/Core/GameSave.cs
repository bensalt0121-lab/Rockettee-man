/*********************************************************************************************
 * COMPONENT OF: none (saved data, kept in PlayerPrefs)
 * REQUIRED DEPENDENCIES: PartCatalog, Research
 * DESCRIPTION: Everything the game remembers between plays: money, best height, the research
 *              you finished (and the one running), the parts you own, your upgrades, the
 *              factory's orders and the boxes waiting on the conveyor, the rocket you built
 *              with its pipes, and the starter parts you already picked up.
 *              The Reset button (menu settings or pause menu) deletes it.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.1
 * VERSION 2.0: New save for the long climb (research, factory orders, pipes, big build area).
 * VERSION 2.1: Fish log, quests of the yard people, coin records.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PlacedPart
{
    // Bottom-left cell of the part on the build grid (x = left/right from the middle)
    public int x;
    public int y;
    public PartType type;
}

// A pipe from a tank to an engine (each named by its bottom-left cell)
[System.Serializable]
public class Pipe
{
    public int tankX;
    public int tankY;
    public int engineX;
    public int engineY;
}

// Something the factory makes: a part, or an upgrade level
[System.Serializable]
public class Order
{
    public bool upgrade;
    public int id;
    // Seconds of making left (orders), or 0 when it is a box waiting on the conveyor
    public float timeLeft;
    // Seconds it takes to make in total (for the progress bar)
    public float makeTime;

    public string Name => upgrade ? PartCatalog.Get((UpgradeType)id).name : PartCatalog.Get((PartType)id).name;
    public string Sprite => upgrade ? PartCatalog.Get((UpgradeType)id).sprite : PartCatalog.Get((PartType)id).sprite;
}

[System.Serializable]
public class GameSave
{
    public int money = 30;
    public int flights;
    public float best;
    public bool reachedSun;
    public int meteorsHit;
    public int meteorsDodged;
    // How far you are in the tutorial guide
    public int tutorial;
    // Fishing: fish caught in all, and how many of each kind (the fish log)
    public int fishCaught;
    public int[] fishLog = new int[0];
    // Records for the quests: most coins in one flight, best coin combo
    public int bestCoins;
    public int bestCombo;
    // The yard people: how many quests each one has finished, and who you talked to (bits)
    public int[] npcQuest = new int[0];
    public int npcTalked;

    public int[] owned = new int[0];
    public int[] upgrades = new int[0];
    public List<string> researched = new List<string>();
    public string researching = "";
    public float researchLeft;

    // Being made in the factory (only the first one is being worked on)
    public List<Order> orders = new List<Order>();
    // Finished boxes waiting at the end of the conveyor
    public List<Order> boxes = new List<Order>();

    public List<PlacedPart> layout = new List<PlacedPart>();
    public List<Pipe> pipes = new List<Pipe>();
    public List<int> milestones = new List<int>();
    public List<string> collected = new List<string>();

    private const string SaveKey = "RocketeeMan.Save2";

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

    // A brand new save that is NOT stored (used by the debug mode tests)
    public static GameSave Fresh()
    {
        GameSave save = new GameSave();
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
        upgrades = Resize(upgrades, PartCatalog.Upgrades.Length);
        npcQuest = Resize(npcQuest, Mathf.Max(8, Quests.People.Length));
        for (int i = 0; i < npcQuest.Length; i++)
            npcQuest[i] = Mathf.Max(0, npcQuest[i]);
        fishLog = Resize(fishLog, Fishing.Kinds.Length);
        for (int i = 0; i < upgrades.Length; i++)
            upgrades[i] = Mathf.Clamp(upgrades[i], 0, PartCatalog.Upgrades[i].prices.Length);

        if (researched == null) researched = new List<string>();
        if (!researched.Contains(Research.Start)) researched.Add(Research.Start);
        if (researching == null || Research.Get(researching) == null) { researching = ""; researchLeft = 0f; }
        if (orders == null) orders = new List<Order>();
        if (boxes == null) boxes = new List<Order>();
        if (layout == null) layout = new List<PlacedPart>();
        if (pipes == null) pipes = new List<Pipe>();
        if (milestones == null) milestones = new List<int>();
        if (collected == null) collected = new List<string>();

        layout.RemoveAll(p => p == null || (int)p.type < 0 || (int)p.type >= PartCatalog.Count);
        orders.RemoveAll(o => o == null || !ValidOrder(o));
        boxes.RemoveAll(o => o == null || !ValidOrder(o));

        // Never more on the rocket than you own, and no two parts in one cell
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
        CleanPipes();
    }

    static bool ValidOrder(Order order)
    {
        return order.upgrade ? order.id >= 0 && order.id < PartCatalog.Upgrades.Length : order.id >= 0 && order.id < PartCatalog.Count;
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

    // ---------- Research ----------

    public bool IsResearched(string id) => string.IsNullOrEmpty(id) || researched.Contains(id);

    // Everything it needs is researched and you have flown high enough
    public bool CanResearch(ResearchNode node)
    {
        if (IsResearched(node.id) || best < node.height)
            return false;
        foreach (string need in node.requires)
        {
            if (!IsResearched(need))
                return false;
        }
        return true;
    }

    public bool Unlocked(PartInfo info) => IsResearched(info.research);
    public bool Unlocked(UpgradeInfo info) => IsResearched(info.research);

    // ---------- Parts ----------

    public int Owned(PartType type) => owned[(int)type];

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

    public int Available(PartType type) => Owned(type) - Placed(type);

    // How many of this part are ordered or waiting on the conveyor (not collected yet)
    public int Coming(PartType type)
    {
        int count = 0;
        foreach (Order order in orders)
            if (!order.upgrade && order.id == (int)type) count++;
        foreach (Order order in boxes)
            if (!order.upgrade && order.id == (int)type) count++;
        return count;
    }

    // Upgrade levels bought, counting the ones still coming from the factory
    public int LevelWithComing(UpgradeType type)
    {
        int level = Level(type);
        foreach (Order order in orders)
            if (order.upgrade && order.id == (int)type) level++;
        foreach (Order order in boxes)
            if (order.upgrade && order.id == (int)type) level++;
        return level;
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

    public static bool Covers(PlacedPart part, int x, int y)
    {
        PartInfo info = PartCatalog.Get(part.type);
        return x >= part.x && x < part.x + info.width && y >= part.y && y < part.y + info.height;
    }

    public static bool Overlap(PartType type, int x, int y, PlacedPart other)
    {
        PartInfo a = PartCatalog.Get(type);
        PartInfo b = PartCatalog.Get(other.type);
        return x < other.x + b.width && other.x < x + a.width && y < other.y + b.height && other.y < y + a.height;
    }

    public static IEnumerable<Vector2Int> Cells(PlacedPart part)
    {
        PartInfo info = PartCatalog.Get(part.type);
        for (int dx = 0; dx < info.width; dx++)
        {
            for (int dy = 0; dy < info.height; dy++)
                yield return new Vector2Int(part.x + dx, part.y + dy);
        }
    }

    public PlacedPart AnchorAt(int x, int y)
    {
        foreach (PlacedPart part in layout)
        {
            if (part.x == x && part.y == y)
                return part;
        }
        return null;
    }

    // Removes pipes whose tank or engine is gone, or that don't fit (cola tank to fuel engine)
    public void CleanPipes()
    {
        pipes.RemoveAll(pipe =>
        {
            PlacedPart tank = AnchorAt(pipe.tankX, pipe.tankY);
            PlacedPart engine = AnchorAt(pipe.engineX, pipe.engineY);
            return tank == null || engine == null || !CanPipe(tank.type, engine.type);
        });
        // No double pipes
        for (int i = pipes.Count - 1; i >= 0; i--)
        {
            for (int j = 0; j < i; j++)
            {
                if (pipes[i].tankX == pipes[j].tankX && pipes[i].tankY == pipes[j].tankY && pipes[i].engineX == pipes[j].engineX && pipes[i].engineY == pipes[j].engineY)
                {
                    pipes.RemoveAt(i);
                    break;
                }
            }
        }
    }

    public static bool CanPipe(PartType tank, PartType engine)
    {
        PartInfo t = PartCatalog.Get(tank);
        PartInfo e = PartCatalog.Get(engine);
        return t.IsTank && e.IsEngine && t.fuel == e.fuel;
    }

    // ---------- Upgrades ----------

    public int Level(UpgradeType type) => upgrades[(int)type];

    public float ThrustMultiplier => 1f + Level(UpgradeType.Thrust) * PartCatalog.ThrustPerLevel;
    public float FuelMultiplier => 1f + Level(UpgradeType.Fuel) * PartCatalog.FuelPerLevel;
    public float SteeringMultiplier => 1f + Level(UpgradeType.Steering) * PartCatalog.SteeringPerLevel;
    public float CoinMultiplier => 1f + Level(UpgradeType.LuckyCoins) * PartCatalog.CoinsPerLevel;
    public float MoneyPerMeterMultiplier => 1f + Level(UpgradeType.Sponsor) * PartCatalog.SponsorPerLevel;

    public bool BigHangar => Level(UpgradeType.BuildSpace) > 0;
    public int GridWidth => BigHangar ? PartCatalog.BigGridWidth : PartCatalog.SmallGridWidth;
    public int GridHeight => BigHangar ? PartCatalog.BigGridHeight : PartCatalog.SmallGridHeight;

    public int Bubbles => Level(UpgradeType.Bubble);
    public float BubbleRecharge => PartCatalog.BubbleRecharge[Mathf.Clamp(Bubbles, 0, PartCatalog.BubbleRecharge.Length - 1)];
    public float HeatCut => Level(UpgradeType.HeatShield) * PartCatalog.HeatCutPerLevel;
    public float BoilCut => PartCatalog.IceBoxCut[Mathf.Clamp(Level(UpgradeType.IceBox), 0, PartCatalog.IceBoxCut.Length - 1)];
    public int MentosPerFlight => Level(UpgradeType.Mentos);
    public bool HasRadar => IsResearched("radar");
    public float RadarRange => PartCatalog.RadarRange[Mathf.Clamp(Level(UpgradeType.Radar), 0, PartCatalog.RadarRange.Length - 1)];
    public float ZapperWait => PartCatalog.ZapperWait[Mathf.Clamp(Level(UpgradeType.Zapper), 0, PartCatalog.ZapperWait.Length - 1)];
    // Research Labs make research faster, Faster Machines the factory
    public float ResearchSpeed => IsResearched("lab3") ? 4f : IsResearched("lab2") ? 2.5f : IsResearched("lab1") ? 1.5f : 1f;
    public float FactorySpeed => IsResearched("machines") ? 1.6f : 1f;
    public bool HasAutopilot => IsResearched("autopilot");
    public int RodLevel => Level(UpgradeType.FishingRod);

    public float SeatOxygen => PartCatalog.SeatOxygen + Level(UpgradeType.Helmet) * PartCatalog.OxygenPerHelmet;

    public int ExtraHits(PartInfo info)
    {
        if (info.type == PartType.Seat)
            return Level(UpgradeType.Helmet);
        return info.isCrate ? Level(UpgradeType.ToughCrates) : 0;
    }
}
