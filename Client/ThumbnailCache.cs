using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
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
                if (!ImageConversion.LoadImage(srcTex, srcBytes, false))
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
            int dstW;
            int dstH;
            Vector2 blitScale;
            Vector2 blitOffset;

            if (centerCropSquare)
            {
                int minDim = Math.Min(srcTex.width, srcTex.height);
                int side = Math.Max(2, Math.Min(MaxThumbSize, minDim));
                dstW = side;
                dstH = side;

                if (srcTex.width > srcTex.height)
                {
                    float sx = (float)srcTex.height / srcTex.width;
                    blitScale = new Vector2(sx, 1f);
                    blitOffset = new Vector2((1f - sx) * 0.5f, 0f);
                }
                else if (srcTex.height > srcTex.width)
                {
                    float sy = (float)srcTex.width / srcTex.height;
                    blitScale = new Vector2(1f, sy);
                    blitOffset = new Vector2(0f, (1f - sy) * 0.5f);
                }
                else
                {
                    blitScale = Vector2.one;
                    blitOffset = Vector2.zero;
                }
            }
            else
            {
                int maxDim = Math.Max(1, Math.Max(srcTex.width, srcTex.height));
                float factor = maxDim > MaxThumbSize ? (float)MaxThumbSize / maxDim : 1f;
                dstW = Math.Max(2, Mathf.RoundToInt(srcTex.width * factor));
                dstH = Math.Max(2, Mathf.RoundToInt(srcTex.height * factor));
                blitScale = Vector2.one;
                blitOffset = Vector2.zero;
            }

            RenderTexture prev = RenderTexture.active;
            RenderTexture rt = RenderTexture.GetTemporary(dstW, dstH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Texture2D readable = null;

            try
            {
                RenderTexture.active = rt;
                GL.Clear(true, true, Color.clear);
                Graphics.Blit(srcTex, rt, blitScale, blitOffset);

                readable = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false, false);
                readable.ReadPixels(new Rect(0, 0, dstW, dstH), 0, 0);
                readable.Apply(false, false);

                byte[] pngBytes = ImageConversion.EncodeToPNG(readable);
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

                    var thumb = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                    if (ImageConversion.LoadImage(thumb, pngBytes, true))
                    {
                        thumb.wrapMode = TextureWrapMode.Clamp;
                        thumb.filterMode = FilterMode.Bilinear;
                        return thumb;
                    }

                    UnityEngine.Object.Destroy(thumb);
                }

                readable.wrapMode = TextureWrapMode.Clamp;
                readable.filterMode = FilterMode.Bilinear;
                Texture2D fallback = readable;
                readable = null;
                return fallback;
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(srcTex);
                if (readable != null)
                    UnityEngine.Object.Destroy(readable);
            }
        }

        private static Texture2D LoadNonReadableTexture(string filePath, FilterMode filterMode)
        {
            byte[] bytes = File.ReadAllBytes(filePath);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            if (ImageConversion.LoadImage(tex, bytes, true))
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
