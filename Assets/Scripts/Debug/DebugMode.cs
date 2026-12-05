/*********************************************************************************************
 * COMPONENT OF: Game UI (added by GameUI in the Play scene)
 * REQUIRED DEPENDENCIES: ScriptTests, ObjectTests, RocketeeGame, UIKit, dev mode on
 * DESCRIPTION: DEBUG MODE (F7, or the dev tools F10). An inventory of the whole game:
 *              - left: a scrolling inventory of cards, in two tabs: SCRIPTS (every script, in
 *                groups like the folders) and OBJECTS (every rocket part and every thing in the
 *                world). A green dot = its tests passed, red = something failed, grey = not run.
 *              - right: the EXPERIMENT VIEW of the card you clicked: how it works, its live
 *                values (updated all the time), its tests (RUN TESTS: PASS / FAIL and why), and
 *                EXPERIMENT buttons that make it do something you can see or hear. The text
 *                scrolls, so long text never runs off the screen.
 *              - RUN ALL TESTS runs every test of everything and shows the total.
 *              The game keeps running behind it.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: Inventory with cards and scroll bars, objects tab, experiment view.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DebugMode : MonoBehaviour
{
    static readonly Color Pass = new Color(0.45f, 1f, 0.55f);
    static readonly Color Fail = new Color(1f, 0.45f, 0.4f);
    static readonly Color NotRun = new Color(0.62f, 0.64f, 0.72f);
    static readonly Color NoTests = new Color(0.4f, 0.45f, 0.6f);

    // Cards for scripts that have no picture of their own
    static readonly Dictionary<string, string> ScriptIcons = new Dictionary<string, string>
    {
        { "RocketeeGame", "rocket" }, { "GameSave", "check" }, { "Settings", "gear" }, { "Sfx", "music" }, { "MusicPlayer", "music" },
        { "SpriteLib", "skin" }, { "DevLog", "check" }, { "SceneBoot", "map" }, { "World", "map" }, { "PartCatalog", "cart" },
        { "Research", "flask" }, { "Rocket", "rocket" }, { "RocketPart", "cola" }, { "FlightDirector", "radar" }, { "MeteorField", "meteor_1" },
        { "Meteor", "meteor_2" }, { "SkyCoin", "coin" }, { "Lighting", "lamp_post" }, { "Scenery", "mars" }, { "YardBuilder", "factory" },
        { "Factory + Conveyor", "conveyor_slope" }, { "LaunchPad", "launch_pad" }, { "Effects", "star" }, { "CameraRig", "map" },
        { "BuildMode", "wrench" }, { "UIKit", "skin" }, { "GameUI + panels", "map" }, { "GuidePanel", "next" }, { "MainMenu", "star" },
        { "Autopilot", "radar" }, { "FishingPond", "fish_3" }, { "YardNpc + Quests", "bang" },
    };

    private RocketeeGame game;
    private GameObject panel;
    private List<ScriptCheck> scripts;
    private List<ScriptCheck> objects;
    private bool showingObjects;
    private ScriptCheck selected;
    private readonly List<(ScriptCheck check, Image dot, Image back)> cards = new List<(ScriptCheck, Image, Image)>();

    private Button scriptsTab;
    private Button objectsTab;
    private RectTransform inventory;
    private ScrollRect inventoryScroll;
    private Text summaryText;
    private Image bigIcon;
    private Text nameText;
    private Text fileText;
    private Text howText;
    private Text liveText;
    private Text testsText;
    private ScrollRect detailScroll;
    private RectTransform experiments;
    private float liveTimer;

    public bool Visible => panel != null && panel.activeSelf;

    public void Setup(RocketeeGame owner)
    {
        game = owner;
        scripts = SafeBuild(() => ScriptTests.Build(game), "scripts");
        objects = SafeBuild(() => ObjectTests.Build(game), "objects");
        BuildPanel();
        ShowTab(false);
        panel.SetActive(false);
    }

    // A broken test list must never stop the game from starting
    static List<ScriptCheck> SafeBuild(System.Func<List<ScriptCheck>> build, string what)
    {
        try
        {
            List<ScriptCheck> list = build();
            if (list.Count > 0)
                return list;
        }
        catch (System.Exception error)
        {
            Debug.LogWarning("[Debug mode] Could not make the " + what + " list: " + error);
        }
        return new List<ScriptCheck> { new ScriptCheck { group = "Debug", script = "Nothing here", file = "Debug/DebugMode.cs", what = "The " + what + " list could not be made (see the Console)." } };
    }

    public void Toggle()
    {
        if (!Settings.DevMode)
            return;
        panel.SetActive(!panel.activeSelf);
        if (panel.activeSelf)
            ShowSelected();
    }

    void Update()
    {
        if (!Visible || selected == null)
            return;
        liveTimer -= Time.unscaledDeltaTime;
        if (liveTimer > 0f)
            return;
        liveTimer = 0.25f;
        try
        {
            string live = selected.live != null ? selected.live() : "";
            liveText.text = string.IsNullOrEmpty(live) ? "<color=#8a90b0>(nothing to show right now)</color>" : live;
        }
        catch (System.Exception error)
        {
            liveText.text = "<color=#ff8a80>Can't read the live values here: " + error.Message + "</color>";
        }
    }

    // ---------- Tests ----------

    void RunSelected()
    {
        if (selected.tests.Count == 0)
        {
            game.UI.Say("No tests for this one: try the experiments!", 2f);
            return;
        }
        selected.Run();
        Sfx.Play(selected.Failed == 0 ? "pickup" : "error");
        ShowSelected();
        RefreshCards();
    }

    void RunAll()
    {
        int passed = 0, failed = 0;
        List<string> broken = new List<string>();
        foreach (ScriptCheck check in All())
        {
            if (check.tests.Count == 0)
                continue;
            check.Run();
            passed += check.Passed;
            failed += check.Failed;
            if (check.Failed > 0)
                broken.Add(check.script);
        }
        summaryText.text = "ALL TESTS:  <color=#7dff8a>" + passed + " passed</color>    " + (failed > 0 ? "<color=#ff8a80>" + failed + " failed: " + string.Join(", ", broken) + "</color>" : "0 failed");
        Sfx.Play(failed == 0 ? "win" : "error");
        ShowSelected();
        RefreshCards();
    }

    IEnumerable<ScriptCheck> All()
    {
        foreach (ScriptCheck check in scripts) yield return check;
        foreach (ScriptCheck check in objects) yield return check;
    }

    // ---------- Showing things ----------

    void ShowTab(bool objectsTabOn)
    {
        showingObjects = objectsTabOn;
        scriptsTab.GetComponent<Image>().color = objectsTabOn ? UIKit.Grey : UIKit.ButtonColor;
        objectsTab.GetComponent<Image>().color = objectsTabOn ? UIKit.ButtonColor : UIKit.Grey;
        FillInventory(objectsTabOn ? objects : scripts);
        Select((objectsTabOn ? objects : scripts)[0]);
        inventoryScroll.verticalNormalizedPosition = 1f;
    }

    void Select(ScriptCheck check)
    {
        selected = check;
        liveTimer = 0f;
        ShowSelected();
        RefreshCards();
        detailScroll.verticalNormalizedPosition = 1f;
    }

    void RefreshCards()
    {
        foreach (var card in cards)
        {
            card.dot.color = card.check.tests.Count == 0 ? NoTests : card.check.results == null ? NotRun : card.check.Failed > 0 ? Fail : Pass;
            card.back.color = card.check == selected ? UIKit.Gold : new Color(0.86f, 0.89f, 0.98f);
        }
    }

    void ShowSelected()
    {
        if (selected == null)
            return;
        bigIcon.sprite = IconFor(selected);
        bigIcon.enabled = bigIcon.sprite != null;
        nameText.text = selected.script;
        fileText.text = selected.group + (string.IsNullOrEmpty(selected.file) ? "" : "   -   Assets/Scripts/" + selected.file);
        howText.text = selected.what;

        string results;
        if (selected.tests.Count == 0)
        {
            results = "<color=#8a90b0>No automatic tests for this one. Use the experiments below and watch.</color>";
        }
        else if (selected.results == null)
        {
            results = "<color=#c8d0ff>" + selected.tests.Count + " test(s), press RUN TESTS:</color>";
            foreach (var test in selected.tests)
                results += "\n  -  " + test.name;
        }
        else
        {
            results = "<b>" + selected.Passed + " passed, " + selected.Failed + " failed</b>";
            foreach (var result in selected.results)
            {
                string tag = result.passed ? "<color=#7dff8a>PASS</color>" : "<color=#ff8a80>FAIL</color>";
                results += "\n" + tag + "   " + result.name + (result.detail.Length > 0 ? "\n         <color=#c8d0ff>" + result.detail + "</color>" : "");
            }
        }
        testsText.text = results;
        BuildExperiments();
    }

    Sprite IconFor(ScriptCheck check)
    {
        string name = check.icon;
        if (string.IsNullOrEmpty(name))
            ScriptIcons.TryGetValue(check.script, out name);
        if (string.IsNullOrEmpty(name))
            name = "gear";
        Sprite icon = UIKit.Icon(name);
        if (icon == null && SpriteLib.Has(name))
            icon = SpriteLib.Get(name, Color.gray);
        return icon;
    }

    // ---------- Making the window ----------

    void BuildPanel()
    {
        GameObject canvasObject = new GameObject("Debug Mode");
        canvasObject.transform.SetParent(transform, false);
        RectTransform root = UIKit.MakeCanvas(canvasObject, 90);
        RectTransform window = UIKit.Window(root, "Debug Window");
        UIKit.Fill(window, 22f);
        panel = canvasObject;

        Text title = UIKit.Label(window, "DEBUG MODE", 26, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.4f, 1f), new Vector2(22f, -52f), new Vector2(0f, -12f));
        Button runAll = UIKit.IconButton(window, "check", "RUN ALL TESTS", UIKit.Green, RunAll, 17);
        UIKit.Place((RectTransform)runAll.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-400f, -54f), new Vector2(-170f, -12f));
        Button close = UIKit.Button(window, "Close (F7)", UIKit.Grey, Toggle, 17);
        UIKit.Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-160f, -54f), new Vector2(-18f, -12f));
        summaryText = UIKit.Label(window, "Click a card to see how it works. RUN ALL TESTS checks everything.", 15, TextAnchor.MiddleLeft, UIKit.TextDim);
        summaryText.verticalOverflow = VerticalWrapMode.Truncate;
        UIKit.Place(summaryText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -84f), new Vector2(-20f, -58f));

        scriptsTab = UIKit.IconButton(window, "wrench", "SCRIPTS", UIKit.ButtonColor, () => ShowTab(false), 16);
        UIKit.Place((RectTransform)scriptsTab.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -128f), new Vector2(218f, -90f));
        objectsTab = UIKit.IconButton(window, "cart", "OBJECTS", UIKit.Grey, () => ShowTab(true), 16);
        UIKit.Place((RectTransform)objectsTab.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(226f, -128f), new Vector2(426f, -90f));

        BuildInventory(window);
        BuildExperimentView(window);
    }

    // A scroll view with a scroll bar on the right; returns the content to fill
    static ScrollRect ScrollArea(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, out RectTransform content)
    {
        Image back = UIKit.Slot(parent, name, Color.white);
        back.raycastTarget = true;
        UIKit.Place(back.rectTransform, anchorMin, anchorMax, offsetMin, offsetMax);

        RectTransform viewport = new GameObject("Viewport", typeof(RectTransform)).GetComponent<RectTransform>();
        viewport.SetParent(back.transform, false);
        UIKit.Place(viewport, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-24f, -6f));
        viewport.gameObject.AddComponent<RectMask2D>();
        Image catcher = viewport.gameObject.AddComponent<Image>();
        catcher.color = Color.clear;

        content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = Vector2.zero;
        content.offsetMax = Vector2.zero;
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 6f;
        layout.padding = new RectOffset(8, 8, 8, 12);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Image track = UIKit.Slot(back.transform, "Scroll Bar", new Color(0.7f, 0.75f, 0.9f), 8f);
        UIKit.Place(track.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-20f, 6f), new Vector2(-6f, -6f));
        Scrollbar bar = track.gameObject.AddComponent<Scrollbar>();
        bar.direction = Scrollbar.Direction.BottomToTop;
        RectTransform slide = new GameObject("Sliding Area", typeof(RectTransform)).GetComponent<RectTransform>();
        slide.SetParent(track.transform, false);
        UIKit.Fill(slide, 2f);
        Image handle = UIKit.Sliced(slide, "Handle", UIKit.ButtonSprite, UIKit.ButtonColor, 6f);
        handle.raycastTarget = true;
        UIKit.Fill(handle.rectTransform);
        bar.handleRect = handle.rectTransform;
        bar.targetGraphic = handle;

        ScrollRect scroll = back.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 35f;
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        return scroll;
    }

    void BuildInventory(RectTransform window)
    {
        inventoryScroll = ScrollArea(window, "Inventory", Vector2.zero, new Vector2(0f, 1f), new Vector2(18f, 18f), new Vector2(430f, -134f), out inventory);
    }

    // The cards of one tab, in groups (all cards of a group together)
    void FillInventory(List<ScriptCheck> list)
    {
        foreach (Transform child in inventory)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        cards.Clear();

        List<string> groups = new List<string>();
        foreach (ScriptCheck check in list)
        {
            if (!groups.Contains(check.group))
                groups.Add(check.group);
        }

        foreach (string group in groups)
        {
            Text header = UIKit.Label(inventory, group.ToUpper(), 18, TextAnchor.LowerLeft, UIKit.Gold);
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            RectTransform grid = new GameObject(group, typeof(RectTransform)).GetComponent<RectTransform>();
            grid.SetParent(inventory, false);
            GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(118f, 98f);
            layout.spacing = new Vector2(6f, 6f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;

            foreach (ScriptCheck check in list)
            {
                if (check.group == group)
                    MakeCard(grid, check);
            }
        }
        RefreshCards();
    }

    void MakeCard(RectTransform grid, ScriptCheck check)
    {
        ScriptCheck target = check;
        Button button = UIKit.Button(grid, "", Color.white, () => Select(target), 12);
        Image back = button.GetComponent<Image>();

        Sprite iconSprite = IconFor(check);
        if (iconSprite != null)
        {
            Image icon = UIKit.Image(button.transform, "Icon", Color.white);
            icon.sprite = iconSprite;
            icon.preserveAspect = true;
            UIKit.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-24f, -56f), new Vector2(24f, -8f));
        }

        // The name: wraps on two lines inside the card and never runs out of it
        Text label = button.GetComponentInChildren<Text>();
        label.text = check.script;
        label.color = new Color(0.1f, 0.1f, 0.2f);
        label.alignment = TextAnchor.LowerCenter;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 9;
        label.resizeTextMaxSize = 13;
        Shadow shadow = label.GetComponent<Shadow>();
        if (shadow != null)
            shadow.enabled = false;
        UIKit.Place(label.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(4f, 5f), new Vector2(-4f, 38f));

        Image dot = UIKit.Image(button.transform, "Status", NotRun);
        dot.sprite = SpriteLib.Circle(16, Color.white);
        UIKit.Place(dot.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(7f, -19f), new Vector2(19f, -7f));
        cards.Add((check, dot, back));
    }

    void BuildExperimentView(RectTransform window)
    {
        Image view = UIKit.Slot(window, "Experiment View", new Color(0.9f, 0.95f, 1f));
        UIKit.Place(view.rectTransform, Vector2.zero, Vector2.one, new Vector2(440f, 18f), new Vector2(-18f, -90f));

        bigIcon = UIKit.Image(view.transform, "Icon", Color.white);
        bigIcon.preserveAspect = true;
        UIKit.Place(bigIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -78f), new Vector2(78f, -14f));
        nameText = UIKit.Label(view.transform, "", 26, TextAnchor.MiddleLeft, Color.white);
        nameText.verticalOverflow = VerticalWrapMode.Truncate;
        UIKit.Place(nameText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(90f, -48f), new Vector2(-200f, -12f));
        fileText = UIKit.Label(view.transform, "", 13, TextAnchor.MiddleLeft, UIKit.TextDim);
        fileText.verticalOverflow = VerticalWrapMode.Truncate;
        UIKit.Place(fileText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(90f, -74f), new Vector2(-14f, -50f));
        Button run = UIKit.IconButton(view.transform, "check", "RUN TESTS", UIKit.Green, RunSelected, 15);
        UIKit.Place((RectTransform)run.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-186f, -50f), new Vector2(-12f, -14f));

        // How it works, live values and tests in one scrolling box (long text wraps and scrolls)
        detailScroll = ScrollArea(view.transform, "Details", Vector2.zero, Vector2.one, new Vector2(10f, 132f), new Vector2(-10f, -86f), out RectTransform details);
        howText = Section(details, "HOW IT WORKS", Color.white);
        liveText = Section(details, "LIVE (updates by itself)", new Color(0.7f, 1f, 0.78f));
        testsText = Section(details, "TESTS", Color.white);

        // Experiments at the bottom
        Text label = UIKit.Label(view.transform, "EXPERIMENTS", 16, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(label.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(14f, 100f), new Vector2(-14f, 126f));
        experiments = new GameObject("Experiments", typeof(RectTransform)).GetComponent<RectTransform>();
        experiments.SetParent(view.transform, false);
        UIKit.Place(experiments, Vector2.zero, new Vector2(1f, 0f), new Vector2(12f, 10f), new Vector2(-12f, 98f));
        GridLayoutGroup grid = experiments.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(196f, 38f);
        grid.spacing = new Vector2(8f, 8f);
    }

    // A title and a wrapping text inside the scroll box
    Text Section(RectTransform content, string title, Color color)
    {
        Text header = UIKit.Label(content, title, 16, TextAnchor.LowerLeft, UIKit.Gold);
        header.gameObject.AddComponent<LayoutElement>().minHeight = 26f;
        Text body = UIKit.Label(content, "", 15, TextAnchor.UpperLeft, color);
        body.horizontalOverflow = HorizontalWrapMode.Wrap;
        body.verticalOverflow = VerticalWrapMode.Overflow;
        return body;
    }

    void BuildExperiments()
    {
        foreach (Transform child in experiments)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        if (selected.tries.Count == 0)
        {
            Text none = UIKit.Label(experiments, "No experiments for this one.", 14, TextAnchor.MiddleLeft, UIKit.TextDim);
            return;
        }
        foreach (var action in selected.tries)
        {
            var run = action;
            Button button = UIKit.Button(experiments, run.label, UIKit.Blue, () =>
            {
                try
                {
                    run.action();
                }
                catch (System.Exception error)
                {
                    game.UI.Say("That experiment can't run right now: " + error.Message, 2.5f);
                }
            }, 13);
            Text text = button.GetComponentInChildren<Text>();
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 9;
            text.resizeTextMaxSize = 13;
        }
    }
}
