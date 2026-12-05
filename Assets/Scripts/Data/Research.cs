/*********************************************************************************************
 * COMPONENT OF: none (shared data used by the whole game)
 * REQUIRED DEPENDENCIES: PartCatalog (parts and upgrades name the research they need)
 * DESCRIPTION: The research tech tree. You start with only "Cola Rockets" (the seat and the
 *              cola). Every research needs the research before it AND a best height: for
 *              example "2L Bottles" needs you to have flown 1,000 m, "Rocket Fuel" needs
 *              2,000 m and the Tanks research. Research costs money and takes time (it keeps
 *              going while you fly). Only one research at a time.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.1
 * VERSION 1.1: Research Labs (faster research), Faster Machines, Autopilot.
 *********************************************************************************************/
using System.Collections.Generic;

public class ResearchNode
{
    public string id;
    public string name;
    public string description;
    public int cost;
    public float seconds;
    // Your best height must be at least this
    public float height;
    public string[] requires = new string[0];

    // Column in the tree (worked out from what it needs)
    public int Column
    {
        get
        {
            int column = 0;
            foreach (string need in requires)
            {
                ResearchNode before = Research.Get(need);
                if (before != null)
                    column = System.Math.Max(column, before.Column + 1);
            }
            return column;
        }
    }
}

public static class Research
{
    public const string Start = "cola";

    public static readonly ResearchNode[] All =
    {
        new ResearchNode { id = "cola", name = "Cola Rockets", description = "The seat and the cola. You start with this." },

        new ResearchNode { id = "crates", name = "Crates", cost = 30, seconds = 10, requires = new[] { "cola" },
            description = "Wooden crates: cheap armor against hits." },
        new ResearchNode { id = "fins", name = "Fins", cost = 50, seconds = 15, height = 100, requires = new[] { "cola" },
            description = "Fins keep the rocket flying straight." },
        new ResearchNode { id = "lab1", name = "Research Lab", cost = 350, seconds = 40, height = 300, requires = new[] { "cola" },
            description = "A lab next to the factory: all research goes 1.5x faster." },
        new ResearchNode { id = "bigcola", name = "2L Bottles", cost = 250, seconds = 40, height = 1000, requires = new[] { "cola" },
            description = "Bigger cola engines with more push and more cola." },

        new ResearchNode { id = "nose", name = "Nose Cones", cost = 120, seconds = 25, height = 300, requires = new[] { "fins" },
            description = "Less air drag: put one on top of your rocket." },
        new ResearchNode { id = "wings", name = "Wings", cost = 200, seconds = 30, height = 600, requires = new[] { "fins" },
            description = "Steadier rockets with a little lift." },
        new ResearchNode { id = "tanks", name = "Tanks & Pipes", cost = 300, seconds = 45, height = 1000, requires = new[] { "crates" },
            description = "Cola tanks, and the pipe tool to connect tanks to engines." },
        new ResearchNode { id = "metal", name = "Metal Armor", cost = 500, seconds = 60, height = 2000, requires = new[] { "crates" },
            description = "Metal crates that take 3 hits, and the Tougher Crates upgrade." },
        new ResearchNode { id = "machines", name = "Faster Machines", cost = 800, seconds = 60, height = 1500, requires = new[] { "lab1" },
            description = "The factory makes everything 1.6x faster." },
        new ResearchNode { id = "autopilot", name = "Autopilot", cost = 1500, seconds = 90, height = 2000, requires = new[] { "fins" },
            description = "Press P in flight: it fires, flies straight and dodges the meteors your radar sees." },
        new ResearchNode { id = "mentos", name = "Mentos", cost = 300, seconds = 40, height = 1200, requires = new[] { "bigcola" },
            description = "Drop a Mentos in your cola for a boost (SHIFT)." },

        new ResearchNode { id = "fuel", name = "Rocket Fuel", cost = 900, seconds = 90, height = 2000, requires = new[] { "tanks", "bigcola" },
            description = "Real rocket engines and fuel tanks. Much stronger than cola!" },
        new ResearchNode { id = "magnet", name = "Coin Magnet", cost = 600, seconds = 60, height = 2500, requires = new[] { "metal" },
            description = "A magnet that pulls coins into your rocket." },
        new ResearchNode { id = "oxygen", name = "Life Support", cost = 1500, seconds = 90, height = 3500, requires = new[] { "metal" },
            description = "Oxygen tanks and the Space Helmet. You need air above 4,000 m." },
        new ResearchNode { id = "bigaero", name = "Big Nose & Wing", cost = 1800, seconds = 100, height = 5000, requires = new[] { "nose", "wings" },
            description = "A big nose cone and big wings for wide rockets." },

        new ResearchNode { id = "lab2", name = "Big Lab", cost = 2500, seconds = 120, height = 4000, requires = new[] { "lab1" },
            description = "A bigger lab: all research goes 2.5x faster." },
        new ResearchNode { id = "bigtanks", name = "Big Tanks", cost = 1200, seconds = 90, height = 3000, requires = new[] { "fuel" },
            description = "Big cola tanks (10 L) and big fuel tanks (16 L)." },
        new ResearchNode { id = "radar", name = "Radar", cost = 2500, seconds = 120, height = 6000, requires = new[] { "oxygen" },
            description = "See meteors far ahead. You will need it in space!" },

        new ResearchNode { id = "giant", name = "Giant Tank", cost = 5000, seconds = 150, height = 10000, requires = new[] { "bigtanks" },
            description = "A 1x3 tank with 64 L of rocket fuel." },
        new ResearchNode { id = "titanium", name = "Space Armor", cost = 4000, seconds = 150, height = 10000, requires = new[] { "metal", "radar" },
            description = "Light titanium armor that takes 6 hits." },
        new ResearchNode { id = "bubble", name = "Bubble Shield", cost = 5000, seconds = 150, height = 10000, requires = new[] { "radar" },
            description = "A bubble around the rocket that blocks hits." },

        new ResearchNode { id = "zapper", name = "Meteor Zapper", cost = 6000, seconds = 180, height = 12000, requires = new[] { "bubble" },
            description = "A laser that zaps meteors in front of you." },
        new ResearchNode { id = "nitro", name = "Nitro Boost", cost = 7000, seconds = 180, height = 15000, requires = new[] { "giant" },
            description = "Nitro engine, nitrogen tanks and batteries: x1.7 push." },
        new ResearchNode { id = "lab3", name = "Quantum Lab", cost = 12000, seconds = 200, height = 15000, requires = new[] { "lab2" },
            description = "The best lab: all research goes 4x faster." },
        new ResearchNode { id = "heat", name = "Heat Shield", cost = 12000, seconds = 240, height = 30000, requires = new[] { "titanium" },
            description = "Protects you from the Sun's heat." },

        new ResearchNode { id = "mega", name = "Mega Engine", cost = 15000, seconds = 240, height = 20000, requires = new[] { "nitro" },
            description = "A 3x2 engine with a huge push." },
        new ResearchNode { id = "ice", name = "Ice Box", cost = 10000, seconds = 240, height = 40000, requires = new[] { "heat" },
            description = "Keeps your fuel from boiling near the Sun." },
    };

