using System.IO;
using UnityEditor;
using UnityEngine;

namespace LGH.EditorTools
{
    /// <summary>
    /// Draws stand-in sprites in code so the garden is playable before any real
    /// art exists. It is scaffolding, not art direction.
    ///
    /// The scene builder no longer uses these - it builds from the 2D asset
    /// pack in <see cref="ArtPack"/> (see docs/ART.md). They are kept, and kept
    /// runnable from the menu, as the quickest way to get a coloured blob on
    /// screen when prototyping a new screen before any art for it exists.
    /// </summary>
    public static class PlaceholderArt
    {
        public const string Folder = "Assets/_Project/Art/Placeholder";

        private static readonly Color Soil = new Color(0.55f, 0.40f, 0.28f);
        private static readonly Color Stem = new Color(0.35f, 0.65f, 0.28f);
        private static readonly Color Leaf = new Color(0.45f, 0.78f, 0.35f);
        private static readonly Color Fruit = new Color(0.90f, 0.28f, 0.24f);
        private static readonly Color Seed = new Color(0.42f, 0.30f, 0.18f);
        private static readonly Color Water = new Color(0.35f, 0.65f, 0.95f);
        private static readonly Color Weed = new Color(0.55f, 0.72f, 0.25f);
        private static readonly Color Gold = new Color(0.98f, 0.78f, 0.22f);

        /// <summary>Creates every placeholder sprite. Safe to run repeatedly.</summary>
        [MenuItem("Little Garden Helpers/Regenerate Placeholder Art", priority = 20)]
        public static void GenerateAll()
        {
            Directory.CreateDirectory(Folder);

            WriteSoil("soil", 256);

            WriteSeedling("plant_0_seed", 256);
            WriteSprout("plant_1_sprout", 256);
            WriteLeafy("plant_2_leafy", 256, withFruit: false);
            WriteLeafy("plant_3_ripe", 256, withFruit: true);

            WriteDrop("hint_water", 128);
            WriteWeed("hint_weed", 128);
            WriteStar("hint_harvest", 128);
            WriteSeedIcon("hint_plant", 128);

            WriteSolid("white", 16, Color.white);

            AssetDatabase.Refresh();
            ImportAllAsSprites();
        }

        public static Sprite Load(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/{name}.png");

        // ---------------------------------------------------------------------
        // Shapes
        // ---------------------------------------------------------------------

        private static void WriteSoil(string name, int size)
        {
            Texture2D tex = Blank(size);
            RoundedRect(tex, 8, 8, size - 8, size - 8, 28, Soil);
            // A lighter band along the top reads as light falling on the bed.
            RoundedRect(tex, 18, size - 70, size - 18, size - 18, 20, Lighten(Soil, 0.12f));
            Save(tex, name);
        }

        private static void WriteSeedling(string name, int size)
        {
            Texture2D tex = Blank(size);
            Circle(tex, size / 2, 70, 16, Seed);
            Save(tex, name);
        }

        private static void WriteSprout(string name, int size)
        {
            Texture2D tex = Blank(size);
            Rect(tex, size / 2 - 5, 50, size / 2 + 5, 120, Stem);
            Circle(tex, size / 2 - 26, 112, 22, Leaf);
            Circle(tex, size / 2 + 26, 112, 22, Leaf);
            Save(tex, name);
        }

        private static void WriteLeafy(string name, int size, bool withFruit)
        {
            Texture2D tex = Blank(size);
            Rect(tex, size / 2 - 6, 50, size / 2 + 6, 178, Stem);
            Circle(tex, size / 2 - 30, 110, 26, Leaf);
            Circle(tex, size / 2 + 30, 110, 26, Leaf);
            Circle(tex, size / 2 - 40, 158, 32, Leaf);
            Circle(tex, size / 2 + 40, 158, 32, Leaf);
            Circle(tex, size / 2, 190, 28, Leaf);

            if (withFruit)
            {
                Circle(tex, size / 2 - 34, 132, 18, Fruit);
                Circle(tex, size / 2 + 36, 168, 18, Fruit);
                Circle(tex, size / 2 + 4, 150, 16, Fruit);
            }

            Save(tex, name);
        }

        private static void WriteDrop(string name, int size)
        {
            Texture2D tex = Blank(size);
            Circle(tex, size / 2, size / 2 - 10, 34, Water);
            Triangle(tex, size / 2, size - 18, size / 2 - 26, size / 2 + 4, size / 2 + 26, size / 2 + 4, Water);
            Save(tex, name);
        }

        private static void WriteWeed(string name, int size)
        {
            Texture2D tex = Blank(size);
            Rect(tex, size / 2 - 4, 20, size / 2 + 4, size - 34, Weed);
            Circle(tex, size / 2 - 24, size - 52, 20, Weed);
            Circle(tex, size / 2 + 24, size - 40, 20, Weed);
            Circle(tex, size / 2, size - 28, 18, Weed);
            Save(tex, name);
        }

        private static void WriteStar(string name, int size)
        {
            Texture2D tex = Blank(size);
            int c = size / 2;
            Circle(tex, c, c, 30, Gold);
            Triangle(tex, c, size - 12, c - 24, c + 6, c + 24, c + 6, Gold);
            Triangle(tex, c, 12, c - 24, c - 6, c + 24, c - 6, Gold);
            Triangle(tex, 12, c, c - 6, c - 24, c - 6, c + 24, Gold);
            Triangle(tex, size - 12, c, c + 6, c - 24, c + 6, c + 24, Gold);
            Save(tex, name);
        }

        private static void WriteSeedIcon(string name, int size)
        {
            Texture2D tex = Blank(size);
            Circle(tex, size / 2, size / 2, 28, Seed);
            Circle(tex, size / 2 + 8, size / 2 + 8, 8, Lighten(Seed, 0.3f));
            Save(tex, name);
        }

        private static void WriteSolid(string name, int size, Color color)
        {
            Texture2D tex = Blank(size);
            Rect(tex, 0, 0, size, size, color);
            Save(tex, name);
        }

        // ---------------------------------------------------------------------
        // Drawing helpers
        // ---------------------------------------------------------------------

        private static Texture2D Blank(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var clear = new Color[size * size];
            tex.SetPixels(clear);
            return tex;
        }

        private static void Circle(Texture2D tex, int cx, int cy, int r, Color color)
        {
            int rSq = r * r;
            for (int y = Mathf.Max(0, cy - r); y < Mathf.Min(tex.height, cy + r + 1); y++)
            {
                for (int x = Mathf.Max(0, cx - r); x < Mathf.Min(tex.width, cx + r + 1); x++)
                {
                    int dx = x - cx, dy = y - cy;
                    if (dx * dx + dy * dy <= rSq) Blend(tex, x, y, color);
                }
            }
        }

        private static void Rect(Texture2D tex, int x0, int y0, int x1, int y1, Color color)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(tex.height, y1); y++)
            for (int x = Mathf.Max(0, x0); x < Mathf.Min(tex.width, x1); x++)
                Blend(tex, x, y, color);
        }

