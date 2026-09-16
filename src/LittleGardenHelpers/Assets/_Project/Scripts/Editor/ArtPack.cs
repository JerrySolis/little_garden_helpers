using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LGH.EditorTools
{
    /// <summary>
    /// Finds sprites in the generated 2D asset pack by name.
    ///
    /// The pack is filed into subfolders (Plants, Plot, UI, ...) so it stays
    /// navigable in the Project window, but nothing that *uses* a sprite should
    /// have to know which subfolder it landed in - a sprite moving between
    /// groups is an art decision, not a code change. So this indexes the whole
    /// tree once and looks sprites up by bare file name.
    ///
    /// The PNGs are built from SVG sources by tools/art/build-art.mjs. See
    /// docs/ART.md. This is the editor-side counterpart of that tool.
    ///
    /// There is no fallback art any more. The code-drawn PlaceholderArt
    /// generator was deleted in 5f238c8 once the pack covered everything the
    /// game draws, so <see cref="IsBuilt"/> is the guard that replaced it:
    /// SampleGardenBuilder checks it before building the scene and before
    /// rewriting the crop assets, and stops with "run git lfs pull" rather
    /// than producing a garden full of invisible sprites.
    /// </summary>
    public static class ArtPack
    {
        public const string Folder = "Assets/_Project/Art/Pack";

        private static Dictionary<string, string> _index;

        /// <summary>
        /// Loads a pack sprite, e.g. "tomato_3_ripe" or "hint_water". Returns
        /// null and warns if it is missing, rather than throwing - a half-built
        /// pack should leave the scene builder usable with holes in it, not
        /// stop it dead.
        /// </summary>
        public static Sprite Load(string name)
        {
            string path = PathOf(name);
            if (path == null)
            {
                Debug.LogWarning($"[LGH] Art pack sprite '{name}' not found under {Folder}. " +
                                 "Run 'npm install && node build-art.mjs' in tools/art, then reimport.");
                return null;
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>True when the pack has been built into this clone.</summary>
        public static bool IsBuilt => Directory.Exists(Folder) && Index().Count > 0;

        /// <summary>Forgets the cached index. Call after rebuilding the pack.</summary>
        public static void Refresh() => _index = null;

        private static string PathOf(string name) =>
            Index().TryGetValue(name, out string path) ? path : null;

        private static Dictionary<string, string> Index()
        {
            if (_index != null) return _index;

            _index = new Dictionary<string, string>();
            if (!Directory.Exists(Folder)) return _index;

            foreach (string file in Directory.GetFiles(Folder, "*.png", SearchOption.AllDirectories))
            {
                string assetPath = file.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(assetPath);

                // Two sprites sharing a name would make loads depend on folder
                // enumeration order, which is not something to debug later.
                if (_index.ContainsKey(name))
                {
                    Debug.LogWarning($"[LGH] Two art pack sprites are both named '{name}'. " +
                                     $"Keeping {_index[name]}, ignoring {assetPath}.");
                    continue;
                }

                _index[name] = assetPath;
            }

            return _index;
        }
    }
}
