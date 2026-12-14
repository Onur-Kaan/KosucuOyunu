using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace KosucuOyunu.EditorTools
{
    /// <summary>
    /// Builds the rigged runner character from code:
    ///  - a 16-bone skeleton (Transform hierarchy) and a low-poly skinned mesh (each body part weighted to one bone);
    ///  - bind poses, so the SkinnedMeshRenderer can deform the mesh with the bones;
    ///  - keyframed clips (Idle, Run, Sprint, Jump, Dead) sampled from simple periodic functions;
    ///  - an Animator Controller with an Idle -> Run -> Sprint 1D blend tree plus Jump and Dead states.
    /// </summary>
    public static class CharacterBuilder
    {
        public const string Folder = "Assets/KosucuOyunu/Character";
        public const string PrefabPath = Folder + "/Runner.prefab";

        struct BoneDef
        {
            public string name, parent;
            public Vector3 head;   // model-space position of the joint
            public BoneDef(string name, string parent, float x, float y, float z) { this.name = name; this.parent = parent; head = new Vector3(x, y, z); }
        }

        struct PartDef
        {
            public string bone;
            public Vector3 center, size;
            public Color color;
            public PartDef(string bone, Vector3 center, Vector3 size, Color color) { this.bone = bone; this.center = center; this.size = size; this.color = color; }
        }

        static readonly BoneDef[] Bones =
        {
            new BoneDef("Hips", null, 0f, 0.95f, 0f),
            new BoneDef("Spine", "Hips", 0f, 1.10f, 0f),
            new BoneDef("Chest", "Spine", 0f, 1.30f, 0f),
            new BoneDef("Neck", "Chest", 0f, 1.55f, 0f),
            new BoneDef("Head", "Neck", 0f, 1.62f, 0f),
            new BoneDef("UpperArm.L", "Chest", -0.24f, 1.50f, 0f),
            new BoneDef("LowerArm.L", "UpperArm.L", -0.24f, 1.23f, 0f),
            new BoneDef("UpperArm.R", "Chest", 0.24f, 1.50f, 0f),
            new BoneDef("LowerArm.R", "UpperArm.R", 0.24f, 1.23f, 0f),
            new BoneDef("UpperLeg.L", "Hips", -0.1f, 0.92f, 0f),
            new BoneDef("LowerLeg.L", "UpperLeg.L", -0.1f, 0.50f, 0f),
            new BoneDef("Foot.L", "LowerLeg.L", -0.1f, 0.08f, 0f),
            new BoneDef("UpperLeg.R", "Hips", 0.1f, 0.92f, 0f),
            new BoneDef("LowerLeg.R", "UpperLeg.R", 0.1f, 0.50f, 0f),
            new BoneDef("Foot.R", "LowerLeg.R", 0.1f, 0.08f, 0f),
        };

        static readonly Color Suit = new Color(0.12f, 0.14f, 0.22f);
        static readonly Color Armor = new Color(1f, 0.45f, 0.1f);
        static readonly Color Shell = new Color(0.92f, 0.92f, 0.95f);
        static readonly Color Visor = new Color(0.1f, 0.85f, 1f);

        static readonly PartDef[] Parts =
        {
            new PartDef("Hips", new Vector3(0f, 0.98f, 0f), new Vector3(0.32f, 0.16f, 0.2f), Suit),
            new PartDef("Spine", new Vector3(0f, 1.18f, 0f), new Vector3(0.27f, 0.2f, 0.17f), Suit),
            new PartDef("Chest", new Vector3(0f, 1.40f, 0f), new Vector3(0.38f, 0.28f, 0.22f), Armor),
            new PartDef("Chest", new Vector3(0f, 1.40f, -0.15f), new Vector3(0.24f, 0.24f, 0.1f), Suit),
            new PartDef("Neck", new Vector3(0f, 1.58f, 0f), new Vector3(0.09f, 0.08f, 0.09f), Suit),
            new PartDef("Head", new Vector3(0f, 1.73f, 0f), new Vector3(0.22f, 0.24f, 0.24f), Shell),
            new PartDef("Head", new Vector3(0f, 1.75f, 0.12f), new Vector3(0.17f, 0.07f, 0.03f), Visor),
            new PartDef("UpperArm.L", new Vector3(-0.24f, 1.37f, 0f), new Vector3(0.09f, 0.27f, 0.09f), Armor),
            new PartDef("LowerArm.L", new Vector3(-0.24f, 1.08f, 0f), new Vector3(0.08f, 0.30f, 0.08f), Suit),
            new PartDef("UpperArm.R", new Vector3(0.24f, 1.37f, 0f), new Vector3(0.09f, 0.27f, 0.09f), Armor),
            new PartDef("LowerArm.R", new Vector3(0.24f, 1.08f, 0f), new Vector3(0.08f, 0.30f, 0.08f), Suit),
            new PartDef("UpperLeg.L", new Vector3(-0.1f, 0.71f, 0f), new Vector3(0.13f, 0.42f, 0.13f), Suit),
            new PartDef("LowerLeg.L", new Vector3(-0.1f, 0.30f, 0f), new Vector3(0.11f, 0.42f, 0.11f), Armor),
            new PartDef("Foot.L", new Vector3(-0.1f, 0.04f, 0.05f), new Vector3(0.11f, 0.08f, 0.25f), Shell),
            new PartDef("UpperLeg.R", new Vector3(0.1f, 0.71f, 0f), new Vector3(0.13f, 0.42f, 0.13f), Suit),
            new PartDef("LowerLeg.R", new Vector3(0.1f, 0.30f, 0f), new Vector3(0.11f, 0.42f, 0.11f), Armor),
            new PartDef("Foot.R", new Vector3(0.1f, 0.04f, 0.05f), new Vector3(0.11f, 0.08f, 0.25f), Shell),
        };

        [MenuItem("Kosucu/3 Build Character")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);

            // --- skeleton
            var root = new GameObject("Runner");
            var armature = new GameObject("Armature").transform;
            armature.SetParent(root.transform, false);
            var map = new Dictionary<string, Transform>();
            var boneTransforms = new Transform[Bones.Length];
            for (int i = 0; i < Bones.Length; i++)
            {
                BoneDef b = Bones[i];
                var t = new GameObject(b.name).transform;
                Transform parent = b.parent == null ? armature : map[b.parent];
                t.SetParent(parent, false);
                t.position = b.head;   // root sits at the origin, so model space == world space here
                map[b.name] = t;
                boneTransforms[i] = t;
            }

            // --- skinned mesh
            Mesh mesh = BuildMesh(boneTransforms, map);
            AssetDatabase.CreateAsset(mesh, Folder + "/Runner_Mesh.asset");

            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            var smr = body.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = boneTransforms;
            smr.rootBone = map["Hips"];
            smr.localBounds = new Bounds(Vector3.zero, new Vector3(2.5f, 2.5f, 2.5f));
            smr.sharedMaterial = CreateMaterial();

            // --- animation
            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = BuildController(root.transform, map);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
        }

        static Mesh BuildMesh(Transform[] bones, Dictionary<string, Transform> map)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var weights = new List<BoneWeight>();
            var triangles = new List<int>();

            foreach (PartDef part in Parts)
            {
                int boneIndex = Array.IndexOf(bones, map[part.bone]);
                AddBox(part.center, part.size, part.color, boneIndex, vertices, normals, tangents, uvs, colors, weights, triangles);
            }

            var mesh = new Mesh { name = "Runner_Mesh" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.boneWeights = weights.ToArray();

            // Bind pose = inverse of each bone's model-space matrix at rest.
            var bindPoses = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) bindPoses[i] = bones[i].worldToLocalMatrix;
            mesh.bindposes = bindPoses;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Box with 4 vertices per face (hard edges), UVs 0..1 per face, one bone weight.</summary>
        static void AddBox(Vector3 c, Vector3 size, Color color, int bone,
            List<Vector3> v, List<Vector3> n, List<Vector4> tg, List<Vector2> uv, List<Color> col, List<BoneWeight> w, List<int> tri)
        {
            Vector3 e = size * 0.5f;
            Vector3[] faceNormals = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down };
            foreach (Vector3 normal in faceNormals)
            {
                // Two axes spanning the face, as seen from outside: "right" is the viewer's right,
                // so the (0, 2, 1) / (1, 2, 3) triangles are clockwise = front-facing in Unity.
                Vector3 up = Mathf.Abs(normal.y) > 0.5f ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(normal, up);
                int start = v.Count;
                Vector3 centre = c + Vector3.Scale(normal, e);
                Vector3 r = Vector3.Scale(right, e), u = Vector3.Scale(up, e);
                v.Add(centre - r - u); uv.Add(new Vector2(0, 0));
                v.Add(centre + r - u); uv.Add(new Vector2(1, 0));
                v.Add(centre - r + u); uv.Add(new Vector2(0, 1));
                v.Add(centre + r + u); uv.Add(new Vector2(1, 1));
                for (int k = 0; k < 4; k++)
                {
                    n.Add(normal);
                    tg.Add(new Vector4(right.x, right.y, right.z, 1f));
                    col.Add(color);
                    w.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1f });
                }
                tri.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 });
            }
        }

        static Material CreateMaterial()
        {
            var mat = new Material(Shader.Find("KosucuOyunu/BlinnPhong")) { name = "Runner_Mat" };
            mat.SetTexture("_BaseMap", ProceduralTextures.Load("Fabric_Albedo"));
            mat.SetTexture("_NormalMap", ProceduralTextures.Load("Fabric_Normal"));
            mat.SetFloat("_NormalStrength", 0.6f);
            mat.SetFloat("_UseVertexColor", 1f);
            mat.SetFloat("_Shininess", 40f);
            mat.SetColor("_SpecColor", new Color(0.6f, 0.6f, 0.6f));
            mat.SetColor("_RimColor", new Color(0.2f, 0.7f, 1f) * 0.8f);
            mat.SetFloat("_RimPower", 3f);
            AssetDatabase.CreateAsset(mat, Folder + "/Runner_Mat.mat");
            return mat;
        }

        // ---------------------------------------------------------------- animation

        delegate Vector3 Pose(float phase);   // phase in radians, 0..2pi over one clip

        static AnimatorController BuildController(Transform root, Dictionary<string, Transform> map)
        {
            AnimationClip idle = Cycle(root, map, "Idle", 2.4f, true, IdlePose());
            AnimationClip run = Cycle(root, map, "Run", 0.7f, true, RunPose(1f, 9f));
            AnimationClip sprint = Cycle(root, map, "Sprint", 0.5f, true, RunPose(1.35f, 17f));
            AnimationClip jump = Cycle(root, map, "Jump", 0.6f, false, JumpPose());
            AnimationClip dead = Cycle(root, map, "Dead", 0.9f, false, DeadPose());

            var controller = AnimatorController.CreateAnimatorControllerAtPath(Folder + "/Runner.controller");
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(run, 0.5f);
            tree.AddChild(sprint, 1f);
            sm.defaultState = locomotion;

            AnimatorState jumpState = sm.AddState("Jump");
            jumpState.motion = jump;
            AnimatorState deadState = sm.AddState("Dead");
            deadState.motion = dead;

            AnimatorStateTransition toJump = locomotion.AddTransition(jumpState);
            toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
            toJump.hasExitTime = false;
            toJump.duration = 0.08f;

            AnimatorStateTransition land = jumpState.AddTransition(locomotion);
            land.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            land.hasExitTime = true;
            land.exitTime = 0.4f;
            land.duration = 0.12f;

            AnimatorStateTransition die = sm.AddAnyStateTransition(deadState);
            die.AddCondition(AnimatorConditionMode.If, 0f, "Dead");
            die.canTransitionToSelf = false;
            die.duration = 0.1f;
            return controller;
        }

        /// <summary>Samples a pose function into rotation curves (and the hips height) and saves the clip.</summary>
        static AnimationClip Cycle(Transform root, Dictionary<string, Transform> map, string name, float length, bool loop,
            Dictionary<string, Pose> pose)
        {
            const int samples = 16;
            var clip = new AnimationClip { name = "Runner_" + name, frameRate = 30f };
            foreach (KeyValuePair<string, Pose> entry in pose)
            {
                bool isHipsHeight = entry.Key == "Hips.y";
                Transform bone = map[isHipsHeight ? "Hips" : entry.Key];
                string path = AnimationUtility.CalculateTransformPath(bone, root);
                var curves = new AnimationCurve[isHipsHeight ? 3 : 4];
                for (int c = 0; c < curves.Length; c++) curves[c] = new AnimationCurve();

                for (int k = 0; k <= samples; k++)
                {
                    float n = (float)k / samples;
                    float time = n * length;
                    Vector3 value = entry.Value(n * Mathf.PI * 2f);
                    if (isHipsHeight)
                    {
                        Vector3 p = bone.localPosition + new Vector3(0f, value.y, 0f);
                        curves[0].AddKey(time, p.x); curves[1].AddKey(time, p.y); curves[2].AddKey(time, p.z);
                    }
                    else
                    {
                        Quaternion q = Quaternion.Euler(value);
                        curves[0].AddKey(time, q.x); curves[1].AddKey(time, q.y); curves[2].AddKey(time, q.z); curves[3].AddKey(time, q.w);
                    }
                }

                string[] props = isHipsHeight
                    ? new[] { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z" }
                    : new[] { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
                for (int c = 0; c < curves.Length; c++)
                {
                    for (int k = 0; k < curves[c].length; k++) curves[c].SmoothTangents(k, 0f);
                    clip.SetCurve(path, typeof(Transform), props[c], curves[c]);
                }
            }
            clip.EnsureQuaternionContinuity();

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, $"{Folder}/Runner_{name}.anim");
            return clip;
        }

        // Pose functions return Euler angles in degrees (x = pitch). For bones pointing down,
        // a negative X rotation swings the limb forward.

        static Dictionary<string, Pose> IdlePose() => new Dictionary<string, Pose>
        {
            ["Hips.y"] = p => new Vector3(0f, Mathf.Sin(p) * 0.008f, 0f),
            ["Chest"] = p => new Vector3(2f * Mathf.Sin(p), 0f, 0f),
            ["Head"] = p => new Vector3(-2f * Mathf.Sin(p), 4f * Mathf.Sin(p * 0.5f), 0f),
            ["UpperArm.L"] = p => new Vector3(0f, 0f, -6f - 2f * Mathf.Sin(p)),
            ["UpperArm.R"] = p => new Vector3(0f, 0f, 6f + 2f * Mathf.Sin(p)),
            ["LowerArm.L"] = _ => new Vector3(-12f, 0f, 0f),
            ["LowerArm.R"] = _ => new Vector3(-12f, 0f, 0f),
        };

        static Dictionary<string, Pose> RunPose(float amp, float lean) => new Dictionary<string, Pose>
        {
            ["Hips.y"] = p => new Vector3(0f, -0.04f + 0.035f * Mathf.Cos(p * 2f), 0f),
            ["Spine"] = p => new Vector3(lean + 2f * Mathf.Sin(p * 2f), 0f, 0f),
            ["Chest"] = p => new Vector3(0f, 8f * amp * Mathf.Sin(p), 0f),
            ["Head"] = _ => new Vector3(-lean * 0.6f, 0f, 0f),
            ["UpperLeg.L"] = p => new Vector3(-35f * amp * Mathf.Sin(p) - 10f, 0f, 0f),
            ["UpperLeg.R"] = p => new Vector3(35f * amp * Mathf.Sin(p) - 10f, 0f, 0f),
            ["LowerLeg.L"] = p => new Vector3(20f + 45f * amp * (0.5f + 0.5f * Mathf.Cos(p + 0.8f)), 0f, 0f),
            ["LowerLeg.R"] = p => new Vector3(20f + 45f * amp * (0.5f - 0.5f * Mathf.Cos(p + 0.8f)), 0f, 0f),
            ["UpperArm.L"] = p => new Vector3(40f * amp * Mathf.Sin(p), 0f, -8f),
            ["UpperArm.R"] = p => new Vector3(-40f * amp * Mathf.Sin(p), 0f, 8f),
            ["LowerArm.L"] = _ => new Vector3(-75f, 0f, 0f),
            ["LowerArm.R"] = _ => new Vector3(-75f, 0f, 0f),
        };

        static Dictionary<string, Pose> JumpPose() => new Dictionary<string, Pose>
        {
            ["Spine"] = _ => new Vector3(12f, 0f, 0f),
            ["UpperLeg.L"] = _ => new Vector3(-70f, 0f, 0f),
            ["UpperLeg.R"] = _ => new Vector3(-20f, 0f, 0f),
            ["LowerLeg.L"] = _ => new Vector3(95f, 0f, 0f),
            ["LowerLeg.R"] = _ => new Vector3(60f, 0f, 0f),
            ["UpperArm.L"] = _ => new Vector3(-150f, 0f, -15f),
            ["UpperArm.R"] = _ => new Vector3(-150f, 0f, 15f),
            ["LowerArm.L"] = _ => new Vector3(-20f, 0f, 0f),
            ["LowerArm.R"] = _ => new Vector3(-20f, 0f, 0f),
        };

        /// <summary>Falls over backwards; the phase runs 0..2pi once, eased with smoothstep.</summary>
        static Dictionary<string, Pose> DeadPose()
        {
            float Ease(float p) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p / (Mathf.PI * 2f) * 1.4f));
            return new Dictionary<string, Pose>
            {
                ["Hips.y"] = p => new Vector3(0f, -0.75f * Ease(p), 0f),
                ["Hips"] = p => new Vector3(-80f * Ease(p), 0f, 0f),
                ["UpperArm.L"] = p => new Vector3(0f, 0f, -75f * Ease(p)),
                ["UpperArm.R"] = p => new Vector3(0f, 0f, 75f * Ease(p)),
                ["UpperLeg.L"] = p => new Vector3(-25f * Ease(p), 0f, -10f * Ease(p)),
                ["UpperLeg.R"] = p => new Vector3(-10f * Ease(p), 0f, 10f * Ease(p)),
            };
        }
    }
}
