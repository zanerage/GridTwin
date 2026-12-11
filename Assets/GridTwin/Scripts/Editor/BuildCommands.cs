using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GridTwin.Editor
{
    public static class BuildCommands
    {
        #region Constants

        private const string DefaultOutput = "Builds/Windows/GridTwin.exe";
        private const string OutputArgument = "-customBuildPath";
        private const string VersionArgument = "-buildVersion";

        #endregion

        #region Menu

        [MenuItem("GridTwin/Build Windows Player", priority = 20)]
        public static void BuildWindowsFromMenu()
        {
            var report = BuildWindows(DefaultOutput, null);
            EditorUtility.DisplayDialog("GridTwin", $"Build {report.summary.result}: {report.summary.outputPath}", "OK");
        }

        public static void BuildWindowsInBatchMode()
        {
            var report = BuildWindows(ArgumentValue(OutputArgument) ?? DefaultOutput, ArgumentValue(VersionArgument));
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        #endregion

        #region Public API

        public static BuildReport BuildWindows(string outputPath, string version)
        {
            if (!string.IsNullOrWhiteSpace(version))
                PlayerSettings.bundleVersion = version.TrimStart('v', 'V');

            if (!outputPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                outputPath = Path.Combine(outputPath, "GridTwin.exe");

            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
                throw new InvalidOperationException("No scenes in build settings. Run GridTwin > Run Project Setup first.");

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[GridTwin] Build {report.summary.result} v{PlayerSettings.bundleVersion}: {report.summary.outputPath} ({report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors)");
            return report;
        }

        #endregion

        #region Private Methods

        private static string ArgumentValue(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var index = 0; index < args.Length - 1; index++)
            {
                if (string.Equals(args[index], name, StringComparison.OrdinalIgnoreCase))
                    return args[index + 1];
            }

            return null;
        }

        #endregion
    }
}
