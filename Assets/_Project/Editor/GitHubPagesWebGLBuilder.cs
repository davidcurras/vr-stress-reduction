using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using WebXR;

/// <summary>
/// Herramienta de Editor para configurar WebXR (WebGL) y generar el build estático
/// listo para publicación manual en GitHub Pages dentro de la carpeta raíz docs/.
/// </summary>
public static class GitHubPagesWebGLBuilder
{
    private const string WebXRTemplateName = "PROJECT:WebXRPages";
    private const string WebXRSettingsAssetPath = "Assets/XR/Settings/WebXRSettings.asset";
    private const long GitHubMaxFileBytes = 100L * 1024L * 1024L;

    [MenuItem("Project/Build Web for GitHub Pages")]
    public static void BuildWebForGitHubPages()
    {
        bool ok = ExecuteBuild(exitOnFailure: false);
        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog(
                "Build Web for GitHub Pages",
                ok
                    ? "Build WebXR generado correctamente en docs/.\nRevisá la consola para el resumen de tamaño y archivos."
                    : "El build falló. Revisá la consola de Unity para más detalles.",
                "OK");
        }
    }

    public static void ConfigureWebXRSettingsForBatch()
    {
        ConfigureWebXRAndPlayerSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("[GitHubPagesBuilder] WebXR & GitHub Pages WebGL settings saved.");
    }

    public static void BuildWebForGitHubPagesBatch()
    {
        bool ok = ExecuteBuild(exitOnFailure: true);
        if (!ok)
        {
            EditorApplication.Exit(1);
        }
    }

    private static bool ExecuteBuild(bool exitOnFailure)
    {
        ConfigureWebXRAndPlayerSettings();
        AssetDatabase.SaveAssets();

        string[] enabledScenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (enabledScenes.Length == 0)
        {
            Debug.LogError("[GitHubPagesBuilder] No hay escenas habilitadas en Build Settings.");
            return false;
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
            scenes = enabledScenes,
            locationPathName = outputDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        Debug.Log($"[GitHubPagesBuilder] Iniciando build WebGL/WebXR en: {outputDir}");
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

        // Archivo .nojekyll requerido por GitHub Pages para servir rutas y archivos sin procesamiento Jekyll.
        string noJekyllPath = Path.Combine(outputDir, ".nojekyll");
        File.WriteAllText(noJekyllPath, string.Empty);

        ValidateOutputForGitHubPages(outputDir);
        return true;
    }

    private static void ConfigureWebXRAndPlayerSettings()
    {
        // 1. WebGL PlayerSettings compatibles con GitHub Pages (sin encabezados HTTP personalizados) y WebXR (Unity 6)
        PlayerSettings.WebGL.template = WebXRTemplateName;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.webAssemblyTable = true;
        PlayerSettings.colorSpace = ColorSpace.Linear;

        // WebXR requiere WebGL 2 (no WebGPU)
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });

        // 2. Configurar WebXRSettings (posición sentada: 'local', URP XRDisplaySubsystem habilitado)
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

        // 3. Asignar WebXRLoader en XR Plug-in Management únicamente para WebGL (sin afectar Android/OpenXR)
        XRGeneralSettingsPerBuildTarget perBuildTarget = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.WebGL) != null
            ? AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset")
            : null;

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
            if (perBuildTarget != null)
            {
                EditorUtility.SetDirty(perBuildTarget);
            }
        }
        else
        {
            Debug.LogWarning("[GitHubPagesBuilder] No se encontró XRGeneralSettings para BuildTargetGroup.WebGL.");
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
                Debug.LogError($"[GitHubPagesBuilder] Archivo supera el límite de 100 MB de GitHub: {file} ({info.Length / (1024f * 1024f):F2} MB)");
            }
        }

        Debug.Log($"[GitHubPagesBuilder] Validación docs/: {files.Length} archivos, total {totalBytes / (1024f * 1024f):F2} MB, mayor archivo: '{largestFile}' ({largestBytes / (1024f * 1024f):F2} MB), bajo 100 MB={!exceededLimit}");
    }
}
