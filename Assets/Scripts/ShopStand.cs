/*********************************************************************************************
 * COMPONENT OF: Shop (made by the game, or by Tools > Rocketee Man > Build Everything)
 * REQUIRED DEPENDENCIES: RocketeeGame, sprite "shop"
 * DESCRIPTION: The market stall in the yard, right next to the launch pad. Press E next to it
 *              (or Tab anywhere in the yard) to buy parts and upgrades. It always stands
 *              exactly on the ground with a little shadow under it.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.2
 * VERSION 1.1: 1.5 times bigger.
 * VERSION 1.2: Stands exactly on the ground (the bottom of the picture, not its middle), with
 *              a shadow, so it never looks like it floats.
 *********************************************************************************************/
using UnityEngine;

public class ShopStand : Interactable
{
    // How much bigger than the 64x64 pixel picture (1 = 2x2 units)
    public const float Scale = 1.5f;

    public override Vector2 InteractPoint => (Vector2)transform.position + Vector2.up * 0.8f;

    public override string Prompt => "E: Open the shop   (or Tab anywhere)";

    public override void Interact()
    {
        if (RocketeeGame.Instance != null)
            RocketeeGame.Instance.OpenShop();
    }

    // Makes a shop standing on the ground at x
    public static ShopStand Create(float x)
    {
        GameObject go = new GameObject("Shop");
        go.transform.position = new Vector3(x, YardGround.TopAt(x), 0f);
        ShopStand shop = go.AddComponent<ShopStand>();
        shop.FixSize();
        return shop;
    }

    // Makes the picture the right size and puts its lowest pixels on the ground
    public void FixSize()
    {
        Sprite sprite = SpriteLib.Get("shop", new Color(0.9f, 0.55f, 0.2f), 64, 64);
        Vector2 size = SpriteLib.UnitSize(sprite) * Scale;

        Transform lookTransform = transform.Find("Look");
        SpriteRenderer look = lookTransform != null ? lookTransform.GetComponent<SpriteRenderer>() : null;
        if (look == null)
            look = SpriteLib.Show(transform, "Look", sprite, size, 1);
        look.sprite = sprite;
        SpriteLib.Fit(look, size);

        // Empty rows at the bottom of the picture would make it hover, so they go into the
        // ground, plus one more pixel so the posts stand in the sand
        float pixel = Scale / SpriteLib.PixelsPerUnit;
        float sink = (EmptyRowsAtBottom(sprite) + 1) * pixel;
        look.transform.localPosition = new Vector3(0f, size.y * 0.5f - sink, 0f);

        // The shadow picture is made in code, so it is made again every time (a saved scene
        // can't keep pictures made in code)
        Transform shadowTransform = transform.Find("Shadow");
        SpriteRenderer shadow = shadowTransform != null ? shadowTransform.GetComponent<SpriteRenderer>() : null;
        if (shadow == null)
            shadow = SpriteLib.Show(transform, "Shadow", null, Vector2.one, 0);
        shadow.sprite = SpriteLib.Circle(32, new Color(0f, 0f, 0f, 0.28f));
        // On top of the ground, under the shop
        shadow.sortingOrder = 1;
        look.sortingOrder = 2;
        SpriteLib.Fit(shadow, new Vector2(size.x * 1.05f, 0.4f));
        shadow.transform.localPosition = new Vector3(0f, 0.02f, 0f);

        range = 2.4f;
    }

    // How many rows at the bottom of the sprite have no visible pixels (1 if the picture
    // can't be read, like the old shop picture)
    static int EmptyRowsAtBottom(Sprite sprite)
    {
        Texture2D texture = sprite.texture;
        if (texture == null || !texture.isReadable)
            return 1;

        Rect rect = sprite.textureRect;
        for (int row = 0; row < (int)rect.height; row++)
        {
            for (int x = 0; x < (int)rect.width; x++)
            {
                if (texture.GetPixel((int)rect.x + x, (int)rect.y + row).a > 0.5f)
                    return row;
            }
        }
        return 0;
    }
}
