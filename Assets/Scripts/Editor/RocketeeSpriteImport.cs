/*********************************************************************************************
 * COMPONENT OF: none (editor only, runs when Unity imports a picture or font)
 * REQUIRED DEPENDENCIES: pictures in Assets/Resources/Sprites and Assets/Resources/UI,
 *                        the font Assets/Resources/UI/font.ttf
 * DESCRIPTION: Sets up pictures automatically when they are imported:
 *              - Assets/Resources/Sprites: sharp pixel art (Sprite, 32 Pixels Per Unit, Point
 *                filter, no compression), the same settings as your sand tiles.
 *              - Assets/Resources/UI: the smooth cartoon UI (Sprite, 100 Pixels Per Unit, smooth
 *                filter) with a 32 pixel border so windows and buttons stretch without
 *                stretching their round corners (9-slice). Icons (UI/Icons) get no border.
 *              - The UI font is imported smooth.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 1.1: UI pictures (9-slice border) and the pixel font.
 * VERSION 2.0: Smooth cartoon UI instead of pixel UI.
 *********************************************************************************************/
using UnityEditor;
using UnityEngine;

public class RocketeeSpriteImport : AssetPostprocessor
{
    public const string SpriteFolder = "Assets/Resources/Sprites/";
    public const string UIFolder = "Assets/Resources/UI/";
    // Border of the UI pictures in pixels (UIKit reads it from the sprite)
    public const int UIBorder = 32;

    // Changing this number makes Unity import the pictures again with these settings
    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        string path = assetPath.Replace('\\', '/');
        bool sprite = path.StartsWith(SpriteFolder);
        bool ui = path.StartsWith(UIFolder);
        if (!sprite && !ui)
            return;

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);

        if (sprite)
        {
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            return;
        }

        // Smooth cartoon UI
        importer.spritePixelsPerUnit = 100f;
        importer.filterMode = FilterMode.Bilinear;
        string lower = path.ToLower();
        bool stretchy = !lower.Contains("/icons/") && !lower.Contains("radar");
        importer.spriteBorder = stretchy ? new Vector4(UIBorder, UIBorder, UIBorder, UIBorder) : Vector4.zero;
    }

    void OnPreprocessAsset()
    {
        string path = assetPath.Replace('\\', '/');
        if (!path.StartsWith(UIFolder) || !(assetImporter is TrueTypeFontImporter font))
            return;
        font.fontRenderingMode = FontRenderingMode.Smooth;
        font.fontTextureCase = FontTextureCase.Dynamic;
    }
}
