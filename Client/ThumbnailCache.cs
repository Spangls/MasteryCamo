using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace MasteryCamo.Client
{
    internal static class ThumbnailCache
    {
        public const int MaxThumbSize = 96;

        public static string MakeSafeCacheFileName(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return "unnamed.png";

            string normalized = id.Replace("\\", "__").Replace("/", "__");
            var chars = new char[normalized.Length];
            for (int i = 0; i < normalized.Length; i++)
            {
                char c = normalized[i];
                chars[i] = char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_';
            }

            string clean = new string(chars).Trim('_');
            return (string.IsNullOrEmpty(clean) ? "unnamed" : clean) + ".mcthumb";
        }

        public static string MakeSafeCacheFileName(string id, string sourcePath)
        {
            if (string.IsNullOrWhiteSpace(sourcePath))
                return MakeSafeCacheFileName(id);

            string baseName = MakeSafeCacheFileName(id);
            const string ext = ".mcthumb";
            string stem = baseName.EndsWith(ext, StringComparison.OrdinalIgnoreCase)
                ? baseName.Substring(0, baseName.Length - ext.Length)
                : baseName;

            string key = Path.GetFileName(sourcePath).Trim().ToLowerInvariant();
            uint hash = 2166136261u;
            for (int i = 0; i < key.Length; i++)
            {
                hash ^= key[i];
                hash *= 16777619u;
            }

            return $"{stem}_{hash:x8}{ext}";
        }

        public static bool IsCacheFresh(string sourcePath, string cachePath)
        {
            if (string.IsNullOrEmpty(sourcePath) || string.IsNullOrEmpty(cachePath))
                return false;

            return File.Exists(cachePath) &&
                   File.Exists(sourcePath) &&
                   File.GetLastWriteTimeUtc(cachePath) >= File.GetLastWriteTimeUtc(sourcePath);
        }

        public static Texture2D LoadOrCreateThumbnail(
            string sourcePath,
            string cachePath,
            bool centerCropSquare,
            ManualLogSource logger)
        {
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath) || string.IsNullOrEmpty(cachePath))
                return null;

            try
            {
                string cacheDir = Path.GetDirectoryName(cachePath);
                if (!string.IsNullOrEmpty(cacheDir))
                    Directory.CreateDirectory(cacheDir);

                DateTime srcWriteUtc = File.GetLastWriteTimeUtc(sourcePath);
                if (File.Exists(cachePath) && File.GetLastWriteTimeUtc(cachePath) >= srcWriteUtc)
                {
                    Texture2D cached = LoadNonReadableTexture(cachePath, FilterMode.Bilinear);
                    if (cached != null)
                        return cached;
                }

                byte[] srcBytes = File.ReadAllBytes(sourcePath);
                var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                if (!Il2CppCast.LoadImageBytes(srcTex, srcBytes, markNonReadable: false))
                {
                    UnityEngine.Object.Destroy(srcTex);
                    return null;
                }

                srcTex.wrapMode = TextureWrapMode.Clamp;
                srcTex.filterMode = FilterMode.Bilinear;
                return BuildAndSaveThumbnail(srcTex, cachePath, centerCropSquare, logger);
            }
            catch (Exception ex)
            {
                logger?.LogWarning($"Failed to load or cache thumbnail '{sourcePath}': {ex.Message}");
                return null;
            }
        }

        public static int PruneOrphans(string cacheDir, HashSet<string> validFullPaths, ManualLogSource logger)
        {
            if (string.IsNullOrEmpty(cacheDir) || !Directory.Exists(cacheDir))
                return 0;

            int removed = 0;
            try
            {
                foreach (string file in Directory.GetFiles(cacheDir, "*.*", SearchOption.TopDirectoryOnly))
                {
                    string normalized = Path.GetFullPath(file);
                    if (validFullPaths != null && validFullPaths.Contains(normalized))
                        continue;

                    try
                    {
                        File.Delete(file);
                        removed++;
                    }
                    catch (Exception ex)
                    {
                        logger?.LogWarning($"Failed to delete orphan thumbnail '{file}': {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                logger?.LogWarning($"Failed to prune thumbnail cache '{cacheDir}': {ex.Message}");
            }

            return removed;
        }

        private static Texture2D BuildAndSaveThumbnail(
            Texture2D srcTex,
            string cachePath,
            bool centerCropSquare,
            ManualLogSource logger)
        {
            Texture2D readable = null;
            try
            {
                int srcW = srcTex.width;
                int srcH = srcTex.height;
                if (srcW <= 0 || srcH <= 0)
                    return null;

                int cropX;
                int cropY;
                int cropW;
                int cropH;
                int dstW;
                int dstH;

                if (centerCropSquare)
                {
                    int side = Math.Min(srcW, srcH);
                    cropX = (srcW - side) / 2;
                    cropY = (srcH - side) / 2;
                    cropW = side;
                    cropH = side;
                    int dstSide = Math.Max(2, Math.Min(MaxThumbSize, side));
                    dstW = dstSide;
                    dstH = dstSide;
                }
                else
                {
                    cropX = 0;
                    cropY = 0;
                    cropW = srcW;
                    cropH = srcH;
                    int maxDim = Math.Max(1, Math.Max(srcW, srcH));
                    float factor = maxDim > MaxThumbSize ? (float)MaxThumbSize / maxDim : 1f;
                    dstW = Math.Max(2, Mathf.RoundToInt(srcW * factor));
                    dstH = Math.Max(2, Mathf.RoundToInt(srcH * factor));
                }

                Color32[] srcPixels = srcTex.GetPixels32();
                if (srcPixels == null || srcPixels.Length < srcW * srcH)
                    return null;

                var dstPixels = new Color32[dstW * dstH];
                float invDstW = 1f / dstW;
                float invDstH = 1f / dstH;
                int maxSrcX = srcW - 1;
                int maxSrcY = srcH - 1;

                for (int y = 0; y < dstH; y++)
                {
                    float sy = cropY + (y + 0.5f) * cropH * invDstH - 0.5f;
                    int y0 = Mathf.Clamp((int)Math.Floor(sy), 0, maxSrcY);
                    int y1 = Math.Min(y0 + 1, maxSrcY);
                    float ty = Mathf.Clamp01(sy - y0);
                    float ity = 1f - ty;
                    int row0 = y0 * srcW;
                    int row1 = y1 * srcW;
                    int dstRow = y * dstW;

                    for (int x = 0; x < dstW; x++)
                    {
                        float sx = cropX + (x + 0.5f) * cropW * invDstW - 0.5f;
                        int x0 = Mathf.Clamp((int)Math.Floor(sx), 0, maxSrcX);
                        int x1 = Math.Min(x0 + 1, maxSrcX);
                        float tx = Mathf.Clamp01(sx - x0);
                        float itx = 1f - tx;

                        Color32 c00 = srcPixels[row0 + x0];
                        Color32 c10 = srcPixels[row0 + x1];
                        Color32 c01 = srcPixels[row1 + x0];
                        Color32 c11 = srcPixels[row1 + x1];

                        float w00 = itx * ity;
                        float w10 = tx * ity;
                        float w01 = itx * ty;
                        float w11 = tx * ty;

                        dstPixels[dstRow + x] = new Color32(
                            (byte)Mathf.Clamp(Mathf.RoundToInt(c00.r * w00 + c10.r * w10 + c01.r * w01 + c11.r * w11), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(c00.g * w00 + c10.g * w10 + c01.g * w01 + c11.g * w11), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(c00.b * w00 + c10.b * w10 + c01.b * w01 + c11.b * w11), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(c00.a * w00 + c10.a * w10 + c01.a * w01 + c11.a * w11), 0, 255));
                    }
                }

                readable = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false, false);
                readable.SetPixels32((Il2CppStructArray<Color32>)dstPixels);
                readable.Apply(false, false);

                byte[] pngBytes = Il2CppCast.EncodePngBytes(readable);
                if (pngBytes != null && pngBytes.Length > 0)
                {
                    try
                    {
                        File.WriteAllBytes(cachePath, pngBytes);
                    }
                    catch (Exception ex)
                    {
                        logger?.LogWarning($"Failed to save thumbnail cache '{cachePath}': {ex.Message}");
                    }
                }

                readable.wrapMode = TextureWrapMode.Clamp;
                readable.filterMode = FilterMode.Bilinear;
                readable.Apply(false, true);
                Texture2D result = readable;
                readable = null;
                return result;
            }
            finally
            {
                UnityEngine.Object.Destroy(srcTex);
                if (readable != null)
                    UnityEngine.Object.Destroy(readable);
            }
        }

        private static Texture2D LoadNonReadableTexture(string filePath, FilterMode filterMode)
        {
            byte[] bytes = File.ReadAllBytes(filePath);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            if (Il2CppCast.LoadImageBytes(tex, bytes, markNonReadable: true))
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = filterMode;
                return tex;
            }

            UnityEngine.Object.Destroy(tex);
            return null;
        }
    }
}
