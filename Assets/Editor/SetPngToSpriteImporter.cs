// This script ensures PNGs in UI Shared folder are imported as Sprites for UI use
using UnityEditor;
using UnityEngine;

public class SetPngToSpriteImporter : AssetPostprocessor {
    void OnPreprocessTexture() {
        if (assetPath.StartsWith("Assets/RPG/Art/UI/Shared") && assetPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) {
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = false;
        }
    }

    [MenuItem("Tools/Apply Sprite Import Settings to UI Shared PNGs")]
    public static void ApplySettings() {
        string folder = "Assets/RPG/Art/UI/Shared";
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
        foreach (var guid in guids) {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null) {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.isReadable = false;
                importer.SaveAndReimport();
            }
        }
        Debug.Log("Sprite import settings applied to UI Shared PNGs.");
    }
}
