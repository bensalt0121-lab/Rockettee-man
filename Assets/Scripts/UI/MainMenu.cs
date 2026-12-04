/*********************************************************************************************
 * COMPONENT OF: Main Menu (made automatically by SceneBoot in the Menu scene)
 * REQUIRED DEPENDENCIES: UIKit, Settings, GameSave, MusicPlayer, MusicWidget, Research,
 *                        the Play scene in Build Profiles, CREDITS.txt in Assets/Resources
 * DESCRIPTION: The start screen, over an animated evening sky with a cola rocket hovering on
 *              its flame.
 *              - PLAY / CONTINUE opens the Play scene.
 *              - CHARACTER & SKIN: pick your character, its color, and the paint on your rocket.
 *              - SETTINGS: music and sound volume, fullscreen, lights & glow, screen shake,
 *                reset all progress (two clicks), dev mode (asks for the dev password).
 *              - CREDITS: who made the game, the art, the sounds and the music.
 *              - QUIT (not in the web version). Enter = Play, Esc = back.
 *              The music box (bottom right) switches songs.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 1.1: Dev mode with a password, shows the stage you are on.
 * VERSION 2.0: Cartoon UI, animated background, rocket skins, credits, more settings.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    private RectTransform root;
    private GameObject mainPanel;
    private GameObject characterPanel;
    private GameObject settingsPanel;
    private GameObject creditsPanel;
    private MusicWidget music;

    private Image preview;
    private Text characterName;
    private Text skinName;
    private readonly List<Image> skinPreview = new List<Image>();
    private Sprite walk1;
    private Sprite walk2;

    private Text musicText;
    private Text soundText;
    private Button fullscreenButton;
    private Button lightsButton;
    private Button shakeButton;
    private Button resetButton;
    private Button devButton;
    private float resetConfirmUntil;

    // Background animation
    private RectTransform rocket;
    private Image flame;
    private readonly List<(Image dot, float phase)> stars = new List<(Image, float)>();
    private readonly List<(RectTransform puff, float age)> puffs = new List<(RectTransform, float)>();
    private float puffTimer;

    // Dev password
    private GameObject passwordPanel;
    private Text passwordText;
    private Text passwordInfo;
    private string typed = "";
    private bool listening;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.1f, 0.25f);
        }

        MusicPlayer.Play();
        root = UIKit.MakeCanvas(gameObject, 10);

        BuildBackground();
        BuildMainPanel();
        BuildCharacterPanel();
        BuildSettingsPanel();
        BuildCreditsPanel();
        BuildPasswordPanel();
        music = new MusicWidget(root);
        Show(mainPanel);
    }

    void OnDestroy()
    {
        StopTyping();
    }

    void Update()
    {
        AnimateBackground();
        music.Update();
        if (preview != null && characterPanel.activeSelf)
            preview.sprite = Mathf.FloorToInt(Time.unscaledTime / 0.2f) % 2 == 0 ? walk1 : walk2;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (passwordPanel.activeSelf)
        {
            if (keyboard.enterKey.wasPressedThisFrame)
                CheckPassword();
            else if (keyboard.escapeKey.wasPressedThisFrame)
                ClosePassword();
            else if (keyboard.backspaceKey.wasPressedThisFrame && typed.Length > 0)
            {
                typed = typed.Substring(0, typed.Length - 1);
                ShowTyped();
            }
            return;
        }

        if (mainPanel.activeSelf && keyboard.enterKey.wasPressedThisFrame)
            Play();
        else if (!mainPanel.activeSelf && keyboard.escapeKey.wasPressedThisFrame)
            Show(mainPanel);
    }

    void Play()
    {
        Sfx.Play("click");
        SceneManager.LoadScene(Settings.PlayScene);
    }

    void Show(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        characterPanel.SetActive(panel == characterPanel);
        settingsPanel.SetActive(panel == settingsPanel);
        creditsPanel.SetActive(panel == creditsPanel);
        RefreshCharacter();
        RefreshSettings();
    }

    // ---------- Background ----------

    void BuildBackground()
    {
        // Evening sky fading into space
        Texture2D gradient = new Texture2D(1, 64, TextureFormat.RGBA32, false);
        gradient.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 64; y++)
        {
            float t = y / 63f;
            Color color = t < 0.5f ? Color.Lerp(new Color(1f, 0.58f, 0.4f), new Color(0.35f, 0.3f, 0.65f), t * 2f)
                : Color.Lerp(new Color(0.35f, 0.3f, 0.65f), new Color(0.04f, 0.04f, 0.14f), (t - 0.5f) * 2f);
            gradient.SetPixel(0, y, color);
        }
        gradient.Apply();
        RawImage sky = new GameObject("Sky", typeof(RectTransform)).AddComponent<RawImage>();
        sky.transform.SetParent(root, false);
        sky.texture = gradient;
        sky.raycastTarget = false;
        UIKit.Fill(sky.rectTransform);

        Sprite dot = SpriteLib.Circle(8, Color.white);
        for (int i = 0; i < 90; i++)
        {
            Image star = UIKit.Image(root, "Star", Color.white);
            star.sprite = dot;
            float size = Random.Range(1.5f, 4f);
            float y = Random.Range(0.45f, 1f);
            star.rectTransform.anchorMin = star.rectTransform.anchorMax = new Vector2(Random.value, y);
            star.rectTransform.sizeDelta = new Vector2(size, size);
            stars.Add((star, Random.value * 10f));
        }

        Image sun = UIKit.Image(root, "Sun", Color.white);
        sun.sprite = SpriteLib.Get("sun_big", Color.yellow, 256, 256);
        UIKit.Place(sun.rectTransform, new Vector2(0.86f, 0.18f), new Vector2(0.86f, 0.18f), new Vector2(-120f, -120f), new Vector2(120f, 120f));
        if (SpriteLib.Has("sun_glow"))
        {
            Image glow = UIKit.Image(root, "Glow", new Color(1f, 1f, 1f, 0.8f));
            glow.sprite = SpriteLib.Get("sun_glow", Color.yellow, 128, 128);
            UIKit.Place(glow.rectTransform, new Vector2(0.86f, 0.18f), new Vector2(0.86f, 0.18f), new Vector2(-240f, -240f), new Vector2(240f, 240f));
            glow.transform.SetSiblingIndex(sun.transform.GetSiblingIndex());
        }
        Image mars = UIKit.Image(root, "Mars", Color.white);
        mars.sprite = SpriteLib.Get("mars", Color.red, 256, 256);
        UIKit.Place(mars.rectTransform, new Vector2(0.1f, 0.82f), new Vector2(0.1f, 0.82f), new Vector2(-45f, -45f), new Vector2(45f, 45f));

        // Ground with the factory and cacti
        Image hills = UIKit.Image(root, "Hills", new Color(1f, 0.85f, 0.75f));
        hills.sprite = SpriteLib.Get("bg_mountains", new Color(0.5f, 0.4f, 0.35f));
        UIKit.Place(hills.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 60f), new Vector2(0f, 230f));
        Image ground = UIKit.Image(root, "Ground", new Color(0.62f, 0.44f, 0.18f));
        UIKit.Place(ground.rectTransform, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 70f));
        Image factory = UIKit.Image(root, "Factory", Color.white);
        factory.sprite = SpriteLib.Get("factory", new Color(0.6f, 0.4f, 0.3f), 128, 96);
        factory.preserveAspect = true;
        UIKit.Place(factory.rectTransform, new Vector2(0.08f, 0f), new Vector2(0.08f, 0f), new Vector2(-96f, 66f), new Vector2(96f, 210f));

        // A cola rocket hovering on its flame
        rocket = new GameObject("Rocket", typeof(RectTransform)).GetComponent<RectTransform>();
        rocket.SetParent(root, false);
        rocket.anchorMin = rocket.anchorMax = new Vector2(0.2f, 0.42f);
        rocket.sizeDelta = new Vector2(150f, 240f);
        (string sprite, float x, float y)[] parts =
        {
            ("nose", 0f, 75f), ("tank", 0f, 25f), ("cola", -50f, -25f), ("seat", 0f, -25f), ("cola", 50f, -25f),
            ("fin", -50f, -75f), ("fuel_engine", 0f, -75f), ("fin", 50f, -75f),
        };
        flame = UIKit.Image(rocket, "Flame", Color.white);
        flame.sprite = SpriteLib.Get("flame", new Color(1f, 0.6f, 0.2f), 16, 32);
        UIKit.Place(flame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-18f, -170f), new Vector2(18f, -100f));
        foreach (var part in parts)
        {
            Image image = UIKit.Image(rocket, part.sprite, Color.white);
            image.sprite = SpriteLib.Get(part.sprite, Color.gray);
            if (part.sprite == "fin" && part.x > 0f)
                image.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            image.rectTransform.anchoredPosition = new Vector2(part.x, part.y);
            image.rectTransform.sizeDelta = new Vector2(50f, 50f);
        }
    }

    void AnimateBackground()
    {
        float t = Time.unscaledTime;
        foreach (var star in stars)
            star.dot.color = new Color(1f, 1f, 1f, 0.5f + 0.5f * Mathf.Sin(t * 2f + star.phase));
        if (rocket != null)
        {
            rocket.anchoredPosition = new Vector2(Mathf.Sin(t * 0.7f) * 12f, Mathf.Sin(t * 1.3f) * 14f);
            rocket.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.9f) * 4f);
            flame.rectTransform.localScale = new Vector3(Random.Range(0.85f, 1.1f), Random.Range(0.8f, 1.25f), 1f);
        }

        // Smoke puffs from the rocket
        puffTimer -= Time.unscaledDeltaTime;
        if (puffTimer <= 0f && rocket != null)
        {
            puffTimer = 0.12f;
            Image puff = UIKit.Image(root, "Puff", new Color(1f, 1f, 1f, 0.5f));
            puff.sprite = SpriteLib.Circle(16, Color.white);
            puff.rectTransform.anchorMin = puff.rectTransform.anchorMax = rocket.anchorMin;
            puff.rectTransform.anchoredPosition = rocket.anchoredPosition + new Vector2(Random.Range(-10f, 10f), -150f);
            puff.transform.SetSiblingIndex(rocket.GetSiblingIndex());
            puffs.Add((puff.rectTransform, 0f));
        }
        for (int i = puffs.Count - 1; i >= 0; i--)
        {
            var puff = puffs[i];
            float age = puff.age + Time.unscaledDeltaTime;
            puffs[i] = (puff.puff, age);
            puff.puff.anchoredPosition += new Vector2(Random.Range(-20f, 20f), -40f) * Time.unscaledDeltaTime;
            float size = 20f + age * 60f;
            puff.puff.sizeDelta = new Vector2(size, size);
            puff.puff.GetComponent<Image>().color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - age * 0.35f));
            if (age > 1.4f)
            {
                Destroy(puff.puff.gameObject);
                puffs.RemoveAt(i);
            }
        }
    }

    // ---------- Main ----------

    void BuildMainPanel()
    {
        mainPanel = new GameObject("Main", typeof(RectTransform));
        RectTransform panel = (RectTransform)mainPanel.transform;
        panel.SetParent(root, false);
        UIKit.Fill(panel);

        Text title = UIKit.Label(panel, "ROCKETEE MAN", 86, TextAnchor.MiddleCenter, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0.3f, 0.74f), new Vector2(1f, 0.92f), Vector2.zero, Vector2.zero);
        Outline outline = title.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.35f, 0.12f, 0.05f, 0.9f);
        outline.effectDistance = new Vector2(3f, -3f);
        Text subtitle = UIKit.Label(panel, "Build a cola rocket. Fly to space, past Mars, all the way to the Sun!", 22, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(subtitle.rectTransform, new Vector2(0.3f, 0.67f), new Vector2(1f, 0.74f), Vector2.zero, Vector2.zero);

        GameSave save = GameSave.Load();
        float y = -20f;
        MenuButton(panel, save.flights > 0 ? "CONTINUE" : "PLAY", "rocket", ref y, UIKit.Green, Play);
        MenuButton(panel, "CHARACTER & SKIN", "skin", ref y, UIKit.Blue, () => Show(characterPanel));
        MenuButton(panel, "SETTINGS", "gear", ref y, UIKit.Grey, () => Show(settingsPanel));
        MenuButton(panel, "CREDITS", "star", ref y, UIKit.Purple, () => Show(creditsPanel));
#if !UNITY_WEBGL
        MenuButton(panel, "QUIT", "", ref y, UIKit.Red, Application.Quit);
#endif

        string progress = save.flights == 0 ? "Enter: play"
            : "Best: " + World.Meters(save.best) + "     Flights: " + save.flights + "     Research: " + save.researched.Count + " / " + Research.All.Length
              + (save.reachedSun ? "     You reached the Sun!" : "");
        Image infoBack = UIKit.Slot(panel, "Progress", new Color(1f, 1f, 1f, 0.85f));
        UIKit.Place(infoBack.rectTransform, new Vector2(0.3f, 0f), new Vector2(1f, 0f), new Vector2(20f, 44f), new Vector2(-340f, 84f));
        Text info = UIKit.Label(infoBack.transform, progress, 17, TextAnchor.MiddleCenter, Color.white);
        UIKit.Fill(info.rectTransform, 6f);
    }

    void MenuButton(RectTransform panel, string label, string icon, ref float y, Color color, System.Action onClick)
    {
        Button button = UIKit.IconButton(panel, icon, label, color, onClick, 24);
        UIKit.Place((RectTransform)button.transform, new Vector2(0.65f, 0.6f), new Vector2(0.65f, 0.6f), new Vector2(-170f, y - 54f), new Vector2(170f, y));
        y -= 64f;
    }

    RectTransform Window(string name, float width, float height)
    {
        RectTransform panel = UIKit.Window(root, name);
        UIKit.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-width / 2f, -height / 2f), new Vector2(width / 2f, height / 2f));
        Text title = UIKit.Label(panel, name.ToUpper(), 34, TextAnchor.MiddleCenter, UIKit.Gold);
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -64f), new Vector2(0f, -12f));
        Button back = UIKit.Button(panel, "Back (Esc)", UIKit.ButtonColor, () => Show(mainPanel), 18);
        UIKit.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-100f, 18f), new Vector2(100f, 64f));
        return panel;
    }

    // ---------- Character and rocket skin ----------

    void BuildCharacterPanel()
    {
        RectTransform panel = Window("Character & Skin", 760f, 560f);
        characterPanel = panel.gameObject;

        // Left: the character
        Image previewBack = UIKit.Slot(panel, "Preview", Color.white);
        UIKit.Place(previewBack.rectTransform, new Vector2(0.27f, 1f), new Vector2(0.27f, 1f), new Vector2(-110f, -330f), new Vector2(110f, -80f));
        preview = UIKit.Image(previewBack.transform, "Character", Color.white);
        preview.preserveAspect = true;
        UIKit.Fill(preview.rectTransform, 24f);
        Button previous = UIKit.Button(panel, "<", UIKit.ButtonColor, () => { Settings.Character--; RefreshCharacter(); }, 28);
        UIKit.Place((RectTransform)previous.transform, new Vector2(0.27f, 1f), new Vector2(0.27f, 1f), new Vector2(-170f, -230f), new Vector2(-122f, -180f));
        Button next = UIKit.Button(panel, ">", UIKit.ButtonColor, () => { Settings.Character++; RefreshCharacter(); }, 28);
        UIKit.Place((RectTransform)next.transform, new Vector2(0.27f, 1f), new Vector2(0.27f, 1f), new Vector2(122f, -230f), new Vector2(170f, -180f));
        characterName = UIKit.Label(panel, "", 24, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(characterName.rectTransform, new Vector2(0.27f, 1f), new Vector2(0.27f, 1f), new Vector2(-170f, -372f), new Vector2(170f, -336f));
        for (int i = 0; i < Settings.Colors.Length; i++)
        {
            int index = i;
            Button swatch = UIKit.Button(panel, "", Settings.Colors[i], () => { Settings.ColorIndex = index; RefreshCharacter(); });
            float x = -150f + i * 52f;
            UIKit.Place((RectTransform)swatch.transform, new Vector2(0.27f, 1f), new Vector2(0.27f, 1f), new Vector2(x, -428f), new Vector2(x + 44f, -384f));
        }

        // Right: the rocket skin
        Image skinBack = UIKit.Slot(panel, "Rocket", Color.white);
        UIKit.Place(skinBack.rectTransform, new Vector2(0.73f, 1f), new Vector2(0.73f, 1f), new Vector2(-110f, -330f), new Vector2(110f, -80f));
        (string sprite, float x, float y)[] parts = { ("nose", 0f, 66f), ("tank", 0f, 22f), ("cola", -44f, -22f), ("seat", 0f, -22f), ("cola", 44f, -22f), ("fin", -44f, -66f), ("fuel_engine", 0f, -66f), ("fin", 44f, -66f) };
        foreach (var part in parts)
        {
            Image image = UIKit.Image(skinBack.transform, part.sprite, Color.white);
            image.sprite = SpriteLib.Get(part.sprite, Color.gray);
            if (part.sprite == "fin" && part.x > 0f)
                image.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            image.rectTransform.anchoredPosition = new Vector2(part.x, part.y);
            image.rectTransform.sizeDelta = new Vector2(44f, 44f);
            skinPreview.Add(image);
        }
        Button skinPrevious = UIKit.Button(panel, "<", UIKit.ButtonColor, () => { Settings.RocketSkin--; RefreshCharacter(); }, 28);
        UIKit.Place((RectTransform)skinPrevious.transform, new Vector2(0.73f, 1f), new Vector2(0.73f, 1f), new Vector2(-170f, -230f), new Vector2(-122f, -180f));
        Button skinNext = UIKit.Button(panel, ">", UIKit.ButtonColor, () => { Settings.RocketSkin++; RefreshCharacter(); }, 28);
        UIKit.Place((RectTransform)skinNext.transform, new Vector2(0.73f, 1f), new Vector2(0.73f, 1f), new Vector2(122f, -230f), new Vector2(170f, -180f));
        skinName = UIKit.Label(panel, "", 24, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(skinName.rectTransform, new Vector2(0.73f, 1f), new Vector2(0.73f, 1f), new Vector2(-170f, -372f), new Vector2(170f, -336f));
        Text skinInfo = UIKit.Label(panel, "Rocket skin: the paint on every part of your rocket", 15, TextAnchor.MiddleCenter, UIKit.TextDim);
        UIKit.Place(skinInfo.rectTransform, new Vector2(0.73f, 1f), new Vector2(0.73f, 1f), new Vector2(-180f, -430f), new Vector2(180f, -380f));
    }

    void RefreshCharacter()
    {
        if (preview == null)
            return;
        walk1 = Settings.PlayerSprite("walk1");
        walk2 = Settings.PlayerSprite("walk2");
        preview.sprite = walk1;
        preview.color = Settings.PlayerColor;
        characterName.text = Settings.CharacterName(Settings.Character) + "  (" + Settings.ColorNames[Settings.ColorIndex] + ")";
        skinName.text = Settings.SkinNames[Settings.RocketSkin];
        foreach (Image part in skinPreview)
            part.color = Settings.SkinColor;
    }

    // ---------- Settings ----------

    void BuildSettingsPanel()
    {
        RectTransform panel = Window("Settings", 520f, 640f);
        settingsPanel = panel.gameObject;

        float top = -80f;
        musicText = VolumeRow(panel, ref top, () => Settings.MusicLevel--, () => Settings.MusicLevel++);
        soundText = VolumeRow(panel, ref top, () => Settings.SoundLevel--, () => Settings.SoundLevel++);
#if !UNITY_WEBGL
        fullscreenButton = SettingButton(panel, ref top, UIKit.Blue, () => { Screen.fullScreen = !Screen.fullScreen; Invoke(nameof(RefreshSettings), 0.1f); });
#endif
        lightsButton = SettingButton(panel, ref top, UIKit.Blue, () => { Settings.Lights = !Settings.Lights; RefreshSettings(); });
        shakeButton = SettingButton(panel, ref top, UIKit.Blue, () => { Settings.ScreenShake = !Settings.ScreenShake; RefreshSettings(); });
        resetButton = SettingButton(panel, ref top, UIKit.Red, ResetProgress);
        devButton = SettingButton(panel, ref top, UIKit.Purple, DevButtonClicked);
    }

    Button SettingButton(RectTransform panel, ref float top, Color color, System.Action onClick)
    {
        Button button = UIKit.Button(panel, "", color, onClick, 18);
        UIKit.Place((RectTransform)button.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-190f, top - 48f), new Vector2(190f, top));
        top -= 58f;
        return button;
    }

    Text VolumeRow(RectTransform panel, ref float top, System.Action down, System.Action up)
    {
        Button minus = UIKit.Button(panel, "-", UIKit.ButtonColor, () => { down(); RefreshSettings(); }, 28);
        UIKit.Place((RectTransform)minus.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-190f, top - 48f), new Vector2(-138f, top));
        Button plus = UIKit.Button(panel, "+", UIKit.ButtonColor, () => { up(); RefreshSettings(); }, 28);
        UIKit.Place((RectTransform)plus.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(138f, top - 48f), new Vector2(190f, top));
        Text text = UIKit.Label(panel, "", 22, TextAnchor.MiddleCenter, Color.white);
        UIKit.Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-130f, top - 48f), new Vector2(130f, top));
        top -= 58f;
        return text;
    }

    void RefreshSettings()
    {
        if (musicText == null)
            return;
        musicText.text = "Music: " + Settings.MusicLevel + " / 10";
        soundText.text = "Sounds: " + Settings.SoundLevel + " / 10";
        if (fullscreenButton != null)
            UIKit.SetButtonText(fullscreenButton, "Fullscreen: " + (Screen.fullScreen ? "ON" : "OFF"));
        UIKit.SetButtonText(lightsButton, "Lights & glow: " + (Settings.Lights ? "ON" : "OFF (faster)"));
        UIKit.SetButtonText(shakeButton, "Screen shake: " + (Settings.ScreenShake ? "ON" : "OFF"));
        UIKit.SetButtonText(resetButton, Time.unscaledTime < resetConfirmUntil ? "Click again: delete EVERYTHING" : "Reset all progress");
        UIKit.SetButtonText(devButton, Settings.DevMode ? "Dev Mode: ON (click to turn off)" : "Dev Mode");
    }

    // Two clicks so it is not pressed by accident
    void ResetProgress()
    {
        if (Time.unscaledTime < resetConfirmUntil)
        {
            GameSave.Delete();
            resetConfirmUntil = 0f;
            UIKit.SetButtonText(resetButton, "Progress deleted");
            Sfx.Play("remove");
            return;
        }
        resetConfirmUntil = Time.unscaledTime + 3f;
        RefreshSettings();
        Invoke(nameof(RefreshSettings), 3.05f);
    }

    // ---------- Credits ----------

    void BuildCreditsPanel()
    {
        RectTransform panel = Window("Credits", 860f, 620f);
        creditsPanel = panel.gameObject;

        Image viewBack = UIKit.Slot(panel, "Text", Color.white);
        RectTransform viewport = viewBack.rectTransform;
        UIKit.Place(viewport, Vector2.zero, Vector2.one, new Vector2(24f, 80f), new Vector2(-24f, -74f));
        viewport.gameObject.AddComponent<RectMask2D>();
        viewBack.raycastTarget = true;

        TextAsset file = Resources.Load<TextAsset>("CREDITS");
        string text = "<b>ROCKETEE MAN</b>\nA game by Ben Xiao for game design class (theme: Sprite Fly),\nmade with help from Claude (AI coding assistant).\n\n" +
            "Art, sounds and fonts: free CC0 packs from Kenney (kenney.nl) and OpenGameArt.org, plus pixel art drawn for this game.\n" +
            "Music by Kevin MacLeod (incompetech.com), licensed under Creative Commons: By Attribution 4.0:\n\"Monkeys Spinning Monkeys\", \"Sneaky Snitch\", \"Fluffing a Duck\", \"Carefree\", \"Pixel Peeker Polka - faster\".\n\n" + (file != null ? file.text : "");
        Text label = UIKit.Label(viewport, text, 15, TextAnchor.UpperLeft, Color.white);
        RectTransform content = label.rectTransform;
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = new Vector2(16f, 0f);
        content.offsetMax = new Vector2(-16f, 0f);
        label.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
    }

    // ---------- Dev mode ----------

    void DevButtonClicked()
    {
        if (Settings.DevMode)
        {
            Settings.DevMode = false;
            RefreshSettings();
            return;
        }
        typed = "";
        ShowTyped();
        passwordInfo.text = "Type the dev password and press Enter";
        passwordPanel.SetActive(true);
        StartTyping();
    }

    void BuildPasswordPanel()
    {
        RectTransform panel = UIKit.Window(root, "Dev Password");
        UIKit.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-270f, -150f), new Vector2(270f, 150f));
        passwordPanel = panel.gameObject;

        Text title = UIKit.Label(panel, "DEV MODE", 32, TextAnchor.MiddleCenter, new Color(0.85f, 0.65f, 1f));
        UIKit.Place(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -60f), new Vector2(0f, -12f));
        Image box = UIKit.Slot(panel, "Box", Color.white);
        UIKit.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-190f, -6f), new Vector2(190f, 44f));
        passwordText = UIKit.Label(box.transform, "", 28, TextAnchor.MiddleCenter, Color.white);
        UIKit.Fill(passwordText.rectTransform);
        passwordInfo = UIKit.Label(panel, "", 17, TextAnchor.MiddleCenter, UIKit.TextDim);
        UIKit.Place(passwordInfo.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(10f, -52f), new Vector2(-10f, -16f));
        Button cancel = UIKit.Button(panel, "Cancel (Esc)", UIKit.Grey, ClosePassword, 17);
        UIKit.Place((RectTransform)cancel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-95f, 16f), new Vector2(95f, 60f));
        passwordPanel.SetActive(false);
    }

    // Typed letters come from the keyboard (shown as stars)
    void StartTyping()
    {
        if (listening || Keyboard.current == null)
            return;
        Keyboard.current.onTextInput += OnLetter;
        listening = true;
    }

    void StopTyping()
    {
        if (!listening)
            return;
        if (Keyboard.current != null)
            Keyboard.current.onTextInput -= OnLetter;
        listening = false;
    }

    void OnLetter(char letter)
    {
        if (!passwordPanel.activeSelf || char.IsControl(letter) || typed.Length >= 20)
            return;
        typed += letter;
        ShowTyped();
    }

    void ShowTyped()
    {
        passwordText.text = new string('*', typed.Length);
    }

    void CheckPassword()
    {
        if (Settings.CheckDevPassword(typed))
        {
            Settings.DevMode = true;
            Sfx.Play("buy");
            ClosePassword();
            return;
        }
        Sfx.Play("error");
        typed = "";
        ShowTyped();
        passwordInfo.text = "Wrong password. Try again.";
    }

    void ClosePassword()
    {
        StopTyping();
        passwordPanel.SetActive(false);
        RefreshSettings();
    }
}
