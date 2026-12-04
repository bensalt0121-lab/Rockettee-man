/*********************************************************************************************
 * COMPONENT OF: Rocketee Game (added by the game), also used by the Main Menu
 * REQUIRED DEPENDENCIES: URP 2D Renderer (2D lights), World (light colors by height)
 * DESCRIPTION: Makes the game look beautiful with light:
 *              - The Global Light 2D changes with height: warm evening light in the yard, dim
 *                blue in space, a red glow near Mars and bright orange light near the Sun.
 *              - Point lights: street lamps, factory windows, launch pad lights, rocket
 *                engines (RocketPart), fireballs, Mars and the Sun.
 *              - Post processing on the camera: Bloom (bright lights glow), a soft Vignette
 *                (darker corners) and a bit more color.
 *              Settings > Lights & Glow turns the extra lights and the glow off on slow computers.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class Lighting : MonoBehaviour
{
    public Light2D Global { get; private set; }
    // Debug mode: shows the light of this height for a few seconds instead of the real one
    public float PreviewHeight { get; private set; } = -1f;
    private float previewUntil;

    private Volume volume;
    private Bloom bloom;

    // Finds the scene's Global Light 2D (or makes one) and adds the glow to the camera
    public static Lighting Create()
    {
        Lighting lighting = new GameObject("Lighting").AddComponent<Lighting>();
        lighting.SetUp();
        return lighting;
    }

    void SetUp()
    {
        foreach (Light2D light in FindObjectsByType<Light2D>())
        {
            if (light.lightType == Light2D.LightType.Global)
            {
                Global = light;
                break;
            }
        }
        if (Global == null)
        {
            Global = new GameObject("Global Light 2D").AddComponent<Light2D>();
            Global.lightType = Light2D.LightType.Global;
        }
        Global.intensity = 1f;

        if (Settings.Lights)
            AddGlow(Camera.main, 1.1f);
        SetHeight(0f);
    }

    // Bloom, vignette and a bit more color on this camera
    public static Volume AddGlow(Camera cam, float bloomIntensity)
    {
        if (cam == null)
            return null;
        UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
        if (data != null)
            data.renderPostProcessing = true;

        GameObject go = new GameObject("Glow (Post Processing)");
        Volume volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.82f);
        bloom.intensity.Override(bloomIntensity);
        bloom.scatter.Override(0.68f);
        bloom.tint.Override(new Color(1f, 0.93f, 0.85f));

        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.24f);
        vignette.smoothness.Override(0.45f);

        ColorAdjustments colors = profile.Add<ColorAdjustments>(true);
        colors.saturation.Override(12f);
        colors.contrast.Override(6f);

        volume.sharedProfile = profile;
        return volume;
    }

    // Light color and strength for this height (called every frame by the game)
    public void SetHeight(float height)
    {
        if (Global == null)
            return;
        if (Time.unscaledTime < previewUntil)
            height = PreviewHeight;
        World.LightAt(height, out Color color, out float intensity);
        Global.color = color;
        Global.intensity = intensity;
    }

    public void Preview(float height, float seconds)
    {
        PreviewHeight = height;
        previewUntil = Time.unscaledTime + seconds;
    }

    // A round light on something (lamps, windows, the Sun). Only with Lights on.
    public static Light2D AddLight(Transform parent, Vector2 offset, Color color, float radius, float intensity)
    {
        if (!Settings.Lights)
            return null;
        GameObject go = new GameObject("Light");
        go.transform.SetParent(parent, false);
        // The parent may be scaled (sprites): offset and size are in world units
        Vector3 scale = parent.lossyScale;
        float sx = Mathf.Max(0.0001f, Mathf.Abs(scale.x));
        float sy = Mathf.Max(0.0001f, Mathf.Abs(scale.y));
        go.transform.localPosition = new Vector3(offset.x / sx, offset.y / sy, 0f);
        go.transform.localScale = new Vector3(1f / sx, 1f / sy, 1f);
        Light2D light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.pointLightOuterRadius = radius;
        light.pointLightInnerRadius = radius * 0.1f;
        light.falloffIntensity = 0.6f;
        return light;
    }
}
