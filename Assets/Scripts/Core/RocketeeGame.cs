/*********************************************************************************************
 * COMPONENT OF: Rocketee Game (made automatically by SceneBoot in the Play scene)
 * REQUIRED DEPENDENCIES: a Tilemap with a Tilemap Collider 2D as the ground, all the other
 *                        Rocketee Man scripts
 * DESCRIPTION: The boss of the game. Sets up the yard, keeps the money and saved progress,
 *              runs the factory (orders take time, then ride out on the conveyor) and the
 *              research (takes time, keeps going while you fly), and switches between the yard,
 *              the factory, building, flying and the results.
 *              Game loop: build a rocket -> fly as high as you can -> money for every meter +
 *              coins + first-time bonuses -> research new parts and order them -> fly higher
 *              -> space (10 km) -> Mars (20 km) -> the Sun (100 km).
 *              Keys: Esc pause, Tab factory, M map. Dev mode: F10 dev tools, F9 info, F8 demo.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: Rewritten for the long climb: factory with conveyor, research tree, map,
 *              lighting, teacher demo, reset.
 *********************************************************************************************/
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState { Yard, Build, Factory, Flight, Results, Won }

public class RocketeeGame : MonoBehaviour
{
    public static RocketeeGame Instance { get; private set; }

    // (These names are new on purpose: old values saved in the Play scene are not used.)
    [Header("Money")]
    // Money for every meter of your best height in a flight
    public float dollarsPerMeter = 0.3f;
    public int newRecordBonus = 15;

    [Header("Meteors")]
    // A small meteor hit faster than this (meters per second) gets crushed: no slow down...
    public float crushAtSpeed = 150f;
    // ...but the part it hits loses this many hits
    public int crushDamage = 2;
    // A meteor hit slows the rocket down by this much per unit of size (0.04 = 4%)
    public float slowdownPerSize = 0.04f;

    [Header("Launch pad")]
    public float padPush = 4f;

    [Header("Yard")]
    // Moves the factory, launch pad, parts and player to their spots every start
    public bool arrangeYard = true;

    public GameSave Data { get; private set; }
    public GameState State { get; private set; } = GameState.Yard;
    public int StateFrame { get; private set; }
    public bool JustChanged => Time.frameCount <= StateFrame;
    public float GroundY { get; private set; }
    public float YardLeft { get; private set; }
    public float YardRight { get; private set; }

    public YardPlayer Player { get; private set; }
    public LaunchPad Pad { get; private set; }
    public Factory Factory { get; private set; }
    public Rocket Rocket { get; private set; }
    public BuildMode Build { get; private set; }
    public FlightDirector Flight { get; private set; }
    public MeteorField Field { get; private set; }
    public GameUI UI { get; private set; }
    public CameraRig Cam { get; private set; }
    public Effects Effects { get; private set; }
    public Lighting Light { get; private set; }

    public bool Paused { get; private set; }

    // Dev tools (only with dev mode on)
    public bool GodMode { get; private set; }
    public bool InfiniteFuel { get; private set; }
    public bool Demo { get; private set; }

