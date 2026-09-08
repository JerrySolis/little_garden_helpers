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
        /// The crops the pack ships art for, and the pacing each is authored at.
        ///
        /// Stage durations are seconds of *effective growth* - time that only
        /// accrues while the plant is watered and below the weed stall - so the
        /// real time to a harvest is always longer, and how much longer is up
        /// to the child. Every crop here needs both watering and weeding at
        /// least once before it can ripen. That is the point of the numbers: a
        /// crop that ripens unattended makes the watering can decorative and
        /// makes the game a timer with a garden drawn on it.
        /// ShippedCropPacingTests guards it, and will fail if these are
        /// re-tuned without re-tuning the expectations there.
        ///
        /// Pechay is the demonstration crop and is first for that reason: a
        /// fresh profile opens on it, and its whole plant-water-weed-harvest
        /// loop runs in about two and a half minutes, which is what a panel
        /// demo and a first playtest need.
        ///
        /// The other three run at the scale the manuscript actually promises.
        /// Water lasts four hours, so at roughly one watering a day a tomato
        /// ripens in about two days, okra three and an eggplant four. Weeds
        /// sprout every eight hours and stall growth at three, so a plant left
        /// for a full day stops until it is weeded. Growth over a closed app
        /// is now observable - and so is neglect over a closed app, which is
        /// the same feature seen from the other side.
        ///
        /// The sprite names here must match the art pack, and each crop needs
        /// exactly one more sprite than it has stages - see PlantDefinitionAsset.
        ///
        /// The order of this array is the order the seed packets appear in,
        /// written into each asset as displayOrder.
        /// </summary>
        private static readonly (string Id, string Display, int[] Stages, int DryOut, int WeedInterval)[] Crops =
        {
            ("pechay",   "Pechay",   new[] {    20,    45,    70 },    60,    40),
            ("tomato",   "Tomato",   new[] {  7200, 10800, 10800 }, 14400, 28800),
            ("okra",     "Okra",     new[] { 10800, 14400, 18000 }, 14400, 28800),
            ("eggplant", "Eggplant", new[] { 14400, 18000, 25200 }, 14400, 28800),
        };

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
        private static readonly Color Panel = new Color(0.99f, 0.96f, 0.88f, 0.95f);
        private static readonly Color Ink = new Color(0.22f, 0.28f, 0.20f);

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

            // Open the empty scene before creating anything: the prefab is built
            // from a temporary GameObject, and that must not be born into - and
            // dirty - the scene the user happens to have open.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // The crop assets are written to Resources/ here; nothing holds a
            // reference to them, because ResourceSystem finds them at runtime.
            CreateCrops();
            GameObject plotPrefab = CreatePlotPrefab();
            BuildScene(scene, plotPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[LGH] Garden scene built at " + ScenePath + ". Press Play and tap a plot.");
            EditorUtility.DisplayDialog(
                "Garden built",
                "Opened " + ScenePath + ".\n\nPress Play, then tap a plot:\n" +
                "empty plants a seed, thirsty gets watered, weedy gets weeded, ripe gets harvested.",
                "Nice");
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
                (string id, string display, int[] stages, int dryOut, int weedInterval) = Crops[i];
                assets.Add(CreateCrop(id, display, stages, dryOut, weedInterval, displayOrder: i));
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

        private static PlantDefinitionAsset CreateCrop(string id, string display, int[] stages,
                                                      int dryOut, int weedInterval, int displayOrder)
        {
            string assetPath = $"{ContentFolder}/Plant_{display}.asset";

            var crop = AssetDatabase.LoadAssetAtPath<PlantDefinitionAsset>(assetPath);
            bool isNew = crop == null;
            if (isNew) crop = ScriptableObject.CreateInstance<PlantDefinitionAsset>();

            crop.id = id;
            crop.displayName = display;
            crop.displayOrder = displayOrder;

            crop.stageDurationsSeconds = stages;
            crop.secondsToDryOut = dryOut;
            crop.weedSpawnIntervalSeconds = weedInterval;
            crop.maxWeedsBeforeStall = 3;

            // One sprite per stage plus one for the ripe plant: 3 stages, 4 sprites.
            crop.stageSprites = new[]
            {
                ArtPack.Load($"{id}_0_seed"),
                ArtPack.Load($"{id}_1_sprout"),
                ArtPack.Load($"{id}_2_leafy"),
                ArtPack.Load($"{id}_3_ripe")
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

            // Water meter: a dark track with a horizontally filled bar inside.
            Image meterBg = MakeImage("WaterMeter", rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -18), new Vector2(220, 26), pivotY: 1f);
            meterBg.sprite = ArtPack.Load("white");
            meterBg.color = new Color(0.20f, 0.24f, 0.28f, 0.55f);
            meterBg.raycastTarget = false;

            Image meterFill = MakeImage("Fill", meterBg.rectTransform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            meterFill.sprite = ArtPack.Load("white");
            meterFill.color = new Color(0.35f, 0.68f, 0.95f);
            meterFill.type = Image.Type.Filled;
            meterFill.fillMethod = Image.FillMethod.Horizontal;
            meterFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            meterFill.fillAmount = 1f;
            meterFill.raycastTarget = false;

            Image hint = MakeImage("Hint", rect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-14, -52), new Vector2(84, 84), pivotX: 1f, pivotY: 1f);
            hint.raycastTarget = false;
            hint.preserveAspect = true;

            TMP_Text weeds = MakeLabel("WeedCount", rect, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(14, -52), new Vector2(84, 60), 38, TextAlignmentOptions.Left);
            weeds.color = new Color(0.36f, 0.52f, 0.16f);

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
            so.FindProperty("waterFill").objectReferenceValue = meterFill;
            so.FindProperty("hintIcon").objectReferenceValue = hint;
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
            // GardenScreen needs the quiz.
            QuizAsset quiz = QuizContent.CreateOrUpdate();
            AchievementContent.CreateOrUpdate();
            SoundContent.CreateOrUpdate();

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
            bootstrapGo.AddComponent<GameManager>();

            // The garden the plots stand in. Its own canvas, behind the UI, so
            // a plot redrawing twice a second cannot drag the scenery into the
            // rebuild with it.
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
            Image hud = MakeImage("HUD", canvasRect, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0, -20), new Vector2(-40, 140), pivotY: 1f, stretchHorizontally: true);
            hud.sprite = ArtPack.Load("white");
            hud.color = Panel;
            hud.raycastTarget = false;

            // Narrowed from 520 to make room for the mute button below. "My
            // Garden" at 46 px is about 230 px wide, so 340 is still generous.
            TMP_Text title = MakeLabel("Title", hud.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(28, 0), new Vector2(340, 110), 46, TextAlignmentOptions.Left);
            title.text = "My Garden";
            title.color = Ink;

            // The HUD is 1040 wide at the 1080x1920 reference. The title now
            // runs to x 368 and the points column starts at x 650, so a 96 px
            // disc centred on x 440 sits at 392..488 with room either side.
            //
            // The scaler blends width and height (matchWidthOrHeight 0.5), so a
            // tall phone shrinks the HUD and slides the right-anchored points
            // column left: on 1080x2400 it lands at 536, still 48 px clear of
            // the disc. That margin is why the title lost 180 px rather than
            // 120. Move any of the three and redo this arithmetic rather than
            // eyeballing it.
            BuildMuteButton(hud.rectTransform);

            TMP_Text points = MakeLabel("Points", hud.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-300, 0), new Vector2(180, 110), 46, TextAlignmentOptions.Right);
            points.text = "0";
            points.color = Ink;

            TMP_Text pointsCaption = MakeLabel("PointsCaption", points.rectTransform, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0, -6), new Vector2(180, 34), 24, TextAlignmentOptions.Right);
            pointsCaption.text = "points";
            pointsCaption.color = new Color(Ink.r, Ink.g, Ink.b, 0.6f);

            TMP_Text coins = MakeLabel("Coins", hud.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-103, 0), new Vector2(150, 110), 46, TextAlignmentOptions.Right);
            coins.text = "0";
            coins.color = new Color(0.72f, 0.55f, 0.10f);

            TMP_Text coinsCaption = MakeLabel("CoinsCaption", coins.rectTransform, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0, -6), new Vector2(150, 34), 24, TextAlignmentOptions.Right);
            coinsCaption.text = "coins";
            coinsCaption.color = new Color(Ink.r, Ink.g, Ink.b, 0.6f);

            // Vertical layout on a 1080x1920 canvas, measured from the centre:
            //   HUD        top-anchored, 140 tall      ->  +800 .. +940
            //   SeedPicker centred at +560, 180 cells  ->  +470 .. +650
            //   GardenGrid centred at  +60, 720 tall   ->  -300 .. +420
            //   Learn      bottom-anchored at 250      ->  -770 .. -650
            //   Message    bottom-anchored at 160      ->  around -800
            // The 50 px between the picker and the grid is the tightest gap; if
            // any of these move, redo the arithmetic rather than eyeballing it.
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
            gridRect.anchoredPosition = new Vector2(0, 60);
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

            TMP_Text message = MakeLabel("Message", canvasRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 120), new Vector2(900, 80), 38, TextAlignmentOptions.Center);
            message.text = "";
            message.color = Ink;

            // The Learn button sits between the garden and the message line, so
            // the lesson is one tap from the plots rather than behind a menu.
            Button learnButton = MakeButton("LearnButton", canvasRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 380), new Vector2(560, 120), "button_green", "Learn & Play", 44);

            // "Badges" sits beside Learn & Play, both within thumb reach at the
            // bottom of a tablet held in two hands.
            Button badgesButton = MakeButton("BadgesButton", canvasRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 250), new Vector2(560, 110), "button_orange", "My Badges", 40);


            // Drops and coins are built after the garden and its buttons so
            // they fly over them, and before the panels so an open panel still
            // covers them.
            FeedbackLayer feedbackLayer = BuildFeedbackLayer(canvasRect, points, coins);

            // Panels are built last so they are the final siblings and draw over
            // the garden. Their backdrops also eat taps, or a child would hit a
            // plot through an open panel. The toast comes after both panels so a
            // badge earned inside the quiz is still visible.
            QuizScreen quizScreen = BuildQuizPanel(canvasRect);
            AchievementsScreen achievementsScreen = BuildBadgesPanel(canvasRect);
            AchievementToast achievementToast = BuildToast(canvasRect);

            var screen = canvasGo.AddComponent<GardenScreen>();
            var screenSo = new SerializedObject(screen);
            screenSo.FindProperty("seedPicker").objectReferenceValue = seedPicker;
            screenSo.FindProperty("plotManager").objectReferenceValue = plotManager;
            screenSo.FindProperty("pointsLabel").objectReferenceValue = points;
            screenSo.FindProperty("coinsLabel").objectReferenceValue = coins;
            screenSo.FindProperty("messageLabel").objectReferenceValue = message;
            screenSo.FindProperty("learnButton").objectReferenceValue = learnButton;
            screenSo.FindProperty("quizScreen").objectReferenceValue = quizScreen;
            screenSo.FindProperty("quiz").objectReferenceValue = quiz;
            screenSo.FindProperty("badgesButton").objectReferenceValue = badgesButton;
            screenSo.FindProperty("achievementsScreen").objectReferenceValue = achievementsScreen;
            screenSo.FindProperty("achievementToast").objectReferenceValue = achievementToast;
            screenSo.FindProperty("feedbackLayer").objectReferenceValue = feedbackLayer;
            screenSo.FindProperty("butterfly").objectReferenceValue = butterfly;

            screenSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            AddSceneToBuildSettings(ScenePath);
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
                Vector2.zero, new Vector2(960, 1420));
            card.sprite = ArtPack.Load("panel_cream");
            card.type = Image.Type.Sliced;

            RectTransform cardRect = card.rectTransform;

            TMP_Text title = MakeLabel("Title", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -70), new Vector2(720, 80), 52, TextAlignmentOptions.Center);
            title.text = "My Badges";
            title.color = Ink;

            TMP_Text summary = MakeLabel("Summary", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -140), new Vector2(720, 50), 30, TextAlignmentOptions.Center);
            summary.color = new Color(Ink.r, Ink.g, Ink.b, 0.65f);

            Button close = MakeButton("CloseButton", cardRect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-52, -52), new Vector2(96, 96), "btn_close", null, 0);

            // A single column of wide rows: badge, title, and what to do. Ten
            // rows of 118 plus spacing fits inside the card below the header.
            var gridGo = new GameObject("BadgeGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            RectTransform gridRect = gridGo.GetComponent<RectTransform>();
            gridRect.SetParent(cardRect, false);
            gridRect.anchorMin = new Vector2(0.5f, 1f);
            gridRect.anchorMax = new Vector2(0.5f, 1f);
            gridRect.pivot = new Vector2(0.5f, 1f);
            gridRect.anchoredPosition = new Vector2(0, -190);
            gridRect.sizeDelta = new Vector2(860, 1180);

            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(840, 106);
            grid.spacing = new Vector2(0, 10);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 1;
            grid.childAlignment = TextAnchor.UpperCenter;

            var screen = backdrop.gameObject.AddComponent<AchievementsScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("panel").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("summaryLabel").objectReferenceValue = summary;
            so.FindProperty("grid").objectReferenceValue = gridRect;
            so.FindProperty("cellSprite").objectReferenceValue = ArtPack.Load("button_cream");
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

            Image banner = MakeImage("Banner", rootRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, 260), new Vector2(860, 190), pivotY: 1f);
            banner.sprite = ArtPack.Load("panel_wood");
            banner.type = Image.Type.Sliced;
            banner.raycastTarget = false;

            Image icon = MakeImage("Badge", banner.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(40, 0), new Vector2(110, 110), pivotX: 0f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            TMP_Text title = MakeLabel("Title", banner.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(80, 26), new Vector2(-200, 52), 40, TextAlignmentOptions.Left);
            title.color = new Color(0.99f, 0.96f, 0.88f);

            TMP_Text description = MakeLabel("Description", banner.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(80, -26), new Vector2(-200, 46), 28, TextAlignmentOptions.Left);
            description.color = new Color(0.99f, 0.96f, 0.88f, 0.8f);

            var toast = rootGo.AddComponent<AchievementToast>();
            var so = new SerializedObject(toast);
            so.FindProperty("banner").objectReferenceValue = banner.rectTransform;
            so.FindProperty("badgeIcon").objectReferenceValue = icon;
            so.FindProperty("titleLabel").objectReferenceValue = title;
            so.FindProperty("descriptionLabel").objectReferenceValue = description;
            FillBadgeSprites(so.FindProperty("badgeSprites"));
            so.ApplyModifiedPropertiesWithoutUndo();

            return toast;
        }

        /// <summary>
        /// Indexed by AchievementDefinition.BadgeStyle. Keep this order in step
        /// with the constants in AchievementContent.
        /// </summary>
        private static void FillBadgeSprites(SerializedProperty property)
        {
            string[] names = { "reward_star", "reward_badge", "reward_heart", "reward_coin" };

            property.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = ArtPack.Load(names[i]);
            }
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
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.anchoredPosition = new Vector2(0, 560);
            rootRect.sizeDelta = new Vector2(1000, 220);

            TMP_Text caption = MakeLabel("Caption", rootRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, 10), new Vector2(600, 44), 30, TextAlignmentOptions.Center);
            caption.text = "Choose a seed";
            caption.color = new Color(0.16f, 0.24f, 0.18f);

            var rowGo = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            RectTransform rowRect = rowGo.GetComponent<RectTransform>();
            rowRect.SetParent(rootRect, false);
            rowRect.anchorMin = new Vector2(0.5f, 0.5f);
            rowRect.anchorMax = new Vector2(0.5f, 0.5f);
            rowRect.pivot = new Vector2(0.5f, 0.5f);
            rowRect.anchoredPosition = new Vector2(0, -20);
            rowRect.sizeDelta = new Vector2(1000, 180);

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

            Image card = MakeImage("Card", backdrop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(940, 1360));
            card.sprite = ArtPack.Load("panel_cream");
            card.type = Image.Type.Sliced;

            RectTransform cardRect = card.rectTransform;

            TMP_Text title = MakeLabel("Title", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -70), new Vector2(720, 80), 52, TextAlignmentOptions.Center);
            title.color = Ink;

            TMP_Text progress = MakeLabel("Progress", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -140), new Vector2(720, 50), 32, TextAlignmentOptions.Center);
            progress.color = new Color(Ink.r, Ink.g, Ink.b, 0.65f);

            // Lesson text, question prompts and the results message all share
            // this label, so it must wrap.
            TMP_Text body = MakeLabel("Body", cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -370), new Vector2(800, 380), 40, TextAlignmentOptions.Top, wrap: true);
            body.color = Ink;

            Button close = MakeButton("CloseButton", cardRect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-52, -52), new Vector2(96, 96), "btn_close", null, 0);

            var choiceButtons = new List<Button>();
            var choiceLabels = new List<TMP_Text>();
            string[] choiceSprites = { "button_blue", "button_orange", "button_green" };

            for (int i = 0; i < 3; i++)
            {
                Button choice = MakeButton($"Choice_{i}", cardRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0, 40 - i * 150), new Vector2(800, 130), choiceSprites[i], "Choice", 38, wrap: true);
                choiceButtons.Add(choice);
                choiceLabels.Add(choice.GetComponentInChildren<TMP_Text>());
            }

            Image mark = MakeImage("FeedbackMark", cardRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 400), new Vector2(110, 110));
            mark.preserveAspect = true;
            mark.raycastTarget = false;

            TMP_Text explanation = MakeLabel("Explanation", cardRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 250), new Vector2(800, 190), 32, TextAlignmentOptions.Top, wrap: true);
            explanation.color = new Color(Ink.r, Ink.g, Ink.b, 0.85f);

            var stars = new List<Image>();
            for (int i = 0; i < 3; i++)
            {
                Image star = MakeImage($"Star_{i}", cardRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2((i - 1) * 150, -80), new Vector2(130, 130));
                star.preserveAspect = true;
                star.raycastTarget = false;
                stars.Add(star);
            }

            Button next = MakeButton("NextButton", cardRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 110), new Vector2(560, 130), "button_green", "Next", 44);

            var quizScreen = backdrop.gameObject.AddComponent<QuizScreen>();
            var so = new SerializedObject(quizScreen);
            so.FindProperty("panel").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("closeButton").objectReferenceValue = close;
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

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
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
