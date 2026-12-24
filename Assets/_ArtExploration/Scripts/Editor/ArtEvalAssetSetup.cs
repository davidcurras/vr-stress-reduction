using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ArtExploration.Editor
{
    /// <summary>
    /// Configura automáticamente importadores óptimos para URP, WebGL/WebXR y Meta Quest 3
    /// sobre los assets CC0 curados en Assets/_ArtExploration/ImportedAssets/ y construye
    /// los materiales compartidos con GPU Instancing y los Skyboxes.
    /// </summary>
    public static class ArtEvalAssetSetup
    {
        public const string Root = "Assets/_ArtExploration";
        public const string ImportedRoot = Root + "/ImportedAssets";
        public const string MaterialsRoot = Root + "/Materials";
        public const string SkyboxMaterialsRoot = MaterialsRoot + "/Skyboxes";

        public static void ConfigureAllAssetsAndMaterialsBatch()
        {
            ConfigureAllImporters();
            BuildSharedMaterials();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArtEvalAssetSetup] Importadores y materiales URP/WebXR configurados correctamente.");
        }

        public static void ConfigureAllImporters()
        {
            EnsureDir(MaterialsRoot);
            EnsureDir(SkyboxMaterialsRoot);

            string[] allGuids = AssetDatabase.FindAssets(string.Empty, new[] { ImportedRoot });
            int texCount = 0, modelCount = 0, audioCount = 0;

            foreach (string guid in allGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) continue;

                AssetImporter importer = AssetImporter.GetAtPath(path);
                if (importer is TextureImporter ti)
                {
                    if (ConfigureTexture(ti, path)) texCount++;
                }
                else if (importer is ModelImporter mi)
                {
                    if (ConfigureModel(mi, path)) modelCount++;
                }
                else if (importer is AudioImporter ai)
                {
                    if (ConfigureAudio(ai, path)) audioCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ArtEvalAssetSetup] Reimportados: {texCount} texturas, {modelCount} modelos FBX, {audioCount} audios.");
        }

        private static bool ConfigureTexture(TextureImporter ti, string path)
        {
            string file = Path.GetFileName(path);
            bool changed = false;

            if (path.Contains("/Skyboxes/PolyHaven/") && path.EndsWith(".exr", StringComparison.OrdinalIgnoreCase))
            {
                // Texture2D equirectangular (Skybox/Panoramic) conserva 4x-8x más nitidez que TextureCube en WebGL/Quest 3
                ti.textureType = TextureImporterType.Default;
                ti.textureShape = TextureImporterShape.Texture2D;
                ti.sRGBTexture = false;
                ti.mipmapEnabled = false;
                ti.wrapModeU = TextureWrapMode.Repeat;
                ti.wrapModeV = TextureWrapMode.Clamp;
                ti.maxTextureSize = 4096;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;

                var webgl = ti.GetPlatformTextureSettings("WebGL");
                webgl.overridden = true;
                webgl.maxTextureSize = 2048;
                webgl.format = TextureImporterFormat.Automatic;
                webgl.textureCompression = TextureImporterCompression.Compressed;
                ti.SetPlatformTextureSettings(webgl);

                var android = ti.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = 4096;
                android.textureCompression = TextureImporterCompression.Compressed;
                ti.SetPlatformTextureSettings(android);
                changed = true;
            }
            else if (path.Contains("/Skyboxes/SoftSkies/"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.textureShape = TextureImporterShape.Texture2D;
                ti.sRGBTexture = true;
                ti.mipmapEnabled = false;
                ti.wrapModeU = TextureWrapMode.Repeat;
                ti.wrapModeV = TextureWrapMode.Clamp;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.Compressed;

                var webgl = ti.GetPlatformTextureSettings("WebGL");
                webgl.overridden = true;
                webgl.maxTextureSize = 2048;
                webgl.textureCompression = TextureImporterCompression.Compressed;
                ti.SetPlatformTextureSettings(webgl);
                changed = true;
            }
            else if (path.Contains("/MistyTreeSampler/") || path.Contains("/MistyBushSampler/"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.filterMode = FilterMode.Point;
                ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.maxTextureSize = 256;
                changed = true;
            }
            else if (file.EndsWith("_Normal.png", StringComparison.OrdinalIgnoreCase))
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.npotScale = TextureImporterNPOTScale.ToNearest;
                ti.maxTextureSize = 1024;
                ti.textureCompression = TextureImporterCompression.Compressed;

                var webgl = ti.GetPlatformTextureSettings("WebGL");
                webgl.overridden = true;
                webgl.maxTextureSize = 512;
                webgl.textureCompression = TextureImporterCompression.Compressed;
                ti.SetPlatformTextureSettings(webgl);
                changed = true;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.npotScale = TextureImporterNPOTScale.ToNearest;
                ti.mipmapEnabled = true;
                ti.alphaIsTransparency = file.Contains("Leaf") || file.Contains("Leaves") || file.Contains("Grass") || file.Contains("Flower");
                ti.maxTextureSize = 1024;
                ti.textureCompression = TextureImporterCompression.Compressed;

                var webgl = ti.GetPlatformTextureSettings("WebGL");
                webgl.overridden = true;
                webgl.maxTextureSize = path.Contains("/KayKit/") || path.Contains("/RiclmbrTrees/") ? 1024 : 512;
                webgl.textureCompression = TextureImporterCompression.Compressed;
                ti.SetPlatformTextureSettings(webgl);
                changed = true;
            }

            if (changed) ti.SaveAndReimport();
            return changed;
        }

        private static bool ConfigureModel(ModelImporter mi, string path)
        {
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Medium;
            mi.importVisibility = false;
            mi.addCollider = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;

            // Normalizamos escala en el constructor usando los bounds reales de cada modelo
            mi.globalScale = 1.0f;

            mi.SaveAndReimport();
            return true;
        }

        private static bool ConfigureAudio(AudioImporter ai, string path)
        {
            bool isBirdsSpatial = path.Contains("723913__magnesus");
            ai.forceToMono = isBirdsSpatial;
            ai.loadInBackground = true;

            var def = ai.defaultSampleSettings;
            def.loadType = AudioClipLoadType.CompressedInMemory;
            def.compressionFormat = AudioCompressionFormat.Vorbis;
            def.quality = 0.68f;
            def.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            ai.defaultSampleSettings = def;

            var webgl = ai.GetOverrideSampleSettings("WebGL");
            webgl.loadType = AudioClipLoadType.CompressedInMemory;
            webgl.compressionFormat = AudioCompressionFormat.AAC;
            webgl.quality = 0.65f;
            ai.SetOverrideSampleSettings("WebGL", webgl);

            var android = ai.GetOverrideSampleSettings("Android");
            android.loadType = AudioClipLoadType.Streaming;
            android.compressionFormat = AudioCompressionFormat.Vorbis;
            android.quality = 0.70f;
            ai.SetOverrideSampleSettings("Android", android);

            ai.SaveAndReimport();
            return true;
        }

        public static void BuildSharedMaterials()
        {
            EnsureDir(MaterialsRoot);
            EnsureDir(SkyboxMaterialsRoot);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpSimpleLit = Shader.Find("Universal Render Pipeline/Simple Lit");
            Shader orbShader = Shader.Find("ArtExploration/BreathingOrb");
            Shader skyPano = Shader.Find("Skybox/Panoramic");
            Shader skyCube = Shader.Find("Skybox/Cubemap");

            // 1. Esfera respiratoria compartida (idéntica en los 12 escenarios)
            Material orbMat = CreateOrLoadMaterial(MaterialsRoot + "/Mat_BreathingOrb.mat", orbShader);
            orbMat.SetColor("_CoreColor", new Color(0.76f, 0.93f, 0.95f, 0.30f));
            orbMat.SetColor("_RimColor", new Color(0.97f, 0.99f, 1.0f, 0.88f));
            orbMat.SetFloat("_FresnelPower", 2.35f);
            orbMat.SetFloat("_Pulse", 0.5f);
            orbMat.SetFloat("_AlphaScale", 1.0f);
            EditorUtility.SetDirty(orbMat);

            // 2. KayKit Forest (1 único atlas compartido)
            Texture2D kayTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ImportedRoot + "/KayKit/forest_texture.png");
            CreateTexturedLitMat(MaterialsRoot + "/Mat_KayKit_Forest.mat", urpLit, kayTex, null, Color.white, 0.12f, false, false);

            // 3. MistyStormRain Tree & Bush Samplers (paletas Point)
            Texture2D treeSum = AssetDatabase.LoadAssetAtPath<Texture2D>(ImportedRoot + "/MistyTreeSampler/tree_palette_summer.png");
            Texture2D treeAut = AssetDatabase.LoadAssetAtPath<Texture2D>(ImportedRoot + "/MistyTreeSampler/tree_palette_autumn.png");
            Texture2D bushPal = AssetDatabase.LoadAssetAtPath<Texture2D>(ImportedRoot + "/MistyBushSampler/bush_pack_palette.png");
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MistyTree_Summer.mat", urpLit, treeSum, null, Color.white, 0.10f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MistyTree_Autumn.mat", urpLit, treeAut, null, Color.white, 0.10f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MistyBush.mat", urpLit, bushPal, null, Color.white, 0.10f, false, true);

            // 4. Riclmbr Hand-Painted Trees (3 atlas compartidos con URP Lit mate)
            for (int i = 1; i <= 3; i++)
            {
                Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ImportedRoot}/RiclmbrTrees/trees_atlas{i}.png");
                CreateTexturedLitMat($"{MaterialsRoot}/Mat_Riclmbr_Atlas{i}.mat", urpLit, atlas, null, Color.white, 0.06f, false, false);
            }

            // 5. DonutBoy Trees (paletas consolidadas en 5 materiales compartidos en lugar de 12+ separados)
            CreateTexturedLitMat(MaterialsRoot + "/Mat_DonutBoy_OakGreen.mat", urpLit,
                AssetDatabase.LoadAssetAtPath<Texture2D>(ImportedRoot + "/DonutBoyTrees/Oak_0401_atlas.png"), null, Color.white, 0.08f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_DonutBoy_OakSoft.mat", urpLit,
                AssetDatabase.LoadAssetAtPath<Texture2D>(ImportedRoot + "/DonutBoyTrees/Oak_0412_atlas.png"), null, Color.white, 0.08f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_DonutBoy_Fir.mat", urpLit,
                AssetDatabase.LoadAssetAtPath<Texture2D>(ImportedRoot + "/DonutBoyTrees/Fir_0008_atlas.png"), null, Color.white, 0.08f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_DonutBoy_Willow.mat", urpLit,
                AssetDatabase.LoadAssetAtPath<Texture2D>(ImportedRoot + "/DonutBoyTrees/Willow_0560_atlas.png"), null, Color.white, 0.08f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_DonutBoy_Ginkgo.mat", urpLit,
                AssetDatabase.LoadAssetAtPath<Texture2D>(ImportedRoot + "/DonutBoyTrees/Ginkgo_1854_atlas.png"), null, Color.white, 0.08f, false, false);

            // 6. Quaternius Stylized MegaKit (Albedo + Normal Maps + AlphaClip en follaje)
            string mk = ImportedRoot + "/QuaterniusStylizedMegaKit/";
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MegaKit_BarkNormal.mat", urpLit, LoadTex(mk + "Bark_NormalTree.png"), LoadTex(mk + "Bark_NormalTree_Normal.png"), Color.white, 0.08f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MegaKit_BarkTwisted.mat", urpLit, LoadTex(mk + "Bark_TwistedTree.png"), LoadTex(mk + "Bark_TwistedTree_Normal.png"), Color.white, 0.08f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MegaKit_LeavesNormal.mat", urpLit, LoadTex(mk + "Leaves_NormalTree_C.png"), null, new Color(0.95f, 1.0f, 0.94f), 0.10f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MegaKit_LeavesTwisted.mat", urpLit, LoadTex(mk + "Leaves_NormalTree_C.png"), null, new Color(0.76f, 0.92f, 0.72f), 0.10f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MegaKit_LeavesTwistedWarm.mat", urpLit, LoadTex(mk + "Leaves_TwistedTree_C.png"), null, new Color(0.95f, 0.88f, 0.76f), 0.10f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MegaKit_LeavesPine.mat", urpLit, LoadTex(mk + "Leaf_Pine_C.png"), null, new Color(0.92f, 0.98f, 0.94f), 0.08f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MegaKit_LeavesGeneral.mat", urpLit, LoadTex(mk + "Leaves.png"), null, new Color(0.88f, 0.96f, 0.84f), 0.10f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MegaKit_Grass.mat", urpLit, LoadTex(mk + "Grass.png"), null, new Color(0.92f, 0.98f, 0.86f), 0.08f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MegaKit_Flowers.mat", urpLit, LoadTex(mk + "Flowers.png"), null, Color.white, 0.12f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MegaKit_Mushrooms.mat", urpLit, LoadTex(mk + "Mushrooms.png"), null, Color.white, 0.18f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MegaKit_Rocks.mat", urpLit, LoadTex(mk + "Rocks_Diffuse.png"), null, Color.white, 0.12f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_MegaKit_PathRocks.mat", urpLit, LoadTex(mk + "PathRocks_Diffuse.png"), null, Color.white, 0.12f, false, false);

            // 7. Quaternius Ultimate Stylized Nature
            string us = ImportedRoot + "/QuaterniusUltimateStylized/";
            CreateTexturedLitMat(MaterialsRoot + "/Mat_UStyl_BirchBark.mat", urpLit, LoadTex(us + "BirchTree_Bark.png"), LoadTex(us + "BirchTree_Bark_Normal.png"), Color.white, 0.10f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_UStyl_BirchLeaves.mat", urpLit, LoadTex(us + "BirchTree_Leaves.png"), null, Color.white, 0.10f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_UStyl_MapleBark.mat", urpLit, LoadTex(us + "MapleTree_Bark.png"), LoadTex(us + "MapleTree_Bark_Normal.png"), Color.white, 0.08f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_UStyl_MapleLeaves.mat", urpLit, LoadTex(us + "MapleTree_Leaves.png"), null, Color.white, 0.10f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_UStyl_NormalBark.mat", urpLit, LoadTex(us + "NormalTree_Bark.png"), LoadTex(us + "NormalTree_Bark_Normal.png"), Color.white, 0.08f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_UStyl_NormalLeaves.mat", urpLit, LoadTex(us + "NormalTree_Leaves.png"), null, Color.white, 0.10f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_UStyl_PineBark.mat", urpLit, LoadTex(us + "PineTree_Bark.png"), LoadTex(us + "PineTree_Bark_Normal.png"), Color.white, 0.08f, false, false);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_UStyl_PineLeaves.mat", urpLit, LoadTex(us + "PineTree_Leaves.png"), null, Color.white, 0.08f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_UStyl_BushLeaves.mat", urpLit, LoadTex(us + "Bush_Leaves.png"), null, Color.white, 0.10f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_UStyl_Flowers.mat", urpLit, LoadTex(us + "Flowers.png"), null, Color.white, 0.12f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_UStyl_Grass.mat", urpLit, LoadTex(us + "Grass.png"), null, Color.white, 0.08f, true, true);
            CreateTexturedLitMat(MaterialsRoot + "/Mat_UStyl_Rocks.mat", urpLit, LoadTex(us + "Rocks.png"), null, Color.white, 0.12f, false, false);

            // 8. Skyboxes (Soft Skies 2K Panoramic + Poly Haven Cubemap HDRIs)
            CreatePanoramicSky(SkyboxMaterialsRoot + "/Sky_Soft_DayClear.mat", skyPano, LoadTex(ImportedRoot + "/Skyboxes/SoftSkies/sky_day_clear_2048x1024.png"), 1.05f, 0f);
            CreatePanoramicSky(SkyboxMaterialsRoot + "/Sky_Soft_DayCumulus.mat", skyPano, LoadTex(ImportedRoot + "/Skyboxes/SoftSkies/sky_day_cumulus_2048x1024.png"), 1.02f, 20f);
            CreatePanoramicSky(SkyboxMaterialsRoot + "/Sky_Soft_DawnPastel.mat", skyPano, LoadTex(ImportedRoot + "/Skyboxes/SoftSkies/sky_dawn_pastel_2048x1024.png"), 1.06f, 35f);
            CreatePanoramicSky(SkyboxMaterialsRoot + "/Sky_Soft_SunsetWarm.mat", skyPano, LoadTex(ImportedRoot + "/Skyboxes/SoftSkies/sky_sunset_warm_2048x1024.png"), 1.00f, 145f);
            CreatePanoramicSky(SkyboxMaterialsRoot + "/Sky_Soft_OvercastGrey.mat", skyPano, LoadTex(ImportedRoot + "/Skyboxes/SoftSkies/sky_overcast_grey_2048x1024.png"), 1.08f, 0f);
            CreatePanoramicSky(SkyboxMaterialsRoot + "/Sky_Soft_TwilightBlue.mat", skyPano, LoadTex(ImportedRoot + "/Skyboxes/SoftSkies/sky_twilight_blue_2048x1024.png"), 1.05f, 0f);

            CreatePanoramicSky(SkyboxMaterialsRoot + "/Sky_PH_MossyForest.mat", skyPano, LoadTex(ImportedRoot + "/Skyboxes/PolyHaven/mossy_forest_4k.exr"), 0.85f, 40f);
            CreatePanoramicSky(SkyboxMaterialsRoot + "/Sky_PH_NatureReserve.mat", skyPano, LoadTex(ImportedRoot + "/Skyboxes/PolyHaven/nature_reserve_forest_4k.exr"), 0.90f, 115f);
            CreatePanoramicSky(SkyboxMaterialsRoot + "/Sky_PH_ForestSlope.mat", skyPano, LoadTex(ImportedRoot + "/Skyboxes/PolyHaven/forest_slope_4k.exr"), 0.88f, 20f);
        }

        private static Texture2D LoadTex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        public static Material CreateOrLoadMaterial(string path, Shader shader)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }
            return mat;
        }

        public static Material CreateColorLitMat(string path, Color color, float smoothness = 0.12f)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = CreateOrLoadMaterial(path, urpLit);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateTexturedLitMat(string path, Shader shader, Texture2D albedo, Texture2D normal, Color tint, float smoothness, bool alphaClip, bool doubleSided)
        {
            Material mat = CreateOrLoadMaterial(path, shader);
            mat.SetTexture("_BaseMap", albedo);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);

            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 0.75f);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (alphaClip)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.42f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            else
            {
                if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            }

            if (mat.HasProperty("_Cull"))
            {
                mat.SetFloat("_Cull", doubleSided ? 0f : 2f); // 0 = Both, 2 = Back
            }

            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }

        private static void CreatePanoramicSky(string path, Shader shader, Texture2D tex, float exposure, float rotation)
        {
            Material mat = CreateOrLoadMaterial(path, shader);
            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_Exposure", exposure);
            mat.SetFloat("_Rotation", rotation);
            mat.SetColor("_Tint", new Color(0.52f, 0.52f, 0.52f, 1f));
            EditorUtility.SetDirty(mat);
        }

        private static void CreateCubemapSky(string path, Shader shader, Cubemap cube, float exposure, float rotation)
        {
            Material mat = CreateOrLoadMaterial(path, shader);
            mat.SetTexture("_Tex", cube);
            mat.SetFloat("_Exposure", exposure);
            mat.SetFloat("_Rotation", rotation);
            mat.SetColor("_Tint", new Color(0.50f, 0.50f, 0.50f, 1f));
            EditorUtility.SetDirty(mat);
        }

        private static void EnsureDir(string assetFolder)
        {
            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetFolder));
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
        }
    }
}
