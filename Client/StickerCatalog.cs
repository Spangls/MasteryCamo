using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using Newtonsoft.Json;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class StickerInfo
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public Texture2D Thumbnail { get; set; }
        public Texture2D FullTexture { get; set; }
        public float AspectRatio { get; set; } = 1.0f;
        public bool IsCustom { get; set; }
        public UnlockRequirement UnlockRequirement { get; set; }
    }

    public sealed class StickerCatalog : IDisposable
    {
        private readonly string _addonsDir;
        private readonly string _stickersDir;
        private readonly string _customStickersDir;
        private readonly string _thumbCacheDir;
        private readonly string _manifestPath;
        private readonly ManualLogSource _logger;
        private readonly List<StickerInfo> _stickers = new List<StickerInfo>();
        private readonly Dictionary<string, StickerInfo> _byId = new Dictionary<string, StickerInfo>(StringComparer.OrdinalIgnoreCase);
        private string _lastDirectorySignature = string.Empty;

        public string StickersDir => _stickersDir;
        public string CustomStickersDir => _customStickersDir;
        public IReadOnlyList<StickerInfo> Stickers => _stickers;

        public StickerCatalog(string pluginDir, ManualLogSource logger)
        {
            _addonsDir = Path.Combine(pluginDir, "addons");
            _stickersDir = Path.Combine(pluginDir, "textures", "stickers");
            _customStickersDir = Path.Combine(_stickersDir, "custom");
            _thumbCacheDir = Path.Combine(pluginDir, "cache", "thumbs", "stickers");
            _manifestPath = Path.Combine(_stickersDir, "stickers_presets.json");
            _logger = logger;
        }

        public void Reload()
        {
            ClearTextures();

            Directory.CreateDirectory(_stickersDir);
            Directory.CreateDirectory(_customStickersDir);

            Dictionary<string, StickerPresetEntry> presetMap = LoadOrCreateManifest();
            _lastDirectorySignature = ComputeDirectorySignature();

            var validCacheFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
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
                    string rel = MakeRelativeNormalized(_stickersDir, file);
                    string id = Path.ChangeExtension(rel, null)?.Replace('\\', '/') ?? Path.GetFileNameWithoutExtension(file);
                    if (_byId.ContainsKey(id))
                        continue;

                    string cachePath = Path.Combine(_thumbCacheDir, ThumbnailCache.MakeSafeCacheFileName(id));
                    Texture2D thumb = ThumbnailCache.LoadOrCreateThumbnail(file, cachePath, centerCropSquare: false, _logger);
                    if (thumb == null)
                        continue;

                    validCacheFiles.Add(Path.GetFullPath(cachePath));

                    bool isCustomFolder = id.StartsWith("custom/", StringComparison.OrdinalIgnoreCase);
                    StickerPresetEntry presetEntry = !isCustomFolder && presetMap.TryGetValue(id, out var entry) ? entry : null;
                    bool isCustom = isCustomFolder || presetEntry == null;

                    float aspect = thumb.height > 0 ? Mathf.Clamp((float)thumb.width / thumb.height, 0.2f, 5.0f) : 1.0f;
                    var info = new StickerInfo
                    {
                        Id = id,
                        DisplayName = presetEntry != null && !string.IsNullOrWhiteSpace(presetEntry.DisplayName)
                            ? presetEntry.DisplayName
                            : PrettifyName(Path.GetFileNameWithoutExtension(file)),
                        FullPath = file,
                        Thumbnail = thumb,
                        FullTexture = null,
                        AspectRatio = aspect,
                        IsCustom = isCustom,
                        UnlockRequirement = isCustom ? null : presetEntry?.UnlockRequirement
                    };

                    _stickers.Add(info);
                    _byId[id] = info;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Failed to load sticker '{file}': {ex.Message}");
                }
            }

            if (Directory.Exists(_addonsDir))
            {
                string[] addonDirs = Directory.GetDirectories(_addonsDir);
                Array.Sort(addonDirs, StringComparer.OrdinalIgnoreCase);
                for (int a = 0; a < addonDirs.Length; a++)
                {
                    string addonName = Path.GetFileName(addonDirs[a]);
                    string addonStickersDir = Path.Combine(addonDirs[a], "stickers");
                    if (!Directory.Exists(addonStickersDir))
                        continue;

                    string[] addonFiles = Directory.GetFiles(addonStickersDir, "*.*", SearchOption.AllDirectories);
                    Array.Sort(addonFiles, StringComparer.OrdinalIgnoreCase);
                    foreach (string file in addonFiles)
                    {
                        string ext = Path.GetExtension(file);
                        if (!string.Equals(ext, ".png", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(ext, ".jpg", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(ext, ".jpeg", StringComparison.OrdinalIgnoreCase))
                            continue;

                        try
                        {
                            string rel = MakeRelativeNormalized(addonStickersDir, file);
                            string id = "addon/" + addonName + "/" + (Path.ChangeExtension(rel, null)?.Replace('\\', '/') ?? Path.GetFileNameWithoutExtension(file));
                            if (_byId.ContainsKey(id))
                                continue;

                            string cachePath = Path.Combine(_thumbCacheDir, ThumbnailCache.MakeSafeCacheFileName(id, file));
                            Texture2D thumb = ThumbnailCache.LoadOrCreateThumbnail(file, cachePath, centerCropSquare: false, _logger);
                            if (thumb == null)
                                continue;

                            validCacheFiles.Add(Path.GetFullPath(cachePath));
                            float aspect = thumb.height > 0 ? Mathf.Clamp((float)thumb.width / thumb.height, 0.2f, 5.0f) : 1.0f;
                            var info = new StickerInfo
                            {
                                Id = id,
                                DisplayName = PrettifyName(Path.GetFileNameWithoutExtension(file)),
                                FullPath = file,
                                Thumbnail = thumb,
                                FullTexture = null,
                                AspectRatio = aspect,
                                IsCustom = true,
                                UnlockRequirement = null
                            };
                            _stickers.Add(info);
                            _byId[id] = info;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning($"Failed to load addon sticker '{file}': {ex.Message}");
                        }
                    }
                }
            }

            int pruned = ThumbnailCache.PruneOrphans(_thumbCacheDir, validCacheFiles, _logger);
            _logger.LogInfo($"Loaded {_stickers.Count} sticker thumbnails (pruned {pruned} orphan sticker thumbs).");
        }

        public bool ReloadIfChanged()
        {
            string currentSig = ComputeDirectorySignature();
            if (string.Equals(currentSig, _lastDirectorySignature, StringComparison.Ordinal))
                return false;

            Reload();
            return true;
        }

        public StickerInfo GetById(string stickerId)
        {
            if (string.IsNullOrEmpty(stickerId))
                return null;
            return _byId.TryGetValue(stickerId, out StickerInfo info) ? info : null;
        }

        public Texture2D GetFullTexture(string stickerId)
        {
            StickerInfo info = GetById(stickerId);
            if (info == null)
                return null;

            if (info.FullTexture != null)
                return info.FullTexture;

            if (string.IsNullOrEmpty(info.FullPath) || !File.Exists(info.FullPath))
                return null;

            try
            {
                byte[] bytes = File.ReadAllBytes(info.FullPath);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true, false);
                tex.name = "MC_StickerFull_" + Path.GetFileNameWithoutExtension(info.FullPath);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Trilinear;

                if (!ImageConversion.LoadImage(tex, bytes, true))
                {
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }

                if (tex.height > 0)
                    info.AspectRatio = Mathf.Clamp((float)tex.width / tex.height, 0.2f, 5.0f);

                info.FullTexture = tex;
                return tex;
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to load full sticker texture '{info.FullPath}': {ex.Message}");
                return null;
            }
        }

        public void ClearFullTextureCache()
        {
            foreach (StickerInfo s in _stickers)
            {
                if (s.FullTexture != null)
                {
                    UnityEngine.Object.Destroy(s.FullTexture);
                    s.FullTexture = null;
                }
            }
        }

        private Dictionary<string, StickerPresetEntry> LoadOrCreateManifest()
        {
            var map = new Dictionary<string, StickerPresetEntry>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(_manifestPath))
                {
                    var defaults = new StickerPresetsManifest
                    {
                        SchemaVersion = 2,
                        Presets = new List<StickerPresetEntry>()
                    };
                    File.WriteAllText(_manifestPath, JsonConvert.SerializeObject(defaults, Formatting.Indented));
                }

                var manifest = JsonConvert.DeserializeObject<StickerPresetsManifest>(File.ReadAllText(_manifestPath));
                if (manifest?.Presets != null)
                {
                    for (int i = 0; i < manifest.Presets.Count; i++)
                    {
                        StickerPresetEntry entry = manifest.Presets[i];
                        if (entry != null && !string.IsNullOrWhiteSpace(entry.Id))
                            map[entry.Id] = entry;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to load sticker presets manifest '{_manifestPath}': {ex.Message}");
            }
            return map;
        }

        private string ComputeDirectorySignature()
        {
            if (!Directory.Exists(_stickersDir))
                return string.Empty;

            try
            {
                var sb = new System.Text.StringBuilder();
                if (File.Exists(_manifestPath))
                {
                    var mfi = new FileInfo(_manifestPath);
                    sb.Append("stickers_presets.json|").Append(mfi.Length).Append('|').Append(mfi.LastWriteTimeUtc.Ticks).Append('\n');
                }

                string[] files = Directory.GetFiles(_stickersDir, "*.*", SearchOption.AllDirectories);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);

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

                if (Directory.Exists(_addonsDir))
                {
                    string[] addonDirs = Directory.GetDirectories(_addonsDir);
                    Array.Sort(addonDirs, StringComparer.OrdinalIgnoreCase);
                    for (int a = 0; a < addonDirs.Length; a++)
                    {
                        string addonName = Path.GetFileName(addonDirs[a]);
                        string addonStickersDir = Path.Combine(addonDirs[a], "stickers");
                        if (!Directory.Exists(addonStickersDir))
                            continue;

                        string[] addonFiles = Directory.GetFiles(addonStickersDir, "*.*", SearchOption.AllDirectories);
                        Array.Sort(addonFiles, StringComparer.OrdinalIgnoreCase);
                        for (int i = 0; i < addonFiles.Length; i++)
                        {
                            string file = addonFiles[i];
                            string ext = Path.GetExtension(file);
                            if (!string.Equals(ext, ".png", StringComparison.OrdinalIgnoreCase) &&
                                !string.Equals(ext, ".jpg", StringComparison.OrdinalIgnoreCase) &&
                                !string.Equals(ext, ".jpeg", StringComparison.OrdinalIgnoreCase))
                                continue;

                            var fi = new FileInfo(file);
                            sb.Append(addonName).Append('/')
                              .Append(MakeRelativeNormalized(addonStickersDir, file))
                              .Append('|')
                              .Append(fi.Length)
                              .Append('|')
                              .Append(fi.LastWriteTimeUtc.Ticks)
                              .Append('\n');
                        }
                    }
                }
                return sb.ToString();
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to scan stickers directory '{_stickersDir}': {ex.Message}");
                return _lastDirectorySignature;
            }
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
                if (s.Thumbnail != null)
                    UnityEngine.Object.Destroy(s.Thumbnail);
                if (s.FullTexture != null)
                    UnityEngine.Object.Destroy(s.FullTexture);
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
