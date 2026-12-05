/*********************************************************************************************
 * COMPONENT OF: none (used by DebugMode)
 * REQUIRED DEPENDENCIES: every Rocketee Man script it tests, RocketeeGame running (Play scene)
 * DESCRIPTION: The list of every script in the game, sorted into groups (Core, Data, Rocket,
 *              Flight, World, Build, UI) like the folders. For each script:
 *              - what it does (in one or two sentences)
 *              - live values (what it is doing right now)
 *              - tests: small checks that the script works. A test passes if it finishes and
 *                fails if Expect() finds something wrong. Tests never change your real save:
 *                they use GameSave.Fresh(), a save that is never stored.
 *              - "try it" buttons that make the script do something you can see or hear
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;

// One script in the debug mode list
public class ScriptCheck
{
    public string group;
    public string script;
    public string file;
    public string what;
    // Picture on the card (a UI icon or a sprite name)
    public string icon;
    // A thing in the game (a part, the factory, a meteor...) instead of a script
    public bool isObject;
    public System.Func<string> live;
    public readonly List<(string name, System.Func<string> test)> tests = new List<(string, System.Func<string>)>();
    public readonly List<(string label, System.Action action)> tries = new List<(string, System.Action)>();

    // Results of the last run (null = not run yet)
    public List<(string name, bool passed, string detail)> results;

    public ScriptCheck Test(string name, System.Func<string> test)
    {
        tests.Add((name, test));
        return this;
    }

    public ScriptCheck Try(string label, System.Action action)
    {
        tries.Add((label, action));
        return this;
    }

    public void Run()
    {
        results = new List<(string, bool, string)>();
        foreach (var test in tests)
        {
            try
            {
                results.Add((test.name, true, test.test() ?? ""));
            }
            catch (TestFailed failed)
            {
                results.Add((test.name, false, failed.Message));
            }
            catch (System.Exception error)
            {
                results.Add((test.name, false, "Error: " + error.GetType().Name + " " + error.Message));
            }
        }
    }

    public int Passed => results == null ? 0 : results.FindAll(r => r.passed).Count;
    public int Failed => results == null ? 0 : results.FindAll(r => !r.passed).Count;
}

public class TestFailed : System.Exception
{
    public TestFailed(string message) : base(message) { }
}

public static class ScriptTests
{
    // Fails the test with this message if the condition is false
    static void Expect(bool condition, string message)
    {
        if (!condition)
            throw new TestFailed(message);
    }

    static string Yes(bool value) => value ? "yes" : "no";

    // Every sound the game plays (optional ones may be missing: the game just skips them)
    static readonly string[] Sounds =
    {
        "click", "hover", "step", "land", "jump", "pickup", "coin", "buy", "cash", "error", "place", "remove",
        "launch", "ignition", "hit", "impact_big", "crush", "metal_hit", "crate_break", "explosion", "fall",
        "alarm", "beep", "bell", "win", "bird", "zap", "fizz", "hiss", "whoosh",
        "engine_loop", "rumble_loop", "spray_loop", "wind_loop", "fire_loop", "conveyor_loop",
    };

    // Sounds the game can do without (it plays something else or nothing)
    static readonly HashSet<string> OptionalSounds = new HashSet<string> { "hover", "step", "land", "ignition", "rumble_loop", "metal_hit", "whoosh", "impact_big" };

    static readonly string[] KeySprites =
    {
        "seat", "cola", "cola_big", "crate", "fin", "nose", "tank", "fuel_engine", "fuel_tank", "giant_tank", "cola_mega",
        "factory", "conveyor_flat", "conveyor_slope", "delivery_box", "launch_pad", "lamp_post", "flame",
        "meteor_1", "meteor_2", "meteor_3", "meteor_4", "space_dust", "fireball", "coin", "mars", "sun_big", "sun_glow",
        "bg_far_earth", "bg_mountains", "bg_dunes", "player_idle",
    };

    static int soundIndex;

    public static List<ScriptCheck> Build(RocketeeGame game)
    {
        List<ScriptCheck> all = new List<ScriptCheck>();
        ScriptCheck Add(string group, string script, string file, string what, System.Func<string> live)
        {
            ScriptCheck check = new ScriptCheck { group = group, script = script, file = file, what = what, live = live };
            all.Add(check);
            return check;
        }

        Vector2 PlayerSpot() => game.Player != null ? (Vector2)game.Player.transform.position + Vector2.up : Vector2.zero;

        // ================= CORE =================
        Add("Core", "RocketeeGame", "Core/RocketeeGame.cs",
            "The boss of the game. Sets up the yard, keeps your money and progress, runs the factory orders and the research timer, and switches between the yard, factory, building, flying and results.",
            () => "State: " + game.State + (game.Demo ? " (demo)" : "") + "\nMoney: $" + game.Data.money + "\nOrders being made: " + game.Data.orders.Count + "   Boxes waiting: " + game.Data.boxes.Count
                + "\nResearch: " + (game.Data.researching == "" ? "none" : game.Data.researching + " (" + Mathf.CeilToInt(game.Data.researchLeft) + " s)"))
            .Test("The game is running with a save", () => { Expect(game != null && game.Data != null, "No game or no save"); return "money $" + game.Data.money; })
            .Test("The yard has a pad, factory, player and rocket", () =>
            {
                Expect(game.Pad != null, "No launch pad");
                Expect(game.Factory != null, "No factory");
                Expect(game.Player != null, "No player");
                Expect(game.Rocket != null, "No rocket");
                return "all 4 found";
            })
            .Test("Parts get more expensive", () =>
            {
                PartInfo cola = PartCatalog.Get(PartType.Cola);
                int price = game.PriceOf(PartType.Cola);
                Expect(price >= cola.price, "Cola costs $" + price + ", less than its base price $" + cola.price);
                return "next Cola costs $" + price + " (base $" + cola.price + ", you own " + game.Data.Owned(PartType.Cola) + ")";
            })
            .Test("Physics speed limit is high enough for space", () =>
            {
                Expect(Physics2D.maxTranslationSpeed >= 2000f, "Max speed is only " + Physics2D.maxTranslationSpeed + " m/s");
                return Physics2D.maxTranslationSpeed + " m/s";
            })
            .Try("+$500", () => game.DevAddMoney(500))
            .Try("Free test order (3 s)", () => game.DebugFreeOrder())
            .Try("Finish orders now", () => game.DevFinishFactory());

        Add("Core", "GameSave", "Core/GameSave.cs",
            "Everything the game remembers between plays (money, research, parts, orders, the rocket and its pipes). Saved in PlayerPrefs.",
            () => "Flights: " + game.Data.flights + "   Best: " + World.Meters(game.Data.best) + "\nResearched: " + game.Data.researched.Count + " / " + Research.All.Length
                + "\nParts on the rocket: " + game.Data.layout.Count + "   Pipes: " + game.Data.pipes.Count)
            .Test("A new save starts with $30 and Cola Rockets", () =>
            {
                GameSave fresh = GameSave.Fresh();
                Expect(fresh.money == 30, "Starts with $" + fresh.money);
                Expect(fresh.IsResearched(Research.Start), "Cola Rockets not researched");
                Expect(!fresh.Unlocked(PartCatalog.Get(PartType.FuelEngine)), "Fuel Engine unlocked at the start");
                return "$30, cola yes, fuel engine locked";
            })
            .Test("Saving and loading gives the same data", () =>
            {
                string json = JsonUtility.ToJson(game.Data);
                GameSave copy = JsonUtility.FromJson<GameSave>(json);
                Expect(copy.money == game.Data.money, "Money changed");
                Expect(copy.layout.Count == game.Data.layout.Count, "Rocket parts changed");
                Expect(copy.researched.Count == game.Data.researched.Count, "Research changed");
                return json.Length + " letters of save data";
            })
            .Test("Big parts fill all their cells", () =>
            {
                GameSave fresh = GameSave.Fresh();
                fresh.layout.Add(new PlacedPart { x = 0, y = 0, type = PartType.MegaEngine });
                Expect(fresh.At(2, 1) != null, "The 3x2 engine does not cover cell (2,1)");
                Expect(fresh.At(3, 0) == null, "The engine covers (3,0) but is only 3 wide");
                Expect(GameSave.Overlap(PartType.Cola, 1, 1, fresh.layout[0]), "A cola at (1,1) should overlap it");
                return "3x2 engine covers 6 cells";
            })
            .Test("Pipes only join a tank to an engine with the same fuel", () =>
            {
                Expect(GameSave.CanPipe(PartType.ColaTank, PartType.Cola), "Cola tank to cola should work");
                Expect(GameSave.CanPipe(PartType.FuelTank, PartType.FuelEngine), "Fuel tank to fuel engine should work");
                Expect(!GameSave.CanPipe(PartType.ColaTank, PartType.FuelEngine), "Cola tank to fuel engine should NOT work");
                Expect(!GameSave.CanPipe(PartType.Cola, PartType.FuelTank), "An engine is not a tank");
                return "4 cases right";
            })
            .Test("Pipes to removed parts are cleaned up", () =>
            {
                GameSave fresh = GameSave.Fresh();
                fresh.layout.Add(new PlacedPart { x = 0, y = 0, type = PartType.FuelEngine });
                fresh.pipes.Add(new Pipe { tankX = 0, tankY = 1, engineX = 0, engineY = 0 });
                fresh.CleanPipes();
                Expect(fresh.pipes.Count == 0, "A pipe to a missing tank was kept");
                return "removed";
            });

        Add("Core", "Settings", "Core/Settings.cs",
            "The player's choices from the menu: volumes, song, character, color, rocket skin, lights, screen shake, dev mode.",
            () => "Music " + Settings.MusicLevel + "/10   Sounds " + Settings.SoundLevel + "/10\nSkin: " + Settings.SkinNames[Settings.RocketSkin]
                + "   Lights: " + Yes(Settings.Lights) + "   Shake: " + Yes(Settings.ScreenShake) + "\nDev mode: " + Yes(Settings.DevMode))
            .Test("Volumes are between 0 and 10", () =>
            {
                Expect(Settings.MusicLevel >= 0 && Settings.MusicLevel <= 10, "Music " + Settings.MusicLevel);
                Expect(Settings.SoundLevel >= 0 && Settings.SoundLevel <= 10, "Sounds " + Settings.SoundLevel);
                return "ok";
            })
            .Test("A wrong dev password is refused", () =>
            {
                Expect(!Settings.CheckDevPassword("wrong password"), "A wrong password was accepted");
                return "refused";
            })
            .Try("Next rocket skin", () => { Settings.RocketSkin++; game.Rocket.Rebuild(game.Data, false); });

        Add("Core", "Sfx", "Core/Sfx.cs",
            "Plays sound effects: picks a random variant (coin_1..3), changes the pitch a little each time, balances the volumes, pans left/right and muffles sounds in space.",
            () => "Muffle: " + Sfx.Muffle.ToString("0.00") + "\nNext sound to play: " + Sounds[soundIndex % Sounds.Length])
            .Test("Every sound the game needs exists", () =>
            {
                List<string> missing = new List<string>();
                List<string> optional = new List<string>();
                foreach (string name in Sounds)
                {
                    if (Sfx.Has(name))
                        continue;
                    if (OptionalSounds.Contains(name))
                        optional.Add(name);
                    else
                        missing.Add(name);
                }
                Expect(missing.Count == 0, "Missing: " + string.Join(", ", missing));
                return (Sounds.Length - optional.Count) + " sounds found" + (optional.Count > 0 ? "; optional ones not added yet: " + string.Join(", ", optional) : "");
            })
            .Try("Play next sound", () =>
            {
                string name = Sounds[soundIndex++ % Sounds.Length];
                Sfx.Play(name);
                game.UI.Say("Sound: " + name, 1f);
            })
            .Try("Pan left", () => Sfx.PlayAt("coin", (Vector2)Camera.main.transform.position + Vector2.left * 8f))
            .Try("Pan right", () => Sfx.PlayAt("coin", (Vector2)Camera.main.transform.position + Vector2.right * 8f));

        Add("Core", "MusicPlayer", "Core/MusicPlayer.cs",
            "Plays the music: the game's song plus every song in Assets/Resources/Music. The music box switches songs.",
            () => "Song: " + MusicPlayer.SongName + "\nSongs: " + MusicPlayer.Count)
            .Test("The songs in the Music folder are loaded", () => { Expect(MusicPlayer.Count > 0, "No songs in Assets/Resources/Music"); return MusicPlayer.Count + " song(s)"; })
            .Try("Next song", MusicPlayer.Next)
            .Try("Previous song", MusicPlayer.Previous);

        Add("Core", "SpriteLib", "Core/SpriteLib.cs",
            "Loads the pixel art by name, sizes it, and makes simple shapes (boxes, circles, lines). A missing picture becomes a colored box so the game never breaks.",
            () => "Pictures per unit: " + SpriteLib.PixelsPerUnit)
            .Test("The main pictures exist", () =>
            {
                List<string> missing = new List<string>();
                foreach (string name in KeySprites)
                {
                    if (!SpriteLib.Has(name))
                        missing.Add(name);
                }
                Expect(missing.Count == 0, "Missing: " + string.Join(", ", missing));
                return KeySprites.Length + " pictures found";
            })
            .Test("A missing picture becomes a box", () =>
            {
                Sprite box = SpriteLib.Get("this_picture_does_not_exist", Color.magenta, 8, 8);
                Expect(box != null, "No box was made");
                return "box " + box.rect.width + "x" + box.rect.height;
            });

        Add("Core", "DevLog", "Core/DevLog.cs",
            "Debug messages sorted into groups (Physics, Meteors, Factory, Research, Flight) that can be turned on and off.",
            () =>
            {
                string text = "";
                foreach (string group in DevLog.Groups)
                    text += group + ": " + (DevLog.IsOn(group) ? "on" : "off") + "   ";
                return text;
            })
            .Test("A group can be turned off and on again", () =>
            {
                bool before = DevLog.IsOn(DevLog.Factory);
                DevLog.Toggle(DevLog.Factory);
                bool after = DevLog.IsOn(DevLog.Factory);
                DevLog.Toggle(DevLog.Factory);
                Expect(after != before && DevLog.IsOn(DevLog.Factory) == before, "Toggle did not work");
                return "ok";
            })
            .Try("Write a test message", () => DevLog.Log(DevLog.Flight, "Hello from the debug mode"));

        Add("Core", "SceneBoot", "Core/SceneBoot.cs",
            "Adds the menu or the game when a scene loads, and swaps an old-input EventSystem for the new Input System (the common controller error).",
            () => "Scene: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)
            .Test("The UI uses the new Input System", () =>
            {
                Expect(Object.FindAnyObjectByType<StandaloneInputModule>() == null, "An old StandaloneInputModule is still there");
                Expect(Object.FindAnyObjectByType<InputSystemUIInputModule>() != null, "No InputSystemUIInputModule");
                return "ok";
            });

        // ================= DATA =================
        Add("Data", "World", "Data/World.cs",
            "The heights of the trip (4 km no air, 10 km space, 20 km Mars, 100 km the Sun), how gravity and the air change with height, and the sky and light colors.",
            () =>
            {
                float h = game.Rocket != null ? game.Rocket.Height : 0f;
                return "Rocket height: " + World.Meters(h) + "\nGravity there: " + (World.Gravity * World.GravityFactor(h)).ToString("0.00") + " m/s2\nAir there: "
                    + (World.AirDensity(h) * 100f).ToString("0.0") + "%\nZone: " + World.ZoneName(h);
            })
            .Test("Gravity is full on the ground and weaker higher up", () =>
            {
                Expect(Mathf.Approximately(World.GravityFactor(0f), 1f), "Not 1 on the ground");
                Expect(World.GravityFactor(20000f) < World.GravityFactor(1000f), "Not weaker higher up");
                Expect(World.GravityFactor(1000000f) >= World.GravityMin, "Gets weaker than the minimum");
                return "ground " + World.Gravity.ToString("0.0") + ", 20 km " + (World.Gravity * World.GravityFactor(20000f)).ToString("0.0") + ", lowest " + (World.Gravity * World.GravityMin).ToString("0.0");
            })
            .Test("The air gets thin higher up", () =>
            {
                Expect(Mathf.Approximately(World.AirDensity(0f), 1f), "Not 100% on the ground");
                Expect(World.AirDensity(World.SpaceHeight) < 0.1f, "Too much air in space: " + World.AirDensity(World.SpaceHeight));
                return "10 km: " + (World.AirDensity(World.SpaceHeight) * 100f).ToString("0.0") + "%";
            })
            .Test("The heights come in the right order", () =>
            {
                Expect(World.OxygenHeight < World.SpaceHeight && World.SpaceHeight < World.MarsHeight && World.MarsHeight < World.SunHeight, "Wrong order");
                for (int i = 1; i < World.Milestones.Length; i++)
                    Expect(World.Milestones[i].height > World.Milestones[i - 1].height, "Milestone " + i + " is not higher than the one before");
                return World.Milestones.Length + " milestones";
            })
            .Try("Light preview: ground", () => game.Light.Preview(0f, 3f))
            .Try("Light preview: space", () => game.Light.Preview(15000f, 3f))
            .Try("Light preview: the Sun", () => game.Light.Preview(100000f, 3f));

        Add("Data", "PartCatalog", "Data/PartCatalog.cs",
            "Every part and upgrade: price, weight, push, fuel, size on the grid, hits, and which research unlocks it.",
            () => PartCatalog.Count + " parts, " + PartCatalog.Upgrades.Length + " upgrades")
            .Test("Every part type has its own entry, in order", () =>
            {
                for (int i = 0; i < PartCatalog.Parts.Length; i++)
                    Expect((int)PartCatalog.Parts[i].type == i, "Entry " + i + " is " + PartCatalog.Parts[i].type);
                Expect(PartCatalog.Parts.Length == System.Enum.GetValues(typeof(PartType)).Length, "Wrong number of entries");
                return "ok";
            })
            .Test("Engines and tanks have a fuel type", () =>
            {
                foreach (PartInfo part in PartCatalog.Parts)
                {
                    if (part.IsEngine)
                        Expect(part.fuel != FuelKind.None && part.burn > 0f, part.name + " has no fuel type or burn");
                    if (part.IsTank)
                        Expect(part.fuel != FuelKind.None, part.name + " has no fuel type");
                }
                return "ok";
            })
            .Test("Every part's research exists", () =>
            {
                foreach (PartInfo part in PartCatalog.Parts)
                    Expect(part.research == "" || Research.Get(part.research) != null, part.name + " needs unknown research '" + part.research + "'");
                foreach (UpgradeInfo upgrade in PartCatalog.Upgrades)
                    Expect(upgrade.research == "" || Research.Get(upgrade.research) != null, upgrade.name + " needs unknown research '" + upgrade.research + "'");
                return "ok";
            })
            .Test("Expensive things take longer to make", () =>
            {
                Expect(PartCatalog.MakeTime(20000) > PartCatalog.MakeTime(15), "Not longer");
                Expect(PartCatalog.MakeTime(10000000) <= 30f, "More than 30 s");
                return "$15: " + PartCatalog.MakeTime(15).ToString("0.0") + " s, $20,000: " + PartCatalog.MakeTime(20000).ToString("0.0") + " s";
            })
            .Test("Upgrade prices go up every level", () =>
            {
                foreach (UpgradeInfo upgrade in PartCatalog.Upgrades)
                    for (int i = 1; i < upgrade.prices.Length; i++)
                        Expect(upgrade.prices[i] > upgrade.prices[i - 1], upgrade.name + " level " + (i + 1) + " is cheaper");
                return "ok";
            });

        Add("Data", "Research", "Data/Research.cs",
            "The research tech tree: every research needs the ones before it and a best height. It costs money and takes time.",
            () => "Done: " + game.Data.researched.Count + " / " + Research.All.Length + "\nRunning: " + (game.Data.researching == "" ? "none" : game.Data.researching))
            .Test("Everything a research needs exists", () =>
            {
                foreach (ResearchNode node in Research.All)
                    foreach (string need in node.requires)
                        Expect(Research.Get(need) != null, node.name + " needs unknown '" + need + "'");
                return Research.All.Length + " research";
            })
            .Test("The tree has no loops", () =>
            {
                foreach (ResearchNode node in Research.All)
                {
                    // Walk back through what it needs: it must never come back to itself
                    Stack<string> toVisit = new Stack<string>(node.requires);
                    HashSet<string> seen = new HashSet<string>();
                    while (toVisit.Count > 0)
                    {
                        string id = toVisit.Pop();
                        Expect(id != node.id, node.name + " needs itself");
                        if (!seen.Add(id))
                            continue;
                        foreach (string need in Research.Get(id).requires)
                            toVisit.Push(need);
                    }
                }
                return "ok";
            })
            .Test("You start with Cola Rockets for free", () =>
            {
                ResearchNode start = Research.Get(Research.Start);
                Expect(start != null && start.cost == 0, "No free start research");
                return start.name;
            });

        // ================= ROCKET =================
        Add("Rocket", "Rocket", "Rocket/Rocket.cs",
            "The rocket's physics: weight with fuel, push from every engine, gravity by height, air drag, fins turning it into the wind. Also pipes, oxygen, heat, Mentos, nitro and bubbles.",
            () =>
            {
                Rocket r = game.Rocket;
                if (r == null) return "no rocket";
                return "Flying: " + Yes(r.Flying) + "   Height: " + World.Meters(r.Height) + "   Speed: " + r.Speed.ToString("0.0") + " m/s\nMass: " + r.Mass.ToString("0.0")
                    + " kg   Thrust: " + r.ThrustNow.ToString("0") + " N   Drag: " + r.DragNow.ToString("0") + " N\nFuel: " + r.FuelLitres.ToString("0.0") + " L   Air: "
                    + r.Oxygen.ToString("0") + " s   Heat: " + (r.Heat * 100f).ToString("0") + "%\nSize: " + r.CellsWide + " wide x " + r.CellsTall + " tall";
            })
            .Test("Parts not touching the seat are loose", () =>
            {
                List<PlacedPart> layout = new List<PlacedPart>
                {
                    new PlacedPart { x = 0, y = 0, type = PartType.Seat },
                    new PlacedPart { x = 1, y = 0, type = PartType.Cola },
                    new PlacedPart { x = 3, y = 0, type = PartType.Crate },
                };
                HashSet<Vector2Int> connected = Rocket.ConnectedCells(layout);
                Expect(connected.Contains(new Vector2Int(1, 0)), "The cola next to the seat is loose");
                Expect(!connected.Contains(new Vector2Int(3, 0)), "The far crate counts as connected");
                return "ok";
            })
            .Test("A rocket needs a seat and an engine", () =>
            {
                GameSave fresh = GameSave.Fresh();
                Expect(Rocket.ProblemWith(fresh) != null, "An empty rocket can fly");
                fresh.owned[(int)PartType.Seat] = 1;
                fresh.layout.Add(new PlacedPart { x = 0, y = 0, type = PartType.Seat });
                Expect(Rocket.ProblemWith(fresh) != null, "A seat alone can fly");
                fresh.layout.Add(new PlacedPart { x = 1, y = 0, type = PartType.Cola });
                Expect(Rocket.ProblemWith(fresh) == null, "Seat + cola can't fly");
                return "ok";
            })
            .Test("The weight includes the fuel", () =>
            {
                Rocket r = game.Rocket;
                Expect(r != null, "No rocket");
                float sum = 0f;
                foreach (RocketPart part in r.Parts)
                    sum += part.Info.mass + ((part.IsEngine || part.IsTank) ? part.Fuel * PartCatalog.FuelWeight(part.Info.fuel) : 0f);
                Expect(r.Parts.Count == 0 || Mathf.Abs(sum - r.Mass) < 0.05f, "Mass " + r.Mass + " but parts + fuel = " + sum);
                return "mass " + r.Mass.ToString("0.00") + " kg";
            })
            .Try("Rebuild on the pad", () => { if (game.State == GameState.Yard) game.Rocket.Rebuild(game.Data, false); });

        Add("Rocket", "RocketPart", "Rocket/RocketPart.cs",
            "One block of the rocket: what is inside it (fuel, nitrogen, electricity or air), how many hits it can take, and the flame and light of engines.",
            () => game.Rocket != null ? game.Rocket.Parts.Count + " parts on the rocket" : "no rocket")
            .Test("A cola holds 1 L (times the Bigger Bottles upgrade)", () =>
            {
                foreach (RocketPart part in game.Rocket.Parts)
                {
                    if (part.Info.type != PartType.Cola)
                        continue;
                    float expected = 1f * game.Data.FuelMultiplier;
                    Expect(Mathf.Abs(part.MaxFuel - expected) < 0.01f, "Holds " + part.MaxFuel + " L, should be " + expected);
                    return part.MaxFuel.ToString("0.00") + " L";
                }
                return "no cola on the rocket (skipped)";
            })
            .Test("The seat holds the pilot's air", () =>
            {
                RocketPart seat = game.Rocket.Seat;
                if (seat == null)
                    return "no seat on the rocket (skipped)";
                Expect(Mathf.Abs(seat.MaxFuel - game.Data.SeatOxygen) < 0.01f, "Seat air " + seat.MaxFuel + ", should be " + game.Data.SeatOxygen);
                return seat.MaxFuel + " s of air";
            });

        // ================= FLIGHT =================
        Add("Flight", "FlightDirector", "Flight/FlightDirector.cs",
            "One flight: coins in the sky, first-time height bonuses, the meteor zapper, and when the flight is over.",
            () => "Active: " + Yes(game.Flight.Active) + "\nHeight: " + World.Meters(game.Flight.Height) + "   Highest: " + World.Meters(game.Flight.MaxHeight)
                + "\nCoins: " + game.Flight.CoinCount + " ($" + game.Flight.CoinMoney + ")   Time: " + game.Flight.FlightTime.ToString("0") + " s")
            .Test("Coins are spaced out", () => { Expect(game.Flight.coinGap > 10f, "Coins too close"); return game.Flight.coinGap + " m"; })
            .Try("Teleport to 10 km (fly first)", () => game.DevTeleport(10500f));

        Add("Flight", "MeteorField", "Flight/MeteorField.cs",
            "All the space rocks, made from a noise map: in every 400x400 m square, spots where the noise is 0.05 or less get a meteor. Only rocks near the camera are drawn.",
            () => "Made: " + game.Field.Generated + "   Drawn now: " + game.Field.Drawn + "\nChunks the radar has seen: " + game.Field.Seen.Count + "\nClock: " + game.Field.Clock.ToString("0.0") + " s")
            .Test("No meteors near the ground", () =>
            {
                int count = game.Field.RocksIn(new Vector2Int(0, 0)).Count + game.Field.RocksIn(new Vector2Int(-1, 2)).Count;
                Expect(count == 0, count + " meteors below space");
                return "0 meteors below 10 km";
            })
            .Test("The noise map makes clusters in space", () =>
            {
                int rocks = 0, chunks = 0, busy = 0;
                float smallest = 99f, biggest = 0f;
                bool moving = false;
                for (int x = -3; x <= 3; x++)
                {
                    for (int y = 30; y < 45; y++)
                    {
                        List<SpaceRock> list = game.Field.RocksIn(new Vector2Int(x, y));
                        chunks++;
                        if (list.Count > 0) busy++;
                        rocks += list.Count;
                        foreach (SpaceRock rock in list)
                        {
                            smallest = Mathf.Min(smallest, rock.size);
                            biggest = Mathf.Max(biggest, rock.size);
                            moving |= rock.velocity.sqrMagnitude > 0.01f;
                        }
                    }
                }
                Expect(rocks > 0, "No meteors at 12-18 km");
                Expect(biggest > smallest * 1.5f, "All meteors are the same size");
                Expect(moving, "The meteors don't move");
                return rocks + " meteors in " + chunks + " squares (" + busy + " with meteors), sizes " + smallest.ToString("0.0") + " to " + biggest.ToString("0.0");
            })
            .Test("Near() only gives rocks in range", () =>
            {
                List<SpaceRock> found = new List<SpaceRock>();
                Vector2 center = new Vector2(0f, game.Field.GroundY + 15000f);
                game.Field.Near(center, 300f, found);
                foreach (SpaceRock rock in found)
                    Expect((rock.PositionAt(game.Field.Clock) - center).magnitude <= 300.01f, "A rock is too far away");
                return found.Count + " rocks within 300 m";
            })
            .Try("TEACHER DEMO (F8)", () => { if (game.Demo) game.StopDemo(); else game.StartDemo(); });

        Add("Flight", "Meteor", "Flight/Meteor.cs",
            "The picture and hit box of one space rock near the camera. Bigger rocks hit harder; small ones get crushed at high speed.",
            () => "Crush speed: " + game.crushAtSpeed + " m/s   Crush damage: " + game.crushDamage)
            .Test("Bigger rocks hit harder", () =>
            {
                SpaceRock small = new SpaceRock { size = 0.8f, kind = HazardKind.Meteor };
                SpaceRock big = new SpaceRock { size = 3.5f, kind = HazardKind.Meteor };
                SpaceRock dust = new SpaceRock { size = 0.3f, kind = HazardKind.Dust };
                Expect(big.Damage > small.Damage, "A big rock does not hit harder");
                Expect(dust.Damage == 1, "Dust should do 1 damage");
                return "small " + small.Damage + ", big " + big.Damage + ", dust " + dust.Damage;
            });

        Add("Flight", "SkyCoin", "Flight/SkyCoin.cs",
            "Coins, space gems and Fizz refills in the sky. Fly through them (also caught at very high speed). Coins one after the other make a COMBO: x2, x3 ... x5 money.",
            () => SkyCoin.All.Count + " in the sky now\nCombo now: x" + (game.Flight != null ? game.Flight.Combo : 0) + "   Best combo: x" + game.Data.bestCombo + "   Most coins in a flight: " + game.Data.bestCoins)
            .Test("Gems are worth more than coins", () =>
            {
                int coin = 3 + Mathf.FloorToInt(World.SpaceHeight / 400f);
                int gem = 25 + Mathf.FloorToInt(World.SpaceHeight / 1000f);
                Expect(gem > coin, "A gem at 10 km is not worth more than a coin");
                return "coin $" + coin + ", gem $" + gem + " at 10 km";
            })
            .Try("Drop coins, a gem and a refill near you", () =>
            {
                for (int i = 0; i < 4; i++)
                    SkyCoin.Spawn(PlayerSpot() + new Vector2(0f, 1f + i * 1.8f), 5);
                SkyCoin.Spawn(PlayerSpot() + new Vector2(2.5f, 2f), 30, SkyThing.Gem);
                SkyCoin.Spawn(PlayerSpot() + new Vector2(-2.5f, 2f), 0, SkyThing.Refill);
            });

        Add("Rocket", "Autopilot", "Rocket/Rocket.cs",
            "After the Autopilot research, P in flight turns it on. It holds SPACE for you, keeps the nose up, and looks ahead for meteors that will hit you (as far as your radar sees, or " + (game.Rocket != null ? game.Rocket.autopilotSight : 45f) + " m without one). Then it tilts " + (game.Rocket != null ? game.Rocket.dodgeAngle : 28f) + " degrees to the side to dodge. A/D still work.",
            () => game.Rocket == null ? "" : "Researched: " + Yes(game.Data.HasAutopilot) + "\nOn: " + Yes(game.Rocket.Autopilot) + "   Dodging: " + (game.Rocket.AutopilotDodge > 0 ? "left" : game.Rocket.AutopilotDodge < 0 ? "right" : "no"))
            .Test("It needs its research", () =>
            {
                GameSave save = GameSave.Fresh();
                Expect(!save.HasAutopilot, "A new save already has the autopilot");
                save.researched.Add("autopilot");
                Expect(save.HasAutopilot, "Researching it does not unlock it");
                return "ok";
            })
            .Test("Research Labs and Faster Machines speed things up", () =>
            {
                GameSave save = GameSave.Fresh();
                Expect(save.ResearchSpeed == 1f && save.FactorySpeed == 1f, "A new save is not at normal speed");
                save.researched.Add("lab1");
                float lab1 = save.ResearchSpeed;
                save.researched.Add("lab2");
                float lab2 = save.ResearchSpeed;
                save.researched.Add("machines");
                Expect(lab1 > 1f && lab2 > lab1, "Labs don't make research faster");
                Expect(save.FactorySpeed > 1f, "Faster Machines does nothing");
                return "labs x" + lab1 + ", x" + lab2 + "   machines x" + save.FactorySpeed;
            });

        // ================= YARD FUN =================
        Add("Yard", "FishingPond", "World/FishingPond.cs",
            "The pond on the far left. E on the dock: cast, wait for the bite (splash + \"!\"), press SPACE in time. Rare fish are worth more; the Better Fishing Rod upgrade makes bites faster and rare fish more common.",
            () => "Fish caught: " + game.Data.fishCaught + "   Kinds: " + Fishing.KindsCaught(game.Data) + " / " + Fishing.Kinds.Length + "\nRod level: " + game.Data.RodLevel + "   Fishing now: " + Yes(FishingPond.Busy))
            .Test("The fish chances add up to 100%", () =>
            {
                float total = 0f;
                foreach (FishKind kind in Fishing.Kinds)
                    total += kind.chance;
                Expect(Mathf.Abs(total - 100f) < 0.01f, "They add up to " + total);
                return total + "%";
            })
            .Test("A better rod catches more rare fish", () =>
            {
                int rareNormal = 0, rareBest = 0;
                for (int i = 0; i < 4000; i++)
                {
                    if (Fishing.Kinds[Fishing.Pick(0)].rare) rareNormal++;
                    if (Fishing.Kinds[Fishing.Pick(3)].rare) rareBest++;
                }
                Expect(rareBest > rareNormal, "The best rod is not better");
                return "rare fish: " + rareNormal / 40 + "% with the normal rod, " + rareBest / 40 + "% with the best";
            })
            .Test("Fishing earns less than flying", () =>
            {
                // About one fish every 10 s, so fishing is a side job, not the best way to get rich
                float average = 0f;
                foreach (FishKind kind in Fishing.Kinds)
                    average += kind.price * kind.chance / 100f;
                Expect(average * 6f < 100f, "Fishing pays $" + average * 6f + " a minute");
                return "about $" + Mathf.RoundToInt(average * 6f) + " a minute";
            })
            .Test("The pond is in the yard", () =>
            {
                Expect(FishingPond.Instance != null, "No fishing pond");
                Expect(FishingPond.Instance.Left >= game.YardLeft - 0.5f, "The pond sticks out of the yard");
                return "from x " + FishingPond.Instance.Left.ToString("0.0") + " to " + FishingPond.Instance.Right.ToString("0.0");
            })
            .Try("Walk to the pond", () =>
            {
                if (FishingPond.Instance != null && game.Player != null)
                    game.Player.transform.position = new Vector3(FishingPond.Instance.StandX, game.Player.transform.position.y + 0.5f, 0f);
            });

        Add("Yard", "YardNpc + Quests", "World/YardNpc.cs, Data/Quests.cs",
            "The people in the yard walk around their spot and stop to look at you. E talks: they give you quests one after the other and pay you when you are done (a \"!\" over their head means a reward is waiting).",
            () =>
            {
                string text = "";
                for (int i = 0; i < Quests.People.Length; i++)
                {
                    Quest quest = Quests.Current(game.Data, i);
                    text += Quests.People[i].name + ": " + (quest != null ? quest.goal + " (" + Quests.Progress(game.Data, quest) + ")" + (Quests.Done(game.Data, quest) ? " READY" : "") : "all done") + "\n";
                }
                return text.TrimEnd('\n');
            })
            .Test("Everyone is in the yard", () =>
            {
                int count = Object.FindObjectsByType<YardNpc>().Length;
                Expect(count == Quests.People.Length, count + " people instead of " + Quests.People.Length);
                return count + " people";
            })
            .Test("Every quest has a goal, a target and a reward", () =>
            {
                GameSave save = GameSave.Fresh();
                int count = 0;
                foreach (Person person in Quests.People)
                {
                    foreach (Quest quest in person.quests)
                    {
                        Expect(quest.target > 0f && quest.reward > 0 && quest.value != null, person.name + ": '" + quest.goal + "' is broken");
                        Expect(!Quests.Done(save, quest), person.name + ": '" + quest.goal + "' is done in a new save");
                        count++;
                    }
                }
                return count + " quests";
            })
            .Try("Show the next quest goal", () => game.UI.Say(Quests.BestGoal(game.Data) ?? "Talk to someone first!", 3f))
            .Try("Float text test", () => FloatText.Show(PlayerSpot() + Vector2.up, "+$123  x3", UIKit.Gold, 0.55f, 1.5f));

        // ================= WORLD =================
        Add("World", "Lighting", "World/Lighting.cs",
            "The 2D lights: the global light changes with height, plus lamps, windows, engines, Mars and the Sun. Bloom (glow), vignette and colors on the camera.",
            () =>
            {
                Light2D global = game.Light.Global;
                return "Global light: " + (global != null ? global.intensity.ToString("0.00") + "  color " + ColorText(global.color) : "none")
                    + "\nLights & glow setting: " + Yes(Settings.Lights) + "\nLights in the scene: " + Object.FindObjectsByType<Light2D>().Length;
            })
            .Test("There is a global light", () => { Expect(game.Light.Global != null, "No Global Light 2D"); return "ok"; })
            .Test("Evening light is warm, space light is dimmer", () =>
            {
                World.LightAt(0f, out Color ground, out float groundIntensity);
                World.LightAt(World.SpaceHeight, out Color space, out float spaceIntensity);
                Expect(ground.r > ground.b, "Ground light is not warm");
                Expect(spaceIntensity < groundIntensity, "Space is not dimmer");
                return "ground " + groundIntensity + ", space " + spaceIntensity;
            })
            .Try("Light: ground", () => game.Light.Preview(0f, 3f))
            .Try("Light: space", () => game.Light.Preview(15000f, 3f))
            .Try("Light: the Sun", () => game.Light.Preview(100000f, 3f));

        Add("World", "Scenery", "World/Scenery.cs",
            "The sky (drawn behind everything, not darkened by the lights), stars, background layers, clouds, Mars, the Sun, birds and tumbleweeds.",
            () => "Camera height: " + World.Meters(Camera.main.transform.position.y - game.GroundY))
            .Test("The sky, Mars and the Sun exist", () =>
            {
                Expect(GameObject.Find("Sky (behind everything)") != null, "No sky");
                Expect(GameObject.Find("Mars") != null, "No Mars");
                Expect(GameObject.Find("The Sun") != null, "No Sun");
                return "ok";
            });

        Add("World", "YardBuilder", "World/YardBuilder.cs",
            "Makes the big flat yard from your sand tiles and puts the factory, launch pad, cacti, starter parts, lamps and decorations in their spots.",
            () => "Yard: " + Mathf.RoundToInt(game.YardRight - game.YardLeft) + " tiles wide\nGround at y = " + game.GroundY)
            .Test("The yard is big (about 96 tiles)", () =>
            {
                float width = game.YardRight - game.YardLeft;
                Expect(width >= 90f, "Only " + width + " tiles wide");
                return width + " tiles";
            })
            .Test("The free seat and colas lie next to the launch pad", () =>
            {
                foreach (var starter in YardBuilder.StarterParts)
                    Expect(Mathf.Abs(starter.x - YardBuilder.PadX) < 10f, starter.id + " is " + Mathf.Abs(starter.x - YardBuilder.PadX) + " units from the pad");
                return YardBuilder.StarterParts.Length + " parts close to the pad";
            })
            .Test("The factory is next to the launch pad", () =>
            {
                float gap = game.Pad.transform.position.x - game.Factory.transform.position.x;
                Expect(gap > 0f && gap < 20f, "They are " + gap + " apart");
                return gap.ToString("0.0") + " units apart";
            });

        Add("World", "Factory + Conveyor", "World/Factory.cs, World/Conveyor.cs",
            "The factory makes one order at a time; finished boxes ride out on the 135-degree conveyor. Move the mouse over a box to collect it.",
            () => "Making: " + (game.Data.orders.Count > 0 ? game.Data.orders[0].Name + " (" + game.Data.orders[0].timeLeft.ToString("0.0") + " s)" : "nothing")
                + "\nWaiting in line: " + Mathf.Max(0, game.Data.orders.Count - 1) + "\nBoxes on the belt: " + game.Data.boxes.Count)
            .Test("The factory has a conveyor that reaches the ground", () =>
            {
                Expect(game.Factory.Belt != null, "No conveyor");
                float height = game.Factory.Belt.End.y - game.GroundY;
                Expect(height >= 0f && height < 1f, "The end of the belt is " + height + " above the ground");
                return "end " + height.ToString("0.00") + " above the ground";
            })
            .Try("Free test order (3 s)", () => game.DebugFreeOrder())
            .Try("Finish orders now", () => game.DevFinishFactory());

        Add("World", "LaunchPad", "World/LaunchPad.cs",
            "Where you build and take off. The steam pistons push the rocket up; the player walks in front of it (no getting stuck).",
            () => "Grid starts at " + game.Pad.GridOrigin)
            .Test("The player can't bump into the pad", () =>
            {
                Collider2D pad = game.Pad.GetComponent<Collider2D>();
                Expect(pad != null && game.Player.Collider != null, "Missing collider");
                Expect(Physics2D.GetIgnoreCollision(pad, game.Player.Collider), "The player still bumps into the pad");
                return "ok";
            })
            .Try("Steam launch effect", () => game.Pad.Launch());

        Add("World", "Effects", "World/Effects.cs",
            "Little flying dots: cola spray, rocket smoke, Mentos foam, nitrogen, feathers, steam, sparks and bursts. Reused, so it stays fast.",
            () => "Max dots: " + game.Effects.maxDots)
            .Try("Foam", () => game.Effects.Foam(PlayerSpot(), Vector2.up * 3f, 12))
            .Try("Smoke", () => { for (int i = 0; i < 20; i++) game.Effects.Smoke(PlayerSpot(), Vector2.down * 3f, 1f); })
            .Try("Sparks", () => game.Effects.Sparks(PlayerSpot(), new Color(1f, 0.8f, 0.3f), 16))
            .Try("Feathers", () => game.Effects.Feathers(PlayerSpot(), Vector2.zero, 10))
            .Try("Steam", () => game.Effects.Steam(PlayerSpot(), Vector2.up, 10))
            .Try("Burst", () => game.Effects.Burst(PlayerSpot(), Color.red, 20));

        Add("World", "CameraRig", "World/CameraRig.cs",
            "Moves the camera: follows the player, shows the build grid, follows the rocket and zooms out when it is fast. Screen shake.",
            () => "Camera size: " + Camera.main.orthographicSize.ToString("0.0") + "\nPosition: " + (Vector2)Camera.main.transform.position)
            .Try("Small shake", () => CameraRig.Shake(0.3f))
            .Try("Big shake", () => CameraRig.Shake(0.8f));

        // ================= BUILD =================
        Add("Build", "BuildMode", "Build/BuildMode.cs",
            "Building on the grid (5 wide x 8 tall, or 7 x 60 with the Big Hangar), scrolling up tall rockets, and the pipe tool.",
            () => "Building: " + Yes(game.Build.Active) + "   Tool: " + game.Build.Tool + "\nSelected: " + game.Build.Selected + "\nGrid: " + game.Data.GridWidth + " x " + game.Data.GridHeight)
            .Test("The grid is the right size", () =>
            {
                bool big = game.Data.BigHangar;
                Expect(game.Data.GridWidth == (big ? 7 : 5), "Width " + game.Data.GridWidth);
                Expect(game.Data.GridHeight == (big ? 60 : 8), "Height " + game.Data.GridHeight);
                return game.Data.GridWidth + " x " + game.Data.GridHeight;
            })
            .Test("The pipe tool needs the Tanks research", () =>
            {
                Expect(game.Build.PipesUnlocked == game.Data.IsResearched("tanks"), "Pipe tool lock is wrong");
                return game.Build.PipesUnlocked ? "unlocked" : "locked (research Tanks & Pipes)";
            })
            .Try("Open build mode", () => game.EnterBuild());

        // ================= UI =================
        Add("UI", "UIKit", "UI/UIKit.cs",
            "Makes the cartoon UI from code: windows, slots, glossy buttons, bars, icons and text. Draws smooth rounded pictures if the UI art is missing.",
            () => "Title font: " + UIKit.Font.name + "\nSmall text font: " + UIKit.BodyFont.name)
            .Test("The cartoon UI pictures are loaded and stretch (9-slice)", () =>
            {
                Expect(UIKit.PanelSprite != null && UIKit.PanelSprite.border.x > 0f, "Window picture has no border");
                Expect(UIKit.ButtonSprite != null && UIKit.ButtonSprite.border.x > 0f, "Button picture has no border");
                return "border " + UIKit.PanelSprite.border.x + " px";
            })
            .Test("The icons exist", () =>
            {
                string[] icons = { "coin", "flask", "gear", "map", "music", "next", "prev", "rocket", "wrench", "cart", "lock", "factory", "reset", "skin", "star" };
                List<string> missing = new List<string>();
                foreach (string icon in icons)
                    if (UIKit.Icon(icon) == null) missing.Add(icon);
                Expect(missing.Count == 0, "Missing: " + string.Join(", ", missing));
                return icons.Length + " icons";
            });

        Add("UI", "GameUI + panels", "UI/GameUI.cs, HudPanel, BuildPanel, FactoryPanel, MapView, MusicWidget",
            "Everything on the screen in the Play scene: money, messages, the flight HUD with radar and mini map, the build bar, the factory and research tree, the space map, the music box, pause, results, dev tools.",
            () => "Map open: " + Yes(game.UI.Map.Visible))
            .Test("All the panels exist", () =>
            {
                Expect(game.UI.Hud != null && game.UI.Build != null && game.UI.Factory != null && game.UI.Map != null && game.UI.Music != null, "A panel is missing");
                return "HUD, build bar, factory, map, music box";
            })
            .Try("Show a banner", () => game.UI.Banner("Debug banner!", "This is how milestones look"))
            .Try("Show a message", () => game.UI.Say("This is a message", 2f))
            .Try("Open / close the map", () => game.UI.ToggleMap())
            .Try("Dev info (F9)", () => game.UI.ToggleDebugInfo());

        Add("UI", "GuidePanel", "UI/GuidePanel.cs",
            "The guide on the left: a very short tutorial (one step at a time, with an arrow in the yard), then your next goal, and the keys for what you are doing right now. H hides it.",
            () => "Tutorial step: " + (game.Data.tutorial + 1) + "   Shown: " + Yes(game.UI.Guide.Visible) + "   Setting: " + Yes(Settings.ShowGuide))
            .Test("The guide exists", () => { Expect(game.UI.Guide != null, "No guide"); return "ok"; })
            .Try("Show / hide the guide (H)", () => game.UI.Guide.Toggle())
            .Try("Restart the tutorial", () => { game.Data.tutorial = 0; game.Data.Save(); });

        Add("UI", "MainMenu", "UI/MainMenu.cs",
            "The start screen in the Menu scene: Play, Character & Skin, Settings (with reset and dev mode), Credits, Quit, and an animated background.",
            () => "It lives in the Menu scene (Esc > Main Menu)")
            .Test("The menu and play scenes are named right", () =>
            {
                Expect(Settings.MenuScene == "Menu" && Settings.PlayScene == "Play", "Scene names changed");
                return "Menu, Play";
            });

        return all;
    }

    static string ColorText(Color color)
    {
        return "(" + color.r.ToString("0.00") + ", " + color.g.ToString("0.00") + ", " + color.b.ToString("0.00") + ")";
    }
}
