using System.Collections.Generic;
using System.IO;
using System.Linq;
using KosucuOyunu.CameraRig;
using KosucuOyunu.Core;
using KosucuOyunu.Gameplay;
using KosucuOyunu.Player;
using KosucuOyunu.Track;
using KosucuOyunu.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static KosucuOyunu.EditorTools.BuilderHelpers;

namespace KosucuOyunu.EditorTools
{
    /// <summary>
    /// Builds Assets/KosucuOyunu/Scenes/Game.unity from scratch: the Bezier track and its procedural meshes,
    /// scenery for baked lighting, coins and obstacles, the runner, cameras, lights, probes, UI and managers.
    /// Run "Kosucu/Build Everything" to regenerate; everything is deterministic (fixed random seeds).
    /// </summary>
    public static class GameSceneBuilder
    {
        public const string ScenePath = "Assets/KosucuOyunu/Scenes/Game.unity";
        const string PrefabFolder = "Assets/KosucuOyunu/Prefabs";
        const string AnimFolder = "Assets/KosucuOyunu/Animations";
        const string CrateModelPath = "Assets/KosucuOyunu/Models/Crate.fbx";

        const float LaneWidth = 3f;
        const float LavaOffset = 10f;
        const float LampOffset = 5.8f;
        const float TunnelStart = 640f, TunnelEnd = 760f;

        static readonly Color SunColor = new Color(1f, 0.8f, 0.62f);
        static readonly Color LampColor = new Color(1f, 0.72f, 0.42f);

        class Materials
        {
            public Material road, curb, ground, lava, concrete, metal, lampGlow, gold, hazard, crate, hologram, wood, banner, dust, sparkle, sparks, embers, laser;
        }

