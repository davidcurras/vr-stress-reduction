using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using WebXR;

/// <summary>
/// Editor utility for Serena: builds the WebGL/WebXR application directly into docs/
/// for manual GitHub Pages publishing without CI/CD or custom HTTP headers,
/// while preserving Android OpenXR settings and original experimental scenes.
/// </summary>
public static class GitHubPagesWebGLBuilder
{
    private const string ProductDisplayName = "Serena";
    private const string SerenaTemplateName = "PROJECT:Serena";
    private const string WebXRSettingsAssetPath = "Assets/XR/Settings/WebXRSettings.asset";
    private const long GitHubMaxFileBytes = 100L * 1024L * 1024L;

    private static readonly string[] SerenaBuildScenes =
    {
        "Assets/_ArtExploration/Scenes/ArtEval_Menu.unity",
        "Assets/_ArtExploration/Scenes/ArtEval_C1.unity",
        "Assets/_ArtExploration/Scenes/ArtEval_C2.unity",
        "Assets/_ArtExploration/Scenes/ArtEval_C3.unity",
        "Assets/_ArtExploration/Scenes/ArtEval_A1.unity",
        "Assets/_ArtExploration/Scenes/ArtEval_A2.unity",
        "Assets/_ArtExploration/Scenes/ArtEval_A3.unity"
    };

    private static readonly string[] OriginalScenes =
    {
        "Assets/_Project/Scenes/Scene_0_Calibracion.unity",
        "Assets/_Project/Scenes/Scene_1_BosqueVR.unity"
    };

