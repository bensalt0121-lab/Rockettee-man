/*********************************************************************************************
 * COMPONENT OF: Factory (made by the game, or by Tools > Rocketee Man > Build Everything)
 * REQUIRED DEPENDENCIES: RocketeeGame, Conveyor, Lighting, sprite "factory" ("shop" if missing)
 * DESCRIPTION: The rocket parts factory in the yard (it used to be the shop stall). Press E
 *              next to it (or Tab anywhere) to order parts and upgrades and to do research.
 *              The factory makes one order at a time; finished parts come out on the conveyor
 *              belt on its right side. It stands exactly on the ground, its windows glow and its
 *              chimney smokes while it works.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: Factory with a conveyor instead of the shop stall.
 *********************************************************************************************/
using UnityEngine;

public class Factory : Interactable
{
    public const float Scale = 1.5f;

    public Conveyor Belt { get; private set; }
    public Vector2 Size { get; private set; }

    private float smokeTimer;
    private bool lightsAdded;

    public override Vector2 InteractPoint => (Vector2)transform.position + Vector2.up * 0.8f;

    public override string Prompt => "E: Factory (order parts, upgrades, research)      Tab: open it from anywhere";

    public override void Interact()
    {
        if (RocketeeGame.Instance != null)
            RocketeeGame.Instance.OpenFactory();
    }

    public static Factory Create(float x)
    {
        GameObject go = new GameObject("Factory");
        go.transform.position = new Vector3(x, YardGround.TopAt(x), 0f);
        Factory factory = go.AddComponent<Factory>();
        factory.FixSize();
        return factory;
    }

    // Makes the picture, shadow, window lights and conveyor (also fixes old shops)
    public void FixSize()
    {
        Sprite sprite = SpriteLib.Has("factory") ? SpriteLib.Get("factory", new Color(0.6f, 0.4f, 0.3f), 128, 96) : SpriteLib.Get("shop", new Color(0.9f, 0.55f, 0.2f), 64, 64);
        Size = SpriteLib.UnitSize(sprite) * Scale;

        Transform lookTransform = transform.Find("Look");
        SpriteRenderer look = lookTransform != null ? lookTransform.GetComponent<SpriteRenderer>() : null;
        if (look == null)
            look = SpriteLib.Show(transform, "Look", sprite, Size, 2);
        look.sprite = sprite;
        look.sortingOrder = 2;
        SpriteLib.Fit(look, Size);
        // One pixel into the ground so it stands in the sand
        look.transform.localPosition = new Vector3(0f, Size.y * 0.5f - Scale / SpriteLib.PixelsPerUnit, 0f);

        Transform shadowTransform = transform.Find("Shadow");
        SpriteRenderer shadow = shadowTransform != null ? shadowTransform.GetComponent<SpriteRenderer>() : null;
        if (shadow == null)
            shadow = SpriteLib.Show(transform, "Shadow", null, Vector2.one, 1);
        shadow.sprite = SpriteLib.Circle(32, new Color(0f, 0f, 0f, 0.3f));
        shadow.sortingOrder = 1;
        SpriteLib.Fit(shadow, new Vector2(Size.x * 1.08f, 0.45f));
        shadow.transform.localPosition = new Vector3(0f, 0.02f, 0f);

        range = Mathf.Max(2.4f, Size.x * 0.6f);

        Transform belt = transform.Find("Conveyor");
        Belt = belt != null ? belt.GetComponent<Conveyor>() : null;
        if (Belt == null)
        {
            GameObject go = new GameObject("Conveyor");
            go.transform.SetParent(transform, false);
            Belt = go.AddComponent<Conveyor>();
        }
        Belt.Build(this);

        // Warm light from the windows (only while playing, once)
        if (Application.isPlaying && !lightsAdded)
        {
            lightsAdded = true;
            Lighting.AddLight(transform, new Vector2(-Size.x * 0.2f, Size.y * 0.45f), new Color(1f, 0.75f, 0.4f), Size.x * 0.9f, 0.9f);
            Lighting.AddLight(transform, new Vector2(Size.x * 0.25f, Size.y * 0.45f), new Color(1f, 0.75f, 0.4f), Size.x * 0.7f, 0.7f);
        }
    }

    void Update()
    {
        RocketeeGame game = RocketeeGame.Instance;
        if (game == null || game.Data.orders.Count == 0 || game.Effects == null)
            return;

        // The chimney smokes while it is making something
        smokeTimer -= Time.deltaTime;
        if (smokeTimer <= 0f)
        {
            smokeTimer = 0.35f;
            Vector2 chimney = (Vector2)transform.position + new Vector2(-Size.x * 0.3f, Size.y + 0.2f);
            game.Effects.Steam(chimney, new Vector2(0.4f, 1.2f), 1);
        }
    }
}
