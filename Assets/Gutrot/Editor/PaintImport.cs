using UnityEditor;
using UnityEngine;

namespace Gutrot.EditorTools
{
    /// <summary>Paintings keep their own shape and edges. Only the ground and the muscle repeat.</summary>
    sealed class PaintImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Paint/")) return;
            var t = (TextureImporter)assetImporter;
            bool tile = assetPath.Contains("ground_") || assetPath.Contains("bellyfloor_") || assetPath.Contains("bellywall_") || assetPath.Contains("meat_") || assetPath.Contains("bark_");
            t.npotScale = TextureImporterNPOTScale.None;
            t.alphaIsTransparency = !tile;
            t.mipmapEnabled = true;
            t.mipMapsPreserveCoverage = !tile;
            t.alphaTestReferenceValue = 0.5f;
            t.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.anisoLevel = tile ? 8 : 2;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.maxTextureSize = 2048;
        }
    }
}
