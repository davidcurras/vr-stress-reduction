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

namespace ArtExploration.Editor
{
    /// <summary>
    /// Compila la aplicación independiente de evaluación artística WebXR en Builds/WebXR-ArtEval/
    /// sin sobrescribir docs/ ni alterar las escenas originales en EditorBuildSettings.
    /// </summary>
    public static class ArtEvalWebXRBuilder
    {
        private const string TemplateName = "PROJECT:WebXRArtEval";

        [MenuItem("Project/Build Art Exploration WebXR (Builds/WebXR-ArtEval)")]
        public static void BuildArtExplorationWebXR()
        {
            bool ok = ExecuteBuild(exitOnFailure: false);
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "Build Art Exploration WebXR",
                    ok
                        ? "Build WebXR de evaluación artística generado en Builds/WebXR-ArtEval/."
                        : "El build falló. Revisá la consola de Unity.",
                    "OK");
            }
        }

        public static void BuildArtExplorationWebXRBatch()
        {
            bool ok = ExecuteBuild(exitOnFailure: true);
            if (!ok) EditorApplication.Exit(1);
        }

        private static bool ExecuteBuild(bool exitOnFailure)
        {
            string prevTemplate = PlayerSettings.WebGL.template;

            try
            {
                PlayerSettings.WebGL.template = TemplateName;
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.decompressionFallback = false;
                PlayerSettings.WebGL.webAssemblyTable = true;
                PlayerSettings.colorSpace = ColorSpace.Linear;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });

                EnsureWebXRLoaderAssigned();

                string[] scenes =
                {
                    "Assets/_ArtExploration/Scenes/ArtEval_Menu.unity",
                    "Assets/_ArtExploration/Scenes/ArtEval_A1.unity",
                    "Assets/_ArtExploration/Scenes/ArtEval_A2.unity",
                    "Assets/_ArtExploration/Scenes/ArtEval_A3.unity",
                    "Assets/_ArtExploration/Scenes/ArtEval_B1.unity",
                    "Assets/_ArtExploration/Scenes/ArtEval_B2.unity",
                    "Assets/_ArtExploration/Scenes/ArtEval_B3.unity",
                    "Assets/_ArtExploration/Scenes/ArtEval_C1.unity",
                    "Assets/_ArtExploration/Scenes/ArtEval_C2.unity",
                    "Assets/_ArtExploration/Scenes/ArtEval_C3.unity",
                    "Assets/_ArtExploration/Scenes/ArtEval_D1.unity",
                    "Assets/_ArtExploration/Scenes/ArtEval_D2.unity",
                    "Assets/_ArtExploration/Scenes/ArtEval_D3.unity"
                };

                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string outputDir = Path.Combine(projectRoot, "Builds", "WebXR-ArtEval");
                if (Directory.Exists(outputDir)) Directory.Delete(outputDir, true);
                Directory.CreateDirectory(outputDir);

                var opts = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outputDir,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                };

                Debug.Log($"[ArtEvalWebXRBuilder] Compilando 13 escenas de evaluación en: {outputDir}");
                BuildReport report = BuildPipeline.BuildPlayer(opts);
                BuildSummary sum = report.summary;
                Debug.Log($"[ArtEvalWebXRBuilder] Result={sum.result}, Errors={sum.totalErrors}, Warnings={sum.totalWarnings}, TotalSize={sum.totalSize} bytes, Time={sum.totalTime}");

                foreach (var step in report.steps)
                {
                    foreach (var msg in step.messages)
                    {
                        if (msg.type == LogType.Error || msg.type == LogType.Exception || msg.type == LogType.Warning)
                        {
                            Debug.Log($"[ArtEvalWebXRBuilder][{msg.type}][{step.name}] {msg.content}");
                        }
                    }
                }

                if (sum.result != BuildResult.Succeeded)
                {
                    if (exitOnFailure) EditorApplication.Exit(1);
                    return false;
                }

                LogOutputSizes(outputDir);
                return true;
            }
            finally
            {
                // Restaura la plantilla original para no alterar ProjectSettings.asset innecesariamente
                PlayerSettings.WebGL.template = prevTemplate;
            }
        }

        private static void EnsureWebXRLoaderAssigned()
        {
            XRGeneralSettings webGLXR = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.WebGL);
            if (webGLXR != null && webGLXR.Manager != null)
            {
                XRManagerSettings manager = webGLXR.Manager;
                bool hasLoader = manager.activeLoaders != null && manager.activeLoaders.Any(l => l is WebXRLoader);
                if (!hasLoader)
                {
                    XRPackageMetadataStore.AssignLoader(manager, typeof(WebXRLoader).FullName, BuildTargetGroup.WebGL);
                }
                webGLXR.InitManagerOnStart = true;
            }
        }

        private static void LogOutputSizes(string outputDir)
        {
            var files = Directory.GetFiles(outputDir, "*", SearchOption.AllDirectories);
            long total = 0;
            foreach (string f in files)
            {
                long sz = new FileInfo(f).Length;
                total += sz;
                Debug.Log($"[ArtEvalWebXRBuilder]   {Path.GetRelativePath(outputDir, f)}: {sz / (1024f * 1024f):F2} MB");
            }
            Debug.Log($"[ArtEvalWebXRBuilder] TOTAL build WebXR-ArtEval: {files.Length} archivos, {total / (1024f * 1024f):F2} MB");
        }
    }
}