    private static Dictionary<string, ResearchNode> byId;

    public static ResearchNode Get(string id)
    {
        if (byId == null)
        {
            byId = new Dictionary<string, ResearchNode>();
            foreach (ResearchNode node in All)
                byId[node.id] = node;
        }
        return id != null && byId.TryGetValue(id, out ResearchNode found) ? found : null;
    }

    // What a research unlocks, for the tree ("Fuel Engine, Fuel Tank")
    public static string Unlocks(string id)
    {
        List<string> names = new List<string>();
        foreach (PartInfo part in PartCatalog.Parts)
        {
            if (part.research == id || (id == Start && part.research == ""))
                names.Add(part.name);
        }
        foreach (UpgradeInfo upgrade in PartCatalog.Upgrades)
        {
            if (upgrade.research == id)
                names.Add(upgrade.name + " upgrade");
        }
        if (id == "tanks")
            names.Add("Pipe tool");
        if (id == "radar")
            names.Add("Radar screen");
        if (id == "lab1") names.Add("Research 1.5x faster");
        if (id == "lab2") names.Add("Research 2.5x faster");
        if (id == "lab3") names.Add("Research 4x faster");
        if (id == "machines") names.Add("Factory 1.6x faster");
        if (id == "autopilot") names.Add("Autopilot (P in flight)");
        return string.Join(", ", names);
    }
}
