using KosucuOyunu.Core;
using KosucuOyunu.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KosucuOyunu.UI
{
    /// <summary>
    /// F3 debug overlay: FPS, shadow / post-processing toggles, the flat / Gouraud / per-pixel shading switch
    /// of our Blinn-Phong shader, and the windmill lantern's local vs world position.
    /// </summary>
    public class DebugMenu : MonoBehaviour
    {
        static readonly int ShadingModeId = Shader.PropertyToID("_KO_ShadingMode");
        static readonly string[] ShadingNames = { "Per-pixel (Phong)", "Gouraud (per-vertex)", "Flat (per-face)" };

        public Light sun;
        public Volume postProcessVolume;
        public UniversalAdditionalCameraData gameplayCameraData;

        bool visible;
        int shadingMode;
        float smoothedDeltaTime = 1f / 60f;
        GUIStyle style;

        void Start() => Shader.SetGlobalFloat(ShadingModeId, 0f);

        void Update()
        {
            smoothedDeltaTime = Mathf.Lerp(smoothedDeltaTime, Time.unscaledDeltaTime, 0.05f);

            if (GameInput.ToggleDebug.WasPressedThisFrame()) visible = !visible;
            if (GameInput.DebugShadows.WasPressedThisFrame())
                sun.shadows = sun.shadows == LightShadows.None ? LightShadows.Soft : LightShadows.None;
            if (GameInput.DebugPost.WasPressedThisFrame())
            {
                postProcessVolume.enabled = !postProcessVolume.enabled;
                gameplayCameraData.renderPostProcessing = postProcessVolume.enabled;
            }
            if (GameInput.DebugShading.WasPressedThisFrame())
            {
                shadingMode = (shadingMode + 1) % ShadingNames.Length;
                Shader.SetGlobalFloat(ShadingModeId, shadingMode);
            }
        }

        void OnGUI()
        {
            if (!visible) return;
            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 15, richText = true };

            string text =
                $"<b>DEBUG (F3)</b>\n" +
                $"FPS: {1f / smoothedDeltaTime:0}  ({smoothedDeltaTime * 1000f:0.0} ms)\n" +
                $"F5 Shadows: {(sun.shadows != LightShadows.None ? "ON" : "OFF")}\n" +
                $"F6 Post-processing: {(postProcessVolume.enabled ? "ON" : "OFF")}\n" +
                $"F7 Shading: {ShadingNames[shadingMode]}\n";

            Windmill w = Windmill.Showcase;
            if (w != null)
            {
                text += $"\nWindmill lantern (grandchild)\n" +
                        $"  local: {w.LanternLocalPosition:F2}\n" +
                        $"  world: {w.LanternWorldPosition:F2}";
            }

            GUI.Box(new Rect(10, 140, 380, 190), text, style);
        }
    }
}
