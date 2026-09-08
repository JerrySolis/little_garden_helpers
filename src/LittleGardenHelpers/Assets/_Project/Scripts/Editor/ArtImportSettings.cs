using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LGH.EditorTools
{
    /// <summary>
    /// Gives every texture under Assets/_Project/Art sensible defaults the
    /// moment it is imported: sprite, transparent, no mipmaps.
    ///
    /// Without this, a PNG dropped into the project arrives as a plain texture
    /// and every Image silently refuses it - which looks exactly like the file
    /// being missing, and has cost this project an afternoon before. It applies
    /// to anything under Art/, not just the generated pack, so a teammate's
    /// Canva export imports correctly too.
    ///
    /// It only touches an asset on its FIRST import, when Unity has not yet
    /// written a .meta for it. After that the file's import settings belong to
    /// whoever is working on it, and a reimport will not stomp their changes.
    /// </summary>
    public class ArtImportSettings : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/_Project/Art/";

        /// <summary>
        /// Sprites drawn to be stretched, and the border to slice them on:
        /// left, bottom, right, top in pixels. The numbers come from the
        /// corner radius the art tool draws (tools/art/sprites/ui.mjs), so if
        /// SLICE changes there these change with it.
        /// </summary>
        private static readonly Dictionary<string, Vector4> SliceBorders = new()
        {
            { "button_green",  new Vector4(64, 64, 64, 64) },
            { "button_orange", new Vector4(64, 64, 64, 64) },
            { "button_red",    new Vector4(64, 64, 64, 64) },
            { "button_blue",   new Vector4(64, 64, 64, 64) },
            { "button_cream",  new Vector4(64, 64, 64, 64) },
            { "panel_cream",   new Vector4(80, 80, 80, 80) },
            { "panel_wood",    new Vector4(80, 80, 80, 80) },
            { "panel_sky",     new Vector4(64, 64, 64, 64) },
            { "meter_frame",   new Vector4(56, 52, 56, 52) },
            // The bubble's tail lives in its bottom border, so that border has
            // to be deep enough to contain it or slicing will stretch the tail.
            { "speech_bubble", new Vector4(80, 150, 80, 80) },
        };

        /// <summary>
        /// Sprites drawn to repeat, on top of everything named "tile_*". The
        /// fence is drawn so two copies meet without a gap, so it tiles across
        /// the horizon the same way the ground tiles do.
        /// </summary>
        private static readonly HashSet<string> AlsoTiled = new() { "fence" };

        private static bool IsTiled(string name) =>
            name.StartsWith("tile_") || AlsoTiled.Contains(name);

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;

            // importSettingsMissing is true only before the .meta exists, i.e.
            // the very first time Unity sees this file.
            if (!assetImporter.importSettingsMissing) return;

            Apply((TextureImporter)assetImporter);
        }

        /// <summary>
        /// Forces these defaults back onto every texture under Art/, including
        /// files that already have a .meta.
        ///
        /// The automatic pass above deliberately only fires on first import, so
        /// it cannot repair art that was imported before this script existed -
        /// which is exactly how a sliced button ends up with a zero border and
        /// smeared corners. This is the manual escape hatch for that, and it
        /// does overwrite Inspector tweaks, so it is a menu item rather than
        /// something the scene builder runs behind your back.
        /// </summary>
        [MenuItem("Little Garden Helpers/Apply Art Import Settings", priority = 21)]
        public static void ApplyToAll()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot.TrimEnd('/') });
            int changed = 0;

            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;

                    Apply(importer);
                    importer.SaveAndReimport();
                    changed++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();
            Debug.Log($"[LGH] Applied art import settings to {changed} texture(s) under {ArtRoot}.");
        }

        private static void Apply(TextureImporter importer)
        {
            string assetPath = importer.assetPath;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;

            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool tiled = IsTiled(name);

            // Ground tiles are drawn to repeat; everything else clamps, so a
            // stretched sprite never smears its own edge pixels back in.
            importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            bool sliced = SliceBorders.TryGetValue(name, out Vector4 border);
            if (!tiled && !sliced) return;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            if (sliced) settings.spriteBorder = border;

            // Unity's default sprite mesh is Tight: the quad is trimmed to the
            // drawn pixels. A uGUI Image set to Tiled repeats that trimmed
            // shape, so a seamless ground tile renders as torn scraps. Full
            // Rect keeps the whole square, which is what repeating needs.
            //
            // Only the tiling sprites are switched, so applying this does not
            // rewrite the .meta of all 72 sprites in the pack.
            if (tiled) settings.spriteMeshType = SpriteMeshType.FullRect;

            importer.SetTextureSettings(settings);
        }
    }
}
