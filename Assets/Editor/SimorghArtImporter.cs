#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace SimorghDominion.Editor
{
    /// <summary>
    /// Gives every generated PNG a consistent mobile-friendly Sprite import profile.
    /// Unity creates the .meta files and applies these settings on first import.
    /// </summary>
    public sealed class SimorghArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/") ||
                !assetPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase))
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.compressionQuality = 80;
        }
    }
}
#endif
