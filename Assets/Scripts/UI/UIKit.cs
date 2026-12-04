/*********************************************************************************************
 * COMPONENT OF: none (helper used by all the UI scripts)
 * REQUIRED DEPENDENCIES: uGUI (Canvas, Image, Text, Button), Input System package,
 *                        cartoon UI art in Assets/Resources/UI (ui_panel, ui_button,
 *                        ui_button_down, ui_slot, ui_bar, font.ttf, Icons/...)
 * DESCRIPTION: Small helpers that make the on-screen UI from code in a smooth cartoon style:
 *              rounded windows, sunken slots (meters, lists), glossy buttons that press down,
 *              progress bars, icons and text with a soft shadow. If the UI pictures are
 *              missing, smooth rounded ones are drawn in code so it still looks right.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: Cartoon style (smooth, not pixel), icons, progress bars, toggles, a plain
 *              font for small text.
 *********************************************************************************************/
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class UIKit
{
    public static readonly Color PanelColor = new Color(0.12f, 0.1f, 0.08f, 0.9f);
    public static readonly Color ButtonColor = new Color(1f, 0.62f, 0.2f);
    public static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
    public static readonly Color Green = new Color(0.35f, 0.8f, 0.4f);
    public static readonly Color Blue = new Color(0.35f, 0.6f, 0.95f);
    public static readonly Color Red = new Color(0.9f, 0.35f, 0.35f);
    public static readonly Color Purple = new Color(0.6f, 0.4f, 0.9f);
    public static readonly Color Grey = new Color(0.55f, 0.57f, 0.65f);
    public static readonly Color TextDim = new Color(0.78f, 0.82f, 1f);

    private static Font font;
    private static Font bodyFont;
    private static Sprite panelSprite, buttonSprite, buttonDownSprite, slotSprite, barSprite;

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

    // Small text (descriptions, hints) uses a plain font: the cartoon font is ALL CAPS
    public static Font BodyFont
    {
        get
        {
            if (bodyFont == null)
                bodyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return bodyFont;
        }
    }

    public static Sprite PanelSprite => panelSprite != null ? panelSprite : panelSprite = Load("ui_panel", new Color(0.13f, 0.16f, 0.32f), new Color(0.22f, 0.26f, 0.48f), 22f);
    public static Sprite ButtonSprite => buttonSprite != null ? buttonSprite : buttonSprite = Load("ui_button", new Color(0.88f, 0.88f, 0.9f), Color.white, 20f);
    public static Sprite ButtonDownSprite => buttonDownSprite != null ? buttonDownSprite : buttonDownSprite = Load("ui_button_down", new Color(0.75f, 0.75f, 0.78f), new Color(0.85f, 0.85f, 0.88f), 20f);
    public static Sprite SlotSprite => slotSprite != null ? slotSprite : slotSprite = Load("ui_slot", new Color(0.05f, 0.06f, 0.14f, 0.92f), new Color(0.08f, 0.09f, 0.2f, 0.92f), 16f);
    public static Sprite BarSprite => barSprite != null ? barSprite : barSprite = Load("ui_bar", new Color(0.85f, 0.85f, 0.85f), Color.white, 30f);

    public static Sprite Icon(string name)
    {
        return Resources.Load<Sprite>("UI/Icons/" + name);
    }

    public static RectTransform MakeCanvas(GameObject owner, int order)
    {
        Canvas canvas = owner.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        CanvasScaler scaler = owner.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        owner.AddComponent<GraphicRaycaster>();

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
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

    // Fills the parent, minus a margin
    public static void Fill(RectTransform rect, float margin = 0f)
    {
        Place(rect, Vector2.zero, Vector2.one, new Vector2(margin, margin), new Vector2(-margin, -margin));
    }

    public static Image Image(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static RectTransform Panel(Transform parent, string name, Color color)
    {
        if (color == PanelColor)
            return Window(parent, name);
        return Image(parent, name, color).rectTransform;
    }

    // A rounded window that blocks clicks to the game behind it
    public static RectTransform Window(Transform parent, string name)
    {
        Image image = Sliced(parent, name, PanelSprite, Color.white, 22f);
        image.raycastTarget = true;
        return image.rectTransform;
    }

    public static Image Slot(Transform parent, string name, Color tint, float border = 14f)
    {
        return Sliced(parent, name, SlotSprite, tint, border);
    }

    // A 9-slice picture; border = how big the rounded corners are on the screen
    public static Image Sliced(Transform parent, string name, Sprite sprite, Color color, float border)
    {
        Image image = Image(parent, name, color);
        image.sprite = sprite;
        image.type = UnityEngine.UI.Image.Type.Sliced;
        float spriteBorder = sprite != null && sprite.border.x > 0f ? sprite.border.x : 32f;
        float pixelsPerUnit = sprite != null ? sprite.pixelsPerUnit : 100f;
        image.pixelsPerUnitMultiplier = spriteBorder / border * (100f / pixelsPerUnit);
        return image;
    }

    // A progress bar: returns the fill (set fill.fillAmount 0..1)
    public static Image Bar(Transform parent, string name, Color color, out Image back)
    {
        back = Slot(parent, name, Color.white, 10f);
        Image fill = Sliced(back.transform, "Fill", BarSprite, color, 9f);
        Fill(fill.rectTransform, 3f);
        fill.type = UnityEngine.UI.Image.Type.Filled;
        fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        fill.fillAmount = 1f;
        return fill;
    }

    public static Text Label(Transform parent, string value, int size, TextAnchor anchor, Color color, bool shadow = true)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        // Big text (titles, buttons) in the cartoon font, small text easy to read
        text.font = size >= 18 ? Font : BodyFont;
        text.text = value;
        text.fontSize = size;
        text.alignment = anchor;
        text.color = color;
        text.supportRichText = true;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.lineSpacing = 1.05f;
        if (shadow)
        {
            Shadow soft = go.AddComponent<Shadow>();
            soft.effectColor = new Color(0f, 0f, 0.05f, 0.6f);
            soft.effectDistance = new Vector2(1.5f, -2f);
        }
        return text;
    }

    // A small picture from the icons (or a sprite); returns null if there is none
    public static Image IconImage(Transform parent, string iconName, Sprite fallback = null)
    {
        Sprite sprite = Icon(iconName);
        if (sprite == null)
            sprite = fallback;
        if (sprite == null)
            return null;
        Image image = Image(parent, "Icon " + iconName, Color.white);
        image.sprite = sprite;
        image.preserveAspect = true;
        return image;
    }

    public static Button Button(Transform parent, string label, Color color, System.Action onClick, int fontSize = 18)
    {
        Image image = Sliced(parent, "Button", ButtonSprite, color, 16f);
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        // No keyboard navigation: the last clicked button never stays "selected"
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.6f, 0.6f, 0.65f, 0.75f);
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            Sfx.Play("click", 0.6f);
            onClick();
        });

        // Always a text (even empty), so SetButtonText can change it later
        Text text = Label(image.transform, label ?? "", fontSize, TextAnchor.MiddleCenter, Color.white);
        Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 3f), new Vector2(-6f, 0f));
        image.gameObject.AddComponent<UIButtonFx>().Setup(button, image);
        return button;
    }

    // A button with an icon on the left
    public static Button IconButton(Transform parent, string iconName, string label, Color color, System.Action onClick, int fontSize = 18)
    {
        Button button = Button(parent, label, color, onClick, fontSize);
        Image icon = IconImage(button.transform, iconName);
        if (icon != null && string.IsNullOrEmpty(label))
        {
            // Only an icon: in the middle of the button
            Fill(icon.rectTransform, 5f);
        }
        else if (icon != null)
        {
            Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, -14f), new Vector2(36f, 14f));
            Text text = button.GetComponentInChildren<Text>();
            if (text != null)
                text.rectTransform.offsetMin = new Vector2(string.IsNullOrEmpty(label) ? 6f : 38f, 3f);
        }
        return button;
    }

    public static void SetButtonText(Button button, string label)
    {
        Text text = button.GetComponentInChildren<Text>();
        if (text != null)
            text.text = label;
    }

    // A UI picture from Assets/Resources/UI cut into 9 parts, or a smooth rounded one drawn here
    static Sprite Load(string name, Color bottom, Color top, float radius)
    {
        Sprite sprite = Resources.Load<Sprite>("UI/" + name);
        if (sprite != null)
        {
            if (sprite.border != Vector4.zero)
                return sprite;
            return Sprite.Create(sprite.texture, sprite.rect, new Vector2(0.5f, 0.5f), sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.one * 32f);
        }
        return DrawRounded(bottom, top, radius);
    }

    // 96x96 rounded box with smooth edges, a top-to-bottom gradient and a light rim
    static Sprite DrawRounded(Color bottom, Color top, float radius)
    {
        const int size = 96;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color rim = Color.Lerp(top, Color.white, 0.35f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Distance outside the rounded rectangle (negative = inside)
                float dx = Mathf.Max(radius - (x + 0.5f), (x + 0.5f) - (size - radius), 0f);
                float dy = Mathf.Max(radius - (y + 0.5f), (y + 0.5f) - (size - radius), 0f);
                float edge = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                float alpha = Mathf.Clamp01(0.5f - edge);
                Color color = Color.Lerp(bottom, top, y / (float)(size - 1));
                if (edge > -2.5f)
                    color = Color.Lerp(color, rim, 0.5f);
                color.a *= alpha;
                texture.SetPixel(x, y, color);
            }
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * 32f);
    }
}
