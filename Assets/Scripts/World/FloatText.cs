/*********************************************************************************************
 * COMPONENT OF: a short-lived text in the world (made by FloatText.Show)
 * REQUIRED DEPENDENCIES: UIKit (the font)
 * DESCRIPTION: A little text that floats up and fades out, for example "+$8" over a fish you
 *              caught or "x3 COMBO" next to a coin. It is not on the screen canvas, so it stays
 *              where the thing happened in the world.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using UnityEngine;

public class FloatText : MonoBehaviour
{
    private TextMesh text;
    private Color color;
    private float life;
    private float maxLife;
    private float rise;

    // size = how tall the letters are (units)
    public static FloatText Show(Vector2 position, string message, Color color, float size = 0.5f, float seconds = 1.2f)
    {
        GameObject go = new GameObject("Float Text");
        go.transform.position = new Vector3(position.x, position.y, -1f);
        TextMesh mesh = go.AddComponent<TextMesh>();
        mesh.font = UIKit.BodyFont;
        mesh.text = message;
        mesh.fontSize = 64;
        // fontSize 64 with characterSize 0.1 is about 0.6 units tall
        mesh.characterSize = size / 6.4f;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.fontStyle = FontStyle.Bold;
        mesh.color = color;
        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = mesh.font.material;
        renderer.sortingOrder = 50;

        FloatText floater = go.AddComponent<FloatText>();
        floater.text = mesh;
        floater.color = color;
        floater.life = floater.maxLife = Mathf.Max(0.2f, seconds);
        floater.rise = size * 2f;
        return floater;
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        transform.position += Vector3.up * rise * Time.deltaTime;
        float alpha = Mathf.Clamp01(life / (maxLife * 0.4f));
        text.color = new Color(color.r, color.g, color.b, color.a * alpha);
    }
}
