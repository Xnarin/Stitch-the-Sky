#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MagicalGirl2D
{
    public static class WebGLBatchBuilder
    {
        public static void BuildWebGL()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/MagicalGirl2D/Scenes/MagicalGirl2D_AerialCombatTest.unity" },
                locationPathName = "WebGLBuild",
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[WebGLBatchBuilder] Result={summary.result} Errors={summary.totalErrors} Size={summary.totalSize} Time={summary.totalTime.TotalSeconds:F1}s");
            if (summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