        private static void RoundedRect(Texture2D tex, int x0, int y0, int x1, int y1, int radius, Color color)
        {
            Rect(tex, x0 + radius, y0, x1 - radius, y1, color);
            Rect(tex, x0, y0 + radius, x0 + radius, y1 - radius, color);
            Rect(tex, x1 - radius, y0 + radius, x1, y1 - radius, color);

            Circle(tex, x0 + radius, y0 + radius, radius, color);
            Circle(tex, x1 - radius, y0 + radius, radius, color);
            Circle(tex, x0 + radius, y1 - radius, radius, color);
            Circle(tex, x1 - radius, y1 - radius, radius, color);
        }

        private static void Triangle(Texture2D tex, int ax, int ay, int bx, int by, int cx, int cy, Color color)
        {
            int minX = Mathf.Max(0, Mathf.Min(ax, Mathf.Min(bx, cx)));
            int maxX = Mathf.Min(tex.width - 1, Mathf.Max(ax, Mathf.Max(bx, cx)));
            int minY = Mathf.Max(0, Mathf.Min(ay, Mathf.Min(by, cy)));
            int maxY = Mathf.Min(tex.height - 1, Mathf.Max(ay, Mathf.Max(by, cy)));

            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                if (InTriangle(x, y, ax, ay, bx, by, cx, cy)) Blend(tex, x, y, color);
            }
        }

        private static bool InTriangle(int px, int py, int ax, int ay, int bx, int by, int cx, int cy)
        {
            float d1 = Sign(px, py, ax, ay, bx, by);
            float d2 = Sign(px, py, bx, by, cx, cy);
            float d3 = Sign(px, py, cx, cy, ax, ay);

            bool anyNeg = d1 < 0 || d2 < 0 || d3 < 0;
            bool anyPos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(anyNeg && anyPos);
        }

        private static float Sign(int px, int py, int ax, int ay, int bx, int by) =>
            (px - bx) * (ay - by) - (ax - bx) * (py - by);

        private static void Blend(Texture2D tex, int x, int y, Color color) => tex.SetPixel(x, y, color);

        private static Color Lighten(Color c, float amount) =>
            new Color(Mathf.Min(1f, c.r + amount), Mathf.Min(1f, c.g + amount), Mathf.Min(1f, c.b + amount), c.a);

        private static void Save(Texture2D tex, string name)
        {
            tex.Apply();
            File.WriteAllBytes($"{Folder}/{name}.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// <summary>
        /// PNGs land as plain textures; the UI needs them as sprites. Without
        /// this every Image would silently refuse the asset.
        /// </summary>
        private static void ImportAllAsSprites()
        {
            foreach (string path in Directory.GetFiles(Folder, "*.png"))
            {
                string assetPath = path.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }
    }
}