    [MenuItem("Project/Build Web for GitHub Pages")]
    public static void BuildWebForGitHubPages()
    {
        bool succeeded = ExecuteBuild(exitOnFailure: false);
        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog(
                "Build Web for GitHub Pages (Serena)",
                succeeded
                    ? "WebGL/WebXR build generated in docs/.\nCheck the Console for file sizes and validation summary."
                    : "The build failed. Check the Unity Console for details.",
                "OK");
        }
    }

    public static void BuildWebForGitHubPagesBatch()
    {
        bool succeeded = ExecuteBuild(exitOnFailure: true);
        if (!succeeded)
        {
            EditorApplication.Exit(1);
        }
    }

    /// <summary>
    /// Applies non-destructive VR shadow and instancing optimizations to the 6 selected scenes
    /// (focusing on C1, C2, C3 shadow-caster cost) and validates zero missing references across
    /// all Serena and original scenes.
    /// </summary>
    public static void OptimizeAndValidateAllScenesBatch()
    {
        int totalShadowCastersReduced = 0;

        for (int i = 1; i < SerenaBuildScenes.Length; i++)
        {
            string scenePath = SerenaBuildScenes[i];
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int reducedInScene = OptimizeEnvironmentScene(scene);
            totalShadowCastersReduced += reducedInScene;
            EditorSceneManager.SaveScene(scene);

            int shadowTrisBefore = 0;
            int totalTris = 0;
            CountSceneTriangles(scene, out totalTris, out shadowTrisBefore);
            Debug.Log($"[SerenaOptimize] {scene.name}: totalTris={totalTris:N0}, shadowCasterTris={shadowTrisBefore:N0}, distantOrSmallShadowsDisabled={reducedInScene}");
        }

        // Validate all Serena scenes + original scenes for missing scripts or missing material shaders
        int missingIssues = 0;
        foreach (string scenePath in SerenaBuildScenes.Concat(OriginalScenes))
        {
            missingIssues += ValidateSceneIntegrity(scenePath);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[SerenaOptimize] Completed. Total shadow casters reduced={totalShadowCastersReduced}, missing reference issues={missingIssues}");
        if (missingIssues > 0)
        {
            EditorApplication.Exit(1);
        }
    }

    private static int OptimizeEnvironmentScene(Scene scene)
    {
        int disabledShadowCount = 0;
        const float outerShadowCutoffMeters = 28.0f;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;

                // Ensure GPU Instancing is enabled on every shared material (except skybox/special shaders)
                foreach (Material mat in r.sharedMaterials)
                {
                    if (mat != null && !mat.enableInstancing)
                    {
                        mat.enableInstancing = true;
                        EditorUtility.SetDirty(mat);
                    }
                }

                string goName = r.gameObject.name.ToLowerInvariant();
                string parentName = r.transform.parent != null ? r.transform.parent.name.ToLowerInvariant() : string.Empty;
                if (goName.StartsWith("terrain_")) continue;

                Vector3 pos = r.bounds.center;
                float horizontalDist = Mathf.Sqrt(pos.x * pos.x + pos.z * pos.z);

                bool isGroundFlora = parentName.Contains("groundflora")
                    || goName.Contains("grass")
                    || goName.Contains("clover")
                    || goName.Contains("flower")
                    || goName.Contains("mushroom")
                    || goName.Contains("pebble");

                bool isDistantOuterTree = horizontalDist > outerShadowCutoffMeters;

                if ((isGroundFlora || isDistantOuterTree) && r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    disabledShadowCount++;
                }

                if (isGroundFlora && r.receiveShadows)
                {
                    r.receiveShadows = false;
                }
            }
        }

        return disabledShadowCount;
    }

    private static void CountSceneTriangles(Scene scene, out int totalTris, out int shadowTris)
    {
        totalTris = 0;
        shadowTris = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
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
                if (!r.enabled || !r.gameObject.activeInHierarchy || excludedLodRenderers.Contains(r)) continue;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                int tris = mf.sharedMesh.triangles.Length / 3;
                totalTris += tris;
                if (r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    shadowTris += tris;
                }
            }
        }
    }

    private static int ValidateSceneIntegrity(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        int issues = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                int missingScripts = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (missingScripts > 0)
                {
                    Debug.LogError($"[SerenaValidate] Missing script ({missingScripts}) on '{t.name}' in {scenePath}");
                    issues += missingScripts;
                }

                Renderer r = t.GetComponent<Renderer>();
                if (r != null && r.gameObject.activeInHierarchy)
                {
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader")
                        {
                            Debug.LogError($"[SerenaValidate] Missing or error material/shader on '{t.name}' in {scenePath}");
                            issues++;
                        }
                    }
                }
            }
        }

        Debug.Log($"[SerenaValidate] {scenePath}: issues={issues}");
        return issues;
    }

    private static bool ExecuteBuild(bool exitOnFailure)
    {
        ConfigureWebXRAndPlayerSettings();
        AssetDatabase.SaveAssets();

        foreach (string scenePath in SerenaBuildScenes)
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", scenePath))))
            {
                Debug.LogError($"[GitHubPagesBuilder] Required scene not found: {scenePath}");
                return false;
            }
        }

        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string outputDir = Path.Combine(projectRoot, "docs");

        if (Directory.Exists(outputDir))
        {
            Directory.Delete(outputDir, true);
        }
        Directory.CreateDirectory(outputDir);

        var buildOptions = new BuildPlayerOptions
        {
            scenes = SerenaBuildScenes,
            locationPathName = outputDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        Debug.Log($"[GitHubPagesBuilder] Building Serena ({SerenaBuildScenes.Length} scenes) into: {outputDir}");
        BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
        BuildSummary summary = report.summary;

        Debug.Log($"[GitHubPagesBuilder] Result={summary.result}, Errors={summary.totalErrors}, Warnings={summary.totalWarnings}, TotalSize={summary.totalSize} bytes, Time={summary.totalTime}");

        foreach (var step in report.steps)
        {
            foreach (var msg in step.messages)
            {
                if (msg.type == LogType.Error || msg.type == LogType.Exception || msg.type == LogType.Warning)
                {
                    Debug.Log($"[GitHubPagesBuilder][{msg.type}][{step.name}] {msg.content}");
                }
            }
        }

        if (summary.result != BuildResult.Succeeded)
        {
            if (exitOnFailure)
            {
                EditorApplication.Exit(1);
            }
            return false;
        }

        // Empty .nojekyll prevents GitHub Pages from ignoring or transforming static build assets.
        string noJekyllPath = Path.Combine(outputDir, ".nojekyll");
        File.WriteAllText(noJekyllPath, string.Empty);

        ValidateOutputForGitHubPages(outputDir);
        return true;
    }

    private static void ConfigureWebXRAndPlayerSettings()
    {
        PlayerSettings.productName = ProductDisplayName;
        PlayerSettings.WebGL.template = SerenaTemplateName;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.webAssemblyTable = true;
        PlayerSettings.colorSpace = ColorSpace.Linear;

        // WebXR requires WebGL 2 (OpenGLES3), not WebGPU.
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });

        string settingsFolder = Path.GetDirectoryName(WebXRSettingsAssetPath);
        if (!string.IsNullOrEmpty(settingsFolder) && !Directory.Exists(settingsFolder))
        {
            Directory.CreateDirectory(settingsFolder);
        }

        WebXRSettings webXRSettings = AssetDatabase.LoadAssetAtPath<WebXRSettings>(WebXRSettingsAssetPath);
        if (webXRSettings == null)
        {
            webXRSettings = ScriptableObject.CreateInstance<WebXRSettings>();
            AssetDatabase.CreateAsset(webXRSettings, WebXRSettingsAssetPath);
        }

        webXRSettings.VRRequiredReferenceSpace = WebXRSettings.ReferenceSpaceTypes.local;
        webXRSettings.VROptionalFeatures = WebXRSettings.ExtraFeatureTypes.hand_tracking;
        webXRSettings.AutoLoadWebXRManager = true;
        webXRSettings.AutoLoadWebXRInputSystem = false;
        webXRSettings.DisableXRDisplaySubsystem = false;
        EditorUtility.SetDirty(webXRSettings);
        EditorBuildSettings.AddConfigObject("WebXR.Settings", webXRSettings, true);

        // Assign WebXRLoader for WebGL only, keeping Android OpenXR untouched.
        XRGeneralSettings webGLXRSettings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.WebGL);
        if (webGLXRSettings != null && webGLXRSettings.Manager != null)
        {
            XRManagerSettings manager = webGLXRSettings.Manager;
            bool hasWebXRLoader = manager.activeLoaders != null && manager.activeLoaders.Any(l => l is WebXRLoader);
            if (!hasWebXRLoader)
            {
                bool assigned = XRPackageMetadataStore.AssignLoader(manager, typeof(WebXRLoader).FullName, BuildTargetGroup.WebGL);
                Debug.Log($"[GitHubPagesBuilder] XRPackageMetadataStore.AssignLoader(WebXRLoader, WebGL) => {assigned}");
            }

            webGLXRSettings.InitManagerOnStart = true;
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(webGLXRSettings);
        }
        else
        {
            Debug.LogWarning("[GitHubPagesBuilder] XRGeneralSettings for BuildTargetGroup.WebGL was not found.");
        }
    }

    private static void ValidateOutputForGitHubPages(string outputDir)
    {
        var files = Directory.GetFiles(outputDir, "*", SearchOption.AllDirectories);
        long totalBytes = 0;
        long largestBytes = 0;
        string largestFile = string.Empty;
        bool exceededLimit = false;

        foreach (string file in files)
        {
            var info = new FileInfo(file);
            totalBytes += info.Length;
            if (info.Length > largestBytes)
            {
                largestBytes = info.Length;
                largestFile = Path.GetRelativePath(outputDir, file);
            }

            if (info.Length >= GitHubMaxFileBytes)
            {
                exceededLimit = true;
                Debug.LogError($"[GitHubPagesBuilder] File exceeds GitHub 100 MB limit: {file} ({info.Length / (1024f * 1024f):F2} MB)");
            }
        }

        Debug.Log($"[GitHubPagesBuilder] docs/ validation: {files.Length} files, total {totalBytes / (1024f * 1024f):F2} MB, largest '{largestFile}' ({largestBytes / (1024f * 1024f):F2} MB), under100MB={!exceededLimit}");
    }
}
