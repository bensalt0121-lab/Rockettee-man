/*********************************************************************************************
 * COMPONENT OF: none (helper used by GameUI and MainMenu)
 * REQUIRED DEPENDENCIES: uGUI (Canvas, Image, Text, Button), Input System package,
 *                        optional pixel UI art in Assets/Resources/UI (ui_panel, ui_button,
 *                        ui_button_down, ui_slot, font.ttf)
 * DESCRIPTION: Small helpers that make the on-screen UI from code: a canvas, pixel-art
 *              windows, sunken slots (for meters and lists), chunky buttons that press down
 *              when you click them, text in the pixel font, and the EventSystem that lets you
 *              click the buttons. If the UI pictures are missing, simple pixel ones are drawn
 *              in code so it still looks right.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.1
 * VERSION 1.1: Pixel-art UI style: 9-slice windows, slots and buttons, pixel font.
 *********************************************************************************************/
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class UIKit
{
    public static readonly Color PanelColor = new Color(0.12f, 0.1f, 0.08f, 0.9f);
    public static readonly Color ButtonColor = new Color(0.95f, 0.6f, 0.15f);
    public static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
    public static readonly Color Green = new Color(0.3f, 0.75f, 0.35f);
    public static readonly Color Blue = new Color(0.3f, 0.55f, 0.85f);
    public static readonly Color Red = new Color(0.8f, 0.3f, 0.3f);
    public static readonly Color Grey = new Color(0.5f, 0.5f, 0.56f);

    // Size of one pixel of the UI art on the 1280x720 canvas
    public const float ArtPixel = 2f;
    // Border of the 9-slice pictures, in pixels
    public const int Border = 6;

    private static Font font;
    private static Sprite panelSprite;
    private static Sprite buttonSprite;
    private static Sprite buttonDownSprite;
    private static Sprite slotSprite;

    // The pixel font (Assets/Resources/UI/font.ttf), or Unity's built-in font
    public static Font Font
    {
        get
        {
            if (font == null)
                font = Resources.Load<Font>("UI/font");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    // Text size is multiplied by this: the pixel font (Kenney Pixel) has small letters, so it
    // is drawn about 1.6 times bigger to look the same size as Unity's font
    public static float FontScale => Font != null && Font.name != "LegacyRuntime" ? 1.6f : 1f;

    public static Sprite PanelSprite => panelSprite != null ? panelSprite : panelSprite = LoadSliced("ui_panel", new Color(0.12f, 0.14f, 0.26f), new Color(0.3f, 0.34f, 0.55f), new Color(0.05f, 0.05f, 0.1f), false);
    public static Sprite ButtonSprite => buttonSprite != null ? buttonSprite : buttonSprite = LoadSliced("ui_button", new Color(0.92f, 0.92f, 0.92f), Color.white, new Color(0.62f, 0.62f, 0.66f), true);
    public static Sprite ButtonDownSprite => buttonDownSprite != null ? buttonDownSprite : buttonDownSprite = LoadSliced("ui_button_down", new Color(0.82f, 0.82f, 0.84f), new Color(0.7f, 0.7f, 0.74f), new Color(0.82f, 0.82f, 0.84f), false);
    public static Sprite SlotSprite => slotSprite != null ? slotSprite : slotSprite = LoadSliced("ui_slot", new Color(0.06f, 0.07f, 0.14f), new Color(0.02f, 0.02f, 0.06f), new Color(0.16f, 0.18f, 0.3f), false);

    // A screen-sized canvas that scales with the window
    public static RectTransform MakeCanvas(GameObject owner, int order)
    {
        Canvas canvas = owner.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        canvas.pixelPerfect = false;
        CanvasScaler scaler = owner.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        owner.AddComponent<GraphicRaycaster>();

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            InputSystemUIInputModule module = events.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        return (RectTransform)owner.transform;
    }

    public static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    public static Image Image(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        return image;
    }

    // A plain colored box. Big windows made with UIKit.PanelColor get the pixel window look.
    public static RectTransform Panel(Transform parent, string name, Color color)
    {
        if (color == PanelColor)
            return Window(parent, name);
        return Image(parent, name, color).rectTransform;
    }

    // A pixel-art window (dark blue with a light rim)
    public static RectTransform Window(Transform parent, string name)
    {
        return Sliced(parent, name, PanelSprite, Color.white).rectTransform;
    }

    // A sunken slot: behind meters, list rows, the radar
    public static Image Slot(Transform parent, string name, Color tint)
    {
        return Sliced(parent, name, SlotSprite, tint);
    }

    public static Image Sliced(Transform parent, string name, Sprite sprite, Color color)
    {
        Image image = Image(parent, name, color);
        image.sprite = sprite;
        image.type = UnityEngine.UI.Image.Type.Sliced;
        image.fillCenter = true;
        // Each pixel of the art is ArtPixel units big on the 1280x720 canvas
        image.pixelsPerUnitMultiplier = sprite != null ? 100f / (sprite.pixelsPerUnit * ArtPixel) : 1f;
        return image;
    }

    public static Text Label(Transform parent, string value, int size, TextAnchor anchor, Color color, bool darkEdge = true)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = Font;
        text.text = value;
        text.fontSize = Mathf.RoundToInt(size * FontScale);
        text.alignment = anchor;
        text.color = color;
        text.supportRichText = true;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.lineSpacing = FontScale > 1f ? 1.2f : 1.05f;

        // Dark pixel edge so it is readable on the bright sky
        if (darkEdge)
        {
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.03f, 0.03f, 0.08f, 0.9f);
            outline.effectDistance = new Vector2(ArtPixel, -ArtPixel);
        }
        return text;
    }

    public static Button Button(Transform parent, string label, Color color, System.Action onClick, int fontSize = 18)
    {
        Image image = Sliced(parent, "Button", ButtonSprite, color);
        Button button = image.gameObject.AddComponent<Button>();
        // No keyboard navigation: otherwise the last clicked button stays "selected" and
        // pressing Enter later would click it again
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        // Hover and press are shown by PixelButton (brighter / pushed in); grey when it can't be clicked
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.58f, 0.85f);
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            Sfx.Play("click", 0.5f);
            onClick();
        });

        if (!string.IsNullOrEmpty(label))
        {
            Text text = Label(image.transform, label, fontSize, TextAnchor.MiddleCenter, Color.white);
            Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(4f, 2f), new Vector2(-4f, 0f));
        }

        image.gameObject.AddComponent<PixelButton>().Setup(button, image);
        return button;
    }

    // Changes the text on a button made with Button()
    public static void SetButtonText(Button button, string label)
    {
        Text text = button.GetComponentInChildren<Text>();
        if (text != null)
            text.text = label;
    }

    // A UI picture from Assets/Resources/UI, cut into 9 parts so it can stretch. If it is
    // missing, a simple one is drawn: fill, a light rim on top, a dark rim (or lip) at the bottom.
    static Sprite LoadSliced(string name, Color fill, Color light, Color dark, bool lip)
    {
        Sprite sprite = Resources.Load<Sprite>("UI/" + name);
        Texture2D loaded = sprite != null ? sprite.texture : Resources.Load<Texture2D>("UI/" + name);
        if (loaded != null)
        {
            if (sprite != null && sprite.border != Vector4.zero)
                return sprite;
            // Imported without a border: cut it here
            Rect rect = sprite != null ? sprite.rect : new Rect(0, 0, loaded.width, loaded.height);
            return Sprite.Create(loaded, rect, new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect, Vector4.one * Border);
        }
        return DrawSliced(fill, light, dark, lip);
    }

    static Sprite DrawSliced(Color fill, Color light, Color dark, bool lip)
    {
        const int size = Border * 3;
        Color outline = new Color(0.03f, 0.03f, 0.07f);
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int fromEdge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                bool corner = (x == 0 || x == size - 1) && (y == 0 || y == size - 1);
                Color color = fill;
                if (corner)
                    color = Color.clear;
                else if (fromEdge == 0)
                    color = outline;
                else if (y == size - 2 || (x == 1 && y > 1))
                    color = light;
                else if (y == 1 || (lip && y == 2) || x == size - 2)
                    color = dark;
                texture.SetPixel(x, y, color);
            }
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect, Vector4.one * Border);
    }
}
