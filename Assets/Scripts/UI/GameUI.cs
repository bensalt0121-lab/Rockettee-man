/*********************************************************************************************
 * COMPONENT OF: Game UI (made by the game in the Play scene)
 * REQUIRED DEPENDENCIES: RocketeeGame, UIKit, HudPanel, BuildPanel, FactoryPanel, MapView,
 *                        MusicWidget, TalkPanel, Settings, Input System package
 * DESCRIPTION: Everything on the screen in the Play scene. This script holds the parts that
 *              are always there (money, best height, research, messages, the "Press E"
 *              prompt, key hints, the music box) and the small screens (results, reaching the
 *              Sun, pause with settings and reset, dev tools, dev info). The big screens have
 *              their own scripts: HudPanel (flight), BuildPanel, FactoryPanel, MapView.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.2
 * VERSION 2.0: Cartoon UI, split into panels, map, music box, research and factory status,
 *              settings and reset in the pause menu, dev info.
 * VERSION 2.1: The guide on the left (tutorial + keys, H), debug mode.
 * VERSION 2.2: Talk box for the people in the yard.
 *********************************************************************************************/
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    public HudPanel Hud { get; private set; }
    public BuildPanel Build { get; private set; }
    public FactoryPanel Factory { get; private set; }
    public MapView Map { get; private set; }
    public MusicWidget Music { get; private set; }
    public DebugMode Debugger { get; private set; }
    public GuidePanel Guide { get; private set; }
    public TalkPanel Talk { get; private set; }

    private RocketeeGame game;
    private RectTransform root;

    private Text moneyText;
    private Text bestText;
    private Text statusText;
    private Text messageText;
    private Text promptText;
    private Text hintText;
    private float messageUntil;
    private int promptFrame = -10;

    private GameObject banner;
    private Text bannerTitle;
    private Text bannerText;
    private float bannerUntil;

    private GameObject resultsPanel;
    private Text resultsText;
    private GameObject winPanel;
    private Text winText;
    private GameObject pausePanel;
    private Text musicText;
    private Text soundText;
    private Button lightsButton;
    private Button shakeButton;
    private Button resetButton;
    private float resetConfirmUntil;
    private GameObject devPanel;
    private GameObject debugBox;
    private Text debugText;
    private float fpsTimer;
    private int fpsFrames;
    private float fps;

    public static GameUI Create(RocketeeGame game)
    {
        GameObject go = new GameObject("Game UI");
        GameUI ui = go.AddComponent<GameUI>();
        ui.game = game;
        ui.BuildAll();
        return ui;
    }

    // ---------- Called by the game ----------

    public void Say(string message, float seconds = 3f)
    {
        messageText.text = message;
        messageUntil = Time.unscaledTime + seconds;
    }

    // A big banner in the middle (milestones, research done)
    public void Banner(string title, string text)
    {
        bannerTitle.text = title;
        bannerText.text = text;
        bannerUntil = Time.unscaledTime + 3.5f;
        banner.SetActive(true);
    }

    public void ShowPrompt(string text)
    {
        promptText.text = text;
        promptFrame = Time.frameCount;
    }

    public void ShowFor(GameState state)
    {
        Hud.Show(state == GameState.Flight);
        Build.Show(state == GameState.Build);
        Factory.Show(state == GameState.Factory);
        resultsPanel.SetActive(state == GameState.Results);
        winPanel.SetActive(state == GameState.Won);
        if (state != GameState.Yard && state != GameState.Flight)
            Map.Show(false);

        switch (state)
        {
            case GameState.Yard:
                hintText.text = "A/D: run    Space: jump    E: use    F: fly    Tab: factory    M: map    Esc: pause";
                break;
            case GameState.Build:
                hintText.text = "Left click: place    Right click: remove    1-9: pick    P: pipe tool    W/S: scroll    E: done";
                break;
            case GameState.Factory:
                hintText.text = "Order parts and upgrades, start research    E, Tab or Esc: close";
                break;
            case GameState.Flight:
                hintText.text = game.Demo ? "TEACHER DEMO    F8: stop"
                    : "Hold SPACE: fire    A/D: tilt" + (game.Data.MentosPerFlight > 0 ? "    SHIFT: Mentos" : "") + "    M: map    R: give up    Esc: pause";
                break;
            default:
                hintText.text = "";
                break;
        }
    }

    public void ShowPause(bool paused)
    {
        pausePanel.SetActive(paused);
        if (paused)
            devPanel.SetActive(false);
        RefreshSettings();
    }

    public void ToggleDevPanel() => devPanel.SetActive(!devPanel.activeSelf);
    public void ToggleDebugInfo() => debugBox.SetActive(!debugBox.activeSelf);
    public void ToggleMap() => Map.Show(!Map.Visible);
    public void RefreshFactory() => Factory.Refresh();

    public void ShowResults(float height, int coinCount, int coinMoney, int earned, bool record, string crashReason, string milestones)
    {
        resultsText.text =
            (crashReason != null ? "<color=#ff8a80>CRASH! " + crashReason + "</color>\n" : "Out of fuel!\n") +
            "Height: <b>" + World.Meters(height) + "</b>" + (record ? "   <color=#ffe066>NEW RECORD!</color>" : "") + "\n" +
            "Coins: " + coinCount + "  (+$" + coinMoney + ")\n" +
            milestones +
            "You earned: <color=#ffe066>$" + earned + "</color>\n" +
            "Best: " + World.Meters(game.Data.best) + "    Next: " + NextGoal();
    }

    string NextGoal()
    {
        float best = game.Data.best;
        if (best < World.OxygenHeight) return "4 km (no air above!)";
        if (best < World.SpaceHeight) return "space at 10 km";
        if (best < World.MarsHeight) return "Mars at 20 km";
        return "the Sun at 100 km";
    }

    public void ShowWin()
    {
        string who = Settings.CharacterName(Settings.Character);
        winText.text = who + " flew from the Earth, through space, past Mars and all the way to the Sun!\n\n" +
            "You beat Rocketee Man in " + game.Data.flights + " flights.\n\nYou can keep playing and build an even crazier rocket.";
    }

    // ---------- Every frame ----------

    void Update()
    {
        moneyText.text = "$" + game.Data.money.ToString("N0");
        bestText.text = "Best: " + World.Meters(game.Data.best) + (Settings.DevMode ? "   [DEV F10]" : "");
        statusText.text = Status();

        if (Time.unscaledTime > messageUntil)
            messageText.text = "";
        if (banner.activeSelf && Time.unscaledTime > bannerUntil)
            banner.SetActive(false);
        promptText.gameObject.SetActive(promptFrame >= Time.frameCount - 1 && game.State == GameState.Yard && !game.Paused && !Map.Visible);

        Hud.Update();
        Build.Update();
        Factory.Update();
        Map.Update();
        Talk.Update();
        Music.Update();
        UpdateDebug();
        Guide.Update(Map.Visible || game.Paused || game.Demo || (Debugger != null && Debugger.Visible));
        // The guide on the left already shows the keys
        hintText.enabled = !Guide.Visible;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || game.JustChanged)
            return;

        if (keyboard.hKey.wasPressedThisFrame && !game.Paused)
            Guide.Toggle();

        if (keyboard.escapeKey.wasPressedThisFrame && Map.Visible)
            Map.Show(false);
        else if (keyboard.escapeKey.wasPressedThisFrame && game.Demo)
            game.StopDemo();
        else if (keyboard.escapeKey.wasPressedThisFrame && (game.State == GameState.Yard || game.State == GameState.Flight))
            game.SetPaused(!game.Paused);
        else if (game.State == GameState.Factory && (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame))
            game.CloseFactory();
        else if (game.State == GameState.Results && keyboard.enterKey.wasPressedThisFrame)
            game.BackToYard();
        else if (game.State == GameState.Won && keyboard.enterKey.wasPressedThisFrame)
            game.BackToYard();
        else if (game.State == GameState.Results && keyboard.fKey.wasPressedThisFrame)
            game.FlyAgain();
        else if (game.State == GameState.Results && keyboard.bKey.wasPressedThisFrame)
            game.BuildFromResults();
        else if (game.State == GameState.Results && (keyboard.sKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame))
            game.FactoryFromResults();
    }

    // What the factory and the research are doing (top right)
    string Status()
    {
        GameSave save = game.Data;
        string text = "";
        if (!string.IsNullOrEmpty(save.researching))
        {
            ResearchNode node = Research.Get(save.researching);
            text += "Research: " + (node != null ? node.name : "?") + " " + Mathf.CeilToInt(save.researchLeft / save.ResearchSpeed) + " s\n";
        }
        if (save.orders.Count > 0)
            text += "Making: " + save.orders[0].Name + " " + Mathf.CeilToInt(save.orders[0].timeLeft / save.FactorySpeed) + " s" + (save.orders.Count > 1 ? " (+" + (save.orders.Count - 1) + ")" : "") + "\n";
        if (save.boxes.Count > 0)
            text += "<color=#7dff8a>" + save.boxes.Count + " box" + (save.boxes.Count > 1 ? "es" : "") + " waiting on the conveyor!</color>";
        return text.TrimEnd('\n');
    }

    void UpdateDebug()
    {
        fpsFrames++;
        fpsTimer += Time.unscaledDeltaTime;
        if (fpsTimer >= 0.5f)
        {
            fps = fpsFrames / fpsTimer;
            fpsFrames = 0;
            fpsTimer = 0f;
        }
        if (!debugBox.activeSelf)
            return;

        Rocket rocket = game.Rocket;
        MeteorField field = game.Field;
        float height = rocket != null ? rocket.Height : 0f;
        debugText.text =
            "<b>DEV INFO (F9)</b>\n" +
            "FPS: " + Mathf.RoundToInt(fps) + "    State: " + game.State + (game.Demo ? " (demo)" : "") + "\n" +
            "Height: " + World.Meters(height) + "   Zone: " + World.ZoneName(height) + "\n" +
            "Speed: " + (rocket != null ? rocket.Speed.ToString("0.0") : "0") + " m/s\n" +
            "Mass: " + (rocket != null ? rocket.Mass.ToString("0.0") : "0") + " kg (with fuel)\n" +
            "Thrust: " + (rocket != null ? rocket.ThrustNow.ToString("0") : "0") + " N   Drag: " + (rocket != null ? rocket.DragNow.ToString("0") : "0") + " N\n" +
            "Gravity: " + (rocket != null ? rocket.GravityNow.ToString("0.00") : World.Gravity.ToString("0.00")) + " m/s2   Air: " + (World.AirDensity(height) * 100f).ToString("0.0") + "%\n" +
            "Meteors made: " + (field != null ? field.Generated : 0) + "   drawn: " + (field != null ? field.Drawn : 0) + "\n" +
            "Noise map: chunks " + MeteorField.ChunkSize + " m, value <= " + MeteorField.Threshold + "\n" +
            "Orders: " + game.Data.orders.Count + "   Boxes: " + game.Data.boxes.Count + "   Research: " + (game.Data.researching == "" ? "-" : game.Data.researching) + "\n" +
            "God: " + game.GodMode + "   Infinite fuel: " + game.InfiniteFuel;
    }

    // ---------- Making the UI ----------

    void BuildAll()
    {
        root = UIKit.MakeCanvas(gameObject, 50);

        // Money (top left)
        Image moneyBox = UIKit.Slot(root, "Money", Color.white);
        UIKit.Place(moneyBox.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -64f), new Vector2(250f, -12f));
        Image coin = UIKit.IconImage(moneyBox.transform, "coin", SpriteLib.Get("coin", UIKit.Gold, 16, 16));
        UIKit.Place(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, -17f), new Vector2(44f, 17f));
        moneyText = UIKit.Label(moneyBox.transform, "$0", 28, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(moneyText.rectTransform, Vector2.zero, Vector2.one, new Vector2(52f, 0f), new Vector2(-8f, 0f));

        // Best height and what the factory / research are doing (top right)
        Image bestBox = UIKit.Slot(root, "Best", Color.white);
        UIKit.Place(bestBox.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-330f, -56f), new Vector2(-14f, -12f));
        bestText = UIKit.Label(bestBox.transform, "", 19, TextAnchor.MiddleCenter, Color.white);
        UIKit.Fill(bestText.rectTransform, 6f);
        statusText = UIKit.Label(root, "", 15, TextAnchor.UpperRight, UIKit.TextDim);
        UIKit.Place(statusText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-380f, -130f), new Vector2(-16f, -60f));

        promptText = UIKit.Label(root, "", 22, TextAnchor.MiddleCenter, UIKit.Gold);
        UIKit.Place(promptText.rectTransform, new Vector2(0.1f, 0f), new Vector2(0.9f, 0f), new Vector2(0f, 64f), new Vector2(0f, 100f));

        // Key hints on a soft dark strip at the bottom
        Image hintBar = UIKit.Image(root, "Hint Bar", new Color(0.02f, 0.03f, 0.08f, 0.6f));
        UIKit.Place(hintBar.rectTransform, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 34f));
        hintText = UIKit.Label(hintBar.transform, "", 15, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.9f));
        UIKit.Place(hintText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 0f), new Vector2(-330f, 0f));

        Hud = new HudPanel(game, root);
        Guide = new GuidePanel(game, root);
        Talk = new TalkPanel(game, root);
        Build = new BuildPanel(game, root);
        Factory = new FactoryPanel(game, root);
        Music = new MusicWidget(root);
        BuildBanner();
        BuildResultsPanel();
        BuildWinPanel();
        // Messages on top of the factory and results screens, below the milestone banner
        messageText = UIKit.Label(root, "", 24, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(messageText.rectTransform, new Vector2(0.1f, 0.53f), new Vector2(0.9f, 0.66f), Vector2.zero, Vector2.zero);
        Map = new MapView(game, root);
        BuildPausePanel();
        BuildDevPanel();
        BuildDebugBox();
        Debugger = gameObject.AddComponent<DebugMode>();
        Debugger.Setup(game);
    }

    void BuildBanner()
    {
        Image back = UIKit.Sliced(root, "Banner", UIKit.PanelSprite, new Color(1f, 1f, 1f, 0.92f), 20f);
        UIKit.Place(back.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-330f, -230f), new Vector2(330f, -140f));
        banner = back.gameObject;
        bannerTitle = UIKit.Label(back.transform, "", 30, TextAnchor.MiddleCenter, UIKit.Gold);
        UIKit.Place(bannerTitle.rectTransform, new Vector2(0f, 0.45f), Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, -6f));
        bannerText = UIKit.Label(back.transform, "", 16, TextAnchor.MiddleCenter, UIKit.TextDim);
        UIKit.Place(bannerText.rectTransform, Vector2.zero, new Vector2(1f, 0.48f), new Vector2(14f, 6f), new Vector2(-14f, 0f));
        banner.SetActive(false);
    }

    void BuildResultsPanel()
    {
        RectTransform panel = UIKit.Window(root, "Results");
        UIKit.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-350f, -235f), new Vector2(350f, 235f));
        resultsPanel = panel.gameObject;

        Text title = UIKit.Label(panel, "FLIGHT OVER", 34, TextAnchor.MiddleCenter, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -66f), new Vector2(0f, -14f));
        Image textBack = UIKit.Slot(panel, "Text Box", Color.white);
        UIKit.Place(textBack.rectTransform, Vector2.zero, Vector2.one, new Vector2(22f, 82f), new Vector2(-22f, -70f));
        resultsText = UIKit.Label(textBack.transform, "", 19, TextAnchor.MiddleCenter, Color.white);
        UIKit.Fill(resultsText.rectTransform, 12f);

        (string label, string icon, Color color, System.Action action)[] buttons =
        {
            ("Fly again (F)", "rocket", UIKit.Green, game.FlyAgain),
            ("Build (B)", "wrench", UIKit.ButtonColor, game.BuildFromResults),
            ("Factory (S)", "factory", UIKit.Blue, game.FactoryFromResults),
            ("Yard (Enter)", "", UIKit.Grey, game.BackToYard),
        };
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = UIKit.IconButton(panel, buttons[i].icon, buttons[i].label, buttons[i].color, buttons[i].action, 16);
            float x = -326f + i * 164f;
            UIKit.Place((RectTransform)button.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 18f), new Vector2(x + 156f, 68f));
        }
        resultsPanel.SetActive(false);
    }

    void BuildWinPanel()
    {
        RectTransform panel = UIKit.Window(root, "Reached the Sun");
        UIKit.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360f, -220f), new Vector2(360f, 220f));
        winPanel = panel.gameObject;
        Text title = UIKit.Label(panel, "YOU REACHED THE SUN!", 38, TextAnchor.MiddleCenter, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -72f), new Vector2(0f, -16f));
        Image textBack = UIKit.Slot(panel, "Text Box", Color.white);
        UIKit.Place(textBack.rectTransform, Vector2.zero, Vector2.one, new Vector2(24f, 84f), new Vector2(-24f, -80f));
        winText = UIKit.Label(textBack.transform, "", 20, TextAnchor.MiddleCenter, Color.white);
        UIKit.Fill(winText.rectTransform, 14f);
        Button button = UIKit.Button(panel, "Keep playing (Enter)", UIKit.Green, game.BackToYard, 20);
        UIKit.Place((RectTransform)button.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-170f, 18f), new Vector2(170f, 68f));
        winPanel.SetActive(false);
    }

    void BuildPausePanel()
    {
        RectTransform panel = UIKit.Window(root, "Pause");
        UIKit.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-240f, -270f), new Vector2(240f, 270f));
        pausePanel = panel.gameObject;

        Text title = UIKit.Label(panel, "PAUSED", 36, TextAnchor.MiddleCenter, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -66f), new Vector2(0f, -14f));

        float top = -80f;
        Button resume = UIKit.Button(panel, "Resume (Esc)", UIKit.Green, () => game.SetPaused(false), 20);
        Row(panel, resume, ref top, 50f);
        musicText = VolumeRow(panel, ref top, () => Settings.MusicLevel--, () => Settings.MusicLevel++);
        soundText = VolumeRow(panel, ref top, () => Settings.SoundLevel--, () => Settings.SoundLevel++);
        lightsButton = UIKit.Button(panel, "", UIKit.Blue, () => { Settings.Lights = !Settings.Lights; RefreshSettings(); Say("Lights & glow change the next time the game loads.", 2.5f); }, 17);
        Row(panel, lightsButton, ref top, 44f);
        shakeButton = UIKit.Button(panel, "", UIKit.Blue, () => { Settings.ScreenShake = !Settings.ScreenShake; RefreshSettings(); }, 17);
        Row(panel, shakeButton, ref top, 44f);
        resetButton = UIKit.IconButton(panel, "reset", "", UIKit.Red, ResetClicked, 17);
        Row(panel, resetButton, ref top, 44f);
        if (Settings.DevMode)
        {
            Button dev = UIKit.Button(panel, "Dev Tools (F10)", UIKit.Purple, () => { game.SetPaused(false); devPanel.SetActive(true); }, 17);
            Row(panel, dev, ref top, 44f);
        }
        Button menu = UIKit.Button(panel, "Main Menu", UIKit.Grey, game.GoToMenu, 18);
        UIKit.Place((RectTransform)menu.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-150f, 18f), new Vector2(150f, 64f));

        pausePanel.SetActive(false);
    }

    static void Row(RectTransform panel, Button button, ref float top, float height)
    {
        UIKit.Place((RectTransform)button.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-160f, top - height), new Vector2(160f, top));
        top -= height + 8f;
    }

    Text VolumeRow(RectTransform panel, ref float top, System.Action down, System.Action up)
    {
        Button minus = UIKit.Button(panel, "-", UIKit.ButtonColor, () => { down(); RefreshSettings(); }, 26);
        UIKit.Place((RectTransform)minus.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-160f, top - 44f), new Vector2(-112f, top));
        Button plus = UIKit.Button(panel, "+", UIKit.ButtonColor, () => { up(); RefreshSettings(); }, 26);
        UIKit.Place((RectTransform)plus.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(112f, top - 44f), new Vector2(160f, top));
        Text text = UIKit.Label(panel, "", 20, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-108f, top - 44f), new Vector2(108f, top));
        top -= 52f;
        return text;
    }

    void RefreshSettings()
    {
        if (musicText == null)
            return;
        musicText.text = "Music: " + Settings.MusicLevel;
        soundText.text = "Sounds: " + Settings.SoundLevel;
        UIKit.SetButtonText(lightsButton, "Lights & glow: " + (Settings.Lights ? "ON" : "OFF"));
        UIKit.SetButtonText(shakeButton, "Screen shake: " + (Settings.ScreenShake ? "ON" : "OFF"));
        UIKit.SetButtonText(resetButton, Time.unscaledTime < resetConfirmUntil ? "Click again: delete EVERYTHING" : "Reset all progress");
    }

    // Two clicks so it is not pressed by accident
    void ResetClicked()
    {
        if (Time.unscaledTime < resetConfirmUntil)
        {
            game.ResetAll();
            return;
        }
        resetConfirmUntil = Time.unscaledTime + 3f;
        RefreshSettings();
    }

    // Dev tools (dev mode only): F10 or Pause > Dev Tools
    void BuildDevPanel()
    {
        RectTransform panel = UIKit.Window(root, "Dev Tools");
        UIKit.Place(panel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, -290f), new Vector2(474f, 280f));
        devPanel = panel.gameObject;

        Text title = UIKit.Label(panel, "DEV TOOLS (F10)", 22, TextAnchor.MiddleCenter, new Color(0.85f, 0.65f, 1f));
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -44f), new Vector2(0f, -10f));

        (string label, System.Action action)[] tools =
        {
            ("+ $1,000", () => game.DevAddMoney(1000)),
            ("+ $100,000", () => game.DevAddMoney(100000)),
            ("Research everything", game.DevResearchAll),
            ("+10 of every part", game.DevGiveParts),
            ("Max all upgrades", game.DevMaxUpgrades),
            ("Finish orders now", game.DevFinishFactory),
            ("God mode on/off", game.DevToggleGod),
            ("Infinite fuel on/off", game.DevToggleInfiniteFuel),
            ("Teleport 4 km", () => game.DevTeleport(4000f)),
            ("Teleport 10 km", () => game.DevTeleport(10500f)),
            ("Teleport 20 km", () => game.DevTeleport(19500f)),
            ("Teleport 95 km", () => game.DevTeleport(95000f)),
            ("TEACHER DEMO (F8)", () => { if (game.Demo) game.StopDemo(); else game.StartDemo(); }),
            ("Dev info (F9)", ToggleDebugInfo),
            ("DEBUG MODE (F7)", () => Debugger.Toggle()),
        };

        for (int i = 0; i < tools.Length; i++)
        {
            int column = i % 2;
            int row = i / 2;
            Button button = UIKit.Button(panel, tools[i].label, i == 12 || i == 14 ? UIKit.Gold : UIKit.Purple, tools[i].action, 15);
            float x = 16f + column * 218f;
            float y = -52f - row * 44f;
            UIKit.Place((RectTransform)button.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, y - 38f), new Vector2(x + 210f, y));
        }

        // Debug message groups on/off
        Text logTitle = UIKit.Label(panel, "Log groups (Console):", 15, TextAnchor.MiddleLeft, UIKit.TextDim);
        UIKit.Place(logTitle.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(18f, 64f), new Vector2(-10f, 88f));
        for (int i = 0; i < DevLog.Groups.Length; i++)
        {
            string group = DevLog.Groups[i];
            Button button = null;
            button = UIKit.Button(panel, group, UIKit.Grey, () =>
            {
                DevLog.Toggle(group);
                button.GetComponent<Image>().color = DevLog.IsOn(group) ? UIKit.Green : UIKit.Grey;
            }, 13);
            button.GetComponent<Image>().color = DevLog.IsOn(group) ? UIKit.Green : UIKit.Grey;
            // All groups fit in one row (436 wide)
            float width = 436f / DevLog.Groups.Length;
            float x = 16f + i * width;
            UIKit.Place((RectTransform)button.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(x, 18f), new Vector2(x + width - 4f, 58f));
        }
        devPanel.SetActive(false);
    }

    void BuildDebugBox()
    {
        Image back = UIKit.Slot(root, "Dev Info", new Color(1f, 1f, 1f, 0.95f));
        UIKit.Place(back.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-480f, -420f), new Vector2(-64f, -150f));
        debugBox = back.gameObject;
        debugText = UIKit.Label(back.transform, "", 14, TextAnchor.UpperLeft, new Color(0.75f, 1f, 0.8f));
        UIKit.Fill(debugText.rectTransform, 12f);
        debugBox.SetActive(false);
    }
}
