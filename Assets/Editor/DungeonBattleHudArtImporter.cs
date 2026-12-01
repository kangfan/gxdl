using System.IO;
using UnityEditor;
using UnityEngine;

public sealed class DungeonBattleHudArtImporter : AssetPostprocessor
{
    const string Root = "Assets/Resources/Game/Guxu/Expansion/UI/DungeonCombatRedesign/";
    public override int GetPostprocessOrder() => 100;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root, System.StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.maxTextureSize = 512;
        switch (Path.GetFileNameWithoutExtension(assetPath))
        {
            case "dungeon-hud-track": importer.spriteBorder = new Vector4(12, 0, 12, 0); break;
            case "dungeon-hud-action": importer.spriteBorder = new Vector4(25, 11, 25, 11); break;
            default: importer.spriteBorder = Vector4.zero; break;
        }
    }
}
