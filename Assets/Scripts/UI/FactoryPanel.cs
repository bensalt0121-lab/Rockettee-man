/*********************************************************************************************
 * COMPONENT OF: none (part of GameUI)
 * REQUIRED DEPENDENCIES: RocketeeGame, PartCatalog, Research, UIKit
 * DESCRIPTION: The factory screen (E at the factory, or Tab):
 *              - PARTS and UPGRADES tabs: order things. Locked ones say which research they
 *                need. An order is not instant: the factory makes it (the bar on the right),
 *                then it rides out on the conveyor in the yard where you collect it.
 *              - RESEARCH tab: the tech tree. Each box shows what it needs (the research
 *                before it, linked by lines, and a best height), its price and time.
 *              - On the right: what is being made, what is waiting, the research running.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FactoryPanel
{
    enum Tab { Parts, Upgrades, Research }

    const float CardWidth = 210f;
    const float CardHeight = 112f;
    const float ColumnGap = 44f;
    const float RowGap = 14f;

    private readonly RocketeeGame game;
    private readonly GameObject panel;
    private readonly Text moneyText;
    private readonly ScrollRect scroll;
    private readonly RectTransform listContent;
    private readonly RectTransform treeContent;
    private readonly Button[] tabButtons = new Button[3];
    private Tab tab = Tab.Parts;

    private readonly Text makingText;
    private readonly Image makingBar;
    private readonly Text queueText;
    private readonly Text researchText;
    private readonly Image researchBar;

    public FactoryPanel(RocketeeGame game, RectTransform root)
    {
        this.game = game;
        RectTransform window = UIKit.Window(root, "Factory");
        UIKit.Place(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-560f, -320f), new Vector2(560f, 320f));
        panel = window.gameObject;

        Image icon = UIKit.IconImage(window, "factory", SpriteLib.Get("factory", UIKit.ButtonColor, 128, 96));
        UIKit.Place(icon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -64f), new Vector2(70f, -14f));
        Text title = UIKit.Label(window, "FACTORY", 32, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.4f, 1f), new Vector2(80f, -64f), new Vector2(0f, -14f));
        moneyText = UIKit.Label(window, "", 22, TextAnchor.MiddleRight, UIKit.Gold);
        UIKit.Place(moneyText.rectTransform, new Vector2(0.6f, 1f), new Vector2(1f, 1f), new Vector2(0f, -60f), new Vector2(-24f, -18f));

        string[] names = { "Parts", "Upgrades", "Research" };
        string[] icons = { "cart", "star", "flask" };
        for (int i = 0; i < 3; i++)
        {
            Tab which = (Tab)i;
            tabButtons[i] = UIKit.IconButton(window, icons[i], names[i], UIKit.Grey, () => { tab = which; Refresh(); scroll.normalizedPosition = new Vector2(0f, 1f); }, 18);
            float x = 300f + i * 160f;
            UIKit.Place((RectTransform)tabButtons[i].transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -60f), new Vector2(x + 150f, -16f));
        }

        // The list / tree (left)
        Image viewBack = UIKit.Slot(window, "View", Color.white);
        RectTransform viewport = viewBack.rectTransform;
        UIKit.Place(viewport, Vector2.zero, Vector2.one, new Vector2(18f, 70f), new Vector2(-316f, -72f));
        viewport.gameObject.AddComponent<RectMask2D>();
        viewBack.raycastTarget = true;

        listContent = new GameObject("List", typeof(RectTransform)).GetComponent<RectTransform>();
        listContent.SetParent(viewport, false);
        listContent.anchorMin = new Vector2(0f, 1f);
        listContent.anchorMax = new Vector2(1f, 1f);
        listContent.pivot = new Vector2(0.5f, 1f);
        listContent.offsetMin = new Vector2(8f, 0f);
        listContent.offsetMax = new Vector2(-8f, 0f);
        VerticalLayoutGroup layout = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 6f;
        layout.padding = new RectOffset(0, 0, 8, 10);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        listContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        treeContent = new GameObject("Tree", typeof(RectTransform)).GetComponent<RectTransform>();
        treeContent.SetParent(viewport, false);
        treeContent.anchorMin = treeContent.anchorMax = new Vector2(0f, 1f);
        treeContent.pivot = new Vector2(0f, 1f);

        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 35f;

        // Production (right)
        Image side = UIKit.Slot(window, "Production", Color.white);
        UIKit.Place(side.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-306f, 70f), new Vector2(-18f, -72f));
        Text sideTitle = UIKit.Label(side.transform, "PRODUCTION", 18, TextAnchor.MiddleCenter, UIKit.Gold);
        UIKit.Place(sideTitle.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -34f), new Vector2(0f, -8f));
        makingText = UIKit.Label(side.transform, "", 15, TextAnchor.UpperLeft, Color.white);
        UIKit.Place(makingText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(14f, -84f), new Vector2(-14f, -40f));
        makingBar = UIKit.Bar(side.transform, "Making", UIKit.Green, out Image makingBack);
        UIKit.Place(makingBack.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(14f, -110f), new Vector2(-14f, -88f));
        queueText = UIKit.Label(side.transform, "", 14, TextAnchor.UpperLeft, UIKit.TextDim);
        UIKit.Place(queueText.rectTransform, new Vector2(0f, 0.4f), Vector2.one, new Vector2(14f, 0f), new Vector2(-14f, -118f));
        Text researchTitle = UIKit.Label(side.transform, "RESEARCH", 18, TextAnchor.MiddleCenter, UIKit.Gold);
        UIKit.Place(researchTitle.rectTransform, new Vector2(0f, 0.4f), new Vector2(1f, 0.4f), new Vector2(0f, -24f), new Vector2(0f, 4f));
        researchText = UIKit.Label(side.transform, "", 15, TextAnchor.UpperLeft, Color.white);
        UIKit.Place(researchText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.4f), new Vector2(14f, 40f), new Vector2(-14f, -30f));
        researchBar = UIKit.Bar(side.transform, "Researching", UIKit.Purple, out Image researchBack);
        UIKit.Place(researchBack.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(14f, 12f), new Vector2(-14f, 34f));

        Button close = UIKit.Button(window, "Close (E)", UIKit.ButtonColor, () => game.CloseFactory(), 18);
        UIKit.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-90f, 14f), new Vector2(90f, 60f));

        panel.SetActive(false);
    }

    public void Show(bool show)
    {
        panel.SetActive(show);
        if (show)
        {
            Refresh();
            scroll.normalizedPosition = new Vector2(0f, 1f);
        }
    }

    public void Refresh()
    {
        if (!panel.activeSelf)
            return;
        for (int i = 0; i < tabButtons.Length; i++)
            tabButtons[i].GetComponent<Image>().color = (int)tab == i ? UIKit.ButtonColor : UIKit.Grey;

        bool tree = tab == Tab.Research;
        listContent.gameObject.SetActive(!tree);
        treeContent.gameObject.SetActive(tree);
        scroll.content = tree ? treeContent : listContent;
        scroll.horizontal = tree;
        scroll.vertical = true;

        Clear(listContent);
        Clear(treeContent);
        if (tab == Tab.Parts)
            ShowParts();
        else if (tab == Tab.Upgrades)
            ShowUpgrades();
        else
            ShowTree();
    }

    static void Clear(RectTransform content)
    {
        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false);
            Object.Destroy(child.gameObject);
        }
    }

    public void Update()
    {
        if (!panel.activeSelf)
            return;
        GameSave save = game.Data;
        moneyText.text = "$" + save.money.ToString("N0");

        if (save.orders.Count > 0)
        {
            Order order = save.orders[0];
            float total = order.makeTime > 0f ? order.makeTime : PartCatalog.MakeTime(game.PriceFor(order));
            makingText.text = "Making: <b>" + order.Name + "</b>\n" + Mathf.CeilToInt(order.timeLeft / save.FactorySpeed) + " s left";
            makingBar.fillAmount = Mathf.Clamp01(1f - order.timeLeft / Mathf.Max(0.01f, total));
        }
        else
        {
            makingText.text = "Nothing being made.\nOrder something!";
            makingBar.fillAmount = 0f;
        }
        string queue = "";
        for (int i = 1; i < save.orders.Count && i < 7; i++)
            queue += "Next: " + save.orders[i].Name + "\n";
        if (save.orders.Count > 7)
            queue += "... and " + (save.orders.Count - 7) + " more\n";
        if (save.boxes.Count > 0)
            queue += "\n<color=#7dff8a>" + save.boxes.Count + " on the conveyor: close this and move the mouse over the boxes!</color>";
        queueText.text = queue;

        if (!string.IsNullOrEmpty(save.researching))
        {
            ResearchNode node = Research.Get(save.researching);
            researchText.text = "<b>" + (node != null ? node.name : "?") + "</b>\n" + Mathf.CeilToInt(save.researchLeft / save.ResearchSpeed) + " s left (keeps going while you fly)";
            researchBar.fillAmount = node != null ? Mathf.Clamp01(1f - save.researchLeft / Mathf.Max(0.01f, node.seconds)) : 0f;
        }
        else
        {
            researchText.text = "No research running.\nOpen the Research tab.";
            researchBar.fillAmount = 0f;
        }
    }

    // ---------- Parts and upgrades ----------

    void ShowParts()
    {
        GameSave save = game.Data;
        foreach (PartInfo info in PartCatalog.Parts)
        {
            // You only need one seat (it is always sold while you have none, so you can never get stuck)
            if (info.type == PartType.Seat && save.Owned(PartType.Seat) + save.Coming(PartType.Seat) > 0)
                continue;
            PartType type = info.type;
            Sprite icon = SpriteLib.Get(info.sprite, info.color, 32 * info.width, 32 * info.height);
            string owned = "Own " + save.Owned(type) + (save.Coming(type) > 0 ? " (+" + save.Coming(type) + " coming)" : "");

            if (!save.Unlocked(info))
            {
                ResearchNode need = Research.Get(info.research);
                AddRow(icon, info.name, "Needs research: " + (need != null ? need.name : info.research), owned, "LOCKED", false, null, true);
                continue;
            }
            bool full = info.onlyOne && save.Owned(type) + save.Coming(type) > 0;
            int price = game.PriceOf(type);
            string sizeText = info.IsBig ? " (" + info.width + "x" + info.height + ")" : "";
            AddRow(icon, info.name + sizeText, info.description + "  (" + Mathf.RoundToInt(PartCatalog.MakeTime(price) / game.Data.FactorySpeed) + " s to make)", owned,
                full ? "OWNED" : "Order $" + price.ToString("N0"), !full && save.money >= price, () => game.OrderPart(type), false);
        }
    }

    void ShowUpgrades()
    {
        GameSave save = game.Data;
        foreach (UpgradeInfo info in PartCatalog.Upgrades)
        {
            UpgradeType type = info.type;
            Sprite icon = SpriteLib.Get(info.sprite, UIKit.Gold);
            int level = save.LevelWithComing(type);
            string owned = "Level " + save.Level(type) + "/" + info.prices.Length + (level > save.Level(type) ? " (+1 coming)" : "");
            if (!save.Unlocked(info))
            {
                ResearchNode need = Research.Get(info.research);
                AddRow(icon, info.name, "Needs research: " + (need != null ? need.name : info.research), owned, "LOCKED", false, null, true);
                continue;
            }
            int price = game.PriceOf(type);
            bool maxed = price < 0;
            AddRow(icon, info.name, info.description, owned, maxed ? "MAX" : "Order $" + price.ToString("N0"), !maxed && save.money >= price, () => game.OrderUpgrade(type), false);
        }
    }

    void AddRow(Sprite icon, string title, string description, string owned, string price, bool canBuy, System.Action buy, bool locked)
    {
        Image back = UIKit.Slot(listContent, "Row", locked ? new Color(0.7f, 0.7f, 0.75f, 0.7f) : Color.white, 12f);
        RectTransform row = back.rectTransform;
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;

        Image image = UIKit.Image(row, "Icon", locked ? new Color(1f, 1f, 1f, 0.45f) : Color.white);
        image.sprite = icon;
        image.preserveAspect = true;
        UIKit.Place(image.rectTransform, Vector2.zero, new Vector2(0f, 1f), new Vector2(12f, 9f), new Vector2(58f, -9f));
        if (locked)
        {
            Image lockIcon = UIKit.IconImage(row, "lock");
            if (lockIcon != null)
                UIKit.Place(lockIcon.rectTransform, Vector2.zero, Vector2.zero, new Vector2(36f, 6f), new Vector2(60f, 30f));
        }

        Text name = UIKit.Label(row, "<b>" + title + "</b>\n<size=13><color=#c8d0ff>" + description + "</color></size>", 17, TextAnchor.MiddleLeft, locked ? new Color(1f, 1f, 1f, 0.6f) : Color.white);
        UIKit.Place(name.rectTransform, Vector2.zero, new Vector2(0.64f, 1f), new Vector2(68f, 0f), Vector2.zero);
        Text ownedText = UIKit.Label(row, owned, 14, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.75f));
        UIKit.Place(ownedText.rectTransform, new Vector2(0.64f, 0f), new Vector2(0.79f, 1f), Vector2.zero, Vector2.zero);

        if (buy == null && !locked)
            return;
        Button button = UIKit.Button(row, price, locked ? UIKit.Grey : canBuy ? UIKit.Green : UIKit.Grey, buy ?? (() => { }), 15);
        button.interactable = canBuy;
        UIKit.Place((RectTransform)button.transform, new Vector2(0.8f, 0f), Vector2.one, new Vector2(0f, 10f), new Vector2(-10f, -10f));
    }

    // ---------- Research tree ----------

    void ShowTree()
    {
        GameSave save = game.Data;
        Dictionary<string, Vector2> spots = new Dictionary<string, Vector2>();
        Dictionary<int, int> rowsInColumn = new Dictionary<int, int>();
        int maxColumn = 0, maxRow = 0;
        foreach (ResearchNode node in Research.All)
        {
            int column = node.Column;
            rowsInColumn.TryGetValue(column, out int row);
            rowsInColumn[column] = row + 1;
            spots[node.id] = new Vector2(20f + column * (CardWidth + ColumnGap), -16f - row * (CardHeight + RowGap));
            maxColumn = Mathf.Max(maxColumn, column);
            maxRow = Mathf.Max(maxRow, row);
        }
        treeContent.sizeDelta = new Vector2(40f + (maxColumn + 1) * (CardWidth + ColumnGap), 32f + (maxRow + 1) * (CardHeight + RowGap));

        // Lines first, so the boxes are on top
        foreach (ResearchNode node in Research.All)
        {
            foreach (string need in node.requires)
            {
                if (!spots.ContainsKey(need))
                    continue;
                Vector2 from = spots[need] + new Vector2(CardWidth, -CardHeight * 0.5f);
                Vector2 to = spots[node.id] + new Vector2(0f, -CardHeight * 0.5f);
                Color color = save.IsResearched(need) ? new Color(0.45f, 0.9f, 0.55f, 0.9f) : new Color(0.6f, 0.65f, 0.8f, 0.5f);
                Line(from, to, color);
            }
        }

        foreach (ResearchNode node in Research.All)
            Card(node, spots[node.id]);
    }

    void Line(Vector2 from, Vector2 to, Color color)
    {
        Image line = UIKit.Image(treeContent, "Link", color);
        RectTransform rect = line.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        Vector2 along = to - from;
        rect.anchoredPosition = from;
        rect.sizeDelta = new Vector2(along.magnitude, 4f);
        rect.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
    }

    void Card(ResearchNode node, Vector2 spot)
    {
        GameSave save = game.Data;
        bool done = save.IsResearched(node.id);
        bool running = save.researching == node.id;
        bool can = save.CanResearch(node);
        bool heightOk = save.best >= node.height;

        Color tint = done ? new Color(0.6f, 1f, 0.7f) : running ? new Color(0.85f, 0.7f, 1f) : can ? Color.white : new Color(0.65f, 0.65f, 0.72f, 0.85f);
        Image back = UIKit.Slot(treeContent, node.name, tint, 12f);
        RectTransform rect = back.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = spot;
        rect.sizeDelta = new Vector2(CardWidth, CardHeight);

        string needs = "";
        if (!heightOk)
            needs += "<color=#ff9a8a>Fly " + World.Meters(node.height) + " first</color>  ";
        foreach (string need in node.requires)
        {
            if (!save.IsResearched(need))
            {
                ResearchNode before = Research.Get(need);
                needs += "<color=#ffcc80>Needs " + (before != null ? before.name : need) + "</color>  ";
            }
        }
        string info = done ? "<color=#9dffb0>DONE</color>" : node.cost > 0 ? "$" + node.cost.ToString("N0") + "  -  " + Mathf.RoundToInt(node.seconds / save.ResearchSpeed) + " s" : "";
        Text text = UIKit.Label(rect, "<b>" + node.name + "</b>\n<size=12><color=#c8d0ff>" + Research.Unlocks(node.id) + "</color></size>\n<size=12>" + (needs.Length > 0 && !done ? needs : info) + "</size>",
            15, TextAnchor.UpperLeft, Color.white);
        UIKit.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 34f), new Vector2(-8f, -6f));

        if (done)
            return;
        string label = running ? "Researching " + Mathf.CeilToInt(save.researchLeft / save.ResearchSpeed) + " s" : !string.IsNullOrEmpty(save.researching) ? "Busy" : "Research";
        bool canStart = can && string.IsNullOrEmpty(save.researching) && save.money >= node.cost;
        Button button = UIKit.IconButton(rect, "flask", label, canStart ? UIKit.Purple : UIKit.Grey, () => game.StartResearch(node), 13);
        button.interactable = canStart;
        UIKit.Place((RectTransform)button.transform, Vector2.zero, new Vector2(1f, 0f), new Vector2(8f, 6f), new Vector2(-8f, 34f));
    }
}
