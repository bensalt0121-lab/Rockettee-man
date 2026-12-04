/*********************************************************************************************
 * COMPONENT OF: Game UI (added by GameUI in the Play scene)
 * REQUIRED DEPENDENCIES: ScriptTests, RocketeeGame, UIKit, dev mode on
 * DESCRIPTION: DEBUG MODE (F7, or Pause/F10 dev tools > Debug Mode). Shows how each script
 *              works, to check them one group at a time:
 *              - left: every script, in groups like the folders (Core, Data, Rocket, Flight,
 *                World, Build, UI). A green dot = all its tests passed, red = something failed.
 *              - right: what the script does, its live values (updated all the time), its tests
 *                with PASS / FAIL and why, and "try it" buttons that make it do something.
 *              - RUN ALL TESTS runs every test of every script and shows the total.
 *              The game keeps running behind it, so you can fly and watch the live values.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DebugMode : MonoBehaviour
{
    static readonly Color Pass = new Color(0.45f, 1f, 0.55f);
    static readonly Color Fail = new Color(1f, 0.45f, 0.4f);
    static readonly Color NotRun = new Color(0.6f, 0.62f, 0.7f);

    private RocketeeGame game;
    private GameObject panel;
    private List<ScriptCheck> checks;
    private ScriptCheck selected;
    private readonly List<(ScriptCheck check, Image dot, Image back)> rows = new List<(ScriptCheck, Image, Image)>();

    private Text summaryText;
    private Text titleText;
    private Text whatText;
    private Text liveText;
    private Text resultsText;
    private RectTransform tryArea;
    private float liveTimer;

    public bool Visible => panel != null && panel.activeSelf;

    public void Setup(RocketeeGame owner)
    {
        game = owner;
        checks = ScriptTests.Build(game);
        BuildPanel();
        Select(checks[0]);
        panel.SetActive(false);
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
        liveTimer = 0.2f;
        try
        {
            liveText.text = selected.live != null ? selected.live() : "";
        }
        catch (System.Exception error)
        {
            liveText.text = "<color=#ff8a80>Can't read live values: " + error.Message + "</color>";
        }
    }

    // ---------- Running tests ----------

    void RunSelected()
    {
        selected.Run();
        Sfx.Play(selected.Failed == 0 ? "pickup" : "error");
        ShowSelected();
        RefreshDots();
    }

    void RunAll()
    {
        int passed = 0, failed = 0;
        List<string> broken = new List<string>();
        foreach (ScriptCheck check in checks)
        {
            if (check.tests.Count == 0)
                continue;
            check.Run();
            passed += check.Passed;
            failed += check.Failed;
            if (check.Failed > 0)
                broken.Add(check.script);
        }
        summaryText.text = "ALL TESTS:  <color=#7dff8a>" + passed + " passed</color>   " + (failed > 0 ? "<color=#ff8a80>" + failed + " failed</color>  (" + string.Join(", ", broken) + ")" : "0 failed");
        Sfx.Play(failed == 0 ? "win" : "error");
        ShowSelected();
        RefreshDots();
        DevLog.Log(DevLog.Flight, "Debug mode: " + passed + " tests passed, " + failed + " failed");
    }

    void RefreshDots()
    {
        foreach (var row in rows)
        {
            Color color = row.check.tests.Count == 0 ? new Color(0.4f, 0.45f, 0.6f) : row.check.results == null ? NotRun : row.check.Failed > 0 ? Fail : Pass;
            row.dot.color = color;
            row.back.color = row.check == selected ? UIKit.ButtonColor : new Color(0.85f, 0.88f, 0.98f);
        }
    }

    void Select(ScriptCheck check)
    {
        selected = check;
        liveTimer = 0f;
        ShowSelected();
        RefreshDots();
    }

    void ShowSelected()
    {
        if (selected == null)
            return;
        titleText.text = selected.script + "   <size=15><color=#c8d0ff>" + selected.group + "  -  Assets/Scripts/" + selected.file + "</color></size>";
        whatText.text = selected.what;

        string results;
        if (selected.tests.Count == 0)
        {
            results = "<color=#c8d0ff>No automatic tests for this one: use the try-it buttons below and watch.</color>";
        }
        else if (selected.results == null)
        {
            results = "<color=#c8d0ff>" + selected.tests.Count + " tests. Press RUN TESTS.</color>\n";
            foreach (var test in selected.tests)
                results += "  -  " + test.name + "\n";
        }
        else
        {
            results = "<b>" + selected.Passed + " passed, " + selected.Failed + " failed</b>\n";
            foreach (var result in selected.results)
            {
                string tag = result.passed ? "<color=#7dff8a>PASS</color>" : "<color=#ff8a80>FAIL</color>";
                results += tag + "  " + result.name + (result.detail.Length > 0 ? "  <color=#c8d0ff>(" + result.detail + ")</color>" : "") + "\n";
            }
        }
        resultsText.text = results.TrimEnd('\n');
        BuildTryButtons();
    }

    // ---------- Making the panel ----------

    void BuildPanel()
    {
        GameObject canvasObject = new GameObject("Debug Mode");
        canvasObject.transform.SetParent(transform, false);
        RectTransform root = UIKit.MakeCanvas(canvasObject, 90);
        RectTransform window = UIKit.Window(root, "Debug Window");
        UIKit.Fill(window, 26f);
        panel = canvasObject;

        Text title = UIKit.Label(window, "DEBUG MODE  -  how every script works", 26, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.6f, 1f), new Vector2(22f, -54f), new Vector2(0f, -12f));
        Button runAll = UIKit.IconButton(window, "check", "RUN ALL TESTS", UIKit.Green, RunAll, 17);
        UIKit.Place((RectTransform)runAll.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-400f, -56f), new Vector2(-170f, -12f));
        Button close = UIKit.Button(window, "Close (F7)", UIKit.Grey, Toggle, 17);
        UIKit.Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-160f, -56f), new Vector2(-18f, -12f));
        summaryText = UIKit.Label(window, "Pick a script on the left, or run all the tests.", 15, TextAnchor.MiddleLeft, UIKit.TextDim);
        UIKit.Place(summaryText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -84f), new Vector2(-20f, -58f));

        BuildList(window);

        // Right side: the chosen script
        Image info = UIKit.Slot(window, "Script", Color.white);
        UIKit.Place(info.rectTransform, Vector2.zero, Vector2.one, new Vector2(300f, 18f), new Vector2(-18f, -90f));
        titleText = UIKit.Label(info.transform, "", 22, TextAnchor.MiddleLeft, Color.white);
        UIKit.Place(titleText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(16f, -44f), new Vector2(-16f, -8f));
        whatText = UIKit.Label(info.transform, "", 15, TextAnchor.UpperLeft, UIKit.TextDim);
        UIKit.Place(whatText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(16f, -98f), new Vector2(-16f, -46f));

        Text liveTitle = UIKit.Label(info.transform, "LIVE", 16, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(liveTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0.45f, 1f), new Vector2(16f, -122f), new Vector2(0f, -100f));
        Image liveBack = UIKit.Slot(info.transform, "Live", new Color(0.8f, 0.9f, 1f), 10f);
        UIKit.Place(liveBack.rectTransform, new Vector2(0f, 0f), new Vector2(0.45f, 1f), new Vector2(14f, 70f), new Vector2(-6f, -124f));
        liveText = UIKit.Label(liveBack.transform, "", 15, TextAnchor.UpperLeft, new Color(0.75f, 1f, 0.8f));
        UIKit.Fill(liveText.rectTransform, 10f);

        Text testsTitle = UIKit.Label(info.transform, "TESTS", 16, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(testsTitle.rectTransform, new Vector2(0.45f, 1f), new Vector2(0.75f, 1f), new Vector2(8f, -122f), new Vector2(0f, -100f));
        Button run = UIKit.IconButton(info.transform, "check", "RUN TESTS", UIKit.Green, RunSelected, 15);
        UIKit.Place((RectTransform)run.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-190f, -132f), new Vector2(-14f, -100f));
        Image resultsBack = UIKit.Slot(info.transform, "Results", Color.white, 10f);
        UIKit.Place(resultsBack.rectTransform, new Vector2(0.45f, 0f), Vector2.one, new Vector2(6f, 70f), new Vector2(-14f, -136f));
        resultsText = UIKit.Label(resultsBack.transform, "", 15, TextAnchor.UpperLeft, Color.white);
        UIKit.Fill(resultsText.rectTransform, 10f);

        Text tryTitle = UIKit.Label(info.transform, "TRY IT", 16, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(tryTitle.rectTransform, Vector2.zero, new Vector2(0f, 0f), new Vector2(16f, 40f), new Vector2(100f, 64f));
        tryArea = new GameObject("Try It", typeof(RectTransform)).GetComponent<RectTransform>();
        tryArea.SetParent(info.transform, false);
        UIKit.Place(tryArea, Vector2.zero, new Vector2(1f, 0f), new Vector2(100f, 8f), new Vector2(-14f, 66f));
        GridLayoutGroup grid = tryArea.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(176f, 26f);
        grid.spacing = new Vector2(6f, 6f);
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
    }

    // Groups and scripts on the left, in a scroll list
    void BuildList(RectTransform window)
    {
        Image viewBack = UIKit.Slot(window, "Scripts", Color.white);
        RectTransform viewport = viewBack.rectTransform;
        UIKit.Place(viewport, Vector2.zero, new Vector2(0f, 1f), new Vector2(18f, 18f), new Vector2(290f, -90f));
        viewport.gameObject.AddComponent<RectMask2D>();
        viewBack.raycastTarget = true;

        RectTransform content = new GameObject("List", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = new Vector2(8f, 0f);
        content.offsetMax = new Vector2(-8f, 0f);
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 4f;
        layout.padding = new RectOffset(0, 0, 8, 10);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        string group = "";
        foreach (ScriptCheck check in checks)
        {
            if (check.group != group)
            {
                group = check.group;
                Text header = UIKit.Label(content, group.ToUpper(), 18, TextAnchor.LowerLeft, UIKit.Gold);
                header.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            }

            ScriptCheck target = check;
            Button button = UIKit.Button(content, "", Color.white, () => Select(target), 15);
            button.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
            Text label = button.GetComponentInChildren<Text>();
            label.text = check.script;
            label.color = new Color(0.1f, 0.1f, 0.18f);
            label.alignment = TextAnchor.MiddleLeft;
            label.rectTransform.offsetMin = new Vector2(30f, 2f);
            Image dot = UIKit.Image(button.transform, "Status", NotRun);
            dot.sprite = SpriteLib.Circle(16, Color.white);
            UIKit.Place(dot.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, -7f), new Vector2(24f, 7f));
            rows.Add((check, dot, button.GetComponent<Image>()));
        }

        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
    }

    void BuildTryButtons()
    {
        foreach (Transform child in tryArea)
            Destroy(child.gameObject);
        foreach (var action in selected.tries)
        {
            var run = action;
            UIKit.Button(tryArea, run.label, UIKit.Blue, () =>
            {
                try
                {
                    run.action();
                }
                catch (System.Exception error)
                {
                    game.UI.Say("That did not work here: " + error.Message, 2.5f);
                }
            }, 13);
        }
    }
}
