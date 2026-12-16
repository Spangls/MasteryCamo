using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class StickerInfo
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public Texture2D Texture { get; set; }
        public float AspectRatio { get; set; } = 1.0f;
    }

    public sealed class StickerCatalog : IDisposable
    {
        private readonly string _stickersDir;
        private readonly ManualLogSource _logger;
        private readonly List<StickerInfo> _stickers = new List<StickerInfo>();
        private readonly Dictionary<string, StickerInfo> _byId = new Dictionary<string, StickerInfo>(StringComparer.OrdinalIgnoreCase);
        private string _lastDirectorySignature = string.Empty;

        public string StickersDir => _stickersDir;
        public IReadOnlyList<StickerInfo> Stickers => _stickers;

        public StickerCatalog(string pluginDir, ManualLogSource logger)
        {
            _stickersDir = Path.Combine(pluginDir, "textures", "stickers");
            _logger = logger;
        }

        public void Reload()
        {
            ClearTextures();

            if (!Directory.Exists(_stickersDir))
            {
                Directory.CreateDirectory(_stickersDir);
                _lastDirectorySignature = string.Empty;
                return;
            }

            _lastDirectorySignature = ComputeDirectorySignature();

            string[] files = Directory.GetFiles(_stickersDir, "*.*", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            foreach (string file in files)
            {
                string ext = Path.GetExtension(file);
                if (!string.Equals(ext, ".png", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(ext, ".jpg", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(ext, ".jpeg", StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    byte[] bytes = File.ReadAllBytes(file);
                    Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, true, false);
                    tex.name = "MC_Sticker_" + Path.GetFileNameWithoutExtension(file);
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Trilinear;
                    if (!tex.LoadImage(bytes, false))
                    {
                        UnityEngine.Object.Destroy(tex);
                        continue;
                    }

                    string rel = MakeRelativeNormalized(_stickersDir, file);
                    string id = Path.ChangeExtension(rel, null)?.Replace('\\', '/') ?? Path.GetFileNameWithoutExtension(file);
                    if (_byId.ContainsKey(id))
                    {
                        UnityEngine.Object.Destroy(tex);
                        continue;
                    }

                    float aspect = tex.height > 0 ? Mathf.Clamp((float)tex.width / tex.height, 0.2f, 5.0f) : 1.0f;
                    var info = new StickerInfo
                    {
                        Id = id,
                        DisplayName = PrettifyName(Path.GetFileNameWithoutExtension(file)),
                        FullPath = file,
                        Texture = tex,
                        AspectRatio = aspect
                    };

                    _stickers.Add(info);
                    _byId[id] = info;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Failed to load sticker '{file}': {ex.Message}");
                }
            }

            _logger.LogInfo($"Loaded {_stickers.Count} sticker textures.");
        }

        public bool ReloadIfChanged()
        {
            string currentSig = ComputeDirectorySignature();
            if (string.Equals(currentSig, _lastDirectorySignature, StringComparison.Ordinal))
                return false;

            Reload();
            return true;
        }

        private string ComputeDirectorySignature()
        {
            if (!Directory.Exists(_stickersDir))
                return string.Empty;

            try
            {
                string[] files = Directory.GetFiles(_stickersDir, "*.*", SearchOption.AllDirectories);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);

                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < files.Length; i++)
                {
                    string file = files[i];
                    string ext = Path.GetExtension(file);
                    if (!string.Equals(ext, ".png", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(ext, ".jpg", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(ext, ".jpeg", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var fi = new FileInfo(file);
                    sb.Append(MakeRelativeNormalized(_stickersDir, file))
                      .Append('|')
                      .Append(fi.Length)
                      .Append('|')
                      .Append(fi.LastWriteTimeUtc.Ticks)
                      .Append('\n');
                }
                return sb.ToString();
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to scan stickers directory '{_stickersDir}': {ex.Message}");
                return _lastDirectorySignature;
            }
        }

        public StickerInfo GetById(string stickerId)
        {
            if (string.IsNullOrEmpty(stickerId))
                return null;
            return _byId.TryGetValue(stickerId, out StickerInfo info) ? info : null;
        }

        private static string MakeRelativeNormalized(string rootDir, string filePath)
        {
            string fullRoot = Path.GetFullPath(rootDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string fullFile = Path.GetFullPath(filePath);
            if (fullFile.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                return fullFile.Substring(fullRoot.Length);
            return Path.GetFileName(fullFile);
        }

        private static string PrettifyName(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return "Sticker";
            string s = raw.Replace('_', ' ').Replace('-', ' ').Trim();
            if (s.Length == 0)
                return "Sticker";
            return char.ToUpperInvariant(s[0]) + (s.Length > 1 ? s.Substring(1) : string.Empty);
        }

        private void ClearTextures()
        {
            foreach (StickerInfo s in _stickers)
            {
                if (s.Texture != null)
                    UnityEngine.Object.Destroy(s.Texture);
            }
            _stickers.Clear();
            _byId.Clear();
        }

        public void Dispose()
        {
            ClearTextures();
        }
    }
}
