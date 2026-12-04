/*********************************************************************************************
 * COMPONENT OF: none (part of GameUI)
 * REQUIRED DEPENDENCIES: RocketeeGame, BuildMode, PartCatalog, UIKit
 * DESCRIPTION: The bar at the bottom of the screen in build mode: every part you have
 *              researched (how many are left), the Place and Pipe tools, Done and Clear, and
 *              a tip that tells you what to fix. The bar scrolls sideways when there are many
 *              parts (mouse wheel over it).
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BuildPanel
{
    static readonly Color SelectedColor = new Color(1f, 0.85f, 0.3f);

    private readonly RocketeeGame game;
    private readonly GameObject panel;
    private readonly RectTransform list;
    private readonly Text advice;
    private readonly Button placeButton;
    private readonly Button pipeButton;
    private readonly List<(PartType type, Image background, Text count)> buttons = new List<(PartType, Image, Text)>();
    private readonly List<PartType> parts = new List<PartType>();

    // The parts in the bar, in order (number keys 1-9 pick these)
    public IReadOnlyList<PartType> Parts => parts;

    public BuildPanel(RocketeeGame game, RectTransform root)
    {
        this.game = game;
        RectTransform window = UIKit.Window(root, "Build Bar");
        UIKit.Place(window, Vector2.zero, new Vector2(1f, 0f), new Vector2(8f, 38f), new Vector2(-8f, 230f));
        panel = window.gameObject;

        // Tools on the left
        placeButton = UIKit.IconButton(window, "wrench", "Place", UIKit.ButtonColor, () => game.Build.SetTool(BuildTool.Place), 16);
        UIKit.Place((RectTransform)placeButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -64f), new Vector2(134f, -14f));
        pipeButton = UIKit.IconButton(window, "fuel", "Pipe (P)", UIKit.Grey, () => game.Build.SetTool(BuildTool.Pipe), 16);
        UIKit.Place((RectTransform)pipeButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -122f), new Vector2(134f, -72f));

        // Parts in a sideways scroll list
        Image viewBack = UIKit.Slot(window, "Parts", new Color(1f, 1f, 1f, 0.7f));
        RectTransform viewport = viewBack.rectTransform;
        UIKit.Place(viewport, Vector2.zero, Vector2.one, new Vector2(146f, 40f), new Vector2(-160f, -10f));
        viewport.gameObject.AddComponent<RectMask2D>();
        viewBack.raycastTarget = true;
        list = new GameObject("Items", typeof(RectTransform)).GetComponent<RectTransform>();
        list.SetParent(viewport, false);
        list.anchorMin = new Vector2(0f, 0f);
        list.anchorMax = new Vector2(0f, 1f);
        list.pivot = new Vector2(0f, 0.5f);
        list.offsetMin = Vector2.zero;
        list.offsetMax = Vector2.zero;
        GridLayoutGroup grid = list.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(96f, 66f);
        grid.spacing = new Vector2(6f, 6f);
        grid.padding = new RectOffset(8, 8, 6, 6);
        grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        grid.constraintCount = 2;
        grid.startAxis = GridLayoutGroup.Axis.Vertical;
        ContentSizeFitter fitter = list.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = list;
        scroll.horizontal = true;
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        Button done = UIKit.Button(window, "Done (E)", UIKit.Green, () => game.ExitBuild(), 18);
        UIKit.Place((RectTransform)done.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -76f), new Vector2(-14f, -14f));
        Button clear = UIKit.Button(window, "Clear all", UIKit.Red, () => game.Build.ClearAll(), 16);
        UIKit.Place((RectTransform)clear.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -136f), new Vector2(-14f, -84f));

        advice = UIKit.Label(window, "", 15, TextAnchor.MiddleCenter, UIKit.Gold);
        UIKit.Place(advice.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(146f, 8f), new Vector2(-160f, 38f));

        Rebuild();
        panel.SetActive(false);
    }

    // Makes the part buttons again (after research or new parts)
    public void Rebuild()
    {
        foreach (Transform child in list)
            Object.Destroy(child.gameObject);
        buttons.Clear();
        parts.Clear();

        GameSave save = game.Data;
        foreach (PartInfo info in PartCatalog.Parts)
        {
            if (!save.Unlocked(info) && save.Owned(info.type) == 0)
                continue;
            PartType type = info.type;
            parts.Add(type);
            int key = parts.Count;

            Button button = UIKit.Button(list, "", Color.white, () => game.Build.Select(type));
            Image background = button.GetComponent<Image>();
            Image icon = UIKit.Image(button.transform, "Icon", Color.white);
            icon.sprite = SpriteLib.Get(info.sprite, info.color, 32 * info.width, 32 * info.height);
            icon.preserveAspect = true;
            UIKit.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-17f, -38f), new Vector2(17f, -6f));
            Text count = UIKit.Label(button.transform, info.name, 11, TextAnchor.LowerCenter, new Color(0.1f, 0.1f, 0.18f), false);
            UIKit.Place(count.rectTransform, Vector2.zero, Vector2.one, new Vector2(3f, 6f), new Vector2(-3f, -36f));
            if (key <= 9)
            {
                Text number = UIKit.Label(button.transform, key.ToString(), 12, TextAnchor.UpperLeft, new Color(0f, 0f, 0f, 0.55f), false);
                UIKit.Place(number.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(0f, -5f));
            }
            if (info.IsBig)
            {
                Text size = UIKit.Label(button.transform, info.width + "x" + info.height, 11, TextAnchor.UpperRight, new Color(0f, 0f, 0f, 0.55f), false);
                UIKit.Place(size.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8f, -5f));
            }
            buttons.Add((type, background, count));
        }
        Refresh();
    }

    public void Refresh()
    {
        bool piping = game.Build != null && game.Build.Tool == BuildTool.Pipe;
        foreach (var button in buttons)
        {
            int left = game.Data.Available(button.type);
            button.count.text = PartCatalog.Get(button.type).name + "\n" + left + " left";
            bool selected = !piping && game.Build != null && button.type == game.Build.Selected;
            button.background.color = selected ? SelectedColor : left > 0 ? new Color(0.88f, 0.9f, 0.98f) : new Color(0.5f, 0.5f, 0.56f, 0.7f);
        }
        placeButton.GetComponent<Image>().color = piping ? UIKit.Grey : UIKit.ButtonColor;
        pipeButton.GetComponent<Image>().color = piping ? UIKit.ButtonColor : game.Build != null && game.Build.PipesUnlocked ? UIKit.Blue : UIKit.Grey;
    }

    public void Show(bool show)
    {
        panel.SetActive(show);
        if (show)
            Refresh();
    }

    public void Update()
    {
        if (panel.activeSelf && game.Build != null)
            advice.text = game.Build.Advice();
    }
}
