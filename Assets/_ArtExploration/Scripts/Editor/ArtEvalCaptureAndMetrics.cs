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
    /// Captura capturas de pantalla 1280x720 desde la perspectiva exacta del participante sentado
    /// (0, 1.35, 0) mirando +Z (con la esfera respiratoria integrada en (0, 1.35, 2.6)), genera miniaturas
    /// 512x288 para el menú de evaluación y recolecta métricas reales de geometría, materiales y texturas.
    /// </summary>
    public static class ArtEvalCaptureAndMetrics
    {
        private const string ScenesRoot = "Assets/_ArtExploration/Scenes";
        private const string ThumbnailsAssetRoot = "Assets/_ArtExploration/Thumbnails";
        private const string OrbMaterialPath = "Assets/_ArtExploration/Materials/Mat_BreathingOrb.mat";

        [Serializable]
        private class ScenarioMetrics
        {
            public string code;
            public string sceneName;
            public int totalGameObjects;
            public int activeRenderers;
            public int lodGroups;
            public int totalTriangles;
            public int totalVertices;
            public int uniqueMeshes;
            public int uniqueMaterials;
            public int instancedMaterials;
            public int transparentOrCutoutMaterials;
            public int uniqueTextures;
            public long estimatedTextureMemoryBytes;
            public string skyboxMaterial;
            public string[] textureResolutions;
            public string[] assetPacksUsed;
            public int estimatedDrawCallsNoBatching;
            public int estimatedDrawCallsInstanced;
        }

        [Serializable]
        private class MetricsReport
        {
            public string unityVersion;
            public string capturedUtc;
            public List<ScenarioMetrics> scenarios = new List<ScenarioMetrics>();
        }

        public static void CapturePilotBatch()
        {
            CaptureCodes(new[] { "A1", "B1", "C1", "D1" }, updateCatalog: false);
        }

        public static void CaptureAll12Batch()
        {
            CaptureCodes(new[] { "A1", "A2", "A3", "B1", "B2", "B3", "C1", "C2", "C3", "D1", "D2", "D3" }, updateCatalog: true);
        }

        private static void CaptureCodes(string[] codes, bool updateCatalog)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string screenshotsDir = Path.Combine(projectRoot, "ArtEvaluation", "Screenshots");
            string thumbsFullDir = Path.Combine(projectRoot, ThumbnailsAssetRoot);
            Directory.CreateDirectory(screenshotsDir);
            Directory.CreateDirectory(thumbsFullDir);

            var report = new MetricsReport
            {
                unityVersion = Application.unityVersion,
                capturedUtc = DateTime.UtcNow.ToString("o")
            };

            Material orbMat = AssetDatabase.LoadAssetAtPath<Material>(OrbMaterialPath);

            foreach (string code in codes)
            {
                string scenePath = $"{ScenesRoot}/ArtEval_{code}.unity";
                if (!File.Exists(Path.Combine(projectRoot, scenePath)))
                {
                    Debug.LogError($"[ArtEvalCapture] Escena no encontrada: {scenePath}");
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                DynamicGI.UpdateEnvironment();

                // Recolectar métricas reales del entorno antes de agregar cámara/esfera temporales
                ScenarioMetrics m = MeasureScene(code, scene);
                report.scenarios.Add(m);

                // Crear cámara temporal en perspectiva exacta del participante sentado + esfera respiratoria idéntica
                GameObject camGo = new GameObject("_TempCaptureCam");
                camGo.transform.position = ArtEvalAppController.SeatedEyePosition;
                camGo.transform.rotation = Quaternion.identity;
                Camera cam = camGo.AddComponent<Camera>();
                cam.fieldOfView = 62f;
                cam.nearClipPlane = 0.08f;
                cam.farClipPlane = 260f;
                cam.clearFlags = CameraClearFlags.Skybox;

                GameObject orbGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orbGo.name = "_TempCaptureOrb";
                orbGo.transform.position = ArtEvalAppController.BreathingOrbPosition;
                Renderer orbRend = orbGo.GetComponent<Renderer>();
                if (orbRend != null)
                {
                    orbRend.sharedMaterial = orbMat;
                    orbRend.shadowCastingMode = ShadowCastingMode.Off;
                    orbRend.receiveShadows = false;
                }
                ArtEvalBreathingOrb orbComp = orbGo.AddComponent<ArtEvalBreathingOrb>();
                orbComp.ApplyStaticEvaluationPose(0.52f);

                // Render 1280x720 screenshot
                RenderToPng(cam, 1280, 720, Path.Combine(screenshotsDir, $"{code}.png"));
                // Render 512x288 thumbnail para menú
                RenderToPng(cam, 512, 288, Path.Combine(thumbsFullDir, $"{code}.png"));

                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(orbGo);

                Debug.Log($"[ArtEvalCapture] {code}: tris={m.totalTriangles:N0}, objs={m.totalGameObjects}, renderers={m.activeRenderers}, mats={m.uniqueMaterials}, tex={m.uniqueTextures} ({m.estimatedTextureMemoryBytes / (1024f * 1024f):F2} MB), drawCallsInst={m.estimatedDrawCallsInstanced}");
            }

            string metricsPath = Path.Combine(projectRoot, "ArtEvaluation", "metrics.json");
            File.WriteAllText(metricsPath, JsonUtility.ToJson(report, true));
            Debug.Log($"[ArtEvalCapture] Métricas guardadas en {metricsPath}");

            AssetDatabase.Refresh();

            // Importar miniaturas como Sprite comprimido para el menú de evaluación
            foreach (string code in codes)
            {
                string assetThumbPath = $"{ThumbnailsAssetRoot}/{code}.png";
                if (AssetImporter.GetAtPath(assetThumbPath) is TextureImporter ti)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.mipmapEnabled = false;
                    ti.maxTextureSize = 512;
                    ti.textureCompression = TextureImporterCompression.Compressed;
                    ti.SaveAndReimport();
                }
            }

            if (updateCatalog)
            {
                ArtEvalScenarioCatalog catalog = ArtEvalSceneBuilder.BuildOrUpdateCatalog();
                ArtEvalSceneBuilder.BuildMenuScene(catalog);
                AssetDatabase.SaveAssets();
            }
        }

        private static void RenderToPng(Camera cam, int width, int height, string outputPath)
        {
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            File.WriteAllBytes(outputPath, tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = prev;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static ScenarioMetrics MeasureScene(string code, Scene scene)
        {
            var m = new ScenarioMetrics
            {
                code = code,
                sceneName = scene.name,
                skyboxMaterial = RenderSettings.skybox != null ? RenderSettings.skybox.name : "None"
            };

            var meshes = new HashSet<Mesh>();
            var mats = new HashSet<Material>();
            var texs = new HashSet<Texture>();
            var packs = new HashSet<string>();
            var instancedGroups = new HashSet<string>();

            int totalObjs = 0;
            int activeRends = 0;
            int lodGroups = 0;
            int totalTris = 0;
            int totalVerts = 0;
            int rawSubmeshDraws = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                totalObjs += root.GetComponentsInChildren<Transform>(true).Length;
                lodGroups += root.GetComponentsInChildren<LODGroup>(true).Length;

                // Para LODGroups contamos solo LOD0 en la cifra de máximo detalle visible (más conservadora)
                var excludedLodRenderers = new HashSet<Renderer>();
                foreach (LODGroup lg in root.GetComponentsInChildren<LODGroup>(true))
                {
                    LOD[] lods = lg.GetLODs();
                    for (int i = 1; i < lods.Length; i++)
                    {
                        foreach (Renderer lr in lods[i].renderers)
                        {
                            if (lr != null) excludedLodRenderers.Add(lr);
                        }
                    }
                }

                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    if (excludedLodRenderers.Contains(r)) continue;

                    activeRends++;
                    Mesh mesh = null;
                    if (r is MeshRenderer)
                    {
                        MeshFilter mf = r.GetComponent<MeshFilter>();
                        if (mf != null) mesh = mf.sharedMesh;
                    }
                    else if (r is SkinnedMeshRenderer smr)
                    {
                        mesh = smr.sharedMesh;
                    }

                    if (mesh != null)
                    {
                        meshes.Add(mesh);
                        totalTris += mesh.triangles.Length / 3;
                        totalVerts += mesh.vertexCount;

                        string meshAssetPath = AssetDatabase.GetAssetPath(mesh);
                        AddPackFromPath(packs, meshAssetPath);
                    }

                    Material[] sharedMats = r.sharedMaterials;
                    int subCount = mesh != null ? Mathf.Max(1, mesh.subMeshCount) : Mathf.Max(1, sharedMats.Length);
                    rawSubmeshDraws += subCount;

                    for (int i = 0; i < sharedMats.Length; i++)
                    {
                        Material mat = sharedMats[i];
                        if (mat == null) continue;
                        mats.Add(mat);

                        string groupKey = (mat.enableInstancing && mesh != null)
                            ? $"INST|{mesh.GetEntityId()}|{mat.GetEntityId()}"
                            : $"RAW|{r.GetEntityId()}|{i}";
                        instancedGroups.Add(groupKey);

                        CollectTexturesFromMaterial(mat, texs, packs);
                    }
                }
            }

            if (RenderSettings.skybox != null)
            {
                mats.Add(RenderSettings.skybox);
                CollectTexturesFromMaterial(RenderSettings.skybox, texs, packs);
            }

            long texMem = 0;
            var resList = new List<string>();
            foreach (Texture t in texs)
            {
                texMem += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
                resList.Add($"{t.name} ({t.width}x{t.height})");
            }

            m.totalGameObjects = totalObjs;
            m.activeRenderers = activeRends;
            m.lodGroups = lodGroups;
            m.totalTriangles = totalTris;
            m.totalVertices = totalVerts;
            m.uniqueMeshes = meshes.Count;
            m.uniqueMaterials = mats.Count;
            m.instancedMaterials = mats.Count(x => x.enableInstancing);
            m.transparentOrCutoutMaterials = mats.Count(x => x.renderQueue >= (int)RenderQueue.AlphaTest && x.renderQueue < (int)RenderQueue.Overlay);
            m.uniqueTextures = texs.Count;
            m.estimatedTextureMemoryBytes = texMem;
            m.textureResolutions = resList.OrderBy(x => x).ToArray();
            m.assetPacksUsed = packs.OrderBy(x => x).ToArray();
            m.estimatedDrawCallsNoBatching = rawSubmeshDraws + 1;
            m.estimatedDrawCallsInstanced = instancedGroups.Count + 1;
            return m;
        }

        private static void CollectTexturesFromMaterial(Material mat, HashSet<Texture> texs, HashSet<string> packs)
        {
            Shader s = mat.shader;
            if (s == null) return;
            int count = s.GetPropertyCount();
            for (int i = 0; i < count; i++)
            {
                if (s.GetPropertyType(i) == ShaderPropertyType.Texture)
                {
                    Texture t = mat.GetTexture(s.GetPropertyNameId(i));
                    if (t != null)
                    {
                        texs.Add(t);
                        AddPackFromPath(packs, AssetDatabase.GetAssetPath(t));
                    }
                }
            }
        }

        private static void AddPackFromPath(HashSet<string> packs, string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            const string marker = "Assets/_ArtExploration/ImportedAssets/";
            int idx = path.IndexOf(marker, StringComparison.Ordinal);
            if (idx >= 0)
            {
                string rest = path.Substring(idx + marker.Length);
                string[] parts = rest.Split('/');
                if (parts.Length >= 2 && parts[0] == "Skyboxes")
                    packs.Add($"Skyboxes/{parts[1]}");
                else if (parts.Length >= 1)
                    packs.Add(parts[0]);
            }
        }
    }
}
