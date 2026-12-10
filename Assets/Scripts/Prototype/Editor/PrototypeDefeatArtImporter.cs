using System;
using UnityEditor;
using UnityEngine;

namespace ForestGunPrototype.Editor
{
    public sealed class PrototypeDefeatArtImporter : AssetPostprocessor
    {
        const string ArtPath = "Assets/Resources/ForestDefeat/SporeOvergrowth.png";
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/ForestDefeat/", StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }

        public static void Validate()
        {
            AssetDatabase.ImportAsset(ArtPath, ImportAssetOptions.ForceUpdate);
            var picture = Resources.Load<Texture2D>("ForestDefeat/SporeOvergrowth");
            if (picture == null || picture.width < 1280 || picture.filterMode != FilterMode.Point || picture.mipmapCount != 1)
                throw new Exception("Spore defeat artwork import failed.");
            Debug.Log($"DEFEAT-ART PASS: {picture.width}x{picture.height}, point filtering, no mipmaps");
        }
    }
}
