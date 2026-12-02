using System;
using UnityEditor;
using UnityEngine;

public sealed class TowerRedesignArtImporter : AssetPostprocessor
{
    const string Root = "Assets/Resources/Game/Guxu/Expansion/UI/TowerRedesign/";

    public override int GetPostprocessOrder() => 100;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.spriteBorder = Vector4.zero;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = !assetPath.EndsWith("/tower2-bg.png", StringComparison.Ordinal);
        importer.maxTextureSize = importer.alphaIsTransparency ? 512 : 2048;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }
}
