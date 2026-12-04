/*********************************************************************************************
 * COMPONENT OF: Rocketee Game (added by the game)
 * REQUIRED DEPENDENCIES: RocketeeGame, Rocket, LaunchPad, GameUI, Input System package
 * DESCRIPTION: Building the rocket like Lego. A grid sits on the launch pad: 5 wide and 8 tall
 *              at first; the Big Hangar upgrade ($1000, once) makes it 7 wide and as tall as you
 *              like (60). Rockets can't get wider than that, so build them TALL (thin rockets
 *              also have less air drag, like real ones). Mouse wheel or W/S scrolls up and down.
 *              - Place tool: pick a part in the bar (or 1-9), left click (or drag) to place,
 *                right click to take it off. Big parts fill several cells.
 *              - Pipe tool (P): click a tank, then an engine, to connect them with a pipe
 *                (click again to take the pipe off). Engines drink from the tanks piped to them.
 *              Every part must touch the seat; loose parts turn red and stay behind.
 *              While testing in the Unity editor, B auto-builds a rocket (developer shortcut).
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: Tall build area with scrolling, pipe tool, limited width.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public enum BuildTool { Place, Pipe }

public class BuildMode : MonoBehaviour
{
    public bool Active { get; private set; }
    public PartType Selected { get; private set; } = PartType.Seat;
    public BuildTool Tool { get; private set; } = BuildTool.Place;

    // Rows scrolled up
    public float Scroll { get; private set; }
    public Vector2 CameraTarget { get; private set; }
    public float CameraSize { get; private set; } = 6f;

    private RocketeeGame game;
    private Transform gridRoot;
    private SpriteRenderer ghost;
    private SpriteRenderer pipeGhost;
    private PlacedPart pipeFrom;
    private SpriteRenderer pipeMark;

    void Awake()
    {
        game = GetComponent<RocketeeGame>();
    }

    public bool PipesUnlocked => game.Data.IsResearched("tanks");

    public void Begin()
    {
        Active = true;
        Scroll = 0f;
        Tool = BuildTool.Place;
        pipeFrom = null;
        MakeGrid();
        if (game.Data.Available(PartType.Seat) > 0)
            Select(PartType.Seat);
        else
            SelectFirstAvailable();
        game.Rocket.Rebuild(game.Data, false);
        UpdateCamera();
    }

    public void End()
    {
        Active = false;
        if (gridRoot != null)
            Destroy(gridRoot.gameObject);
        ghost = null;
        pipeGhost = null;
        pipeMark = null;
        pipeFrom = null;
    }

    public void Select(PartType type)
    {
        Selected = type;
        Tool = BuildTool.Place;
        pipeFrom = null;
        if (ghost != null)
        {
            PartInfo info = PartCatalog.Get(type);
            ghost.sprite = SpriteLib.Get(info.sprite, info.color, 32 * info.width, 32 * info.height);
            SpriteLib.Fit(ghost, new Vector2(info.width, info.height));
        }
        if (game.UI != null)
            game.UI.Build.Refresh();
    }

    public void SetTool(BuildTool tool)
    {
        if (tool == BuildTool.Pipe && !PipesUnlocked)
        {
            game.UI.Say("Research \"Tanks & Pipes\" first (reach 1,000 m).", 2.5f);
            Sfx.Play("error");
            return;
        }
        Tool = tool;
        pipeFrom = null;
        game.UI.Build.Refresh();
    }

    void SelectFirstAvailable()
    {
        foreach (PartInfo info in PartCatalog.Parts)
        {
            if (game.Data.Available(info.type) > 0)
            {
                Select(info.type);
                return;
            }
        }
        Select(PartType.Cola);
    }

    void MakeGrid()
    {
        gridRoot = new GameObject("Build Grid").transform;
        gridRoot.position = game.Pad.GridOrigin;

        Sprite outline = SpriteLib.Outline(32, new Color(1f, 1f, 1f, 0.45f));
        int half = game.Data.GridWidth / 2;
        for (int y = 0; y < game.Data.GridHeight; y++)
        {
            for (int x = -half; x <= half; x++)
            {
                SpriteRenderer cell = SpriteLib.Show(gridRoot, "Cell", outline, Vector2.one, 15);
                cell.transform.localPosition = Rocket.CellToLocal(new Vector2Int(x, y));
            }
        }

        PartInfo info = PartCatalog.Get(Selected);
        ghost = SpriteLib.Show(gridRoot, "Ghost", SpriteLib.Get(info.sprite, info.color, 32 * info.width, 32 * info.height), new Vector2(info.width, info.height), 20);
        pipeGhost = SpriteLib.Line(gridRoot, "Pipe Preview", Vector2.zero, Vector2.one, 0.12f, new Color(1f, 0.85f, 0.3f, 0.8f), 21);
        pipeGhost.enabled = false;
        pipeMark = SpriteLib.Show(gridRoot, "Pipe Start", SpriteLib.Outline(32, new Color(1f, 0.85f, 0.3f)), Vector2.one, 21);
        pipeMark.enabled = false;
    }

    // Keeps the grid's bottom just above the build bar, scrolled up by Scroll rows
    void UpdateCamera()
    {
        Camera cam = Camera.main;
        float aspect = cam != null ? cam.aspect : 1.78f;
        float width = game.Data.GridWidth + 3f;
        CameraSize = Mathf.Max(6.5f, width / (2f * aspect) + 1f);
        float maxScroll = Mathf.Max(0f, game.Data.GridHeight - CameraSize * 1.2f);
        Scroll = Mathf.Clamp(Scroll, 0f, maxScroll);
        // The bottom of the grid sits at 36% of the screen height, just above the build bar
        CameraTarget = game.Pad.GridOrigin + Vector2.up * (Scroll + CameraSize * 0.28f);
    }

    void Update()
    {
        if (!Active)
            return;

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null)
        {
            var barParts = game.UI.Build.Parts;
            for (int i = 0; i < barParts.Count && i < 9; i++)
            {
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame)
                    Select(barParts[i]);
            }
            if (keyboard.pKey.wasPressedThisFrame)
                SetTool(Tool == BuildTool.Pipe ? BuildTool.Place : BuildTool.Pipe);
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                Scroll += 12f * Time.deltaTime;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                Scroll -= 12f * Time.deltaTime;

#if UNITY_EDITOR
            if (keyboard.bKey.wasPressedThisFrame && !game.JustChanged)
                AutoBuild();
#endif

            bool done = keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame;
            if (done && !game.JustChanged)
            {
                if (pipeFrom != null && keyboard.escapeKey.wasPressedThisFrame)
                    pipeFrom = null;
                else
                {
                    game.ExitBuild();
                    return;
                }
            }
        }

        bool overButtons = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (mouse != null && !overButtons)
            Scroll += mouse.scroll.ReadValue().y * 0.01f;
        UpdateCamera();

        if (mouse == null || ghost == null)
            return;

        Vector2Int cell = MouseCell(mouse);
        bool inside = InGrid(cell) && !overButtons;

        if (Tool == BuildTool.Pipe)
        {
            ghost.gameObject.SetActive(false);
            UpdatePipeTool(mouse, cell, inside);
            return;
        }
        pipeGhost.enabled = false;
        pipeMark.enabled = false;

        PartInfo info = PartCatalog.Get(Selected);
        Vector2Int spot = cell - new Vector2Int((info.width - 1) / 2, (info.height - 1) / 2);
        ghost.gameObject.SetActive(inside);
        if (!inside)
            return;

        ghost.transform.localPosition = Rocket.PartCenter(info, spot);
        bool canPlace = CanPlace(spot, Selected);
        ghost.color = canPlace ? new Color(1f, 1f, 1f, 0.6f) : new Color(1f, 0.3f, 0.3f, 0.35f);

        if (mouse.leftButton.isPressed && canPlace)
            Place(spot);
        else if (mouse.rightButton.isPressed && game.Data.At(cell.x, cell.y) != null)
            Remove(cell);
    }

    void UpdatePipeTool(Mouse mouse, Vector2Int cell, bool inside)
    {
        PlacedPart under = inside ? game.Data.At(cell.x, cell.y) : null;
        Vector2 mouseLocal = (Vector2)Camera.main.ScreenToWorldPoint(mouse.position.ReadValue()) - (Vector2)gridRoot.position;

        pipeMark.enabled = pipeFrom != null;
        pipeGhost.enabled = pipeFrom != null;
        if (pipeFrom != null)
        {
            PartInfo fromInfo = PartCatalog.Get(pipeFrom.type);
            Vector2 from = Rocket.PartCenter(fromInfo, new Vector2Int(pipeFrom.x, pipeFrom.y));
            pipeMark.transform.localPosition = from;
            SpriteLib.Fit(pipeMark, new Vector2(fromInfo.width, fromInfo.height));
            SpriteLib.PlaceLine(pipeGhost, from, mouseLocal, 0.12f);
        }

        if (mouse.leftButton.wasPressedThisFrame && under != null)
        {
            PartInfo info = PartCatalog.Get(under.type);
            if (pipeFrom == null)
            {
                if (info.IsTank || info.IsEngine)
                {
                    pipeFrom = under;
                    Sfx.Play("click", 0.6f);
                }
                else
                {
                    game.UI.Say("Click a tank or an engine to start a pipe.", 2f);
                }
            }
            else if (under != pipeFrom)
            {
                TogglePipe(pipeFrom, under);
                pipeFrom = null;
            }
        }
        else if (mouse.rightButton.wasPressedThisFrame)
        {
            if (pipeFrom != null)
                pipeFrom = null;
            else if (under != null && game.Data.pipes.RemoveAll(p => Touches(p, under)) > 0)
            {
                game.Rocket.Rebuild(game.Data, false);
                Sfx.Play("remove", 0.6f);
            }
        }
    }

    static bool Touches(Pipe pipe, PlacedPart part)
    {
        return (pipe.tankX == part.x && pipe.tankY == part.y) || (pipe.engineX == part.x && pipe.engineY == part.y);
    }

    // Connects a tank and an engine (in any order), or takes the pipe off if it is there
    void TogglePipe(PlacedPart a, PlacedPart b)
    {
        PlacedPart tank = PartCatalog.Get(a.type).IsTank ? a : b;
        PlacedPart engine = tank == a ? b : a;
        if (!GameSave.CanPipe(tank.type, engine.type))
        {
            PartInfo t = PartCatalog.Get(tank.type);
            PartInfo e = PartCatalog.Get(engine.type);
            string why = !t.IsTank || !e.IsEngine ? "A pipe goes from a TANK to an ENGINE."
                : "That tank has " + (t.fuel == FuelKind.Cola ? "cola" : "rocket fuel") + ", but the engine needs " + (e.fuel == FuelKind.Cola ? "cola." : "rocket fuel.");
            game.UI.Say(why, 2.5f);
            Sfx.Play("error");
            return;
        }

        int removed = game.Data.pipes.RemoveAll(p => p.tankX == tank.x && p.tankY == tank.y && p.engineX == engine.x && p.engineY == engine.y);
        if (removed == 0)
        {
            game.Data.pipes.Add(new Pipe { tankX = tank.x, tankY = tank.y, engineX = engine.x, engineY = engine.y });
            Sfx.Play("place", 0.7f);
        }
        else
        {
            Sfx.Play("remove", 0.6f);
        }
        game.Rocket.Rebuild(game.Data, false);
    }

    Vector2Int MouseCell(Mouse mouse)
    {
        Vector3 world = Camera.main.ScreenToWorldPoint(mouse.position.ReadValue());
        Vector2 local = (Vector2)world - game.Pad.GridOrigin;
        return new Vector2Int(Mathf.RoundToInt(local.x), Mathf.FloorToInt(local.y));
    }

    bool InGrid(Vector2Int cell)
    {
        int half = game.Data.GridWidth / 2;
        return cell.x >= -half && cell.x <= half && cell.y >= 0 && cell.y < game.Data.GridHeight;
    }

    bool CanPlace(Vector2Int spot, PartType type)
    {
        PartInfo info = PartCatalog.Get(type);
        if (game.Data.Available(type) <= 0)
            return false;
        if (info.onlyOne && game.Data.Placed(type) > 0)
            return false;
        for (int dx = 0; dx < info.width; dx++)
        {
            for (int dy = 0; dy < info.height; dy++)
            {
                Vector2Int cell = spot + new Vector2Int(dx, dy);
                if (!InGrid(cell) || game.Data.At(cell.x, cell.y) != null)
                    return false;
            }
        }
        return true;
    }

    void Place(Vector2Int spot)
    {
        game.Data.layout.Add(new PlacedPart { x = spot.x, y = spot.y, type = Selected });
        game.Rocket.Rebuild(game.Data, false);
        Sfx.Play("place", 0.6f);
        if (game.Data.Available(Selected) <= 0)
            SelectFirstAvailable();
        else
            game.UI.Build.Refresh();
    }

    void Remove(Vector2Int cell)
    {
        PlacedPart part = game.Data.At(cell.x, cell.y);
        game.Data.layout.Remove(part);
        game.Data.CleanPipes();
        game.Rocket.Rebuild(game.Data, false);
        Sfx.Play("remove", 0.6f);
        game.UI.Build.Refresh();
    }

    public void ClearAll()
    {
        game.Data.layout.Clear();
        game.Data.pipes.Clear();
        game.Rocket.Rebuild(game.Data, false);
        Select(PartType.Seat);
        Sfx.Play("remove");
    }

    // Developer shortcut: a tall rocket from small parts, tanks piped to every engine
    public void AutoBuild()
    {
        GameSave save = game.Data;
        save.layout.Clear();
        save.pipes.Clear();
        int half = save.GridWidth / 2;
        int height = save.GridHeight;
        int[] left = new int[PartCatalog.Count];
        for (int i = 0; i < left.Length; i++)
            left[i] = save.Owned((PartType)i);

        if (left[(int)PartType.Seat] <= 0)
        {
            game.UI.Say("You need a seat first.", 2f);
            return;
        }

        List<Vector2Int> order = new List<Vector2Int>();
        for (int y = 0; y < height; y++)
        {
            order.Add(new Vector2Int(0, y));
            for (int x = 1; x <= Mathf.Min(1, half); x++)
            {
                order.Add(new Vector2Int(-x, y));
                order.Add(new Vector2Int(x, y));
            }
        }
        int next = 0;
        bool Put(PartType type)
        {
            if (left[(int)type] <= 0 || next >= order.Count)
                return false;
            Vector2Int cell = order[next++];
            save.layout.Add(new PlacedPart { x = cell.x, y = cell.y, type = type });
            left[(int)type]--;
            return true;
        }

        Put(PartType.Seat);
        foreach (PartType type in new[] { PartType.FuelEngine, PartType.BigCola, PartType.Cola, PartType.FuelTank, PartType.BigFuelTank, PartType.ColaTank, PartType.BigColaTank, PartType.OxygenTank, PartType.MetalCrate, PartType.Crate })
        {
            PartInfo info = PartCatalog.Get(type);
            if (info.IsBig)
                continue;
            while (Put(type)) { }
        }
        int topOfMiddle = -1;
        foreach (PlacedPart part in save.layout)
        {
            if (part.x == 0)
                topOfMiddle = Mathf.Max(topOfMiddle, part.y);
        }
        if (left[(int)PartType.Nose] > 0 && topOfMiddle + 1 < height)
            save.layout.Add(new PlacedPart { x = 0, y = topOfMiddle + 1, type = PartType.Nose });

        foreach (PlacedPart tank in save.layout)
        {
            if (!PartCatalog.Get(tank.type).IsTank)
                continue;
            foreach (PlacedPart engine in save.layout)
            {
                if (GameSave.CanPipe(tank.type, engine.type))
                    save.pipes.Add(new Pipe { tankX = tank.x, tankY = tank.y, engineX = engine.x, engineY = engine.y });
            }
        }

        HashSet<Vector2Int> connected = Rocket.ConnectedCells(save.layout);
        save.layout.RemoveAll(p => !connected.Contains(new Vector2Int(p.x, p.y)));
        List<PlacedPart> kept = new List<PlacedPart>();
        foreach (PlacedPart part in save.layout)
        {
            bool overlaps = false;
            foreach (PlacedPart other in kept)
                overlaps |= GameSave.Overlap(part.type, part.x, part.y, other);
            if (!overlaps)
                kept.Add(part);
        }
        save.layout = kept;
        save.CleanPipes();
        game.Rocket.Rebuild(save, false);
        SelectFirstAvailable();
        game.UI.Say("Auto built a rocket with " + save.layout.Count + " parts!", 2.5f);
    }

    // Text under the build bar telling you what to fix
    public string Advice()
    {
        GameSave save = game.Data;
        if (Tool == BuildTool.Pipe)
            return pipeFrom == null ? "PIPE TOOL: click a tank (or engine), then the engine (or tank) to connect. Right click: remove pipes."
                : "Now click the engine to connect it (right click to cancel).";

        if (save.Placed(PartType.Seat) == 0)
            return save.Owned(PartType.Seat) > 0 ? "Put your seat on the grid first." : "Pick up the seat in the yard first.";

        HashSet<Vector2Int> connected = Rocket.ConnectedCells(save.layout);
        foreach (PlacedPart part in save.layout)
        {
            if (!connected.Contains(new Vector2Int(part.x, part.y)))
                return "Red parts don't touch the seat - they will stay behind!";
        }

        if (Rocket.ProblemWith(save) != null)
            return "Add an engine (a cola) touching the seat so it can fly.";

        foreach (PlacedPart part in save.layout)
        {
            PartInfo info = PartCatalog.Get(part.type);
            bool piped = save.pipes.Exists(p => Touches(p, part));
            if (info.IsEngine && info.litres <= 0f && !piped)
                return "Your " + info.name + " has no fuel of its own: pipe a fuel tank to it (Pipe tool, P).";
            if (info.IsTank && !piped)
                return "Your " + info.name + " isn't connected: pipe it to an engine (Pipe tool, P).";
        }

        if (save.Placed(PartType.NitroEngine) > 0 && (save.Placed(PartType.NitroTank) == 0 || save.Placed(PartType.Battery) == 0))
            return "The Nitro Engine needs a Nitrogen Tank AND a Battery on the rocket.";

        if (save.best > 3000f && save.Placed(PartType.OxygenTank) == 0 && save.IsResearched("oxygen"))
            return "No air above 4,000 m! The seat has only " + Mathf.RoundToInt(save.SeatOxygen) + " s of oxygen. Add Oxygen Tanks.";

        int minX = int.MaxValue, maxX = int.MinValue;
        foreach (PlacedPart part in save.layout)
        {
            minX = Mathf.Min(minX, part.x);
            maxX = Mathf.Max(maxX, part.x + PartCatalog.Get(part.type).width - 1);
        }
        if (maxX - minX + 1 >= 5)
            return "Tip: wide rockets have more air drag. Tall and thin flies best!";

        return "Looks good! E when you are done, then F at the pad to fly.  (W/S or mouse wheel: scroll)";
    }
}
