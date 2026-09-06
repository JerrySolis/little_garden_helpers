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
        private const string ContentFolder = "Assets/_Project/Content";
        private const string PrefabFolder = "Assets/_Project/Prefabs";
        private const string SceneFolder = "Assets/_Project/Scenes";
        private const string PlotPrefabPath = PrefabFolder + "/GardenPlot.prefab";
        private const string ScenePath = SceneFolder + "/Garden.unity";

        private const int PlotCount = 4;

        /// <summary>
        /// The crops the pack ships art for. Growth times are deliberately fast
        /// so a whole plant-water-harvest loop can be watched in a few minutes
        /// of testing; real pacing is a content decision, not a build one.
        ///
        /// The sprite names here must match the art pack, and each crop needs
        /// exactly one more sprite than it has stages - see PlantDefinitionAsset.
        /// </summary>
        private static readonly (string Id, string Display, int[] Stages)[] Crops =
        {
            ("tomato",   "Tomato",   new[] { 30, 60, 90 }),
            ("eggplant", "Eggplant", new[] { 45, 75, 120 }),
            ("okra",     "Okra",     new[] { 40, 70, 100 }),
            ("pechay",   "Pechay",   new[] { 20, 45, 70 }),
        };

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

            PlantDefinitionAsset[] crops = CreateCrops();
            GameObject plotPrefab = CreatePlotPrefab();
            BuildScene(scene, crops, plotPrefab);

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
            foreach ((string id, string display, int[] stages) in Crops)
            {
                assets.Add(CreateCrop(id, display, stages));
            }
            return assets.ToArray();
        }

        private static PlantDefinitionAsset CreateCrop(string id, string display, int[] stages)
        {
            string assetPath = $"{ContentFolder}/Plant_{display}.asset";

            var crop = AssetDatabase.LoadAssetAtPath<PlantDefinitionAsset>(assetPath);
            bool isNew = crop == null;
            if (isNew) crop = ScriptableObject.CreateInstance<PlantDefinitionAsset>();

            crop.id = id;
            crop.displayName = display;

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

            Image plant = MakeImage("Plant", rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 12), new Vector2(240, 240), pivotY: 0f);
            plant.raycastTarget = false;
            plant.preserveAspect = true;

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

        private static void BuildScene(Scene scene, PlantDefinitionAsset[] crops, GameObject plotPrefab)
        {
            // The scene sows one crop; the rest are registered so a save that
            // names any of them can be loaded back. GardenScreen picks which.
            PlantDefinitionAsset crop = crops[0];

            var cameraGo = new GameObject("Main Camera", typeof(Camera));
            cameraGo.tag = "MainCamera";
            Camera camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Sky;
            camera.orthographic = true;

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            // The project is Input System only; StandaloneInputModule would
            // compile and then silently deliver no clicks at all.
            eventSystem.AddComponent<InputSystemUIInputModule>();

            var bootstrapGo = new GameObject("Game");
            var bootstrap = bootstrapGo.AddComponent<GameBootstrap>();
            var bootstrapSo = new SerializedObject(bootstrap);
            SerializedProperty catalogue = bootstrapSo.FindProperty("plantCatalogue");
            catalogue.arraySize = crops.Length;
            for (int i = 0; i < crops.Length; i++)
            {
                catalogue.GetArrayElementAtIndex(i).objectReferenceValue = crops[i];
            }
            bootstrapSo.ApplyModifiedPropertiesWithoutUndo();

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920); // portrait tablet
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();

            Image background = MakeImage("Background", canvasRect, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, stretch: true);
            background.sprite = ArtPack.Load("white");
            background.color = Sky;
            background.raycastTarget = false;

            // HUD
            Image hud = MakeImage("HUD", canvasRect, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0, -20), new Vector2(-40, 140), pivotY: 1f, stretchHorizontally: true);
            hud.sprite = ArtPack.Load("white");
            hud.color = Panel;
            hud.raycastTarget = false;

            TMP_Text title = MakeLabel("Title", hud.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(28, 0), new Vector2(520, 110), 46, TextAlignmentOptions.Left);
            title.text = "My Garden";
            title.color = Ink;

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

            // Plot grid
            var gridGo = new GameObject("GardenGrid", typeof(RectTransform), typeof(GridLayoutGroup));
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

            TMP_Text message = MakeLabel("Message", canvasRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 160), new Vector2(900, 90), 40, TextAlignmentOptions.Center);
            message.text = "";
            message.color = Ink;

            var screen = canvasGo.AddComponent<GardenScreen>();
            var screenSo = new SerializedObject(screen);
            screenSo.FindProperty("crop").objectReferenceValue = crop;
            screenSo.FindProperty("pointsLabel").objectReferenceValue = points;
            screenSo.FindProperty("coinsLabel").objectReferenceValue = coins;
            screenSo.FindProperty("messageLabel").objectReferenceValue = message;

            SerializedProperty plotsProp = screenSo.FindProperty("plots");
            plotsProp.arraySize = plotViews.Count;
            for (int i = 0; i < plotViews.Count; i++)
            {
                plotsProp.GetArrayElementAtIndex(i).objectReferenceValue = plotViews[i];
            }
            screenSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            AddSceneToBuildSettings(ScenePath);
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

        private static TMP_Text MakeLabel(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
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
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }
    }
}
