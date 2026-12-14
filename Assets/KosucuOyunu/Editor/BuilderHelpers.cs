using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace KosucuOyunu.EditorTools
{
    /// <summary>Small helpers shared by the scene builders: materials, primitives, particles, UI and keyframe curves.</summary>
    public static class BuilderHelpers
    {
        public const string MaterialFolder = "Assets/KosucuOyunu/Materials";

        // ---------------------------------------------------------------- materials

        public static Material SaveMaterial(Material mat, string name)
        {
            Directory.CreateDirectory(MaterialFolder);
            string path = $"{MaterialFolder}/{name}.mat";
            AssetDatabase.DeleteAsset(path);
            mat.name = name;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>URP Lit (PBR metallic workflow) with optional albedo, normal, metallic/smoothness and AO maps.</summary>
        public static Material Lit(string name, Color color, string albedo = null, string normal = null, string metallicSmoothness = null,
            string occlusion = null, Vector2? tiling = null, float metallic = 0f, float smoothness = 0.4f, Color? emission = null)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (albedo != null) mat.SetTexture("_BaseMap", ProceduralTextures.Load(albedo));
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", ProceduralTextures.Load(normal));
                mat.SetFloat("_BumpScale", 1f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (metallicSmoothness != null)
            {
                mat.SetTexture("_MetallicGlossMap", ProceduralTextures.Load(metallicSmoothness));
                mat.SetFloat("_Smoothness", 1f);   // multiplier of the map's alpha channel
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (occlusion != null)
            {
                mat.SetTexture("_OcclusionMap", ProceduralTextures.Load(occlusion));
                mat.SetFloat("_OcclusionStrength", 1f);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }
            if (emission.HasValue)
            {
                mat.SetColor("_EmissionColor", emission.Value);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            if (tiling.HasValue) mat.SetTextureScale("_BaseMap", tiling.Value);   // _BaseMap_ST tiles every map
            return SaveMaterial(mat, name);
        }

        public static Material BlinnPhong(string name, Color color, string albedo = null, string normal = null, float shininess = 48f,
            Color? specular = null, Color? emission = null, Color? rim = null, Vector2? tiling = null)
        {
            var mat = new Material(Shader.Find("KosucuOyunu/BlinnPhong"));
            mat.SetColor("_BaseColor", color);
            if (albedo != null) mat.SetTexture("_BaseMap", ProceduralTextures.Load(albedo));
            if (normal != null) mat.SetTexture("_NormalMap", ProceduralTextures.Load(normal));
            mat.SetFloat("_Shininess", shininess);
            mat.SetColor("_SpecColor", specular ?? new Color(0.5f, 0.5f, 0.5f));
            mat.SetColor("_EmissionColor", emission ?? Color.black);
            mat.SetColor("_RimColor", rim ?? Color.black);
            if (tiling.HasValue) mat.SetTextureScale("_BaseMap", tiling.Value);
            return SaveMaterial(mat, name);
        }

        public static Material Particle(string name, Color tint)
        {
            var mat = new Material(Shader.Find("KosucuOyunu/ParticleAdditive"));
            mat.SetTexture("_MainTex", ProceduralTextures.Load("Particle_Soft"));
            mat.SetColor("_Tint", tint);
            return SaveMaterial(mat, name);
        }

        // ---------------------------------------------------------------- objects

        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material, bool keepCollider = false, Quaternion? localRotation = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation ?? Quaternion.identity;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        public static GameObject Child(string name, Transform parent, Vector3 localPosition = default, Quaternion? localRotation = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation ?? Quaternion.identity;
            return go;
        }

        /// <summary>Marks an object (and its children) as static scenery: lightmapped, occluder/occludee, batched.</summary>
        public static void MakeStatic(GameObject go, bool lightmapped = true)
        {
            StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic |
                                      StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
            if (lightmapped) flags |= StaticEditorFlags.ContributeGI;
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
                if (t.TryGetComponent(out MeshRenderer r))
                    r.receiveGI = lightmapped ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes;
            }
        }

        public static Light AddLight(string name, Transform parent, LightType type, Color color, float intensity, float range,
            LightmapBakeType bakeType, LightShadows shadows, Vector3 localPosition, Quaternion? localRotation = null, float spotAngle = 60f)
        {
            GameObject go = Child(name, parent, localPosition, localRotation);
            var light = go.AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = spotAngle;
            light.innerSpotAngle = spotAngle * 0.6f;
            light.lightmapBakeType = bakeType;
            light.shadows = shadows;
            return light;
        }

        // ---------------------------------------------------------------- particles

        public static ParticleSystem Particles(string name, Transform parent, Material material, float lifetime, float speed, float size,
            Color color, float rate, float gravity, ParticleSystemShapeType shape, Vector3 shapeScale, bool loop = true, int maxParticles = 300)
        {
            GameObject go = Child(name, parent);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = loop;
            main.playOnAwake = loop;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = rate;

            ParticleSystem.ShapeModule sh = ps.shape;
            sh.shapeType = shape;
            sh.scale = shapeScale;
            sh.radius = 0.3f;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                             new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = gradient;

            ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return ps;
        }

        // ---------------------------------------------------------------- keyframes

        /// <summary>
        /// Curve through the given keys with zero slope at the first and last key (ease-in / ease-out)
        /// and smooth (auto) tangents in between: a non-linear easing curve, as in the Animation window.
        /// </summary>
        public static AnimationCurve EaseCurve(float[] times, float[] values)
        {
            var curve = new AnimationCurve();
            for (int i = 0; i < times.Length; i++) curve.AddKey(new Keyframe(times[i], values[i], 0f, 0f));
            for (int i = 1; i < times.Length - 1; i++) curve.SmoothTangents(i, 0f);
            return curve;
        }

        public static void SetPositionCurves(AnimationClip clip, string path, float[] times, Vector3[] positions)
        {
            string[] props = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z" };
            for (int c = 0; c < 3; c++)
            {
                var values = new float[times.Length];
                for (int k = 0; k < times.Length; k++) values[k] = positions[k][c];
                clip.SetCurve(path, typeof(Transform), props[c], EaseCurve(times, values));
            }
        }

        public static void SetRotationCurves(AnimationClip clip, string path, float[] times, Quaternion[] rotations)
        {
            string[] props = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
            for (int c = 0; c < 4; c++)
            {
                var values = new float[times.Length];
                for (int k = 0; k < times.Length; k++) values[k] = rotations[k][c];
                clip.SetCurve(path, typeof(Transform), props[c], EaseCurve(times, values));
            }
            clip.EnsureQuaternionContinuity();
        }

        // ---------------------------------------------------------------- UI

        public static Canvas UICanvas(string name)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform UIRect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public static TextMeshProUGUI UIText(string name, Transform parent, string text, float fontSize, Vector2 anchor,
            Vector2 position, Vector2 size, TextAlignmentOptions alignment, Color? color = null)
        {
            RectTransform rt = UIRect(name, parent, anchor, position, size);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color ?? Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Image UIPanel(string name, Transform parent, Color color)
        {
            RectTransform rt = UIRect(name, parent, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(rt);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Button UIButton(string label, Transform parent, Vector2 anchor, Vector2 position, UnityAction onClick, UnityAction click)
        {
            RectTransform rt = UIRect(label + "Button", parent, anchor, position, new Vector2(360, 76));
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = new Color(0.1f, 0.12f, 0.2f, 0.9f);
            var button = rt.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.6f, 0.25f);
            colors.pressedColor = new Color(1f, 0.45f, 0.1f);
            button.colors = colors;
            UnityEventTools.AddPersistentListener(button.onClick, click);
            UnityEventTools.AddPersistentListener(button.onClick, onClick);

            TextMeshProUGUI text = UIText("Label", rt, label, 36, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            return button;
        }

        public static UniversalAdditionalCameraData SetupCamera(Camera cam, bool postProcessing)
        {
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = postProcessing;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;   // SMAA
            data.antialiasingQuality = AntialiasingQuality.Medium;
            return data;
        }

        public static Volume GlobalVolume(string name)
        {
            var go = new GameObject(name);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(RenderSetup.ProfilePath);
            return volume;
        }
    }
}
