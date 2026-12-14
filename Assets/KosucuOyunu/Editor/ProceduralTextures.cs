using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KosucuOyunu.EditorTools
{
    /// <summary>
    /// Generates every texture of the project from code (no image files from the internet):
    /// tileable Perlin noise, stone tiles with PBR maps, wood for the crate, a checkerboard,
    /// a panoramic skybox and a soft particle sprite. PNGs are written to Assets/KosucuOyunu/Textures.
    /// </summary>
    public static class ProceduralTextures
    {
        public const string Folder = "Assets/KosucuOyunu/Textures";

        enum Kind { Color, Linear, Normal, Sky }

        [MenuItem("Kosucu/1 Generate Textures")]
        public static void GenerateAll()
        {
            Directory.CreateDirectory(Folder);
            RoadTiles();
            Ground();
            Lava();
            Checker();
            Crate();
            Fabric();
            Particle();
            Sky();
            AssetDatabase.Refresh();
        }

        public static Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name}.png");

        // ---------------------------------------------------------------- noise

        /// <summary>Gradient (Perlin) noise that repeats every <paramref name="period"/> cells, in [0,1].</summary>
        public static float Perlin(float x, float y, int period)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            float Grad(int ix, int iy, float dx, float dy)
            {
                ix = ((ix % period) + period) % period;   // wrap the lattice -> tileable
                iy = ((iy % period) + period) % period;
                int h = Hash(ix, iy);
                float angle = h / 256f * Mathf.PI * 2f;
                return Mathf.Cos(angle) * dx + Mathf.Sin(angle) * dy;
            }
            float u = Fade(fx), v = Fade(fy);
            float a = Mathf.Lerp(Grad(x0, y0, fx, fy), Grad(x0 + 1, y0, fx - 1f, fy), u);
            float b = Mathf.Lerp(Grad(x0, y0 + 1, fx, fy - 1f), Grad(x0 + 1, y0 + 1, fx - 1f, fy - 1f), u);
            return Mathf.Clamp01(Mathf.Lerp(a, b, v) * 0.75f + 0.5f);
        }

        /// <summary>Fractal sum of tileable Perlin octaves (fBm), in [0,1].</summary>
        public static float Fbm(float u, float v, int basePeriod, int octaves)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int period = basePeriod;
            for (int i = 0; i < octaves; i++)
            {
                sum += Perlin(u * period, v * period, period) * amp;
                norm += amp;
                amp *= 0.5f;
                period *= 2;
            }
            return sum / norm;
        }

        /// <summary>GLSL-style smoothstep: 0 below edge0, 1 above edge1, smooth in between.
        /// (Unity's Mathf.SmoothStep interpolates between its first two arguments instead.)</summary>
        static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

        static int Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) & 255;
            }
        }

        // ---------------------------------------------------------------- textures

        /// <summary>Stone slabs (2x2 per tile) with grout: albedo, normal, metallic/smoothness and AO.</summary>
        static void RoadTiles()
        {
            const int size = 512;
            var height = new float[size * size];
            var albedo = new Color[size * size];
            var mask = new Color[size * size];
            var ao = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size, v = (float)y / size;
                float cu = Mathf.Repeat(u * 2f, 1f), cv = Mathf.Repeat(v * 2f, 1f);
                float edge = Mathf.Min(Mathf.Min(cu, 1f - cu), Mathf.Min(cv, 1f - cv));   // distance to slab border
                float slab = Smooth(0.012f, 0.04f, edge);                           // 0 grout -> 1 slab
                float detail = Fbm(u, v, 8, 5);
                int cell = (int)(u * 2f) + (int)(v * 2f) * 2;
                float tint = 0.85f + 0.15f * Mathf.Sin(cell * 2.3f);

                int i = y * size + x;
                height[i] = slab * (0.8f + 0.2f * detail);
                Color stone = Color.Lerp(new Color(0.48f, 0.47f, 0.5f), new Color(0.72f, 0.68f, 0.64f), detail) * tint;
                albedo[i] = Color.Lerp(new Color(0.08f, 0.07f, 0.07f), stone, slab);
                mask[i] = new Color(0f, 0f, 0f, Mathf.Lerp(0.05f, 0.18f + detail * 0.15f, slab));   // R metallic, A smoothness
                float occlusion = Mathf.Lerp(0.45f, 1f, Smooth(0f, 0.06f, edge));
                ao[i] = new Color(occlusion, occlusion, occlusion, 1f);
            }
            Save("Road_Albedo", albedo, size, Kind.Color);
            Save("Road_Normal", HeightToNormal(height, size, 4f), size, Kind.Normal);
            Save("Road_MetallicSmoothness", mask, size, Kind.Linear);
            Save("Road_AO", ao, size, Kind.Linear);
        }

        /// <summary>Volcanic ground: two-colour ramp driven by fBm Perlin noise.</summary>
        static void Ground()
        {
            const int size = 512;
            var albedo = new Color[size * size];
            var height = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = Fbm((float)x / size, (float)y / size, 4, 6);
                int i = y * size + x;
                height[i] = n;
                albedo[i] = Color.Lerp(new Color(0.12f, 0.09f, 0.08f), new Color(0.42f, 0.24f, 0.16f), Smooth(0.35f, 0.7f, n));
            }
            Save("Ground_Perlin", albedo, size, Kind.Color);
            Save("Ground_Normal", HeightToNormal(height, size, 6f), size, Kind.Normal);
        }

        static void Lava()
        {
            const int size = 256;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = Fbm((float)x / size, (float)y / size, 4, 5);
                px[y * size + x] = new Color(n, n, n, 1f);
            }
            Save("Lava_Noise", px, size, Kind.Linear);
        }

        static void Checker()
        {
            const int size = 64;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = ((x / 32) + (y / 32)) % 2 == 0 ? Color.white : new Color(0.08f, 0.08f, 0.08f);
            Save("Checker", px, size, Kind.Color);
        }

        /// <summary>Wooden planks with a metal frame, for the crate model.</summary>
        static void Crate()
        {
            const int size = 512;
            var albedo = new Color[size * size];
            var mask = new Color[size * size];
            var height = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size, v = (float)y / size;
                float border = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                bool frame = border < 0.08f;
                float plank = Mathf.Repeat(v * 4f, 1f);
                float gap = Smooth(0f, 0.04f, Mathf.Min(plank, 1f - plank));
                float grain = Fbm(u * 0.25f, v, 4, 4);
                float rings = Mathf.Sin((u * 40f + grain * 6f)) * 0.5f + 0.5f;

                int i = y * size + x;
                Color wood = Color.Lerp(new Color(0.35f, 0.2f, 0.09f), new Color(0.62f, 0.4f, 0.2f), rings * 0.6f + grain * 0.4f) * Mathf.Lerp(0.4f, 1f, gap);
                Color metal = Color.Lerp(new Color(0.25f, 0.26f, 0.28f), new Color(0.55f, 0.56f, 0.58f), grain);
                albedo[i] = frame ? metal : wood;
                mask[i] = frame ? new Color(1f, 0f, 0f, 0.55f) : new Color(0f, 0f, 0f, 0.2f + grain * 0.15f);
                height[i] = frame ? 1f : 0.6f * gap + 0.05f * rings;
            }
            Save("Crate_Albedo", albedo, size, Kind.Color);
            Save("Crate_Normal", HeightToNormal(height, size, 5f), size, Kind.Normal);
            Save("Crate_MetallicSmoothness", mask, size, Kind.Linear);
        }

        /// <summary>Light fabric weave for the runner's suit (tinted by vertex colour in the shader).</summary>
        static void Fabric()
        {
            const int size = 256;
            var albedo = new Color[size * size];
            var height = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float weave = (Mathf.Sin(x * 0.8f) * Mathf.Sin(y * 0.8f)) * 0.5f + 0.5f;
                float n = Fbm((float)x / size, (float)y / size, 8, 3);
                float g = 0.82f + 0.1f * weave + 0.08f * n;
                int i = y * size + x;
                albedo[i] = new Color(g, g, g, 1f);
                height[i] = weave * 0.6f + n * 0.4f;
            }
            Save("Fabric_Albedo", albedo, size, Kind.Color);
            Save("Fabric_Normal", HeightToNormal(height, size, 1.5f), size, Kind.Normal);
        }

        static void Particle()
        {
            const int size = 64;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.5f);
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
            Save("Particle_Soft", px, size, Kind.Color);
        }

        /// <summary>Equirectangular (lat-long) dusk sky: gradient, sun glow, fBm clouds and a mountain silhouette.</summary>
        static void Sky()
        {
            const int w = 2048, h = 1024;
            var px = new Color[w * h];
            Vector3 sunDir = Quaternion.Euler(-8f, 140f, 0f) * Vector3.forward;
            Color zenith = new Color(0.16f, 0.15f, 0.38f);
            Color horizon = new Color(1f, 0.62f, 0.38f);
            Color ground = new Color(0.07f, 0.04f, 0.05f);

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / w, v = (float)y / h;
                float elevation = (v - 0.5f) * Mathf.PI;         // -90..90 degrees
                float azimuth = u * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Sin(azimuth) * Mathf.Cos(elevation), Mathf.Sin(elevation), Mathf.Cos(azimuth) * Mathf.Cos(elevation));

                float mountain = 0.008f + 0.03f * Fbm(u, 0.3f, 6, 4);   // silhouette height above the horizon (in v)
                Color c;
                if (v < 0.5f + mountain)
                {
                    float fade = Mathf.Clamp01((0.5f + mountain - v) * 12f);
                    c = Color.Lerp(new Color(0.55f, 0.3f, 0.3f), ground, fade);
                }
                else
                {
                    float t = Mathf.Pow(Mathf.Clamp01((v - 0.5f) * 2f), 0.55f);
                    c = Color.Lerp(horizon, zenith, t);
                    float sun = Mathf.Max(0f, Vector3.Dot(dir, sunDir));
                    c += new Color(1f, 0.6f, 0.3f) * (Mathf.Pow(sun, 64f) * 1.2f + Mathf.Pow(sun, 6f) * 0.25f);
                    float cloud = Smooth(0.5f, 0.75f, Fbm(u * 1f, v * 0.5f, 8, 5));
                    float band = Mathf.Clamp01(1f - Mathf.Abs(v - 0.62f) * 6f);
                    c = Color.Lerp(c, new Color(0.55f, 0.3f, 0.35f), cloud * band * 0.7f);
                }
                c.a = 1f;
                px[y * w + x] = c;
            }
            Save("Sky_Panoramic", px, w, Kind.Sky, h);
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>Tangent-space normal map from a height field with central differences (wrapping).</summary>
        static Color[] HeightToNormal(float[] height, int size, float strength)
        {
            var px = new Color[size * size];
            float H(int x, int y) => height[((y + size) % size) * size + ((x + size) % size)];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (H(x + 1, y) - H(x - 1, y)) * strength;
                float dy = (H(x, y + 1) - H(x, y - 1)) * strength;
                Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
            return px;
        }

        static void Save(string name, Color[] pixels, int width, Kind kind, int height = -1)
        {
            if (height < 0) height = width;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false, kind != Kind.Color && kind != Kind.Sky);
            tex.SetPixels(pixels);
            tex.Apply();
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = kind == Kind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = kind == Kind.Color || kind == Kind.Sky;
            importer.wrapMode = TextureWrapMode.Repeat;
            if (kind == Kind.Sky)
            {
                // No mip maps on the panorama: mips would show a seam where u wraps from 1 back to 0.
                importer.mipmapEnabled = false;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
            }
            else
            {
                // Trilinear filtering + mip maps + anisotropy: no shimmering on the long, grazing road.
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
            }
            importer.alphaIsTransparency = name.StartsWith("Particle", StringComparison.Ordinal);
            importer.SaveAndReimport();
        }
    }
}
