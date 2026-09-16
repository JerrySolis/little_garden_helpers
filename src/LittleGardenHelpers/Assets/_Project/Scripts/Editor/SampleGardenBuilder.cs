using System.Collections.Generic;
using System.IO;
using LGH.Runtime;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LGH.EditorTools
{
    /// <summary>
    /// Builds the playable garden scene from scratch: the crop assets, the plot
    /// prefab, and a wired-up scene, all drawn from the 2D asset pack.
    ///
    /// This exists so the scene can be rebuilt identically by anyone instead of
    /// being a hand-assembled artefact only one teammate knows how to repair.
    /// Re-running it overwrites the generated assets and leaves your own work
    /// alone, because everything it touches lives under Generated paths.
    /// </summary>
    public static class SampleGardenBuilder
    {
        // Content lives under Resources/ so ResourceSystem picks it up with no
        // reference wiring at all: a new crop asset here is simply found.
        private const string ContentFolder = "Assets/_Project/Resources/Content";
        private const string PrefabFolder = "Assets/_Project/Prefabs";
        private const string SceneFolder = "Assets/_Project/Scenes";
        private const string PlotPrefabPath = PrefabFolder + "/GardenPlot.prefab";
        private const string ScenePath = SceneFolder + "/Garden.unity";

        // Loading is a real scene and Garden is not the first one any more.
        // It is called Loading, not Boot, on purpose: GameState.Boot already
        // exists and means something else, and two things called Boot - one a
        // scene, one a state - in a three-person team's stand-ups is a bug
        // waiting to be typed. docs/UI.md §6.2.
        private const string LoadingScenePath = SceneFolder + "/Loading.unity";

        private const int PlotCount = 4;

        // The scene's organiser roots. Empty GameObjects with an identity
        // transform whose only job is to make the Hierarchy window readable:
        // three obvious groups instead of one flat list. Nothing is looked up
        // by these names at runtime, so renaming one is a readability change,
        // not a breaking one. Kept in step with docs/ARCHITECTURE.md.
        private const string SystemsRoot = "--- SYSTEMS ---";
        private const string WorldRoot = "--- WORLD ---";
        private const string UiRoot = "--- UI ---";

        /// <summary>
        /// THE CROP TABLE. Every growth and care number the game ships lives
        /// here and nowhere else; the four assets under Resources/Content are
        /// generated from it by 'Little Garden Helpers > Rebuild Crop Assets'.
        /// Editing an asset in the Inspector is lost on the next rebuild - edit
        /// this table instead. The numbers are docs/GROWTH.md §3.1.
        ///
        /// The rule every row has to satisfy is G > max(D, S), where G is the
        /// stages summed, D is DryOut, and S is WeedInterval x MaxWeeds. It says
        /// a plant left alone runs dry AND chokes on weeds before it could ever
        /// ripen, so watering alone cannot save it and weeding alone cannot
        /// either. CropAssetTests enforces it against the generated assets.
        ///
        /// Weeds keep one interval for the whole garden - weeds grow in soil,
        /// not in a species - while thirst differs by crop, eggplant soonest.
        ///
        /// The order of this array is the order the seed packets appear in,
        /// written into each asset as displayOrder. Pechay is first because it
        /// is the demo crop: three minutes end to end, so a fresh profile opens
        /// on the one crop whose whole plant-water-weed-harvest loop fits in a
        /// single session. The other three follow in real-world speed order and
        /// run in hours, which is what the manuscript's "real-world plant growth
        /// cycle" claim rests on.
        ///
        /// The sprite names here must match the art pack, and each crop needs
        /// exactly one more sprite than it has stages - see PlantDefinitionAsset.
        /// </summary>
        private static readonly (string Id, string Display, int[] Stages,
                                 int DryOut, int WeedInterval, int MaxWeeds)[] Crops =
        {
            //                                stages (s)                       G      dry-out  weed    max
            ("pechay",   "Pechay",   new[] {    40,    60,     80 }, /*    3 min */    120,      50, 3),
            ("okra",     "Okra",     new[] { 32400, 54000,  72000 }, /*    44 h  */ 122400,   43200, 3),
            ("tomato",   "Tomato",   new[] { 50400, 82800, 111600 }, /*    68 h  */ 136800,   43200, 3),
            ("eggplant", "Eggplant", new[] { 68400,111600, 151200 }, /*    92 h  */ 108000,   43200, 3),
        };

        // =====================================================================
        // TODO(Jerry): the credits.
        //
        // THIS IS THE ONE PLACE THE NAMES LIVE. Replace the three bracketed
        // placeholders below with the real names, re-run
        // 'Little Garden Helpers > Build Sample Garden Scene', and the credits
        // card is correct. Nothing else needs editing - not the panel, not the
        // scene, not a prefab.
        //
        // Four decisions are still open and all four are one edit here:
        //   - the other three names (two teammates and the adviser);
        //   - whether a fifth row credits AI assistance;
        //   - whether the school is named - that goes in NoteText below, as
        //     "Made at [School Name]." on the first line;
        //   - whether "Teacher" should read "Adviser" (Teacher is the Grade 3
        //     word, which is why it is the default).
        //
        // Names clip past about 36 characters - a 30-character Filipino name
        // at TMP 40 is about 576 units against a 704-unit well, so it fits.
        // Confirm the real ones before beta. Six rows is the ceiling; a
        // seventh needs a ScrollRect, which is a backlog item.
        //
        // Every maker gets a garden tool as an avatar, which is why this
        // screen needs zero new art. docs/UI.md §6.1.
        // =====================================================================
        private static readonly (string Name, string Role, string Glyph)[] Makers =
        {
            ("Jerry Solis",     "Programmer", "tool_trowel"),
            ("[Team member 2]", "Artist",     "tool_watering_can"),
            ("[Team member 3]", "Designer",   "tool_basket"),
            ("[Adviser]",       "Teacher",    "icon_book"),
        };

        /// <summary>
        /// What the credits card's 510-unit grid holds at 120 a row: six. The
        /// team is five, so this is slack, not a cliff - but it is asserted in
        /// BuildDevelopersPanel because a silently clipped row is how the
        /// badges cabinet lost three badges.
        /// </summary>
        private const int MaxMakerRows = 6;

        /// <summary>
        /// Two lines at TMP 32, centred. The longest is 28 characters, about
        /// 430 units against 800 available, so neither wraps - and the block
        /// holds exactly two lines, so a school name past about 50 characters
        /// does not fit. See the TODO above.
        /// </summary>
        private const string NoteText = "Made for our school project.\nThank you for playing!";

        // The horizon, in canvas units above the canvas centre. Sky above it,
        // ground below it, set dressing standing on it.
        //
        // It is measured from the CENTRE on purpose. Anchoring the sky to the
        // top and the ground to the bottom with fixed heights looks right on a
        // 1080x1920 tablet and opens a bare stripe between them on a tall 20:9
        // phone. Pinned to the centre, the two layers always meet.
        private const float HorizonY = 400f;

        // How far the world layers reach past the canvas edge. A tablet wider
        // than the 1080-unit reference stretches the canvas outward, and this
        // is the slack that keeps the sky in the corners rather than
        // letterboxing the scene.
        private const float Overscan = 80f;

        private static readonly Color Sky = new Color(0.63f, 0.84f, 0.96f);

        // The art pack's own ink, #3A3226 - the colour every sprite in the pack
        // is outlined in. The scene used to carry a second, lighter ink
        // (#384733), which put text a shade off every outline beside it and
        // measured 3.98:1 on button_green and 3.81:1 on button_blue - both
        // under WCAG AA. This value lifts every text pair by about 1.3x:
        // 5.09:1 on green, 4.87:1 on blue, 11.72:1 on panel_cream.
        //
        // Seven runtime views hold the same colour for labels they build
        // themselves - SeedPicker, AchievementsScreen, ProgressScreen,
        // MainMenuScreen, DevelopersScreen, SettingsScreen and MarketScreen.
        // Change all eight together or the scene grows a second ink again.
        // See docs/UI.md §1.
        private static readonly Color Ink = new Color(0.227f, 0.196f, 0.149f);

        // Text that is present but secondary: a progress line, a badge summary.
        // 0.80 measures 6.40:1 on cream and passes AA; the 0.45-0.65 alphas
        // this replaced measured 2.27:1 and 3.58:1 and did not.
        private static readonly Color MutedInk = new Color(0.227f, 0.196f, 0.149f, 0.80f);

        // A property rather than the const itself, so branching on it does not
        // make the other branch unreachable code as far as the compiler knows.
        private static bool EconomyOn => LGH.Core.EconomySettings.EconomyEnabled;

        [MenuItem("Little Garden Helpers/Build Sample Garden Scene", priority = 0)]
        public static void Build()
        {
            // TextMeshPro needs its font assets in the project or every label
            // renders blank. Importing them triggers a reload, so this has to be
            // a separate run rather than something we push through here.
            if (TMP_Settings.instance == null)
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                EditorUtility.DisplayDialog(
                    "TextMeshPro resources imported",
                    "TextMeshPro's essential resources were missing and have just been imported.\n\n" +
                    "Run 'Little Garden Helpers > Build Sample Garden Scene' once more to build the scene.",
                    "OK");
                return;
            }

            // Building replaces whatever scene is open, so give the user the
            // usual chance to save first rather than discarding their work.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolders();

            // The scene is built out of the 2D asset pack. Its PNGs are
            // committed, so this only fails on a clone where they have not been
            // fetched - which is worth saying plainly rather than building a
            // scene full of invisible sprites.
            ArtPack.Refresh();
            if (!ArtPack.IsBuilt)
            {
                EditorUtility.DisplayDialog(
                    "Art pack missing",
                    "No sprites were found in " + ArtPack.Folder + ".\n\n" +
                    "If you have Git LFS set up, run 'git lfs pull'. To rebuild the pack from " +
                    "source, run 'npm install' then 'node build-art.mjs' in tools/art.\n\n" +
                    "See docs/ART.md.",
                    "OK");
                return;
            }

            // The loading scene first, the garden second, so the garden is
            // what is left open at the end - which is what the dialog below
            // says and what somebody who just ran this wants to press Play on.
            BuildLoadingScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single));

            // Open the empty scene before creating anything: the prefab is built
            // from a temporary GameObject, and that must not be born into - and
            // dirty - the scene the user happens to have open.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // The crop assets are written to Resources/ here; nothing holds a
            // reference to them, because ResourceSystem finds them at runtime.
            CreateCrops();
            GameObject plotPrefab = CreatePlotPrefab();
            BuildScene(scene, plotPrefab);

            SetBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[LGH] Scenes built: {LoadingScenePath} (build index 0) and {ScenePath} " +
                      "(build index 1). Press Play and tap a plot.");
            EditorUtility.DisplayDialog(
                "Garden built",
                "Opened " + ScenePath + ".\n\nPress Play, then tap a plot:\n" +
                "empty plants a seed, thirsty gets watered, weedy gets weeded, ripe gets harvested.\n\n" +
                "To see the loading screen, open " + LoadingScenePath + " and press Play there - " +
                "or build the APK, which starts at build index 0.",
                "Nice");
        }

        /// <summary>
        /// Loading at 0, Garden at 1, stated rather than accumulated.
        ///
        /// This replaced an AddSceneToBuildSettings that inserted each scene at
        /// index 0 as it was built, which meant the LAST scene built was the
        /// one the APK opened on. With two scenes that is a coin toss decided
        /// by the order of two lines in Build(), and getting it wrong ships an
        /// APK that opens straight into the garden and looks exactly like a
        /// loading screen that "did not work". docs/UI.md §6.5 B6.
        /// </summary>
        private static void SetBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(LoadingScenePath, true),
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static void EnsureFolders()
        {
            foreach (string folder in new[] { ContentFolder, PrefabFolder, SceneFolder })
            {
                Directory.CreateDirectory(folder);
            }
            AssetDatabase.Refresh();
        }

        // ---------------------------------------------------------------------
        // Crop
        // ---------------------------------------------------------------------

        /// <summary>Creates or updates one crop asset per entry in Crops.</summary>
        private static PlantDefinitionAsset[] CreateCrops()
        {
            var assets = new List<PlantDefinitionAsset>();
            for (int i = 0; i < Crops.Length; i++)
            {
                assets.Add(CreateCrop(Crops[i], displayOrder: i));
            }
            return assets.ToArray();
        }

        /// <summary>
        /// Rewrites the four crop assets without rebuilding the scene, for when
        /// only a growth timing or the packet order has changed.
        /// </summary>
        [MenuItem("Little Garden Helpers/Rebuild Crop Assets", priority = 22)]
        public static void RebuildCropsFromMenu()
        {
            ArtPack.Refresh();
            if (!ArtPack.IsBuilt)
            {
                Debug.LogError("[LGH] No sprites found in " + ArtPack.Folder +
                               ". Run 'git lfs pull'. Crop assets NOT rewritten.");
                return;
            }

            EnsureFolders();
            PlantDefinitionAsset[] crops = CreateCrops();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[LGH] Rewrote {crops.Length} crop assets in {ContentFolder}.");
        }

        private static PlantDefinitionAsset CreateCrop(
            (string Id, string Display, int[] Stages, int DryOut, int WeedInterval, int MaxWeeds) spec,
            int displayOrder)
        {
            string assetPath = $"{ContentFolder}/Plant_{spec.Display}.asset";

            var crop = AssetDatabase.LoadAssetAtPath<PlantDefinitionAsset>(assetPath);
            bool isNew = crop == null;
            if (isNew) crop = ScriptableObject.CreateInstance<PlantDefinitionAsset>();

            crop.id = spec.Id;
            crop.displayName = spec.Display;
            crop.displayOrder = displayOrder;

            crop.stageDurationsSeconds = spec.Stages;
            crop.secondsToDryOut = spec.DryOut;
            crop.weedSpawnIntervalSeconds = spec.WeedInterval;
            crop.maxWeedsBeforeStall = spec.MaxWeeds;

            // One sprite per stage plus one for the ripe plant: 3 stages, 4 sprites.
            crop.stageSprites = new[]
            {
                ArtPack.Load($"{spec.Id}_0_seed"),
                ArtPack.Load($"{spec.Id}_1_sprout"),
                ArtPack.Load($"{spec.Id}_2_leafy"),
                ArtPack.Load($"{spec.Id}_3_ripe")
            };

            if (isNew) AssetDatabase.CreateAsset(crop, assetPath);
            EditorUtility.SetDirty(crop);
            return crop;
        }

        // ---------------------------------------------------------------------
        // Plot prefab
        // ---------------------------------------------------------------------

        private static GameObject CreatePlotPrefab()
        {
            var root = new GameObject("GardenPlot", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(320, 320);

            Image soil = root.GetComponent<Image>();
            soil.sprite = ArtPack.Load("soil");
            soil.type = Image.Type.Simple;

            Button button = root.GetComponent<Button>();
            button.targetGraphic = soil;
            button.transition = Selectable.Transition.None; // GardenPlotView animates the press

            // Layers are created in draw order, back to front: the watered bed
            // is the root image, the cracked dry bed fades in over it, then the
            // planting hole, the weeds, the plant, and the timber frame last so
            // the bed reads as something the plant sits inside.
            Image dry = MakeImage("SoilDry", rect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            dry.sprite = ArtPack.Load("soil_dry");
            dry.raycastTarget = false;
            dry.enabled = false;

            Image hole = MakeImage("SoilHole", rect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            hole.sprite = ArtPack.Load("soil_hole");
            hole.raycastTarget = false;
            hole.enabled = false;

            Image weedImage = MakeImage("Weeds", rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, -10), new Vector2(170, 170), pivotY: 0f);
            weedImage.sprite = ArtPack.Load("weed");
            weedImage.raycastTarget = false;
            weedImage.preserveAspect = true;
            weedImage.enabled = false;

            Image plant = MakeImage("Plant", rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 12), new Vector2(240, 240), pivotY: 0f);
            plant.raycastTarget = false;
            plant.preserveAspect = true;

            Image frame = MakeImage("Frame", rect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            frame.sprite = ArtPack.Load("plot_frame");
            frame.raycastTarget = false;

            // Water meter: the pack's own track art with the water fill
            // revealed inside it.
            //
            // 192 x 48 is not a taste decision. Both sprites are 512 x 128, and
            // Image.Type.Filled does NOT slice - the fill is drawn whole and
            // then revealed, so any rect that is not 4:1 squashes its rounded
            // caps. 192 x 48 is exactly 4:1, which is also 6.5 mm tall on the
            // 800x1280 floor tablet; the 26-unit bar this replaced was 3.1 mm,
            // too small for a child to read the mechanic growth depends on.
            Image meterBg = MakeImage("WaterMeter", rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -14), new Vector2(192, 48), pivotY: 1f);
            meterBg.sprite = ArtPack.Load("meter_frame");
            meterBg.type = Image.Type.Simple;
            meterBg.preserveAspect = false;
            meterBg.raycastTarget = false;

            // The fill is authored inset inside the same 512 x 128 space as the
            // frame, so stretching both to the same rect stacks them with no
            // offsets of their own.
            Image meterFill = MakeImage("Fill", meterBg.rectTransform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            meterFill.sprite = ArtPack.Load("meter_fill_water");
            meterFill.type = Image.Type.Filled;
            meterFill.fillMethod = Image.FillMethod.Horizontal;
            meterFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            meterFill.fillAmount = 1f;
            meterFill.raycastTarget = false;

            // Bottom right, on bare soil. At the top right the disc collided
            // with the taller meter and covered the crop at every stage past
            // sprout - which is the one thing on screen the game is teaching.
            // 96 is the secondary-disc size, shared with the mute button.
            Image hint = MakeImage("Hint", rect, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-14, 14), new Vector2(96, 96), pivotX: 1f, pivotY: 0f);
            hint.raycastTarget = false;
            hint.preserveAspect = true;

            // The weed count sits on a cream chip because a green number on
            // bare soil measures 1.28:1 - effectively invisible. Ink on cream
            // is 11.72:1 no matter what is behind the plot. GardenPlotView
            // toggles this chip, and the label inside it stretches to fill.
            Image weedBadge = MakeImage("WeedBadge", rect, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(14, -76), new Vector2(76, 64), pivotX: 0f, pivotY: 1f);
            weedBadge.sprite = ArtPack.Load("panel_cream");
            weedBadge.type = Image.Type.Sliced;
            // panel_cream's 9-slice border is 80 px a side; on a 64-tall chip
            // the two borders would overlap, so they are scaled to 20 each.
            weedBadge.pixelsPerUnitMultiplier = 4f;
            weedBadge.raycastTarget = false;

            TMP_Text weeds = MakeLabel("WeedCount", weedBadge.rectTransform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, 40, TextAlignmentOptions.Center);
            weeds.color = Ink;

            var view = root.AddComponent<GardenPlotView>();
            var so = new SerializedObject(view);
            so.FindProperty("button").objectReferenceValue = button;
            so.FindProperty("soilImage").objectReferenceValue = soil;
            so.FindProperty("dryOverlay").objectReferenceValue = dry;
            so.FindProperty("holeImage").objectReferenceValue = hole;
            so.FindProperty("weedImage").objectReferenceValue = weedImage;
            so.FindProperty("weedSprite").objectReferenceValue = ArtPack.Load("weed");
            so.FindProperty("weedPatchSprite").objectReferenceValue = ArtPack.Load("weed_patch");

            // Set here as well as on the rect above, because the view swaps the
            // rect to these when the plot crosses the patch threshold. The
            // first must match the rect the Weeds image was built with.
            so.FindProperty("weedSize").vector2Value = new Vector2(170, 170);
            so.FindProperty("weedPatchSize").vector2Value = new Vector2(300, 300);
            so.FindProperty("plantImage").objectReferenceValue = plant;
            so.FindProperty("hintIcon").objectReferenceValue = hint;

            // Wrapper and value are wired as a pair. The view hides the
            // wrapper and writes the value, and knows nothing about how the
            // two are nested.
            so.FindProperty("waterMeter").objectReferenceValue = meterBg.gameObject;
            so.FindProperty("waterFill").objectReferenceValue = meterFill;
            so.FindProperty("weedBadge").objectReferenceValue = weedBadge.gameObject;
            so.FindProperty("weedLabel").objectReferenceValue = weeds;

            // Indexed by PlotAction: StillGrowing, Planted, Watered, Weeded, Harvested.
            SerializedProperty hints = so.FindProperty("hintSprites");
            hints.arraySize = 5;
            hints.GetArrayElementAtIndex(0).objectReferenceValue = null;
            hints.GetArrayElementAtIndex(1).objectReferenceValue = ArtPack.Load("hint_plant");
            hints.GetArrayElementAtIndex(2).objectReferenceValue = ArtPack.Load("hint_water");
            hints.GetArrayElementAtIndex(3).objectReferenceValue = ArtPack.Load("hint_weed");
            hints.GetArrayElementAtIndex(4).objectReferenceValue = ArtPack.Load("hint_harvest");
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlotPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------------------------------------------------------------
        // Scene
        // ---------------------------------------------------------------------

        private static Transform MakeSceneRoot(string name) => new GameObject(name).transform;

        private static void BuildScene(Scene scene, GameObject plotPrefab)
        {
            // Built first so they land in this order in the Hierarchy.
            Transform systems = MakeSceneRoot(SystemsRoot);
            Transform world = MakeSceneRoot(WorldRoot);
            Transform ui = MakeSceneRoot(UiRoot);

            // Every crop the ResourceSystem finds is offered in the seed
            // picker, and each plot is then simulated and drawn with the crop
            // actually growing in it.

            // AudioListener is not optional and it is easy to lose. Unity's
            // stock Main Camera carries one; a camera built from script does
            // not, and a scene with no listener plays nothing at all - the
            // Console says so once and then goes quiet about it.
            // AudioManager's mute is AudioListener.volume, so without this the
            // speaker button has nothing to switch either.
            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(world, false);
            Camera camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Sky;
            camera.orthographic = true;

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem.transform.SetParent(systems, false);
            // The project is Input System only; StandaloneInputModule would
            // compile and then silently deliver no clicks at all.
            eventSystem.AddComponent<InputSystemUIInputModule>();

            // The ResourceSystem loads itself on first use, so this object is
            // not what makes it work - it is here so the loader is visible in
            // the Hierarchy and logs what it found when you press Play.
            var resourceSystemGo = new GameObject("ResourceSystem");
            resourceSystemGo.transform.SetParent(systems, false);
            resourceSystemGo.AddComponent<ResourceSystem>();

            var audioManagerGo = new GameObject("AudioManager");
            audioManagerGo.transform.SetParent(systems, false);
            audioManagerGo.AddComponent<AudioManager>();

            // Content assets first: the bootstrap needs the badge catalogue, and
            // GardenScreen needs a quiz to fall back on. At runtime it uses
            // ResourceSystem.AllQuizzes and shows the picker; this reference is
            // only for a scene built without Resources/ - hence [0].
            QuizAsset quiz = QuizContent.CreateAll()[0];
            AchievementContent.CreateOrUpdate();
            SoundContent.CreateOrUpdate();

            // Nothing in either scene holds a reference to this - the loading
            // screen and the tip board both read it through ResourceSystem -
            // so it is created here beside the other starter content rather
            // than in the loading scene that shows it first.
            TipContent.CreateOrUpdate();

            var bootstrapGo = new GameObject("Game");
            bootstrapGo.transform.SetParent(systems, false);
            // GameManager detaches itself in Awake before calling
            // DontDestroyOnLoad, which only accepts a root object. Parenting it
            // here is purely so the Hierarchy reads well in the editor.
            //
            // Its Plant Catalogue and badge catalogue are deliberately left
            // empty: GameManager reads them from the ResourceSystem, so a new
            // crop asset under Resources/ is picked up without anyone editing
            // the scene. The serialized fields remain as a testing override.
            GameManager gameManager = bootstrapGo.AddComponent<GameManager>();

            // Passed in rather than left at its default so the daily jobs' count
            // of plots and PlotManager's can never drift, exactly as the menu's is.
            var gameManagerSo = new SerializedObject(gameManager);
            gameManagerSo.FindProperty("plotCount").intValue = PlotCount;
            gameManagerSo.ApplyModifiedPropertiesWithoutUndo();

            // The garden the plots stand in. Its own canvas, behind the UI, so
            // a plot redrawing twice a second cannot drag the scenery into the
            // rebuild with it.
            //
            // The garden gets no helper: the -584..-920 band she would stand in
            // is LearnButton, BadgesButton/ProgressButton and MessagePanel, so a
            // shared world prop there would sit behind three buttons.
            ButterflyDrift butterfly = BuildWorld(world);

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(ui, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            ApplyScaler(canvasGo.GetComponent<CanvasScaler>());

            RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();

            // There is deliberately no full-screen Background image here any
            // more. The world canvas draws the sky, and the camera already
            // clears to the same colour behind it, so a white quad stretched
            // over the whole screen was a screen of alpha blending per frame
            // for nothing - the expensive kind of nothing on a low-end tablet.

            // HUD
            //
            // panel_cream rather than a tinted white quad, and not panel_sky:
            // panel_sky's fill IS the sky colour the world canvas paints behind
            // it, so it would be an invisible bar.
            Image hud = MakeImage("HUD", canvasRect, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0, -20), new Vector2(-40, 140), pivotY: 1f, stretchHorizontally: true);
            hud.sprite = ArtPack.Load("panel_cream");
            hud.type = Image.Type.Sliced;
            // Required, not cosmetic: panel_cream's 9-slice border is 80 px top
            // and bottom, 160 in a bar that is only 140 tall, so at multiplier
            // 1 the two borders overlap and the panel renders wrong. 2 halves
            // them to 40 each.
            hud.pixelsPerUnitMultiplier = 2f;
            hud.color = Color.white;
            hud.raycastTarget = false;

            // 198, not 28. MakeLabel always centres the pivot, so the rect runs
            // 198 - 170 = 28 to 198 + 170 = 368 in HUD-local space, which is
            // where the arithmetic below assumes it is. At 28 the same rect ran
            // from HUD-local -142, i.e. 122 units past the canvas's left edge,
            // and the left-aligned title lost roughly "My G" off the screen.
            TMP_Text title = MakeLabel("Title", hud.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(198, 0), new Vector2(340, 110), 48, TextAlignmentOptions.Left);
            title.text = "My Garden";
            title.color = Ink;

            // The title rect ends at HUD-local 368 and the 96 px mute disc
            // starts at 392: 24 px, on every device, because both are
            // left-anchored to a HUD whose left edge never moves.
            //
            // The right-hand score group is anchored to the HUD's right edge,
            // so its own spacing is device-independent too. Measured back from
            // that edge:
            //
            //     margin        24
            //     coins number  24..140   (116 wide)  anchoredPosition.x = -82
            //                    8
            //     coin icon    148..212   (64)                            -180
            //     chip gap       8
            //     points number 220..336  (116)                           -278
            //                    8
            //     star icon    344..408   (64)                            -376
            //
            // The leftmost pixel of the group is therefore always 408 from the
            // HUD's right edge, and that single number is what has to clear the
            // mute disc. The coins number is 116, four digits, because selling
            // at the Market makes 999 coins reachable (docs/UI.md §6.10, the
            // amendment to §3). The scaler blends width and height
            // (matchWidthOrHeight 0.5), so a tall phone narrows the HUD and
            // slides the group left:
            //
            //     reference   1080x1920   HUD 1040     clearance 144
            //     tall phone  1080x2400   HUD  926     clearance  30
            //     tablet       800x1280   HUD 1098.4   clearance 202
            //
            // The tall phone is the binding case, and 30 is the tightest
            // horizontal gap in the build. Move any of these and redo the
            // arithmetic rather than eyeballing it.
            BuildMuteButton(hud.rectTransform);

            // The two 24 px caption words are gone. A six-year-old reads the
            // star and the coin instantly and "points" slowly, and these are
            // the same two sprites FeedbackLayer flies into these counters - so
            // a coin from a harvested plot lands beside a coin.
            Image pointsIcon = MakeImage("PointsIcon", hud.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-376, 0), new Vector2(64, 64));
            pointsIcon.sprite = ArtPack.Load("reward_star");
            pointsIcon.preserveAspect = true;
            pointsIcon.raycastTarget = false;

            // 116 wide holds four digits at TMP 48; a number that outgrows it
            // grows leftward into its own icon rather than off the panel.
            TMP_Text points = MakeLabel("Points", hud.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-278, 0), new Vector2(116, 110), 48, TextAlignmentOptions.Right);
            points.text = "0";
            points.color = Ink;

            Image coinsIcon = MakeImage("CoinsIcon", hud.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-180, 0), new Vector2(64, 64));
            coinsIcon.sprite = ArtPack.Load("reward_coin");
            coinsIcon.preserveAspect = true;
            coinsIcon.raycastTarget = false;

            // Ink, not gold. Gold on the cream HUD measured 2.83:1, under AA
            // even for large text; the coin identity belongs to the icon, which
            // is where colour can carry meaning without carrying the reading.
            TMP_Text coins = MakeLabel("Coins", hud.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-82, 0), new Vector2(116, 110), 48, TextAlignmentOptions.Right);
            coins.text = "0";
            coins.color = Ink;

            // Vertical layout on a 1080x1920 canvas, measured from the centre.
            // Everything here is anchored to the edge it belongs to, so these
            // bands hold their distance from that edge on every device:
            //
            //   HUD          top,    (0,-20)  (-40,140)  ->  +800 .. +940
            //   SeedPicker   top,    (0,-196) (1000,296) ->  +468 .. +764
            //     Caption                                ->  +714 .. +758
            //     Row                                    ->  +474 .. +698
            //   GardenGrid   centre, (0,40)   (720,720)  ->  cells +380 .. -300
            //   LearnButton  bottom, (0,446)   (560,140) ->  -584 .. -444
            //   BadgesButton bottom, (-144,278) (272,132) ->  -748 .. -616
            //   ProgressBtn  bottom, ( 144,278) (272,132) ->  -748 .. -616
            //   MessagePanel bottom, (0,110)    (760,140) ->  -920 .. -780
            //
            // Progress SHARES the badges row rather than adding a fourth one.
            // A third 132 button plus its 32 gap costs 164 units, and the only
            // place that can come from is the grid-to-Learn gap - which is
            // already the binding constraint on the aspect envelope below, so
            // a fourth row would narrow the supported envelope instead of
            // costing nothing. Two 272-wide halves keep every number on this
            // map unchanged. See docs/UI.md section 1 for the split-button
            // role and section 7 for its dp check.
            //
            // The picker is top-anchored rather than centred: centred, its
            // distance below the HUD swung by 170 units across the devices we
            // ship to, and top-anchored it is 42 px below the HUD on all of
            // them.
            //
            // Vertical gaps this produces, in reference units:
            //
            //                                  ref   1080x2400   800x1280
            //   HUD -> caption                   42        42         42
            //   caption -> packet row            16        16         16
            //   packet row -> grid cells         94       207.3       44.7
            //   grid cells -> Learn             144       257.3       94.7
            //   Learn -> Badges                  32        32         32
            //   Badges -> Message                32        32         32
            //   Message -> screen bottom         40        40         40
            //
            // 44.7 on the 800x1280 tablet is the tightest gap in the layout.
            // Solving "grid clears the packets by 40" and "grid clears Learn by
            // 40" for the grid's y gives y <= half_h - 866 and y >= 896 -
            // half_h, which has no solution at 4:3 - so the supported portrait
            // envelope is aspect 0.45 to 0.625. See docs/UI.md §2 for the 4:3
            // fallback. Move any of these and redo the arithmetic rather than
            // eyeballing it.
            SeedPicker seedPicker = BuildSeedPicker(canvasRect);

            // Plot grid
            // GardenGrid is the unit parent: the PlotManager sits on it and
            // the plots are its children, so selecting it in the Hierarchy
            // shows the manager and everything it owns.
            var gridGo = new GameObject("GardenGrid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(PlotManager));
            RectTransform gridRect = gridGo.GetComponent<RectTransform>();
            gridRect.SetParent(canvasRect, false);
            gridRect.anchorMin = new Vector2(0.5f, 0.5f);
            gridRect.anchorMax = new Vector2(0.5f, 0.5f);
            gridRect.pivot = new Vector2(0.5f, 0.5f);
            gridRect.anchoredPosition = new Vector2(0, 40);
            gridRect.sizeDelta = new Vector2(720, 720);

            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(320, 320);
            grid.spacing = new Vector2(40, 40);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.MiddleCenter;

            var plotViews = new List<GardenPlotView>();
            for (int i = 0; i < PlotCount; i++)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(plotPrefab, gridRect);
                instance.name = $"GardenPlot_{i}";
                plotViews.Add(instance.GetComponent<GardenPlotView>());
            }

            // The plots are created here rather than spawned at runtime so the
            // garden is visible in the editor without pressing Play. The
            // PlotManager owns them from that point on.
            var plotManager = gridGo.GetComponent<PlotManager>();
            var plotManagerSo = new SerializedObject(plotManager);
            SerializedProperty plotsProp = plotManagerSo.FindProperty("plots");
            plotsProp.arraySize = plotViews.Count;
            for (int i = 0; i < plotViews.Count; i++)
            {
                plotsProp.GetArrayElementAtIndex(i).objectReferenceValue = plotViews[i];
            }
            plotManagerSo.FindProperty("plotPrefab").objectReferenceValue = plotPrefab;
            plotManagerSo.FindProperty("plotCount").intValue = PlotCount;
            plotManagerSo.ApplyModifiedPropertiesWithoutUndo();

            // The message gets a card rather than floating over whatever garden
            // art happens to be behind it, and the card starts hidden:
            // GardenScreen turns it on with the text and off with it, so the
            // panel appearing is itself the feedback rather than an empty cream
            // bar sitting there permanently.
            Image messagePanel = MakeImage("MessagePanel", canvasRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 110), new Vector2(760, 140));
            messagePanel.sprite = ArtPack.Load("panel_cream");
            messagePanel.type = Image.Type.Sliced;
            messagePanel.pixelsPerUnitMultiplier = 2.5f;
            messagePanel.raycastTarget = false;

            // The longest string, "It is still growing. Come back soon!", is
            // about 690 units at TMP 40 against 696 available, so it fits on
            // one line and the card holds two if a future string is longer.
            TMP_Text message = MakeLabel("Message", messagePanel.rectTransform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, 40, TextAlignmentOptions.Center, wrap: true);
            message.rectTransform.offsetMin = new Vector2(32, 16);
            message.rectTransform.offsetMax = new Vector2(-32, -16);
            message.text = "";
            message.color = Ink;
            messagePanel.gameObject.SetActive(false);

            // The Learn button sits between the garden and the message line, so
            // the lesson is one tap from the plots rather than behind a menu.
            //
            // "and", not "&": an ampersand is not a Grade 3 character, and the
            // book glyph is there for the children who are not reading either
            // word yet.
            Button learnButton = MakeButton("LearnButton", canvasRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 446), new Vector2(560, 140), "button_green", "Learn and Play", 48);
            AddButtonGlyph(learnButton, "icon_book", new Vector2(148, 16), new Vector2(-32, -16));

            // Badges and Progress share one row below Learn and Play, both
            // within thumb reach at the bottom of a tablet held in two hands.
            //
            // 272 + 16 + 272 is the same 560 the row above occupies, so the
            // bottom of the screen still reads as one column. The labels drop
            // from Heading 48 to Reading 40 because the label well is 168 units
            // wide instead of 380: "My Badges" at 48 does not fit, and making
            // the buttons wider than the row above them is not an option.
            //
            // Both keep a glyph. A child who cannot yet read either word can
            // still learn that the badge shape is the badges and the glove is
            // the work they have done - that is the whole of rule 3 in
            // docs/UI.md section 1.
            Button badgesButton = MakeButton("BadgesButton", canvasRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-144, 278), new Vector2(272, 132), "button_orange", "Badges", 40);
            AddButtonGlyph(badgesButton, "reward_badge", new Vector2(88, 14), new Vector2(-16, -14),
                glyphSize: 64, glyphX: 44);

            // "My Work", not "Progress". Progress is not a Grade 3 word - the
            // same test that spells the ampersand out as "and" - and at Reading
            // 40 it is also wider than the well. The panel behind this button
            // carries the same two words, so a child never has to work out that
            // what opened is what they tapped.
            Button progressButton = MakeButton("ProgressButton", canvasRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(144, 278), new Vector2(272, 132), "button_blue", "My Work", 40);
            AddButtonGlyph(progressButton, "tool_glove", new Vector2(88, 14), new Vector2(-16, -14),
                glyphSize: 64, glyphX: 44);


            // Drops and coins are built after the garden and its buttons so
            // they fly over them, and before the panels so an open panel still
            // covers them.
            FeedbackLayer feedbackLayer = BuildFeedbackLayer(canvasRect, points, coins);

            // Panels are built last so they are the final siblings and draw over
            // the garden. Their backdrops also eat taps, or a child would hit a
            // plot through an open panel.
            //
            // The menu goes after the other three and the toast after all four,
            // and neither is arbitrary: GardenScreen.Start calls
            // CheckAchievements before it leaves Boot, so a badge the profile
            // already qualified for is announced while the menu is what is on
            // screen. The toast has to be the last sibling or it drops in
            // behind the menu card.
            QuizScreen quizScreen = BuildQuizPanel(canvasRect);
            AchievementsScreen achievementsScreen = BuildBadgesPanel(canvasRect);
            ProgressScreen progressScreen = BuildProgressPanel(canvasRect);
            MainMenuScreen mainMenuScreen = BuildMainMenuPanel(canvasRect);

            // After the menu, because it is opened from the menu and has to
            // draw over it; before the toast, because the toast stays the last
            // sibling. docs/ARCHITECTURE.md §3.
            DevelopersScreen developersScreen = BuildDevelopersPanel(canvasRect);
            SettingsScreen settingsScreen = BuildSettingsPanel(canvasRect);

            // The Market only exists while the economy is on: with it off the
            // menu keeps §6.3's Makers | Settings row and nothing can reach a
            // panel whose rules are switched off. docs/UI.md §6.10 States, "No
            // MarketScreen wired". Flipping the switch means rebuilding this scene.
            MarketScreen marketScreen = null;
            FeedbackLayer marketFx = null;
            if (EconomyOn) marketScreen = BuildMarketPanel(canvasRect, out marketFx);

            // "Who is playing?" and teacher mode. After Settings, which opens
            // it; before the dialog, which draws its remove confirmation over
            // the gardener card; before the toast. docs/UI.md §6.11.
            ProfilePickerScreen profilePickerScreen = BuildProfilePickerPanel(canvasRect);
            WireSettingsToPicker(settingsScreen, profilePickerScreen);

            // Today's jobs, opened from the menu's Today's Jobs row and closed
            // back to it. After the menu so it draws over the card.
            ChallengeScreen challengeScreen = BuildChallengePanel(canvasRect);

            // One confirmation for every caller, so it is a canvas child after
            // all of them - a GameObject has one parent. The toast stays last.
            ConfirmDialog confirmDialog = BuildConfirmDialog(canvasRect);
            WireConfirmDialog(settingsScreen, confirmDialog);
            if (marketScreen != null) WireConfirmDialog(marketScreen, confirmDialog);
            WireConfirmDialog(profilePickerScreen, confirmDialog);

            AchievementToast achievementToast = BuildToast(canvasRect);

            var screen = canvasGo.AddComponent<GardenScreen>();
            var screenSo = new SerializedObject(screen);
            screenSo.FindProperty("seedPicker").objectReferenceValue = seedPicker;
            screenSo.FindProperty("plotManager").objectReferenceValue = plotManager;
            screenSo.FindProperty("pointsLabel").objectReferenceValue = points;
            screenSo.FindProperty("coinsLabel").objectReferenceValue = coins;
            screenSo.FindProperty("messagePanel").objectReferenceValue = messagePanel.gameObject;
            screenSo.FindProperty("messageLabel").objectReferenceValue = message;
            screenSo.FindProperty("learnButton").objectReferenceValue = learnButton;
            screenSo.FindProperty("quizScreen").objectReferenceValue = quizScreen;
            screenSo.FindProperty("quiz").objectReferenceValue = quiz;
            screenSo.FindProperty("badgesButton").objectReferenceValue = badgesButton;
            screenSo.FindProperty("achievementsScreen").objectReferenceValue = achievementsScreen;
            screenSo.FindProperty("achievementToast").objectReferenceValue = achievementToast;
            screenSo.FindProperty("progressButton").objectReferenceValue = progressButton;
            screenSo.FindProperty("progressScreen").objectReferenceValue = progressScreen;
            screenSo.FindProperty("mainMenuScreen").objectReferenceValue = mainMenuScreen;
            screenSo.FindProperty("developersScreen").objectReferenceValue = developersScreen;
            screenSo.FindProperty("settingsScreen").objectReferenceValue = settingsScreen;
            screenSo.FindProperty("marketScreen").objectReferenceValue = marketScreen;
            screenSo.FindProperty("marketFx").objectReferenceValue = marketFx;
            screenSo.FindProperty("profilePickerScreen").objectReferenceValue = profilePickerScreen;
            screenSo.FindProperty("challengeScreen").objectReferenceValue = challengeScreen;
            screenSo.FindProperty("feedbackLayer").objectReferenceValue = feedbackLayer;
            screenSo.FindProperty("butterfly").objectReferenceValue = butterfly;

            screenSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // ---------------------------------------------------------------------
        // Loading scene
        // ---------------------------------------------------------------------

        /// <summary>
        /// The loading screen, at build index 0.
        ///
        /// The only screen in this game that is a scene rather than a panel,
        /// and the reason inverts §6's usual argument: a loading screen has to
        /// be on screen BEFORE the thing it is loading exists. By the time any
        /// panel can draw, the garden is already wired - a "loading" panel
        /// would be a picture of loading, drawn after loading.
        ///
        /// Its backdrop is BuildLoadingBackdrop - one full-bleed wallpaper a
        /// release swaps by replacing a file, not the garden's own scenery.
        /// §6.2 shared BuildWorld so the hand-off had no cut; §6.7 spends that
        /// continuity deliberately and says so rather than pretending a cheap
        /// cross-fade recovers it. Garden's scenery is untouched.
        ///
        /// There is no AudioManager here, so the scene is silent, and that is
        /// correct: the first sound in the game should be the child's own
        /// first tap. There is no app_mark either - the Android splash showed
        /// it two seconds ago, and the wordmark is the thing the splash cannot
        /// carry.
        ///
        /// Bands from the canvas centre, top down:
        ///
        ///   +760 .. +500   TitlePlate       260
        ///   +300 ..  -52   TipCard          352
        ///    -92 .. -212   Meter            120
        ///   -236 .. -276   MeterLabel        40
        ///
        /// What keeps all of that readable is no longer a measurement against
        /// the garden's own sprites - there are none on this screen now - but
        /// §6.7's wallpaper contract, which check-wallpaper.mjs enforces on any
        /// wallpaper anyone drops in: band B (the tip card, the meter and the
        /// label) has a luminance floor of 0.324, which is ink text at 4.5:1,
        /// and band C's 0.200 floor is what keeps the helper's outline at 3:1.
        ///
        /// docs/UI.md §6.2, §6.6 and §6.7.
        /// </summary>
        private static void BuildLoadingScene(Scene scene)
        {
            Transform systems = MakeSceneRoot(SystemsRoot);
            Transform world = MakeSceneRoot(WorldRoot);
            Transform ui = MakeSceneRoot(UiRoot);

            // No taps on this screen, but a canvas without an EventSystem logs
            // a warning, and Garden expects to find none of its own on arrival
            // - LoadSceneMode.Single unloads this whole scene first, so there
            // is never a frame with two of anything.
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem.transform.SetParent(systems, false);
            eventSystem.AddComponent<InputSystemUIInputModule>();

            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(world, false);
            Camera camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Sky;
            camera.orthographic = true;

            // Not BuildWorld any more. §6.7 replaces this screen's scenery with
            // one full-bleed wallpaper a release can swap without touching
            // code, and the butterfly comes back out of it because it is this
            // screen's "the app has not frozen" signal - the helper can be
            // switched off and her bob is one number from zero, so without it a
            // build could have no liveness signal at all.
            //
            // ButterflyDrift has no Update of its own - GardenScreen ticks it
            // in the garden - so LoadingScreen has to be handed it or it sits
            // perfectly still.
            ButterflyDrift butterfly = BuildLoadingBackdrop(world, out RectTransform worldCanvas, out Image wallpaper);

            // A nested canvas of her own, for the same reason WorldFx has one:
            // the fade writes vertex colour every frame, and that re-batches
            // whatever canvas she sits on. Nested, that is one quad. On the
            // backdrop canvas it would drag the wallpaper through a rebuild on
            // every frame of the fade.
            var helperGo = new GameObject("HelperFx", typeof(RectTransform), typeof(Canvas));
            RectTransform helperRoot = helperGo.GetComponent<RectTransform>();
            helperRoot.SetParent(worldCanvas, false);
            helperRoot.anchorMin = Vector2.zero;
            helperRoot.anchorMax = Vector2.one;
            helperRoot.offsetMin = Vector2.zero;
            helperRoot.offsetMax = Vector2.zero;

            // The same rect §6.6 gave her, for a different reason. There is no
            // walkway to stand below any more, so the skin-on-soil measurement
            // that placed her retires with it: this is simply where a 250 px
            // figure fits between the meter label and the bottom edge of the
            // floor device, which was always the other half of the arithmetic.
            // What guarantees her now is the wallpaper contract - band C's
            // L >= 0.200 floor keeps her ink outline at 3:1 on any wallpaper
            // anyone ever drops in. She carries her own contact shadow, so the
            // wallpaper is never asked to provide ground.
            //
            // She is given the girl here so the scene looks right when it is
            // opened in the editor; LoadingScreen swaps in whichever child this
            // launch is due.
            Image helper = MakeProp("Helper", helperRoot, "kid_helper_girl",
                new Vector2(0f, -895f), new Vector2(390f, 390f));

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(ui, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;
            ApplyScaler(canvasGo.GetComponent<CanvasScaler>());

            RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();

            Image plate = MakeImage("TitlePlate", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 630), new Vector2(800, 260));
            plate.sprite = ArtPack.Load("panel_wood");
            plate.type = Image.Type.Sliced;
            plate.raycastTarget = false;

            TMP_Text title = MakeLabel("Title", plate.rectTransform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, 56, TextAlignmentOptions.Center, wrap: true);
            title.rectTransform.offsetMin = new Vector2(40, 40);
            title.rectTransform.offsetMax = new Vector2(-40, -40);
            title.text = "Little Garden\nHelpers";
            title.color = Ink;

            // pixelsPerUnitMultiplier 2 halves panel_cream's 80-unit 9-slice
            // borders. The card is 880 wide, so at 1 the two borders would
            // leave only 720 of middle and the corner radius would read too
            // large beside the 260-tall plate above it.
            Image tipCard = MakeImage("TipCard", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 124), new Vector2(880, 352));
            tipCard.sprite = ArtPack.Load("panel_cream");
            tipCard.type = Image.Type.Sliced;
            tipCard.pixelsPerUnitMultiplier = 2f;
            tipCard.raycastTarget = false;

            RectTransform tipCardRect = tipCard.rectTransform;

            TMP_Text head = MakeLabel("Head", tipCardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -64), new Vector2(720, 48), 40, TextAlignmentOptions.Center);
            head.text = "Did you know?";
            head.color = MutedInk;

            // 160 here against 144 on the menu's board, and both are the same
            // rule: a tip glyph is never smaller than 144, because that is
            // where the plant sprites stop reading. There is more room here,
            // so it gets more.
            Image tipGlyph = MakeImage("Glyph", tipCardRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(120, -36), new Vector2(160, 160));
            tipGlyph.preserveAspect = true;
            tipGlyph.raycastTarget = false;

            TMP_Text tipText = MakeLabel("Text", tipCardRect, new Vector2(0f, 1f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero, 40, TextAlignmentOptions.MidlineLeft, wrap: true);
            tipText.rectTransform.offsetMin = new Vector2(220, -312);
            tipText.rectTransform.offsetMax = new Vector2(-40, -112);
            tipText.color = Ink;

            // 480 x 120 is 4:1 because meter_frame and meter_fill_growth are
            // 512 x 128 and Image.Type.Filled does not slice - the fill is
            // drawn whole and revealed, so any other ratio squashes the
            // rounded caps. Same constraint as the progress panel's CropMeter.
            Image meterFrame = MakeImage("MeterFrame", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, -152), new Vector2(480, 120));
            meterFrame.sprite = ArtPack.Load("meter_frame");
            meterFrame.type = Image.Type.Simple;
            meterFrame.preserveAspect = false;
            meterFrame.raycastTarget = false;

            Image meterFill = MakeImage("MeterFill", meterFrame.rectTransform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            meterFill.sprite = ArtPack.Load("meter_fill_growth");
            meterFill.type = Image.Type.Filled;
            meterFill.fillMethod = Image.FillMethod.Horizontal;
            meterFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            meterFill.fillAmount = 0f;
            meterFill.raycastTarget = false;

            // The only full-ink text on this screen with no card behind it, so
            // the wallpaper is the one thing between this sentence and being
            // unreadable. That is why band B's floor is the contract's highest
            // at L >= 0.324 - ink text at 4.5:1 - and why R4 also forbids a
            // hard edge or a fast gradient anywhere under it.
            TMP_Text meterLabel = MakeLabel("MeterLabel", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, -256), new Vector2(800, 40), 32, TextAlignmentOptions.Center);
            meterLabel.text = "Getting your garden ready";
            meterLabel.color = Ink;

            var screen = canvasGo.AddComponent<LoadingScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("tipCard").objectReferenceValue = tipCard.gameObject;
            so.FindProperty("tipGlyph").objectReferenceValue = tipGlyph;
            so.FindProperty("tipText").objectReferenceValue = tipText;
            so.FindProperty("meterFill").objectReferenceValue = meterFill;
            so.FindProperty("butterfly").objectReferenceValue = butterfly;
            so.FindProperty("wallpaper").objectReferenceValue = wallpaper;
            so.FindProperty("helper").objectReferenceValue = helper;

            // Both children are serialised on the scene, so both load with it
            // whichever one is shown. That is the price of picking at runtime,
            // on a scene that is unloaded a second later.
            SerializedProperty sprites = so.FindProperty("helperSprites");
            sprites.arraySize = 2;
            sprites.GetArrayElementAtIndex(0).objectReferenceValue = ArtPack.Load("kid_helper_girl");
            sprites.GetArrayElementAtIndex(1).objectReferenceValue = ArtPack.Load("kid_helper_boy");
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, LoadingScenePath);
        }

        // ---------------------------------------------------------------------
        // World art
        // ---------------------------------------------------------------------

        /// <summary>
        /// Puts the garden the plots stand in on screen: sky, hills, grass,
        /// then fence, tree, bush and sign along the horizon.
        ///
        /// It gets its own canvas for one reason. A canvas rebuilds all of its
        /// graphics together, and the UI canvas is redrawn every time a plot
        /// changes - twice a second, plus every tap. Scenery that never changes
        /// has no business being rebuilt on that beat, and a separate canvas is
        /// how uGUI is told so. It has no GraphicRaycaster either, so it can
        /// never swallow a tap meant for a plot.
        ///
        /// Every layer is anchor-stretched with overscan rather than set to
        /// Preserve Aspect: a child's tablet must fill its screen, and a letter-
        /// boxed garden with grey bars is worse than a slightly stretched hill.
        /// </summary>
        private static ButterflyDrift BuildWorld(Transform world)
        {
            var canvasGo = new GameObject("WorldCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(world, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10;
            ApplyScaler(canvasGo.GetComponent<CanvasScaler>());

            RectTransform root = canvasGo.GetComponent<RectTransform>();

            // Back to front. Sky reaches from the horizon to above the top
            // edge; ground reaches from below the bottom edge up past the
            // horizon, so the two always overlap and no gap can open up.
            Image sky = MakeStretched("Sky", root, new Vector2(0f, 0.5f), Vector2.one,
                new Vector2(-Overscan, HorizonY), new Vector2(Overscan, Overscan));
            sky.sprite = ArtPack.Load("bg_sky");

            Image hills = MakeImage("Hills", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(0, HorizonY - 40f), new Vector2(Overscan * 2f, 300f), pivotY: 0f);
            hills.sprite = ArtPack.Load("bg_hills");
            hills.raycastTarget = false;

            Image ground = MakeStretched("Ground", root, Vector2.zero, new Vector2(1f, 0.5f),
                new Vector2(-Overscan, -Overscan), new Vector2(Overscan, HorizonY + 20f));
            ground.sprite = ArtPack.Load("tile_grass");
            Tile(ground, 250f);

            // A walkway across the front, below the beds and above the buttons,
            // so the garden has a foreground instead of grass to the bottom
            // edge.
            Image walkway = MakeImage("Path", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(0, -560f), new Vector2(Overscan * 2f, 250f), pivotY: 0f);
            walkway.sprite = ArtPack.Load("tile_soil_path");
            walkway.raycastTarget = false;
            Tile(walkway, 250f);

            Image fence = MakeImage("Fence", root, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(0, HorizonY - 28f), new Vector2(Overscan * 2f, 170f), pivotY: 0f);
            fence.sprite = ArtPack.Load("fence");
            fence.raycastTarget = false;
            Tile(fence, 170f);

            // Placed to make a silhouette along the horizon. The plot grid and
            // the seed picker sit in front of these, which is what gives the
            // screen depth - exact positions are a look decision, not a
            // structural one.
            MakeProp("Tree", root, "tree", new Vector2(-390f, HorizonY - 20f), new Vector2(380, 380));
            MakeProp("Bush", root, "bush", new Vector2(400f, HorizonY - 28f), new Vector2(300, 150));
            MakeProp("Sign", root, "sign", new Vector2(175f, HorizonY - 24f), new Vector2(200, 200));

            return BuildButterfly(root);
        }

        /// <summary>
        /// The loading screen's backdrop: one full-bleed wallpaper where the
        /// garden's nine-sprite scenery used to be.
        ///
        /// Deliberately NOT BuildWorld. §6.2 shared that call so the hand-off
        /// had no cut - same sky, same horizon, the plots simply appearing. A
        /// wallpaper is a cut and that argument is lost; §6.7 takes the trade
        /// on purpose, because a release can now change how the game opens by
        /// replacing one file instead of editing this method. What survives is
        /// the half that was always load-bearing: a loading screen has to be on
        /// screen before the thing it is loading exists.
        ///
        /// Mirrors BuildWorld's shape on purpose, including returning the
        /// ButterflyDrift: LoadingScreen holds a serialised reference to it and
        /// it would go null on a regenerated scene otherwise.
        ///
        /// The Image is handed back rather than found afterwards by name, for
        /// the same reason the canvas rect is: LoadingScreen needs it to swap
        /// in a release's override wallpaper, and a Find("Wallpaper") breaks
        /// silently the day somebody renames it.
        ///
        /// Anchor-stretched with no preserved aspect, exactly as Sky and Ground
        /// are: a child's tablet fills its screen, and grey bars are worse than
        /// up to 11% of stretch across the supported envelope. Nothing is ever
        /// cropped, so a wallpaper has no unsafe region to remember.
        ///
        /// docs/UI.md §6.7.
        /// </summary>
        private static ButterflyDrift BuildLoadingBackdrop(Transform world,
            out RectTransform canvasRect, out Image wallpaper)
        {
            var canvasGo = new GameObject("WorldCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(world, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10;
            ApplyScaler(canvasGo.GetComponent<CanvasScaler>());

            RectTransform root = canvasGo.GetComponent<RectTransform>();

            // Layer 2 of the three fallbacks: the pack default, serialised here
            // so the scene looks right the moment it is opened in the editor
            // rather than showing a bare tint until Play. LoadingScreen tries a
            // release override over the top of it; if both are missing, the
            // tint below is layer 3 and the screen is flat but legible.
            wallpaper = MakeStretched("Wallpaper", root, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            wallpaper.sprite = ArtPack.Load("wallpaper_default");

            // Layer 3, and it has to be white rather than a prettier colour.
            // The tint multiplies the sprite, so anything else would recolour a
            // wallpaper the validator already approved. White is the only value
            // that is a no-op on layers 1 and 2 and still legible on its own:
            // with no sprite at all uGUI draws a flat white quad, which is
            // L 1.0 - above every band floor in the contract, with ink on it at
            // the best contrast in the game.
            wallpaper.color = Color.white;

            canvasRect = root;
            return BuildButterfly(root);
        }

        /// <summary>
        /// The butterfly, on a nested canvas of its own.
        ///
        /// It is the only thing on the world canvas that moves, and moving a
        /// transform forces the canvas it belongs to to re-batch. Putting it in
        /// its own canvas keeps that cost to one sprite instead of dragging the
        /// sky, hills, ground and set dressing along with it every frame.
        /// </summary>
        private static ButterflyDrift BuildButterfly(RectTransform worldRect)
        {
            var go = new GameObject("WorldFx", typeof(RectTransform), typeof(Canvas), typeof(ButterflyDrift));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(worldRect, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // In the open band of sky between the seed picker and the HUD.
            Image butterfly = MakeImage("Butterfly", rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 730), new Vector2(110, 110));
            butterfly.sprite = ArtPack.Load("butterfly");
            butterfly.raycastTarget = false;
            butterfly.preserveAspect = true;

            var drift = go.GetComponent<ButterflyDrift>();
            var so = new SerializedObject(drift);
            so.FindProperty("butterfly").objectReferenceValue = butterfly.rectTransform;
            so.ApplyModifiedPropertiesWithoutUndo();

            return drift;
        }

        /// <summary>
        /// The pooled drops and flying rewards, on a nested canvas so their
        /// per-frame movement does not rebuild the HUD and the plot grid.
        /// </summary>
        private static FeedbackLayer BuildFeedbackLayer(RectTransform canvasRect, TMP_Text points, TMP_Text coins)
        {
            var go = new GameObject("PlotFx", typeof(RectTransform), typeof(Canvas), typeof(FeedbackLayer));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(canvasRect, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // Sorting is deliberately NOT overridden: the layer draws in
            // hierarchy order, which is what keeps an open quiz panel over the
            // top of a coin still in flight.
            var layer = go.GetComponent<FeedbackLayer>();
            var so = new SerializedObject(layer);
            so.FindProperty("dropSprite").objectReferenceValue = ArtPack.Load("icon_water_drop");
            so.FindProperty("coinSprite").objectReferenceValue = ArtPack.Load("reward_coin");
            so.FindProperty("starSprite").objectReferenceValue = ArtPack.Load("reward_star");
            so.FindProperty("weedSprite").objectReferenceValue = ArtPack.Load("weed");
            so.FindProperty("poolSize").intValue = 16;
            so.FindProperty("coinTarget").objectReferenceValue = coins.rectTransform;
            so.FindProperty("pointsTarget").objectReferenceValue = points.rectTransform;
            so.ApplyModifiedPropertiesWithoutUndo();

            return layer;
        }

        /// <summary>
        /// Makes an image repeat instead of stretch. uGUI tiles at the
        /// sprite's own pixel size unless told otherwise, so this is what sets
        /// how big one tuft of grass or one fence panel is on screen.
        ///
        /// The sprite must be imported with a Full Rect mesh or the repeat
        /// renders as torn scraps - see ArtImportSettings, and run
        /// "Apply Art Import Settings" before building the scene.
        /// </summary>
        private static void Tile(Image image, float tileHeight)
        {
            if (image.sprite == null) return;

            image.type = Image.Type.Tiled;
            image.pixelsPerUnitMultiplier = image.sprite.rect.height / tileHeight;
        }

        private static void ApplyScaler(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920); // portrait tablet
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        /// <summary>
        /// An image stretched between two anchors with explicit edge insets, so
        /// a layer can be told "from the horizon to past the top of the screen"
        /// instead of being given a fixed height that only fits one aspect.
        /// </summary>
        private static Image MakeStretched(string name, RectTransform parent,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            Image image = go.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A piece of set dressing standing on the horizon.</summary>
        private static Image MakeProp(string name, RectTransform parent, string spriteName,
            Vector2 position, Vector2 size)
        {
            Image image = MakeImage(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                position, size, pivotY: 0f);
            image.sprite = ArtPack.Load(spriteName);
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        // ---------------------------------------------------------------------
        // Badges
        // ---------------------------------------------------------------------

        /// <summary>
        /// The badge cabinet. Cells are filled at runtime from the catalogue, so
        /// adding a badge is an asset edit rather than a scene edit.
        /// </summary>
        private static AchievementsScreen BuildBadgesPanel(RectTransform canvasRect)
        {
            Image backdrop = MakeImage("BadgesPanel", canvasRect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            backdrop.sprite = ArtPack.Load("white");
            backdrop.color = new Color(0.10f, 0.16f, 0.12f, 0.55f);
            backdrop.raycastTarget = true;

            Image card = MakeImage("Card", backdrop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(960, 1540));
            card.sprite = ArtPack.Load("panel_cream");
            card.type = Image.Type.Sliced;

            RectTransform cardRect = card.rectTransform;

            TMP_Text title = MakeLabel("Title", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -74), new Vector2(620, 80), 56, TextAlignmentOptions.Center);
            title.text = "My Badges";
            title.color = Ink;

            TMP_Text summary = MakeLabel("Summary", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -156), new Vector2(720, 48), 32, TextAlignmentOptions.Center);
            summary.color = MutedInk;

            // 120, not the HUD's 96. A mis-tapped mute button costs nothing and
            // the child can tap again; a child who cannot get out of a panel is
            // stuck, so the escape route gets the primary disc size - 54 dp
            // even on the tightest phone, above Material's 48.
            Button close = MakeButton("CloseButton", cardRect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72, -72), new Vector2(120, 120), "btn_close", null, 0);
            close.image.type = Image.Type.Simple;
            close.image.preserveAspect = true;

            // The cabinet scrolls, so the catalogue may grow without anyone
            // checking a pixel budget first. It did not until v4-B2 took the
            // list from 10 to 13 and pushed two badges off the card.
            //
            // The viewport is 1230, NOT the grid's old 1300, and that number is
            // the whole design. Rows sit at top = (n-1) * 130 and are 120 tall,
            // so a 1300 edge would land in the 1290..1300 gap and the list would
            // look finished; 1230 ends 60 into row 10, cutting it in half. A row
            // visibly sliced through the middle is the only "there is more"
            // signal a six-year-old reads without being taught, and it costs no
            // art, no arrow and no scrollbar. The 98 units of cream between the
            // mask edge and the card edge are what make the cut legible as a
            // cut rather than as a crop. docs/UI.md §BadgesPanel.
            //
            // RectMask2D, not Mask: Mask costs a stencil pass and two extra
            // draw calls, and this panel should stay at the count it has on the
            // i3 / 4 GB floor.
            var scrollGo = new GameObject("BadgeScroll",
                typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            RectTransform scrollRect = scrollGo.GetComponent<RectTransform>();
            scrollRect.SetParent(cardRect, false);
            scrollRect.anchorMin = new Vector2(0.5f, 1f);
            scrollRect.anchorMax = new Vector2(0.5f, 1f);
            scrollRect.pivot = new Vector2(0.5f, 1f);
            scrollRect.anchoredPosition = new Vector2(0, -212);
            scrollRect.sizeDelta = new Vector2(880, 1230);

            // A transparent quad that exists only to catch drags. Cells are
            // Images, so a drag starting on one bubbles up - but a drag
            // starting in a 10-unit gap would hit Card, which is the
            // ScrollRect's ANCESTOR, so the event would never reach it and the
            // list would simply refuse to move. uGUI does not alpha-test
            // raycasts, so a fully transparent Image catches everything.
            Image scrollCatcher = scrollGo.GetComponent<Image>();
            scrollCatcher.sprite = ArtPack.Load("white");
            scrollCatcher.color = new Color(1f, 1f, 1f, 0f);
            scrollCatcher.raycastTarget = true;

            // A single column of wide rows: badge, title, and what to do. The
            // grid keeps its GridLayoutGroup and its cells; it gains a parent
            // and loses its fixed height, which AchievementsScreen.Rebuild now
            // sets from the catalogue count.
            var gridGo = new GameObject("BadgeGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            RectTransform gridRect = gridGo.GetComponent<RectTransform>();
            gridRect.SetParent(scrollRect, false);
            gridRect.anchorMin = new Vector2(0.5f, 1f);
            gridRect.anchorMax = new Vector2(0.5f, 1f);
            gridRect.pivot = new Vector2(0.5f, 1f);
            gridRect.anchoredPosition = Vector2.zero;
            gridRect.sizeDelta = new Vector2(880, 0);

            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(860, 120);
            grid.spacing = new Vector2(0, 10);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 1;
            grid.childAlignment = TextAnchor.UpperCenter;

            // No scrollbar: a 12-unit bar would force the viewport to 840 and
            // the cell to 820, and no six-year-old reads a scrollbar. Elastic
            // so an over-drag springs back and says "this moves" even on an
            // accidental touch; 0.135 is Unity's default flick feel, and a
            // child's flick is not precise. scrollSensitivity 30 is the mouse
            // wheel on the Windows standalone.
            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.1f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 30f;
            scroll.viewport = scrollRect;
            scroll.content = gridRect;
            scroll.horizontalScrollbar = null;
            scroll.verticalScrollbar = null;

            var screen = backdrop.gameObject.AddComponent<AchievementsScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("panel").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("summaryLabel").objectReferenceValue = summary;
            so.FindProperty("grid").objectReferenceValue = gridRect;
            so.FindProperty("scroll").objectReferenceValue = scroll;
            so.FindProperty("cellSprite").objectReferenceValue = ArtPack.Load("button_cream");
            // Earned and locked are told apart by the cell fill, the icon and
            // the "(3 / 10)" progress line - three channels, so the text itself
            // can stay at full Ink on both.
            so.FindProperty("earnedCellSprite").objectReferenceValue = ArtPack.Load("button_green");
            so.FindProperty("lockedSprite").objectReferenceValue = ArtPack.Load("btn_locked");
            FillBadgeSprites(so.FindProperty("badgeSprites"));
            so.ApplyModifiedPropertiesWithoutUndo();

            backdrop.gameObject.SetActive(false);
            return screen;
        }

        /// <summary>The drop-down banner announcing a newly earned badge.</summary>
        private static AchievementToast BuildToast(RectTransform canvasRect)
        {
            var rootGo = new GameObject("AchievementToast", typeof(RectTransform));
            RectTransform rootRect = rootGo.GetComponent<RectTransform>();
            rootRect.SetParent(canvasRect, false);
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // Cream, not wood. Cream text on panel_wood measured 2.34:1 for the
            // title and 2.01:1 for the description - the worst contrast in the
            // build. The celebration was never coming from the timber anyway:
            // it comes from the badge icon, the slide, and SoundId.BadgeUnlocked.
            Image banner = MakeImage("Banner", rootRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, 260), new Vector2(880, 200), pivotY: 1f);
            banner.sprite = ArtPack.Load("panel_cream");
            banner.type = Image.Type.Sliced;
            banner.raycastTarget = false;

            Image icon = MakeImage("Badge", banner.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(44, 0), new Vector2(120, 120), pivotX: 0f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            // docs/LEVELS.md §6.2: drawn on level_badge's cream centre, which
            // sits 46/512 below the sprite's middle - hence -11 at 120 units.
            // AchievementToast shows it only for BadgeStyle 4.
            TMP_Text levelNumber = MakeLevelNumber(icon.rectTransform);
            levelNumber.gameObject.SetActive(false);

            TMP_Text title = MakeLabel("Title", banner.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(82, 30), new Vector2(-228, 56), 48, TextAlignmentOptions.Left);
            title.color = Ink;

            TMP_Text description = MakeLabel("Description", banner.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(82, -28), new Vector2(-228, 48), 32, TextAlignmentOptions.Left);
            description.color = MutedInk;

            var toast = rootGo.AddComponent<AchievementToast>();
            var so = new SerializedObject(toast);
            so.FindProperty("banner").objectReferenceValue = banner.rectTransform;
            so.FindProperty("badgeIcon").objectReferenceValue = icon;
            so.FindProperty("titleLabel").objectReferenceValue = title;
            so.FindProperty("descriptionLabel").objectReferenceValue = description;
            so.FindProperty("levelNumberLabel").objectReferenceValue = levelNumber;
            FillBadgeSprites(so.FindProperty("badgeSprites"));
            so.ApplyModifiedPropertiesWithoutUndo();

            return toast;
        }

        /// <summary>
        /// The level drawn on level_badge, for the toast and the Progress row
        /// alike: TMP 48, Ink, centred on the badge's cream disc.
        /// </summary>
        private static TMP_Text MakeLevelNumber(RectTransform badge)
        {
            TMP_Text number = MakeLabel("LevelNumber", badge, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, -11), new Vector2(96, 64), 48, TextAlignmentOptions.Center);
            number.color = Ink;
            return number;
        }

        /// <summary>
        /// Indexed by AchievementDefinition.BadgeStyle. Keep this order in step
        /// with the constants in AchievementContent; index 4 is
        /// LevelToast.LevelBadgeStyle, the level-up toast's.
        /// </summary>
        private static void FillBadgeSprites(SerializedProperty property)
        {
            string[] names = { "reward_star", "reward_badge", "reward_heart", "reward_coin", "level_badge" };

            property.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = ArtPack.Load(names[i]);
            }
        }

        // ---------------------------------------------------------------------
        // Progress
        // ---------------------------------------------------------------------

        /// <summary>
        /// "My Work": what the child has done, read back to them.
        ///
        /// Every number on this panel was already in the save file and none of
        /// it was ever on screen. The panel adds no data - it is a window, so
        /// ProgressScreen fills all three sections at runtime from the profile
        /// and this method only lays out the empty frames.
        ///
        /// Card-local vertical budget, card 960 x 1540, measured down from the
        /// card's top edge, with the economy on (docs/LEVELS.md §6.1, Layout
        /// A). Move any of these and redo the arithmetic:
        ///
        ///   Title            74 .. 114     (Display 56)
        ///   Summary         156 .. 180     (Label 32)
        ///   Level row       228 .. 360     860 x 132
        ///   Stat grid       380 .. 664     3 x 2 of 280 x 132, spacing 20
        ///   Crop meter cap  712 .. 752     (Label 32, filled at runtime)
        ///   Crop meter      768 .. 888     480 x 120
        ///   Crop shelf      912 .. 1112    4 of 208 x 200, spacing 16
        ///   Quiz caption   1160 .. 1200    (Label 32)
        ///   Quiz list      1216 .. 1492    2 of 860 x 132, spacing 12
        ///   card bottom    1540            -> 48 of margin
        ///
        /// With the economy off there is no XP (D22) and no level row: every
        /// row from the stat grid down sits 152 higher and the quiz list keeps
        /// three rows (1064 .. 1484, 56 of margin), exactly the pre-level panel.
        ///
        /// There is no ScrollRect here, and unlike the badges panel there does
        /// not need to be: both lists have a length the code fixes rather than
        /// an author. The crop shelf is the four manuscript crops, asserted by
        /// AchievementCabinetTests; the quiz list is capped in code by
        /// ProgressScreen.MaxQuizRows, not by the grid's height. A list whose
        /// length is authored gets a ScrollRect; a list whose length is a
        /// constant gets an assert on the constant. docs/UI.md §BadgesPanel.
        /// </summary>
        private static ProgressScreen BuildProgressPanel(RectTransform canvasRect)
        {
            Image backdrop = MakeImage("ProgressPanel", canvasRect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            backdrop.sprite = ArtPack.Load("white");
            backdrop.color = new Color(0.10f, 0.16f, 0.12f, 0.55f);
            backdrop.raycastTarget = true;

            Image card = MakeImage("Card", backdrop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(960, 1540));
            card.sprite = ArtPack.Load("panel_cream");
            card.type = Image.Type.Sliced;

            RectTransform cardRect = card.rectTransform;

            TMP_Text title = MakeLabel("Title", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -74), new Vector2(620, 80), 56, TextAlignmentOptions.Center);
            title.text = "My Work";
            title.color = Ink;

            TMP_Text summary = MakeLabel("Summary", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -156), new Vector2(720, 48), 32, TextAlignmentOptions.Center);
            summary.color = MutedInk;

            // 120, like every other panel close disc and for the same reason:
            // a child who cannot get out of a panel is stuck.
            Button close = MakeButton("CloseButton", cardRect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72, -72), new Vector2(120, 120), "btn_close", null, 0);
            close.image.type = Image.Type.Simple;
            close.image.preserveAspect = true;

            bool levels = EconomyOn;
            float drop = levels ? 152 : 0;
            LevelRowParts levelRow = levels ? BuildLevelRow(cardRect) : default;

            // Six counters, three across. Read left to right they are the life
            // of one plant - planted, watered, weeded, picked - and then the
            // two learning counts. Each cell is an icon, the number at Heading
            // 48, and one word at Label 32 under it.
            RectTransform statGrid = MakeGrid("StatGrid", cardRect, new Vector2(0, -228 - drop),
                new Vector2(880, 284), new Vector2(280, 132), new Vector2(20, 20), 3);

            // The one place meter_fill_growth is used. docs/UI.md section 5
            // rejects it on the plot - it would cover the crown of the plant
            // and duplicate what the sprite already says - and reserves it for
            // here, where it is wide enough to read and answers a question the
            // garden screen never asks: how much of the whole garden have you
            // grown?
            //
            // 480 x 120 is 4:1 because both meter sprites are 512 x 128 and
            // Image.Type.Filled does not slice: any other ratio squashes the
            // rounded caps. Same constraint as the plot's 192 x 48 meter.
            TMP_Text meterLabel = MakeLabel("CropMeterLabel", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -580 - drop), new Vector2(880, 40), 32, TextAlignmentOptions.Center);
            meterLabel.color = Ink;

            Image meterFrame = MakeImage("CropMeter", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -676 - drop), new Vector2(480, 120));
            meterFrame.sprite = ArtPack.Load("meter_frame");
            meterFrame.type = Image.Type.Simple;
            meterFrame.preserveAspect = false;
            meterFrame.raycastTarget = false;

            Image meterFill = MakeImage("Fill", meterFrame.rectTransform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            meterFill.sprite = ArtPack.Load("meter_fill_growth");
            meterFill.type = Image.Type.Filled;
            meterFill.fillMethod = Image.FillMethod.Horizontal;
            meterFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            meterFill.fillAmount = 0f;
            meterFill.raycastTarget = false;

            // One cell per crop in the catalogue. A crop never harvested shows
            // its seed sprite rather than a greyed ripe one - a sprite swap
            // instead of a tint, and truer: the eggplant is not locked, it is
            // not grown yet.
            RectTransform cropGrid = MakeGrid("CropShelf", cardRect, new Vector2(0, -760 - drop),
                new Vector2(880, 200), new Vector2(208, 200), new Vector2(16, 0), 4);

            TMP_Text quizCaption = MakeLabel("QuizCaption", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -1028 - drop), new Vector2(880, 40), 32, TextAlignmentOptions.Center);
            quizCaption.text = "My last quizzes";
            quizCaption.color = Ink;

            RectTransform quizList = MakeGrid("QuizList", cardRect, new Vector2(0, -1064 - drop),
                new Vector2(860, ProgressScreen.QuizListHeightFor(
                    levels ? ProgressScreen.QuizRowsWithLevel : ProgressScreen.QuizRowsWithoutLevel)),
                new Vector2(860, 132), new Vector2(0, 12), 1);

            var screen = backdrop.gameObject.AddComponent<ProgressScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("panel").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("summaryLabel").objectReferenceValue = summary;
            so.FindProperty("levelNumberLabel").objectReferenceValue = levelRow.Number;
            so.FindProperty("levelTitleLabel").objectReferenceValue = levelRow.Title;
            so.FindProperty("levelFill").objectReferenceValue = levelRow.Fill;
            so.FindProperty("levelCaptionLabel").objectReferenceValue = levelRow.Caption;
            so.FindProperty("statGrid").objectReferenceValue = statGrid;
            so.FindProperty("statCellSprite").objectReferenceValue = ArtPack.Load("button_cream");
            FillStatIcons(so.FindProperty("statIcons"));
            so.FindProperty("cropMeterFill").objectReferenceValue = meterFill;
            so.FindProperty("cropMeterLabel").objectReferenceValue = meterLabel;
            so.FindProperty("cropGrid").objectReferenceValue = cropGrid;
            so.FindProperty("cropCellSprite").objectReferenceValue = ArtPack.Load("button_cream");
            so.FindProperty("cropGrownCellSprite").objectReferenceValue = ArtPack.Load("button_green");
            so.FindProperty("quizList").objectReferenceValue = quizList;
            so.FindProperty("quizRowSprite").objectReferenceValue = ArtPack.Load("button_cream");
            so.FindProperty("quizPerfectSprite").objectReferenceValue = ArtPack.Load("mark_correct");
            so.ApplyModifiedPropertiesWithoutUndo();

            backdrop.gameObject.SetActive(false);
            return screen;
        }

        private struct LevelRowParts
        {
            public TMP_Text Number;
            public TMP_Text Title;
            public Image Fill;
            public TMP_Text Caption;
        }

        /// <summary>
        /// docs/LEVELS.md §6.1's LevelRow: badge with the level on it, "Level
        /// {n}: {Title}", a 192 x 48 meter and the "k more to Level n+1"
        /// caption. ProgressScreen fills all four at runtime.
        /// </summary>
        private static LevelRowParts BuildLevelRow(RectTransform cardRect)
        {
            // pixelsPerUnitMultiplier 2: at 1, button_cream's 64-unit borders
            // eat a 132-tall row, the same fix every 120-132 row has (UI.md
            // §BadgesPanel).
            Image row = MakeImage("LevelRow", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -228), new Vector2(860, 132), pivotY: 1f);
            row.sprite = ArtPack.Load("button_cream");
            row.type = Image.Type.Sliced;
            row.pixelsPerUnitMultiplier = 2f;
            row.color = Color.white;
            row.raycastTarget = false;
            RectTransform rowRect = row.rectTransform;

            Image badge = MakeImage("LevelBadge", rowRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(16, 0), new Vector2(120, 120), pivotX: 0f);
            badge.sprite = ArtPack.Load("level_badge");
            badge.type = Image.Type.Simple;
            badge.preserveAspect = true;
            badge.raycastTarget = false;

            TMP_Text number = MakeLevelNumber(badge.rectTransform);

            // Offsets (152, 4) .. (-24, 60) as a centre and size on a
            // horizontally stretched anchor, the shape MakeLabel takes.
            TMP_Text title = MakeLabel("LevelTitle", rowRect, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(64, 32), new Vector2(-176, 56), 40, TextAlignmentOptions.Left);
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.color = Ink;

            // 192 x 48 is the plot meter's 4:1: Filled does not slice.
            Image meterFrame = MakeImage("LevelMeter", rowRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(152, -30), new Vector2(192, 48), pivotX: 0f);
            meterFrame.sprite = ArtPack.Load("meter_frame");
            meterFrame.type = Image.Type.Simple;
            meterFrame.preserveAspect = false;
            meterFrame.raycastTarget = false;

            Image fill = MakeImage("Fill", meterFrame.rectTransform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            fill.sprite = ArtPack.Load("meter_fill_level");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            fill.raycastTarget = false;

            // Offsets (360, -58) .. (-24, -2). The caption is what tells a full
            // bar from an empty one in greyscale (LEVELS.md §8.1) - keep it.
            TMP_Text caption = MakeLabel("LevelCaption", rowRect, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(168, -30), new Vector2(-384, 56), 32, TextAlignmentOptions.Left);
            caption.color = Ink;

            return new LevelRowParts { Number = number, Title = title, Fill = fill, Caption = caption };
        }

        /// <summary>
        /// Today's three jobs. docs/GROWTH.md §8.1, card-local vertical budget,
        /// card 960 x 908 - sized from its content the way the menu card is,
        /// not matched to the 1540 cabinets, because 908 is what it holds:
        ///
        ///     0 ..  40   card margin       40
        ///    40 .. 120   Title             80
        ///   120 .. 136   gap               16
        ///   136 .. 184   StreakLine        48
        ///   184 .. 224   gap               40
        ///   224 .. 356   Row 1            132   (built at runtime)
        ///   356 .. 372   gap               16
        ///   372 .. 504   Row 2            132
        ///   504 .. 520   gap               16
        ///   520 .. 652   Row 3            132
        ///   652 .. 692   gap               40
        ///   692 .. 852   BonusRow         160
        ///   852 .. 908   card margin       56
        ///
        /// The list holds exactly three rows and always will - Challenges.SlotCount
        /// is a const int 3 - so there is no ScrollRect and none is needed.
        /// 3 x 132 + 2 x 16 = 428 exactly. Badges scrolls because its length is
        /// authored and grows; this length is a constant, so the constant is
        /// asserted instead (AchievementCabinetTests). docs/UI.md §BadgesPanel.
        ///
        /// Opened by ChallengeButton, the 560-wide row under Play, and closed
        /// back to the menu. GROWTH §8.2 wrote that slot as (0, -902), which
        /// UI.md §6.3 had already given to the tip board and §6.10 filled out
        /// to a 1408 card; the button was re-sited to (0, -1138) and the card
        /// grew to 1580. BuildMainMenuPanel's header has the budget.
        /// </summary>
        private static ChallengeScreen BuildChallengePanel(RectTransform canvasRect)
        {
            Image backdrop = MakeImage("ChallengePanel", canvasRect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            backdrop.sprite = ArtPack.Load("white");
            backdrop.color = new Color(0.10f, 0.16f, 0.12f, 0.55f);
            backdrop.raycastTarget = true;

            Image card = MakeImage("Card", backdrop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(960, ChallengeScreen.CardHeight));
            card.sprite = ArtPack.Load("panel_cream");
            card.type = Image.Type.Sliced;

            RectTransform cardRect = card.rectTransform;

            TMP_Text title = MakeLabel("Title", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -80), new Vector2(620, 80), 56, TextAlignmentOptions.Center);
            title.text = LGH.Core.ChallengeCopy.Title;
            title.color = Ink;

            TMP_Text streak = MakeLabel("StreakLine", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -160), new Vector2(860, 48), 32, TextAlignmentOptions.Center);
            streak.color = MutedInk;

            Button close = MakeButton("CloseButton", cardRect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72, -72), new Vector2(120, 120), "btn_close", null, 0);
            close.image.type = Image.Type.Simple;
            close.image.preserveAspect = true;

            RectTransform list = MakeGrid("ChallengeList", cardRect, new Vector2(0, -224),
                new Vector2(860, ChallengeScreen.ListHeight), new Vector2(860, 132), new Vector2(0, 16), 1);

            // The bonus is one authored row, not a cell in the list: it is a
            // different thing - what the whole day pays on top - and there is
            // never more or less than one, so the builder places it and the
            // screen only fills it.
            Image bonusRow = MakeImage("BonusRow", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -772), new Vector2(860, 160));
            bonusRow.sprite = ArtPack.Load("button_cream");
            bonusRow.type = Image.Type.Sliced;
            bonusRow.raycastTarget = false;

            Image bonusGlyph = MakeImage("Glyph", bonusRow.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(76, 0), new Vector2(120, 120));
            bonusGlyph.type = Image.Type.Simple;
            bonusGlyph.preserveAspect = true;
            bonusGlyph.raycastTarget = false;

            TMP_Text bonusLabel = MakeLabel("Text", bonusRow.rectTransform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, 40, TextAlignmentOptions.Left, wrap: true);
            bonusLabel.rectTransform.offsetMin = new Vector2(168, 16);
            bonusLabel.rectTransform.offsetMax = new Vector2(-32, -16);
            bonusLabel.color = Ink;

            var screen = backdrop.gameObject.AddComponent<ChallengeScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("panel").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("streakLabel").objectReferenceValue = streak;
            so.FindProperty("challengeList").objectReferenceValue = list;
            so.FindProperty("rowSprite").objectReferenceValue = ArtPack.Load("button_cream");
            FillVerbIcons(so.FindProperty("verbIcons"));
            so.FindProperty("tickDoneSprite").objectReferenceValue = ArtPack.Load("mark_correct");
            so.FindProperty("tickTodoSprite").objectReferenceValue = ArtPack.Load("star_empty");
            so.FindProperty("bonusGlyph").objectReferenceValue = bonusGlyph;
            so.FindProperty("bonusLabel").objectReferenceValue = bonusLabel;
            so.FindProperty("bonusDoneSprite").objectReferenceValue = ArtPack.Load("reward_badge");
            so.ApplyModifiedPropertiesWithoutUndo();

            backdrop.gameObject.SetActive(false);
            return screen;
        }

        /// <summary>
        /// Indexed by LGH.Core.ChallengeVerb: water, weed, plant, harvest, quiz.
        /// Every glyph is one the child already knows from a plot hint or the
        /// Learn button, which is why §7.1's table needs no new art.
        /// </summary>
        private static void FillVerbIcons(SerializedProperty property)
        {
            string[] names = { "hint_water", "hint_weed", "hint_plant", "hint_harvest", "icon_book" };

            property.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = ArtPack.Load(names[i]);
            }
        }

        /// <summary>
        /// Indexed by ProgressScreen.StatCaptions: planted, watered, weeded,
        /// picked, quizzes, perfect. The first four are the same hint glyphs
        /// the plots use, so the picture a child learns on a plot is the
        /// picture that counts it here.
        /// </summary>
        private static void FillStatIcons(SerializedProperty property)
        {
            string[] names =
            {
                "hint_plant", "hint_water", "hint_weed", "hint_harvest", "icon_book", "reward_star"
            };

            property.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = ArtPack.Load(names[i]);
            }
        }

        /// <summary>
        /// A top-anchored grid whose cells a screen fills at runtime. Pivot and
        /// anchor are both (0.5, 1) so the position given is the grid's top
        /// edge measured down from its parent's - which is how the vertical
        /// budgets in this file are written.
        /// </summary>
        private static RectTransform MakeGrid(string name, RectTransform parent, Vector2 position,
            Vector2 size, Vector2 cellSize, Vector2 spacing, int columns)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(GridLayoutGroup));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var grid = go.GetComponent<GridLayoutGroup>();
            grid.cellSize = cellSize;
            grid.spacing = spacing;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.childAlignment = TextAnchor.UpperCenter;

            return rect;
        }

        // ---------------------------------------------------------------------
        // Main menu
        // ---------------------------------------------------------------------

        /// <summary>
        /// The screen the app opens on. The manuscript's Alpha Testing table
        /// opens with "The application should start successfully and display
        /// the main menu"; this is the screen that makes that row true.
        ///
        /// A panel over the garden, not a scene of its own: a second scene
        /// would need its own camera, EventSystem and canvas, and would cost a
        /// scene load - a visible hitch on the i3 / 4 GB floor - to reach a
        /// garden that is already built. This costs one SetActive.
        ///
        /// The card is sized from its content rather than matched to the other
        /// three cabinets, which are 1540 tall because they hold 1540 units of
        /// content. Card-local vertical budget, card 960 x 1580 with the
        /// economy on, measured down from the card's top edge:
        ///
        ///     0 ..   40   card margin       40
        ///    40 ..  300   TitlePlate       260
        ///   300 ..  340   gap               40
        ///   340 ..  396   Caption           56   (filled at runtime)
        ///   396 ..  420   gap               24   (a title and the thing it titles)
        ///   420 ..  552   StatusRow        132   (chips built at runtime)
        ///   552 ..  592   gap               40
        ///   592 ..  792   TipBoard         200   (filled at runtime)
        ///   792 ..  832   gap               40
        ///   832 .. 1032   PlayButton       200
        ///  1032 .. 1072   gap               40
        ///  1072 .. 1204   ChallengeButton  132   ("Today's Jobs", 560 wide)
        ///  1204 .. 1244   gap               40
        ///  1244 .. 1376   Market | Settings  132   (two 272 halves)
        ///  1376 .. 1408   gap               32
        ///  1408 .. 1540   MakersButton     132   ("Who made this?", 560 wide)
        ///  1540 .. 1580   card margin       40
        ///
        /// With the economy off there is no Market: the row under Today's Jobs
        /// is Makers | Settings and the card ends at 1416.
        ///
        /// Today's Jobs sits one row below Play and above the Market row,
        /// which is docs/GROWTH.md §8.2's ordering: the child's daily control
        /// belongs nearer Play than the teacher's. §8.2 wrote the slot as
        /// (0, -902), which UI.md §6.3 gave to the tip board and §6.10 filled
        /// out to a 1408 card - so the button was re-sited here and the card
        /// grew 1408 -> 1580. Half-height 790 against the floor device's 910.8
        /// clears by 120.8, inside the 1736 the teacher picker already ships.
        ///
        /// Everything is top-anchored, so nothing above the tip board moved
        /// when it arrived: TitlePlate, Caption and StatusRow keep the exact
        /// positions they have always had. With no tips asset the card is
        /// 1340, and every button below the board rises 240 with it.
        ///
        /// The tip board sits ABOVE Play. The card then reads top to bottom as
        /// "this is the game, this is what your garden needs, here is
        /// something to know, Play" - and the one action the screen exists for
        /// is still the last and lowest thing, in the thumb zone.
        ///
        /// No close button. Every other panel has one because it was opened
        /// over something a child asked for; this was not, and a close disc
        /// here could only do what Play already does.
        ///
        /// docs/UI.md §6, §6.3 and §6.10 have the whole spec. Settings takes the
        /// right half of the row under Play, exactly as Progress took the right
        /// half of the badges row.
        /// </summary>
        private static MainMenuScreen BuildMainMenuPanel(RectTransform canvasRect)
        {
            Image backdrop = MakeImage("MainMenuPanel", canvasRect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            backdrop.sprite = ArtPack.Load("white");
            backdrop.color = new Color(0.10f, 0.16f, 0.12f, 0.55f);
            backdrop.raycastTarget = true;

            // 1580 with the Market row, which pushes "Who made this?" to a row
            // of its own; 1416 without it. docs/UI.md §6.10 "The entry point",
            // plus Today's Jobs under Play (docs/GROWTH.md §8.2).
            bool market = EconomyOn;
            Image card = MakeImage("Card", backdrop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(960, market ? MainMenuScreen.CardHeight : MainMenuScreen.CardHeightNoMarket));
            card.sprite = ArtPack.Load("panel_cream");
            card.type = Image.Type.Sliced;

            RectTransform cardRect = card.rectTransform;

            // The game has no logo and this is the only screen with room for
            // its name, so the name goes on a signboard - which is what a
            // garden puts its name on. panel_wood's 9-slice border is 80, so
            // at pixelsPerUnitMultiplier 1 the two vertical borders take 160
            // of the plate's 260 and nothing overlaps.
            Image plate = MakeImage("TitlePlate", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -170), new Vector2(800, 260));
            plate.sprite = ArtPack.Load("panel_wood");
            plate.type = Image.Type.Sliced;
            plate.raycastTarget = false;

            // Display 56 on two lines, split with an explicit newline:
            // "Little Garden Helpers" is about 588 units at 56 and would
            // otherwise sit on one line inside the 720-wide well. It does not
            // get a sixth type step - the lockup takes its presence from the
            // plate and the two lines, not from a bigger number.
            TMP_Text title = MakeLabel("Title", plate.rectTransform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, 56, TextAlignmentOptions.Center, wrap: true);
            title.rectTransform.offsetMin = new Vector2(40, 40);
            title.rectTransform.offsetMax = new Vector2(-40, -40);
            title.text = "Little Garden\nHelpers";
            title.color = Ink;

            // The caption names the first chip, so the sentence and the row
            // below say the same thing twice - once in words and once in
            // pictures. MainMenuScreen fills it and moves it: with no chips it
            // re-centres over the whole band at -446.
            //
            // The longest string, "Welcome! Let's plant a seed.", is about 538
            // units at TMP 40 against 800 available.
            TMP_Text caption = MakeLabel("Caption", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -368), new Vector2(800, 56), 40, TextAlignmentOptions.Center);
            caption.color = Ink;

            // Up to four chips, one per kind of job the garden needs doing,
            // built at runtime from GardenService.NextAction - the same call
            // the plot hints use, so the two can never disagree. There are
            // four kinds and only four, so the row is at most
            // 4 x 208 + 3 x 16 = 880, which is exactly the grid: this is the
            // one grid in the build that cannot overflow.
            RectTransform statusRow = MakeGrid("StatusRow", cardRect, new Vector2(0, -420),
                new Vector2(880, 132), new Vector2(208, 132), new Vector2(16, 0), 4);

            // The tip board. panel_wood, not button_cream, and the pairing is
            // not arbitrary: on this card wood means signage - the wordmark
            // plate above is already wood - and cream means button. Two cream
            // rounded rectangles stacked would read as two buttons of equal
            // weight, one of which is a sentence.
            //
            // speech_bubble was the obvious sprite and is rejected: its bottom
            // 9-slice border is 150 because the tail lives in it, which would
            // force the band to at least 230 units and point the tail at
            // nothing.
            Image tipBoard = MakeImage("TipBoard", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -692), new Vector2(800, 200));
            tipBoard.sprite = ArtPack.Load("panel_wood");
            tipBoard.type = Image.Type.Sliced;

            // Tapping it gives the next tip, which is what earns it the touch
            // target: it is something to tap on the one screen in the game
            // that is pure waiting.
            var tipButton = tipBoard.gameObject.AddComponent<Button>();
            tipButton.targetGraphic = tipBoard;

            // 144, not 84 or 120. A plant sprite is drawn to be read at 240 in
            // a plot and turns to a green smear below about 144 - pechay is
            // the one that fails first. The board's well is 152 units tall
            // after its 24 insets, so 144 is the largest that fits, and a tip
            // glyph is never smaller than that on either screen. If a future
            // tip needs a sprite that fails at 144, change the sprite.
            Image tipGlyph = MakeImage("Glyph", tipBoard.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(96, 0), new Vector2(144, 144));
            tipGlyph.preserveAspect = true;
            tipGlyph.raycastTarget = false;

            // MidlineLeft: a one-line tip and a two-line tip both sit centred
            // against the 144 glyph rather than one of them riding high.
            TMP_Text tipText = MakeLabel("Text", tipBoard.rectTransform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, 40, TextAlignmentOptions.MidlineLeft, wrap: true);
            tipText.rectTransform.offsetMin = new Vector2(216, 24);
            tipText.rectTransform.offsetMax = new Vector2(-32, -24);
            tipText.color = Ink;

            // Hero, 560 x 200 - used once, here. A 140-tall button among
            // nothing else reads as one option out of several that were left
            // out, and this screen has exactly one thing to do. Its glyph is
            // the 120 disc rather than the 84 for the same reason: the glyph
            // is sized to the button.
            Button play = MakeButton("PlayButton", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, MainMenuScreen.PlayY), new Vector2(560, 200), "button_green", "Play", 48);
            AddButtonGlyph(play, "btn_play", new Vector2(192, 24), new Vector2(-32, -24),
                glyphSize: 120, glyphX: 100);

            // Today's Jobs, one row under Play. 560 x 132 - the secondary wide
            // button - at Heading 48 rather than the 40 the halves below use,
            // because this is the one control on the card that belongs to the
            // child's day and it should not read as a fourth utility button.
            // "Today's Jobs" is about 288 units at 48 against a 380-unit well.
            //
            // The glyph is reward_badge normally and mark_correct once all
            // three are done (MainMenuScreen.Rebuild), so a child can see from
            // the menu whether there is anything left to do - a sprite swap,
            // never a tint. docs/GROWTH.md §8.2.
            Button challenge = MakeButton("ChallengeButton", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, MainMenuScreen.ChallengeY), new Vector2(560, 132), "button_orange", LGH.Core.ChallengeCopy.Title, 48);
            Image challengeGlyph = AddButtonGlyph(challenge, "reward_badge",
                new Vector2(148, 16), new Vector2(-32, -16), glyphSize: 84, glyphX: 86);

            // The row under Today's Jobs, split in two exactly as the badges
            // row is. With the economy on, Market takes the left half beside
            // Settings and the credits drop to a full-width row of their own
            // below. docs/UI.md §6.10.
            //
            // tool_basket, never reward_coin, because a coin on a menu button is
            // the idiom for "buy coins". No badge, dot or count on it, ever.
            Button marketButton = null;
            Button makers;
            if (market)
            {
                marketButton = MakeButton("MarketButton", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-144, MainMenuScreen.UtilityRowY), new Vector2(272, 132), "button_orange", "Market", 40);
                AddButtonGlyph(marketButton, "tool_basket", new Vector2(88, 14), new Vector2(-16, -14),
                    glyphSize: 64, glyphX: 44);

                makers = MakeButton("MakersButton", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0, MainMenuScreen.MakersWideY), new Vector2(560, 132), "button_cream", "Who made this?", 40);
                AddButtonGlyph(makers, "reward_heart", new Vector2(108, 14), new Vector2(-32, -14),
                    glyphSize: 64, glyphX: 66);
            }
            else
            {
                // docs/UI.md §6.3: the credits on the left in cream, so it does
                // not compete with the green hero above it. "Makers" at TMP 40
                // is about 134 units of the 168-unit well.
                makers = MakeButton("MakersButton", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-144, MainMenuScreen.UtilityRowY), new Vector2(272, 132), "button_cream", "Makers", 40);
                AddButtonGlyph(makers, "reward_heart", new Vector2(88, 14), new Vector2(-16, -14),
                    glyphSize: 64, glyphX: 44);
            }

            Button settings = MakeButton("SettingsButton", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(144, MainMenuScreen.UtilityRowY), new Vector2(272, 132), "button_blue", "Settings", 40);
            AddButtonGlyph(settings, "btn_settings", new Vector2(88, 14), new Vector2(-16, -14),
                glyphSize: 64, glyphX: 44);

            var screen = backdrop.gameObject.AddComponent<MainMenuScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("panel").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("playButton").objectReferenceValue = play;
            so.FindProperty("captionLabel").objectReferenceValue = caption;
            so.FindProperty("statusRow").objectReferenceValue = statusRow;
            so.FindProperty("tipBoard").objectReferenceValue = tipButton;
            so.FindProperty("tipGlyph").objectReferenceValue = tipGlyph;
            so.FindProperty("tipText").objectReferenceValue = tipText;
            so.FindProperty("card").objectReferenceValue = cardRect;
            so.FindProperty("makersButton").objectReferenceValue = makers;
            so.FindProperty("settingsButton").objectReferenceValue = settings;
            so.FindProperty("marketButton").objectReferenceValue = marketButton;
            so.FindProperty("challengeButton").objectReferenceValue = challenge;
            so.FindProperty("challengeGlyph").objectReferenceValue = challengeGlyph;
            so.FindProperty("challengeTodoSprite").objectReferenceValue = ArtPack.Load("reward_badge");
            so.FindProperty("challengeDoneSprite").objectReferenceValue = ArtPack.Load("mark_correct");
            FillNeedGlyphs(so.FindProperty("needGlyphs"));

            // Passed in rather than left at its default so the menu's count of
            // plots and PlotManager's can never drift.
            so.FindProperty("plotCount").intValue = PlotCount;
            so.ApplyModifiedPropertiesWithoutUndo();

            backdrop.gameObject.SetActive(false);
            return screen;
        }

        /// <summary>
        /// Indexed the way MainMenuScreen counts: harvest, water, weed, plant.
        /// The same four hint glyphs the plots use, so the picture a child
        /// learns on a plot is the picture that counts it on the menu.
        /// </summary>
        private static void FillNeedGlyphs(SerializedProperty property)
        {
            string[] names = { "hint_harvest", "hint_water", "hint_weed", "hint_plant" };

            property.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = ArtPack.Load(names[i]);
            }
        }

        // ---------------------------------------------------------------------
        // Developers
        // ---------------------------------------------------------------------

        /// <summary>
        /// The credits card: who made this, on a screen a seven-year-old will
        /// open by accident and want out of.
        ///
        /// The title, the subtitle and the close disc are byte-for-byte the
        /// badges panel's, and the rows are the badge cell at 860 x 120. That
        /// is the point: a child who has opened Badges has already learned
        /// this card, and a novel per-screen layout would be a bug.
        ///
        /// Card-local vertical budget, card 960 x 1078, measured down from the
        /// card's top edge:
        ///
        ///     0 ..   34   card margin
        ///    34 ..  114   Title             80
        ///   132 ..  180   Subtitle          48
        ///   180 ..  212   gap               32
        ///   212 ..  722   MakerGrid        510   (4 x 120 + 3 x 10)
        ///   722 ..  762   gap               40
        ///   762 ..  858   Note              96   (two lines at 32)
        ///   858 ..  898   gap               40
        ///   898 .. 1038   BackButton       140
        ///  1038 .. 1078   card margin       40
        ///
        /// Two exits, which no other panel has, and it is deliberate. The 120
        /// disc is where "out" lives on Quiz, Badges and Progress, so a child
        /// who has used any of them will reach for it. The 560 x 140 Back
        /// button exists because this is the only panel whose content a child
        /// cannot read: the rows say nothing to a seven-year-old, so the way
        /// out has to be a word and a picture rather than a disc in a corner.
        ///
        /// Both go to MainMenu, not Garden. See DevelopersScreen.
        ///
        /// The names are in <see cref="Makers"/> at the top of this file, and
        /// that is the only place they are.
        /// </summary>
        private static DevelopersScreen BuildDevelopersPanel(RectTransform canvasRect)
        {
            Image backdrop = MakeImage("DevelopersPanel", canvasRect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            backdrop.sprite = ArtPack.Load("white");
            backdrop.color = new Color(0.10f, 0.16f, 0.12f, 0.55f);
            backdrop.raycastTarget = true;

            Image card = MakeImage("Card", backdrop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(960, 1078));
            card.sprite = ArtPack.Load("panel_cream");
            card.type = Image.Type.Sliced;

            RectTransform cardRect = card.rectTransform;

            TMP_Text title = MakeLabel("Title", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -74), new Vector2(620, 80), 56, TextAlignmentOptions.Center);
            title.text = "Who made this?";
            title.color = Ink;

            TMP_Text subtitle = MakeLabel("Subtitle", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -156), new Vector2(720, 48), 32, TextAlignmentOptions.Center);
            subtitle.text = "Our team";
            subtitle.color = MutedInk;

            Button close = MakeButton("CloseButton", cardRect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72, -72), new Vector2(120, 120), "btn_close", null, 0);
            close.image.type = Image.Type.Simple;
            close.image.preserveAspect = true;

            // Four rows of 120 plus three 10-unit gaps is 510. Six rows is the
            // ceiling, and this list does not scroll the way Badges does: its
            // length is the size of the team, not authored content, so the
            // ceiling is asserted rather than engineered around. docs/UI.md
            // §BadgesPanel, "The rule this sets for every other capped list".
            if (Makers.Length > MaxMakerRows)
            {
                Debug.LogError($"[SampleGardenBuilder] {Makers.Length} makers, but the credits card holds " +
                               $"{MaxMakerRows}. Grow the card or give it a ScrollRect - do not just add a row.");
            }

            RectTransform makerGrid = MakeGrid("MakerGrid", cardRect, new Vector2(0, -212),
                new Vector2(880, 510), new Vector2(860, 120), new Vector2(0, 10), 1);

            TMP_Text note = MakeLabel("Note", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -810), new Vector2(800, 96), 32, TextAlignmentOptions.Center, wrap: true);
            note.text = NoteText;
            note.color = MutedInk;

            Button back = MakeButton("BackButton", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -968), new Vector2(560, 140), "button_green", "Back", 48);
            AddButtonGlyph(back, "btn_back", new Vector2(148, 16), new Vector2(-32, -16),
                glyphSize: 84, glyphX: 86);

            var screen = backdrop.gameObject.AddComponent<DevelopersScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("panel").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.FindProperty("makerGrid").objectReferenceValue = makerGrid;
            so.FindProperty("rowSprite").objectReferenceValue = ArtPack.Load("button_cream");
            FillMakers(so.FindProperty("makers"));
            so.ApplyModifiedPropertiesWithoutUndo();

            backdrop.gameObject.SetActive(false);
            return screen;
        }

        /// <summary>
        /// Copies <see cref="Makers"/> into the panel's serialized array, so
        /// the names live in one table in this file and nowhere else - not in
        /// the scene, not in a prefab, not in a hand-made asset.
        /// </summary>
        private static void FillMakers(SerializedProperty property)
        {
            property.arraySize = Makers.Length;

            for (int i = 0; i < Makers.Length; i++)
            {
                SerializedProperty element = property.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("name").stringValue = Makers[i].Name;
                element.FindPropertyRelative("role").stringValue = Makers[i].Role;
                element.FindPropertyRelative("glyph").objectReferenceValue = ArtPack.Load(Makers[i].Glyph);
            }
        }

        // ---------------------------------------------------------------------
        // Settings
        // ---------------------------------------------------------------------

        /// <summary>
        /// The Settings rows, top to bottom, and the only place they are listed:
        /// §6.9's four. The card grows from the count by itself (942 for four).
        /// </summary>
        private static readonly SettingsRowKind[] SettingsRows =
        {
            SettingsRowKind.Sound,
            SettingsRowKind.SwitchGardener,
            SettingsRowKind.NewGarden,
            SettingsRowKind.Gardeners
        };

        /// <summary>
        /// Mute, Switch gardener, "Start a new garden" with the shared
        /// confirmation, and the teacher's Gardeners row behind a 2000 ms hold.
        /// docs/UI.md §6.9.
        ///
        /// Title, subtitle, close disc and row are the badge cabinet's, so the
        /// card is already learned. Card-local budget, measured down from the
        /// top edge, for n rows:
        ///
        ///     0 ..  34   card margin
        ///    34 .. 114   Title             80
        ///   132 .. 180   Subtitle          48
        ///   180 .. 212   gap               32
        ///   212 ..       SettingsGrid      n x 120 + (n - 1) x 10
        ///                gap               40
        ///                BackButton       140
        ///                card margin       40
        ///
        /// 432 + grid: 682 for two rows, 942 for four. Back is anchored to the
        /// card's bottom edge rather than its top, so it lands where §6.9 puts
        /// it for any row count and SettingsScreen only has to resize the card
        /// and the grid.
        ///
        /// The confirmation is not built here. It is the canvas-level
        /// <see cref="BuildConfirmDialog"/>, shared with the Market, with its
        /// own inert backdrop over whichever card asked.
        /// </summary>
        private static SettingsScreen BuildSettingsPanel(RectTransform canvasRect)
        {
            Image backdrop = MakeImage("SettingsPanel", canvasRect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            backdrop.sprite = ArtPack.Load("white");
            backdrop.color = new Color(0.10f, 0.16f, 0.12f, 0.55f);
            backdrop.raycastTarget = true;

            Image card = MakeImage("Card", backdrop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(960, SettingsScreen.CardHeightFor(SettingsRows.Length)));
            card.sprite = ArtPack.Load("panel_cream");
            card.type = Image.Type.Sliced;

            RectTransform cardRect = card.rectTransform;

            TMP_Text title = MakeLabel("Title", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -74), new Vector2(620, 80), 56, TextAlignmentOptions.Center);
            title.text = "Settings";
            title.color = Ink;

            TMP_Text subtitle = MakeLabel("Subtitle", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -156), new Vector2(720, 48), 32, TextAlignmentOptions.Center);
            subtitle.text = "For you and your teacher";
            subtitle.color = MutedInk;

            Button close = MakeButton("CloseButton", cardRect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72, -72), new Vector2(120, 120), "btn_close", null, 0);
            close.image.type = Image.Type.Simple;
            close.image.preserveAspect = true;

            RectTransform settingsGrid = MakeGrid("SettingsGrid", cardRect, new Vector2(0, -212),
                new Vector2(880, SettingsScreen.GridHeightFor(SettingsRows.Length)),
                new Vector2(860, SettingsScreen.RowHeight), new Vector2(0, SettingsScreen.RowGap), 1);

            Button back = MakeButton("BackButton", cardRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 110), new Vector2(560, 140), "button_green", "Back", 48);
            AddButtonGlyph(back, "btn_back", new Vector2(148, 16), new Vector2(-32, -16),
                glyphSize: 84, glyphX: 86);

            var screen = backdrop.gameObject.AddComponent<SettingsScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("panel").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("card").objectReferenceValue = cardRect;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.FindProperty("grid").objectReferenceValue = settingsGrid;
            so.FindProperty("rowSprite").objectReferenceValue = ArtPack.Load("button_cream");
            so.FindProperty("soundOnSprite").objectReferenceValue = ArtPack.Load("btn_sound_on");
            so.FindProperty("soundOffSprite").objectReferenceValue = ArtPack.Load("btn_sound_off");
            so.FindProperty("newGardenSprite").objectReferenceValue = ArtPack.Load("hint_plant");
            so.FindProperty("lockedSprite").objectReferenceValue = ArtPack.Load("btn_locked");
            so.FindProperty("meterFrameSprite").objectReferenceValue = ArtPack.Load("meter_frame");
            so.FindProperty("meterFillSprite").objectReferenceValue = ArtPack.Load("meter_fill_growth");
            FillAvatarSprites(so.FindProperty("avatarSprites"));

            SerializedProperty rows = so.FindProperty("rows");
            rows.arraySize = SettingsRows.Length;
            for (int i = 0; i < SettingsRows.Length; i++)
            {
                rows.GetArrayElementAtIndex(i).enumValueIndex = (int)SettingsRows[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            backdrop.gameObject.SetActive(false);
            return screen;
        }

        private static void WireSettingsToPicker(SettingsScreen settings, ProfilePickerScreen picker)
        {
            var so = new SerializedObject(settings);
            so.FindProperty("profilePicker").objectReferenceValue = picker;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>PROFILES.md §6's eight, in LGH.Core's AvatarAssignment.List order, for a runtime lookup by id.</summary>
        private static void FillAvatarSprites(SerializedProperty property)
        {
            IReadOnlyList<string> avatars = LGH.Core.AvatarAssignment.List;
            property.arraySize = avatars.Count;

            for (int i = 0; i < avatars.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = ArtPack.Load(avatars[i]);
            }
        }

        // ---------------------------------------------------------------------
        // Profile picker
        // ---------------------------------------------------------------------

        /// <summary>
        /// "Who is playing?", teacher mode, and the gardener card. docs/UI.md
        /// §6.11. Only the frame is built here; ProfilePickerScreen builds the
        /// tiles and avatar cells, sizes the card from the gardener count and
        /// switches between child and teacher faces.
        ///
        /// Card 960 x (340 + grid) in child mode, (504 + grid) in teacher mode;
        /// built at the eight-gardener child height, 1572:
        ///
        ///     0 ..   34   card margin
        ///    34 ..  114   Title              80
        ///   132 ..  188   Subtitle           56   (teacher: 132..180, Label 32)
        ///   212 .. 1444   ProfileGrid      1232   4 x 296 + 3 x 16
        ///  1476 .. 1532   Help               56   child only; bottom-anchored
        ///  1532 .. 1572   card margin        40
        ///
        /// Teacher mode keeps the grid and adds, bottom-anchored, Status (48,
        /// 212 up) and Done (140, 40 up), so the card is 1736 at eight slots.
        ///
        /// The gardener card is top-anchored at 80 from the screen's top, so the
        /// name field (224..344) stays above an Android soft keyboard, which
        /// does not lift the canvas. 860 x 1128 when editing, 940 when new:
        ///
        ///     0 ..   40   card margin
        ///    40 ..  120   Title              80
        ///   144 ..  264   NameField         120
        ///   272 ..  312   Hint               40
        ///   344 ..  720   AvatarGrid        376   2 x 180 + 16
        ///   760 ..  900   SaveButton        140
        ///   956 .. 1088   RemoveButton      132
        ///  1088 .. 1128   card margin        40
        ///
        /// The remove confirmation is the shared canvas-level ConfirmDialog.
        /// </summary>
        private static ProfilePickerScreen BuildProfilePickerPanel(RectTransform canvasRect)
        {
            Image backdrop = MakeImage("ProfilePickerPanel", canvasRect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            backdrop.sprite = ArtPack.Load("white");
            backdrop.color = new Color(0.10f, 0.16f, 0.12f, 0.55f);
            backdrop.raycastTarget = true;

            Image card = MakeImage("Card", backdrop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(960, ProfilePickerScreen.CardHeightFor(8, teacher: false)));
            card.sprite = ArtPack.Load("panel_cream");
            card.type = Image.Type.Sliced;

            RectTransform cardRect = card.rectTransform;
            Vector2 top = new Vector2(0.5f, 1f);
            Vector2 bottom = new Vector2(0.5f, 0f);

            TMP_Text title = MakeLabel("Title", cardRect, top, top,
                new Vector2(0, -74), new Vector2(620, 80), 56, TextAlignmentOptions.Center);
            title.text = "Who is playing?";
            title.color = Ink;

            TMP_Text subtitle = MakeLabel("Subtitle", cardRect, top, top,
                new Vector2(0, -160), new Vector2(720, 56), 40, TextAlignmentOptions.Center);
            subtitle.text = "Tap your picture.";
            subtitle.color = Ink;

            Button close = MakeButton("CloseButton", cardRect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72, -72), new Vector2(120, 120), "btn_close", null, 0);
            close.image.type = Image.Type.Simple;
            close.image.preserveAspect = true;

            // UpperLeft, not MakeGrid's UpperCenter: an odd last tile stays under
            // the left column instead of jumping when the next child is added.
            RectTransform profileGrid = MakeGrid("ProfileGrid", cardRect, new Vector2(0, -212),
                new Vector2(880, ProfilePickerScreen.GridHeightFor(8)), new Vector2(432, 296), new Vector2(16, 16), 2);
            var gridLayout = profileGrid.GetComponent<GridLayoutGroup>();
            gridLayout.startCorner = GridLayoutGroup.Corner.UpperLeft;
            gridLayout.childAlignment = TextAnchor.UpperLeft;
            CanvasGroup gridGroup = profileGrid.gameObject.AddComponent<CanvasGroup>();

            // Bottom-anchored, pivot at the bottom: MakeLabel centres its pivot,
            // so the band's centre is given instead.
            TMP_Text help = MakeLabel("Help", cardRect, bottom, bottom,
                new Vector2(0, 40 + 28), new Vector2(800, 56), 40, TextAlignmentOptions.Center);
            help.text = "Not here? Ask your teacher.";
            help.color = MutedInk;

            TMP_Text status = MakeLabel("Status", cardRect, bottom, bottom,
                new Vector2(0, 212 + 24), new Vector2(800, 48), 32, TextAlignmentOptions.Center);
            status.color = MutedInk;
            status.gameObject.SetActive(false);

            Button done = MakeButton("DoneButton", cardRect, bottom, bottom,
                new Vector2(0, 40 + 70), new Vector2(560, 140), "button_green", "Done", 48);
            AddButtonGlyph(done, "btn_confirm", new Vector2(148, 16), new Vector2(-32, -16),
                glyphSize: 84, glyphX: 86);
            done.gameObject.SetActive(false);

            // --- The gardener card, its own inert backdrop over the picker card.
            Image gardenerPanel = MakeImage("GardenerPanel", backdrop.rectTransform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            gardenerPanel.sprite = ArtPack.Load("white");
            gardenerPanel.color = new Color(0.10f, 0.16f, 0.12f, 0.55f);
            gardenerPanel.raycastTarget = true;

            Image gardenerCard = MakeImage("Card", gardenerPanel.rectTransform, top, top,
                new Vector2(0, -80), new Vector2(860, ProfilePickerScreen.EditCardHeight), pivotY: 1f);
            gardenerCard.sprite = ArtPack.Load("panel_cream");
            gardenerCard.type = Image.Type.Sliced;
            RectTransform editRect = gardenerCard.rectTransform;

            TMP_Text gardenerTitle = MakeLabel("Title", editRect, top, top,
                new Vector2(0, -80), new Vector2(620, 80), 56, TextAlignmentOptions.Center);
            gardenerTitle.text = "Change gardener";
            gardenerTitle.color = Ink;

            Button gardenerClose = MakeButton("CloseButton", editRect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72, -72), new Vector2(120, 120), "btn_close", null, 0);
            gardenerClose.image.type = Image.Type.Simple;
            gardenerClose.image.preserveAspect = true;

            TMP_InputField nameField = BuildNameField(editRect);

            TMP_Text hint = MakeLabel("Hint", editRect, top, top,
                new Vector2(0, -272 - 20), new Vector2(780, 40), 32, TextAlignmentOptions.Left);
            hint.text = "1 to 14 letters. Two can share a name.";
            hint.color = MutedInk;

            RectTransform avatarGrid = MakeGrid("AvatarGrid", editRect, new Vector2(0, -344),
                new Vector2(768, 376), new Vector2(180, 180), new Vector2(16, 16), 4);

            Button save = MakeButton("SaveButton", editRect, top, top,
                new Vector2(0, -760 - 70), new Vector2(560, 140), "button_green", "Save", 48);
            AddButtonGlyph(save, "btn_confirm", new Vector2(148, 16), new Vector2(-32, -16),
                glyphSize: 84, glyphX: 86);

            Button remove = MakeButton("RemoveButton", editRect, top, top,
                new Vector2(0, -956 - 66), new Vector2(560, 132), "button_orange", "Remove", 40);
            AddButtonGlyph(remove, "mark_wrong", new Vector2(148, 14), new Vector2(-32, -14),
                glyphSize: 84, glyphX: 86);

            var screen = backdrop.gameObject.AddComponent<ProfilePickerScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("panel").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("card").objectReferenceValue = cardRect;
            so.FindProperty("titleLabel").objectReferenceValue = title;
            so.FindProperty("subtitleLabel").objectReferenceValue = subtitle;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("grid").objectReferenceValue = profileGrid;
            so.FindProperty("gridGroup").objectReferenceValue = gridGroup;
            so.FindProperty("helpLabel").objectReferenceValue = help;
            so.FindProperty("statusLabel").objectReferenceValue = status;
            so.FindProperty("doneButton").objectReferenceValue = done;
            so.FindProperty("gardenerPanel").objectReferenceValue = gardenerPanel.gameObject;
            so.FindProperty("gardenerCard").objectReferenceValue = editRect;
            so.FindProperty("gardenerTitle").objectReferenceValue = gardenerTitle;
            so.FindProperty("gardenerCloseButton").objectReferenceValue = gardenerClose;
            so.FindProperty("nameField").objectReferenceValue = nameField;
            so.FindProperty("hintLabel").objectReferenceValue = hint;
            so.FindProperty("avatarGrid").objectReferenceValue = avatarGrid;
            so.FindProperty("saveButton").objectReferenceValue = save;
            so.FindProperty("removeButton").objectReferenceValue = remove;
            so.FindProperty("tileSprite").objectReferenceValue = ArtPack.Load("button_cream");
            so.FindProperty("pickedTileSprite").objectReferenceValue = ArtPack.Load("button_green");
            so.FindProperty("tickSprite").objectReferenceValue = ArtPack.Load("mark_correct");
            so.FindProperty("lockedSprite").objectReferenceValue = ArtPack.Load("btn_locked");
            so.FindProperty("addSprite").objectReferenceValue = ArtPack.Load("hint_plant");
            so.FindProperty("removeGlyph").objectReferenceValue = ArtPack.Load("mark_wrong");
            FillAvatarSprites(so.FindProperty("avatarSprites"));
            so.ApplyModifiedPropertiesWithoutUndo();

            gardenerPanel.gameObject.SetActive(false);
            backdrop.gameObject.SetActive(false);
            return screen;
        }

        /// <summary>
        /// The one keyboard in the game, used only by a teacher. 780 x 120,
        /// button_cream at ppuM 2, typed text at Heading 48 inset (32, 16).
        ///
        /// Standard content type: Name or Alphanumeric would filter the digits,
        /// periods and apostrophes PROFILES.md §5 allows, and fight the Core
        /// rule that Save applies. shouldHideMobileInput is false, so Android's
        /// own strip above the keyboard is the fallback if a device covers the
        /// field anyway. Nothing listens to onSubmit but a release: Save is the
        /// only commit. In the editor and on Windows the physical keyboard types
        /// into the same field.
        /// </summary>
        private static TMP_InputField BuildNameField(RectTransform editRect)
        {
            Vector2 top = new Vector2(0.5f, 1f);
            Image background = MakeImage("NameField", editRect, top, top,
                new Vector2(0, -144), new Vector2(780, 120), pivotY: 1f);
            background.sprite = ArtPack.Load("button_cream");
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 2f;

            var areaGo = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            RectTransform area = areaGo.GetComponent<RectTransform>();
            area.SetParent(background.rectTransform, false);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(32, 16);
            area.offsetMax = new Vector2(-32, -16);

            TMP_Text placeholder = MakeLabel("Placeholder", area, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, 48, TextAlignmentOptions.Left);
            placeholder.rectTransform.offsetMin = Vector2.zero;
            placeholder.rectTransform.offsetMax = Vector2.zero;
            placeholder.text = "Type a name";
            placeholder.color = MutedInk;

            TMP_Text text = MakeLabel("Text", area, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, 48, TextAlignmentOptions.Left);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            text.color = Ink;

            var field = background.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = background;
            field.transition = Selectable.Transition.None;
            field.textViewport = area;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.contentType = TMP_InputField.ContentType.Standard;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.characterLimit = LGH.Core.ProfileNames.MaxLength;
            field.richText = false;

            // Not through the property: off Android and iOS its setter forces
            // true, so in the editor that runs this builder it would silently
            // save the opposite of what the gardener card needs.
            var fieldSo = new SerializedObject(field);
            fieldSo.FindProperty("m_HideMobileInput").boolValue = false;
            fieldSo.ApplyModifiedPropertiesWithoutUndo();
            return field;
        }

        // ---------------------------------------------------------------------
        // Market
        // ---------------------------------------------------------------------

        /// <summary>
        /// One panel, two tabs: sell the harvest, buy tool tiers. docs/UI.md §6.10.
        ///
        /// Only the frame is built here. MarketScreen builds the rows at runtime
        /// from LGH.Core's Market.BuyOrder and Market.SellOrder, so a price or a
        /// tier is never a scene edit.
        ///
        /// Card 960 x 1480, the same on both tabs so switching never moves the
        /// title, the tabs or the disc. Card-local budget, measured down from
        /// the top edge:
        ///
        ///     0 ..   34   card margin
        ///    34 ..  114   Title             80
        ///   136 ..  200   WalletChip        64
        ///   200 ..  224   gap               24
        ///   224 ..  356   Tabs             132
        ///   356 ..  380   gap               24
        ///   380 .. 1276   List             896   4 x 212 + 3 x 16
        ///  1276 .. 1308   gap               32
        ///  1308 .. 1440   Footer           132   Sell all / empty note
        ///  1440 .. 1480   card margin       40
        ///
        /// On Buy the list is three rows and BuyNote is centred at 1256 in the
        /// band the fourth row and the footer use on Sell.
        ///
        /// One exit, the close disc: this is child content, like Badges.
        /// </summary>
        private static MarketScreen BuildMarketPanel(RectTransform canvasRect, out FeedbackLayer marketFx)
        {
            Image backdrop = MakeImage("MarketPanel", canvasRect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            backdrop.sprite = ArtPack.Load("white");
            backdrop.color = new Color(0.10f, 0.16f, 0.12f, 0.55f);
            backdrop.raycastTarget = true;

            Image card = MakeImage("Card", backdrop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(960, 1480));
            card.sprite = ArtPack.Load("panel_cream");
            card.type = Image.Type.Sliced;

            RectTransform cardRect = card.rectTransform;
            Vector2 top = new Vector2(0.5f, 1f);

            TMP_Text title = MakeLabel("Title", cardRect, top, top,
                new Vector2(0, -74), new Vector2(620, 80), 56, TextAlignmentOptions.Center);
            title.text = LGH.Core.MarketCopy.Title;
            title.color = Ink;

            Button close = MakeButton("CloseButton", cardRect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72, -72), new Vector2(120, 120), "btn_close", null, 0);
            close.image.type = Image.Type.Simple;
            close.image.preserveAspect = true;

            // --- wallet chip: the HUD's counter is behind the backdrop -------
            // No image of its own. MarketScreen lays the coin and the number
            // out as a centred pair every time the number changes.
            var chipGo = new GameObject("WalletChip", typeof(RectTransform));
            var chipRect = (RectTransform)chipGo.transform;
            chipRect.SetParent(cardRect, false);
            chipRect.anchorMin = top;
            chipRect.anchorMax = top;
            chipRect.pivot = new Vector2(0.5f, 0.5f);
            chipRect.anchoredPosition = new Vector2(0, -168);
            chipRect.sizeDelta = new Vector2(400, 64);

            Vector2 centre = new Vector2(0.5f, 0.5f);
            Image walletCoin = MakeImage("Coin", chipRect, centre, centre, new Vector2(-18, 0), new Vector2(64, 64));
            walletCoin.sprite = ArtPack.Load("reward_coin");
            walletCoin.preserveAspect = true;
            walletCoin.raycastTarget = false;

            TMP_Text amount = MakeLabel("Amount", chipRect, centre, centre,
                new Vector2(22, 0), new Vector2(320, 64), 48, TextAlignmentOptions.Left);
            amount.rectTransform.pivot = new Vector2(0f, 0.5f);
            amount.text = "0";
            amount.color = Ink;

            TMP_Text gain = MakeLabel("Gain", chipRect, centre, centre,
                new Vector2(66, 0), new Vector2(240, 64), 48, TextAlignmentOptions.Left);
            gain.rectTransform.pivot = new Vector2(0f, 0.5f);
            gain.color = Ink;
            gain.gameObject.SetActive(false);

            // --- tabs: Sell left, Buy right, because selling pays for buying --
            GameObject sellTick;
            Button sellTab = BuildMarketTab(cardRect, "SellTab", new Vector2(-224, -290), "button_green",
                LGH.Core.MarketCopy.SellTab, "reward_coin", out sellTick);
            GameObject buyTick;
            Button buyTab = BuildMarketTab(cardRect, "BuyTab", new Vector2(224, -290), "button_cream",
                LGH.Core.MarketCopy.BuyTab, "tool_watering_can", out buyTick);
            buyTick.SetActive(false);

            RectTransform sellList = MakeGrid("SellList", cardRect, new Vector2(0, -380),
                new Vector2(860, 896), new Vector2(860, 212), new Vector2(0, 16), 1);
            RectTransform buyList = MakeGrid("BuyList", cardRect, new Vector2(0, -380),
                new Vector2(860, 896), new Vector2(860, 212), new Vector2(0, 16), 1);
            buyList.gameObject.SetActive(false);

            // --- footers ------------------------------------------------------
            Button sellAll = MakeButton("SellAllButton", cardRect, top, top,
                new Vector2(0, -1374), new Vector2(560, 132), "button_orange", "", 40);
            AddButtonGlyph(sellAll, "reward_coin", new Vector2(108, 14), new Vector2(-32, -14),
                glyphSize: 64, glyphX: 66);
            TMP_Text sellAllLabel = sellAll.transform.Find("Label").GetComponent<TMP_Text>();

            TMP_Text emptyNote = MakeLabel("EmptyNote", cardRect, top, top,
                new Vector2(0, -1374), new Vector2(880, 112), 40, TextAlignmentOptions.Center, wrap: true);
            emptyNote.text = LGH.Core.MarketCopy.EmptyBasket;
            emptyNote.color = Ink;
            emptyNote.gameObject.SetActive(false);

            TMP_Text buyNote = MakeLabel("BuyNote", cardRect, top, top,
                new Vector2(0, -1256), new Vector2(880, 112), 40, TextAlignmentOptions.Center, wrap: true);
            buyNote.text = LGH.Core.MarketCopy.BuyNote;
            buyNote.color = MutedInk;
            buyNote.gameObject.SetActive(false);

            // --- MarketFx: the last child of the card ------------------------
            // PlotFx is built before every panel, so its coins would fly under
            // this card. Same pooled class, its own nested Canvas so moving
            // coins never re-batch the card; 8 = the sell-all ceiling of 7 + 1.
            var fxGo = new GameObject("MarketFx", typeof(RectTransform), typeof(Canvas), typeof(FeedbackLayer));
            var fxRect = (RectTransform)fxGo.transform;
            fxRect.SetParent(cardRect, false);
            fxRect.anchorMin = Vector2.zero;
            fxRect.anchorMax = Vector2.one;
            fxRect.offsetMin = Vector2.zero;
            fxRect.offsetMax = Vector2.zero;

            marketFx = fxGo.GetComponent<FeedbackLayer>();
            var fxSo = new SerializedObject(marketFx);
            fxSo.FindProperty("coinSprite").objectReferenceValue = ArtPack.Load("reward_coin");
            fxSo.FindProperty("coinTarget").objectReferenceValue = walletCoin.rectTransform;
            fxSo.FindProperty("poolSize").intValue = 8;
            fxSo.ApplyModifiedPropertiesWithoutUndo();

            var screen = backdrop.gameObject.AddComponent<MarketScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("panel").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("walletCoin").objectReferenceValue = walletCoin.rectTransform;
            so.FindProperty("walletAmount").objectReferenceValue = amount;
            so.FindProperty("walletGain").objectReferenceValue = gain;
            so.FindProperty("sellTab").objectReferenceValue = sellTab;
            so.FindProperty("sellTick").objectReferenceValue = sellTick;
            so.FindProperty("buyTab").objectReferenceValue = buyTab;
            so.FindProperty("buyTick").objectReferenceValue = buyTick;
            so.FindProperty("sellList").objectReferenceValue = sellList;
            so.FindProperty("buyList").objectReferenceValue = buyList;
            so.FindProperty("sellAllButton").objectReferenceValue = sellAll;
            so.FindProperty("sellAllLabel").objectReferenceValue = sellAllLabel;
            so.FindProperty("emptyNote").objectReferenceValue = emptyNote.gameObject;
            so.FindProperty("buyNote").objectReferenceValue = buyNote.gameObject;
            so.FindProperty("fx").objectReferenceValue = marketFx;
            so.FindProperty("rowSprite").objectReferenceValue = ArtPack.Load("button_cream");
            so.FindProperty("pillActSprite").objectReferenceValue = ArtPack.Load("button_orange");
            so.FindProperty("pillIdleSprite").objectReferenceValue = ArtPack.Load("button_cream");
            so.FindProperty("tabOnSprite").objectReferenceValue = ArtPack.Load("button_green");
            so.FindProperty("tabOffSprite").objectReferenceValue = ArtPack.Load("button_cream");
            so.FindProperty("coinSprite").objectReferenceValue = ArtPack.Load("reward_coin");
            so.FindProperty("tickSprite").objectReferenceValue = ArtPack.Load("mark_correct");
            so.FindProperty("pipOnSprite").objectReferenceValue = ArtPack.Load("tier_pip_on");
            so.FindProperty("pipOffSprite").objectReferenceValue = ArtPack.Load("tier_pip_off");
            so.FindProperty("gloveSprite").objectReferenceValue = ArtPack.Load("tool_glove");
            so.FindProperty("canSprite").objectReferenceValue = ArtPack.Load("tool_watering_can");
            so.FindProperty("basketSprite").objectReferenceValue = ArtPack.Load("tool_basket");
            so.ApplyModifiedPropertiesWithoutUndo();

            backdrop.gameObject.SetActive(false);
            return screen;
        }

        /// <summary>
        /// A 432 x 132 tab: an 84 glyph that is the thing you get, the word, and
        /// a tick on the selected one. Selected is fill + tick + the list below.
        /// </summary>
        private static Button BuildMarketTab(RectTransform cardRect, string name, Vector2 position,
            string spriteName, string label, string glyphName, out GameObject tick)
        {
            Button tab = MakeButton(name, cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                position, new Vector2(432, 132), spriteName, label, 48);
            AddButtonGlyph(tab, glyphName, new Vector2(132, 14), new Vector2(-72, -14),
                glyphSize: 84, glyphX: 72);

            Image tickImage = MakeImage("Tick", tab.image.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-44, 0), new Vector2(64, 64));
            tickImage.sprite = ArtPack.Load("mark_correct");
            tickImage.preserveAspect = true;
            tickImage.raycastTarget = false;

            tick = tickImage.gameObject;
            return tab;
        }

        // ---------------------------------------------------------------------
        // The confirmation, shared by Settings and Market
        // ---------------------------------------------------------------------

        /// <summary>
        /// The game's one confirmation card, with two callers. docs/UI.md §6.9
        /// and §6.10 "The second confirmation".
        ///
        /// A full-screen canvas child with its own inert backdrop, built after
        /// SettingsPanel and MarketPanel so it draws over both, and before the
        /// toast. The strings and the act glyph are filled by whichever screen
        /// calls ConfirmDialog.Show.
        ///
        ///     0 ..  40   card margin
        ///    40 .. 120   Title             80
        ///   152 .. 296   Body             144   three lines at 40
        ///   336 .. 476   SafeButton       140   first, largest, Heading 48
        ///   508 .. 640   ActButton        132   second, smaller, Reading 40
        ///   640 .. 680   card margin
        ///
        /// Body sits at -224, the centre of its 152..296 band. §6.10's table
        /// still prints §6.9's old -248, which §6.9 corrected as a typo.
        /// </summary>
        private static ConfirmDialog BuildConfirmDialog(RectTransform canvasRect)
        {
            Image backdrop = MakeImage("ConfirmDialog", canvasRect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            backdrop.sprite = ArtPack.Load("white");
            backdrop.color = new Color(0.10f, 0.16f, 0.12f, 0.55f);
            // Inert, not dismissable: the child answers the question rather
            // than escaping it, and both buttons exit.
            backdrop.raycastTarget = true;

            Image card = MakeImage("Card", backdrop.rectTransform, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 680));
            card.sprite = ArtPack.Load("panel_cream");
            card.type = Image.Type.Sliced;

            RectTransform cardRect = card.rectTransform;
            Vector2 top = new Vector2(0.5f, 1f);

            TMP_Text title = MakeLabel("Title", cardRect, top, top,
                new Vector2(0, -80), new Vector2(780, 80), 56, TextAlignmentOptions.Center);
            title.color = Ink;

            TMP_Text body = MakeLabel("Body", cardRect, top, top,
                new Vector2(0, -224), new Vector2(780, 144), 40, TextAlignmentOptions.Center, wrap: true);
            body.color = Ink;

            // Safe first, larger, and a type step bigger - the channel that
            // survives greyscale. Orange, not red: Ink on red is 3.15:1.
            Button safe = MakeButton("SafeButton", cardRect, top, top,
                new Vector2(0, -406), new Vector2(560, 140), "button_green", "", 48);
            AddButtonGlyph(safe, "btn_back", new Vector2(148, 16), new Vector2(-32, -16),
                glyphSize: 84, glyphX: 86);

            Button act = MakeButton("ActButton", cardRect, top, top,
                new Vector2(0, -574), new Vector2(560, 132), "button_orange", "", 40);
            AddButtonGlyph(act, "hint_plant", new Vector2(148, 14), new Vector2(-32, -14),
                glyphSize: 84, glyphX: 86);

            var dialog = backdrop.gameObject.AddComponent<ConfirmDialog>();
            var so = new SerializedObject(dialog);
            so.FindProperty("panel").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("titleLabel").objectReferenceValue = title;
            so.FindProperty("bodyLabel").objectReferenceValue = body;
            so.FindProperty("safeButton").objectReferenceValue = safe;
            so.FindProperty("safeLabel").objectReferenceValue = safe.transform.Find("Label").GetComponent<TMP_Text>();
            so.FindProperty("actButton").objectReferenceValue = act;
            so.FindProperty("actLabel").objectReferenceValue = act.transform.Find("Label").GetComponent<TMP_Text>();
            so.FindProperty("actGlyph").objectReferenceValue = act.transform.Find("Glyph").GetComponent<Image>();
            so.ApplyModifiedPropertiesWithoutUndo();

            backdrop.gameObject.SetActive(false);
            return dialog;
        }

        private static void WireConfirmDialog(Object screen, ConfirmDialog dialog)
        {
            var so = new SerializedObject(screen);
            so.FindProperty("confirmDialog").objectReferenceValue = dialog;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------------
        // Seed picker
        // ---------------------------------------------------------------------

        /// <summary>
        /// The row of seed packets. Only the container and its layout are built
        /// here - SeedPicker fills in one cell per crop at runtime, so adding a
        /// fifth vegetable never means editing the scene.
        /// </summary>
        private static SeedPicker BuildSeedPicker(RectTransform canvasRect)
        {
            var rootGo = new GameObject("SeedPicker", typeof(RectTransform));
            RectTransform rootRect = rootGo.GetComponent<RectTransform>();
            rootRect.SetParent(canvasRect, false);
            // Top-anchored, not centred: this is what keeps the packets a fixed
            // 42 px below the HUD on every supported aspect instead of swinging
            // 170 units across them.
            rootRect.anchorMin = new Vector2(0.5f, 1f);
            rootRect.anchorMax = new Vector2(0.5f, 1f);
            rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0, -196);
            rootRect.sizeDelta = new Vector2(1000, 296);

            TMP_Text caption = MakeLabel("Caption", rootRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -28), new Vector2(700, 44), 36, TextAlignmentOptions.Center);
            caption.text = "Choose a seed";
            // Always drawn on sky: the caption lands at least +664 above the
            // canvas centre and the world canvas's horizon is fixed at +400.
            // This ink on C.sky is 7.93:1.
            caption.color = new Color(0.16f, 0.24f, 0.18f);

            var rowGo = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            RectTransform rowRect = rowGo.GetComponent<RectTransform>();
            rowRect.SetParent(rootRect, false);
            rowRect.anchorMin = new Vector2(0.5f, 1f);
            rowRect.anchorMax = new Vector2(0.5f, 1f);
            rowRect.pivot = new Vector2(0.5f, 0.5f);
            rowRect.anchoredPosition = new Vector2(0, -178);
            rowRect.sizeDelta = new Vector2(1000, 224);

            var layout = rowGo.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 24;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var picker = rootGo.AddComponent<SeedPicker>();
            var so = new SerializedObject(picker);
            so.FindProperty("row").objectReferenceValue = rowRect;
            so.FindProperty("cellSprite").objectReferenceValue = ArtPack.Load("button_cream");
            // The chosen packet swaps its fill as well as growing and gaining a
            // tick: three channels, and none of them colour on its own.
            so.FindProperty("selectedCellSprite").objectReferenceValue = ArtPack.Load("button_green");
            so.FindProperty("selectedMarkSprite").objectReferenceValue = ArtPack.Load("mark_correct");
            so.ApplyModifiedPropertiesWithoutUndo();

            return picker;
        }

        // ---------------------------------------------------------------------
        // Quiz panel
        // ---------------------------------------------------------------------

        /// <summary>
        /// Builds the learning panel over the garden and returns the wired
        /// QuizScreen. It starts hidden; QuizScreen.Awake enforces that too, so
        /// a scene saved with the panel visible still opens closed.
        /// </summary>
        private static QuizScreen BuildQuizPanel(RectTransform canvasRect)
        {
            // Full-screen dimmer. raycastTarget stays on so it swallows taps
            // meant for the garden underneath.
            Image backdrop = MakeImage("QuizPanel", canvasRect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            backdrop.sprite = ArtPack.Load("white");
            backdrop.color = new Color(0.10f, 0.16f, 0.12f, 0.55f);
            backdrop.raycastTarget = true;

            // 1540 rather than 1360, to fit type a child can read. That still
            // leaves 61 units of margin on the shortest supported canvas.
            Image card = MakeImage("Card", backdrop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(940, 1540));
            card.sprite = ArtPack.Load("panel_cream");
            card.type = Image.Type.Sliced;

            RectTransform cardRect = card.rectTransform;

            TMP_Text title = MakeLabel("Title", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -74), new Vector2(620, 80), 56, TextAlignmentOptions.Center);
            title.color = Ink;

            TMP_Text progress = MakeLabel("Progress", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -156), new Vector2(720, 48), 32, TextAlignmentOptions.Center);
            progress.color = MutedInk;

            // Lesson text, question prompts and the results message all share
            // this label, so it must wrap.
            TMP_Text body = MakeLabel("Body", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -416), new Vector2(800, 420), 40, TextAlignmentOptions.Top, wrap: true);
            body.color = Ink;

            Button close = MakeButton("CloseButton", cardRect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72, -72), new Vector2(120, 120), "btn_close", null, 0);
            close.image.type = Image.Type.Simple;
            close.image.preserveAspect = true;

            var choiceButtons = new List<Button>();
            var choiceLabels = new List<TMP_Text>();
            var choiceKeyLabels = new List<TMP_Text>();
            var choiceTicks = new List<Image>();

            // All three answers are neutral cream. They used to be blue, orange
            // and green - and green is the game's "correct" colour, worn by one
            // answer before the child has chosen. Under deuteranopia the orange
            // and green converged, so the only two a colour-blind child could
            // tell apart were the two carrying false meaning.
            //
            // Cream also fixes the existing tint for free: QuizScreen multiplies
            // its correct/wrong tints into the button graphic, and a multiply
            // over a coloured base muddies where over cream it reads true -
            // 8.32:1 and 7.26:1 with Ink. No change to QuizScreen.cs.
            for (int i = 0; i < 3; i++)
            {
                Button choice = MakeButton($"Choice_{i}", cardRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0, 40 - i * 152), new Vector2(800, 132), "button_cream", "Choice", 40, wrap: true);

                // Captured before the key is added: QuizScreen is wired to this
                // one label, and a child walk would find whichever comes first.
                TMP_Text choiceLabel = choice.GetComponentInChildren<TMP_Text>();
                choiceLabel.rectTransform.offsetMin = new Vector2(104, 14);
                choiceLabel.rectTransform.offsetMax = new Vector2(-32, -14);

                // "A"/"B"/"C" on a question, "1"/"2"/"3" on the lesson picker.
                // QuizScreen owns the text from here; this is only the seed.
                TMP_Text key = MakeLabel("Key", choice.image.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(56, 0), new Vector2(64, 64), 40, TextAlignmentOptions.Center);
                key.text = ((char)('A' + i)).ToString();
                key.color = MutedInk;

                // Shown only on the lesson picker, on a lesson already
                // finished. Right-anchored so it clears the centred title by 88
                // units at the longest title in the content - docs/UI.md §6.8.
                Image tick = MakeImage("Tick", choice.image.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-32, 0), new Vector2(64, 64), pivotX: 1f);
                tick.sprite = ArtPack.Load("mark_correct");
                tick.type = Image.Type.Simple;
                tick.preserveAspect = true;
                tick.raycastTarget = false; // or it swallows the tap on its own row
                tick.gameObject.SetActive(false);

                choiceButtons.Add(choice);
                choiceLabels.Add(choiceLabel);
                choiceKeyLabels.Add(key);
                choiceTicks.Add(tick);
            }

            // The mark sits beside the explanation rather than above it: in the
            // feedback step the choices, the mark, the explanation and Next are
            // all on screen at once, and above it the mark overlapped Choice_2.
            Image mark = MakeImage("FeedbackMark", cardRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-350, 280), new Vector2(110, 110));
            mark.preserveAspect = true;
            mark.raycastTarget = false;

            TMP_Text explanation = MakeLabel("Explanation", cardRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(68, 280), new Vector2(664, 152), 40, TextAlignmentOptions.Center, wrap: true);
            explanation.color = Ink;

            var stars = new List<Image>();
            for (int i = 0; i < 3; i++)
            {
                Image star = MakeImage($"Star_{i}", cardRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2((i - 1) * 160, -60), new Vector2(140, 140));
                star.preserveAspect = true;
                star.raycastTarget = false;
                stars.Add(star);
            }

            Button next = MakeButton("NextButton", cardRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 110), new Vector2(560, 140), "button_green", "Next", 48);

            var quizScreen = backdrop.gameObject.AddComponent<QuizScreen>();
            var so = new SerializedObject(quizScreen);
            so.FindProperty("panel").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("cardRect").objectReferenceValue = cardRect;
            so.FindProperty("titleLabel").objectReferenceValue = title;
            so.FindProperty("progressLabel").objectReferenceValue = progress;
            so.FindProperty("bodyLabel").objectReferenceValue = body;
            so.FindProperty("feedbackMark").objectReferenceValue = mark;
            so.FindProperty("correctSprite").objectReferenceValue = ArtPack.Load("mark_correct");
            so.FindProperty("wrongSprite").objectReferenceValue = ArtPack.Load("mark_wrong");
            so.FindProperty("explanationLabel").objectReferenceValue = explanation;
            so.FindProperty("starFilledSprite").objectReferenceValue = ArtPack.Load("reward_star");
            so.FindProperty("starEmptySprite").objectReferenceValue = ArtPack.Load("star_empty");
            so.FindProperty("nextButton").objectReferenceValue = next;
            so.FindProperty("nextLabel").objectReferenceValue = next.GetComponentInChildren<TMP_Text>();

            FillArray(so.FindProperty("choiceButtons"), choiceButtons);
            FillArray(so.FindProperty("choiceLabels"), choiceLabels);
            FillArray(so.FindProperty("choiceKeyLabels"), choiceKeyLabels);
            FillArray(so.FindProperty("choiceTicks"), choiceTicks);
            FillArray(so.FindProperty("stars"), stars);

            so.ApplyModifiedPropertiesWithoutUndo();

            backdrop.gameObject.SetActive(false);
            return quizScreen;
        }

        private static void FillArray<T>(SerializedProperty property, List<T> values) where T : Object
        {
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        /// <summary>
        /// A sliced sprite button with an optional centred label. Pass a null
        /// label for icon-only buttons such as close.
        /// </summary>
        private static Button MakeButton(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 position, Vector2 size, string spriteName, string label, float fontSize, bool wrap = false)
        {
            Image image = MakeImage(name, parent, anchorMin, anchorMax, position, size);
            image.sprite = ArtPack.Load(spriteName);
            image.type = Image.Type.Sliced;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            if (label != null)
            {
                TMP_Text text = MakeLabel("Label", image.rectTransform, Vector2.zero, Vector2.one,
                    Vector2.zero, Vector2.zero, fontSize, TextAlignmentOptions.Center, wrap);
                text.rectTransform.offsetMin = new Vector2(28, 12);
                text.rectTransform.offsetMax = new Vector2(-28, -12);
                text.text = label;
                text.color = Ink;
            }

            return button;
        }

        /// <summary>
        /// Puts a glyph on the left of a button and pushes the label clear of
        /// it.
        ///
        /// Every wide button carries a word AND a picture: a child who cannot
        /// yet read "Badges" can still learn that the badge shape is where the
        /// badges are. The insets are passed in because the buttons are not all
        /// the same height, so their labels are not inset by the same amount.
        ///
        /// The defaults are the size ladder's in-button glyph, 84 at x 86, which
        /// is what a 560-wide button takes. The two 272-wide halves of the
        /// badges row pass the 64 chip-icon size at x 44 instead: an 84 glyph
        /// there would leave 148 units of label well, and "My Work" at Reading
        /// 40 needs about 140 of it.
        /// </summary>
        private static Image AddButtonGlyph(Button button, string spriteName, Vector2 labelMin, Vector2 labelMax,
            float glyphSize = 84f, float glyphX = 86f)
        {
            Image glyph = MakeImage("Glyph", button.image.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(glyphX, 0), new Vector2(glyphSize, glyphSize));
            glyph.sprite = ArtPack.Load(spriteName);
            glyph.preserveAspect = true;
            glyph.raycastTarget = false;

            var label = (RectTransform)button.transform.Find("Label");
            label.offsetMin = labelMin;
            label.offsetMax = labelMax;
            return glyph;
        }

        /// <summary>
        /// The speaker button in the HUD.
        ///
        /// It is built here rather than wired into GardenScreen because it does
        /// not belong to the garden: it talks to the AudioManager and to
        /// nothing else, so the screen never has to know it exists.
        ///
        /// Image.Type stays Simple. The round icon buttons are discs, not
        /// stretchable panels, and they carry no slice border - slicing one
        /// would smear it.
        /// </summary>
        private static void BuildMuteButton(RectTransform hud)
        {
            Image icon = MakeImage("MuteButton", hud, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(440, 0), new Vector2(96, 96));
            icon.sprite = ArtPack.Load("btn_sound_on");
            icon.preserveAspect = true;

            var button = icon.gameObject.AddComponent<Button>();
            button.targetGraphic = icon;

            var toggle = icon.gameObject.AddComponent<MuteToggle>();
            var toggleSo = new SerializedObject(toggle);
            toggleSo.FindProperty("button").objectReferenceValue = button;
            toggleSo.FindProperty("icon").objectReferenceValue = icon;
            toggleSo.FindProperty("soundOnSprite").objectReferenceValue = ArtPack.Load("btn_sound_on");
            toggleSo.FindProperty("soundOffSprite").objectReferenceValue = ArtPack.Load("btn_sound_off");
            toggleSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------------
        // Small UI factory helpers
        // ---------------------------------------------------------------------

        private static Image MakeImage(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 position, Vector2 size, float pivotX = 0.5f, float pivotY = 0.5f,
            bool stretch = false, bool stretchHorizontally = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(pivotX, pivotY);

            if (stretch)
            {
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            else if (stretchHorizontally)
            {
                rect.anchoredPosition = position;
                rect.sizeDelta = size;
            }
            else
            {
                rect.anchoredPosition = position;
                rect.sizeDelta = size;
            }

            return go.GetComponent<Image>();
        }

        /// <summary>
        /// HUD labels are short and must not wrap; lesson text, questions and
        /// explanations are sentences and must. Passing wrap: true is what keeps
        /// a question from being clipped to one line.
        /// </summary>
        private static TMP_Text MakeLabel(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment, bool wrap = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var label = go.AddComponent<TextMeshProUGUI>();
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            return label;
        }
    }
}