        [MenuItem("Kosucu/5 Build Game Scene")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            Directory.CreateDirectory(PrefabFolder);
            Directory.CreateDirectory(AnimFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Materials m = CreateMaterials();
            SetupEnvironment(m);
            Light sun = CreateSun();

            BezierSpline spline = CreateTrack(m);
            CreateScenery(spline, m);
            CreateWindmills(spline, m);
            CreatePickupsAndObstacles(spline, m);
            CreateProbes(spline);

            RunnerController runner = CreateRunner(spline, m, out Shooter shooter);
            CreateFinishGate(spline, runner, m);
            Camera mainCam = CreateCameras(runner, shooter, out IntroCamera intro, out Camera minimapCam);
            Volume volume = GlobalVolume("PostProcessVolume");

            HUD hud = CreateHud(runner, out GameManager game, minimapCam);
            game.runner = runner;
            game.hud = hud;
            game.intro = intro;
            game.coinSparkle = Particles("CoinSparkle", game.transform, m.sparkle, 0.5f, 5f, 0.25f, new Color(1f, 0.85f, 0.3f), 0f, 0.5f,
                ParticleSystemShapeType.Sphere, Vector3.one, loop: false);
            game.breakSparks = Particles("CrateSparks", game.transform, m.sparks, 0.7f, 9f, 0.3f, new Color(1f, 0.6f, 0.2f), 0f, 1.5f,
                ParticleSystemShapeType.Sphere, Vector3.one, loop: false);

            var debug = game.gameObject.AddComponent<DebugMenu>();
            debug.sun = sun;
            debug.postProcessVolume = volume;
            debug.gameplayCameraData = mainCam.GetUniversalAdditionalCameraData();

            Lightmapping.lightingSettings = LightingAsset("Lighting_Game");
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // ---------------------------------------------------------------- materials & environment

        static Materials CreateMaterials()
        {
            var m = new Materials
            {
                road = Lit("Road_PBR", Color.white, "Road_Albedo", "Road_Normal", "Road_MetallicSmoothness", "Road_AO"),
                curb = Lit("Curb", new Color(0.9f, 0.2f, 0.15f), "Checker", tiling: new Vector2(2f, 2f), smoothness: 0.5f),
                ground = Lit("Ground_Volcanic", Color.white, "Ground_Perlin", "Ground_Normal", tiling: new Vector2(120f, 120f), smoothness: 0.15f),
                concrete = Lit("Concrete", new Color(0.55f, 0.53f, 0.55f), "Road_Albedo", "Road_Normal", tiling: new Vector2(0.5f, 1f), smoothness: 0.25f),
                metal = Lit("Metal_Dark", new Color(0.2f, 0.21f, 0.24f), metallic: 0.85f, smoothness: 0.6f),
                lampGlow = Lit("Lamp_Glow", Color.black, emission: LampColor * 6f),
                crate = Lit("Crate_PBR", Color.white, "Crate_Albedo", "Crate_Normal", "Crate_MetallicSmoothness"),
                banner = Lit("Finish_Checker", Color.white, "Checker", tiling: new Vector2(8f, 1f)),
                gold = BlinnPhong("Coin_Gold", new Color(1f, 0.74f, 0.2f), shininess: 96f, specular: new Color(1f, 0.9f, 0.6f),
                    emission: new Color(0.35f, 0.2f, 0.02f), rim: new Color(1f, 0.7f, 0.2f)),
                hazard = BlinnPhong("Barrier_Hazard", new Color(1f, 0.8f, 0.1f), "Checker", shininess: 24f, tiling: new Vector2(4f, 1f)),
                wood = BlinnPhong("Windmill_Wood", new Color(0.55f, 0.38f, 0.25f), "Crate_Albedo", "Crate_Normal", shininess: 16f,
                    specular: new Color(0.2f, 0.2f, 0.2f)),
                dust = Particle("Particle_Dust", new Color(1f, 0.6f, 0.35f, 0.35f)),
                sparkle = Particle("Particle_Sparkle", new Color(2f, 1.6f, 0.6f, 1f)),
                sparks = Particle("Particle_Sparks", new Color(3f, 1.4f, 0.4f, 1f)),
                embers = Particle("Particle_Embers", new Color(4f, 1.2f, 0.2f, 1f)),
                laser = Particle("Laser", new Color(0.4f, 2.5f, 4f, 1f)),
            };

            var lava = new Material(Shader.Find("KosucuOyunu/LavaFlow"));
            lava.SetTexture("_NoiseMap", ProceduralTextures.Load("Lava_Noise"));
            lava.SetTextureScale("_NoiseMap", new Vector2(0.45f, 0.12f));
            m.lava = SaveMaterial(lava, "Lava");

            m.hologram = SaveMaterial(new Material(Shader.Find("KosucuOyunu/FresnelHologram")), "Finish_Hologram");
            return m;
        }

        static void SetupEnvironment(Materials m)
        {
            var sky = new Material(Shader.Find("Skybox/Panoramic"));
            sky.SetTexture("_MainTex", ProceduralTextures.Load("Sky_Panoramic"));
            sky.SetFloat("_Mapping", 1f);      // latitude-longitude layout
            sky.SetFloat("_ImageType", 0f);    // 360 degrees
            sky.SetFloat("_Exposure", 1.3f);
            RenderSettings.skybox = SaveMaterial(sky, "Sky_Panoramic");
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.42f, 0.22f, 0.2f);
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 380f;
        }

        static Light CreateSun()
        {
            Light sun = AddLight("Sun", null, LightType.Directional, SunColor, 2.3f, 0f, LightmapBakeType.Mixed, LightShadows.Soft,
                Vector3.zero, Quaternion.Euler(32f, -40f, 0f));
            // Tuned shadow bias: enough depth/normal offset against shadow acne on the long flat road,
            // small enough that thin objects (coins, legs) do not detach from their shadows (Peter Panning).
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;
            sun.GetUniversalAdditionalLightData().usePipelineSettings = false;
            RenderSettings.sun = sun;
            return sun;
        }

        static LightingSettings LightingAsset(string name)
        {
            string path = $"{RenderSetup.Folder}/{name}.lighting";
            AssetDatabase.DeleteAsset(path);
            var settings = new LightingSettings
            {
                name = name,
                bakedGI = true,
                realtimeGI = false,
                mixedBakeMode = MixedLightingMode.IndirectOnly,   // "Baked Indirect": realtime direct + baked bounce light
                lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                lightmapResolution = 2f,
                indirectResolution = 1f,
                lightmapMaxSize = 1024,
                lightmapPadding = 2,
                directSampleCount = 32,
                indirectSampleCount = 128,
                environmentSampleCount = 64,
                maxBounces = 2,
                autoGenerate = false,
            };
            AssetDatabase.CreateAsset(settings, path);
            return settings;
        }

        // ---------------------------------------------------------------- track

        /// <summary>Anchor points every 120 m with a heading change; handles at 1/3 keep the curve C1-continuous.</summary>
        static List<Vector3> TrackPoints()
        {
            float[] turns = { 0f, 18f, -25f, 30f, -10f, -30f, 25f, 0f, -20f, 28f, -15f, 0f };
            const float segment = 120f;
            var points = new List<Vector3> { Vector3.zero };
            Vector3 p = Vector3.zero;
            float heading = 0f;
            foreach (float turn in turns)
            {
                Vector3 dirIn = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
                heading += turn;
                Vector3 dirOut = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
                Vector3 next = p + (dirIn + dirOut).normalized * segment;
                points.Add(p + dirIn * segment / 3f);
                points.Add(next - dirOut * segment / 3f);
                points.Add(next);
                p = next;
            }
            return points;
        }

        static BezierSpline CreateTrack(Materials m)
        {
            var track = new GameObject("Track");
            var spline = track.AddComponent<BezierSpline>();
            spline.points = TrackPoints();
            spline.Rebuild();

            TrackMeshGenerator road = Strip("Road", track.transform, spline, 0f, 9f, true, 0f);
            road.GetComponent<MeshRenderer>().sharedMaterials = new[] { m.road, m.curb };
            road.gameObject.AddComponent<MeshCollider>().sharedMesh = road.GetComponent<MeshFilter>().sharedMesh;
            MakeStatic(road.gameObject);

            foreach (float side in new[] { -1f, 1f })
            {
                TrackMeshGenerator lava = Strip(side < 0 ? "LavaLeft" : "LavaRight", track.transform, spline, side * LavaOffset, 7f, false, -0.35f);
                lava.GetComponent<MeshRenderer>().sharedMaterial = m.lava;
                lava.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                MakeStatic(lava.gameObject, lightmapped: false);
            }

            // Ground plane under everything, sized from the track bounds.
            Bounds b = new Bounds(spline.points[0], Vector3.zero);
            foreach (Vector3 p in spline.points) b.Encapsulate(p);
            float size = Mathf.Max(b.size.x, b.size.z) + 400f;
            GameObject ground = Primitive(PrimitiveType.Plane, "Ground", null, new Vector3(b.center.x, -0.5f, b.center.z),
                new Vector3(size / 10f, 1f, size / 10f), m.ground, keepCollider: true);
            m.ground.SetTextureScale("_BaseMap", new Vector2(size / 16f, size / 16f));
            MakeStatic(ground, lightmapped: false);   // too large for lightmaps: lit by light probes instead
            return spline;
        }

        static TrackMeshGenerator Strip(string name, Transform parent, BezierSpline spline, float offset, float width, bool curbs, float height)
        {
            GameObject go = Child(name, parent);
            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>();
            var generator = go.AddComponent<TrackMeshGenerator>();
            generator.spline = spline;
            generator.lateralOffset = offset;
            generator.width = width;
            generator.withCurbs = curbs;
            generator.surfaceHeight = height;
            Mesh mesh = generator.Build();
            if (curbs) Unwrapping.GenerateSecondaryUVSet(mesh);   // lightmap UVs (UV2)

            string path = $"Assets/KosucuOyunu/Meshes/{name}.asset";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return generator;
        }

        static void Frame(BezierSpline spline, float d, out Vector3 pos, out Vector3 fwd, out Vector3 right, out Quaternion rot)
        {
            spline.GetFrame(d, out pos, out fwd, out right, out Vector3 up);
            rot = Quaternion.LookRotation(fwd, up);
        }

        // ---------------------------------------------------------------- scenery (static, baked)

        static void CreateScenery(BezierSpline spline, Materials m)
        {
            var root = new GameObject("Scenery").transform;
            float length = spline.Length;

            // Street lamps: point lights in Mixed mode (realtime direct light, baked bounce).
            int index = 0;
            for (float d = 20f; d < length - 20f; d += 40f, index++)
            {
                if (d > TunnelStart - 5f && d < TunnelEnd + 5f) continue;
                Frame(spline, d, out Vector3 pos, out _, out Vector3 right, out Quaternion rot);
                float side = index % 2 == 0 ? -1f : 1f;
                GameObject lamp = Child("Lamp", root, pos + right * side * LampOffset, rot);
                MakeStatic(Primitive(PrimitiveType.Cylinder, "Pole", lamp.transform, new Vector3(0f, 2.5f, 0f), new Vector3(0.18f, 2.5f, 0.18f), m.metal));
                MakeStatic(Primitive(PrimitiveType.Cube, "Head", lamp.transform, new Vector3(-side * 0.6f, 5f, 0f), new Vector3(1.4f, 0.2f, 0.5f), m.metal));
                MakeStatic(Primitive(PrimitiveType.Cube, "Glow", lamp.transform, new Vector3(-side * 0.9f, 4.88f, 0f), new Vector3(0.6f, 0.05f, 0.35f), m.lampGlow));
                AddLight("LampLight", lamp.transform, LightType.Point, LampColor, 3f, 12f, LightmapBakeType.Mixed, LightShadows.None,
                    new Vector3(-side * 0.9f, 4.6f, 0f));
            }

            // Arches every 150 m.
            for (float d = 150f; d < length - 100f; d += 150f)
            {
                if (d > TunnelStart - 10f && d < TunnelEnd + 10f) continue;
                Frame(spline, d, out Vector3 pos, out _, out _, out Quaternion rot);
                GameObject arch = Child("Arch", root, pos, rot);
                Primitive(PrimitiveType.Cube, "PillarL", arch.transform, new Vector3(-6f, 3.5f, 0f), new Vector3(1f, 7f, 1f), m.concrete);
                Primitive(PrimitiveType.Cube, "PillarR", arch.transform, new Vector3(6f, 3.5f, 0f), new Vector3(1f, 7f, 1f), m.concrete);
                Primitive(PrimitiveType.Cube, "Beam", arch.transform, new Vector3(0f, 7.3f, 0f), new Vector3(13f, 0.8f, 1.2f), m.concrete);
                MakeStatic(arch);
            }

            // Tunnel: walls + roof every 6 m, lit inside by realtime spot lights with shadows.
            var tunnel = new GameObject("Tunnel").transform;
            tunnel.SetParent(root);
            for (float d = TunnelStart; d <= TunnelEnd; d += 6f)
            {
                Frame(spline, d, out Vector3 pos, out _, out _, out Quaternion rot);
                GameObject ring = Child("Ring", tunnel, pos, rot);
                Primitive(PrimitiveType.Cube, "WallL", ring.transform, new Vector3(-6.1f, 3f, 0f), new Vector3(0.8f, 6.6f, 6.2f), m.concrete, keepCollider: true);
                Primitive(PrimitiveType.Cube, "WallR", ring.transform, new Vector3(6.1f, 3f, 0f), new Vector3(0.8f, 6.6f, 6.2f), m.concrete, keepCollider: true);
                Primitive(PrimitiveType.Cube, "Roof", ring.transform, new Vector3(0f, 6.6f, 0f), new Vector3(13f, 0.8f, 6.2f), m.concrete);
                MakeStatic(ring);
            }
            for (float d = TunnelStart + 8f; d < TunnelEnd; d += 15f)
            {
                Frame(spline, d, out Vector3 pos, out _, out _, out Quaternion rot);
                AddLight("TunnelSpot", tunnel, LightType.Spot, new Color(0.6f, 0.85f, 1f), 45f, 18f, LightmapBakeType.Realtime, LightShadows.Soft,
                    pos + Vector3.up * 6f, rot * Quaternion.Euler(90f, 0f, 0f), 100f);
            }
        }

        /// <summary>Tower (parent) -> Rotor (child) -> Lantern + blades (grandchildren).</summary>
        static void CreateWindmills(BezierSpline spline, Materials m)
        {
            var root = new GameObject("Windmills").transform;
            float[] distances = { 180f, 470f, 840f, 1130f };
            for (int i = 0; i < distances.Length; i++)
            {
                Frame(spline, distances[i], out Vector3 pos, out _, out Vector3 right, out _);
                float side = i % 2 == 0 ? 1f : -1f;
                Vector3 towerPos = pos + right * side * 22f + Vector3.down * 0.5f;
                Quaternion facing = Quaternion.LookRotation(-right * side, Vector3.up);   // rotor faces the track

                GameObject tower = Child("Windmill", root, towerPos, facing);
                var windmill = tower.AddComponent<Windmill>();
                windmill.rotorDegreesPerSecond = 40f + i * 8f;
                GameObject body = Primitive(PrimitiveType.Cylinder, "TowerBody", tower.transform, new Vector3(0f, 6f, 0f), new Vector3(3f, 6f, 3f), m.wood);
                Primitive(PrimitiveType.Cube, "Cabin", body.transform, new Vector3(0f, 0.95f, 0f), new Vector3(1.2f, 0.25f, 1.3f), m.wood);
                MakeStatic(body);

                GameObject rotor = Child("Rotor", tower.transform, new Vector3(0f, 11.5f, 1.9f));
                Primitive(PrimitiveType.Cylinder, "Hub", rotor.transform, Vector3.zero, new Vector3(0.9f, 0.3f, 0.9f), m.metal,
                    localRotation: Quaternion.Euler(90f, 0f, 0f));
                for (int b = 0; b < 4; b++)
                {
                    Quaternion r = Quaternion.Euler(0f, 0f, b * 90f);
                    Primitive(PrimitiveType.Cube, "Blade", rotor.transform, r * new Vector3(0f, 3.6f, 0.1f), new Vector3(0.9f, 6.5f, 0.12f), m.wood, localRotation: r);
                }
                GameObject lantern = Primitive(PrimitiveType.Sphere, "Lantern", rotor.transform, new Vector3(0f, 7.1f, 0.2f), Vector3.one * 0.7f, m.lampGlow);
                AddLight("LanternLight", lantern.transform, LightType.Point, LampColor, 2.5f, 9f, LightmapBakeType.Realtime, LightShadows.None, Vector3.zero);

                windmill.rotor = rotor.transform;
                windmill.lantern = lantern.transform;
            }
        }

        // ---------------------------------------------------------------- gameplay objects

        static void CreatePickupsAndObstacles(BezierSpline spline, Materials m)
        {
            GameObject coinPrefab = CoinPrefab(m);
            GameObject cratePrefab = CratePrefab(m);
            GameObject barrierPrefab = BarrierPrefab(m);

            var coins = new GameObject("Coins").transform;
            var obstacles = new GameObject("Obstacles").transform;
            var rng = new System.Random(7);

            void PlaceCoin(float d, int lane, float h)
            {
                Frame(spline, d, out Vector3 pos, out _, out Vector3 right, out Quaternion rot);
                var coin = (GameObject)PrefabUtility.InstantiatePrefab(coinPrefab, coins);
                coin.transform.SetPositionAndRotation(pos + right * lane * LaneWidth + Vector3.up * h, rot);
            }
            void Place(GameObject prefab, float d, int lane)
            {
                Frame(spline, d, out Vector3 pos, out _, out Vector3 right, out Quaternion rot);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, obstacles);
                go.transform.SetPositionAndRotation(pos + right * lane * LaneWidth, rot);
            }
            void CoinRow(float d, int lane) { for (int k = -2; k <= 2; k++) PlaceCoin(d + k * 3f, lane, 1f); }

            for (float d = 70f; d < spline.Length - 160f; d += 24f)
            {
                int a = rng.Next(-1, 2);
                int b = a == 1 ? -1 : a + 1;
                int c = -(a + b);   // the third lane
                int pattern = rng.Next(5);
                if (d < 130f) pattern = 0;   // warm-up: only coins for the first metres
                switch (pattern)
                {
                    case 0:   // coin row
                        CoinRow(d, a);
                        break;
                    case 1:   // full-width barrier: jump; coins follow the jump arc
                        for (int lane = -1; lane <= 1; lane++) Place(barrierPrefab, d, lane);
                        for (int k = -2; k <= 2; k++) PlaceCoin(d + k * 2.5f, a, 1.2f + 1.6f * Mathf.Cos(k * 0.6f));
                        break;
                    case 2:   // one crate, coins beside it
                        Place(cratePrefab, d, a);
                        CoinRow(d, b);
                        break;
                    case 3:   // two crates, one free lane
                        Place(cratePrefab, d, a);
                        Place(cratePrefab, d, b);
                        CoinRow(d, c);
                        break;
                    default:  // barrier + crate
                        Place(barrierPrefab, d, a);
                        Place(cratePrefab, d, b);
                        CoinRow(d, c);
                        break;
                }
            }
        }

