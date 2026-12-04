/*********************************************************************************************
 * COMPONENT OF: none (part of GameUI)
 * REQUIRED DEPENDENCIES: RocketeeGame, MeteorField, World, UIKit
 * DESCRIPTION: The space map (M). A map of the whole trip, from the ground to the Sun, that you
 *              can explore: mouse wheel zooms, dragging moves it, C centers it on the rocket.
 *              It shows the air layers, space, Mars and the Sun, your best height, your rocket
 *              with an arrow for the direction it is flying, the path of this flight, and the
 *              meteor clusters your radar has already seen.
 *              MiniY() is the scale of the small map on the right side of the flight screen.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MapView
{
    private readonly RocketeeGame game;
    private readonly GameObject panel;
    private readonly RectTransform area;
    private readonly Text infoText;
    private readonly List<(Image band, float low, float high)> bands = new List<(Image, float, float)>();
    private readonly List<(RectTransform mark, Text label, float height)> markers = new List<(RectTransform, Text, float)>();
    private readonly RectTransform rocketMark;
    private readonly RectTransform arrow;
    private readonly RectTransform bestLine;
    private readonly RectTransform marsMark;
    private readonly RectTransform sunMark;
    private readonly List<Image> dots = new List<Image>();
    private readonly List<Image> trail = new List<Image>();
    private readonly List<Vector2> path = new List<Vector2>();
    private readonly Sprite dotSprite;
    private float pathTimer;

    // What part of the world the map shows (meters): middle and height of the view
    private Vector2 center;
    private float span = 4000f;
    private bool dragging;
    private Vector2 lastMouse;

    public bool Visible => panel.activeSelf;

    // The small map's scale: 0-10 km uses the lower 45%, 10-20 km the next 20%, 20-100 km the rest
    public static float MiniY(float height)
    {
        if (height <= World.SpaceHeight)
            return Mathf.Clamp01(height / World.SpaceHeight) * 0.45f;
        if (height <= World.MarsHeight)
            return 0.45f + (height - World.SpaceHeight) / (World.MarsHeight - World.SpaceHeight) * 0.2f;
        return Mathf.Clamp01(0.65f + (height - World.MarsHeight) / (World.SunHeight - World.MarsHeight) * 0.35f);
    }

    public MapView(RocketeeGame game, RectTransform root)
    {
        this.game = game;
        dotSprite = SpriteLib.Circle(16, Color.white);
        RectTransform window = UIKit.Window(root, "Map");
        UIKit.Place(window, Vector2.zero, Vector2.one, new Vector2(40f, 50f), new Vector2(-40f, -40f));
        panel = window.gameObject;

        Text title = UIKit.Label(window, "SPACE MAP", 28, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(24f, -54f), new Vector2(0f, -10f));

        Image back = UIKit.Slot(window, "Area", Color.white);
        UIKit.Place(back.rectTransform, Vector2.zero, Vector2.one, new Vector2(20f, 20f), new Vector2(-320f, -60f));
        back.gameObject.AddComponent<RectMask2D>();
        back.raycastTarget = true;
        area = back.rectTransform;

        // Air, upper air, thin air, space bands
        AddBand(-2000f, 0f, new Color(0.45f, 0.3f, 0.1f));
        float[] edges = { 0f, 1500f, 4000f, 10000f, 20000f, 60000f, 100000f, 120000f };
        for (int i = 0; i < edges.Length - 1; i++)
        {
            World.SkyColors((edges[i] + edges[i + 1]) * 0.5f, out Color bottom, out Color top);
            AddBand(edges[i], edges[i + 1], Color.Lerp(bottom, top, 0.5f));
        }

        AddMarker(0f, "Ground (the yard)", new Color(1f, 0.85f, 0.5f));
        AddMarker(World.OxygenHeight, "4 km: no more air (oxygen!)", new Color(0.5f, 0.85f, 1f));
        AddMarker(World.SpaceHeight, "10 km: SPACE (meteors)", Color.white);
        AddMarker(World.MarsHeight, "20 km: MARS", new Color(1f, 0.5f, 0.35f));
        AddMarker(World.HeatHeight, "60 km: it gets hot", new Color(1f, 0.7f, 0.3f));
        AddMarker(World.SunHeight, "100 km: THE SUN", UIKit.Gold);

        Image mars = UIKit.Image(area, "Mars", Color.white);
        mars.sprite = SpriteLib.Get("mars", Color.red, 256, 256);
        marsMark = mars.rectTransform;
        Image sun = UIKit.Image(area, "Sun", Color.white);
        sun.sprite = SpriteLib.Get("sun_big", Color.yellow, 256, 256);
        sunMark = sun.rectTransform;

        bestLine = UIKit.Image(area, "Best", new Color(1f, 0.85f, 0.3f, 0.8f)).rectTransform;
        Image rocketImage = UIKit.IconImage(area, "rocket", SpriteLib.Get("seat", Color.white));
        rocketMark = rocketImage.rectTransform;
        rocketMark.sizeDelta = new Vector2(26f, 26f);
        Image arrowImage = UIKit.IconImage(area, "next", dotSprite);
        arrow = arrowImage.rectTransform;
        arrow.sizeDelta = new Vector2(30f, 30f);
        arrowImage.color = new Color(0.5f, 1f, 0.6f);

        Image infoBack = UIKit.Slot(window, "Info", Color.white);
        UIKit.Place(infoBack.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-306f, 20f), new Vector2(-20f, -60f));
        infoText = UIKit.Label(infoBack.transform, "", 16, TextAnchor.UpperLeft, Color.white);
        UIKit.Fill(infoText.rectTransform, 14f);

        Button close = UIKit.Button(window, "Close (M)", UIKit.ButtonColor, () => Show(false), 16);
        UIKit.Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-170f, -52f), new Vector2(-20f, -12f));
        panel.SetActive(false);
    }

    void AddBand(float low, float high, Color color)
    {
        Image band = UIKit.Image(area, "Band", color);
        bands.Add((band, low, high));
    }

    void AddMarker(float height, string label, Color color)
    {
        RectTransform line = UIKit.Image(area, "Marker", new Color(color.r, color.g, color.b, 0.7f)).rectTransform;
        Text text = UIKit.Label(area, label, 14, TextAnchor.LowerLeft, color);
        markers.Add((line, text, height));
    }

    public void Show(bool show)
    {
        if (show)
        {
            Vector2 rocket = RocketSpot();
            span = Mathf.Clamp(Mathf.Max(rocket.y, game.Data.best) * 2.2f, 1500f, 125000f);
            center = new Vector2(rocket.x, Mathf.Max(rocket.y, span * 0.4f));
        }
        panel.SetActive(show);
    }

    // The rocket in map units: x = sideways from the pad, y = height (meters)
    Vector2 RocketSpot()
    {
        Rocket rocket = game.Rocket;
        if (rocket == null)
            return Vector2.zero;
        return new Vector2(rocket.transform.position.x - game.Pad.transform.position.x, rocket.Height);
    }

    // Map units to a 0..1 spot on the map area
    Vector2 ToArea(Vector2 spot)
    {
        Rect rect = area.rect;
        float aspect = rect.width / Mathf.Max(1f, rect.height);
        return new Vector2(0.5f + (spot.x - center.x) / (span * aspect), 0.5f + (spot.y - center.y) / span);
    }

    public void Update()
    {
        RecordPath();
        if (!panel.activeSelf)
            return;

        HandleMouse();

        foreach (var band in bands)
        {
            float low = ToArea(new Vector2(0f, band.low)).y;
            float high = ToArea(new Vector2(0f, band.high)).y;
            band.band.rectTransform.anchorMin = new Vector2(0f, low);
            band.band.rectTransform.anchorMax = new Vector2(1f, high);
            band.band.rectTransform.offsetMin = band.band.rectTransform.offsetMax = Vector2.zero;
        }
        foreach (var marker in markers)
        {
            float y = ToArea(new Vector2(0f, marker.height)).y;
            bool shown = y > -0.05f && y < 1.05f;
            marker.mark.gameObject.SetActive(shown);
            marker.label.gameObject.SetActive(shown);
            marker.mark.anchorMin = new Vector2(0f, y);
            marker.mark.anchorMax = new Vector2(1f, y);
            marker.mark.offsetMin = new Vector2(0f, -1f);
            marker.mark.offsetMax = new Vector2(0f, 1f);
            UIKit.Place(marker.label.rectTransform, new Vector2(0f, y), new Vector2(1f, y), new Vector2(8f, 2f), new Vector2(-8f, 22f));
        }

        Rect rect = area.rect;
        float pixelsPerMeter = rect.height / span;
        PlaceIcon(marsMark, new Vector2(75f, World.MarsHeight), Mathf.Max(18f, 60f * pixelsPerMeter));
        PlaceIcon(sunMark, new Vector2(0f, World.SunHeight + 60f), Mathf.Max(40f, 90f * pixelsPerMeter));

        float best = ToArea(new Vector2(0f, game.Data.best)).y;
        bestLine.anchorMin = new Vector2(0f, best);
        bestLine.anchorMax = new Vector2(1f, best);
        bestLine.offsetMin = new Vector2(0f, -1f);
        bestLine.offsetMax = new Vector2(0f, 1f);

        Vector2 rocketSpot = RocketSpot();
        Vector2 at = ToArea(rocketSpot);
        rocketMark.anchorMin = rocketMark.anchorMax = at;
        Vector2 velocity = game.Rocket != null ? game.Rocket.Body.linearVelocity : Vector2.zero;
        float angle = velocity.sqrMagnitude > 1f ? Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg : 90f;
        arrow.anchorMin = arrow.anchorMax = at + (Vector2)(Quaternion.Euler(0f, 0f, angle) * Vector2.right) * (28f / Mathf.Max(1f, rect.width));
        arrow.localEulerAngles = new Vector3(0f, 0f, angle);
        arrow.gameObject.SetActive(velocity.sqrMagnitude > 1f);

        DrawPath();
        DrawMeteors();

        float height = rocketSpot.y;
        infoText.text =
            "<b>Height:</b> " + World.Meters(height) + "\n" +
            "<b>Speed:</b> " + Mathf.RoundToInt(velocity.magnitude) + " m/s\n" +
            "<b>Flying:</b> " + Direction(angle, velocity.magnitude) + "\n" +
            "<b>Sideways:</b> " + Mathf.RoundToInt(rocketSpot.x) + " m from the pad\n" +
            "<b>Zone:</b> " + World.ZoneName(height) + "\n\n" +
            "<b>Best:</b> " + World.Meters(game.Data.best) + "\n" +
            "<b>To the Sun:</b> " + Mathf.FloorToInt(Mathf.Clamp01(game.Data.best / World.SunHeight) * 100f) + "% done\n\n" +
            "<color=#c8d0ff>Mouse wheel: zoom\nDrag: move the map\nC: back to the rocket\nM or Esc: close\n\nRed dots: meteors your radar has seen</color>";
    }

    static string Direction(float angle, float speed)
    {
        if (speed < 1f)
            return "standing still";
        if (angle > 60f && angle < 120f) return "up";
        if (angle >= 120f && angle < 160f) return "up and left";
        if (angle > 20f && angle <= 60f) return "up and right";
        if (angle < -20f && angle > -160f) return "DOWN (falling)";
        return angle >= 160f || angle <= -160f ? "left" : "right";
    }

    void PlaceIcon(RectTransform icon, Vector2 spot, float size)
    {
        Vector2 at = ToArea(spot);
        icon.anchorMin = icon.anchorMax = at;
        icon.sizeDelta = new Vector2(size, size);
    }

    void HandleMouse()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.cKey.wasPressedThisFrame)
            center = RocketSpot();
        if (mouse == null)
            return;

        Vector2 position = mouse.position.ReadValue();
        bool over = RectTransformUtility.RectangleContainsScreenPoint(area, position, null);
        float wheel = mouse.scroll.ReadValue().y;
        if (over && Mathf.Abs(wheel) > 0.01f)
            span = Mathf.Clamp(span * (wheel > 0f ? 0.8f : 1.25f), 300f, 130000f);

        if (mouse.leftButton.wasPressedThisFrame && over)
        {
            dragging = true;
            lastMouse = position;
        }
        if (!mouse.leftButton.isPressed)
            dragging = false;
        if (dragging)
        {
            Vector2 moved = position - lastMouse;
            lastMouse = position;
            Rect rect = area.rect;
            float scale = area.lossyScale.y;
            float metersPerPixel = span / Mathf.Max(1f, rect.height * scale);
            center -= moved * metersPerPixel;
        }
    }

    // The path of this flight, a dot every half second
    void RecordPath()
    {
        if (game.State != GameState.Flight || game.Demo)
        {
            if (game.State == GameState.Yard)
                path.Clear();
            return;
        }
        pathTimer -= Time.deltaTime;
        if (pathTimer > 0f)
            return;
        pathTimer = 0.5f;
        path.Add(RocketSpot());
        if (path.Count > 600)
            path.RemoveAt(0);
    }

    void DrawPath()
    {
        int used = 0;
        foreach (Vector2 spot in path)
        {
            Vector2 at = ToArea(spot);
            if (at.x < 0f || at.x > 1f || at.y < 0f || at.y > 1f)
                continue;
            Image dot = Dot(trail, used++);
            dot.color = new Color(1f, 1f, 1f, 0.5f);
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = at;
            dot.rectTransform.sizeDelta = new Vector2(4f, 4f);
        }
        for (int i = used; i < trail.Count; i++)
            trail[i].enabled = false;
    }

    // The meteors in the parts of space your radar has seen
    void DrawMeteors()
    {
        int used = 0;
        MeteorField field = game.Field;
        if (field != null)
        {
            float padX = game.Pad.transform.position.x;
            foreach (Vector2Int key in field.Seen)
            {
                Vector2 chunk = new Vector2(key.x * MeteorField.ChunkSize - padX, key.y * MeteorField.ChunkSize);
                Vector2 low = ToArea(chunk);
                Vector2 high = ToArea(chunk + Vector2.one * MeteorField.ChunkSize);
                if (high.x < 0f || low.x > 1f || high.y < 0f || low.y > 1f)
                    continue;
                foreach (SpaceRock rock in field.RocksIn(key))
                {
                    if (rock.gone || used > 900)
                        continue;
                    Vector2 world = rock.PositionAt(field.Clock);
                    Vector2 at = ToArea(new Vector2(world.x - padX, world.y - field.GroundY));
                    Image dot = Dot(dots, used++);
                    dot.color = new Color(1f, 0.45f, 0.35f, 0.9f);
                    dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = at;
                    float size = Mathf.Clamp(rock.size * area.rect.height / span * 1.5f, 3f, 14f);
                    dot.rectTransform.sizeDelta = new Vector2(size, size);
                }
            }
        }
        for (int i = used; i < dots.Count; i++)
            dots[i].enabled = false;
    }

    Image Dot(List<Image> pool, int index)
    {
        while (pool.Count <= index)
        {
            Image dot = UIKit.Image(area, "Dot", Color.white);
            dot.sprite = dotSprite;
            pool.Add(dot);
        }
        // Keep the rocket and arrow on top
        rocketMark.SetAsLastSibling();
        arrow.SetAsLastSibling();
        Image image = pool[index];
        image.enabled = true;
        return image;
    }
}
