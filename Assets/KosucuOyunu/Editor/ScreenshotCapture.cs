using System.IO;
using KosucuOyunu.Track;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KosucuOyunu.EditorTools
{
    /// <summary>
    /// Renders the README / slide screenshots and the frames of the README GIF from fixed
    /// viewpoints in the Game scene, so the images are reproducible at full resolution.
    /// Output: docs/images/*.png and Logs/gif_frames/*.png (assembled by Tools/make_gif.py).
    /// </summary>
    public static class ScreenshotCapture
    {
        const string GamePath = "Assets/KosucuOyunu/Scenes/Game.unity";
        const string OutDir = "docs/images";
        const string GifDir = "Logs/gif_frames";   // Temp/ is wiped when the editor quits

        [MenuItem("Kosucu/7  Capture Screenshots")]
        public static void CaptureAll()
        {
            EditorSceneManager.OpenScene(GamePath);
            Directory.CreateDirectory(OutDir);

            var spline = Object.FindFirstObjectByType<BezierSpline>();
            var runner = GameObject.Find("Runner");
            Camera cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            var runClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/KosucuOyunu/Character/Runner_Run.anim");

            // Gameplay views: camera behind the runner, like the follow camera.
            Shoot(cam, spline, runner, runClip, 100f, 0.2f, "run.png");
            Shoot(cam, spline, runner, runClip, 700f, 0.4f, "tunnel.png");
            Shoot(cam, spline, runner, runClip, spline.Length - 40f, 0.1f, "finish.png");
            Shoot(cam, spline, runner, runClip, 1000f, 0.3f, "run2.png");

            // Windmill hierarchy, seen from the track.
            Transform mill = GameObject.Find("Windmills").transform.GetChild(0);
            spline.GetFrame(150f, out Vector3 p, out _, out _, out _);
            cam.transform.position = p + Vector3.up * 4f;
            cam.transform.LookAt(mill.position + Vector3.up * 9f);
            Render(cam, 1600, 900, Path.Combine(OutDir, "windmill.png"));

            // Orthographic top-down view (the C key in game).
            PlaceRunner(spline, runner, runClip, 300f, 0f);
            cam.orthographic = true;
            cam.orthographicSize = 16f;
            cam.transform.SetPositionAndRotation(runner.transform.position + Vector3.up * 40f, Quaternion.LookRotation(Vector3.down, runner.transform.forward));
            Render(cam, 1600, 900, Path.Combine(OutDir, "topdown.png"));
            cam.orthographic = false;

            // Close-up of the Blender crate, once per shading mode (F7 in game).
            Transform crate = FindCrate();
            if (crate != null)
            {
                cam.transform.position = crate.position + crate.forward * -5f + crate.right * 2.5f + Vector3.up * 2.2f;
                cam.transform.LookAt(crate.position + Vector3.up * 0.6f);
                string[] names = { "shading_pixel.png", "shading_gouraud.png", "shading_flat.png" };
                for (int mode = 0; mode < 3; mode++)
                {
                    Shader.SetGlobalFloat("_KO_ShadingMode", mode);
                    Render(cam, 1600, 900, Path.Combine(OutDir, names[mode]));
                }
                Shader.SetGlobalFloat("_KO_ShadingMode", 0);
                File.Copy(Path.Combine(OutDir, "shading_pixel.png"), Path.Combine(OutDir, "crate_shot.png"), true);
            }

            // GIF frames: the runner moving along the curve, the camera following.
            if (Directory.Exists(GifDir)) Directory.Delete(GifDir, true);
            Directory.CreateDirectory(GifDir);
            for (int i = 0; i < 48; i++)
            {
                float d = 180f + i * 1.6f;   // about 24 m/s at 15 fps
                PlaceRunner(spline, runner, runClip, d, i / 15f);
                FollowView(cam, spline, d);
                Render(cam, 640, 360, Path.Combine(GifDir, $"f{i:000}.png"));
            }

            Debug.Log("[Kosucu] Screenshots written to " + OutDir);
        }

        static void Shoot(Camera cam, BezierSpline spline, GameObject runner, AnimationClip clip, float d, float t, string file)
        {
            PlaceRunner(spline, runner, clip, d, t);
            FollowView(cam, spline, d);
            Render(cam, 1600, 900, Path.Combine(OutDir, file));
        }

        static void PlaceRunner(BezierSpline spline, GameObject runner, AnimationClip clip, float d, float t)
        {
            spline.GetFrame(d, out Vector3 pos, out Vector3 fwd, out _, out Vector3 up);
            runner.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(fwd, up));
            if (clip != null) clip.SampleAnimation(runner, t % clip.length);
        }

        /// <summary>Same placement rule as FollowCamera: behind and above, looking a bit ahead.</summary>
        static void FollowView(Camera cam, BezierSpline spline, float d)
        {
            spline.GetFrame(d, out Vector3 pos, out Vector3 fwd, out _, out Vector3 up);
            cam.transform.position = pos - fwd * 7.5f + up * 3.6f;
            cam.transform.LookAt(pos + fwd * 6f + up * 1f, up);
        }

        static Transform FindCrate()
        {
            Transform obstacles = GameObject.Find("Obstacles")?.transform;
            if (obstacles == null) return null;
            foreach (Transform child in obstacles)
                if (child.name.StartsWith("Crate")) return child;
            return null;
        }

        static void Render(Camera cam, int width, int height, string path)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = (float)width / height;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}
