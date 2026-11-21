/*********************************************************************************************
 * COMPONENT OF: none (editor only, runs when Unity imports a picture or font)
 * REQUIRED DEPENDENCIES: pictures in Assets/Resources/Sprites and Assets/Resources/UI,
 *                        the font Assets/Resources/UI/font.ttf
 * DESCRIPTION: Every picture put in Assets/Resources/Sprites is set up as sharp pixel art
 *              automatically: Sprite, 32 Pixels Per Unit, Point filter (no blur), no
 *              compression. Same settings as your sand tiles.
 *              Pictures in Assets/Resources/UI get the same settings plus a 6 pixel border, so
 *              the windows and buttons can stretch without stretching their corners (9-slice).
 *              The pixel font is imported with sharp edges (Hinted Raster).
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.1
 * VERSION 1.1: UI pictures (9-slice border) and the pixel font.
 *********************************************************************************************/
using UnityEditor;
using UnityEngine;

public class RocketeeSpriteImport : AssetPostprocessor
{
    public const string SpriteFolder = "Assets/Resources/Sprites/";
    public const string UIFolder = "Assets/Resources/UI/";
    // Must match UIKit.Border
    public const int UIBorder = 6;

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
        importer.spritePixelsPerUnit = 32f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;

        // Full Rect lets the background mountains and dunes repeat (tile) side by side,
        // and the UI pictures stretch (9-slice)
        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);

        // Windows, buttons and slots: the outer 6 pixels are the frame (the radar screen
        // picture is not stretched, so it keeps no border)
        if (ui && !path.ToLower().Contains("radar"))
            importer.spriteBorder = new Vector4(UIBorder, UIBorder, UIBorder, UIBorder);
    }

    void OnPreprocessAsset()
    {
        string path = assetPath.Replace('\\', '/');
        if (!path.StartsWith(UIFolder) || !(assetImporter is TrueTypeFontImporter font))
            return;

        // Sharp pixel letters instead of smooth (blurry) ones
        font.fontRenderingMode = FontRenderingMode.HintedRaster;
        font.fontTextureCase = FontTextureCase.Dynamic;
    }
}
