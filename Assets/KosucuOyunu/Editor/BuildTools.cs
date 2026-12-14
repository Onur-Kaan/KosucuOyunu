using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KosucuOyunu.EditorTools
{
    /// <summary>
    /// One-click (or command-line) pipeline: generate assets, build both scenes, bake lighting and
    /// occlusion culling, and produce the WebGL (docs/) and Windows builds.
    /// Command line: Unity.exe -batchmode -quit -projectPath . -executeMethod KosucuOyunu.EditorTools.BuildTools.BuildEverything
    /// </summary>
    public static class BuildTools
    {
        static readonly string[] Scenes = { MenuSceneBuilder.ScenePath, GameSceneBuilder.ScenePath };

        [MenuItem("Kosucu/Build Everything (assets + scenes + bake)")]
        public static void BuildEverything()
        {
            RenderSetup.Setup();
            ProceduralTextures.GenerateAll();
            ProceduralAudio.GenerateAll();
            CharacterBuilder.Build();
            GameSceneBuilder.Build();
            MenuSceneBuilder.Build();
            EditorBuildSettings.scenes = Array.ConvertAll(Scenes, s => new EditorBuildSettingsScene(s, true));
            AssetDatabase.SaveAssets();
            BakeAll();
        }

        [MenuItem("Kosucu/7 Bake Lighting + Occlusion")]
        public static void BakeAll()
        {
            foreach (string path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Debug.Log($"[Kosucu] Baking lighting for {path}");
                if (!Lightmapping.Bake()) throw new Exception("Lightmap bake failed for " + path);
                if (path == GameSceneBuilder.ScenePath)
                {
                    // Occlusion culling: the tunnel walls and arches hide what is behind them.
                    StaticOcclusionCulling.smallestOccluder = 4f;
                    StaticOcclusionCulling.smallestHole = 0.25f;
                    StaticOcclusionCulling.backfaceThreshold = 100f;
                    StaticOcclusionCulling.Compute();
                }
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Kosucu/Build WebGL (docs)")]
        public static void BuildWebGL() => Build(BuildTarget.WebGL, "docs");

        [MenuItem("Kosucu/Build Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "WindowsBuild/KosucuAdam.exe");

        static void Build(BuildTarget target, string location)
        {
            RenderSetup.Setup();   // make sure pipeline and player settings are current
            // Only remove the old player files: docs/ also holds the slides and screenshots.
            if (target == BuildTarget.WebGL && Directory.Exists(Path.Combine(location, "Build")))
                Directory.Delete(Path.Combine(location, "Build"), true);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = location,
                target = target,
                options = BuildOptions.None,
            });
            Debug.Log($"[Kosucu] Build {target}: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalTime}");
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + target);
        }
    }
}
