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
        /// The crops the pack ships art for. Growth times are deliberately fast
        /// so a whole plant-water-harvest loop can be watched in a few minutes
        /// of testing; real pacing is a content decision, not a build one.
        ///
        /// The sprite names here must match the art pack, and each crop needs
        /// exactly one more sprite than it has stages - see PlantDefinitionAsset.
        /// </summary>
        /// The order of this array is the order the seed packets appear in,
        /// written into each asset as displayOrder. Tomato is first because it
        /// is the fast crop: a fresh profile opens on it, so a full
        /// plant-water-harvest loop can be demonstrated in a couple of minutes.
        private static readonly (string Id, string Display, int[] Stages)[] Crops =
        {
            ("tomato",   "Tomato",   new[] { 30, 60, 90 }),
            ("eggplant", "Eggplant", new[] { 45, 75, 120 }),
            ("okra",     "Okra",     new[] { 40, 70, 100 }),
            ("pechay",   "Pechay",   new[] { 20, 45, 70 }),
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

        // The art pack's own ink, #3A3226 - the colour every sprite in the pack
        // is outlined in. The scene used to carry a second, lighter ink
        // (#384733), which put text a shade off every outline beside it and
        // measured 3.98:1 on button_green and 3.81:1 on button_blue - both
        // under WCAG AA. This value lifts every text pair by about 1.3x:
        // 5.09:1 on green, 4.87:1 on blue, 11.72:1 on panel_cream.
        //
        // Two runtime views hold the same colour for labels they build
        // themselves - SeedPicker and AchievementsScreen. Change all three
        // together or the scene grows a second ink again. See docs/UI.md §1.
        private static readonly Color Ink = new Color(0.227f, 0.196f, 0.149f);

        // Text that is present but secondary: a progress line, a badge summary.
        // 0.80 measures 6.40:1 on cream and passes AA; the 0.45-0.65 alphas
        // this replaced measured 2.27:1 and 3.58:1 and did not.
        private static readonly Color MutedInk = new Color(0.227f, 0.196f, 0.149f, 0.80f);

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
                (string id, string display, int[] stages) = Crops[i];
                assets.Add(CreateCrop(id, display, stages, displayOrder: i));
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

        private static PlantDefinitionAsset CreateCrop(string id, string display, int[] stages, int displayOrder)
        {
            string assetPath = $"{ContentFolder}/Plant_{display}.asset";

            var crop = AssetDatabase.LoadAssetAtPath<PlantDefinitionAsset>(assetPath);
            bool isNew = crop == null;
            if (isNew) crop = ScriptableObject.CreateInstance<PlantDefinitionAsset>();

            crop.id = id;
            crop.displayName = display;
            crop.displayOrder = displayOrder;

            crop.stageDurationsSeconds = stages;
            crop.secondsToDryOut = 300;
            crop.weedSpawnIntervalSeconds = 120;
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
            //     coins number  24..116   (92 wide)   anchoredPosition.x = -70
            //                    8
            //     coin icon    124..188   (64)                            -156
            //     chip gap      16
            //     points number 204..320  (116)                           -262
            //                    8
            //     star icon    328..392   (64)                            -360
            //
            // The leftmost pixel of the group is therefore always 392 from the
            // HUD's right edge, and that single number is what has to clear the
            // mute disc. The scaler blends width and height
            // (matchWidthOrHeight 0.5), so a tall phone narrows the HUD and
            // slides the group left:
            //
            //     reference   1080x1920   HUD 1040     clearance 160
            //     tall phone  1080x2400   HUD  926     clearance  46
            //     tablet       800x1280   HUD 1098.4   clearance 218
            //
            // The tall phone is the binding case. Move any of these and redo
            // the arithmetic rather than eyeballing it.
            BuildMuteButton(hud.rectTransform);

            // The two 24 px caption words are gone. A six-year-old reads the
            // star and the coin instantly and "points" slowly, and these are
            // the same two sprites FeedbackLayer flies into these counters - so
            // a coin from a harvested plot lands beside a coin.
            Image pointsIcon = MakeImage("PointsIcon", hud.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-360, 0), new Vector2(64, 64));
            pointsIcon.sprite = ArtPack.Load("reward_star");
            pointsIcon.preserveAspect = true;
            pointsIcon.raycastTarget = false;

            // 116 wide holds four digits at TMP 48; a number that outgrows it
            // grows leftward into its own icon rather than off the panel.
            TMP_Text points = MakeLabel("Points", hud.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-262, 0), new Vector2(116, 110), 48, TextAlignmentOptions.Right);
            points.text = "0";
            points.color = Ink;

            Image coinsIcon = MakeImage("CoinsIcon", hud.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-156, 0), new Vector2(64, 64));
            coinsIcon.sprite = ArtPack.Load("reward_coin");
            coinsIcon.preserveAspect = true;
            coinsIcon.raycastTarget = false;

            // Ink, not gold. Gold on the cream HUD measured 2.83:1, under AA
            // even for large text; the coin identity belongs to the icon, which
            // is where colour can carry meaning without carrying the reading.
            TMP_Text coins = MakeLabel("Coins", hud.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-70, 0), new Vector2(92, 110), 48, TextAlignmentOptions.Right);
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
            //   LearnButton  bottom, (0,446)  (560,140)  ->  -584 .. -444
            //   BadgesButton bottom, (0,278)  (560,132)  ->  -748 .. -616
            //   MessagePanel bottom, (0,110)  (760,140)  ->  -920 .. -780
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

            // "My Badges" sits below Learn and Play, both within thumb reach at
            // the bottom of a tablet held in two hands.
            Button badgesButton = MakeButton("BadgesButton", canvasRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 278), new Vector2(560, 132), "button_orange", "My Badges", 48);
            AddButtonGlyph(badgesButton, "reward_badge", new Vector2(148, 14), new Vector2(-32, -14));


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
            screenSo.FindProperty("messagePanel").objectReferenceValue = messagePanel.gameObject;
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

            // A single column of wide rows: badge, title, and what to do. Ten
            // rows of 120 plus nine 10-unit gaps is 1290, inside a 1300 grid.
            // There is no ScrollRect, so an eleventh badge would be invisible -
            // that is a backlog item before it is a catalogue edit.
            var gridGo = new GameObject("BadgeGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            RectTransform gridRect = gridGo.GetComponent<RectTransform>();
            gridRect.SetParent(cardRect, false);
            gridRect.anchorMin = new Vector2(0.5f, 1f);
            gridRect.anchorMax = new Vector2(0.5f, 1f);
            gridRect.pivot = new Vector2(0.5f, 1f);
            gridRect.anchoredPosition = new Vector2(0, -212);
            gridRect.sizeDelta = new Vector2(880, 1300);

            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(860, 120);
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
            string[] choiceKeys = { "A", "B", "C" };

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

                TMP_Text key = MakeLabel("Key", choice.image.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(56, 0), new Vector2(64, 64), 40, TextAlignmentOptions.Center);
                key.text = choiceKeys[i];
                key.color = MutedInk;

                choiceButtons.Add(choice);
                choiceLabels.Add(choiceLabel);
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
        /// Puts an 84-unit glyph on the left of a wide button and pushes the
        /// label clear of it.
        ///
        /// Both wide buttons carry a word AND a picture: a child who cannot yet
        /// read "My Badges" can still learn that the badge shape is where the
        /// badges are. The insets are passed in because the two buttons are 140
        /// and 132 tall, so their labels are not inset by the same amount.
        /// </summary>
        private static void AddButtonGlyph(Button button, string spriteName, Vector2 labelMin, Vector2 labelMax)
        {
            Image glyph = MakeImage("Glyph", button.image.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(86, 0), new Vector2(84, 84));
            glyph.sprite = ArtPack.Load(spriteName);
            glyph.preserveAspect = true;
            glyph.raycastTarget = false;

            var label = (RectTransform)button.transform.Find("Label");
            label.offsetMin = labelMin;
            label.offsetMax = labelMax;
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