    private float resetConfirmUntil;
    private float saveTimer;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Data = GameSave.Load();
        // Unity limits how fast 2D physics objects can move (100 m/s by default): far too slow
        // for a rocket that flies to the Sun
        Physics2D.maxTranslationSpeed = Mathf.Max(Physics2D.maxTranslationSpeed, 5000f);
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Data?.Save();
            Instance = null;
        }
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void OnApplicationQuit()
    {
        Data?.Save();
    }

    void Start()
    {
        Effects = gameObject.AddComponent<Effects>();
        SetUpYard();
        Cam = CameraRig.Attach();
        Light = Lighting.Create();
        YardBuilder.Decorate(YardLeft, YardRight, true);

        Rocket = Rocket.Create();
        Rocket.PlaceOnPad(Pad);
        Rocket.Rebuild(Data, false);

        Build = gameObject.AddComponent<BuildMode>();
        Flight = gameObject.AddComponent<FlightDirector>();
        Field = gameObject.AddComponent<MeteorField>();
        gameObject.AddComponent<Scenery>();
        MusicPlayer.Play();
        UI = GameUI.Create(this);

        Time.timeScale = 1f;
        SetState(GameState.Yard);
        Cam.Snap();

        string who = Settings.CharacterName(Settings.Character);
        if (Data.flights == 0)
            UI.Say("Welcome, " + who + "! Pick up the seat and the colas lying in the yard,\nthen press E at the launch pad to build your first rocket.", 8f);
        else
            UI.Say("Best flight: " + World.Meters(Data.best) + ". Space is at 10 km, Mars at 20 km, the Sun at 100 km.", 5f);
    }

    void Update()
    {
        // The factory and the research keep working (not while paused)
        if (!Paused)
        {
            // (Faster Machines and the Research Labs make them go faster)
            UpdateFactory(Time.deltaTime * Data.FactorySpeed);
            UpdateResearch(Time.deltaTime * Data.ResearchSpeed);
        }

        saveTimer += Time.unscaledDeltaTime;
        if (saveTimer > 10f)
        {
            saveTimer = 0f;
            Data.Save();
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || Paused)
            return;

        if (Settings.DevMode)
        {
            if (keyboard.f10Key.wasPressedThisFrame)
                UI.ToggleDevPanel();
            if (keyboard.f9Key.wasPressedThisFrame)
                UI.ToggleDebugInfo();
            if (keyboard.f7Key.wasPressedThisFrame)
                UI.Debugger.Toggle();
            if (keyboard.f8Key.wasPressedThisFrame)
            {
                if (Demo)
                    StopDemo();
                else
                    StartDemo();
            }
        }

        if (keyboard.mKey.wasPressedThisFrame && (State == GameState.Yard || State == GameState.Flight))
            UI.ToggleMap();

        if (State == GameState.Yard && keyboard.tabKey.wasPressedThisFrame && !JustChanged)
        {
            OpenFactory();
            return;
        }

        if (State == GameState.Yard && keyboard.f12Key.wasPressedThisFrame)
        {
            if (Time.unscaledTime < resetConfirmUntil)
                ResetAll();
            else
            {
                resetConfirmUntil = Time.unscaledTime + 3f;
                UI.Say("Press F12 again to delete ALL progress.", 3f);
            }
        }
    }

    // ---------- The yard ----------

    void SetUpYard()
    {
        if (!YardGround.HasGround())
            MakePlainGround();

        bool changed = YardBuilder.MakeSimpleGround(YardBuilder.Ground()) > 0;
        YardGround.Span(out float left, out float right);
        YardLeft = left;
        YardRight = right;
        GroundY = YardGround.TopAt(YardBuilder.PadX);

        MakeWall(left - 0.5f);
        MakeWall(right + 0.5f);
        MakeFarGround();

        Pad = FindAnyObjectByType<LaunchPad>();
        if (Pad == null)
            Pad = LaunchPad.Create(Mathf.Clamp(YardBuilder.PadX, left + 3f, right - 3f));
        else
            Pad.FixSize();

        Factory = FindAnyObjectByType<Factory>();
        if (Factory == null)
            Factory = Factory.Create(Mathf.Clamp(YardBuilder.FactoryX, left + 4f, right - 4f));
        else
            Factory.FixSize();

        YardBuilder.AddMissingStarterParts(left, right);

        // The fishing pond on the far left and the people in the yard (made every time you play)
        if (FindAnyObjectByType<FishingPond>() == null)
            FishingPond.Create(Mathf.Clamp(YardBuilder.PondX, left + 5.5f, right - 5.5f));
        YardNpc.CreateAll(left, right);

        Player = FindAnyObjectByType<YardPlayer>();
        if (Player == null)
            Player = YardPlayer.Create(Mathf.Clamp(YardBuilder.PlayerX, left + 1f, right - 1f));

        if (changed || arrangeYard)
        {
            YardBuilder.PlaceYardObjects(left, right);
            Factory.FixSize();
        }
        Pad.IgnorePlayer(Player);
    }

    public static void MakeStarterParts(float left, float right)
    {
        YardBuilder.AddMissingStarterParts(left, right);
    }

    void MakeWall(float x)
    {
        GameObject wall = new GameObject("Yard Wall");
        wall.transform.position = new Vector3(x, GroundY + 5f, 0f);
        wall.AddComponent<BoxCollider2D>().size = new Vector2(1f, 14f);
    }

    // Solid ground far to the sides, so a rocket that drifts away lands instead of falling forever
    void MakeFarGround()
    {
        GameObject ground = new GameObject("Far Ground (solid)");
        ground.transform.position = new Vector3(0f, GroundY - 1f, 0f);
        ground.AddComponent<BoxCollider2D>().size = new Vector2(40000f, 2f);
    }

    void MakePlainGround()
    {
        GameObject ground = new GameObject("Plain Ground");
        ground.transform.position = new Vector3(0f, YardGround.DefaultGround - 1f, 0f);
        BoxCollider2D box = ground.AddComponent<BoxCollider2D>();
        box.size = new Vector2(96f, 2f);
        SpriteLib.Show(ground.transform, "Look", SpriteLib.Box(32, 32, new Color(0.86f, 0.72f, 0.45f)), box.size, -1);
    }

    public void CollectStarterPart(string id, PartType type)
    {
        if (Data.collected.Contains(id))
            return;
        Data.collected.Add(id);
        Data.owned[(int)type]++;
        Data.Save();
        Sfx.Play("pickup");
        if (Data.collected.Count >= YardBuilder.StarterParts.Length)
            UI.Say("You have everything for your first rocket!\nGo to the launch pad and press E to build.", 5f);
        else
            UI.Say("Picked up: " + PartCatalog.Get(type).name + "!", 2f);
    }

    // ---------- Switching between parts of the game ----------

    public void SetState(GameState state)
    {
        State = state;
        StateFrame = Time.frameCount;
        UI.ShowFor(state);
    }

    public void OpenFactory()
    {
        if (State != GameState.Yard)
            return;
        SetState(GameState.Factory);
        Sfx.Play("click");
    }

    public void CloseFactory()
    {
        if (State == GameState.Factory)
            SetState(GameState.Yard);
    }

    public void EnterBuild()
    {
        if (State != GameState.Yard)
            return;
        Build.Begin();
        SetState(GameState.Build);
    }

    public void ExitBuild()
    {
        if (State != GameState.Build)
            return;
        Build.End();
        Data.CleanPipes();
        Data.Save();
        Rocket.Rebuild(Data, false);
        SetState(GameState.Yard);
        string problem = Rocket.ProblemWith(Data);
        UI.Say(problem ?? "Rocket ready! Press F at the launch pad to get in.", 4f);
    }

    public void BoardRocket()
    {
        if (State != GameState.Yard)
            return;
        string problem = Rocket.ProblemWith(Data);
        if (problem != null)
        {
            UI.Say(problem, 4f);
            Sfx.Play("error");
            return;
        }

        Player.SitDown();
        Rocket.Launch(Data, padPush);
        Pad.Launch();
        Flight.Begin();
        SetState(GameState.Flight);
        Sfx.Play("launch");
        UI.Say(Data.MentosPerFlight > 0 ? "Hold SPACE to fire! SHIFT = Mentos" : "Hold SPACE to fire the engines!", 3f);
    }

    public void EndFlight(float height, int coinMoney, int coinCount, bool crashed)
    {
        if (State != GameState.Flight)
            return;

        bool record = height > Data.best + 0.5f;
        int milestoneMoney = PayMilestones(height, out string milestoneText);
        int earned = MeterMoney(height) + coinMoney + (record ? newRecordBonus : 0) + milestoneMoney;

        Data.money += earned;
        Data.flights++;
        Data.bestCoins = Mathf.Max(Data.bestCoins, coinCount);
        if (record)
            Data.best = height;
        Data.Save();

        SetState(GameState.Results);
        UI.ShowResults(height, coinCount, coinMoney, earned, record, crashed ? Rocket.CrashReason : null, milestoneText);
        Sfx.Play(Sfx.Get("cash") != null ? "cash" : "buy");
        DevLog.Log(DevLog.Flight, "Flight over at " + Mathf.RoundToInt(height) + " m, earned $" + earned);
    }

    int MeterMoney(float height)
    {
        return Mathf.FloorToInt(height * dollarsPerMeter * Data.MoneyPerMeterMultiplier);
    }

    int PayMilestones(float height, out string text)
    {
        int money = 0;
        text = "";
        for (int i = 0; i < World.Milestones.Length; i++)
        {
            var milestone = World.Milestones[i];
            if (height < milestone.height || Data.milestones.Contains(i))
                continue;
            Data.milestones.Add(i);
            money += milestone.bonus;
            text += "First time past " + milestone.name + ": +$" + milestone.bonus + "\n";
        }
        return money;
    }

    public void FlyAgain()
    {
        BackToYard();
        BoardRocket();
    }

    public void BuildFromResults()
    {
        BackToYard();
        EnterBuild();
    }

    public void FactoryFromResults()
    {
        BackToYard();
        OpenFactory();
    }

    // You flew all the way to the Sun: the end of the game (you can keep playing)
    public void ReachSun()
    {
        if (State != GameState.Flight)
            return;
        Rocket.Stop();
        int milestoneMoney = PayMilestones(World.SunHeight, out _);
        Data.money += milestoneMoney + MeterMoney(World.SunHeight) + Flight.CoinMoney;
        Data.flights++;
        Data.bestCoins = Mathf.Max(Data.bestCoins, Flight.CoinCount);
        Data.best = Mathf.Max(Data.best, World.SunHeight);
        Data.reachedSun = true;
        Data.Save();
        SetState(GameState.Won);
        UI.ShowWin();
        Sfx.Play("win");
    }

    public void BackToYard()
    {
        if (State != GameState.Results && State != GameState.Won && !Demo)
            return;
        Demo = false;
        Flight.Clear();
        Rocket.PlaceOnPad(Pad);
        Rocket.Rebuild(Data, false);
        Vector2 padPosition = Pad.transform.position;
        Player.StandUp(new Vector2(padPosition.x - LaunchPad.Width * 0.5f - 1f, padPosition.y + 0.8f));
        SetState(GameState.Yard);
        Cam.Snap();
    }

    // ---------- Pause, menu, reset ----------

    public void SetPaused(bool paused)
    {
        Paused = paused;
        Time.timeScale = paused ? 0f : 1f;
        UI.ShowPause(paused);
        AudioListener.pause = paused;
    }

    public void GoToMenu()
    {
        Data.Save();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(Settings.MenuScene);
    }

    // Deletes ALL progress and starts again (settings like volume are kept)
    public void ResetAll()
    {
        GameSave.Delete();
        Data = GameSave.Load();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // ---------- Factory ----------

    // Each part costs a bit more for every one you already own (or ordered)
    public int PriceOf(PartType type)
    {
        PartInfo info = PartCatalog.Get(type);
        return Mathf.RoundToInt(info.price * Mathf.Pow(info.priceGrowth, Data.Owned(type) + Data.Coming(type)));
    }

    public int PriceOf(UpgradeType type)
    {
        UpgradeInfo info = PartCatalog.Get(type);
        int level = Data.LevelWithComing(type);
        return level < info.prices.Length ? info.prices[level] : -1;
    }

    // The price of an order (for how long it takes to make)
    public int PriceFor(Order order)
    {
        if (order.upgrade)
        {
            UpgradeInfo info = PartCatalog.Get((UpgradeType)order.id);
            return info.prices[Mathf.Clamp(Data.Level((UpgradeType)order.id), 0, info.prices.Length - 1)];
        }
        return PartCatalog.Get((PartType)order.id).price;
    }

    public void OrderPart(PartType type)
    {
        PartInfo info = PartCatalog.Get(type);
        int price = PriceOf(type);
        if (!Data.Unlocked(info) || Data.money < price || (info.onlyOne && Data.Owned(type) + Data.Coming(type) > 0))
        {
            Sfx.Play("error");
            return;
        }
        Data.money -= price;
        Data.orders.Add(new Order { upgrade = false, id = (int)type, timeLeft = PartCatalog.MakeTime(price), makeTime = PartCatalog.MakeTime(price) });
        Data.Save();
        Sfx.Play("buy");
        UI.Say("Ordered: " + info.name + ". It comes out on the conveyor when it is ready.", 2f);
        UI.RefreshFactory();
        DevLog.Log(DevLog.Factory, "Order: " + info.name + " $" + price);
    }

    public void OrderUpgrade(UpgradeType type)
    {
        UpgradeInfo info = PartCatalog.Get(type);
        int price = PriceOf(type);
        if (!Data.Unlocked(info) || price < 0 || Data.money < price)
        {
            Sfx.Play("error");
            return;
        }
        Data.money -= price;
        Data.orders.Add(new Order { upgrade = true, id = (int)type, timeLeft = PartCatalog.MakeTime(price), makeTime = PartCatalog.MakeTime(price) });
        Data.Save();
        Sfx.Play("buy");
        UI.Say("Ordered: " + info.name + ". It comes out on the conveyor when it is ready.", 2f);
        UI.RefreshFactory();
        DevLog.Log(DevLog.Factory, "Order: " + info.name + " upgrade $" + price);
    }

    // The factory works on the first order; when it is done it goes onto the conveyor
    void UpdateFactory(float dt)
    {
        if (Data.orders.Count == 0)
            return;
        Order order = Data.orders[0];
        order.timeLeft -= dt;
        if (order.timeLeft > 0f)
            return;
        order.timeLeft = 0f;
        Data.orders.RemoveAt(0);
        Data.boxes.Add(order);
        Data.Save();
        if (State == GameState.Yard || State == GameState.Factory)
            UI.Say(order.Name + " is ready! Move the mouse over the box on the conveyor.", 2.5f);
        UI.RefreshFactory();
        DevLog.Log(DevLog.Factory, "Ready on the conveyor: " + order.Name);
    }

    // The mouse touched a waiting box
    public void CollectBox(Order order, Vector2 where)
    {
        if (!Data.boxes.Remove(order))
            return;
        if (order.upgrade)
        {
            UpgradeType type = (UpgradeType)order.id;
            UpgradeInfo info = PartCatalog.Get(type);
            Data.upgrades[order.id] = Mathf.Min(info.prices.Length, Data.upgrades[order.id] + 1);
            UI.Say(info.name + " is now level " + Data.Level(type) + "!", 2f);
            if (type == UpgradeType.BuildSpace || type == UpgradeType.ToughCrates || type == UpgradeType.Helmet || type == UpgradeType.Bubble)
                Rocket.Rebuild(Data, false);
        }
        else
        {
            Data.owned[order.id]++;
            UI.Say("Got: " + order.Name + "!", 1.5f);
        }
        Data.Save();
        Sfx.Play(Sfx.Get("cash") != null ? "cash" : "buy");
        Effects.Sparks(where + Vector2.up * 0.5f, new Color(1f, 0.85f, 0.3f), 14);
        UI.RefreshFactory();
    }

    // ---------- Research ----------

    public void StartResearch(ResearchNode node)
    {
        if (!Data.CanResearch(node) || !string.IsNullOrEmpty(Data.researching) || Data.money < node.cost)
        {
            Sfx.Play("error");
            return;
        }
        Data.money -= node.cost;
        Data.researching = node.id;
        Data.researchLeft = node.seconds;
        Data.Save();
        Sfx.Play("buy");
        UI.Say("Researching " + node.name + "... (" + Mathf.RoundToInt(node.seconds / Data.ResearchSpeed) + " s)", 2f);
        UI.RefreshFactory();
        DevLog.Log(DevLog.Research, "Started " + node.id);
    }

    void UpdateResearch(float dt)
    {
        if (string.IsNullOrEmpty(Data.researching))
            return;
        Data.researchLeft -= dt;
        if (Data.researchLeft > 0f)
            return;
        ResearchNode node = Research.Get(Data.researching);
        Data.researched.Add(Data.researching);
        Data.researching = "";
        Data.researchLeft = 0f;
        Data.Save();
        Sfx.Play(Sfx.Get("bell") != null ? "bell" : "win");
        if (node != null)
            UI.Banner("Research done: " + node.name + "!", "New: " + Research.Unlocks(node.id));
        UI.RefreshFactory();
        UI.Build.Rebuild();
        DevLog.Log(DevLog.Research, "Finished " + (node != null ? node.id : "?"));
    }

    // ---------- Dev tools (dev mode only) ----------

    public void DevAddMoney(int amount)
    {
        Data.money += amount;
        Data.Save();
        UI.Say("DEV: +$" + amount, 1.5f);
    }

    public void DevResearchAll()
    {
        foreach (ResearchNode node in Research.All)
        {
            if (!Data.researched.Contains(node.id))
                Data.researched.Add(node.id);
        }
        Data.researching = "";
        Data.best = Mathf.Max(Data.best, 1f);
        Data.Save();
        UI.RefreshFactory();
        UI.Build.Rebuild();
        UI.Say("DEV: all research done", 1.5f);
    }

    public void DevGiveParts()
    {
        for (int i = 0; i < Data.owned.Length; i++)
        {
            PartInfo info = PartCatalog.Parts[i];
            if (info.onlyOne)
                Data.owned[i] = Mathf.Max(Data.owned[i], 1);
            else
                Data.owned[i] += info.IsBig ? 3 : 10;
        }
        Data.Save();
        UI.Build.Rebuild();
        UI.Say("DEV: +10 of every part", 1.5f);
    }

    public void DevMaxUpgrades()
    {
        for (int i = 0; i < Data.upgrades.Length; i++)
            Data.upgrades[i] = PartCatalog.Upgrades[i].prices.Length;
        Data.Save();
        if (State == GameState.Yard)
            Rocket.Rebuild(Data, false);
        UI.Say("DEV: all upgrades maxed", 1.5f);
    }

    // Debug mode: a free Cola made in 3 seconds, to watch the factory and the conveyor work
    public void DebugFreeOrder()
    {
        Data.orders.Add(new Order { upgrade = false, id = (int)PartType.Cola, timeLeft = 3f, makeTime = 3f });
        UI.Say("DEBUG: a free Cola is being made (3 s)", 2f);
        UI.RefreshFactory();
    }

    public void DevFinishFactory()
    {
        foreach (Order order in Data.orders)
            order.timeLeft = 0.01f;
        if (!string.IsNullOrEmpty(Data.researching))
            Data.researchLeft = 0.01f;
        UI.Say("DEV: orders and research finish now", 1.5f);
    }

    public void DevToggleGod()
    {
        GodMode = !GodMode;
        UI.Say("DEV: god mode " + (GodMode ? "ON" : "OFF"), 1.5f);
    }

    public void DevToggleInfiniteFuel()
    {
        InfiniteFuel = !InfiniteFuel;
        UI.Say("DEV: infinite fuel " + (InfiniteFuel ? "ON" : "OFF"), 1.5f);
    }

    // Jumps the flying rocket to a height (fly first)
    public void DevTeleport(float height)
    {
        if (State != GameState.Flight || Demo || !Rocket.Flying)
        {
            UI.Say("DEV: launch first (F at the pad), then teleport.", 2f);
            return;
        }
        Rocket.Teleport(height, 150f);
        UI.Say("DEV: teleported to " + World.Meters(height), 1.5f);
    }

    // Teacher demo: the rocket floats in space with meteors of different sizes moving in
    // different directions around it (good for a video). F8 or Esc to stop.
    public void StartDemo()
    {
        if (State != GameState.Yard && State != GameState.Flight)
            return;
        if (State == GameState.Flight)
            Flight.Clear();
        if (Data.Placed(PartType.Seat) == 0)
        {
            // Make sure there is something to show
            if (Data.Owned(PartType.Seat) == 0) Data.owned[(int)PartType.Seat] = 1;
            if (Data.Owned(PartType.Cola) < 2) Data.owned[(int)PartType.Cola] = 2;
            Data.layout.Add(new PlacedPart { x = 0, y = 0, type = PartType.Seat });
            Data.layout.Add(new PlacedPart { x = -1, y = 0, type = PartType.Cola });
            Data.layout.Add(new PlacedPart { x = 1, y = 0, type = PartType.Cola });
        }
        Demo = true;
        GodMode = true;
        Player.SitDown();
        Rocket.PlaceOnPad(Pad);
        Rocket.Launch(Data, 0f);
        SetState(GameState.Flight);
        Flight.StartDemo();
        UI.Say("TEACHER DEMO: meteors of different sizes moving in different directions.\nF8 to stop.", 4f);
    }

    public void StopDemo()
    {
        if (!Demo)
            return;
        GodMode = false;
        BackToYard();
    }
}
