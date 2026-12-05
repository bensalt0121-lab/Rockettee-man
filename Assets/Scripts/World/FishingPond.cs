/*********************************************************************************************
 * COMPONENT OF: Fishing Pond (made by the game on the far left of the yard)
 * REQUIRED DEPENDENCIES: RocketeeGame, YardPlayer, GameSave (money and the fish log), Sfx,
 *                        FloatText, sprites pond, dock, bobber, bang, fish_1 ... fish_5 and
 *                        sounds cast, splash, reel (all have fallbacks if missing)
 * DESCRIPTION: Something to do while the factory and the research are working. Walk onto the
 *              dock and press E to fish:
 *              1. The line is cast and the bobber floats on the water.
 *              2. Wait... when a fish bites, the bobber is pulled under, a "!" pops up and you
 *                 hear a splash. Press SPACE quickly! (Too early and the fish swims away.)
 *              3. The fish flies out of the water and is sold right away.
 *              Rare fish are worth much more. The Better Fishing Rod upgrade (factory) makes fish
 *              bite sooner, gives you more time to press SPACE and brings rare fish more often.
 *              A/D or E stops fishing. Timers in the factory keep going the whole time.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using UnityEngine;
using UnityEngine.InputSystem;

public class FishKind
{
    public string name;
    public string sprite;
    public int price;
    // How often it bites (all chances add up to 100)
    public float chance;
    // Rare fish get more common with a better rod
    public bool rare;
    public Color color;
}

public static class Fishing
{
    public static readonly FishKind[] Kinds =
    {
        new FishKind { name = "Sardine", sprite = "fish_1", price = 2, chance = 50f, color = new Color(0.7f, 0.8f, 0.9f) },
        new FishKind { name = "Cola Carp", sprite = "fish_2", price = 4, chance = 25f, color = new Color(0.6f, 0.3f, 0.15f) },
        new FishKind { name = "Rocket Trout", sprite = "fish_3", price = 9, chance = 15f, color = new Color(0.9f, 0.4f, 0.3f), rare = true },
        new FishKind { name = "Space Eel", sprite = "fish_4", price = 22, chance = 8f, color = new Color(0.5f, 0.3f, 0.9f), rare = true },
        new FishKind { name = "Golden Fizzfish", sprite = "fish_5", price = 80, chance = 2f, color = new Color(1f, 0.85f, 0.2f), rare = true },
    };

    // Seconds until a fish bites (shorter with a better rod)
    public static float BiteWait(int rod) => Random.Range(3.5f, 9f) * (1f - 0.15f * rod);

    // Seconds you have to press SPACE after the bite
    public static float ReactTime(int rod) => 0.75f + 0.2f * rod;

    // A random fish; every rod level makes the rare fish 40% more likely
    public static int Pick(int rod)
    {
        float total = 0f;
        foreach (FishKind kind in Kinds)
            total += Chance(kind, rod);
        float roll = Random.value * total;
        for (int i = 0; i < Kinds.Length; i++)
        {
            roll -= Chance(Kinds[i], rod);
            if (roll <= 0f)
                return i;
        }
        return 0;
    }

    static float Chance(FishKind kind, int rod) => kind.chance * (kind.rare ? 1f + 0.4f * rod : 1f);

    // How many different kinds you have caught
    public static int KindsCaught(GameSave save)
    {
        int count = 0;
        foreach (int caught in save.fishLog)
            if (caught > 0) count++;
        return count;
    }
}

public class FishingPond : Interactable
{
    public const float Scale = 1.5f;

    enum Step { Off, Casting, Waiting, Bite, Catching, Pause }

    // True while the player is fishing (the player can't walk then)
    public static bool Busy { get; private set; }
    public static FishingPond Instance { get; private set; }

    public float Left { get; private set; }
    public float Right { get; private set; }
    public float WaterY { get; private set; }
    // Where the player stands to fish (on the dock)
    public float StandX { get; private set; }

    private Step step = Step.Off;
    private float timer;
    private float stepTime;
    private int startFrame;
    private int stoppedFrame = -1;
    private int fish;
    private Vector2 bobberSpot;
    private Vector2 castFrom;
    private SpriteRenderer bobber;
    private SpriteRenderer rod;
    private SpriteRenderer line;
    private SpriteRenderer bang;
    private SpriteRenderer flyingFish;
    private float rippleTimer;

    public override Vector2 InteractPoint => new Vector2(StandX, WaterY + 1.2f);

    public override string Prompt => "E: Fish in the pond (sell fish for money, the factory keeps working)";

    public static FishingPond Create(float x)
    {
        GameObject go = new GameObject("Fishing Pond");
        go.transform.position = new Vector3(x, YardGround.TopAt(x), 0f);
        FishingPond pond = go.AddComponent<FishingPond>();
        pond.Build();
        return pond;
    }

    void Build()
    {
        Vector2 basePoint = transform.position;

        // The water, sunk into the sand
        Sprite water = SpriteLib.Get("pond", new Color(0.2f, 0.5f, 0.85f), 192, 32);
        Vector2 size = SpriteLib.UnitSize(water) * Scale;
        SpriteRenderer look = SpriteLib.Show(transform, "Water", water, size, 1);
        // The top row of the picture is the water line: 3 pixels under the ground line, so a thin
        // strip of sand shows above the water
        float pixel = Scale / SpriteLib.PixelsPerUnit;
        float waterTop = basePoint.y - 3f * pixel;
        look.transform.position = new Vector3(basePoint.x, waterTop - size.y * 0.5f, 0f);
        Left = basePoint.x - size.x * 0.5f;
        Right = basePoint.x + size.x * 0.5f;
        WaterY = waterTop - pixel;

        // The wooden dock on the right bank: its right post stands on land, its left post in the
        // water. The deck (top row of the picture) is level with the ground you walk on.
        Sprite dockSprite = SpriteLib.Get("dock", new Color(0.55f, 0.38f, 0.2f), 64, 32);
        Vector2 dockSize = SpriteLib.UnitSize(dockSprite) * Scale;
        SpriteRenderer dock = SpriteLib.Show(transform, "Dock", dockSprite, dockSize, 3);
        float dockX = Right - dockSize.x * 0.38f;
        dock.transform.position = new Vector3(dockX, basePoint.y - dockSize.y * 0.5f, 0f);
        // You stand at the end of the dock, over the water
        StandX = dockX - dockSize.x * 0.5f + 0.45f;
        range = 1.6f;

        // You can't walk into the water: a wall at the end of the dock
        GameObject wall = new GameObject("Pond Edge");
        wall.transform.SetParent(transform, false);
        wall.transform.position = new Vector3(StandX - 0.5f, basePoint.y + 5f, 0f);
        wall.AddComponent<BoxCollider2D>().size = new Vector2(0.4f, 14f);

        // Blue light over the water (only while playing)
        if (Application.isPlaying)
            Lighting.AddLight(transform, new Vector2(0f, 0.3f), new Color(0.45f, 0.75f, 1f), size.x * 0.55f, 0.35f);

        bobber = SpriteLib.Show(transform, "Bobber", SpriteLib.Get("bobber", new Color(1f, 0.25f, 0.2f), 8, 8), Vector2.one * 0.36f, 12);
        rod = SpriteLib.Line(null, "Fishing Rod", Vector2.zero, Vector2.right, 0.07f, new Color(0.45f, 0.28f, 0.12f), 11);
        rod.transform.SetParent(transform, true);
        line = SpriteLib.Line(null, "Fishing Line", Vector2.zero, Vector2.right, 0.025f, new Color(1f, 1f, 1f, 0.8f), 11);
        line.transform.SetParent(transform, true);
        bang = SpriteLib.Show(transform, "Bite!", SpriteLib.Get("bang", new Color(1f, 0.85f, 0.2f), 16, 16), Vector2.one * 0.6f, 20);
        flyingFish = SpriteLib.Show(transform, "Fish", SpriteLib.Get("fish_1", Color.gray, 24, 16), new Vector2(0.9f, 0.6f), 13);
        ShowGear(false);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        Instance = this;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (Instance == this)
        {
            Instance = null;
            Busy = false;
        }
    }

    public override void Interact()
    {
        RocketeeGame game = RocketeeGame.Instance;
        // The E that stopped fishing must not start it again in the same frame
        if (game == null || game.Player == null || Busy || Time.frameCount == stoppedFrame)
            return;
        Busy = true;
        startFrame = Time.frameCount;
        YardPlayer player = game.Player;
        player.SnapTo(StandX);
        player.Face(true);
        if (game.Data.fishCaught == 0)
            game.UI.Say("Wait for the bite, then press SPACE fast!", 3f);
        Cast();
    }

    public void StopFishing()
    {
        // A fish that is already flying out of the water is still yours
        RocketeeGame game = RocketeeGame.Instance;
        if (step == Step.Catching && game != null && game.Player != null)
            Sold(game, game.Player);
        Busy = false;
        step = Step.Off;
        stoppedFrame = Time.frameCount;
        ShowGear(false);
    }

    void ShowGear(bool show)
    {
        rod.enabled = show;
        line.enabled = show && step != Step.Pause;
        bobber.enabled = show && step != Step.Pause;
        bang.enabled = false;
        flyingFish.enabled = false;
    }

    Vector2 RodTip(YardPlayer player)
    {
        return (Vector2)player.transform.position + new Vector2(-1.25f, 1.15f);
    }

    void Cast()
    {
        step = Step.Casting;
        timer = stepTime = 0.7f;
        bobberSpot = new Vector2(Random.Range(Left + 1f, StandX - 2.2f), WaterY);
        ShowGear(true);
        Sfx.Play(Sfx.Has("cast") ? "cast" : "whoosh", 0.7f);
    }

    void Update()
    {
        if (!Busy)
            return;
        RocketeeGame game = RocketeeGame.Instance;
        YardPlayer player = game != null ? game.Player : null;
        if (game == null || player == null || game.State != GameState.Yard || player.Hidden)
        {
            StopFishing();
            return;
        }
        if (game.Paused)
            return;

        Keyboard keyboard = Keyboard.current;
        bool fresh = Time.frameCount == startFrame;
        if (keyboard != null && !fresh && step != Step.Catching)
        {
            // A new press of A/D (you may still be holding the key you walked here with)
            bool walk = keyboard.aKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
            if (keyboard.eKey.wasPressedThisFrame || walk)
            {
                StopFishing();
                return;
            }
        }
        bool reel = keyboard != null && !fresh && keyboard.spaceKey.wasPressedThisFrame;
        int rodLevel = game.Data.RodLevel;

        Vector2 tip = RodTip(player);
        Vector2 hand = (Vector2)player.transform.position + new Vector2(-0.2f, 0.25f);
        timer -= Time.deltaTime;
        Vector2 bob = bobberSpot;

        switch (step)
        {
            case Step.Casting:
            {
                // The bobber flies in an arc from the rod to the water
                float t = 1f - Mathf.Clamp01(timer / stepTime);
                bob = Vector2.Lerp(tip, bobberSpot, t) + Vector2.up * Mathf.Sin(t * Mathf.PI) * 1.5f;
                if (timer <= 0f)
                {
                    step = Step.Waiting;
                    timer = Fishing.BiteWait(rodLevel);
                    Sfx.PlayAt(Sfx.Has("splash") ? "splash" : "land", bobberSpot, 0.4f);
                    if (game.Effects != null)
                        game.Effects.Foam(bobberSpot, Vector2.up * 1.5f, 3);
                }
                game.UI.ShowPrompt("Casting...");
                break;
            }
            case Step.Waiting:
                bob += Vector2.up * Mathf.Sin(Time.time * 2.5f) * 0.05f;
                // Little nibbles before the real bite
                if (timer < 1.2f && Mathf.Sin(Time.time * 18f) > 0.85f)
                    bob += Vector2.down * 0.06f;
                if (reel)
                {
                    Missed(game, "Too early! The fish swam away.");
                    break;
                }
                if (timer <= 0f)
                {
                    step = Step.Bite;
                    timer = stepTime = Fishing.ReactTime(rodLevel);
                    fish = Fishing.Pick(rodLevel);
                    Sfx.PlayAt(Sfx.Has("splash") ? "splash" : "hit", bobberSpot, 1f);
                    Sfx.Play("beep", 0.5f);
                    if (game.Effects != null)
                        game.Effects.Foam(bobberSpot, Vector2.up * 2.5f, 6);
                }
                game.UI.ShowPrompt("Waiting for a bite...      A/D or E: stop fishing");
                break;
            case Step.Bite:
                // Pulled under!
                bob += Vector2.down * 0.25f + Vector2.right * Mathf.Sin(Time.time * 30f) * 0.08f;
                bang.enabled = true;
                bang.transform.position = (Vector2)player.transform.position + new Vector2(0f, 1.9f + Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.15f);
                if (reel)
                {
                    Catch(game);
                    break;
                }
                if (timer <= 0f)
                    Missed(game, "It got away... be quicker next time!");
                game.UI.ShowPrompt("<color=#ffd54a>BITE!  PRESS SPACE!</color>");
                break;
            case Step.Catching:
            {
                // The fish flies out of the water to the player
                float t = 1f - Mathf.Clamp01(timer / stepTime);
                Vector2 at = Vector2.Lerp(bobberSpot, hand + Vector2.up * 0.6f, t) + Vector2.up * Mathf.Sin(t * Mathf.PI) * 2.5f;
                flyingFish.transform.position = at;
                flyingFish.transform.rotation = Quaternion.Euler(0f, 0f, t * 720f);
                bob = Vector2.Lerp(bobberSpot, tip, t);
                if (timer <= 0f)
                    Sold(game, player);
                game.UI.ShowPrompt("Reeling in...");
                break;
            }
            case Step.Pause:
                if (timer <= 0f)
                    Cast();
                game.UI.ShowPrompt("A/D or E: stop fishing");
                break;
        }

        // Water rings around the bobber
        rippleTimer -= Time.deltaTime;
        if ((step == Step.Waiting || step == Step.Bite) && rippleTimer <= 0f && game.Effects != null)
        {
            rippleTimer = step == Step.Bite ? 0.12f : 1.2f;
            game.Effects.Burst(bobberSpot + Vector2.up * 0.05f, new Color(0.8f, 0.95f, 1f, 0.7f), step == Step.Bite ? 3 : 1);
        }

        // The rod points up and over the water, with the line going to the bobber
        Vector2 bend = step == Step.Bite || step == Step.Catching ? new Vector2(0.3f, -0.35f) : Vector2.zero;
        PlaceLine(rod, hand, tip + bend, 0.07f);
        bobber.transform.position = bob;
        PlaceLine(line, tip + bend, bob, 0.025f);
        line.enabled = bobber.enabled = step != Step.Pause;
    }

    // A line between two world points (the rod and the line belong to the pond object)
    static void PlaceLine(SpriteRenderer renderer, Vector2 from, Vector2 to, float width)
    {
        SpriteLib.PlaceLine(renderer, from, to, width);
        renderer.transform.position = (from + to) * 0.5f;
    }

    void Catch(RocketeeGame game)
    {
        step = Step.Catching;
        timer = stepTime = 0.8f;
        bang.enabled = false;
        FishKind kind = Fishing.Kinds[fish];
        flyingFish.sprite = SpriteLib.Get(kind.sprite, kind.color, 24, 16);
        SpriteLib.Fit(flyingFish, new Vector2(0.9f, 0.6f) * (fish == 4 ? 1.2f : 1f));
        flyingFish.enabled = true;
        Sfx.Play(Sfx.Has("reel") ? "reel" : "whoosh", 0.8f);
        if (game.Effects != null)
            game.Effects.Foam(bobberSpot, Vector2.up * 4f, 8);
    }

    void Sold(RocketeeGame game, YardPlayer player)
    {
        FishKind kind = Fishing.Kinds[fish];
        GameSave save = game.Data;
        bool firstOfKind = save.fishLog[fish] == 0;
        save.money += kind.price;
        save.fishCaught++;
        save.fishLog[fish]++;
        save.Save();

        Vector2 head = (Vector2)player.transform.position + Vector2.up * 1.6f;
        FloatText.Show(head, kind.name + "  +$" + kind.price, kind.rare ? UIKit.Gold : Color.white, kind.rare ? 0.55f : 0.42f, 1.6f);
        if (game.Effects != null)
            game.Effects.Sparks(head, kind.color, kind.rare ? 16 : 6);
        Sfx.Play(kind.rare ? "win" : Sfx.Has("cash") ? "cash" : "coin", kind.rare ? 0.6f : 0.7f);
        if (firstOfKind)
            game.UI.Say("NEW FISH: " + kind.name + "! (" + Fishing.KindsCaught(save) + " / " + Fishing.Kinds.Length + " kinds caught)", 3f);
        DevLog.Log(DevLog.Yard, "Caught a " + kind.name + " for $" + kind.price);

        step = Step.Pause;
        timer = 0.9f;
        flyingFish.enabled = false;
    }

    void Missed(RocketeeGame game, string message)
    {
        game.UI.Say(message, 1.5f);
        Sfx.Play("error", 0.4f);
        step = Step.Pause;
        timer = 1.1f;
        bang.enabled = false;
    }
}
