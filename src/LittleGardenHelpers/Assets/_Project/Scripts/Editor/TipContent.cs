using LGH.Runtime;
using UnityEditor;
using UnityEngine;

namespace LGH.EditorTools
{
    /// <summary>
    /// The twenty starter "Did you know?" tips, shown on the loading screen and
    /// on the main menu's tip board.
    ///
    /// Every one is five to seven words, at most 37 characters, true of a
    /// Philippine home garden, and paired with a glyph that says the same
    /// thing - so a child who cannot yet read the sentence still gets the
    /// picture. Every one is also checkable by a teacher, which is the bar:
    /// pechay really does mature in about a month, okra pods really do go
    /// fibrous if left on the plant, and butterflies really are pollinators.
    ///
    /// Crop names here are the in-game displayName - Tomato, Eggplant, Okra,
    /// Pechay. If the crop assets are ever renamed, tips 13 to 16 are renamed
    /// in the same change: a tip and a seed packet must never disagree about
    /// what a crop is called.
    ///
    /// This seeds the asset, and re-seeds it: like QuizContent, SoundContent
    /// and AchievementContent, CreateOrUpdate **replaces** the list, so a
    /// twenty-first tip typed into the Inspector survives until the next
    /// 'Build Sample Garden Scene' and no longer. A tip that is meant to stay
    /// is a row in the table below, which is the same rule
    /// docs/ARCHITECTURE.md §4 states for starter content generally.
    ///
    /// Growing the set is safe for a child who is mid-bag either way: TipBag
    /// revalidates the stored order against the count and reshuffles if it no
    /// longer fits.
    /// </summary>
    public static class TipContent
    {
        public const string AssetPath = "Assets/_Project/Resources/Content/Tips_Garden.asset";

        /// <summary>
        /// id, text, glyph. The order is the authored order; the shuffle bag
        /// decides what a child actually sees, so this is a list to read
        /// rather than a running order.
        /// </summary>
        private static readonly (string Id, string Text, string Glyph)[] Tips =
        {
            ("tip_water_daily",   "Plants drink water every day.",        "hint_water"),
            ("tip_water_soil",    "Water the soil, not the leaves.",      "icon_water_drop"),
            ("tip_water_morning", "Water early in the morning.",          "icon_sun"),
            ("tip_water_toomuch", "Too much water hurts the roots.",      "icon_water_drop"),
            ("tip_weed_steal",    "Weeds steal food from your plants.",   "hint_weed"),
            ("tip_weed_root",     "Pull a weed out with its root.",       "weed"),
            ("tip_sun_food",      "Plants make food from sunlight.",      "icon_sun"),
            ("tip_sun_lots",      "Most vegetables need lots of sun.",    "icon_sun"),
            ("tip_plant_needs",   "A plant needs soil, water and sun.",   "tool_seed_packet"),
            ("tip_seed_deep",     "Do not plant a seed too deep.",        "hint_plant"),
            ("tip_soil_good",     "Good soil is soft and dark.",          "soil"),
            ("tip_soil_dry",      "Dry soil turns pale and hard.",        "soil_dry"),
            ("tip_tomato",        "Tomatoes turn from green to red.",     "tomato_3_ripe"),
            ("tip_eggplant",      "Eggplant grows shiny and purple.",     "eggplant_3_ripe"),
            ("tip_okra",          "Okra tastes best when it is small.",   "okra_3_ripe"),
            ("tip_pechay",        "Pechay leaves are ready in one month.", "pechay_3_ripe"),
            ("tip_harvest",       "Pick ripe food so more can grow.",     "hint_harvest"),
            ("tip_butterfly",     "Butterflies help flowers make seeds.", "butterfly"),
            ("tip_hands",         "Wash your hands after gardening.",     "tool_glove"),
            ("tip_basket",        "Carry picked food in a basket.",       "tool_basket"),
        };

        public static TipsAsset CreateOrUpdate()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TipsAsset>(AssetPath);
            bool isNew = asset == null;
            if (isNew) asset = ScriptableObject.CreateInstance<TipsAsset>();

            asset.id = "garden";

            var tips = new Tip[Tips.Length];
            for (int i = 0; i < Tips.Length; i++)
            {
                tips[i] = new Tip
                {
                    id = Tips[i].Id,
                    text = Tips[i].Text,
                    glyph = ArtPack.Load(Tips[i].Glyph)
                };
            }
            asset.tips = tips;

            if (isNew) AssetDatabase.CreateAsset(asset, AssetPath);
            EditorUtility.SetDirty(asset);

            return asset;
        }
    }
}
