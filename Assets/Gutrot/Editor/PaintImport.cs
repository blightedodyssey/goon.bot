using UnityEditor;
using UnityEngine;

namespace Gutrot.EditorTools
{
    /// <summary>Paintings keep their own shape and edges. Only the ground and the muscle repeat.</summary>
    sealed class PaintImport : AssetPostprocessor
    {
        public override uint GetVersion() => 3;

        void OnPreprocessTexture()
        {
            if (assetPath.Contains("/Resources/Rooms/") && assetPath.EndsWith(".png"))
            {
                var room = (TextureImporter)assetImporter;
                room.textureType = TextureImporterType.Default;
                room.sRGBTexture = true;
                room.mipmapEnabled = false;
                room.wrapMode = TextureWrapMode.Clamp;
                room.maxTextureSize = 4096;
                room.textureCompression = TextureImporterCompression.CompressedHQ;
                room.npotScale = TextureImporterNPOTScale.None;
                room.alphaIsTransparency = false;
                return;
            }
            if (!assetPath.Contains("/Resources/Paint/")) return;
            var t = (TextureImporter)assetImporter;
            bool tile = assetPath.Contains("ground_") || assetPath.Contains("bellyfloor_") || assetPath.Contains("bellywall_") || assetPath.Contains("meat_") || assetPath.Contains("bark_");
            bool anim = assetPath.Contains("/man_");
            t.npotScale = anim ? TextureImporterNPOTScale.ToNearest : TextureImporterNPOTScale.None;
            t.alphaIsTransparency = !tile;
            t.mipmapEnabled = true;
            t.mipMapsPreserveCoverage = !tile;
            t.alphaTestReferenceValue = 0.5f;
            t.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.anisoLevel = tile ? 8 : 2;
            t.textureCompression = TextureImporterCompression.Compressed;
            t.crunchedCompression = true;
            t.compressionQuality = 75;
            t.maxTextureSize = anim ? 512 : 2048;
        }
    }
}
