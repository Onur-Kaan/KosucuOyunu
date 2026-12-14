using KosucuOyunu.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using static KosucuOyunu.EditorTools.BuilderHelpers;

namespace KosucuOyunu.EditorTools
{
    /// <summary>Builds Assets/KosucuOyunu/Scenes/MainMenu.unity: the idle runner on a lit pedestal plus the start menu.</summary>
    public static class MenuSceneBuilder
    {
        public const string ScenePath = "Assets/KosucuOyunu/Scenes/MainMenu.unity";

        [MenuItem("Kosucu/6 Build Menu Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Sky_Panoramic.mat");
            RenderSettings.ambientMode = AmbientMode.Skybox;

            // Stage
            Material concrete = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Concrete.mat");
            Material lava = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Lava.mat");
            GameObject pedestal = Primitive(PrimitiveType.Cylinder, "Pedestal", null, new Vector3(-2.2f, -0.15f, 0f), new Vector3(2.2f, 0.15f, 2.2f), concrete);
            MakeStatic(pedestal);
            GameObject pool = Primitive(PrimitiveType.Plane, "LavaPool", null, new Vector3(-2.2f, -0.4f, 0f), new Vector3(0.9f, 1f, 0.9f), lava);
            MakeStatic(pool, lightmapped: false);
            Material ground = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Ground_Volcanic.mat");
            GameObject floor = Primitive(PrimitiveType.Plane, "Ground", null, new Vector3(0f, -0.45f, 0f), new Vector3(30f, 1f, 30f), ground);
            MakeStatic(floor, lightmapped: false);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterBuilder.PrefabPath);
            var runner = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            runner.transform.SetPositionAndRotation(new Vector3(-2.2f, 0f, 0f), Quaternion.Euler(0f, 200f, 0f));

            Light key = AddLight("KeySpot", null, LightType.Spot, new Color(1f, 0.85f, 0.7f), 12f, 12f, LightmapBakeType.Realtime, LightShadows.Soft,
                new Vector3(1.5f, 5f, 3f), Quaternion.LookRotation(new Vector3(-1.5f, -4f, -3f)), 45f);
            key.shadowBias = 0.02f;
            AddLight("RimLight", null, LightType.Point, new Color(0.2f, 0.7f, 1f), 4f, 6f, LightmapBakeType.Realtime, LightShadows.None,
                new Vector3(-1.2f, 2.2f, -1.5f));
            AddLight("Fill", null, LightType.Directional, new Color(1f, 0.6f, 0.45f), 0.4f, 0f, LightmapBakeType.Mixed, LightShadows.None,
                Vector3.zero, Quaternion.Euler(20f, 150f, 0f));

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetPositionAndRotation(new Vector3(-1.2f, 1.5f, 4.4f), Quaternion.LookRotation(new Vector3(-0.6f, 1f, 0f) - new Vector3(-1.2f, 1.5f, 4.4f)));
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 45f;
            camGo.AddComponent<AudioListener>();
            SetupCamera(cam, true);
            GlobalVolume("PostProcessVolume");

            // Managers + UI
            var managers = new GameObject("Managers");
            var audio = GameSceneBuilder.CreateAudio(managers.transform);
            var menu = managers.AddComponent<MainMenu>();
            menu.showcaseCharacter = runner.transform;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            Canvas canvas = UICanvas("MenuCanvas");
            Transform c = canvas.transform;
            var left = new Vector2(0f, 0.5f);
            UIText("Title", c, "KOSUCU ADAM", 130, left, new Vector2(120, 300), new Vector2(1100, 170), TextAlignmentOptions.Left, new Color(1f, 0.55f, 0.2f));
            UIText("Subtitle", c, "Runner Man  -  a Computer Graphics course project", 34, left, new Vector2(124, 200), new Vector2(1100, 60),
                TextAlignmentOptions.Left, new Color(1f, 1f, 1f, 0.8f));
            UIButton("Play", c, left, new Vector2(120, 40), menu.Play, audio.PlayClick);
            UIButton("Controls", c, left, new Vector2(120, -60), menu.ToggleControls, audio.PlayClick);
            UIButton("Quit", c, left, new Vector2(120, -160), menu.Quit, audio.PlayClick);

            var panel = UIPanel("ControlsPanel", c, new Color(0.03f, 0.04f, 0.1f, 0.88f));
            panel.rectTransform.anchorMin = new Vector2(0.52f, 0.12f);
            panel.rectTransform.anchorMax = new Vector2(0.95f, 0.88f);
            UIText("Text", panel.transform,
                "<b>HOW TO PLAY</b>\n" +
                "Run the lava track to the finish gate.\n" +
                "Collect coins, avoid barriers and crates.\n\n" +
                "<b>CONTROLS</b>\n" +
                "A / D or Left / Right  -  change lane\n" +
                "Space / W / Up  -  jump\n" +
                "Left mouse  -  shoot a crate (raycast)\n" +
                "C  -  perspective / orthographic camera\n" +
                "Esc / P  -  pause, restart, menu\n" +
                "F3  -  debug panel (F5 shadows, F6 post,\n       F7 flat / Gouraud / per-pixel shading)\n" +
                "Gamepad: D-pad, A, RT, Start",
                32, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 720), TextAlignmentOptions.TopLeft);
            menu.controlsPanel = panel.gameObject;

            var settings = new LightingSettings
            {
                name = "Lighting_Menu", bakedGI = true, realtimeGI = false, mixedBakeMode = MixedLightingMode.IndirectOnly,
                lightmapper = LightingSettings.Lightmapper.ProgressiveCPU, lightmapResolution = 10f, lightmapMaxSize = 512,
                directSampleCount = 32, indirectSampleCount = 128, environmentSampleCount = 64, maxBounces = 2, autoGenerate = false,
            };
            string lightingPath = $"{RenderSetup.Folder}/Lighting_Menu.lighting";
            AssetDatabase.DeleteAsset(lightingPath);
            AssetDatabase.CreateAsset(settings, lightingPath);
            Lightmapping.lightingSettings = settings;

            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
