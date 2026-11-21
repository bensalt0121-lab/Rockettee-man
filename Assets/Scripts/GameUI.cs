/*********************************************************************************************
 * COMPONENT OF: Game UI (made by the game in the Play scene)
 * REQUIRED DEPENDENCIES: RocketeeGame, UIKit, Settings, Stages, Meteor, SkyCoin, uGUI,
 *                        Input System package
 * DESCRIPTION: Everything on the screen in the Play scene: money and best height, messages,
 *              the "Press E" prompt, the shop (a scroll list: click Buy), the build bar with
 *              your parts, and while flying: height and speed, the cola / air / heat / nitro
 *              meters, the RADAR (shows the meteors, junk and coins ahead of you, and flashes
 *              red when something is in your way), Mentos and bubbles left, then the results
 *              and stage clear screens, the pause menu (Esc) and the dev tools (F10, dev mode).
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.3
 * VERSION 1.1: Quick buttons after a flight, milestones.
 * VERSION 1.2: Stages, scrolling shop, two-row build bar, heat meter, dev tools.
 * VERSION 1.3: Pixel-art UI style, radar, speed (crush speed), air and nitro meters, Mentos and
 *              bubbles, pictures for the upgrades in the shop, Tab for the shop.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    static readonly Color SelectedColor = new Color(1f, 0.85f, 0.3f);
    static readonly Color NewColor = new Color(0.4f, 1f, 0.5f);
    static readonly Color RadarGreen = new Color(0.35f, 1f, 0.5f);

    // A bar with a label (cola, air, heat, nitro)
    class Meter
    {
        public GameObject root;
        public RectTransform rect;
        public Image fill;
        public Text label;
    }

    private RocketeeGame game;
    private RectTransform root;

    private Text moneyText;
    private Text bestText;
    private Text messageText;
    private Text promptText;
    private Text hintText;
    private float messageUntil;
    private int promptFrame = -10;

    private GameObject flightHud;
    private Text heightText;
    private Text speedText;
    private Meter fuelMeter;
    private Meter airMeter;
    private Meter heatMeter;
    private Meter nitroMeter;
    private RectTransform heightMarker;
    private RectTransform bestMarker;
    private Text gadgetText;
    private GameObject gadgetBox;

    // Radar
    private Image radarBack;
    private RectTransform radarArea;
    private RectTransform radarRocket;
    private Text radarTitle;
    private readonly List<Image> radarDots = new List<Image>();
    private Sprite dotSprite;
    private float beepTimer;

    private GameObject buildPanel;
    private Text buildAdvice;
    private readonly List<(PartType type, Image background, Text count)> buildButtons = new List<(PartType, Image, Text)>();
    private readonly List<PartType> buildBarParts = new List<PartType>();

    private GameObject shopPanel;
    private RectTransform shopList;
    private ScrollRect shopScroll;
    private Text shopMoney;

    private GameObject resultsPanel;
    private Text resultsText;
    private GameObject winPanel;
    private Text winTitle;
    private Text winText;
    private Button winButton;

    private GameObject pausePanel;
    private Text musicText;
    private Text soundText;
    private GameObject devPanel;

    // The parts in the build bar, in order (number keys 1-9 pick these)
    public IReadOnlyList<PartType> BuildBarParts => buildBarParts;

    public static GameUI Create(RocketeeGame game)
    {
        GameObject go = new GameObject("Game UI");
        GameUI ui = go.AddComponent<GameUI>();
        ui.game = game;
        ui.Build();
        return ui;
    }

    // ---------- Called by the game ----------

    public void Say(string message, float seconds = 3f)
    {
        messageText.text = message;
        messageUntil = Time.unscaledTime + seconds;
    }

    // Call every frame while the prompt should show
    public void ShowPrompt(string text)
    {
        promptText.text = text;
        promptFrame = Time.frameCount;
    }

    public void ShowFor(GameState state)
    {
        flightHud.SetActive(state == GameState.Flight);
        buildPanel.SetActive(state == GameState.Build);
        shopPanel.SetActive(state == GameState.Shop);
        resultsPanel.SetActive(state == GameState.Results);
        winPanel.SetActive(state == GameState.Won);

        StageInfo stage = game.Data.Stage;
        switch (state)
        {
            case GameState.Yard:
                hintText.text = "Stage " + (game.Data.stage + 1) + ": " + stage.name + " (" + Mathf.RoundToInt(stage.goalHeight) + " m)"
                    + "     A/D: run   Space: jump   E: use   F: fly   Tab: shop   Esc: pause";
                break;
            case GameState.Build: hintText.text = "Left click (or drag): place    Right click: remove    1-9: pick a part    E: done"; break;
            case GameState.Shop: hintText.text = "Click Buy    Mouse wheel: scroll    E, Tab or Esc: close the shop"; break;
            case GameState.Flight:
                hintText.text = "Hold SPACE: spray    A/D: tilt" + (game.Data.MentosPerFlight > 0 ? "    SHIFT: Mentos" : "") + "    R: give up    Esc: pause";
                break;
            default: hintText.text = ""; break;
        }

        if (state == GameState.Build)
            RefreshBuildBar();
        if (state == GameState.Shop)
        {
            RefreshShop();
            shopScroll.verticalNormalizedPosition = 1f;
        }
        if (state == GameState.Flight)
            ArrangeMeters();
    }

    public void ShowPause(bool paused)
    {
        pausePanel.SetActive(paused);
        if (paused)
            devPanel.SetActive(false);
        RefreshVolumes();
    }

    public void ToggleDevPanel()
    {
        devPanel.SetActive(!devPanel.activeSelf);
    }

    public void ShowResults(float height, int coinCount, int coinMoney, int earned, bool record, string crashReason, string milestones)
    {
        float stageMoney = game.Data.StageMoney;
        resultsText.text =
            (crashReason != null ? "CRASH! " + crashReason + "\n" : "Out of cola!\n") +
            "Height: " + Mathf.RoundToInt(height) + " m" + (record ? "   NEW RECORD!" : "") + "\n" +
            "Coins: " + coinCount + "  (+$" + coinMoney + ")\n" +
            milestones +
            (stageMoney > 1f ? game.Data.Stage.from + " bonus: x" + stageMoney + " money\n" : "") +
            "You earned: $" + earned + "\n" +
            "Best: " + Mathf.RoundToInt(game.Data.Best) + " m    " + game.Data.Stage.goalName + ": " + Mathf.RoundToInt(game.GoalHeight) + " m";
    }

    public void ShowWin()
    {
        StageInfo stage = game.Data.Stage;
        string who = Settings.CharacterName(Settings.Character);

        if (game.OnLastStage)
        {
            winTitle.text = "YOU REACHED THE SUN!";
            winText.text =
                who + " flew from Earth to the Moon, to Mars and all the way to the Sun on cola power!\n\n" +
                "You beat Rocketee Man in " + game.Data.flights + " flights.\n\n" +
                "You can keep playing and build an even crazier rocket.";
            UIKit.SetButtonText(winButton, "Keep playing (Enter)");
        }
        else
        {
            StageInfo next = Stages.Get(game.Data.stage + 1);
            winTitle.text = "YOU REACHED " + stage.goalName.ToUpper() + "!";
            winText.text =
                "Stage " + (game.Data.stage + 1) + " cleared!\n\n" +
                "Next: Stage " + (game.Data.stage + 2) + " - " + next.name + " (" + Mathf.RoundToInt(next.goalHeight) + " m)\n" +
                next.news;
            UIKit.SetButtonText(winButton, "Go to stage " + (game.Data.stage + 2) + " (Enter)");
        }
    }

    // ---------- Every frame ----------

    void Update()
    {
        moneyText.text = "$" + game.Data.money;
        bestText.text = "Stage " + (game.Data.stage + 1) + "   Best: " + Mathf.RoundToInt(game.Data.Best) + " m" + (Settings.DevMode ? "   [DEV: F10]" : "");

        if (Time.unscaledTime > messageUntil)
            messageText.text = "";
        promptText.gameObject.SetActive(promptFrame >= Time.frameCount - 1 && game.State == GameState.Yard && !game.Paused);

        if (game.State == GameState.Flight)
            UpdateFlightHud();
        if (game.State == GameState.Build && buildAdvice != null)
            buildAdvice.text = game.Build.Advice();

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || game.JustChanged)
            return;

        if (keyboard.escapeKey.wasPressedThisFrame && (game.State == GameState.Yard || game.State == GameState.Flight))
            game.SetPaused(!game.Paused);
        else if (game.State == GameState.Shop && (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame))
            game.CloseShop();
        // Only Enter (not Space), so holding Space at the end of a flight doesn't skip the results
        else if (game.State == GameState.Results && keyboard.enterKey.wasPressedThisFrame)
            game.BackToYard();
        else if (game.State == GameState.Won && keyboard.enterKey.wasPressedThisFrame)
            game.NextStage();
        else if (game.State == GameState.Results && keyboard.fKey.wasPressedThisFrame)
            game.FlyAgain();
        else if (game.State == GameState.Results && keyboard.bKey.wasPressedThisFrame)
            game.BuildFromResults();
        else if (game.State == GameState.Results && (keyboard.sKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame))
            game.ShopFromResults();
    }

    void UpdateFlightHud()
    {
        Rocket rocket = game.Rocket;
        float height = game.Flight.Height;
        heightText.text = Mathf.RoundToInt(height) + " m";

        if (rocket == null)
            return;

        // Speed, and a hint when you are fast enough to crush small meteors
        float speed = rocket.Body.linearVelocity.magnitude;
        bool crush = speed >= game.crushSpeed && rocket.Flying && !rocket.Crashed;
        speedText.text = Mathf.RoundToInt(speed) + " m/s" + (crush ? "  CRUSH SPEED!" : "");
        speedText.color = crush ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 1f, 1f, 0.85f);

        SetMeter(fuelMeter, rocket.FuelFraction, "COLA  " + rocket.FuelLitres.ToString("0.0") + " L", new Color(0.6f, 0.32f, 0.12f));

        if (airMeter.root.activeSelf)
        {
            float air = rocket.Oxygen;
            float max = Mathf.Max(1f, rocket.MaxOxygen);
            bool low = air <= 5f && Mathf.FloorToInt(Time.time * 4f) % 2 == 0;
            SetMeter(airMeter, air / max, low ? "LOW AIR!" : "AIR  " + Mathf.CeilToInt(air) + " s", low ? new Color(1f, 0.25f, 0.2f) : new Color(0.35f, 0.8f, 1f));
        }

        if (heatMeter.root.activeSelf)
        {
            float heat = rocket.Heat;
            bool flash = heat > 0.75f && Mathf.FloorToInt(Time.time * 4f) % 2 == 0;
            SetMeter(heatMeter, heat, flash ? "TOO HOT!" : "HEAT", Color.Lerp(new Color(1f, 0.8f, 0.2f), new Color(1f, 0.15f, 0.1f), heat));
        }

        bool nitro = rocket.HasNitroEngine;
        if (nitroMeter.root.activeSelf != nitro)
            ArrangeMeters();
        if (nitro)
        {
            float left = rocket.NitroFraction;
            string label = left <= 0f ? "NITRO (needs N2 tank + battery)" : rocket.NitroActive ? "NITRO x1.7!" : "NITRO";
            SetMeter(nitroMeter, left, label, rocket.NitroActive ? new Color(0.6f, 0.95f, 1f) : new Color(0.3f, 0.55f, 0.95f));
        }

        float now = Mathf.Clamp01(height / game.GoalHeight);
        float best = Mathf.Clamp01(game.Data.Best / game.GoalHeight);
        heightMarker.anchorMin = heightMarker.anchorMax = new Vector2(0.5f, now);
        bestMarker.anchorMin = new Vector2(0f, best);
        bestMarker.anchorMax = new Vector2(1f, best);

        // Mentos and bubbles left
        string gadgets = "";
        if (game.Data.MentosPerFlight > 0)
            gadgets += (rocket.MentosActive ? "<color=#ffffff>MENTOS FOAM!</color>" : "MENTOS: " + Pips(rocket.MentosLeft, game.Data.MentosPerFlight) + "  SHIFT") + "\n";
        if (rocket.MaxBubbles > 0)
            gadgets += "BUBBLES: " + Pips(rocket.Bubbles, rocket.MaxBubbles);
        gadgetBox.SetActive(gadgets.Length > 0);
        gadgetText.text = gadgets.TrimEnd('\n');

        UpdateRadar(rocket);
    }

    // "##-" style dots: filled for what is left
    static string Pips(int left, int max)
    {
        string text = "";
        for (int i = 0; i < max; i++)
            text += i < left ? "<color=#ffe066>#</color>" : "<color=#666666>-</color>";
        return text;
    }

    static void SetMeter(Meter meter, float fraction, string label, Color color)
    {
        meter.fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        meter.fill.color = color;
        meter.label.text = label;
    }

    // Shows only the meters this flight needs, stacked from the bottom
    void ArrangeMeters()
    {
        StageInfo stage = game.Data.Stage;
        Rocket rocket = game.Rocket;
        airMeter.root.SetActive(stage.needsOxygen);
        heatMeter.root.SetActive(stage.heat);
        nitroMeter.root.SetActive(rocket != null && rocket.HasNitroEngine);

        float y = 44f;
        foreach (Meter meter in new[] { fuelMeter, airMeter, heatMeter, nitroMeter })
        {
            if (!meter.root.activeSelf)
                continue;
            UIKit.Place(meter.rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-210f, y), new Vector2(210f, y + 26f));
            y += 31f;
        }
    }

    // ---------- Radar ----------

    // Meteors, fireballs and junk ahead of the rocket (and coins), seen from above the rocket.
    // The rocket is the white mark near the bottom; things above it are ahead of you.
    void UpdateRadar(Rocket rocket)
    {
        float ahead = game.Data.RadarRange;
        const float behind = 12f;
        const float side = 22f;
        Vector2 center = rocket.Center;
        float speed = Mathf.Max(0f, rocket.Body.linearVelocity.y);
        float dangerDistance = 10f + speed * 1.2f;
        bool danger = false;
        int used = 0;

        radarRocket.anchorMin = radarRocket.anchorMax = new Vector2(0.5f, behind / (ahead + behind));
        radarTitle.text = "RADAR " + Mathf.RoundToInt(ahead) + " m";

        foreach (Meteor meteor in Meteor.All)
        {
            if (meteor == null || meteor.Used)
                continue;
            Vector2 offset = (Vector2)meteor.transform.position - center;
            if (offset.y < -behind || offset.y > ahead || Mathf.Abs(offset.x) > side)
                continue;

            Color color = meteor.kind == HazardKind.Fireball ? new Color(1f, 0.45f, 0.15f)
                : meteor.kind == HazardKind.Junk ? new Color(0.85f, 0.88f, 0.95f)
                : meteor.size >= 3 ? new Color(1f, 0.35f, 0.25f) : new Color(0.95f, 0.7f, 0.4f);
            float size = meteor.size >= 3 ? 11f : meteor.size == 2 ? 8f : 6f;
            PlaceDot(used++, offset, ahead, behind, side, color, size);

            // Something right in your way
            if (offset.y > 0f && offset.y < dangerDistance && Mathf.Abs(offset.x) < rocket.Radius + 0.9f)
                danger = true;
        }

        foreach (SkyCoin coin in SkyCoin.All)
        {
            if (coin == null)
                continue;
            Vector2 offset = (Vector2)coin.transform.position - center;
            if (offset.y < -behind || offset.y > ahead || Mathf.Abs(offset.x) > side)
                continue;
            PlaceDot(used++, offset, ahead, behind, side, new Color(1f, 0.85f, 0.2f, 0.8f), 4f);
        }

        for (int i = used; i < radarDots.Count; i++)
            radarDots[i].enabled = false;

        // Flashes red and beeps when something is in your way
        bool flash = danger && Mathf.FloorToInt(Time.time * 8f) % 2 == 0;
        radarBack.color = flash ? new Color(1f, 0.45f, 0.45f) : Color.white;
        radarTitle.color = danger ? new Color(1f, 0.4f, 0.35f) : RadarGreen;
        beepTimer -= Time.deltaTime;
        if (danger && beepTimer <= 0f && rocket.Flying && !rocket.Crashed)
        {
            beepTimer = 0.9f;
            Sfx.Play(Sfx.Get("beep") != null ? "beep" : "click", 0.5f);
        }
    }

    void PlaceDot(int index, Vector2 offset, float ahead, float behind, float side, Color color, float size)
    {
        while (radarDots.Count <= index)
        {
            Image dot = UIKit.Image(radarArea, "Blip", Color.white);
            dot.sprite = dotSprite;
            dot.raycastTarget = false;
            radarDots.Add(dot);
        }

        Image blip = radarDots[index];
        blip.enabled = true;
        blip.color = color;
        Vector2 anchor = new Vector2(0.5f + offset.x / side * 0.5f, (offset.y + behind) / (ahead + behind));
        blip.rectTransform.anchorMin = blip.rectTransform.anchorMax = anchor;
        blip.rectTransform.sizeDelta = new Vector2(size, size);
    }

    void RefreshVolumes()
    {
        if (musicText != null)
            musicText.text = "Music: " + Settings.MusicLevel;
        if (soundText != null)
            soundText.text = "Sounds: " + Settings.SoundLevel;
    }

    // ---------- Build bar ----------

    public void RefreshBuildBar()
    {
        foreach (var button in buildButtons)
        {
            int left = game.Data.Available(button.type);
            PartInfo info = PartCatalog.Get(button.type);
            button.count.text = info.name + "\n" + left + " left";
            button.background.color = button.type == game.Build.Selected ? SelectedColor : (left > 0 ? new Color(0.85f, 0.88f, 0.95f) : new Color(0.5f, 0.5f, 0.55f, 0.6f));
        }
    }

    // ---------- Shop ----------

    public void RefreshShop()
    {
        foreach (Transform child in shopList)
        {
            // Hidden right away so the list does not show old and new rows for a frame
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        GameSave save = game.Data;
        shopMoney.text = "You have $" + save.money;

        AddHeader("PARTS");
        foreach (PartInfo info in PartCatalog.Parts)
        {
            if (info.retired || !save.Unlocked(info))
                continue;
            // You only need one seat (and there is a free one lying in the yard)
            if (info.type == PartType.Seat && (save.Owned(PartType.Seat) > 0 || !save.collected.Contains("starter_seat")))
                continue;

            PartType type = info.type;
            int price = game.PriceOf(type);
            bool isNew = info.unlockStage > 0 && info.unlockStage == save.stage;
            bool owned = info.onlyOne && save.Owned(type) > 0;
            AddShopRow(SpriteLib.Get(info.sprite, info.color, 32 * info.width, 32 * info.height), (isNew ? "NEW! " : "") + info.name, info.description,
                "You have " + save.Owned(type), owned ? "OWNED" : "$" + price, !owned && save.money >= price, () => game.BuyPart(type), isNew);
        }

        AddHeader("UPGRADES");
        foreach (UpgradeInfo upgrade in PartCatalog.Upgrades)
        {
            if (!save.Unlocked(upgrade))
                continue;

            UpgradeType type = upgrade.type;
            int level = save.Level(type);
            bool maxed = level >= upgrade.prices.Length;
            int price = maxed ? 0 : upgrade.prices[level];
            bool isNew = upgrade.unlockStage > 0 && upgrade.unlockStage == save.stage;
            Sprite icon = upgrade.sprite != null ? SpriteLib.Get(upgrade.sprite, UIKit.Gold) : null;
            AddShopRow(icon, (isNew ? "NEW! " : "") + upgrade.name, upgrade.description, "Level " + level + "/" + upgrade.prices.Length,
                maxed ? "MAX" : "$" + price, !maxed && save.money >= price, () => game.BuyUpgrade(type), isNew);
        }
    }

    void AddHeader(string title)
    {
        Text header = UIKit.Label(shopList, title, 22, TextAnchor.LowerLeft, UIKit.Gold);
        LayoutElement layout = header.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 34f;
    }

    void AddShopRow(Sprite icon, string title, string description, string owned, string price, bool canBuy, System.Action buy, bool isNew)
    {
        Image back = UIKit.Slot(shopList, "Row", isNew ? new Color(0.75f, 1f, 0.8f) : Color.white);
        RectTransform row = back.rectTransform;
        LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 58f;

        if (icon != null)
        {
            Image image = UIKit.Image(row, "Icon", Color.white);
            image.sprite = icon;
            image.preserveAspect = true;
            UIKit.Place(image.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(12f, 8f), new Vector2(58f, -8f));
        }

        Text name = UIKit.Label(row, title + "\n<size=" + Mathf.RoundToInt(14 * UIKit.FontScale) + "><color=#c8d0ff>" + description + "</color></size>", 18, TextAnchor.MiddleLeft, isNew ? NewColor : Color.white);
        UIKit.Place(name.rectTransform, new Vector2(0f, 0f), new Vector2(0.64f, 1f), new Vector2(68f, 0f), Vector2.zero);

        Text ownedText = UIKit.Label(row, owned, 15, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.75f));
        UIKit.Place(ownedText.rectTransform, new Vector2(0.64f, 0f), new Vector2(0.79f, 1f), Vector2.zero, Vector2.zero);

        bool noPrice = price == "MAX" || price == "OWNED";
        Button button = UIKit.Button(row, noPrice ? price : "Buy " + price, canBuy ? UIKit.Green : UIKit.Grey, buy);
        button.interactable = canBuy;
        UIKit.Place((RectTransform)button.transform, new Vector2(0.8f, 0f), new Vector2(1f, 1f), new Vector2(0f, 8f), new Vector2(-10f, -8f));
    }

    // ---------- Making the UI ----------

    void Build()
    {
        root = UIKit.MakeCanvas(gameObject, 50);
        dotSprite = SpriteLib.Circle(16, Color.white);

        // Money (top left) and stage / best (top right) in little slots
        Image moneyBox = UIKit.Slot(root, "Money", Color.white);
        UIKit.Place(moneyBox.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -62f), new Vector2(230f, -12f));
        Image coin = UIKit.Image(moneyBox.transform, "Coin", Color.white);
        coin.sprite = SpriteLib.Get("coin", UIKit.Gold, 16, 16);
        UIKit.Place(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, -14f), new Vector2(40f, 14f));
        moneyText = UIKit.Label(moneyBox.transform, "$0", 28, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(moneyText.rectTransform, Vector2.zero, Vector2.one, new Vector2(48f, 0f), new Vector2(-8f, 0f));

        Image bestBox = UIKit.Slot(root, "Best", Color.white);
        UIKit.Place(bestBox.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-400f, -56f), new Vector2(-14f, -12f));
        bestText = UIKit.Label(bestBox.transform, "Best: 0 m", 20, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(bestText.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-8f, 0f));

        messageText = UIKit.Label(root, "", 26, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(messageText.rectTransform, new Vector2(0.1f, 0.68f), new Vector2(0.9f, 0.8f), Vector2.zero, Vector2.zero);
        promptText = UIKit.Label(root, "", 24, TextAnchor.MiddleCenter, UIKit.Gold);
        UIKit.Place(promptText.rectTransform, new Vector2(0.1f, 0f), new Vector2(0.9f, 0f), new Vector2(0f, 60f), new Vector2(0f, 100f));

        // Key hints on a dark strip at the bottom
        Image hintBar = UIKit.Image(root, "Hint Bar", new Color(0.02f, 0.02f, 0.06f, 0.55f));
        hintBar.raycastTarget = false;
        UIKit.Place(hintBar.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 34f));
        hintText = UIKit.Label(hintBar.transform, "", 16, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.9f));
        UIKit.Place(hintText.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));

        BuildFlightHud();
        BuildBuildPanel();
        BuildShopPanel();
        BuildResultsPanel();
        BuildWinPanel();
        BuildPausePanel();
        BuildDevPanel();
    }

    Meter MakeMeter(RectTransform parent, string name, Color color)
    {
        Image back = UIKit.Slot(parent, name, Color.white);
        Meter meter = new Meter { root = back.gameObject, rect = back.rectTransform };
        meter.fill = UIKit.Image(back.transform, "Fill", color);
        UIKit.Place(meter.fill.rectTransform, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        meter.label = UIKit.Label(back.transform, name.ToUpper(), 15, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(meter.label.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return meter;
    }

    void BuildFlightHud()
    {
        flightHud = new GameObject("Flight HUD", typeof(RectTransform));
        RectTransform hud = (RectTransform)flightHud.transform;
        hud.SetParent(root, false);
        UIKit.Place(hud, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        heightText = UIKit.Label(hud, "0 m", 48, TextAnchor.UpperCenter, Color.white);
        UIKit.Place(heightText.rectTransform, new Vector2(0.3f, 1f), new Vector2(0.7f, 1f), new Vector2(0f, -76f), new Vector2(0f, -10f));
        speedText = UIKit.Label(hud, "0 m/s", 18, TextAnchor.UpperCenter, Color.white);
        UIKit.Place(speedText.rectTransform, new Vector2(0.3f, 1f), new Vector2(0.7f, 1f), new Vector2(0f, -104f), new Vector2(0f, -76f));

        // Meters at the bottom (placed by ArrangeMeters)
        fuelMeter = MakeMeter(hud, "Cola", new Color(0.6f, 0.32f, 0.12f));
        airMeter = MakeMeter(hud, "Air", new Color(0.35f, 0.8f, 1f));
        heatMeter = MakeMeter(hud, "Heat", new Color(1f, 0.6f, 0.1f));
        nitroMeter = MakeMeter(hud, "Nitro", new Color(0.3f, 0.55f, 0.95f));
        ArrangeMeters();

        // Height bar on the right with the goal (Moon, Mars or Sun) at the top
        Image bar = UIKit.Slot(hud, "Height Bar", Color.white);
        UIKit.Place(bar.rectTransform, new Vector2(1f, 0.17f), new Vector2(1f, 0.8f), new Vector2(-50f, 0f), new Vector2(-26f, 0f));
        StageInfo stage = game.Data.Stage;
        Image goalIcon = UIKit.Image(hud, "Goal Icon", Color.white);
        goalIcon.sprite = SpriteLib.Get(stage.goalSprite, new Color(0.8f, 0.8f, 0.78f), 256, 256);
        UIKit.Place(goalIcon.rectTransform, new Vector2(1f, 0.8f), new Vector2(1f, 0.8f), new Vector2(-62f, 4f), new Vector2(-14f, 52f));
        bestMarker = UIKit.Image(bar.transform, "Best", UIKit.Gold).rectTransform;
        UIKit.Place(bestMarker, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(-6f, -2f), new Vector2(6f, 2f));
        heightMarker = UIKit.Image(bar.transform, "You", Color.white).rectTransform;
        heightMarker.sizeDelta = new Vector2(26f, 8f);

        // Radar in the bottom left corner
        radarBack = UIKit.Slot(hud, "Radar", Color.white);
        UIKit.Place(radarBack.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 44f), new Vector2(194f, 320f));
        radarTitle = UIKit.Label(radarBack.transform, "RADAR", 14, TextAnchor.UpperCenter, RadarGreen);
        UIKit.Place(radarTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -26f), new Vector2(0f, -6f));
        Image screen = UIKit.Image(radarBack.transform, "Screen", new Color(0.05f, 0.25f, 0.12f, 0.9f));
        UIKit.Place(screen.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-10f, -28f));
        screen.gameObject.AddComponent<RectMask2D>();
        radarArea = screen.rectTransform;
        // Grid lines
        for (int i = 1; i < 4; i++)
        {
            Image line = UIKit.Image(radarArea, "Line", new Color(RadarGreen.r, RadarGreen.g, RadarGreen.b, 0.18f));
            UIKit.Place(line.rectTransform, new Vector2(0f, i / 4f), new Vector2(1f, i / 4f), new Vector2(0f, -1f), new Vector2(0f, 1f));
        }
        Image middle = UIKit.Image(radarArea, "Line", new Color(RadarGreen.r, RadarGreen.g, RadarGreen.b, 0.18f));
        UIKit.Place(middle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(-1f, 0f), new Vector2(1f, 0f));
        Image rocketMark = UIKit.Image(radarArea, "Rocket", Color.white);
        rocketMark.sprite = SpriteLib.Get("seat", Color.white);
        rocketMark.preserveAspect = true;
        radarRocket = rocketMark.rectTransform;
        radarRocket.sizeDelta = new Vector2(14f, 14f);

        // Mentos and bubbles in the bottom right corner
        Image gadgets = UIKit.Slot(hud, "Gadgets", Color.white);
        UIKit.Place(gadgets.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-300f, 44f), new Vector2(-64f, 104f));
        gadgetBox = gadgets.gameObject;
        gadgetText = UIKit.Label(gadgets.transform, "", 16, TextAnchor.MiddleLeft, Color.white);
        UIKit.Place(gadgetText.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-8f, 0f));

        flightHud.SetActive(false);
    }

    void BuildBuildPanel()
    {
        RectTransform panel = UIKit.Window(root, "Build Bar");
        UIKit.Place(panel, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(6f, 36f), new Vector2(-6f, 220f));
        buildPanel = panel.gameObject;

        // Parts in two rows
        RectTransform grid = new GameObject("Parts", typeof(RectTransform)).GetComponent<RectTransform>();
        grid.SetParent(panel, false);
        UIKit.Place(grid, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 36f), new Vector2(-150f, -10f));
        GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(92f, 64f);
        layout.spacing = new Vector2(5f, 6f);
        layout.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        layout.constraintCount = 2;
        layout.startAxis = GridLayoutGroup.Axis.Horizontal;
        layout.childAlignment = TextAnchor.MiddleCenter;

        GameSave save = game.Data;
        foreach (PartInfo info in PartCatalog.Parts)
        {
            // Parts sold in this stage, or ones you already have
            if (info.retired || (!save.Unlocked(info) && save.Owned(info.type) == 0))
                continue;

            PartType type = info.type;
            buildBarParts.Add(type);
            int keyNumber = buildBarParts.Count;

            Button button = UIKit.Button(grid, "", Color.white, () => game.Build.Select(type));
            Image background = button.GetComponent<Image>();

            Image icon = UIKit.Image(button.transform, "Icon", Color.white);
            icon.sprite = SpriteLib.Get(info.sprite, info.color, 32 * info.width, 32 * info.height);
            icon.preserveAspect = true;
            UIKit.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-17f, -36f), new Vector2(17f, -5f));

            Text count = UIKit.Label(button.transform, info.name, 11, TextAnchor.LowerCenter, new Color(0.08f, 0.08f, 0.14f), false);
            UIKit.Place(count.rectTransform, Vector2.zero, Vector2.one, new Vector2(3f, 5f), new Vector2(-3f, -34f));

            if (keyNumber <= 9)
            {
                Text key = UIKit.Label(button.transform, keyNumber.ToString(), 12, TextAnchor.UpperLeft, new Color(0f, 0f, 0f, 0.6f), false);
                UIKit.Place(key.rectTransform, Vector2.zero, Vector2.one, new Vector2(7f, 0f), new Vector2(0f, -4f));
            }
            if (info.IsBig)
            {
                Text size = UIKit.Label(button.transform, info.width + "x" + info.height, 11, TextAnchor.UpperRight, new Color(0f, 0f, 0f, 0.6f), false);
                UIKit.Place(size.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-7f, -4f));
            }

            buildButtons.Add((type, background, count));
        }

        Button done = UIKit.Button(panel, "Done (E)", UIKit.Green, () => game.ExitBuild());
        UIKit.Place((RectTransform)done.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-142f, -82f), new Vector2(-12f, -12f));
        Button clear = UIKit.Button(panel, "Clear all", UIKit.Red, () => game.Build.ClearAll());
        UIKit.Place((RectTransform)clear.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-142f, -150f), new Vector2(-12f, -92f));

        buildAdvice = UIKit.Label(panel, "", 16, TextAnchor.MiddleCenter, UIKit.Gold);
        UIKit.Place(buildAdvice.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 6f), new Vector2(-150f, 34f));

        buildPanel.SetActive(false);
    }

    void BuildShopPanel()
    {
        RectTransform panel = UIKit.Window(root, "Shop");
        UIKit.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460f, -330f), new Vector2(460f, 330f));
        shopPanel = panel.gameObject;

        Image shopIcon = UIKit.Image(panel, "Shop Icon", Color.white);
        shopIcon.sprite = SpriteLib.Get("shop", UIKit.ButtonColor, 64, 64);
        shopIcon.preserveAspect = true;
        UIKit.Place(shopIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -62f), new Vector2(66f, -14f));
        Text title = UIKit.Label(panel, "SHOP", 34, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(76f, -62f), new Vector2(0f, -14f));
        shopMoney = UIKit.Label(panel, "", 22, TextAnchor.MiddleRight, Color.white);
        UIKit.Place(shopMoney.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(0f, -58f), new Vector2(-22f, -18f));

        // A scroll list: the visible window (viewport) and the list inside it (content)
        Image viewBack = UIKit.Slot(panel, "Viewport", Color.white);
        RectTransform viewport = viewBack.rectTransform;
        UIKit.Place(viewport, Vector2.zero, Vector2.one, new Vector2(16f, 66f), new Vector2(-40f, -68f));
        viewport.gameObject.AddComponent<RectMask2D>();

        shopList = new GameObject("Items", typeof(RectTransform)).GetComponent<RectTransform>();
        shopList.SetParent(viewport, false);
        shopList.anchorMin = new Vector2(0f, 1f);
        shopList.anchorMax = new Vector2(1f, 1f);
        shopList.pivot = new Vector2(0.5f, 1f);
        shopList.offsetMin = new Vector2(8f, 0f);
        shopList.offsetMax = new Vector2(-8f, 0f);
        VerticalLayoutGroup list = shopList.gameObject.AddComponent<VerticalLayoutGroup>();
        list.spacing = 5f;
        list.padding = new RectOffset(0, 0, 6, 10);
        list.childControlWidth = true;
        list.childControlHeight = true;
        list.childForceExpandWidth = true;
        list.childForceExpandHeight = false;
        ContentSizeFitter fitter = shopList.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Scroll bar on the right
        Image track = UIKit.Slot(panel, "Scrollbar", Color.white);
        UIKit.Place(track.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-34f, 66f), new Vector2(-14f, -68f));
        Scrollbar scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        RectTransform slide = new GameObject("Sliding Area", typeof(RectTransform)).GetComponent<RectTransform>();
        slide.SetParent(track.transform, false);
        UIKit.Place(slide, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        Image handle = UIKit.Sliced(slide, "Handle", UIKit.ButtonSprite, UIKit.ButtonColor);
        UIKit.Place(handle.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        scrollbar.handleRect = handle.rectTransform;
        scrollbar.targetGraphic = handle;

        shopScroll = panel.gameObject.AddComponent<ScrollRect>();
        shopScroll.viewport = viewport;
        shopScroll.content = shopList;
        shopScroll.horizontal = false;
        shopScroll.vertical = true;
        shopScroll.movementType = ScrollRect.MovementType.Clamped;
        shopScroll.scrollSensitivity = 30f;
        shopScroll.verticalScrollbar = scrollbar;
        shopScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        Button close = UIKit.Button(panel, "Close (E)", UIKit.ButtonColor, () => game.CloseShop());
        UIKit.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-90f, 14f), new Vector2(90f, 56f));

        shopPanel.SetActive(false);
    }

    void BuildResultsPanel()
    {
        RectTransform panel = UIKit.Window(root, "Results");
        UIKit.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-340f, -225f), new Vector2(340f, 225f));
        resultsPanel = panel.gameObject;

        Text title = UIKit.Label(panel, "FLIGHT OVER", 34, TextAnchor.UpperCenter, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -62f), new Vector2(0f, -14f));
        Image textBack = UIKit.Slot(panel, "Text Box", Color.white);
        UIKit.Place(textBack.rectTransform, Vector2.zero, Vector2.one, new Vector2(20f, 76f), new Vector2(-20f, -66f));
        resultsText = UIKit.Label(textBack.transform, "", 21, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(resultsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 8f), new Vector2(-12f, -8f));

        // Quick buttons so you don't have to walk back across the yard every time
        string[] labels = { "Fly again (F)", "Build (B)", "Shop (S)", "Yard (Enter)" };
        Color[] colors = { UIKit.Green, UIKit.ButtonColor, UIKit.Blue, UIKit.Grey };
        System.Action[] actions = { game.FlyAgain, game.BuildFromResults, game.ShopFromResults, game.BackToYard };
        for (int i = 0; i < labels.Length; i++)
        {
            Button button = UIKit.Button(panel, labels[i], colors[i], actions[i], 17);
            float x = -318f + i * 159f;
            UIKit.Place((RectTransform)button.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 16f), new Vector2(x + 150f, 64f));
        }

        resultsPanel.SetActive(false);
    }

    void BuildWinPanel()
    {
        RectTransform panel = UIKit.Window(root, "Goal Reached");
        UIKit.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360f, -230f), new Vector2(360f, 230f));
        winPanel = panel.gameObject;

        winTitle = UIKit.Label(panel, "", 36, TextAnchor.UpperCenter, UIKit.Gold);
        UIKit.Place(winTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -66f), new Vector2(0f, -14f));
        Image textBack = UIKit.Slot(panel, "Text Box", Color.white);
        UIKit.Place(textBack.rectTransform, Vector2.zero, Vector2.one, new Vector2(22f, 76f), new Vector2(-22f, -74f));
        winText = UIKit.Label(textBack.transform, "", 19, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(winText.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 8f), new Vector2(-12f, -8f));

        winButton = UIKit.Button(panel, "Next (Enter)", UIKit.Green, () => game.NextStage());
        UIKit.Place((RectTransform)winButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-170f, 16f), new Vector2(170f, 62f));

        winPanel.SetActive(false);
    }

    void BuildPausePanel()
    {
        RectTransform panel = UIKit.Window(root, "Pause");
        UIKit.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220f, -220f), new Vector2(220f, 220f));
        pausePanel = panel.gameObject;

        Text title = UIKit.Label(panel, "PAUSED", 36, TextAnchor.UpperCenter, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -64f), new Vector2(0f, -12f));

        Button resume = UIKit.Button(panel, "Resume (Esc)", UIKit.Green, () => game.SetPaused(false));
        UIKit.Place((RectTransform)resume.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-140f, -126f), new Vector2(140f, -80f));

        musicText = VolumeRow(panel, -150f, () => Settings.MusicLevel--, () => Settings.MusicLevel++);
        soundText = VolumeRow(panel, -204f, () => Settings.SoundLevel--, () => Settings.SoundLevel++);

        if (Settings.DevMode)
        {
            Button dev = UIKit.Button(panel, "Dev Tools", new Color(0.55f, 0.35f, 0.8f), () => { game.SetPaused(false); devPanel.SetActive(true); });
            UIKit.Place((RectTransform)dev.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-140f, 74f), new Vector2(140f, 116f));
        }

        Button menu = UIKit.Button(panel, "Main Menu", UIKit.Red, () => game.GoToMenu());
        UIKit.Place((RectTransform)menu.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-140f, 20f), new Vector2(140f, 64f));

        pausePanel.SetActive(false);
    }

    // "-  Music: 7  +" row; returns the text in the middle
    Text VolumeRow(RectTransform panel, float top, System.Action down, System.Action up)
    {
        Button minus = UIKit.Button(panel, "-", UIKit.ButtonColor, () => { down(); RefreshVolumes(); }, 26);
        UIKit.Place((RectTransform)minus.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-140f, top - 44f), new Vector2(-96f, top));
        Button plus = UIKit.Button(panel, "+", UIKit.ButtonColor, () => { up(); RefreshVolumes(); }, 26);
        UIKit.Place((RectTransform)plus.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(96f, top - 44f), new Vector2(140f, top));

        Text text = UIKit.Label(panel, "", 22, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-92f, top - 44f), new Vector2(92f, top));
        return text;
    }

    // Dev tools (dev mode only): F10 or Pause > Dev Tools
    void BuildDevPanel()
    {
        RectTransform panel = UIKit.Window(root, "Dev Tools");
        UIKit.Place(panel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, -236f), new Vector2(280f, 236f));
        devPanel = panel.gameObject;

        Text title = UIKit.Label(panel, "DEV TOOLS (F10)", 22, TextAnchor.UpperCenter, new Color(0.85f, 0.6f, 1f));
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -40f), new Vector2(0f, -10f));

        (string label, System.Action action)[] tools =
        {
            ("+ $1,000", () => game.DevAddMoney(1000)),
            ("+ $10,000", () => game.DevAddMoney(10000)),
            ("+10 of every part", game.DevGiveParts),
            ("Max all upgrades", game.DevMaxUpgrades),
            ("God mode on/off", game.DevToggleGod),
            ("Infinite cola on/off", game.DevToggleInfiniteCola),
            ("Go to stage 1 (Moon)", () => game.DevSetStage(0)),
            ("Go to stage 2 (Mars)", () => game.DevSetStage(1)),
            ("Go to stage 3 (Sun)", () => game.DevSetStage(2)),
            ("Close", () => devPanel.SetActive(false)),
        };

        float top = -48f;
        foreach (var tool in tools)
        {
            Button button = UIKit.Button(panel, tool.label, new Color(0.55f, 0.35f, 0.8f), tool.action, 16);
            UIKit.Place((RectTransform)button.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, top - 36f), new Vector2(-14f, top));
            top -= 40f;
        }

        devPanel.SetActive(false);
    }
}
