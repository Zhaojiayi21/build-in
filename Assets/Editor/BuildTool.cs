using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RopeParticleDemo.EditorTools
{
    /// <summary>Builds a standalone Windows demo for submission / verification.</summary>
    public static class BuildTool
    {
        [MenuItem("Tools/Rope & Particle/Build Windows Demo")]
        public static void BuildWindows()
        {
            string output = Path.GetFullPath("Build/RopeParticleDemo.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/RopeParticleDemo.unity" },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("BUILD_RESULT " + report.summary.result + " size=" +
                      report.summary.totalSize + " errors=" + report.summary.totalErrors);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
