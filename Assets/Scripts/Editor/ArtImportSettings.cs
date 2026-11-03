using UnityEditor;
using UnityEngine;

namespace FriendExe.EditorTools
{
    /// <summary>
    /// Import settings for everything in Assets/Resources/Art:
    ///  - all PNGs import as single Sprites, no mipmaps
    ///  - Art/UI pieces are pixel-exact (point filter, uncompressed) and the bevels get
    ///    3px 9-slice borders so they stretch like Windows 95 buttons
    /// Bump GetVersion() after changing this to force a re-import.
    /// </summary>
    public class ArtImportSettings : AssetPostprocessor
    {
        public override uint GetVersion() => 3;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            bool ui = assetPath.Contains("/Art/UI/");
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.textureType = TextureImporterType.Sprite;
            s.spriteMode = (int)SpriteImportMode.Single;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spritePixelsPerUnit = 100;
            s.mipmapEnabled = false;
            s.alphaIsTransparency = true;
            s.wrapMode = TextureWrapMode.Clamp;
            s.filterMode = FilterMode.Bilinear;
            s.spriteBorder = Vector4.zero;
            if (ui)
            {
                if (file != "ui_titlebar" && file != "ui_dot") s.filterMode = FilterMode.Point;
                if (file.StartsWith("ui_raised") || file.StartsWith("ui_sunken")) s.spriteBorder = new Vector4(3, 3, 3, 3);
                if (file == "ui_scanline") s.wrapMode = TextureWrapMode.Repeat;
            }
            ti.SetTextureSettings(s);
            ti.maxTextureSize = 2048;
            ti.textureCompression = ui ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        }
    }
}
