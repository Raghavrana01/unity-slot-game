using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace SlotGame.EditorTools
{
    /// <summary>Builds the game into Build/WebGL, from the menu or the command line.</summary>
    public static class WebGLBuilder
    {
        private const string OutputFolder = "Build/WebGL";

        [MenuItem("Slot Game/Build WebGL")]
        public static void Build()
        {
            // The fallback lets the compressed build run on any plain web server, GitHub Pages included.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;

            // A page of our own that keeps the game 16:9 and as large as the window allows.
            PlayerSettings.WebGL.template = "PROJECT:Jackpot";

            BuildReport report = BuildPipeline.BuildPlayer(
                EditorBuildSettings.scenes, OutputFolder, BuildTarget.WebGL, BuildOptions.None);

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"WebGL build failed with {report.summary.totalErrors} errors.");
            }
        }
    }
}
