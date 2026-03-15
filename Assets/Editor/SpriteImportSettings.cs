using UnityEditor;
using UnityEngine;

namespace TagGame.Editor
{
    /// <summary>
    /// Automatically applies correct import settings for player sprite sheets.
    /// Triggers on any texture imported into Assets/Sprites/Players/.
    /// </summary>
    public class SpriteImportSettings : AssetPostprocessor
    {
        private const string PlayerSpritePath = "Assets/Sprites/Players/";
        private const string ResourcesSpritePath = "Assets/Resources/Sprites/Players/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(PlayerSpritePath) && !assetPath.StartsWith(ResourcesSpritePath))
                return;

            var importer = (TextureImporter)assetImporter;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.isReadable = true;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.spritePixelsPerUnit = 1;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
        }
    }
}
