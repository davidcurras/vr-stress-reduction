using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ArtExploration.Editor
{
    /// <summary>
    /// Constructor paramétrico y determinista de los 12 escenarios de evaluación artística (A1..D3)
    /// y la escena hub ArtEval_Menu.unity. Garantiza composición orgánica desde la perspectiva sentada
    /// (0, 1.35, 0) mirando +Z, corredor despejado hacia la esfera respiratoria (0, 1.35, 2.6),
    /// terreno esculpido, normalización métrica por bounds, materiales URP con GPU Instancing y 0 materiales rosas.
    /// </summary>
    public static class ArtEvalSceneBuilder
    {
        public const string Root = "Assets/_ArtExploration";
        public const string ScenesRoot = Root + "/Scenes";
        public const string MeshesRoot = Root + "/GeneratedMeshes";
        public const string MaterialsRoot = Root + "/Materials";
        public const string SharedColorsRoot = MaterialsRoot + "/SharedColors";
        public const string SkyRoot = MaterialsRoot + "/Skyboxes";
        public const string ImportedRoot = Root + "/ImportedAssets";
        public const string CatalogAssetPath = Root + "/ArtEvalScenarioCatalog.asset";

        private enum PackKind
        {
            GenericColorLit,
            KayKit,
            MistyTreeSummer,
            MistyTreeAutumn,
            MistyBush,
            Riclmbr,
            DonutBoy,
            MegaKit,
            UltimateStylized
        }

        private class TerrainProfile
        {
            public float size = 150f;
            public int resolution = 72;
            public float clearingRadius = 6.8f;
            public float rollingAmp = 2.6f;
            public float hillBowlAmp = 5.5f;
            public float hillStartRadius = 22f;
            public float slopeZ = 0f;
            public float seedOffset = 0f;
            public Color baseColor;
            public Color patchColor;
            public Color clearingColor;
            public Color slopeColor;
            public float noiseScale = 0.085f;
        }

        private class LightingProfile
        {
            public string skyMaterialPath;
            public Vector3 sunEuler;
            public Color sunColor;
            public float sunIntensity;
            public float shadowStrength = 0.58f;
            public Color ambientSky;
            public Color ambientEquator;
            public Color ambientGround;
            public bool useFog = true;
            public Color fogColor;
            public float fogDensity = 0.010f;
            public bool useSkyboxAmbient = false;
        }

        private class PropPoolItem
        {
            public string assetPath;
            public PackKind pack;
            public float targetHeightMin;
            public float targetHeightMax;
            public float sinkMeters;
            public bool castShadows = true;
            public bool forceLod1ForVR = false;
        }

        private static readonly Dictionary<string, Material> ColorMatCache = new Dictionary<string, Material>();

        public static void BuildPilotScenesBatch()
        {
            ArtEvalAssetSetup.ConfigureAllImporters();
            ArtEvalAssetSetup.BuildSharedMaterials();
            EnsureDirs();
            ColorMatCache.Clear();

            BuildScenario("A1");
            BuildScenario("B1");
            BuildScenario("C1");
            BuildScenario("D1");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArtEvalSceneBuilder] 4 variantes piloto (A1, B1, C1, D1) construidas correctamente.");
        }

        public static void BuildAll12ScenesBatch()
        {
            ArtEvalAssetSetup.ConfigureAllImporters();
            ArtEvalAssetSetup.BuildSharedMaterials();
            EnsureDirs();
            ColorMatCache.Clear();

            string[] allCodes = { "A1", "A2", "A3", "B1", "B2", "B3", "C1", "C2", "C3", "D1", "D2", "D3" };
            foreach (string code in allCodes)
            {
                BuildScenario(code);
            }

            ArtEvalScenarioCatalog catalog = BuildOrUpdateCatalog();
            BuildMenuScene(catalog);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArtEvalSceneBuilder] Los 12 escenarios (A1..D3), catálogo y ArtEval_Menu construidos correctamente.");
        }

        public static ArtEvalScenarioCatalog BuildOrUpdateCatalog()
        {
            ArtEvalScenarioCatalog catalog = AssetDatabase.LoadAssetAtPath<ArtEvalScenarioCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ArtEvalScenarioCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            catalog.breathingOrbMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_BreathingOrb.mat");
            catalog.ambientForestClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ImportedRoot + "/Audio/570492__nox_sound__ambiance_natural_forest_birds_wind_loop_stereo.wav");
            catalog.spatialBirdsClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ImportedRoot + "/Audio/723913__magnesus__forest-birds-ambient-seamless-loop.wav");

            catalog.scenarios = new List<ArtEvalScenarioInfo>
            {
                MakeInfo("A1", "A", "A. Low-poly geométrico", "Claro de bosque luminoso", "KayKit CC0 · 1 atlas compartido · mañana despejada"),
                MakeInfo("A2", "A", "A. Low-poly geométrico", "Bosque entre colinas y vegetación", "Quaternius Ultimate Nature + Kenney + Misty LODs"),
                MakeInfo("A3", "A", "A. Low-poly geométrico", "Jardín natural minimalista", "Toolbench LOD0/1 + senderos Kenney · amanecer pastel"),

                MakeInfo("B1", "B", "B. Hand-painted", "Bosque templado de mañana", "Riclmbr 3 atlas hand-painted · luz matinal cálida"),
                MakeInfo("B2", "B", "B. Hand-painted", "Claro con iluminación difusa", "DonutBoy consolidado + Riclmbr · cielo suave sin deslumbre"),
                MakeInfo("B3", "B", "B. Hand-painted", "Bosque cálido con profundidad atmosférica", "Riclmbr + DonutBoy Ginkgo + Misty Otoño · hora dorada"),

                MakeInfo("C1", "C", "C. Estilizado pictórico", "Bosque frondoso pictórico", "Quaternius Stylized MegaKit · copa densa y helechos"),
                MakeInfo("C2", "C", "C. Estilizado pictórico", "Claro natural cálido abundante", "MegaKit + Ultimate Stylized · flores y luz dorada"),
                MakeInfo("C3", "C", "C. Estilizado pictórico", "Paisaje estilizado suave y profundo", "Ultimate Stylized · abedules, colinas y neblina pastel"),

                MakeInfo("D1", "D", "D. Híbrido semirrealista", "Mossy Forest (HDRI)", "Poly Haven Mossy Forest + MegaKit + Misty LODs"),
                MakeInfo("D2", "D", "D. Híbrido semirrealista", "Nature Reserve Forest (HDRI)", "Poly Haven Nature Reserve + claro y sendero de piedra"),
                MakeInfo("D3", "D", "D. Híbrido semirrealista", "Forest Slope (HDRI)", "Poly Haven Forest Slope + ladera de pinos y musgo"),
            };

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static ArtEvalScenarioInfo MakeInfo(string code, string family, string familyName, string displayName, string summary)
        {
            string thumbPath = $"{Root}/Thumbnails/{code}.png";
            Sprite thumb = AssetDatabase.LoadAssetAtPath<Sprite>(thumbPath);
            return new ArtEvalScenarioInfo
            {
                code = code,
                family = family,
                familyName = familyName,
                displayName = displayName,
                sceneName = $"ArtEval_{code}",
                summary = summary,
                thumbnail = thumb
            };
        }

        public static void BuildMenuScene(ArtEvalScenarioCatalog catalog)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(SkyRoot + "/Sky_Soft_DawnPastel.mat");
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.24f, 0.30f, 0.34f);

            var appGo = new GameObject("_ArtEvalApp");
            var controller = appGo.AddComponent<ArtEvalAppController>();
            controller.SetCatalogForEditor(catalog);
            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(scene);

            string scenePath = $"{ScenesRoot}/ArtEval_Menu.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        public static void RebuildMenuOnlyBatch()
        {
            ArtEvalScenarioCatalog catalog = BuildOrUpdateCatalog();
            BuildMenuScene(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ArtEvalSceneBuilder] ArtEval_Menu reconstruido con {catalog.scenarios.Count} escenarios.");
        }

        public static void BuildScenario(string code)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var envRoot = new GameObject($"Environment_{code}").transform;

            switch (code)
            {
                case "A1": BuildA1(envRoot); break;
                case "A2": BuildA2(envRoot); break;
                case "A3": BuildA3(envRoot); break;
                case "B1": BuildB1(envRoot); break;
                case "B2": BuildB2(envRoot); break;
                case "B3": BuildB3(envRoot); break;
                case "C1": BuildC1(envRoot); break;
                case "C2": BuildC2(envRoot); break;
                case "C3": BuildC3(envRoot); break;
                case "D1": BuildD1(envRoot); break;
                case "D2": BuildD2(envRoot); break;
                case "D3": BuildD3(envRoot); break;
                default: throw new ArgumentException("Unknown scenario code: " + code);
            }

            // Marcar geometría estática para batching estático y oclusión en Unity/WebGL
            MarkEnvironmentStatic(envRoot.gameObject);

            string scenePath = $"{ScenesRoot}/ArtEval_{code}.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[ArtEvalSceneBuilder] Escenario {code} guardado en {scenePath}");
        }

        // =========================================================================
        // FAMILIA A: LOW-POLY GEOMÉTRICO
        // =========================================================================

        private static void BuildA1(Transform root)
        {
            // A1: Claro de bosque luminoso (KayKit CC0, 1 único atlas)
            var terrain = new TerrainProfile
            {
                clearingRadius = 7.4f, rollingAmp = 2.0f, hillBowlAmp = 4.2f, hillStartRadius = 26f, seedOffset = 11f,
                baseColor = Hex("#4E7D3C"), patchColor = Hex("#39612C"), clearingColor = Hex("#6C924B"), slopeColor = Hex("#5D6B4B"),
                noiseScale = 0.08f
            };
            var light = new LightingProfile
            {
                skyMaterialPath = SkyRoot + "/Sky_Soft_DayClear.mat",
                sunEuler = new Vector3(40f, 38f, 0f), sunColor = Hex("#FFF4DB"), sunIntensity = 1.25f, shadowStrength = 0.55f,
                ambientSky = Hex("#9AC4E6"), ambientEquator = Hex("#B8D4B8"), ambientGround = Hex("#4B5B3B"),
                fogColor = Hex("#BED8E8"), fogDensity = 0.0082f
            };
            SetupLightingAndTerrain(root, "A1", terrain, light);

            string kk = ImportedRoot + "/KayKit/";
            var trees = Items(PackKind.KayKit, 6.2f, 10.2f, 0.14f,
                kk + "Tree_1_A_Color1.fbx", kk + "Tree_1_B_Color1.fbx", kk + "Tree_2_A_Color1.fbx", kk + "Tree_2_B_Color1.fbx",
                kk + "Tree_3_A_Color1.fbx", kk + "Tree_3_B_Color1.fbx", kk + "Tree_4_A_Color1.fbx", kk + "Tree_4_B_Color1.fbx");
            var outerTrees = Items(PackKind.KayKit, 8.0f, 12.5f, 0.16f,
                kk + "Tree_1_C_Color1.fbx", kk + "Tree_2_C_Color1.fbx", kk + "Tree_3_C_Color1.fbx", kk + "Tree_4_C_Color1.fbx");
            var bushes = Items(PackKind.KayKit, 0.85f, 1.55f, 0.08f,
                kk + "Bush_1_A_Color1.fbx", kk + "Bush_1_B_Color1.fbx", kk + "Bush_2_A_Color1.fbx", kk + "Bush_3_A_Color1.fbx", kk + "Bush_4_A_Color1.fbx");
            var grass = Items(PackKind.KayKit, 0.30f, 0.55f, 0.03f, false,
                kk + "Grass_1_A_Color1.fbx", kk + "Grass_1_B_Color1.fbx", kk + "Grass_2_A_Color1.fbx", kk + "Grass_2_B_Color1.fbx");
            var rocks = Items(PackKind.KayKit, 0.55f, 1.45f, 0.12f,
                kk + "Rock_1_A_Color1.fbx", kk + "Rock_1_B_Color1.fbx", kk + "Rock_2_A_Color1.fbx", kk + "Rock_3_A_Color1.fbx");

            var rng = new System.Random(101);
            ComposeWoodland(root, terrain, rng, trees, outerTrees, bushes, grass, rocks,
                midTreeCount: 54, outerTreeCount: 68, bushCount: 44, grassCount: 60, rockCount: 24, clearingRadius: 7.4f);
        }

        private static void BuildA2(Transform root)
        {
            // A2: Bosque rodeado de colinas y vegetación (Quaternius Ultimate Nature + Kenney cliffs + Misty Tree_Sampler LOD)
            var terrain = new TerrainProfile
            {
                clearingRadius = 6.6f, rollingAmp = 2.6f, hillBowlAmp = 9.5f, hillStartRadius = 20f, seedOffset = 22f,
                baseColor = Hex("#456E3B"), patchColor = Hex("#2F522B"), clearingColor = Hex("#5D8247"), slopeColor = Hex("#626761"),
                noiseScale = 0.075f
            };
            var light = new LightingProfile
            {
                skyMaterialPath = SkyRoot + "/Sky_Soft_DayCumulus.mat",
                sunEuler = new Vector3(36f, -42f, 0f), sunColor = Hex("#FFF3DF"), sunIntensity = 1.20f, shadowStrength = 0.56f,
                ambientSky = Hex("#92B9DC"), ambientEquator = Hex("#B2C9BA"), ambientGround = Hex("#43523B"),
                fogColor = Hex("#B9D0DC"), fogDensity = 0.0102f
            };
            SetupLightingAndTerrain(root, "A2", terrain, light);

            string qun = ImportedRoot + "/QuaterniusUltimateNature/";
            string tb = ImportedRoot + "/ToolbenchForest/";
            string mts = ImportedRoot + "/MistyTreeSampler/";

            var trees = Items(PackKind.GenericColorLit, 6.4f, 10.6f, 0.15f,
                qun + "CommonTree_1.fbx", qun + "CommonTree_2.fbx", qun + "BirchTree_1.fbx", qun + "BirchTree_2.fbx",
                qun + "PineTree_1.fbx", qun + "PineTree_2.fbx", qun + "Willow_1.fbx");
            var outerTrees = Items(PackKind.MistyTreeSummer, 8.2f, 13.0f, 0.18f,
                mts + "Tree_Pine_M_01.fbx", mts + "Tree_Spruce_S_01.fbx", mts + "Tree_Oak_M_01.fbx", mts + "Tree_Birch_Twin_M_01.fbx");
            var bushes = Items(PackKind.GenericColorLit, 0.85f, 1.55f, 0.08f,
                qun + "Bush_1.fbx", qun + "Bush_2.fbx", qun + "BushBerries_1.fbx");
            var grass = Items(PackKind.GenericColorLit, 0.28f, 0.52f, 0.03f, false,
                tb + "grass_tuft.fbx", qun + "Flowers.fbx");
            var rocks = Items(PackKind.GenericColorLit, 0.65f, 1.85f, 0.15f,
                qun + "Rock_1.fbx", qun + "Rock_2.fbx", qun + "Rock_3.fbx", qun + "TreeStump.fbx", qun + "WoodLog.fbx");
            var hillBoulders = Items(PackKind.GenericColorLit, 2.0f, 4.2f, 0.35f,
                qun + "Rock_1.fbx", qun + "Rock_2.fbx", qun + "Rock_3.fbx", qun + "Rock_4.fbx");

            var rng = new System.Random(102);
            ComposeWoodland(root, terrain, rng, trees, outerTrees, bushes, grass, rocks,
                midTreeCount: 54, outerTreeCount: 72, bushCount: 44, grassCount: 52, rockCount: 22, clearingRadius: 6.6f);
            PlacePerimeterRing(root, terrain, rng, hillBoulders, count: 16, minR: 20f, maxR: 34f, keepCorridorClear: true);
        }

        private static void BuildA3(Transform root)
        {
            // A3: Jardín natural minimalista (Toolbench LOD0+LOD1 + Kenney piedras/senderos)
            var terrain = new TerrainProfile
            {
                clearingRadius = 8.8f, rollingAmp = 1.4f, hillBowlAmp = 3.2f, hillStartRadius = 28f, seedOffset = 33f,
                baseColor = Hex("#5D804E"), patchColor = Hex("#4B6D43"), clearingColor = Hex("#799465"), slopeColor = Hex("#767971"),
                noiseScale = 0.065f
            };
            var light = new LightingProfile
            {
                skyMaterialPath = SkyRoot + "/Sky_Soft_DawnPastel.mat",
                sunEuler = new Vector3(28f, 52f, 0f), sunColor = Hex("#FFEAD4"), sunIntensity = 1.15f, shadowStrength = 0.45f,
                ambientSky = Hex("#C6C9DF"), ambientEquator = Hex("#E0D2CE"), ambientGround = Hex("#5A6454"),
                fogColor = Hex("#D9DCE6"), fogDensity = 0.0078f
            };
            SetupLightingAndTerrain(root, "A3", terrain, light);

            string tb = ImportedRoot + "/ToolbenchForest/";
            string ken = ImportedRoot + "/Kenney/";

            var trees = Items(PackKind.GenericColorLit, 5.4f, 8.8f, 0.12f,
                tb + "birch.fbx", tb + "poplar.fbx", tb + "round_large.fbx", tb + "round_medium.fbx", tb + "pine_medium.fbx");
            var outerTrees = Items(PackKind.GenericColorLit, 7.2f, 11.2f, 0.15f,
                tb + "pine_tall.fbx", tb + "birch.fbx", tb + "round_large.fbx", tb + "poplar.fbx");
            var bushes = Items(PackKind.GenericColorLit, 0.70f, 1.25f, 0.06f,
                tb + "bush.fbx", tb + "bush_flowering.fbx", ken + "plant_bushDetailed.fbx");
            var grass = Items(PackKind.GenericColorLit, 0.24f, 0.44f, 0.02f, false,
                tb + "grass_tuft.fbx", ken + "flower_purpleA.fbx", ken + "flower_yellowA.fbx");
            var rocks = Items(PackKind.GenericColorLit, 0.45f, 1.35f, 0.10f,
                tb + "rock_mossy.fbx", tb + "rock_medium.fbx", tb + "rock_cluster.fbx", ken + "stone_largeA.fbx", ken + "stone_smallA.fbx");
            var stepStones = Items(PackKind.GenericColorLit, 0.14f, 0.22f, 0.06f, false,
                tb + "rock_small.fbx", ken + "stone_smallFlatA.fbx");

            var rng = new System.Random(103);
            ComposeWoodland(root, terrain, rng, trees, outerTrees, bushes, grass, rocks,
                midTreeCount: 38, outerTreeCount: 52, bushCount: 34, grassCount: 44, rockCount: 26, clearingRadius: 8.8f);
            PlaceZenSteppingPath(root, terrain, rng, stepStones);
        }

        // =========================================================================
        // FAMILIA B: HAND-PAINTED
        // =========================================================================

        private static void BuildB1(Transform root)
        {
            // B1: Bosque templado de mañana (Riclmbr hand-painted + Misty BushSampler LOD1/2)
            var terrain = new TerrainProfile
            {
                clearingRadius = 7.0f, rollingAmp = 2.3f, hillBowlAmp = 5.0f, hillStartRadius = 24f, seedOffset = 41f,
                baseColor = Hex("#4B7336"), patchColor = Hex("#355628"), clearingColor = Hex("#658246"), slopeColor = Hex("#5B5744"),
                noiseScale = 0.085f
            };
            var light = new LightingProfile
            {
                skyMaterialPath = SkyRoot + "/Sky_Soft_DayClear.mat",
                sunEuler = new Vector3(33f, 46f, 0f), sunColor = Hex("#FFF0D2"), sunIntensity = 1.18f, shadowStrength = 0.50f,
                ambientSky = Hex("#A4C8DE"), ambientEquator = Hex("#C6D4B6"), ambientGround = Hex("#4B5537"),
                fogColor = Hex("#C4DAC6"), fogDensity = 0.0095f
            };
            SetupLightingAndTerrain(root, "B1", terrain, light);

            string ric = ImportedRoot + "/RiclmbrTrees/";
            string kk = ImportedRoot + "/KayKit/";
            string mbs = ImportedRoot + "/MistyBushSampler/";

            var trees = Items(PackKind.Riclmbr, 6.0f, 10.0f, 0.14f,
                ric + "oak_tree.fbx", ric + "oak_tree.fbx", ric + "birch_tree.fbx", ric + "birch_tree.fbx",
                ric + "pine_tree.fbx", ric + "pine_tree.fbx", ric + "poplar_tree.fbx", ric + "apple_tree.fbx");
            var outerTrees = Items(PackKind.Riclmbr, 8.2f, 13.0f, 0.18f,
                ric + "redwood_tree.fbx", ric + "pine_tree.fbx", ric + "oak_tree.fbx", ric + "cypress_tree.fbx", ric + "birch_tree.fbx", ric + "willow_tree.fbx");
            var bushes = Items(PackKind.Riclmbr, 0.85f, 1.55f, 0.08f,
                ric + "bush.fbx", ric + "berry_bush.fbx", ric + "sapling.fbx");
            var ferns = Items(PackKind.MistyBush, 0.55f, 0.90f, 0.04f, false,
                mbs + "Fern.fbx", mbs + "Hosta.fbx");
            foreach (var f in ferns) f.forceLod1ForVR = true;
            var grass = Items(PackKind.KayKit, 0.28f, 0.48f, 0.03f, false,
                kk + "Grass_1_A_Color1.fbx", kk + "Grass_2_A_Color1.fbx");
            var rocks = Items(PackKind.Riclmbr, 0.55f, 1.15f, 0.08f,
                ric + "stump.fbx", ric + "fallen_log.fbx");
            rocks.AddRange(Items(PackKind.KayKit, 0.55f, 1.35f, 0.12f, kk + "Rock_1_A_Color1.fbx", kk + "Rock_2_A_Color1.fbx"));

            var rng = new System.Random(201);
            ComposeWoodland(root, terrain, rng, trees, outerTrees, bushes, grass, rocks,
                midTreeCount: 54, outerTreeCount: 68, bushCount: 38, grassCount: 48, rockCount: 22, clearingRadius: 7.0f);
            PlacePerimeterRing(root, terrain, rng, ferns, count: 18, minR: 4.5f, maxR: 12.5f, keepCorridorClear: true);
        }

        private static void BuildB2(Transform root)
        {
            // B2: Claro de bosque con iluminación difusa (DonutBoy consolidado + Riclmbr sotobosque)
            var terrain = new TerrainProfile
            {
                clearingRadius = 7.8f, rollingAmp = 1.9f, hillBowlAmp = 4.0f, hillStartRadius = 26f, seedOffset = 52f,
                baseColor = Hex("#4B6947"), patchColor = Hex("#395439"), clearingColor = Hex("#627B58"), slopeColor = Hex("#5B615A"),
                noiseScale = 0.078f
            };
            var light = new LightingProfile
            {
                skyMaterialPath = SkyRoot + "/Sky_Soft_OvercastGrey.mat",
                sunEuler = new Vector3(52f, 20f, 0f), sunColor = Hex("#EFF4F2"), sunIntensity = 0.85f, shadowStrength = 0.30f,
                ambientSky = Hex("#BBC8C8"), ambientEquator = Hex("#BAC4BD"), ambientGround = Hex("#4D5B4C"),
                fogColor = Hex("#C2CEC9"), fogDensity = 0.0115f
            };
            SetupLightingAndTerrain(root, "B2", terrain, light);

            string db = ImportedRoot + "/DonutBoyTrees/";
            string ric = ImportedRoot + "/RiclmbrTrees/";
            string kk = ImportedRoot + "/KayKit/";

            var trees = Items(PackKind.DonutBoy, 6.4f, 10.4f, 0.16f,
                db + "Oak_0401.fbx", db + "Oak_0405.fbx", db + "Oak_0412.fbx", db + "Oak_0420.fbx", db + "Oak_0430.fbx",
                db + "Fir_0008.fbx", db + "Fir_0010.fbx");
            var outerTrees = Items(PackKind.DonutBoy, 8.2f, 12.8f, 0.18f,
                db + "Fir_0015.fbx", db + "Spruce_0071.fbx", db + "Oak_0430.fbx", db + "Oak_0412.fbx");
            var bushes = Items(PackKind.Riclmbr, 0.80f, 1.45f, 0.08f,
                ric + "bush.fbx", ric + "berry_bush.fbx", ric + "sapling.fbx");
            var grass = Items(PackKind.KayKit, 0.28f, 0.48f, 0.03f, false,
                kk + "Grass_1_A_Color1.fbx", kk + "Grass_1_B_Color1.fbx", kk + "Grass_2_A_Color1.fbx");
            var rocks = Items(PackKind.Riclmbr, 0.55f, 1.10f, 0.08f, ric + "stump.fbx", ric + "fallen_log.fbx");
            rocks.AddRange(Items(PackKind.KayKit, 0.55f, 1.40f, 0.12f, kk + "Rock_1_B_Color1.fbx", kk + "Rock_3_A_Color1.fbx"));

            var rng = new System.Random(202);
            ComposeWoodland(root, terrain, rng, trees, outerTrees, bushes, grass, rocks,
                midTreeCount: 50, outerTreeCount: 64, bushCount: 38, grassCount: 50, rockCount: 22, clearingRadius: 7.8f);
        }

        private static void BuildB3(Transform root)
        {
            // B3: Bosque cálido con profundidad atmosférica (Riclmbr cálido + DonutBoy Ginkgo + Misty Otoño)
            var terrain = new TerrainProfile
            {
                clearingRadius = 7.0f, rollingAmp = 2.8f, hillBowlAmp = 6.8f, hillStartRadius = 22f, seedOffset = 63f,
                baseColor = Hex("#6B6435"), patchColor = Hex("#4D4928"), clearingColor = Hex("#847544"), slopeColor = Hex("#6A5840"),
                noiseScale = 0.082f
            };
            var light = new LightingProfile
            {
                skyMaterialPath = SkyRoot + "/Sky_Soft_SunsetWarm.mat",
                sunEuler = new Vector3(19f, 148f, 0f), sunColor = Hex("#FFC888"), sunIntensity = 1.28f, shadowStrength = 0.52f,
                ambientSky = Hex("#D6AE96"), ambientEquator = Hex("#E2BE96"), ambientGround = Hex("#5B4A34"),
                fogColor = Hex("#DCAE88"), fogDensity = 0.0122f
            };
            SetupLightingAndTerrain(root, "B3", terrain, light);

            string ric = ImportedRoot + "/RiclmbrTrees/";
            string db = ImportedRoot + "/DonutBoyTrees/";
            string mts = ImportedRoot + "/MistyTreeSampler/";
            string kk = ImportedRoot + "/KayKit/";

            var trees = Items(PackKind.Riclmbr, 6.2f, 10.2f, 0.15f,
                ric + "maple_tree.fbx", ric + "maple_tree.fbx", ric + "oak_tree.fbx", ric + "cherry_blossom.fbx", ric + "birch_tree.fbx");
            trees.AddRange(Items(PackKind.DonutBoy, 6.5f, 10.0f, 0.16f, db + "Ginkgo_1854.fbx", db + "Ginkgo_1855.fbx"));
            var outerTrees = Items(PackKind.MistyTreeAutumn, 8.2f, 13.2f, 0.18f,
                mts + "Tree_Oak_M_01.fbx", mts + "Tree_Birch_Twin_M_01.fbx", mts + "Tree_Pine_M_01.fbx");
            outerTrees.AddRange(Items(PackKind.Riclmbr, 8.8f, 13.8f, 0.18f, ric + "redwood_tree.fbx", ric + "cypress_tree.fbx", ric + "willow_tree.fbx"));
            var bushes = Items(PackKind.Riclmbr, 0.80f, 1.45f, 0.08f, ric + "bush.fbx", ric + "berry_bush.fbx");
            var grass = Items(PackKind.KayKit, 0.28f, 0.50f, 0.03f, false, kk + "Grass_1_A_Color1.fbx", kk + "Grass_2_B_Color1.fbx");
            var rocks = Items(PackKind.Riclmbr, 0.55f, 1.15f, 0.08f, ric + "stump.fbx", ric + "fallen_log.fbx");
            rocks.AddRange(Items(PackKind.KayKit, 0.60f, 1.40f, 0.12f, kk + "Rock_2_A_Color1.fbx", kk + "Rock_3_B_Color1.fbx"));

            var rng = new System.Random(203);
            ComposeWoodland(root, terrain, rng, trees, outerTrees, bushes, grass, rocks,
                midTreeCount: 52, outerTreeCount: 66, bushCount: 36, grassCount: 44, rockCount: 22, clearingRadius: 7.0f);
        }

        // =========================================================================
        // FAMILIA C: ESTILIZADO PICTÓRICO
        // =========================================================================

        private static void BuildC1(Transform root)
        {
            // C1: Bosque frondoso de inspiración pictórica (Quaternius Stylized MegaKit)
            var terrain = new TerrainProfile
            {
                clearingRadius = 6.8f, rollingAmp = 2.4f, hillBowlAmp = 5.4f, hillStartRadius = 23f, seedOffset = 71f,
                baseColor = Hex("#3C6B38"), patchColor = Hex("#284F2A"), clearingColor = Hex("#527C43"), slopeColor = Hex("#525B4A"),
                noiseScale = 0.09f
            };
            var light = new LightingProfile
            {
                skyMaterialPath = SkyRoot + "/Sky_Soft_DayCumulus.mat",
                sunEuler = new Vector3(38f, 35f, 0f), sunColor = Hex("#FFF4DC"), sunIntensity = 1.22f, shadowStrength = 0.54f,
                ambientSky = Hex("#92C1D6"), ambientEquator = Hex("#B2CEB6"), ambientGround = Hex("#3A4F34"),
                fogColor = Hex("#B0CEC4"), fogDensity = 0.0110f
            };
            SetupLightingAndTerrain(root, "C1", terrain, light);

            string mk = ImportedRoot + "/QuaterniusStylizedMegaKit/";
            var trees = Items(PackKind.MegaKit, 6.8f, 11.2f, 0.18f,
                mk + "CommonTree_1.fbx", mk + "CommonTree_2.fbx", mk + "CommonTree_3.fbx", mk + "CommonTree_4.fbx",
                mk + "Pine_1.fbx", mk + "Pine_2.fbx", mk + "TwistedTree_1.fbx", mk + "TwistedTree_2.fbx");
            var outerTrees = Items(PackKind.MegaKit, 9.0f, 14.0f, 0.20f,
                mk + "Pine_3.fbx", mk + "Pine_4.fbx", mk + "Pine_5.fbx", mk + "CommonTree_5.fbx", mk + "TwistedTree_3.fbx");
            var bushes = Items(PackKind.MegaKit, 0.90f, 1.60f, 0.08f,
                mk + "Bush_Common.fbx", mk + "Fern_1.fbx", mk + "Plant_1_Big.fbx", mk + "Plant_1.fbx");
            var grass = Items(PackKind.MegaKit, 0.30f, 0.55f, 0.03f, false,
                mk + "Grass_Common_Short.fbx", mk + "Grass_Common_Tall.fbx", mk + "Clover_1.fbx", mk + "Clover_2.fbx", mk + "Mushroom_Common.fbx");
            var rocks = Items(PackKind.MegaKit, 0.55f, 1.60f, 0.14f,
                mk + "Rock_Medium_1.fbx", mk + "Rock_Medium_2.fbx", mk + "Rock_Medium_3.fbx", mk + "Pebble_Round_1.fbx");
            var pathRocks = Items(PackKind.MegaKit, 0.15f, 0.24f, 0.04f, false,
                mk + "RockPath_Round_Wide.fbx", mk + "RockPath_Round_Small_1.fbx", mk + "RockPath_Round_Small_2.fbx");

            var rng = new System.Random(301);
            // Densidad equilibrada: rica silueta en horizonte sin sobrepasar presupuesto VR
            ComposeWoodland(root, terrain, rng, trees, outerTrees, bushes, grass, rocks,
                midTreeCount: 30, outerTreeCount: 40, bushCount: 34, grassCount: 46, rockCount: 18, clearingRadius: 6.8f);
            PlaceZenSteppingPath(root, terrain, rng, pathRocks);
        }

        private static void BuildC2(Transform root)
        {
            // C2: Claro natural con iluminación cálida y vegetación abundante (MegaKit + Ultimate Stylized)
            var terrain = new TerrainProfile
            {
                clearingRadius = 7.6f, rollingAmp = 2.0f, hillBowlAmp = 4.6f, hillStartRadius = 25f, seedOffset = 82f,
                baseColor = Hex("#537638"), patchColor = Hex("#3D5B2B"), clearingColor = Hex("#6D8948"), slopeColor = Hex("#615E46"),
                noiseScale = 0.085f
            };
            var light = new LightingProfile
            {
                skyMaterialPath = SkyRoot + "/Sky_Soft_SunsetWarm.mat",
                sunEuler = new Vector3(23f, 138f, 0f), sunColor = Hex("#FFD49E"), sunIntensity = 1.24f, shadowStrength = 0.48f,
                ambientSky = Hex("#D6B69C"), ambientEquator = Hex("#E5C9A4"), ambientGround = Hex("#585235"),
                fogColor = Hex("#DFC29E"), fogDensity = 0.0102f
            };
            SetupLightingAndTerrain(root, "C2", terrain, light);

            string mk = ImportedRoot + "/QuaterniusStylizedMegaKit/";
            string us = ImportedRoot + "/QuaterniusUltimateStylized/";

            var trees = Items(PackKind.MegaKit, 6.8f, 11.0f, 0.18f,
                mk + "CommonTree_1.fbx", mk + "CommonTree_3.fbx", mk + "CommonTree_5.fbx", mk + "Pine_2.fbx");
            trees.AddRange(Items(PackKind.UltimateStylized, 6.8f, 10.8f, 0.18f,
                us + "MapleTree_1.fbx", us + "MapleTree_2.fbx", us + "BirchTree_1.fbx", us + "BirchTree_2.fbx"));
            var outerTrees = Items(PackKind.MegaKit, 8.8f, 13.5f, 0.20f,
                mk + "Pine_1.fbx", mk + "Pine_4.fbx", mk + "CommonTree_2.fbx");
            outerTrees.AddRange(Items(PackKind.UltimateStylized, 8.5f, 12.8f, 0.18f, us + "MapleTree_3.fbx", us + "NormalTree_1.fbx"));
            var bushes = Items(PackKind.MegaKit, 0.85f, 1.50f, 0.08f, mk + "Bush_Common_Flowers.fbx", mk + "Bush_Common.fbx", mk + "Fern_1.fbx");
            bushes.AddRange(Items(PackKind.UltimateStylized, 0.85f, 1.45f, 0.08f, us + "Bush_Flowers.fbx", us + "Bush_Small.fbx"));
            var grass = Items(PackKind.MegaKit, 0.30f, 0.56f, 0.03f, false,
                mk + "Flower_3_Group.fbx", mk + "Flower_4_Group.fbx", mk + "Grass_Common_Short.fbx", mk + "Grass_Wispy_Short.fbx");
            grass.AddRange(Items(PackKind.UltimateStylized, 0.30f, 0.54f, 0.03f, false, us + "Flower_1_Clump.fbx", us + "Flower_2_Clump.fbx", us + "Flower_3_Clump.fbx"));
            var rocks = Items(PackKind.MegaKit, 0.55f, 1.50f, 0.14f, mk + "Rock_Medium_1.fbx", mk + "Rock_Medium_2.fbx");

            var rng = new System.Random(302);
            ComposeWoodland(root, terrain, rng, trees, outerTrees, bushes, grass, rocks,
                midTreeCount: 28, outerTreeCount: 34, bushCount: 34, grassCount: 56, rockCount: 16, clearingRadius: 7.6f);
        }

        private static void BuildC3(Transform root)
        {
            // C3: Paisaje natural estilizado con colores suaves y profundidad visual (Ultimate Stylized)
            var terrain = new TerrainProfile
            {
                clearingRadius = 8.0f, rollingAmp = 3.0f, hillBowlAmp = 7.4f, hillStartRadius = 22f, seedOffset = 93f,
                baseColor = Hex("#5A7E56"), patchColor = Hex("#456549"), clearingColor = Hex("#75926B"), slopeColor = Hex("#6C7370"),
                noiseScale = 0.07f
            };
            var light = new LightingProfile
            {
                skyMaterialPath = SkyRoot + "/Sky_Soft_DawnPastel.mat",
                sunEuler = new Vector3(25f, 58f, 0f), sunColor = Hex("#FFE8D6"), sunIntensity = 1.15f, shadowStrength = 0.42f,
                ambientSky = Hex("#C2CBE2"), ambientEquator = Hex("#DDD4D4"), ambientGround = Hex("#525E53"),
                fogColor = Hex("#CFD8E6"), fogDensity = 0.0115f
            };
            SetupLightingAndTerrain(root, "C3", terrain, light);

            string us = ImportedRoot + "/QuaterniusUltimateStylized/";
            var trees = Items(PackKind.UltimateStylized, 6.4f, 10.6f, 0.16f,
                us + "BirchTree_1.fbx", us + "BirchTree_2.fbx", us + "BirchTree_3.fbx",
                us + "NormalTree_1.fbx", us + "NormalTree_2.fbx", us + "PineTree_1.fbx", us + "PineTree_2.fbx");
            var outerTrees = Items(PackKind.UltimateStylized, 8.6f, 13.5f, 0.18f,
                us + "PineTree_3.fbx", us + "NormalTree_3.fbx", us + "BirchTree_3.fbx", us + "MapleTree_1.fbx");
            var bushes = Items(PackKind.UltimateStylized, 0.80f, 1.40f, 0.08f,
                us + "Bush.fbx", us + "Bush_Small.fbx", us + "Bush_Flowers.fbx");
            var grass = Items(PackKind.UltimateStylized, 0.28f, 0.52f, 0.03f, false,
                us + "Grass_Small.fbx", us + "Grass_Large.fbx", us + "Flower_1_Clump.fbx", us + "Flower_3_Clump.fbx");
            var rocks = Items(PackKind.UltimateStylized, 0.55f, 1.55f, 0.14f,
                us + "Rock_1.fbx", us + "Rock_2.fbx", us + "Rock_3.fbx");

            var rng = new System.Random(303);
            ComposeWoodland(root, terrain, rng, trees, outerTrees, bushes, grass, rocks,
                midTreeCount: 28, outerTreeCount: 34, bushCount: 28, grassCount: 44, rockCount: 18, clearingRadius: 8.0f);
        }

        // =========================================================================
        // FAMILIA D: HÍBRIDO SEMIRREALISTA (HDRI Poly Haven CC0 + 3D seleccionado)
        // =========================================================================

        private static void BuildD1(Transform root)
        {
            // D1: Mossy Forest (Poly Haven mossy_forest_4k.exr + MegaKit + Misty LODs)
            var terrain = new TerrainProfile
            {
                clearingRadius = 6.5f, rollingAmp = 2.0f, hillBowlAmp = 3.2f, hillStartRadius = 26f, seedOffset = 111f,
                baseColor = Hex("#354C29"), patchColor = Hex("#24381E"), clearingColor = Hex("#445932"), slopeColor = Hex("#3B4234"),
                noiseScale = 0.095f
            };
            var light = new LightingProfile
            {
                skyMaterialPath = SkyRoot + "/Sky_PH_MossyForest.mat",
                sunEuler = new Vector3(44f, 30f, 0f), sunColor = Hex("#EBF5DC"), sunIntensity = 0.92f, shadowStrength = 0.45f,
                ambientSky = Hex("#6D8564"), ambientEquator = Hex("#586B4E"), ambientGround = Hex("#2A3624"),
                fogColor = Hex("#53664A"), fogDensity = 0.0175f, useSkyboxAmbient = true
            };
            SetupLightingAndTerrain(root, "D1", terrain, light);

            string mk = ImportedRoot + "/QuaterniusStylizedMegaKit/";
            string us = ImportedRoot + "/QuaterniusUltimateStylized/";
            string mbs = ImportedRoot + "/MistyBushSampler/";

            // Evita árboles low-poly facetados junto al HDRI fotográfico para máxima coherencia semirrealista
            var trees = Items(PackKind.MegaKit, 7.2f, 12.2f, 0.20f,
                mk + "Pine_1.fbx", mk + "Pine_2.fbx", mk + "Pine_3.fbx", mk + "CommonTree_1.fbx", mk + "CommonTree_4.fbx", mk + "TwistedTree_1.fbx");
            var outerTrees = Items(PackKind.MegaKit, 9.2f, 14.5f, 0.22f,
                mk + "Pine_4.fbx", mk + "Pine_5.fbx", mk + "CommonTree_2.fbx");
            outerTrees.AddRange(Items(PackKind.UltimateStylized, 9.0f, 13.8f, 0.20f, us + "PineTree_1.fbx", us + "NormalTree_1.fbx"));
            var bushes = Items(PackKind.MegaKit, 0.80f, 1.40f, 0.08f, mk + "Fern_1.fbx", mk + "Bush_Common.fbx", mk + "Plant_1_Big.fbx");
            var mistyFerns = Items(PackKind.MistyBush, 0.65f, 1.05f, 0.05f, false, mbs + "Fern.fbx", mbs + "Hosta.fbx");
            foreach (var f in mistyFerns) f.forceLod1ForVR = true;
            var grass = Items(PackKind.MegaKit, 0.26f, 0.48f, 0.03f, false, mk + "Clover_1.fbx", mk + "Clover_2.fbx", mk + "Grass_Common_Short.fbx", mk + "Mushroom_Common.fbx");
            var rocks = Items(PackKind.MegaKit, 0.60f, 1.75f, 0.16f, mk + "Rock_Medium_1.fbx", mk + "Rock_Medium_2.fbx", mk + "Rock_Medium_3.fbx");

            var rng = new System.Random(401);
            ComposeWoodland(root, terrain, rng, trees, outerTrees, bushes, grass, rocks,
                midTreeCount: 24, outerTreeCount: 34, bushCount: 28, grassCount: 42, rockCount: 20, clearingRadius: 6.5f);
            PlacePerimeterRing(root, terrain, rng, mistyFerns, count: 22, minR: 4.2f, maxR: 13.0f, keepCorridorClear: true);
        }

        private static void BuildD2(Transform root)
        {
            // D2: Nature Reserve Forest (Poly Haven nature_reserve_forest_4k.exr)
            var terrain = new TerrainProfile
            {
                clearingRadius = 7.4f, rollingAmp = 1.8f, hillBowlAmp = 3.5f, hillStartRadius = 28f, seedOffset = 122f,
                baseColor = Hex("#4B5B32"), patchColor = Hex("#384726"), clearingColor = Hex("#636D42"), slopeColor = Hex("#52513C"),
                noiseScale = 0.085f
            };
            var light = new LightingProfile
            {
                skyMaterialPath = SkyRoot + "/Sky_PH_NatureReserve.mat",
                sunEuler = new Vector3(20f, 125f, 0f), sunColor = Hex("#FFD69B"), sunIntensity = 1.12f, shadowStrength = 0.48f,
                ambientSky = Hex("#92987C"), ambientEquator = Hex("#8A8969"), ambientGround = Hex("#3E432C"),
                fogColor = Hex("#898667"), fogDensity = 0.0155f, useSkyboxAmbient = true
            };
            SetupLightingAndTerrain(root, "D2", terrain, light);

            string mk = ImportedRoot + "/QuaterniusStylizedMegaKit/";
            string us = ImportedRoot + "/QuaterniusUltimateStylized/";

            var trees = Items(PackKind.MegaKit, 7.0f, 11.6f, 0.18f,
                mk + "CommonTree_1.fbx", mk + "CommonTree_2.fbx", mk + "CommonTree_5.fbx", mk + "Pine_2.fbx");
            trees.AddRange(Items(PackKind.UltimateStylized, 6.8f, 11.0f, 0.18f, us + "BirchTree_1.fbx", us + "BirchTree_2.fbx", us + "NormalTree_1.fbx"));
            var outerTrees = Items(PackKind.MegaKit, 9.0f, 13.8f, 0.20f, mk + "Pine_4.fbx", mk + "Pine_5.fbx", mk + "CommonTree_3.fbx");
            var bushes = Items(PackKind.MegaKit, 0.80f, 1.40f, 0.08f, mk + "Bush_Common.fbx", mk + "Bush_Common_Flowers.fbx", mk + "Fern_1.fbx");
            var grass = Items(PackKind.MegaKit, 0.28f, 0.52f, 0.03f, false,
                mk + "Grass_Common_Short.fbx", mk + "Grass_Wispy_Short.fbx", mk + "Flower_3_Group.fbx", mk + "Clover_1.fbx");
            var rocks = Items(PackKind.MegaKit, 0.50f, 1.20f, 0.14f, mk + "Rock_Medium_1.fbx", mk + "Rock_Medium_3.fbx", mk + "Pebble_Round_2.fbx");
            var pathRocks = Items(PackKind.MegaKit, 0.15f, 0.24f, 0.04f, false, mk + "RockPath_Round_Wide.fbx", mk + "RockPath_Round_Thin.fbx", mk + "RockPath_Round_Small_1.fbx");

            var rng = new System.Random(402);
            ComposeWoodland(root, terrain, rng, trees, outerTrees, bushes, grass, rocks,
                midTreeCount: 24, outerTreeCount: 34, bushCount: 28, grassCount: 46, rockCount: 18, clearingRadius: 7.4f);
            PlaceZenSteppingPath(root, terrain, rng, pathRocks);
        }

        private static void BuildD3(Transform root)
        {
            // D3: Forest Slope (Poly Haven forest_slope_4k.exr — elegido sobre river_walk_2 por coherencia con pinos, musgo y ausencia de agua estática)
            var terrain = new TerrainProfile
            {
                clearingRadius = 6.6f, rollingAmp = 2.2f, hillBowlAmp = 5.0f, hillStartRadius = 24f, slopeZ = 0.055f, seedOffset = 133f,
                baseColor = Hex("#3B5532"), patchColor = Hex("#2A4024"), clearingColor = Hex("#4F653E"), slopeColor = Hex("#4B4F43"),
                noiseScale = 0.09f
            };
            var light = new LightingProfile
            {
                skyMaterialPath = SkyRoot + "/Sky_PH_ForestSlope.mat",
                sunEuler = new Vector3(31f, 26f, 0f), sunColor = Hex("#F8EED8"), sunIntensity = 1.05f, shadowStrength = 0.50f,
                ambientSky = Hex("#859B8C"), ambientEquator = Hex("#728571"), ambientGround = Hex("#313F2C"),
                fogColor = Hex("#7E9184"), fogDensity = 0.0155f, useSkyboxAmbient = true
            };
            SetupLightingAndTerrain(root, "D3", terrain, light);

            string mk = ImportedRoot + "/QuaterniusStylizedMegaKit/";
            string us = ImportedRoot + "/QuaterniusUltimateStylized/";
            string mbs = ImportedRoot + "/MistyBushSampler/";

            var trees = Items(PackKind.MegaKit, 7.6f, 13.0f, 0.20f,
                mk + "Pine_1.fbx", mk + "Pine_2.fbx", mk + "Pine_3.fbx", mk + "Pine_4.fbx", mk + "Pine_5.fbx", mk + "CommonTree_2.fbx");
            var outerTrees = Items(PackKind.UltimateStylized, 9.5f, 14.8f, 0.22f,
                us + "PineTree_1.fbx", us + "PineTree_2.fbx", us + "PineTree_3.fbx");
            var bushes = Items(PackKind.MegaKit, 0.75f, 1.35f, 0.08f, mk + "Fern_1.fbx", mk + "Bush_Common.fbx", mk + "Plant_1.fbx");
            var mistyFerns = Items(PackKind.MistyBush, 0.60f, 0.95f, 0.05f, false, mbs + "Fern.fbx", mbs + "Hosta.fbx");
            foreach (var f in mistyFerns) f.forceLod1ForVR = true;
            var grass = Items(PackKind.MegaKit, 0.26f, 0.48f, 0.03f, false, mk + "Grass_Common_Short.fbx", mk + "Clover_2.fbx", mk + "Mushroom_Laetiporus.fbx");
            var rocks = Items(PackKind.MegaKit, 0.65f, 1.85f, 0.16f, mk + "Rock_Medium_1.fbx", mk + "Rock_Medium_2.fbx", mk + "Rock_Medium_3.fbx");

            var rng = new System.Random(403);
            ComposeWoodland(root, terrain, rng, trees, outerTrees, bushes, grass, rocks,
                midTreeCount: 26, outerTreeCount: 34, bushCount: 26, grassCount: 38, rockCount: 20, clearingRadius: 6.6f);
            PlacePerimeterRing(root, terrain, rng, mistyFerns, count: 18, minR: 4.4f, maxR: 13.0f, keepCorridorClear: true);
        }

        // =========================================================================
        // MOTOR DE COMPOSICIÓN, TERRENO, ILUMINACIÓN Y NORMALIZACIÓN DE MATERIALES
        // =========================================================================

        private static void SetupLightingAndTerrain(Transform root, string code, TerrainProfile tp, LightingProfile lp)
        {
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(lp.skyMaterialPath);
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = lp.useSkyboxAmbient ? AmbientMode.Skybox : AmbientMode.Trilight;
            RenderSettings.ambientIntensity = lp.useSkyboxAmbient ? 0.95f : 1.0f;
            RenderSettings.ambientSkyColor = lp.ambientSky;
            RenderSettings.ambientEquatorColor = lp.ambientEquator;
            RenderSettings.ambientGroundColor = lp.ambientGround;
            RenderSettings.fog = lp.useFog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = lp.fogColor;
            RenderSettings.fogDensity = lp.fogDensity;

            var sunGo = new GameObject("Directional Light");
            sunGo.transform.SetParent(root, false);
            sunGo.transform.rotation = Quaternion.Euler(lp.sunEuler);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = lp.sunColor;
            sun.intensity = lp.sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = lp.shadowStrength;
            sun.shadowBias = 0.02f;
            sun.shadowNormalBias = 0.65f;
            RenderSettings.sun = sun;

            // Terreno esculpido guardado como Mesh asset
            Mesh terrainMesh = BuildSculptedTerrainMesh(code, tp);
            Material groundMat = ArtEvalAssetSetup.CreateOrLoadMaterial($"{MaterialsRoot}/Mat_Ground_{code}.mat", Shader.Find("ArtExploration/ForestGround"));
            groundMat.SetColor("_BaseColor", tp.baseColor);
            groundMat.SetColor("_PatchColor", tp.patchColor);
            groundMat.SetColor("_ClearingColor", tp.clearingColor);
            groundMat.SetColor("_SlopeColor", tp.slopeColor);
            groundMat.SetFloat("_ClearingRadius", tp.clearingRadius);
            groundMat.SetFloat("_NoiseScale", tp.noiseScale);
            groundMat.SetFloat("_MicroScale", 1.15f);
            groundMat.SetFloat("_MicroStrength", 0.07f);
            groundMat.enableInstancing = true;
            EditorUtility.SetDirty(groundMat);

            var groundGo = new GameObject($"Terrain_{code}", typeof(MeshFilter), typeof(MeshRenderer));
            groundGo.transform.SetParent(root, false);
            groundGo.GetComponent<MeshFilter>().sharedMesh = terrainMesh;
            MeshRenderer mr = groundGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = groundMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        private static Mesh BuildSculptedTerrainMesh(string code, TerrainProfile tp)
        {
            int n = tp.resolution;
            float half = tp.size * 0.5f;
            int vertCount = (n + 1) * (n + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[n * n * 6];

            int vi = 0;
            for (int z = 0; z <= n; z++)
            {
                float tz = z / (float)n;
                float wz = Mathf.Lerp(-half, half, tz);
                for (int x = 0; x <= n; x++)
                {
                    float tx = x / (float)n;
                    float wx = Mathf.Lerp(-half, half, tx);
                    float wy = SampleTerrainHeight(wx, wz, tp);
                    verts[vi] = new Vector3(wx, wy, wz);
                    uvs[vi] = new Vector2(tx * 16f, tz * 16f);
                    vi++;
                }
            }

            int ti = 0;
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    int row0 = z * (n + 1) + x;
                    int row1 = (z + 1) * (n + 1) + x;
                    tris[ti++] = row0; tris[ti++] = row1; tris[ti++] = row0 + 1;
                    tris[ti++] = row0 + 1; tris[ti++] = row1; tris[ti++] = row1 + 1;
                }
            }

            string meshPath = $"{MeshesRoot}/TerrainMesh_{code}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = $"TerrainMesh_{code}" };
                AssetDatabase.CreateAsset(mesh, meshPath);
            }

            mesh.Clear();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static float SampleTerrainHeight(float x, float z, TerrainProfile tp)
        {
            float dist = Mathf.Sqrt(x * x + z * z);
            float clearBlend = SmoothStep(tp.clearingRadius * 0.72f, tp.clearingRadius * 1.65f, dist);

            float n1 = Mathf.PerlinNoise((x + 120f + tp.seedOffset * 7f) * 0.032f, (z + 120f + tp.seedOffset * 5f) * 0.032f) - 0.45f;
            float n2 = Mathf.PerlinNoise((x - 80f + tp.seedOffset * 3f) * 0.085f, (z + 60f) * 0.085f) - 0.5f;
            float rolling = (n1 * 0.75f + n2 * 0.25f) * tp.rollingAmp * clearBlend;

            float bowlT = SmoothStep(tp.hillStartRadius, tp.size * 0.48f, dist);
            float ridgeMod = 0.65f + 0.35f * Mathf.Sin(Mathf.Atan2(z, x) * 3f + tp.seedOffset);
            float bowl = bowlT * bowlT * tp.hillBowlAmp * ridgeMod;

            // Gentle forward slope for Forest Slope (D3) keeping center plateau level
            float slope = tp.slopeZ * Mathf.Clamp(z, -24f, 42f) * clearBlend;

            return rolling + bowl + slope;
        }

        private static void ComposeWoodland(
            Transform root,
            TerrainProfile tp,
            System.Random rng,
            List<PropPoolItem> midTrees,
            List<PropPoolItem> outerTrees,
            List<PropPoolItem> bushes,
            List<PropPoolItem> grass,
            List<PropPoolItem> rocks,
            int midTreeCount,
            int outerTreeCount,
            int bushCount,
            int grassCount,
            int rockCount,
            float clearingRadius)
        {
            Transform treeGroup = new GameObject("Trees").transform; treeGroup.SetParent(root, false);
            Transform bushGroup = new GameObject("Bushes").transform; bushGroup.SetParent(root, false);
            Transform grassGroup = new GameObject("GroundFlora").transform; grassGroup.SetParent(root, false);
            Transform rockGroup = new GameObject("RocksAndLogs").transform; rockGroup.SetParent(root, false);

            var placedTrees = new List<Vector2>();

            // 1. Midground trees: golden-angle distribution + gentle organic grove clustering, protecting central sightline corridor
            int attempts = 0;
            int placed = 0;
            while (placed < midTreeCount && attempts < midTreeCount * 10)
            {
                attempts++;
                float angle = (placed * 2.3999632f) + Range(rng, -0.28f, 0.28f);
                float r = Mathf.Lerp(clearingRadius + 1.8f, 26.5f, Mathf.Pow((float)rng.NextDouble(), 0.72f));
                float x = Mathf.Cos(angle) * r;
                float z = Mathf.Sin(angle) * r;

                // Protect forward breathing-sphere vista corridor so no trunk blocks the orb
                if (z > -1.0f && z < 21.0f && Mathf.Abs(x) < 4.0f) continue;
                if (TooClose(placedTrees, x, z, 3.3f)) continue;

                PropPoolItem item = midTrees[rng.Next(midTrees.Count)];
                if (PlaceProp(treeGroup, item, x, z, tp, rng, 1.0f))
                {
                    placedTrees.Add(new Vector2(x, z));
                    placed++;
                }
            }

            // 2. Background depth belt (25..56m, 360° wrapping silhouette)
            attempts = 0;
            placed = 0;
            while (placed < outerTreeCount && attempts < outerTreeCount * 8)
            {
                attempts++;
                float angle = (placed * 2.3999632f) + Range(rng, -0.35f, 0.35f);
                float r = Mathf.Lerp(25.5f, 55.0f, (float)rng.NextDouble());
                float x = Mathf.Cos(angle) * r;
                float z = Mathf.Sin(angle) * r;

                if (TooClose(placedTrees, x, z, 3.8f)) continue;

                PropPoolItem item = outerTrees[rng.Next(outerTrees.Count)];
                if (PlaceProp(treeGroup, item, x, z, tp, rng, 1.0f))
                {
                    placedTrees.Add(new Vector2(x, z));
                    placed++;
                }
            }

            // 3. Understory bushes nestled near midground trees & clearing edge
            for (int i = 0; i < bushCount && bushes.Count > 0; i++)
            {
                float x, z;
                if (i < placedTrees.Count && rng.NextDouble() < 0.65)
                {
                    Vector2 anchor = placedTrees[rng.Next(Mathf.Min(placedTrees.Count, midTreeCount))];
                    float a = Range(rng, 0f, Mathf.PI * 2f);
                    float d = Range(rng, 1.4f, 3.4f);
                    x = anchor.x + Mathf.Cos(a) * d;
                    z = anchor.y + Mathf.Sin(a) * d;
                }
                else
                {
                    float a = Range(rng, 0f, Mathf.PI * 2f);
                    float r = Range(rng, clearingRadius - 0.8f, 24f);
                    x = Mathf.Cos(a) * r;
                    z = Mathf.Sin(a) * r;
                }

                if (x * x + z * z < 16f) continue; // keep 4m immediate seated circle clear
                if (z > 0.5f && z < 7.5f && Mathf.Abs(x) < 2.4f) continue;

                PlaceProp(bushGroup, bushes[rng.Next(bushes.Count)], x, z, tp, rng, 1.0f);
            }

            // 4. Rocks, boulders, logs framing foreground & midground
            for (int i = 0; i < rockCount && rocks.Count > 0; i++)
            {
                float a = Range(rng, 0f, Mathf.PI * 2f);
                float r = Range(rng, 4.6f, 22f);
                float x = Mathf.Cos(a) * r;
                float z = Mathf.Sin(a) * r;
                if (z > 0.5f && z < 12.0f && Mathf.Abs(x) < 2.8f) continue;
                PlaceProp(rockGroup, rocks[rng.Next(rocks.Count)], x, z, tp, rng, 1.0f);
            }

            // 5. Ground flora (grass tufts, clover, wildflowers) softly dotting clearing perimeter & foreground
            for (int i = 0; i < grassCount && grass.Count > 0; i++)
            {
                float a = Range(rng, 0f, Mathf.PI * 2f);
                float r = Range(rng, 2.8f, 21f);
                float x = Mathf.Cos(a) * r;
                float z = Mathf.Sin(a) * r;
                if (x * x + z * z < 6.5f) continue;
                PlaceProp(grassGroup, grass[rng.Next(grass.Count)], x, z, tp, rng, 1.0f);
            }
        }

        private static void PlacePerimeterRing(Transform root, TerrainProfile tp, System.Random rng, List<PropPoolItem> items, int count, float minR, float maxR, bool keepCorridorClear)
        {
            if (items == null || items.Count == 0) return;
            Transform g = new GameObject("Accents").transform;
            g.SetParent(root, false);

            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)count) * Mathf.PI * 2f + Range(rng, -0.22f, 0.22f);
                float r = Range(rng, minR, maxR);
                float x = Mathf.Cos(a) * r;
                float z = Mathf.Sin(a) * r;
                if (keepCorridorClear && z > 0.5f && z < 7.0f && Mathf.Abs(x) < 2.4f) continue;
                PlaceProp(g, items[rng.Next(items.Count)], x, z, tp, rng, 1.0f);
            }
        }

        private static void PlaceZenSteppingPath(Transform root, TerrainProfile tp, System.Random rng, List<PropPoolItem> stones)
        {
            if (stones == null || stones.Count == 0) return;
            Transform g = new GameObject("SteppingPath").transform;
            g.SetParent(root, false);

            for (int i = 0; i < 12; i++)
            {
                float t = i / 11f;
                float z = Mathf.Lerp(2.4f, 16.5f, t);
                float x = Mathf.Sin(t * Mathf.PI * 1.1f) * 1.35f + Range(rng, -0.15f, 0.15f);
                PlaceProp(g, stones[rng.Next(stones.Count)], x, z, tp, rng, 1.0f);
            }
        }

        private static bool PlaceProp(Transform parent, PropPoolItem item, float x, float z, TerrainProfile tp, System.Random rng, float extraScale)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(item.assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[ArtEvalSceneBuilder] Asset faltante: {item.assetPath}");
                return false;
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (inst == null) inst = UnityEngine.Object.Instantiate(prefab, parent);

            inst.transform.position = Vector3.zero;
            // Preserva la rotación base del prefab FBX (crucial para FBX exportados Z-up como Quaternius Ultimate Nature/Stylized)
            Quaternion baseRot = prefab.transform.localRotation;
            inst.transform.rotation = Quaternion.Euler(Range(rng, -2.0f, 2.0f), Range(rng, 0f, 360f), Range(rng, -2.0f, 2.0f)) * baseRot;
            inst.transform.localScale = Vector3.one;

            CleanCollisionHelpersAndLods(inst, item.forceLod1ForVR);
            ApplyPackMaterials(inst, item.pack, item.assetPath);

            // Normalizar altura métrica usando bounds reales de los MeshRenderers activos
            Bounds b = CalculateActiveBounds(inst);
            if (b.size.y > 0.0001f)
            {
                float desiredH = Range(rng, item.targetHeightMin, item.targetHeightMax) * extraScale;
                float factor = desiredH / b.size.y;
                // Permite normalizar correctamente modelos exportados en cm (0.01x) como DonutBoy y Quaternius Ultimate Stylized
                factor = Mathf.Clamp(factor, 0.02f, 300.0f);
                inst.transform.localScale = Vector3.one * factor;
            }

            // Re-medir bounds tras escalar y apoyar firmemente sobre el terreno
            Bounds scaledB = CalculateActiveBounds(inst);
            float groundY = SampleTerrainHeight(x, z, tp);
            float liftY = groundY - scaledB.min.y - item.sinkMeters;
            inst.transform.position = new Vector3(x, liftY, z);

            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(false))
            {
                r.shadowCastingMode = item.castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
            }

            return true;
        }

        private static void CleanCollisionHelpersAndLods(GameObject inst, bool forceLod1ForVR)
        {
            // Ocultar/desactivar mallas de colisión UCX_* que incluyen Tree_Sampler y Bush_Sampler
            foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t == inst.transform) continue;
                if (t.name.StartsWith("UCX_", StringComparison.OrdinalIgnoreCase) || t.name.Contains("_COL_"))
                {
                    t.gameObject.SetActive(false);
                }
            }

            if (forceLod1ForVR)
            {
                // Para MistyBushSampler (LOD0 = 3.7K-9.4K tris), desactivamos LOD0 en favor de LOD1/LOD2
                LODGroup lg = inst.GetComponentInChildren<LODGroup>(true);
                if (lg != null)
                {
                    LOD[] lods = lg.GetLODs();
                    if (lods.Length >= 2)
                    {
                        foreach (Renderer r in lods[0].renderers)
                        {
                            if (r != null) r.gameObject.SetActive(false);
                        }
                        var reduced = new LOD[lods.Length - 1];
                        for (int i = 1; i < lods.Length; i++)
                        {
                            reduced[i - 1] = lods[i];
                        }
                        reduced[0].screenRelativeTransitionHeight = 0.12f;
                        lg.SetLODs(reduced);
                        lg.RecalculateBounds();
                    }
                }
            }
        }

        private static void ApplyPackMaterials(GameObject inst, PackKind pack, string assetPath)
        {
            Renderer[] renderers = inst.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in renderers)
            {
                if (r == null || !r.gameObject.activeSelf) continue;
                Material[] mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;

                Material[] mapped = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    string origName = mats[i] != null ? mats[i].name : string.Empty;
                    mapped[i] = ResolveMaterial(pack, origName, mats[i], assetPath);
                }
                r.sharedMaterials = mapped;
            }
        }

        private static Material ResolveMaterial(PackKind pack, string origName, Material origMat, string assetPath)
        {
            switch (pack)
            {
                case PackKind.KayKit:
                    return LoadMat("Mat_KayKit_Forest.mat");
                case PackKind.MistyTreeSummer:
                    return LoadMat("Mat_MistyTree_Summer.mat");
                case PackKind.MistyTreeAutumn:
                    return LoadMat("Mat_MistyTree_Autumn.mat");
                case PackKind.MistyBush:
                    return LoadMat("Mat_MistyBush.mat");
                case PackKind.Riclmbr:
                    return ResolveRiclmbrMat(origName, assetPath);
                case PackKind.DonutBoy:
                    return ResolveDonutBoyMat(assetPath);
                case PackKind.MegaKit:
                    return ResolveMegaKitMat(origName, assetPath);
                case PackKind.UltimateStylized:
                    return ResolveUltimateStylizedMat(origName, assetPath);
                default:
                    return ResolveGenericColorMat(origName, origMat);
            }
        }

        private static Material ResolveRiclmbrMat(string origName, string assetPath)
        {
            string low = origName.ToLowerInvariant();
            if (low.Contains("atlas1")) return LoadMat("Mat_Riclmbr_Atlas1.mat");
            if (low.Contains("atlas2")) return LoadMat("Mat_Riclmbr_Atlas2.mat");
            if (low.Contains("atlas3")) return LoadMat("Mat_Riclmbr_Atlas3.mat");

            string fn = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            if (fn.Contains("birch") || fn.Contains("pine") || fn.Contains("stump") || fn.Contains("willow") || fn.Contains("acacia"))
                return LoadMat("Mat_Riclmbr_Atlas1.mat");
            if (fn.Contains("apple") || fn.Contains("berry") || fn.Contains("cherry") || fn.Contains("cypress") || fn.Contains("maple") || fn.Contains("poplar") || fn.Contains("sapling"))
                return LoadMat("Mat_Riclmbr_Atlas2.mat");
            return LoadMat("Mat_Riclmbr_Atlas3.mat");
        }

        private static Material ResolveDonutBoyMat(string assetPath)
        {
            string fn = Path.GetFileNameWithoutExtension(assetPath);
            if (fn.StartsWith("Fir") || fn.StartsWith("Spruce")) return LoadMat("Mat_DonutBoy_Fir.mat");
            if (fn.StartsWith("Willow")) return LoadMat("Mat_DonutBoy_Willow.mat");
            if (fn.StartsWith("Ginkgo")) return LoadMat("Mat_DonutBoy_Ginkgo.mat");
            if (fn.Contains("0401") || fn.Contains("0405")) return LoadMat("Mat_DonutBoy_OakGreen.mat");
            return LoadMat("Mat_DonutBoy_OakSoft.mat");
        }

        private static Material ResolveMegaKitMat(string origName, string assetPath)
        {
            string low = origName.ToLowerInvariant();
            if (low.Contains("bark_twisted")) return LoadMat("Mat_MegaKit_BarkTwisted.mat");
            if (low.Contains("bark")) return LoadMat("Mat_MegaKit_BarkNormal.mat");
            if (low.Contains("pine")) return LoadMat("Mat_MegaKit_LeavesPine.mat");
            if (low.Contains("twisted")) return LoadMat("Mat_MegaKit_LeavesTwisted.mat");
            if (low.Contains("leaves_normal")) return LoadMat("Mat_MegaKit_LeavesNormal.mat");
            if (low.Contains("leaf") || low.Contains("leaves")) return LoadMat("Mat_MegaKit_LeavesGeneral.mat");
            if (low.Contains("grass")) return LoadMat("Mat_MegaKit_Grass.mat");
            if (low.Contains("flower")) return LoadMat("Mat_MegaKit_Flowers.mat");
            if (low.Contains("mushroom")) return LoadMat("Mat_MegaKit_Mushrooms.mat");
            if (low.Contains("path")) return LoadMat("Mat_MegaKit_PathRocks.mat");
            if (low.Contains("rock") || low.Contains("pebble")) return LoadMat("Mat_MegaKit_Rocks.mat");

            // Fallback por nombre de archivo
            string fn = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            if (fn.Contains("rockpath")) return LoadMat("Mat_MegaKit_PathRocks.mat");
            if (fn.Contains("rock") || fn.Contains("pebble")) return LoadMat("Mat_MegaKit_Rocks.mat");
            if (fn.Contains("grass")) return LoadMat("Mat_MegaKit_Grass.mat");
            if (fn.Contains("flower")) return LoadMat("Mat_MegaKit_Flowers.mat");
            if (fn.Contains("mushroom")) return LoadMat("Mat_MegaKit_Mushrooms.mat");
            return LoadMat("Mat_MegaKit_LeavesGeneral.mat");
        }

        private static Material ResolveUltimateStylizedMat(string origName, string assetPath)
        {
            string low = origName.ToLowerInvariant();
            if (low.Contains("birch") && low.Contains("bark")) return LoadMat("Mat_UStyl_BirchBark.mat");
            if (low.Contains("birch")) return LoadMat("Mat_UStyl_BirchLeaves.mat");
            if (low.Contains("maple") && low.Contains("bark")) return LoadMat("Mat_UStyl_MapleBark.mat");
            if (low.Contains("maple")) return LoadMat("Mat_UStyl_MapleLeaves.mat");
            if (low.Contains("pine") && low.Contains("bark")) return LoadMat("Mat_UStyl_PineBark.mat");
            if (low.Contains("pine")) return LoadMat("Mat_UStyl_PineLeaves.mat");
            if (low.Contains("normal") && low.Contains("bark")) return LoadMat("Mat_UStyl_NormalBark.mat");
            if (low.Contains("normal")) return LoadMat("Mat_UStyl_NormalLeaves.mat");
            if (low.Contains("bush")) return LoadMat("Mat_UStyl_BushLeaves.mat");
            if (low.Contains("flower")) return LoadMat("Mat_UStyl_Flowers.mat");
            if (low.Contains("grass")) return LoadMat("Mat_UStyl_Grass.mat");
            if (low.Contains("rock")) return LoadMat("Mat_UStyl_Rocks.mat");
            return LoadMat("Mat_UStyl_NormalLeaves.mat");
        }

        private static Material ResolveGenericColorMat(string origName, Material origMat)
        {
            Color col = new Color(0.45f, 0.58f, 0.36f);
            if (origMat != null)
            {
                if (origMat.HasProperty("_BaseColor")) col = origMat.GetColor("_BaseColor");
                else if (origMat.HasProperty("_Color")) col = origMat.GetColor("_Color");
            }

            string cleanName = SanitizeName(string.IsNullOrEmpty(origName) ? "Default" : origName);
            string key = $"{cleanName}_{ColorUtility.ToHtmlStringRGB(col)}";
            if (ColorMatCache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            string path = $"{SharedColorsRoot}/Mat_Col_{key}.mat";
            Material mat = ArtEvalAssetSetup.CreateColorLitMat(path, col, 0.11f);
            ColorMatCache[key] = mat;
            return mat;
        }

        private static Material LoadMat(string filename)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsRoot}/{filename}");
        }

        private static Bounds CalculateActiveBounds(GameObject go)
        {
            Renderer[] rends = go.GetComponentsInChildren<Renderer>(false);
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool hasAny = false;
            foreach (Renderer r in rends)
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!hasAny) { b = r.bounds; hasAny = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static void MarkEnvironmentStatic(GameObject root)
        {
            StaticEditorFlags flags = StaticEditorFlags.BatchingStatic;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
            }
        }

        private static List<PropPoolItem> Items(PackKind pack, float minH, float maxH, float sink, params string[] paths)
        {
            return Items(pack, minH, maxH, sink, true, paths);
        }

        private static List<PropPoolItem> Items(PackKind pack, float minH, float maxH, float sink, bool castShadows, params string[] paths)
        {
            var list = new List<PropPoolItem>(paths.Length);
            foreach (string p in paths)
            {
                list.Add(new PropPoolItem
                {
                    assetPath = p,
                    pack = pack,
                    targetHeightMin = minH,
                    targetHeightMax = maxH,
                    sinkMeters = sink,
                    castShadows = castShadows
                });
            }
            return list;
        }

        private static bool TooClose(List<Vector2> pts, float x, float z, float minDist)
        {
            float minSq = minDist * minDist;
            for (int i = 0; i < pts.Count; i++)
            {
                float dx = pts[i].x - x;
                float dz = pts[i].y - z;
                if (dx * dx + dz * dz < minSq) return true;
            }
            return false;
        }

        private static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
        private static float SmoothStep(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        private static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out Color c); return c; }

        private static string SanitizeName(string s)
        {
            char[] arr = s.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray();
            string res = new string(arr);
            return res.Length > 28 ? res.Substring(0, 28) : res;
        }

        private static void EnsureDirs()
        {
            foreach (string f in new[] { ScenesRoot, MeshesRoot, MaterialsRoot, SharedColorsRoot, SkyRoot, Root + "/Thumbnails" })
            {
                string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", f));
                if (!Directory.Exists(full)) Directory.CreateDirectory(full);
            }
        }
    }
}
