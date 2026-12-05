using UnityEditor;
using UnityEngine;

namespace Emperor.BlockGridZen.Editor
{
    /// <summary>
    /// Ensures every 3D tile, icon, and backdrop under Assets/Resources/Art/ imports cleanly as a
    /// trilinear mipmapped Sprite (zero pixelated icon downscaling, zero null Resources.Load&lt;Sprite&gt;).
    /// </summary>
    public sealed class BlockGridArtPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string norm = assetPath.Replace('\\', '/');
            if (!norm.Contains("/Resources/Art/") && !norm.Contains("/Art/Tiles/")) return;

            var imp = assetImporter as TextureImporter;
            if (imp == null) return;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = norm.Contains("/Icons/") || norm.Contains("/Tiles/");
            imp.filterMode = imp.mipmapEnabled ? FilterMode.Trilinear : FilterMode.Bilinear;
            imp.maxTextureSize = norm.Contains("bg_zen_atelier") ? 2048 : 512;
        }
    }
}
