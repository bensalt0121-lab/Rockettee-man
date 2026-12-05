/*********************************************************************************************
 * COMPONENT OF: none (part of GameUI)
 * REQUIRED DEPENDENCIES: RocketeeGame, GameSave (tutorial step), UIKit, PartPickup, Factory
 * DESCRIPTION: The guide on the left side of the screen (H hides or shows it):
 *              - a very short tutorial: one step at a time (pick up the seat, the colas, build,
 *                fly, order more parts...). A bouncing arrow in the yard points where to go.
 *                After the tutorial it shows your next goal.
 *              - the keys for what you are doing right now (walking, building, flying,
 *                fishing...) and what each one does.
 *              After the tutorial the goal box also shows the quest you are closest to.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.1
 * VERSION 1.1: Quest step (talk to the people), quests in the goal box, fishing and
 *              autopilot keys, taller goal box.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GuidePanel
{
    class Step
    {
        public string text;
        public System.Func<bool> done;
        public System.Func<Vector3?> target;
    }

    const int MaxKeyRows = 8;

    private readonly RocketeeGame game;
    private readonly GameObject panel;
    private readonly Text stepTitle;
    private readonly Text stepText;
    private readonly Image stepBack;
    private readonly List<(GameObject row, Text key, Text what)> keyRows = new List<(GameObject, Text, Text)>();
    private readonly Step[] steps;
    private readonly SpriteRenderer arrow;
    private int shownFor = -1;
    private int shownStep = -1;
    private float flash;
    private float goalTimer;

    public bool Visible => panel.activeSelf;

    public GuidePanel(RocketeeGame game, RectTransform root)
    {
        this.game = game;
        steps = MakeSteps();

        Image back = UIKit.Slot(root, "Guide", new Color(1f, 1f, 1f, 0.92f));
        UIKit.Place(back.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -430f), new Vector2(284f, -74f));
        panel = back.gameObject;

        Text title = UIKit.Label(back.transform, "GUIDE", 18, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(12f, -30f), new Vector2(-10f, -6f));
        Text hide = UIKit.Label(back.transform, "H: hide", 12, TextAnchor.MiddleRight, UIKit.TextDim);
        UIKit.Place(hide.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(12f, -30f), new Vector2(-12f, -6f));

        // The tutorial step (or your next goal)
        stepBack = UIKit.Slot(back.transform, "Step", new Color(1f, 0.9f, 0.6f), 10f);
        UIKit.Place(stepBack.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(8f, -166f), new Vector2(-8f, -34f));
        stepTitle = UIKit.Label(stepBack.transform, "", 12, TextAnchor.UpperLeft, UIKit.Gold);
        UIKit.Place(stepTitle.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(10f, -22f), new Vector2(-8f, -5f));
        stepText = UIKit.Label(stepBack.transform, "", 14, TextAnchor.UpperLeft, Color.white);
        UIKit.Place(stepText.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-8f, -22f));

        // Keys: [key] what it does
        for (int i = 0; i < MaxKeyRows; i++)
        {
            GameObject row = new GameObject("Key Row", typeof(RectTransform));
            RectTransform rect = (RectTransform)row.transform;
            rect.SetParent(back.transform, false);
            float top = -174f - i * 22f;
            UIKit.Place(rect, new Vector2(0f, 1f), Vector2.one, new Vector2(8f, top - 20f), new Vector2(-8f, top));
            Image badge = UIKit.Slot(rect, "Key", new Color(0.75f, 0.85f, 1f), 6f);
            UIKit.Place(badge.rectTransform, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(84f, 0f));
            Text key = UIKit.Label(badge.transform, "", 13, TextAnchor.MiddleCenter, Color.white);
            UIKit.Fill(key.rectTransform);
            Text what = UIKit.Label(rect, "", 13, TextAnchor.MiddleLeft, Color.white);
            UIKit.Place(what.rectTransform, Vector2.zero, Vector2.one, new Vector2(90f, 0f), Vector2.zero);
            keyRows.Add((row, key, what));
        }

        // The bouncing arrow in the yard
        Sprite arrowSprite = UIKit.Icon("next") != null ? UIKit.Icon("next") : SpriteLib.Circle(32, Color.white);
        arrow = SpriteLib.Show(null, "Guide Arrow", arrowSprite, Vector2.one * 1.1f, 20);
        arrow.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
        arrow.color = UIKit.Gold;
        arrow.enabled = false;

        // Players who already flew skip the first steps
        if (game.Data.flights > 0 && game.Data.tutorial < 7)
            game.Data.tutorial = 7;
        panel.SetActive(Settings.ShowGuide);
    }

    public void Toggle()
    {
        Settings.ShowGuide = !Settings.ShowGuide;
        panel.SetActive(Settings.ShowGuide);
        Sfx.Play("click");
    }

    // ---------- The tutorial ----------

    Step[] MakeSteps()
    {
        GameSave save = game.Data;
        return new[]
        {
            new Step { text = "Walk with A / D to the SEAT (follow the arrow) and touch it to pick it up.",
                done = () => save.Owned(PartType.Seat) > 0, target = () => PickupSpot(PartType.Seat) },
            new Step { text = "Pick up the 2 COLAS next to it. They are your engines!",
                done = () => save.Owned(PartType.Cola) >= 2, target = () => PickupSpot(PartType.Cola) },
            new Step { text = "Go to the LAUNCH PAD and press E to build your rocket.",
                done = () => game.State == GameState.Build, target = () => game.Pad.transform.position + Vector3.up * 1f },
            new Step { text = "Click the Seat in the bar, then click the grid. Put both colas right NEXT to the seat.",
                done = () => Rocket.ProblemWith(save) == null },
            new Step { text = "Press E (or Done) to finish building.",
                done = () => game.State == GameState.Yard },
            new Step { text = "Stand at the launch pad and press F to get in.",
                done = () => game.State == GameState.Flight, target = () => game.Pad.transform.position + Vector3.up * 1f },
            new Step { text = "HOLD SPACE to fire the colas! A / D steers. Fly as high as you can.",
                done = () => game.State == GameState.Results || save.flights > 0 },
            new Step { text = "You earned money! Press S (or Tab in the yard) to open the FACTORY and order a Cola.",
                done = () => save.orders.Count > 0 || save.boxes.Count > 0 || save.Owned(PartType.Cola) >= 3, target = () => game.Factory.transform.position + Vector3.up * 3f },
            new Step { text = "The factory makes it, then it rides out on the conveyor. Move the MOUSE over the box to collect it!",
                done = () => save.Owned(PartType.Cola) >= 3 || save.researched.Count > 1, target = () => save.boxes.Count > 0 ? (Vector3)game.Factory.Belt.End + Vector3.up * 0.5f : (Vector3?)null },
            new Step { text = "Great! Build again with more colas. In the factory's RESEARCH tab, research Fins. Keep flying higher!",
                done = () => save.researched.Count > 2 || save.best >= 1000f },
            new Step { text = "People in the yard have QUESTS with money rewards. Walk to someone with a ! over their head and press E to talk.",
                done = () => save.npcTalked != 0, target = NearestPerson },
        };
    }

    Vector3? PickupSpot(PartType type)
    {
        Vector3? best = null;
        float bestDistance = float.MaxValue;
        Vector3 from = game.Player != null ? game.Player.transform.position : Vector3.zero;
        foreach (PartPickup pickup in Object.FindObjectsByType<PartPickup>())
        {
            if (pickup.type != type || game.Data.collected.Contains(pickup.id))
                continue;
            float distance = Mathf.Abs(pickup.transform.position.x - from.x);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = pickup.transform.position + Vector3.up * 1.6f;
            }
        }
        return best;
    }

    // The closest person who has something to say (for the arrow)
    Vector3? NearestPerson()
    {
        Vector3? best = null;
        float bestDistance = float.MaxValue;
        Vector3 from = game.Player != null ? game.Player.transform.position : Vector3.zero;
        // The people are in the list of things you can use (no searching the scene every frame)
        foreach (Interactable item in Interactable.All)
        {
            YardNpc npc = item as YardNpc;
            if (npc == null || !Quests.HasNews(game.Data, npc.Index))
                continue;
            float distance = Mathf.Abs(npc.transform.position.x - from.x);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = npc.transform.position + Vector3.up * 2.6f;
            }
        }
        return best;
    }

    // What to aim for after the tutorial, and the quest you are closest to
    string NextGoal()
    {
        string quest = Quests.BestGoal(game.Data);
        return HeightGoal() + (quest != null ? "\n<color=#9fd8ff>Quest: " + quest + "</color>" : "");
    }

    string HeightGoal()
    {
        float best = game.Data.best;
        if (best < 1000f) return "Reach 1,000 m: it unlocks 2L colas and Tanks & Pipes research.";
        if (best < 2000f) return "Reach 2,000 m: it unlocks Rocket Fuel, real rocket engines!";
        if (best < World.OxygenHeight) return "Above 4,000 m there is no air: research Life Support for Oxygen Tanks.";
        if (best < World.SpaceHeight) return "Reach SPACE at 10 km. Research Radar first: meteors start there!";
        if (best < World.MarsHeight) return "Fly past MARS at 20 km. Watch the radar and dodge the meteors.";
        if (best < World.SunHeight) return "Reach THE SUN at 100 km. Near it you need the Heat Shield and Ice Box.";
        return "You reached the Sun! Build the craziest rocket you can.";
    }

    // ---------- Every frame ----------

    public void Update(bool blocked)
    {
        GameSave save = game.Data;
        // Steps that are done move the tutorial on (it never goes back)
        while (save.tutorial < steps.Length && steps[save.tutorial].done())
        {
            save.tutorial++;
            flash = 1f;
            if (save.tutorial <= steps.Length)
                Sfx.Play("pickup", 0.6f);
            save.Save();
        }

        bool show = Settings.ShowGuide && !blocked && game.State != GameState.Factory;
        if (panel.activeSelf != show)
            panel.SetActive(show);
        UpdateArrow(show);
        if (!show)
            return;

        if (save.tutorial != shownStep)
        {
            shownStep = save.tutorial;
            if (save.tutorial < steps.Length)
            {
                stepTitle.text = "TUTORIAL  " + (save.tutorial + 1) + " / " + steps.Length;
                stepText.text = steps[save.tutorial].text;
            }
        }
        // The goal text is worked out twice a second (not every frame)
        goalTimer -= Time.unscaledDeltaTime;
        if (save.tutorial >= steps.Length && goalTimer <= 0f)
        {
            goalTimer = 0.5f;
            stepTitle.text = "NEXT GOAL";
            stepText.text = NextGoal();
        }

        // The step box flashes when a new step starts
        flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime);
        stepBack.color = Color.Lerp(new Color(1f, 0.9f, 0.6f), new Color(0.5f, 1f, 0.6f), flash);

        // The keys change with what you are doing (fishing, autopilot after its research)
        int keys = (int)game.State + (FishingPond.Busy ? 100 : 0) + (game.Data.HasAutopilot ? 1000 : 0);
        if (keys != shownFor)
        {
            shownFor = keys;
            ShowKeys(KeysFor(game.State));
        }
    }

    void UpdateArrow(bool show)
    {
        Vector3? target = null;
        GameSave save = game.Data;
        if (show && game.State == GameState.Yard && save.tutorial < steps.Length && steps[save.tutorial].target != null)
            target = steps[save.tutorial].target();
        arrow.enabled = target.HasValue;
        if (target.HasValue)
            arrow.transform.position = target.Value + Vector3.up * (0.3f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.4f);
    }

    (string key, string what)[] KeysFor(GameState state)
    {
        if (state == GameState.Yard && FishingPond.Busy)
            return new[] { ("SPACE", "Reel in when a fish bites"), ("A / D or E", "Stop fishing"), ("Tab", "Open the factory"), ("M", "Space map"), ("H", "Hide this guide") };
        switch (state)
        {
            case GameState.Build:
                return new[] { ("Click", "Place a part"), ("Right click", "Remove a part"), ("1 - 9", "Pick a part"), ("P", "Pipe tool (tank to engine)"),
                    ("W / S", "Scroll up / down"), ("E", "Done building") };
            case GameState.Flight:
                if (game.Data.HasAutopilot)
                    return new[] { ("Hold SPACE", "Fire the engines"), ("A / D", "Tilt left / right"), ("P", "Autopilot on / off"), ("SHIFT", "Mentos boost"),
                        ("M", "Space map"), ("R", "Give up this flight"), ("Esc", "Pause") };
                return new[] { ("Hold SPACE", "Fire the engines"), ("A / D", "Tilt left / right"), ("SHIFT", "Mentos boost"), ("M", "Space map"),
                    ("R", "Give up this flight"), ("Esc", "Pause") };
            case GameState.Results:
                return new[] { ("F", "Fly again"), ("B", "Build"), ("S", "Factory"), ("Enter", "Back to the yard") };
            case GameState.Won:
                return new[] { ("Enter", "Keep playing") };
            default:
                return new[] { ("A / D", "Walk"), ("Space", "Jump"), ("E", "Use / talk / fish"), ("F", "Get in the rocket"), ("Tab", "Open the factory"),
                    ("M", "Space map"), ("Esc", "Pause"), ("H", "Hide this guide") };
        }
    }

    void ShowKeys((string key, string what)[] keys)
    {
        for (int i = 0; i < keyRows.Count; i++)
        {
            bool used = i < keys.Length;
            keyRows[i].row.SetActive(used);
            if (!used)
                continue;
            keyRows[i].key.text = keys[i].key;
            keyRows[i].what.text = keys[i].what;
        }
    }
}
