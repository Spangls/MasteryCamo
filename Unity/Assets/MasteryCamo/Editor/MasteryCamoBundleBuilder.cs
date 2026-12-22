using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MasteryCamo.Editor
{
    public static class MasteryCamoBundleBuilder
    {
        private const string ShaderAssetPath = "Assets/MasteryCamo/Shaders/MasteryUberCamo.shader";
        private const string MaterialAssetPath = "Assets/MasteryCamo/Materials/MasteryUberCamo_Default.mat";
        private const string NebulaTexAssetPath = "Assets/MasteryCamo/Textures/mc_nebula_noise.png";
        private const string VeinTexAssetPath = "Assets/MasteryCamo/Textures/mc_veins_voronoi.png";
        private const string BundleName = "masterycamo_shaders.bundle";
        private const int TexSize = 512;

        [MenuItem("Tools/MasteryCamo/Build Shader Bundle")]
        public static void BuildInteractive()
        {
            BuildInternal(interactive: true);
        }

        public static void BuildBatch()
        {
            BuildInternal(interactive: false);
        }

        private static void BuildInternal(bool interactive)
        {
            try
            {
                EnsureDirectory(Path.GetDirectoryName(ShaderAssetPath));
                EnsureDirectory(Path.GetDirectoryName(MaterialAssetPath));
                EnsureDirectory(Path.GetDirectoryName(NebulaTexAssetPath));

                bool texturesGenerated = GenerateSeamlessTextures();
                if (texturesGenerated)
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                ConfigureLinearRepeatTexture(NebulaTexAssetPath);
                ConfigureLinearRepeatTexture(VeinTexAssetPath);

                Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderAssetPath);
                if (shader == null)
                    shader = Shader.Find("MasteryCamo/UberWeaponCamo");

                if (shader == null)
                    throw new InvalidOperationException($"Could not locate shader at '{ShaderAssetPath}'.");

                if (ShaderUtil.ShaderHasError(shader))
                    throw new InvalidOperationException($"Shader '{shader.name}' has compilation errors. Check Editor/Console log.");

                Material defaultMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialAssetPath);
                if (defaultMat == null)
                {
                    defaultMat = new Material(shader);
                    AssetDatabase.CreateAsset(defaultMat, MaterialAssetPath);
                }
                else if (defaultMat.shader != shader)
                {
                    defaultMat.shader = shader;
                }

                Texture2D nebulaTex = AssetDatabase.LoadAssetAtPath<Texture2D>(NebulaTexAssetPath);
                Texture2D veinTex = AssetDatabase.LoadAssetAtPath<Texture2D>(VeinTexAssetPath);
                defaultMat.SetTexture("_NoiseTex", nebulaTex);
                defaultMat.SetTexture("_VeinTex", veinTex);
                EditorUtility.SetDirty(defaultMat);
                AssetDatabase.SaveAssets();

                string outputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Assets", "Bundles"));
                Directory.CreateDirectory(outputDir);

                var assetList = new System.Collections.Generic.List<string>();
                string shadersDir = Path.GetFullPath(Path.Combine(Application.dataPath, "MasteryCamo", "Shaders"));
                foreach (string shaderFile in Directory.GetFiles(shadersDir, "*.shader", SearchOption.TopDirectoryOnly))
                {
                    string relPath = "Assets/MasteryCamo/Shaders/" + Path.GetFileName(shaderFile);
                    Shader s = AssetDatabase.LoadAssetAtPath<Shader>(relPath);
                    if (s == null)
                        throw new InvalidOperationException($"Could not load shader at '{relPath}'.");
                    if (ShaderUtil.ShaderHasError(s))
                        throw new InvalidOperationException($"Shader '{s.name}' ({relPath}) has compilation errors. Check Editor/Console log.");
                    assetList.Add(relPath);
                }
                assetList.Add(MaterialAssetPath);
                assetList.Add(NebulaTexAssetPath);
                assetList.Add(VeinTexAssetPath);

                var build = new AssetBundleBuild
                {
                    assetBundleName = BundleName,
                    assetNames = assetList.ToArray()
                };

                AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(
                    outputDir,
                    new[] { build },
                    BuildAssetBundleOptions.ChunkBasedCompression,
                    BuildTarget.StandaloneWindows64);

                if (manifest == null)
                    throw new InvalidOperationException("BuildPipeline.BuildAssetBundles returned null manifest.");

                string bundlePath = Path.Combine(outputDir, BundleName);
                if (!File.Exists(bundlePath) || new FileInfo(bundlePath).Length < 1024)
                    throw new InvalidOperationException($"Expected bundle '{bundlePath}' is missing or empty.");

                Debug.Log($"[MasteryCamo] Built '{bundlePath}' ({new FileInfo(bundlePath).Length} bytes, {assetList.Count} assets).");
                if (interactive)
                    EditorUtility.DisplayDialog("MasteryCamo", $"Built shader bundle:\n{bundlePath}", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MasteryCamo] Bundle build failed: {ex}");
                if (interactive)
                    EditorUtility.DisplayDialog("MasteryCamo Build Failed", ex.Message, "OK");
                else
                    throw;
            }
        }

        [MenuItem("Tools/MasteryCamo/Build Addon Bundles")]
        public static void BuildAddonBundlesInteractive() => BuildAddonBundlesInternal(interactive: true);

        public static void BuildAddonBundlesBatch() => BuildAddonBundlesInternal(interactive: false);

        private static void BuildAddonBundlesInternal(bool interactive)
        {
            string addonsRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "MasteryCamo", "Addons"));
            if (!Directory.Exists(addonsRoot))
            {
                Debug.Log("[MasteryCamo] No Assets/MasteryCamo/Addons directory found; nothing to build.");
                return;
            }

            string outputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Assets", "Bundles", "addons"));
            Directory.CreateDirectory(outputDir);
            var builds = new System.Collections.Generic.List<AssetBundleBuild>();

            foreach (string addonDir in Directory.GetDirectories(addonsRoot))
            {
                string addonName = Path.GetFileName(addonDir);
                var assets = new System.Collections.Generic.List<string>();
                foreach (string file in Directory.GetFiles(addonDir, "*.*", SearchOption.AllDirectories))
                {
                    string ext = Path.GetExtension(file);
                    if (ext.Equals(".meta", StringComparison.OrdinalIgnoreCase) || ext.Equals(".cginc", StringComparison.OrdinalIgnoreCase))
                        continue;

                    string rel = "Assets" + file.Substring(Application.dataPath.Length).Replace('\\', '/');
                    if (ext.Equals(".shader", StringComparison.OrdinalIgnoreCase))
                    {
                        Shader s = AssetDatabase.LoadAssetAtPath<Shader>(rel);
                        if (s != null && ShaderUtil.ShaderHasError(s))
                            throw new InvalidOperationException($"Addon shader '{s.name}' ({rel}) has compilation errors.");
                    }
                    assets.Add(rel);
                }

                if (assets.Count == 0)
                    continue;

                builds.Add(new AssetBundleBuild
                {
                    assetBundleName = addonName.ToLowerInvariant() + ".bundle",
                    assetNames = assets.ToArray()
                });
            }

            if (builds.Count == 0)
                return;

            AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(
                outputDir,
                builds.ToArray(),
                BuildAssetBundleOptions.ChunkBasedCompression,
                BuildTarget.StandaloneWindows64);

            if (manifest == null)
                throw new InvalidOperationException("Addon BuildAssetBundles returned null manifest.");

            Debug.Log($"[MasteryCamo] Built {builds.Count} addon bundle(s) into '{outputDir}'.");
            if (interactive)
                EditorUtility.DisplayDialog("MasteryCamo", $"Built {builds.Count} addon bundle(s).", "OK");
        }

        private static bool GenerateSeamlessTextures()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string nebulaPath = Path.Combine(projectRoot, NebulaTexAssetPath);
            string veinPath = Path.Combine(projectRoot, VeinTexAssetPath);
            bool generated = false;
            if (!File.Exists(nebulaPath))
            {
                GenerateNebulaNoisePng(nebulaPath);
                generated = true;
            }
            if (!File.Exists(veinPath))
            {
                GenerateVoronoiVeinsPng(veinPath);
                generated = true;
            }
            return generated;
        }

        private static void GenerateNebulaNoisePng(string fullPath)
        {
            var pixels = new Color[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                float v = (float)y / TexSize;
                for (int x = 0; x < TexSize; x++)
                {
                    float u = (float)x / TexSize;
                    float r = PeriodicFbm(u, v, 5, 5, 11);
                    float g = PeriodicFbm(u + 0.37f, v + 0.61f, 5, 5, 43);
                    float b = Mathf.Pow(PeriodicRidgedFbm(u + 0.19f, v + 0.83f, 7, 4, 97), 2.1f);
                    pixels[y * TexSize + x] = new Color(r, g, b, 1f);
                }
            }
            WritePng(fullPath, pixels);
        }

        private static void GenerateVoronoiVeinsPng(string fullPath)
        {
            const int cellCount = 12;
            var points = new Vector2[cellCount * cellCount];
            var cellIds = new float[cellCount * cellCount];

            for (int cy = 0; cy < cellCount; cy++)
            {
                for (int cx = 0; cx < cellCount; cx++)
                {
                    int idx = cy * cellCount + cx;
                    float jx = Hash01(cx, cy, 101) * 0.82f + 0.09f;
                    float jy = Hash01(cx, cy, 203) * 0.82f + 0.09f;
                    points[idx] = new Vector2(cx + jx, cy + jy);
                    cellIds[idx] = Hash01(cx, cy, 307);
                }
            }

            var pixels = new Color[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                float py = ((float)y / TexSize) * cellCount;
                int baseY = Mathf.FloorToInt(py);

                for (int x = 0; x < TexSize; x++)
                {
                    float px = ((float)x / TexSize) * cellCount;
                    int baseX = Mathf.FloorToInt(px);

                    float f1 = 999f;
                    float f2 = 999f;
                    float bestCellId = 0f;

                    for (int oy = -1; oy <= 1; oy++)
                    {
                        int ny = Mod(baseY + oy, cellCount);
                        float wrapOffsetY = (baseY + oy - ny);

                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int nx = Mod(baseX + ox, cellCount);
                            float wrapOffsetX = (baseX + ox - nx);

                            int idx = ny * cellCount + nx;
                            Vector2 pt = points[idx] + new Vector2(wrapOffsetX, wrapOffsetY);
                            float dx = pt.x - px;
                            float dy = pt.y - py;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);

                            if (d < f1)
                            {
                                f2 = f1;
                                f1 = d;
                                bestCellId = cellIds[idx];
                            }
                            else if (d < f2)
                            {
                                f2 = d;
                            }
                        }
                    }

                    float edgeDist = f2 - f1;
                    float crack = 1f - Mathf.Clamp01(edgeDist * 4.5f);

                    const int starGrid = 28;
                    float sx = ((float)x / TexSize) * starGrid;
                    float sy = ((float)y / TexSize) * starGrid;
                    int csx = Mathf.FloorToInt(sx) % starGrid;
                    int csy = Mathf.FloorToInt(sy) % starGrid;
                    float stars = 0f;
                    if (Hash01(csx, csy, 613) > 0.62f)
                    {
                        float starX = csx + 0.2f + Hash01(csx, csy, 719) * 0.6f;
                        float starY = csy + 0.2f + Hash01(csx, csy, 827) * 0.6f;
                        float sdx = sx - starX;
                        float sdy = sy - starY;
                        float sDist = Mathf.Sqrt(sdx * sdx + sdy * sdy);
                        float brightness = 0.55f + 0.45f * Hash01(csx, csy, 937);
                        stars = Mathf.Pow(1f - Mathf.Clamp01(sDist * 7.5f), 4.0f) * brightness;
                    }

                    pixels[y * TexSize + x] = new Color(crack, bestCellId, stars, 1f);
                }
            }

            WritePng(fullPath, pixels);
        }

        private static float PeriodicFbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            int period = basePeriod;

            for (int i = 0; i < octaves; i++)
            {
                sum += PeriodicValueNoise(u, v, period, seed + i * 31) * amp;
                norm += amp;
                amp *= 0.5f;
                period *= 2;
            }
            return sum / norm;
        }

        private static float PeriodicRidgedFbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            int period = basePeriod;

            for (int i = 0; i < octaves; i++)
            {
                float n = PeriodicValueNoise(u, v, period, seed + i * 53);
                float ridge = 1f - Mathf.Abs(n * 2f - 1f);
                sum += ridge * ridge * amp;
                norm += amp;
                amp *= 0.5f;
                period *= 2;
            }
            return sum / norm;
        }

        private static float PeriodicValueNoise(float u, float v, int period, int seed)
        {
            float x = Mathf.Repeat(u, 1f) * period;
            float y = Mathf.Repeat(v, 1f) * period;
            int x0 = Mathf.FloorToInt(x) % period;
            int y0 = Mathf.FloorToInt(y) % period;
            int x1 = (x0 + 1) % period;
            int y1 = (y0 + 1) % period;

            float tx = x - Mathf.Floor(x);
            float ty = y - Mathf.Floor(y);
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);

            float v00 = Hash01(x0, y0, seed);
            float v10 = Hash01(x1, y0, seed);
            float v01 = Hash01(x0, y1, seed);
            float v11 = Hash01(x1, y1, seed);

            return Mathf.Lerp(Mathf.Lerp(v00, v10, tx), Mathf.Lerp(v01, v11, tx), ty);
        }

        private static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0x00FFFFFFu) / 16777215f;
            }
        }

        private static int Mod(int a, int m)
        {
            int r = a % m;
            return r < 0 ? r + m : r;
        }

        private static void WritePng(string fullPath, Color[] pixels)
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(fullPath, png);
        }

        private static void ConfigureLinearRepeatTexture(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                return;

            bool changed = false;
            if (importer.sRGBTexture) { importer.sRGBTexture = false; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; changed = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }

            if (changed)
                importer.SaveAndReimport();
        }

        private static void EnsureDirectory(string relativePath)
        {
            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", relativePath));
            Directory.CreateDirectory(full);
        }
    }
}
