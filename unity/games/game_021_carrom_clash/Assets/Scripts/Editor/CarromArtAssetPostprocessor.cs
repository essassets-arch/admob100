using UnityEditor;
using UnityEngine;

namespace Emperor.CarromClash.Editor
{
    /// <summary>
    /// Ensures every processed 3D PBR PNG under Assets/Resources/Art/ imports cleanly as a sharp Sprite (2D and UI)
    /// with crisp FullRect alpha transparency and zero blocky compression halos on mobile & WebGL.
    /// </summary>
    public sealed class CarromArtAssetPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string norm = assetPath.Replace('\\', '/');
            if (!norm.StartsWith("Assets/Resources/Art/")) return;
            if (norm.StartsWith("Assets/Resources/Art/UI/")) return; // Keep custom 9-slice borders intact

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100f;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.maxTextureSize = norm.Contains("/Backdrops/") ? 2048
                : (norm.Contains("/Boards3D/") || norm.Contains("/Arenas/")) ? 1024 : 512;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
        }
    }
}
