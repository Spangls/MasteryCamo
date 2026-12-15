using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Logging;
using Newtonsoft.Json;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class CamoCatalog : IDisposable
    {
        private readonly string _pluginDir;
        private readonly string _camosDir;
        private readonly ManualLogSource _logger;
        private readonly List<CamoPreset> _presets = new List<CamoPreset>();
        private readonly Dictionary<string, CamoPreset> _byId = new Dictionary<string, CamoPreset>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Texture2D> _thumbnails = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyList<CamoPreset> Presets => _presets;

        public CamoCatalog(string pluginDir, ManualLogSource logger)
        {
            _pluginDir = pluginDir;
            _camosDir = Path.Combine(pluginDir, "camos");
            _logger = logger;
        }

        public void Reload()
        {
            DisposeTextures();
            _presets.Clear();
            _byId.Clear();

            EnsureDefaultPresets();

            try
            {
                foreach (string file in Directory.GetFiles(_camosDir, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
                {
                    try
                    {
                        var preset = JsonConvert.DeserializeObject<CamoPreset>(File.ReadAllText(file));
                        if (preset == null || string.IsNullOrWhiteSpace(preset.Id))
                            continue;

                        if (string.IsNullOrWhiteSpace(preset.Name))
                            preset.Name = preset.Id;

                        _byId[preset.Id] = preset;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning($"Failed to parse camo preset '{file}': {ex.Message}");
                    }
                }

                _presets.AddRange(_byId.Values
                    .OrderBy(p => p.Category)
                    .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase));

                foreach (var preset in _presets)
                    _thumbnails[preset.Id] = BuildThumbnail(preset);

                _logger.LogInfo($"Loaded {_presets.Count} camo presets from '{_camosDir}'.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to scan camo presets in '{_camosDir}': {ex.Message}");
            }
        }

        public CamoPreset FindById(string presetId)
        {
            if (string.IsNullOrEmpty(presetId))
                return null;

            return _byId.TryGetValue(presetId, out var preset) ? preset : null;
        }

        public Texture2D GetThumbnail(string presetId)
        {
            if (string.IsNullOrEmpty(presetId))
                return null;

            return _thumbnails.TryGetValue(presetId, out var tex) ? tex : null;
        }

        public void Dispose()
        {
            DisposeTextures();
        }

        private void EnsureDefaultPresets()
        {
            Directory.CreateDirectory(_camosDir);
            if (Directory.GetFiles(_camosDir, "*.json").Length > 0)
                return;

            var defaults = new List<CamoPreset>
            {
                new CamoPreset
                {
                    Id = "dark_matter",
                    Name = "Dark Matter",
                    Category = CamoCategory.Mastery,
                    Description = "BO6-inspired cosmic nebula with iridescent violet/cyan shifts and glowing veins.",
                    PreviewColorHex = "#3A1366",
                    PreviewAccentHex = "#E038FF",
                    Layer1 = new CamoLayerConfig
                    {
                        ColorHex = "#3A1366", Metallic = 0.55f, Smoothness = 0.78f,
                        EmissionHex = "#B438FF", EmissionIntensity = 1.6f, Tiling = 1.5f, ScrollSpeedX = 0.08f, ScrollSpeedY = 0.05f
                    },
                    Layer2 = new CamoLayerConfig { ColorHex = "#262033", Metallic = 0.85f, Smoothness = 0.65f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#24E6FF", Metallic = 0.9f, Smoothness = 0.85f, EmissionHex = "#24E6FF", EmissionIntensity = 1.1f }
                },
                new CamoPreset
                {
                    Id = "gold_mastery",
                    Name = "Gold",
                    Category = CamoCategory.Mastery,
                    Description = "Polished 24k gold primary finish paired with matte charcoal hardware.",
                    PreviewColorHex = "#D4A438",
                    PreviewAccentHex = "#FFF0A8",
                    Layer1 = new CamoLayerConfig { ColorHex = "#D4A438", Metallic = 0.95f, Smoothness = 0.86f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#2F3036", Metallic = 0.35f, Smoothness = 0.45f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#F5D77A", Metallic = 1.0f, Smoothness = 0.92f }
                },
                new CamoPreset
                {
                    Id = "platinum_mastery",
                    Name = "Platinum",
                    Category = CamoCategory.Mastery,
                    Description = "Brushed mirror platinum with dark gunmetal accents.",
                    PreviewColorHex = "#C9D0D8",
                    PreviewAccentHex = "#FFFFFF",
                    Layer1 = new CamoLayerConfig { ColorHex = "#C9D0D8", Metallic = 0.96f, Smoothness = 0.88f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#383C44", Metallic = 0.7f, Smoothness = 0.5f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#EEF3F8", Metallic = 1.0f, Smoothness = 0.95f }
                },
                new CamoPreset
                {
                    Id = "polyatomic_prism",
                    Name = "Polyatomic",
                    Category = CamoCategory.Mastery,
                    Description = "Iridescent purple crystal facets with neon indigo edge response.",
                    PreviewColorHex = "#6228B8",
                    PreviewAccentHex = "#57D8FF",
                    Layer1 = new CamoLayerConfig
                    {
                        ColorHex = "#6228B8", Metallic = 0.78f, Smoothness = 0.82f,
                        EmissionHex = "#7A42FF", EmissionIntensity = 0.8f, Tiling = 2.0f
                    },
                    Layer2 = new CamoLayerConfig { ColorHex = "#262438", Metallic = 0.5f, Smoothness = 0.55f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#57D8FF", Metallic = 0.85f, Smoothness = 0.88f, EmissionHex = "#57D8FF", EmissionIntensity = 0.6f }
                },
                new CamoPreset
                {
                    Id = "tactical_two_tone",
                    Name = "Tactical Two-Tone",
                    Category = CamoCategory.Military,
                    Description = "Flat dark earth receiver paired with ranger olive furniture.",
                    PreviewColorHex = "#7A6A52",
                    PreviewAccentHex = "#48523A",
                    Layer1 = new CamoLayerConfig { ColorHex = "#7A6A52", Metallic = 0.1f, Smoothness = 0.35f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#48523A", Metallic = 0.08f, Smoothness = 0.3f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#262626", Metallic = 0.6f, Smoothness = 0.45f }
                },
                new CamoPreset
                {
                    Id = "obsidian_matte",
                    Name = "Matte Black",
                    Category = CamoCategory.Solid,
                    Description = "Low-sheen stealth black finish across all paintable zones.",
                    PreviewColorHex = "#1B1C20",
                    PreviewAccentHex = "#343740",
                    Layer1 = new CamoLayerConfig { ColorHex = "#1B1C20", Metallic = 0.15f, Smoothness = 0.25f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#141518", Metallic = 0.1f, Smoothness = 0.22f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#2E3138", Metallic = 0.4f, Smoothness = 0.4f }
                }
            };

            AddLocalTextureSamples(defaults);

            foreach (var preset in defaults)
            {
                string path = Path.Combine(_camosDir, preset.Id + ".json");
                File.WriteAllText(path, JsonConvert.SerializeObject(preset, Formatting.Indented));
            }
        }

        private void AddLocalTextureSamples(List<CamoPreset> target)
        {
            string localCamosDir = Path.Combine(_pluginDir, "textures", "camos");
            if (!Directory.Exists(localCamosDir))
                return;

            var images = Directory.GetFiles(localCamosDir, "*.*", SearchOption.TopDirectoryOnly)
                .Where(p => p.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            foreach (string file in images)
            {
                string baseName = Path.GetFileNameWithoutExtension(file);
                string fileName = Path.GetFileName(file);
                string relPath = "textures/camos/" + fileName;
                bool isSpecial = baseName.IndexOf("red_digital", StringComparison.OrdinalIgnoreCase) >= 0;

                target.Add(new CamoPreset
                {
                    Id = SanitizeId(baseName),
                    Name = FormatDisplayName(baseName),
                    Category = isSpecial ? CamoCategory.Special : CamoCategory.Military,
                    Description = $"Local texture preset ({fileName}).",
                    PreviewColorHex = "#3B4A42",
                    PreviewAccentHex = "#90A498",
                    ThumbnailPath = relPath,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = relPath, Metallic = 0.15f, Smoothness = 0.4f, Tiling = 2.5f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#B8BCC2", TexturePath = relPath, Metallic = 0.25f, Smoothness = 0.35f, Tiling = 2.5f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#52565E", Metallic = 0.5f, Smoothness = 0.45f }
                });
            }
        }

        private static string FormatDisplayName(string rawName)
        {
            string[] parts = rawName.Split(new[] { '_', '-' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string word = parts[i];
                if (string.Equals(word, "fde", StringComparison.OrdinalIgnoreCase))
                    parts[i] = "FDE";
                else if (word.Length > 0)
                    parts[i] = char.ToUpperInvariant(word[0]) + word.Substring(1);
            }
            return string.Join(" ", parts);
        }

        private Texture2D BuildThumbnail(CamoPreset preset)
        {
            string texPath = ResolvePath(preset.ThumbnailPath);
            if (string.IsNullOrEmpty(texPath))
                texPath = ResolvePath(preset.Layer1?.TexturePath);

            if (!string.IsNullOrEmpty(texPath) && File.Exists(texPath))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(texPath);
                    var loaded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (ImageConversion.LoadImage(loaded, bytes, false))
                    {
                        loaded.wrapMode = TextureWrapMode.Clamp;
                        return loaded;
                    }

                    UnityEngine.Object.Destroy(loaded);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Failed to load thumbnail '{texPath}': {ex.Message}");
                }
            }

            return CreateGradientThumbnail(preset.PreviewColorHex, preset.PreviewAccentHex);
        }

        private string ResolvePath(string rawPath)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
                return null;

            return Path.IsPathRooted(rawPath) ? rawPath : Path.Combine(_pluginDir, rawPath);
        }

        private static Texture2D CreateGradientThumbnail(string primaryHex, string accentHex)
        {
            Color c1 = ParseColor(primaryHex, new Color(0.25f, 0.25f, 0.28f));
            Color c2 = ParseColor(accentHex, new Color(0.55f, 0.55f, 0.6f));
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float t = ((float)x / (size - 1) + (float)y / (size - 1)) * 0.5f;
                    bool isStripe = ((x + y) % 16) < 3;
                    Color px = Color.Lerp(c1, c2, t * (isStripe ? 1.0f : 0.65f));
                    if (x == 0 || y == 0 || x == size - 1 || y == size - 1)
                        px = Color.Lerp(px, Color.black, 0.45f);
                    pixels[y * size + x] = px;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Color ParseColor(string hex, Color fallback)
        {
            return !string.IsNullOrWhiteSpace(hex) && ColorUtility.TryParseHtmlString(hex, out Color parsed) ? parsed : fallback;
        }

        private static string SanitizeId(string raw)
        {
            var chars = raw.Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '_').ToArray();
            return new string(chars).Trim('_');
        }

        private void DisposeTextures()
        {
            foreach (var tex in _thumbnails.Values)
            {
                if (tex != null)
                    UnityEngine.Object.Destroy(tex);
            }
            _thumbnails.Clear();
        }
    }
}
