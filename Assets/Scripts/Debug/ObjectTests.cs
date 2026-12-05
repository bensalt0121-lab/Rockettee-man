/*********************************************************************************************
 * COMPONENT OF: none (used by DebugMode)
 * REQUIRED DEPENDENCIES: PartCatalog, Research, RocketeeGame, SkyCoin, World
 * DESCRIPTION: The OBJECTS tab of the debug mode: every thing in the game you can look at and
 *              experiment with. Every rocket part (made from PartCatalog, so new parts show up
 *              by themselves) with all its numbers, and the things in the world: the factory,
 *              the conveyor, the launch pad, meteors, fireballs, space dust, coins, birds,
 *              lamps, Mars, the Sun and the player. Each one says how it works, shows live
 *              values, has a small test and experiment buttons.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;

public static class ObjectTests
{
    static void Expect(bool condition, string message)
    {
        if (!condition)
            throw new TestFailed(message);
    }

    public static List<ScriptCheck> Build(RocketeeGame game)
    {
        List<ScriptCheck> all = new List<ScriptCheck>();
        ScriptCheck Add(string group, string name, string icon, string what, System.Func<string> live)
        {
            ScriptCheck check = new ScriptCheck { group = group, script = name, file = "", icon = icon, what = what, live = live, isObject = true };
            all.Add(check);
            return check;
        }
        Vector2 Near() => game.Player != null ? (Vector2)game.Player.transform.position + Vector2.up * 2f : Vector2.zero;

        // ---------- Every rocket part ----------
        foreach (PartInfo info in PartCatalog.Parts)
        {
            PartInfo part = info;
            ScriptCheck check = Add(part.IsEngine ? "Engines" : part.IsTank ? "Tanks" : "Other parts", part.name, part.sprite, HowPartWorks(part),
                () => "You own: " + game.Data.Owned(part.type) + "   On the rocket: " + game.Data.Placed(part.type) + "   Coming: " + game.Data.Coming(part.type)
                    + "\nCan be made: " + (game.Data.Unlocked(part) ? "yes" : "no, research it first") + "\nNext one costs: $" + game.PriceOf(part.type));
            check.file = "Data/PartCatalog.cs";
            check.Test("Its numbers make sense", () =>
            {
                Expect(part.mass > 0f, "No weight");
                Expect(part.width >= 1 && part.height >= 1, "Wrong size");
                if (part.IsEngine)
                    Expect(part.fuel != FuelKind.None && part.burn > 0f, "An engine without fuel");
                if (part.IsTank)
                    Expect(part.fuel != FuelKind.None, "A tank without a fuel type");
                Expect(part.research == "" || Research.Get(part.research) != null, "Unknown research " + part.research);
                return part.mass + " kg, " + part.width + "x" + part.height;
            });
            check.Try("Get one free", () =>
            {
                game.Data.owned[(int)part.type]++;
                game.Data.Save();
                game.UI.Build.Rebuild();
                game.UI.Say("DEBUG: +1 " + part.name, 1.5f);
            });
            check.Try("Make it in the factory (3 s)", () =>
            {
                game.Data.orders.Add(new Order { upgrade = false, id = (int)part.type, timeLeft = 3f, makeTime = 3f });
                game.UI.Say("DEBUG: making a free " + part.name + " - watch the conveyor", 2f);
            });
        }

        // ---------- Things in the world ----------
        Add("World", "Factory", "factory",
            "The factory makes ONE order at a time. How long it takes depends on the price (2 to 30 s). When it is done, the box rides out on the conveyor. Its chimney smokes and its windows glow while it works. E next to it (or Tab anywhere) opens it.",
            () => "Making: " + (game.Data.orders.Count > 0 ? game.Data.orders[0].Name + " (" + game.Data.orders[0].timeLeft.ToString("0.0") + " s left)" : "nothing") + "\nWaiting in line: " + Mathf.Max(0, game.Data.orders.Count - 1))
            .Try("Free test order (3 s)", () => game.DebugFreeOrder())
            .Try("Finish orders now", () => game.DevFinishFactory());

        Add("World", "Conveyor belt", "conveyor_slope",
            "Comes out of the factory flat, then bends down at 135 degrees to the ground, like a baggage belt. Finished boxes slide along it and wait at the end. Move the MOUSE over a waiting box to collect it (ka-ching!).",
            () => "Boxes on the belt: " + game.Data.boxes.Count)
            .Test("The belt reaches the ground", () =>
            {
                float height = game.Factory.Belt.End.y - game.GroundY;
                Expect(height >= 0f && height < 1f, "The end is " + height + " above the ground");
                return "end " + height.ToString("0.00") + " above the ground";
            })
            .Try("Send a free box (3 s)", () => game.DebugFreeOrder());

        Add("World", "Launch pad", "launch_pad",
            "Where you build (E) and take off (F). Its steam pistons give the rocket a little push at take-off. Its red and green lights blink. The player walks in front of it, so you can't get stuck.",
            () => "Push at take-off: " + game.padPush + " m/s")
            .Try("Steam launch", () => game.Pad.Launch());

        Add("Space", "Meteor", "meteor_1",
            "Space rocks above 10 km, placed with a noise map (spots where the noise is 0.05 or less). Random size from 0.6 to 3.8, drifting and spinning in a random direction. A hit does damage = size rounded up and slows you down " + Mathf.RoundToInt(game.slowdownPerSize * 100f) + "% per size. Small ones hit at " + game.crushAtSpeed + "+ m/s get crushed.",
            () => "Made so far: " + game.Field.Generated + "   Drawn now: " + game.Field.Drawn)
            .Try("TEACHER DEMO (F8)", () => { if (game.Demo) game.StopDemo(); else game.StartDemo(); });

        Add("Space", "Fireball", "fireball",
            "Above 60 km (near the Sun) some meteors are fireballs. They glow with their own light and hit harder (2 + their size).",
            () => "Starts at " + World.Meters(World.HeatHeight));

        Add("Space", "Space dust", "space_dust",
            "When you fly faster than 200 m/s in space, tiny dust rocks fly at you. Each does 1 damage and doesn't slow you down. The faster you go, the more dust.",
            () => game.Rocket != null ? "Your speed: " + game.Rocket.Speed.ToString("0") + " m/s" : "");

        Add("Sky", "Coin", "coin",
            "Coins float between 100 m and space. Fly through them. Each is worth 3 + 1 for every 400 m of height, plus 30% per Lucky Coins level. A Coin Magnet pulls them in.",
            () => SkyCoin.All.Count + " coins in the sky now")
            .Try("Drop coins near you", () =>
            {
                for (int i = 0; i < 5; i++)
                    SkyCoin.Spawn(Near() + new Vector2(i * 0.9f - 1.8f, 0f), 5);
            });

        Add("Sky", "Fizz refill", "cola",
            "A glowing cola floating a bit to the side, every few hundred meters below space (rarer higher up). Steer into it: every engine and tank gets " + Mathf.RoundToInt(SkyCoin.RefillAmount * 100f) + "% of its fuel back.",
            () => game.Rocket != null ? "Fuel now: " + game.Rocket.FuelLitres.ToString("0.0") + " L" : "")
            .Try("Drop a refill near you", () => SkyCoin.Spawn(Near(), 0, SkyThing.Refill));

        Add("Space", "Space gem", "mars_crystal",
            "Blue gems above 10 km, worth 25 + 1 for every 1,000 m. They float between the meteors. They count as coins for the combo and the quests.",
            () => "Best combo ever: x" + game.Data.bestCombo + "   Most coins in one flight: " + game.Data.bestCoins)
            .Try("Drop gems near you", () =>
            {
                for (int i = 0; i < 3; i++)
                    SkyCoin.Spawn(Near() + new Vector2(i * 1.2f - 1.2f, 0f), 30, SkyThing.Gem);
            });

        Add("World", "Fishing pond", "pond",
            "On the far left of the yard. Stand on the dock and press E. Wait for the splash and the \"!\", then press SPACE quickly. Too early and the fish swims away. Rare fish are worth more; the Better Fishing Rod upgrade helps.",
            () => "Fish caught: " + game.Data.fishCaught + "   Kinds: " + Fishing.KindsCaught(game.Data) + " / " + Fishing.Kinds.Length + "\nRod level: " + game.Data.RodLevel + "   Fishing now: " + (FishingPond.Busy ? "yes" : "no"))
            .Try("Walk to the pond", () =>
            {
                if (FishingPond.Instance != null && game.Player != null)
                    game.Player.transform.position = new Vector3(FishingPond.Instance.StandX, game.Player.transform.position.y + 0.5f, 0f);
            });

        for (int i = 0; i < Fishing.Kinds.Length; i++)
        {
            FishKind fish = Fishing.Kinds[i];
            int index = i;
            Add("Fish", fish.name, fish.sprite,
                "Sold for $" + fish.price + ". Bites " + fish.chance + "% of the time with the normal rod" + (fish.rare ? " (rare: each rod level makes it 40% more likely)." : "."),
                () => "Caught: " + game.Data.fishLog[index]);
        }

        for (int i = 0; i < Quests.People.Length; i++)
        {
            Person person = Quests.People[i];
            int index = i;
            Add("People", person.name, person.sprite + "_idle",
                person.job + ". " + person.hello + " Quests: " + person.quests.Length + ", rewards from $" + person.quests[0].reward + " to $" + person.quests[person.quests.Length - 1].reward + ".",
                () =>
                {
                    Quest quest = Quests.Current(game.Data, index);
                    return "Quests done: " + game.Data.npcQuest[index] + " / " + person.quests.Length
                        + (quest != null ? "\nNow: " + quest.goal + " (" + Quests.Progress(game.Data, quest) + ")" + (Quests.Done(game.Data, quest) ? "  READY!" : "") : "\nAll done");
                })
                .Try("Walk to " + person.name, () =>
                {
                    foreach (YardNpc npc in Object.FindObjectsByType<YardNpc>())
                    {
                        if (npc.Index == index && game.Player != null)
                            game.Player.transform.position = npc.transform.position + new Vector3(1.2f, 1f, 0f);
                    }
                });
        }

        Add("Sky", "Bird", "bird_1",
            "Birds fly low (up to 600 m). Small flocks fly right into your path. If you hit one it squawks and tumbles away in feathers: no damage, no slow down.",
            () => "");

        Add("Sky", "Mars", "mars",
            "You fly past Mars at 20 km (+$3,000 the first time). It has its own red light.",
            () => "Your best: " + World.Meters(game.Data.best))
            .Try("Light like near Mars", () => game.Light.Preview(World.MarsHeight, 3f));

        Add("Sky", "The Sun", "sun_big",
            "The end of the trip at 100 km. It glows (light + bloom). From 60 km it gets hot: the rocket heats up and fuel boils (Heat Shield and Ice Box help).",
            () => "To the Sun: " + Mathf.FloorToInt(Mathf.Clamp01(game.Data.best / World.SunHeight) * 100f) + "% of the way")
            .Try("Light like near the Sun", () => game.Light.Preview(World.SunHeight, 3f));

        Add("World", "Street lamp", "lamp_post",
            "Lamps in the yard each have a warm 2D point light, so the evening yard glows. (Settings > Lights & glow turns them off.)",
            () => "Lights & glow: " + (Settings.Lights ? "on" : "off"))
            .Try("Light like on the ground", () => game.Light.Preview(0f, 3f));

        Add("World", "Player", "player_idle",
            "You! A/D walk, Space jumps, E uses what you stand next to, F gets in the rocket. Footsteps and a landing thud are real recordings.",
            () => game.Player != null ? "Position: " + ((Vector2)game.Player.transform.position).ToString("0.0") + "   In the rocket: " + (game.Player.Hidden ? "yes" : "no") : "");

        Add("Rocket", "Engine flame", "flame",
            "Real rocket engines (fuel engine, mega engine) show a flickering flame and light up everything near them while they fire. Colas spray cola instead.",
            () => game.Rocket != null ? "Firing: " + (game.Rocket.Spraying ? "yes" : "no") : "");

        return all;
    }

    // All the numbers of a part, in words
    static string HowPartWorks(PartInfo part)
    {
        List<string> lines = new List<string> { part.description, "" };
        lines.Add("Size on the grid: " + part.width + " x " + part.height);
        lines.Add("Weight: " + part.mass + " kg" + (part.IsEngine || part.IsTank ? " + its fuel (" + PartCatalog.FuelWeight(part.fuel) + " kg per litre)" : ""));
        if (part.IsEngine)
        {
            lines.Add("Push: " + part.thrust + " N");
            lines.Add("Fuel: " + (part.fuel == FuelKind.Cola ? "cola" : "rocket fuel") + ", uses " + part.burn + " L per second");
            lines.Add(part.litres > 0f ? "Own bottle: " + part.litres + " L (" + (part.litres / part.burn).ToString("0.0") + " s of spraying)" : "No bottle of its own: pipe a tank to it!");
        }
        if (part.IsTank)
            lines.Add("Holds " + part.tankLitres + " L of " + (part.fuel == FuelKind.Cola ? "cola" : "rocket fuel") + " for the engines piped to it");
        lines.Add("Hits it can take: " + part.hits);
        if (part.shape < 1f) lines.Add("Air drag x" + part.shape + " (when it is on top)");
        if (part.stability > 0f) lines.Add("Steadiness: +" + part.stability);
        if (part.lift > 0f) lines.Add("Lift: " + Mathf.RoundToInt(part.lift * 100f) + "% less gravity in thick air");
        if (part.nitroBoost > 0f) lines.Add("Boost: x" + part.nitroBoost + " push while it has nitrogen and electricity");
        if (part.nitrogen > 0f) lines.Add("Nitrogen: " + part.nitrogen + " s");
        if (part.power > 0f) lines.Add("Electricity: " + part.power + " s");
        if (part.oxygen > 0f) lines.Add("Air: +" + part.oxygen + " s above 4,000 m");
        if (part.magnetRange > 0f) lines.Add("Pulls coins from " + part.magnetRange + " m away");
        ResearchNode need = Research.Get(part.research);
        lines.Add("Research needed: " + (need != null && part.research != "" ? need.name : "none (you start with it)"));
        lines.Add("Price: $" + part.price + " (+" + Mathf.RoundToInt((part.priceGrowth - 1f) * 100f) + "% for every one you own)");
        return string.Join("\n", lines);
    }
}