        static GameObject CoinPrefab(Materials m)
        {
            var root = new GameObject("Coin");
            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.6f;
            root.AddComponent<Coin>();
            GameObject disc = Primitive(PrimitiveType.Cylinder, "Disc", root.transform, Vector3.zero, new Vector3(0.8f, 0.06f, 0.8f), m.gold,
                localRotation: Quaternion.Euler(90f, 0f, 0f));
            disc.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            return SavePrefab(root, "Coin");
        }

        /// <summary>Uses the team's Blender crate (Models/Crate.fbx) if it exists, otherwise a cube placeholder.</summary>
        static GameObject CratePrefab(Materials m)
        {
            const float size = 1.5f;
            var root = new GameObject("Crate");
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.mass = 20f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, size * 0.5f, 0f);
            box.size = Vector3.one * size;
            var obstacle = root.AddComponent<Obstacle>();
            obstacle.breakable = true;

            Mesh model = AssetDatabase.LoadAllAssetsAtPath(CrateModelPath).OfType<Mesh>().FirstOrDefault();
            GameObject visual = Child("Model", root.transform, new Vector3(0f, size * 0.5f, 0f));
            if (model != null)
            {
                visual.AddComponent<MeshFilter>().sharedMesh = model;
                float scale = size / Mathf.Max(model.bounds.size.x, model.bounds.size.y, model.bounds.size.z);
                visual.transform.localScale = Vector3.one * scale;
                visual.transform.localPosition -= model.bounds.center * scale;
            }
            else
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visual.AddComponent<MeshFilter>().sharedMesh = cube.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(cube);
                visual.transform.localScale = Vector3.one * size;
            }
            visual.AddComponent<MeshRenderer>().sharedMaterial = m.crate;
            return SavePrefab(root, "Crate");
        }

        static GameObject BarrierPrefab(Materials m)
        {
            var root = new GameObject("Barrier");
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.45f, 0f);
            box.size = new Vector3(2.8f, 0.9f, 0.4f);
            root.AddComponent<Obstacle>();
            Primitive(PrimitiveType.Cube, "Plank", root.transform, new Vector3(0f, 0.65f, 0f), new Vector3(2.8f, 0.45f, 0.18f), m.hazard);
            Primitive(PrimitiveType.Cube, "LegL", root.transform, new Vector3(-1.1f, 0.25f, 0f), new Vector3(0.15f, 0.5f, 0.5f), m.metal);
            Primitive(PrimitiveType.Cube, "LegR", root.transform, new Vector3(1.1f, 0.25f, 0f), new Vector3(0.15f, 0.5f, 0.5f), m.metal);
            return SavePrefab(root, "Barrier");
        }

        static GameObject SavePrefab(GameObject root, string name)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------------------------------------------------------- probes

        static void CreateProbes(BezierSpline spline)
        {
            var positions = new List<Vector3>();
            for (float d = 0f; d <= spline.Length; d += 12f)
            {
                Frame(spline, d, out Vector3 pos, out _, out Vector3 right, out _);
                foreach (float x in new[] { -12f, -4.5f, 0f, 4.5f, 12f })
                foreach (float y in new[] { 0.6f, 3f })
                    positions.Add(pos + right * x + Vector3.up * y);
            }
            var group = new GameObject("LightProbes").AddComponent<LightProbeGroup>();
            group.probePositions = positions.ToArray();

            void ReflectionProbe(string name, float d, Vector3 size)
            {
                Frame(spline, d, out Vector3 pos, out _, out _, out _);
                var probe = new GameObject(name).AddComponent<ReflectionProbe>();
                probe.transform.position = pos + Vector3.up * 3f;
                probe.mode = ReflectionProbeMode.Baked;
                probe.size = size;
                probe.resolution = 128;
                probe.boxProjection = false;
            }
            ReflectionProbe("ReflectionProbe_Start", 30f, new Vector3(80f, 30f, 80f));
            ReflectionProbe("ReflectionProbe_Tunnel", (TunnelStart + TunnelEnd) * 0.5f, new Vector3(30f, 12f, 130f));
            ReflectionProbe("ReflectionProbe_Finish", spline.Length - 40f, new Vector3(80f, 30f, 80f));
        }

        // ---------------------------------------------------------------- runner, gate, cameras

        static RunnerController CreateRunner(BezierSpline spline, Materials m, out Shooter shooter)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterBuilder.PrefabPath);
            var runnerGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var body = runnerGo.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var capsule = runnerGo.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            capsule.height = 1.8f;
            capsule.radius = 0.35f;

            ParticleSystem dust = Particles("DustTrail", runnerGo.transform, m.dust, 0.7f, 1.5f, 0.5f, Color.white, 40f, -0.05f,
                ParticleSystemShapeType.Box, new Vector3(0.6f, 0.05f, 0.3f));
            dust.transform.localPosition = new Vector3(0f, 0.05f, -0.2f);
            foreach (float side in new[] { -1f, 1f })
            {
                ParticleSystem embers = Particles("LavaEmbers", runnerGo.transform, m.embers, 3f, 1.5f, 0.15f, Color.white, 30f, -0.15f,
                    ParticleSystemShapeType.Box, new Vector3(6f, 0.1f, 60f));
                embers.transform.localPosition = new Vector3(side * LavaOffset, -0.3f, 25f);
            }

            var runner = runnerGo.AddComponent<RunnerController>();
            runner.spline = spline;
            runner.animator = runnerGo.GetComponent<Animator>();
            runner.dustTrail = dust;

            GameObject laserGo = Child("Laser", runnerGo.transform);
            var laser = laserGo.AddComponent<LineRenderer>();
            laser.sharedMaterial = m.laser;
            laser.widthMultiplier = 0.08f;
            laser.positionCount = 2;
            laser.useWorldSpace = true;
            laser.shadowCastingMode = ShadowCastingMode.Off;
            laser.enabled = false;

            shooter = runnerGo.AddComponent<Shooter>();
            shooter.laser = laser;
            shooter.muzzle = runnerGo.GetComponentsInChildren<Transform>().First(t => t.name == "LowerArm.R");
            return runner;
        }

        static FinishGate CreateFinishGate(BezierSpline spline, RunnerController runner, Materials m)
        {
            Frame(spline, spline.Length - 6f, out Vector3 pos, out _, out _, out Quaternion rot);
            GameObject gateGo = Child("FinishGate", null, pos, rot);
            GameObject frame = Child("Frame", gateGo.transform);
            Primitive(PrimitiveType.Cube, "PillarL", frame.transform, new Vector3(-6.2f, 4f, 0f), new Vector3(1f, 8f, 1f), m.metal);
            Primitive(PrimitiveType.Cube, "PillarR", frame.transform, new Vector3(6.2f, 4f, 0f), new Vector3(1f, 8f, 1f), m.metal);
            Primitive(PrimitiveType.Cube, "Crossbar", frame.transform, new Vector3(0f, 8.3f, 0f), new Vector3(13.4f, 0.8f, 1f), m.metal);
            Primitive(PrimitiveType.Quad, "Banner", frame.transform, new Vector3(0f, 7.3f, -0.52f), new Vector3(11.4f, 1.2f, 1f), m.banner);
            Primitive(PrimitiveType.Quad, "FinishLine", frame.transform, new Vector3(0f, 0.02f, 0f), new Vector3(9f, 1.5f, 1f), m.banner,
                localRotation: Quaternion.Euler(90f, 0f, 0f));
            MakeStatic(frame);
            Primitive(PrimitiveType.Quad, "EnergyField", gateGo.transform, new Vector3(0f, 3.5f, 0.6f), new Vector3(11.4f, 7f, 1f), m.hologram);

            GameObject doors = Child("Doors", gateGo.transform);
            GameObject left = Child("DoorL", doors.transform, new Vector3(-5.7f, 0f, 0.3f));
            GameObject right = Child("DoorR", doors.transform, new Vector3(5.7f, 0f, 0.3f));
            Primitive(PrimitiveType.Cube, "Leaf", left.transform, new Vector3(2.85f, 2.6f, 0f), new Vector3(5.6f, 5f, 0.2f), m.hazard);
            Primitive(PrimitiveType.Cube, "Leaf", right.transform, new Vector3(-2.85f, 2.6f, 0f), new Vector3(5.6f, 5f, 0.2f), m.hazard);

            // Keyframed door animation with ease-in/ease-out tangents.
            var clip = new AnimationClip { name = "Doors_Open", frameRate = 30f };
            float[] times = { 0f, 1.4f };
            SetRotationCurves(clip, "DoorL", times, new[] { Quaternion.identity, Quaternion.Euler(0f, -100f, 0f) });
            SetRotationCurves(clip, "DoorR", times, new[] { Quaternion.identity, Quaternion.Euler(0f, 100f, 0f) });
            AssetDatabase.CreateAsset(clip, $"{AnimFolder}/Doors_Open.anim");

            var controller = AnimatorController.CreateAnimatorControllerAtPath($"{AnimFolder}/Doors.controller");
            controller.AddParameter("Open", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState closed = sm.AddState("Closed");
            AnimatorState open = sm.AddState("Open");
            open.motion = clip;
            sm.defaultState = closed;
            AnimatorStateTransition t = closed.AddTransition(open);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Open");
            t.hasExitTime = false;
            t.duration = 0f;

            var animator = doors.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            var gate = gateGo.AddComponent<FinishGate>();
            gate.runner = runner;
            gate.doors = animator;
            return gate;
        }

        static Camera CreateCameras(RunnerController runner, Shooter shooter, out IntroCamera intro, out Camera minimap)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 420f;
            cam.useOcclusionCulling = true;
            camGo.AddComponent<AudioListener>();
            SetupCamera(cam, true);
            var follow = camGo.AddComponent<FollowCamera>();
            follow.target = runner;
            shooter.viewCamera = cam;

            // Intro fly-in: keyframes in world space, rotations from LookRotation at each key.
            runner.spline.GetFrame(4f, out Vector3 start, out Vector3 fwd, out Vector3 right, out _);
            Vector3 head = start + Vector3.up * 1.2f;
            Vector3[] positions =
            {
                start + fwd * 45f + right * 10f + Vector3.up * 18f,
                start + right * 12f + fwd * 6f + Vector3.up * 4f,
                start - fwd * 7.5f + Vector3.up * 3.6f,
            };
            Vector3[] lookAt = { head, head, start + fwd * 6f };
            var rotations = new Quaternion[3];
            for (int i = 0; i < 3; i++) rotations[i] = Quaternion.LookRotation(lookAt[i] - positions[i]);
            float[] times = { 0f, 2.2f, 4f };

            var clip = new AnimationClip { name = "Camera_Intro", frameRate = 30f };
            SetPositionCurves(clip, "", times, positions);
            SetRotationCurves(clip, "", times, rotations);
            AssetDatabase.CreateAsset(clip, $"{AnimFolder}/Camera_Intro.anim");
            var controller = AnimatorController.CreateAnimatorControllerAtPath($"{AnimFolder}/Camera_Intro.controller");
            controller.layers[0].stateMachine.AddState("Intro").motion = clip;

            var introGo = new GameObject("IntroCamera");
            introGo.transform.SetPositionAndRotation(positions[0], rotations[0]);
            var introCam = introGo.AddComponent<Camera>();
            introCam.farClipPlane = 420f;
            introCam.enabled = false;
            SetupCamera(introCam, true);
            var animator = introGo.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            intro = introGo.AddComponent<IntroCamera>();
            intro.introCamera = introCam;
            intro.introAnimator = animator;
            intro.gameplayCamera = follow;
            intro.duration = times[2];

            // Minimap: orthographic camera into a Render Texture.
            var rt = new RenderTexture(256, 256, 16) { name = "Minimap_RT" };
            string rtPath = $"{RenderSetup.Folder}/Minimap_RT.renderTexture";
            AssetDatabase.DeleteAsset(rtPath);
            AssetDatabase.CreateAsset(rt, rtPath);
            var mapGo = new GameObject("MinimapCamera");
            minimap = mapGo.AddComponent<Camera>();
            minimap.orthographic = true;
            minimap.orthographicSize = 45f;
            minimap.targetTexture = rt;
            minimap.farClipPlane = 120f;
            minimap.clearFlags = CameraClearFlags.SolidColor;
            minimap.backgroundColor = new Color(0.05f, 0.03f, 0.04f);
            UniversalAdditionalCameraData mapData = SetupCamera(minimap, false);
            mapData.renderShadows = false;
            mapData.antialiasing = AntialiasingMode.None;
            mapGo.AddComponent<MinimapCamera>().target = runner.transform;
            return cam;
        }

        // ---------------------------------------------------------------- UI & managers

        static HUD CreateHud(RunnerController runner, out GameManager game, Camera minimapCam)
        {
            var managers = new GameObject("Managers");
            game = managers.AddComponent<GameManager>();
            AudioManager audio = CreateAudio(managers.transform);

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            Canvas canvas = UICanvas("HUD");
            var hud = canvas.gameObject.AddComponent<HUD>();
            hud.runner = runner;
            Transform c = canvas.transform;
            var topLeft = new Vector2(0f, 1f);
            hud.scoreText = UIText("Score", c, "SCORE 0", 46, topLeft, new Vector2(40, -30), new Vector2(600, 60), TextAlignmentOptions.Left);
            hud.coinText = UIText("Coins", c, "COINS 0", 34, topLeft, new Vector2(40, -90), new Vector2(600, 50), TextAlignmentOptions.Left,
                new Color(1f, 0.82f, 0.3f));

            var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            RectTransform bar = UIRect("Progress", c, new Vector2(0.5f, 1f), new Vector2(0, -42), new Vector2(640, 20));
            var barBg = bar.gameObject.AddComponent<Image>();
            barBg.sprite = sprite;
            barBg.type = Image.Type.Sliced;
            barBg.color = new Color(0f, 0f, 0f, 0.5f);
            RectTransform fill = UIRect("Fill", bar, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(fill);
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.sprite = sprite;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.color = new Color(1f, 0.5f, 0.15f);
            hud.progressFill = fillImage;

            RectTransform map = UIRect("Minimap", c, new Vector2(1f, 1f), new Vector2(-30, -30), new Vector2(260, 260));
            map.gameObject.AddComponent<RawImage>().texture = minimapCam.targetTexture;

            hud.messageText = UIText("Message", c, "", 150, new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1200, 220),
                TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.4f));
            UIText("ControlsHint", c, "A/D or Arrows: change lane   |   Space: jump   |   Left click: shoot crates   |   C: camera   |   Esc: pause   |   F3: debug",
                22, new Vector2(0.5f, 0f), new Vector2(0, 20), new Vector2(1800, 40), TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.7f));

            // Pause panel
            Image pause = UIPanel("PausePanel", c, new Color(0f, 0f, 0f, 0.7f));
            UIText("Title", pause.transform, "PAUSED", 110, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(900, 160), TextAlignmentOptions.Center);
            UIButton("Resume", pause.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), game.TogglePause, audio.PlayClick);
            UIButton("Restart", pause.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), game.Restart, audio.PlayClick);
            UIButton("Main Menu", pause.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -160), game.LoadMenu, audio.PlayClick);
            hud.pausePanel = pause.gameObject;

            // Result panel (game over / finish)
            Image result = UIPanel("ResultPanel", c, new Color(0.05f, 0f, 0.02f, 0.75f));
            hud.resultTitle = UIText("Title", result.transform, "GAME OVER", 120, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(1200, 170),
                TextAlignmentOptions.Center, new Color(1f, 0.6f, 0.25f));
            hud.resultBody = UIText("Body", result.transform, "", 42, new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(1000, 200), TextAlignmentOptions.Center);
            UIButton("Restart", result.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -90), game.Restart, audio.PlayClick);
            UIButton("Main Menu", result.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -190), game.LoadMenu, audio.PlayClick);
            hud.resultPanel = result.gameObject;
            return hud;
        }

        public static AudioManager CreateAudio(Transform parent)
        {
            GameObject go = Child("Audio", parent);
            var audio = go.AddComponent<AudioManager>();
            audio.musicSource = go.AddComponent<AudioSource>();
            audio.musicSource.volume = 0.35f;
            audio.musicSource.playOnAwake = false;
            audio.sfxSource = go.AddComponent<AudioSource>();
            audio.sfxSource.volume = 0.9f;
            audio.sfxSource.playOnAwake = false;
            audio.music = ProceduralAudio.Load("Music_Loop");
            audio.coin = ProceduralAudio.Load("Sfx_Coin");
            audio.jump = ProceduralAudio.Load("Sfx_Jump");
            audio.hit = ProceduralAudio.Load("Sfx_Hit");
            audio.shoot = ProceduralAudio.Load("Sfx_Shoot");
            audio.thud = ProceduralAudio.Load("Sfx_Thud");
            audio.finish = ProceduralAudio.Load("Sfx_Finish");
            audio.click = ProceduralAudio.Load("Sfx_Click");
            return audio;
        }
    }
}
