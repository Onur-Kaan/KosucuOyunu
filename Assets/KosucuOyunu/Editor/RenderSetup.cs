using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KosucuOyunu.EditorTools
{
    /// <summary>
    /// Project-wide rendering setup: URP asset + renderer, shadow settings, quality levels,
    /// the post-processing profile and the player / WebGL settings.
    /// </summary>
    public static class RenderSetup
    {
        public const string Folder = "Assets/KosucuOyunu/Settings";
        public const string PipelinePath = Folder + "/URP_Pipeline.asset";
        public const string RendererPath = Folder + "/URP_Renderer.asset";
        public const string ProfilePath = Folder + "/PostProcess_Profile.asset";

        [MenuItem("Kosucu/0 Setup Render Pipeline")]
        public static void Setup()
        {
            Directory.CreateDirectory(Folder);
            UniversalRenderPipelineAsset pipeline = CreatePipeline();

            GraphicsSettings.defaultRenderPipeline = pipeline;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, false);

            CreatePostProcessProfile();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
        }

        static UniversalRenderPipelineAsset CreatePipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (pipeline == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(rendererData, RendererPath);
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            // Private serialized fields are set through SerializedObject (same as editing them in the Inspector).
            var so = new SerializedObject(pipeline);
            so.FindProperty("m_SupportsHDR").boolValue = true;
            so.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            so.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
            so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 6;
            so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            // 5 tunnel spot lights cast shadows at the same time: a 2048 atlas fits them at 512 each.
            so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 2048;
            so.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue = 512;
            so.FindProperty("m_ShadowDistance").floatValue = 70f;
            so.FindProperty("m_ShadowCascadeCount").intValue = 2;
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            // Global bias defaults; the sun overrides them with tuned per-light values.
            so.FindProperty("m_ShadowDepthBias").floatValue = 1f;
            so.FindProperty("m_ShadowNormalBias").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var rd = new SerializedObject(rendererData);
            rd.FindProperty("m_RenderingMode").intValue = 0;   // Forward: simple, WebGL friendly
            rd.ApplyModifiedPropertiesWithoutUndo();
            return pipeline;
        }

        static void CreatePostProcessProfile()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath) != null) return;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.65f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.28f);
            vignette.smoothness.Override(0.45f);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.15f);
            color.contrast.Override(12f);
            color.saturation.Override(10f);

            foreach (VolumeComponent component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "IBU Computer Graphics";
            PlayerSettings.productName = "Kosucu Adam";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;   // needed on GitHub Pages (no gzip headers)
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
        }
    }
}
