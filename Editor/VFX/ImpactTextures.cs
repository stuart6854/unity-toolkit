using System;
using System.IO;
using StuMillman.Toolkit.Editor.ProjectSetup;
using UnityEditor;
using UnityEngine;

namespace StuMillman.Toolkit.Editor.VFX
{
    /// <summary>Generates the chunk particle texture and the decal textures (bullet hole, scorch, blood splat).</summary>
    public static class ImpactTextures
    {
        public const string Chunk = "T_Particle_Chunk";
        public const string BulletHole = "T_Decal_BulletHole";
        public const string Scorch = "T_Decal_Scorch";
        public const string BloodSplat = "T_Decal_BloodSplat";

        public static string DecalFolder(ProjectSetupSettings s) => $"{TextureSetup.Folder(s)}/Decals";

        /// <summary>Irregular white rock/shard shape with slight shading; colour comes from the particle system.</summary>
        public static Texture2D EnsureChunk(ProjectSetupSettings s)
        {
            const int size = 64;
            return Write(TextureSetup.Folder(s), Chunk, false, size, size, (u, v) =>
            {
                var d = Radial(u, v, out var angle);
                var edge = 0.62f + 0.28f * Mathf.PerlinNoise(Mathf.Cos(angle) * 1.5f + 3f, Mathf.Sin(angle) * 1.5f + 3f);
                var a = Mathf.Clamp01((edge - d) * size * 0.5f);
                var shade = Mathf.Lerp(0.75f, 1f, Mathf.Clamp01((u + v) * 0.5f + 0.3f));
                return new Color(shade, shade, shade, a);
            });
        }

        /// <summary>Dark hole with a rough, lighter crater rim.</summary>
        public static Texture2D EnsureBulletHole(ProjectSetupSettings s, bool overwrite)
        {
            const int size = 128;
            return Write(DecalFolder(s), BulletHole, overwrite, size, size, (u, v) =>
            {
                var d = Radial(u, v, out var angle);
                var n = Mathf.PerlinNoise(Mathf.Cos(angle) * 3f + 10f, Mathf.Sin(angle) * 3f + 10f);
                var cracks = Mathf.Pow(Mathf.PerlinNoise(angle * 6f, d * 3f), 4f) * 0.35f;
                var rim = 0.55f + n * 0.25f + cracks;
                var alpha = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(rim - 0.25f, rim, d));
                var core = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.3f, d));
                var grey = Mathf.Lerp(0.02f, 0.3f, core);
                return new Color(grey, grey * 0.97f, grey * 0.94f, alpha);
            });
        }

        /// <summary>Soft, noisy black-brown scorch mark.</summary>
        public static Texture2D EnsureScorch(ProjectSetupSettings s, bool overwrite)
        {
            const int size = 256;
            return Write(DecalFolder(s), Scorch, overwrite, size, size, (u, v) =>
            {
                var d = Radial(u, v, out _);
                var n = Fbm(u * 4f + 20f, v * 4f + 20f);
                var alpha = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.2f, 0.95f, d + (n - 0.5f) * 0.5f)) * 0.95f;
                var c = Mathf.Lerp(0.02f, 0.12f, d);
                return new Color(c * 1.1f, c * 0.9f, c * 0.75f, alpha);
            });
        }

        /// <summary>Blood splat with droplets in the given colour (decals can't be tinted, so the colour is baked in).</summary>
        public static Texture2D EnsureBloodSplat(ProjectSetupSettings s, Color blood, bool overwrite)
        {
            const int size = 256;
            var rng = new System.Random(1234);
            var drops = new Vector3[18]; // x, y, radius in UV space centred on 0
            for (var i = 0; i < drops.Length; i++)
            {
                var a = (float)(rng.NextDouble() * Math.PI * 2);
                var r = 0.45f + (float)rng.NextDouble() * 0.45f;
                drops[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.02f + (float)rng.NextDouble() * 0.06f * (1f - r * 0.6f));
            }

            return Write(DecalFolder(s), BloodSplat, overwrite, size, size, (u, v) =>
            {
                var d = Radial(u, v, out _);
                var n = Fbm(u * 3f + 5f, v * 3f + 5f);
                var blob = Mathf.Clamp01((0.45f + (n - 0.5f) * 0.45f - d) * size * 0.25f);

                var p = new Vector2(u * 2f - 1f, v * 2f - 1f);
                var drop = 0f;
                foreach (var dp in drops)
                    drop = Mathf.Max(drop, Mathf.Clamp01((dp.z - Vector2.Distance(p, new Vector2(dp.x, dp.y))) * size * 0.5f));

                var alpha = Mathf.Max(blob, drop) * 0.92f;
                var dark = Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(d * 1.5f)) * Mathf.Lerp(0.85f, 1f, n);
                return new Color(blood.r * dark, blood.g * dark, blood.b * dark, alpha);
            });
        }

        // ---------- Helpers ----------

        static float Radial(float u, float v, out float angle)
        {
            var x = u * 2f - 1f;
            var y = v * 2f - 1f;
            angle = Mathf.Atan2(y, x);
            return Mathf.Sqrt(x * x + y * y);
        }

        static float Fbm(float x, float y)
        {
            var sum = 0f;
            var amp = 0.5f;
            for (var i = 0; i < 4; i++)
            {
                sum += Mathf.PerlinNoise(x, y) * amp;
                x *= 2f;
                y *= 2f;
                amp *= 0.5f;
            }

            return sum / 0.9375f;
        }

        static Texture2D Write(string folder, string name, bool overwrite, int width, int height, Func<float, float, Color> pixel)
        {
            var path = $"{folder}/{name}.png";
#if TOOLKIT_IMAGECONVERSION
            if (overwrite || !File.Exists(path))
            {
                Directory.CreateDirectory(folder);
                var pixels = new Color[width * height];
                for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                    pixels[y * width + x] = pixel((x + 0.5f) / width, (y + 0.5f) / height);

                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                if (AssetImporter.GetAtPath(path) is TextureImporter importer)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = true;
                    importer.alphaSource = TextureImporterAlphaSource.FromInput;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.SaveAndReimport();
                }
            }
#else
            if (!File.Exists(path))
                Debug.LogError("[Toolkit] Generating textures needs the built-in module 'com.unity.modules.imageconversion'.");
#endif
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
