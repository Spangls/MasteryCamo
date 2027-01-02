using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Logging;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class CamoCatalog : IDisposable
    {
        private readonly string _pluginDir;
        private readonly string _camosDir;
        private readonly string _overridesDir;
        private readonly string _backupsDir;
        private readonly string _addonsDir;
        private readonly string _thumbCacheDir;
        private readonly ManualLogSource _logger;
        private readonly List<CamoPreset> _presets = new List<CamoPreset>();
        private readonly Dictionary<string, CamoPreset> _byId = new Dictionary<string, CamoPreset>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _builtInPresetIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CamoPreset> _builtInDefaults = new Dictionary<string, CamoPreset>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _hiddenPresetIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Texture2D> _thumbnails = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private int _lastThumbFrame = -1;
        private int _thumbBuildsThisFrame;
        private int _thumbCacheReadsThisFrame;

        public IReadOnlyList<CamoPreset> Presets => _presets;
        public int ReloadGeneration { get; private set; }

        public CamoCatalog(string pluginDir, ManualLogSource logger)
        {
            _pluginDir = pluginDir;
            _camosDir = Path.Combine(pluginDir, "camos");
            _overridesDir = Path.Combine(_camosDir, "overrides");
            _backupsDir = Path.Combine(_camosDir, "backups");
            _addonsDir = Path.Combine(pluginDir, "addons");
            _thumbCacheDir = Path.Combine(pluginDir, "cache", "thumbs", "camos");
            _logger = logger;
        }

        public bool IsBuiltInPreset(string presetId)
        {
            return !string.IsNullOrEmpty(presetId) && _builtInPresetIds.Contains(presetId);
        }

        public void SetHiddenPresets(IEnumerable<string> presetIds)
        {
            _hiddenPresetIds.Clear();
            if (presetIds == null)
                return;

            foreach (string raw in presetIds)
            {
                if (string.IsNullOrWhiteSpace(raw))
                    continue;

                string id = raw.Trim();
                if (id.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                    id = id.Substring(0, id.Length - 5).Trim();
                if (!string.IsNullOrEmpty(id))
                    _hiddenPresetIds.Add(id);
            }
        }

        public bool IsHidden(string presetId)
        {
            return !string.IsNullOrEmpty(presetId) && _hiddenPresetIds.Contains(presetId);
        }

        public bool HasOverride(string presetId)
        {
            return !string.IsNullOrEmpty(presetId) && File.Exists(Path.Combine(_overridesDir, presetId + ".json"));
        }

        public string GetDisplayRelativePath(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
                return string.Empty;

            try
            {
                string fullOverrides = Path.GetFullPath(_overridesDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                string normalized = Path.GetFullPath(fullPath);
                if (normalized.StartsWith(fullOverrides, StringComparison.OrdinalIgnoreCase))
                    return "camos/overrides/" + Path.GetFileName(normalized);
                return "camos/" + Path.GetFileName(normalized);
            }
            catch
            {
                return Path.GetFileName(fullPath);
            }
        }

        public void Reload()
        {
            ReloadGeneration++;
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
                        var preset = JsonHelper.Deserialize<CamoPreset>(File.ReadAllText(file));
                        if (preset == null || string.IsNullOrWhiteSpace(preset.Id))
                        {
                            TryLoadBuiltInFallbackFromFile(file);
                            continue;
                        }

                        if (string.IsNullOrWhiteSpace(preset.Name))
                            preset.Name = preset.Id;

                        _byId[preset.Id] = preset;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning($"Failed to parse camo preset '{file}': {ex.Message}");
                        TryLoadBuiltInFallbackFromFile(file);
                    }
                }

                LoadAddonPresetsFromDisk();

                if (Directory.Exists(_overridesDir))
                {
                    foreach (string file in Directory.GetFiles(_overridesDir, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
                    {
                        try
                        {
                            var ov = JsonHelper.Deserialize<CamoPreset>(File.ReadAllText(file));
                            if (ov == null || string.IsNullOrWhiteSpace(ov.Id))
                            {
                                _logger.LogWarning($"Ignoring invalid camo preset override '{file}' (empty preset or missing Id).");
                                continue;
                            }

                            if (_byId.TryGetValue(ov.Id, out CamoPreset basePreset))
                            {
                                if (string.IsNullOrWhiteSpace(ov.Name))
                                    ov.Name = basePreset.Name;
                                if (ov.Layer1 == null)
                                    ov.Layer1 = basePreset.Layer1;
                                ov.BaseDir = basePreset.BaseDir;
                                if (string.IsNullOrWhiteSpace(ov.SourcePack))
                                    ov.SourcePack = basePreset.SourcePack;
                            }

                            if (string.IsNullOrWhiteSpace(ov.Name))
                                ov.Name = ov.Id;

                            _byId[ov.Id] = ov;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning($"Failed to parse camo preset override '{file}' (keeping base preset): {ex.Message}");
                        }
                    }
                }

                LoadTexturePresetsFromDisk();

                _presets.AddRange(_byId.Values
                    .OrderBy(p => p.Category)
                    .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase));

                var validCacheFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (CamoPreset preset in _presets)
                {
                    string texPath = ResolvePresetTexturePath(preset);
                    if (!string.IsNullOrEmpty(texPath))
                        validCacheFiles.Add(Path.GetFullPath(Path.Combine(_thumbCacheDir, ThumbnailCache.MakeSafeCacheFileName(preset.Id, texPath))));
                }

                int pruned = ThumbnailCache.PruneOrphans(_thumbCacheDir, validCacheFiles, _logger);
                _logger.LogInfo($"Loaded {_presets.Count} camo presets (pruned {pruned} orphan camo thumbs; UI thumbs load on demand).");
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

        public string ResolvePresetIdFromToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return null;

            string clean = token.Trim().Replace('\\', '/');
            if (_byId.TryGetValue(clean, out var direct))
                return direct.Id;

            string normalized = clean.TrimStart('/');
            string withPrefix = normalized.StartsWith("textures/camos/", StringComparison.OrdinalIgnoreCase)
                ? normalized
                : "textures/camos/" + normalized;

            for (int i = 0; i < _presets.Count; i++)
            {
                CamoPreset p = _presets[i];
                string l1Tex = NormalizeRelPath(p.Layer1?.TexturePath);
                string thumb = NormalizeRelPath(p.ThumbnailPath);
                if (string.Equals(l1Tex, normalized, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(l1Tex, withPrefix, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(thumb, normalized, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(thumb, withPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    return p.Id;
                }
            }

            string fileName = Path.GetFileName(normalized);
            if (!string.IsNullOrEmpty(fileName))
            {
                for (int i = 0; i < _presets.Count; i++)
                {
                    CamoPreset p = _presets[i];
                    string l1File = Path.GetFileName(NormalizeRelPath(p.Layer1?.TexturePath));
                    if (!string.IsNullOrEmpty(l1File) && string.Equals(l1File, fileName, StringComparison.OrdinalIgnoreCase))
                        return p.Id;
                }
            }

            string baseId = SanitizeId(Path.GetFileNameWithoutExtension(normalized));
            if (!string.IsNullOrEmpty(baseId) && _byId.TryGetValue(baseId, out var byStem))
                return byStem.Id;

            for (int i = 0; i < _presets.Count; i++)
            {
                if (string.Equals(_presets[i].Name, clean, StringComparison.OrdinalIgnoreCase))
                    return _presets[i].Id;
            }

            return null;
        }

        public Texture2D GetThumbnail(string presetId)
        {
            if (string.IsNullOrEmpty(presetId))
                return null;

            if (_thumbnails.TryGetValue(presetId, out Texture2D cached))
                return cached;

            CamoPreset preset = FindById(presetId);
            if (preset == null)
                return null;

            string texPath = ResolvePresetTexturePath(preset);
            if (string.IsNullOrEmpty(texPath) || !File.Exists(texPath))
            {
                Texture2D grad = CreateGradientThumbnail(preset.PreviewColorHex, preset.PreviewAccentHex);
                _thumbnails[preset.Id] = grad;
                return grad;
            }

            int frame = Time.frameCount;
            if (frame != _lastThumbFrame)
            {
                _lastThumbFrame = frame;
                _thumbBuildsThisFrame = 0;
                _thumbCacheReadsThisFrame = 0;
            }

            string cachePath = Path.Combine(_thumbCacheDir, ThumbnailCache.MakeSafeCacheFileName(preset.Id, texPath));
            bool fresh = ThumbnailCache.IsCacheFresh(texPath, cachePath);

            if (fresh)
            {
                if (_thumbCacheReadsThisFrame >= 16)
                    return null;
                _thumbCacheReadsThisFrame++;
            }
            else
            {
                if (_thumbBuildsThisFrame >= 4)
                    return null;
                _thumbBuildsThisFrame++;
            }

            Texture2D thumb = ThumbnailCache.LoadOrCreateThumbnail(texPath, cachePath, centerCropSquare: true, _logger)
                              ?? CreateGradientThumbnail(preset.PreviewColorHex, preset.PreviewAccentHex);
            _thumbnails[preset.Id] = thumb;
            return thumb;
        }

        public void Dispose()
        {
            DisposeTextures();
        }

        private const int CurrentPresetSchemaVersion = 112;

        private void EnsureDefaultPresets()
        {
            Directory.CreateDirectory(_camosDir);
            foreach (string retired in new[] { "platinum_mastery.json", "polyatomic_prism.json" })
            {
                string retiredPath = Path.Combine(_camosDir, retired);
                if (File.Exists(retiredPath))
                    try { File.Delete(retiredPath); } catch { }
            }

            var defaults = new List<CamoPreset>
            {
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "dark_matter",
                    Name = "Dark Matter (Custom)",
                    Category = CamoCategory.Mastery,
                    Description = "BO6-style viscous curl-advected cosmic liquid with cobalt, royal purple, magenta swirls, crisp stardust, and reactive fiery orange embers.",
                    PreviewColorHex = "#6214F0",
                    PreviewAccentHex = "#FF5C05",
                    ThumbnailPath = "textures/camos/dark_matter_thumb.png",
                    OriginalDetailStrength = 0.52f,
                    OriginalGlossStrength = 0.28f,
                    StudioReflection = 0.44f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.85f,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/dark_matter_fluid.png", Tiling = 1.0f, Metallic = 0.12f, Smoothness = 0.88f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#1D2025", TexturePath = "textures/camos/dark_matter_obsidian_bo6.png", Tiling = 1.0f, Metallic = 0.24f, Smoothness = 0.84f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#181B22", Metallic = 0.82f, Smoothness = 0.68f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 8,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = true,
                        ApplyToLayer3 = false,
                        DeepColorHex = "#060218",
                        MidColorHex = "#3B0EB0",
                        HighColorHex = "#9966FF",
                        FresnelColorHex = "#8060FF",
                        FresnelPower = 3.6f,
                        FresnelIntensity = 0.22f,
                        ScrollAx = 0.06f,
                        ScrollAy = 0.006f,
                        ScrollBx = -0.013f,
                        ScrollBy = 0.015f,
                        ParallaxDepth = 0.088f,
                        VeinColorHex = "#E4C5FF",
                        VeinIntensity = 1.0f,
                        VeinSharpness = 3.0f,
                        SparkleIntensity = 1.0f,
                        GlitterTwinkleIntensity = 0.44f,
                        GlitterDeformation = 0.24f,
                        GlitterMaxSize = 1.15f,
                        GlitterMaxBrightness = 1.40f,
                        GlitterMaxStretch = 1.50f,
                        GlitterRedHaloStrength = 1.50f,
                        GlitterMagentaHaloStrength = 0.45f,
                        GlitterRedHaloRadius = 2.30f,
                        GlitterRedHaloColorHex = "#FF1025",
                        StarsEnabled = true,
                        StarIntensity = 1.0f,
                        StarDensity = 1.0f,
                        StarSize = 1.0f,
                        StarParallax = 1.5f,
                        StarOcclusion = 1.0f,
                        StarTwinkle = 1.0f,
                        StarDriftSpeed = 0.0f,
                        NebulaEnabled = true,
                        NebulaIntensity = 0.60f,
                        NebulaDensity = 1.0f,
                        NebulaScale = 1.0f,
                        NebulaSpeed = 0.24f,
                        NebulaParallax = 1.10f,
                        NebulaColorAHex = "#273BFF",
                        NebulaColorBHex = "#7955FF",
                        NebulaColorCHex = "#ED42C4"
                    },
                    UnlockRequirement = new UnlockRequirement
                    {
                        AchievementId = "6a7b8c9d0000000000000004",
                        ProgressionTier = "DarkMatter",
                        Hint = "Achievement 'Mastery: Dark Matter' (1000 kills, 200 PMCs & 50 bosses)",
                        HintRu = "Ачивка «Мастерство: Тёмная материя» (1000 убийств, 200 ЧВК и 50 боссов)"
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "dark_matter_bo6",
                    Name = "Dark Matter (BO6)",
                    Category = CamoCategory.Mastery,
                    Description = "BO6-authentic marbled cosmic nebula flowing across crumpled obsidian relief with drifting glossy black folds, crisp stardust, and reactive incandescent flakes.",
                    PreviewColorHex = "#5A4AF2",
                    PreviewAccentHex = "#FF8E2B",
                    ThumbnailPath = "textures/camos/dark_matter_bo6_glow.png",
                    OriginalDetailStrength = 0.52f,
                    OriginalGlossStrength = 0.28f,
                    StudioReflection = 0.44f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.85f,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/dark_matter_bo6_glow.png", Tiling = 1.0f, Metallic = 0.12f, Smoothness = 0.88f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#1D2025", TexturePath = "textures/camos/dark_matter_obsidian_bo6.png", Tiling = 1.0f, Metallic = 0.24f, Smoothness = 0.84f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#181B22", Metallic = 0.82f, Smoothness = 0.68f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 0,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = true,
                        ApplyToLayer3 = false,
                        ParallaxDepth = 0.055f,
                        FresnelColorHex = "#7A70FF",
                        FresnelPower = 3.4f,
                        FresnelIntensity = 0.28f
                    },
                    CustomShader = new CustomShaderConfig
                    {
                        BundlePath = string.Empty,
                        ShaderName = "MasteryCamo/DarkMatterBO6",
                        Reactive = true,
                        Floats = new Dictionary<string, float>
                        {
                            { "_VeilStrength", 0.75f },
                            { "_VeilContrast", 0.85f },
                            { "_VeilScale", 0.82f },
                            { "_VeilSpeedX", 0.135f },
                            { "_VeilSpeedY", -0.022f },
                            { "_FlowSpeedX", 0.145f },
                            { "_FlowSpeedY", 0.054f },
                            { "_WarpStrength", 0.055f },
                            { "_WarpScale", 1.8f },
                            { "_L1ReliefStrength", 0.76f },
                            { "_L1ReliefSpeed", 0.5f },
                            { "_RefractStrength", 0.075f },
                            { "_ValleyDepth", 0.35f },
                            { "_ChasmStrength", 0.85f },
                            { "_ChasmThreshold", 0.76f },
                            { "_ChasmScale", 2.8f },
                            { "_ChasmSpeed", 0.095f },
                            { "_EmissionStrength", 0.78f },
                            { "_SaturationBoost", 1.12f },
                            { "_ContrastGain", 1.06f },
                            { "_StarIntensity", 0.25f },
                            { "_EmberIntensity", 1.15f },
                            { "_EmberDensity", 1.0f },
                            { "_EmberScale", 1.0f },
                            { "_EmberSpeed", 1.15f },
                            { "_L2WaveSpeed", 1.0f },
                            { "_L2BumpStrength", 0.94f }
                        },
                        Textures = new Dictionary<string, string>
                        {
                            { "_VeilTex", "textures/camos/dark_matter_bo6_veil.png" }
                        }
                    },
                    UnlockRequirement = new UnlockRequirement
                    {
                        AchievementId = "6a7b8c9d0000000000000004",
                        ProgressionTier = "DarkMatter",
                        Hint = "Achievement 'Mastery: Dark Matter' (1000 kills, 200 PMCs & 50 bosses)",
                        HintRu = "Ачивка «Мастерство: Тёмная материя» (1000 убийств, 200 ЧВК и 50 боссов)"
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "gold_mastery",
                    Name = "Gold",
                    Category = CamoCategory.Mastery,
                    Description = "Forged 24k gold metallic finish (Mode 7 forged platinum-style metal) paired with opaque semi-matte black attachments.",
                    PreviewColorHex = "#E6C052",
                    PreviewAccentHex = "#FFF3BE",
                    ThumbnailPath = "textures/camos/gold_mastery_thumb.png",
                    OriginalDetailStrength = 0.25f,
                    OriginalGlossStrength = 0.14f,
                    StudioReflection = 0.46f,
                    ProjectionMode = 0,
                    TriplanarScale = 4.40f,
                    Layer1 = new CamoLayerConfig { ColorHex = "#EAA212", TexturePath = "textures/camos/platinum_mw4_primary.png", Tiling = 1.0f, Metallic = 0.97f, Smoothness = 0.85f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#1B1D22", Metallic = 0.25f, Smoothness = 0.85f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#1B1D22", Metallic = 0.25f, Smoothness = 0.85f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 7,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = false,
                        ApplyToLayer3 = false,
                        FresnelColorHex = "#FFC933",
                        FresnelPower = 2.6f,
                        FresnelIntensity = 0.42f
                    },
                    UnlockRequirement = new UnlockRequirement
                    {
                        AchievementId = "6a7b8c9d0000000000000001",
                        ProgressionTier = "Gold",
                        Hint = "Achievement 'Mastery: Gold' (100 kills & 25 headshots)",
                        HintRu = "Ачивка «Мастерство: Золото» (100 убийств и 25 в голову)"
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "platinum_mw4",
                    Name = "Platinum",
                    Category = CamoCategory.Mastery,
                    Description = "MW-style forged silver platinum metal paired with jet-black gloss-contour and charcoal diamond-pebbled polymer attachments and mirror-polished platinum hardware.",
                    PreviewColorHex = "#DCE0E6",
                    PreviewAccentHex = "#101216",
                    ThumbnailPath = "textures/camos/platinum_mw4_thumb.png",
                    OriginalDetailStrength = 0.25f,
                    OriginalGlossStrength = 0.14f,
                    StudioReflection = 0.64f,
                    ProjectionMode = 0,
                    TriplanarScale = 4.40f,
                    Layer1 = new CamoLayerConfig { ColorHex = "#DCE0E6", TexturePath = "textures/camos/platinum_mw4_primary.png", Tiling = 1.0f, Metallic = 0.97f, Smoothness = 0.85f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/platinum_mw4_secondary.png", Tiling = 1.0f, Metallic = 0.0f, Smoothness = 0.70f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#E0E4EA", Metallic = 0.98f, Smoothness = 0.88f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 7,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = true,
                        ApplyToLayer3 = false,
                        DeepColorHex = "#111317",
                        MidColorHex = "#0B0C0F",
                        HighColorHex = "#2A2E36",
                        FresnelColorHex = "#F0F4FA",
                        FresnelPower = 2.6f,
                        FresnelIntensity = 0.36f
                    },
                    UnlockRequirement = new UnlockRequirement
                    {
                        AchievementId = "6a7b8c9d0000000000000002",
                        ProgressionTier = "Platinum",
                        Hint = "Achievement 'Mastery: Platinum' (300 kills & 50 PMCs)",
                        HintRu = "Ачивка «Мастерство: Платина» (300 убийств и 50 ЧВК)"
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "solar_nova",
                    Name = "Solar Nova (Custom)",
                    Category = CamoCategory.Mastery,
                    Description = "Molten solar corona fluid with chaotic plasma vortices, blazing white-gold flares, warm stardust, smoldering volcanic basalt attachments, and blued bronze accents.",
                    PreviewColorHex = "#C42304",
                    PreviewAccentHex = "#FFE066",
                    ThumbnailPath = "textures/camos/solar_nova_thumb.png",
                    OriginalDetailStrength = 0.52f,
                    OriginalGlossStrength = 0.28f,
                    StudioReflection = 0.44f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.85f,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/dark_matter_fluid.png", Tiling = 1.0f, Metallic = 0.12f, Smoothness = 0.88f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#1D1715", TexturePath = "textures/camos/dark_matter_obsidian_l2.png", Tiling = 1.0f, Metallic = 0.24f, Smoothness = 0.84f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#2A1A14", Metallic = 0.88f, Smoothness = 0.72f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 8,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = true,
                        ApplyToLayer3 = false,
                        UseCustomPalette = true,
                        DeepColorHex = "#120201",
                        MidColorHex = "#9E1404",
                        HighColorHex = "#FF7A00",
                        FresnelColorHex = "#FF5500",
                        FresnelPower = 3.6f,
                        FresnelIntensity = 0.24f,
                        ScrollAx = 0.06f,
                        ScrollAy = 0.006f,
                        ScrollBx = -0.013f,
                        ScrollBy = 0.015f,
                        ParallaxDepth = 0.088f,
                        VeinColorHex = "#FFE066",
                        VeinIntensity = 1.0f,
                        VeinSharpness = 3.0f,
                        SparkleIntensity = 1.0f,
                        GlitterTwinkleIntensity = 0.44f,
                        GlitterDeformation = 0.24f,
                        GlitterMaxSize = 1.15f,
                        GlitterMaxBrightness = 1.40f,
                        GlitterMaxStretch = 1.50f,
                        GlitterCoreColorHex = "#FFFFFF",
                        GlitterBodyColorHex = "#FFF3A8",
                        GlitterRedHaloStrength = 1.50f,
                        GlitterMagentaHaloStrength = 0.55f,
                        GlitterRedHaloRadius = 2.20f,
                        GlitterRedHaloColorHex = "#FF1A00",
                        GlitterMagentaHaloColorHex = "#9E0028",
                        StarsEnabled = true,
                        StarIntensity = 0.85f,
                        StarDensity = 1.0f,
                        StarSize = 1.0f,
                        StarParallax = 1.5f,
                        StarOcclusion = 1.25f,
                        StarTwinkle = 1.0f,
                        StarDriftSpeed = 0.0f,
                        NebulaEnabled = true,
                        NebulaIntensity = 0.60f,
                        NebulaDensity = 1.0f,
                        NebulaScale = 1.0f,
                        NebulaSpeed = 0.24f,
                        NebulaParallax = 1.10f,
                        NebulaColorAHex = "#B80F0A",
                        NebulaColorBHex = "#FF5500",
                        NebulaColorCHex = "#FFBE1A",
                        L2EmberStrength = 1.0f,
                        L2EmberColorHex = "#FF4A08"
                    },
                    UnlockRequirement = new UnlockRequirement
                    {
                        QuestId = "5c51aac186f77432ea65c552",
                        Hint = "Complete quest 'Collector'",
                        HintRu = "Завершить квест «Коллекционер»"
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "damascus_mw19",
                    Name = "Damascus (MW19)",
                    Category = CamoCategory.Mastery,
                    Description = "MW 2019 Damascus metallic: multi-ring cobalt-blue, purple, and thin vermilion stripes on the body with metallic pure-blue lines over weapon finish on attachments.",
                    PreviewColorHex = "#184AD0",
                    PreviewAccentHex = "#E6441E",
                    ThumbnailPath = "textures/camos/damascus_primary.png",
                    OriginalDetailStrength = 0.50f,
                    OriginalGlossStrength = 0.65f,
                    StudioReflection = 0.44f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.8f,
                    DefaultTextureRotationSteps = 0,
                    DefaultTextureOffsetX = 0.08f,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/damascus_primary.png", Tiling = 1.0f, Metallic = 0.92f, Smoothness = 0.85f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/damascus_secondary.png", Tiling = 1.25f, Metallic = 1.0f, Smoothness = 0.96f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#141822", Metallic = 0.86f, Smoothness = 0.62f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 3,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = true,
                        ApplyToLayer3 = false,
                        FresnelColorHex = "#3E68FF",
                        FresnelPower = 3.0f,
                        FresnelIntensity = 0.52f,
                        ParallaxDepth = 0f
                    },
                    UnlockRequirement = new UnlockRequirement
                    {
                        AchievementId = "6a7b8c9d0000000000000003",
                        ProgressionTier = "Damascus",
                        Hint = "Achievement 'Mastery: Damascus' (500 kills, 100 headshots & 20 bosses)",
                        HintRu = "Ачивка «Мастерство: Дамаск» (500 убийств, 100 в голову и 20 боссов)"
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "harmonic_breach",
                    Name = "Harmonic Breach",
                    Category = CamoCategory.Mastery,
                    Description = "Black metallic interlocking tech mosaic with fine silver-white panel seams; deep crimson-to-scarlet glossy metallic waves converge from muzzle and stock to center, paired with glossy black plastic attachments.",
                    PreviewColorHex = "#14161D",
                    PreviewAccentHex = "#D80E1E",
                    ThumbnailPath = "textures/camos/harmonic_breach_thumb.png",
                    OriginalDetailStrength = 0.45f,
                    OriginalGlossStrength = 0.25f,
                    StudioReflection = 0.65f,
                    ProjectionMode = 0,
                    TriplanarScale = 2.0f,
                    DefaultTextureRotationSteps = 1,
                    Layer1 = new CamoLayerConfig { ColorHex = "#14161D", TexturePath = "textures/camos/harmonic_breach_map.png", Tiling = 2.2f, Metallic = 0.96f, Smoothness = 0.96f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#101218", Metallic = 0.14f, Smoothness = 0.86f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#181B22", Metallic = 0.88f, Smoothness = 0.84f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 5,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = false,
                        ApplyToLayer3 = false,
                        DeepColorHex = "#0A0B0F",
                        MidColorHex = "#B40614",
                        HighColorHex = "#F21826",
                        VeinColorHex = "#9298A4",
                        FresnelColorHex = "#FF222A",
                        FresnelPower = 2.6f,
                        FresnelIntensity = 0.42f,
                        ScrollAx = 0.145f
                    },
                    UnlockRequirement = new UnlockRequirement
                    {
                        QuestId = "59ca2eb686f77445a80ed049",
                        Hint = "Complete quest 'The Punisher - Part 6'",
                        HintRu = "Завершить квест «Каратель. Часть 6»"
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "cat_girl_smile",
                    Name = "Cat-Girl Smile",
                    Category = CamoCategory.Event,
                    Description = "Animated diagonally scrolling anime cat-girl collage wrap over uniform semi-matte black tactical polymer attachments.",
                    PreviewColorHex = "#F45224",
                    PreviewAccentHex = "#FF78B4",
                    ThumbnailPath = "textures/camos/cat_girl_smile.png",
                    OriginalDetailStrength = 0.42f,
                    OriginalGlossStrength = 0.40f,
                    StudioReflection = 0.30f,
                    ProjectionMode = 0,
                    TriplanarScale = 6.0f,
                    DefaultTextureRotationSteps = 0,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/cat_girl_smile.png", Tiling = 1.0f, Metallic = 0.08f, Smoothness = 0.56f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#2E3034", Metallic = 0.16f, Smoothness = 0.64f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#2E3034", Metallic = 0.24f, Smoothness = 0.68f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 0,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = false,
                        ApplyToLayer3 = false
                    },
                    CustomShader = new CustomShaderConfig
                    {
                        BundlePath = string.Empty,
                        ShaderName = "MasteryCamo/ScrollingTexture",
                        Floats = new Dictionary<string, float>
                        {
                            { "_ScrollSpeedX", 0.19f },
                            { "_ScrollSpeedY", 0.11f },
                            { "_ScrollAngle", 0.0f },
                            { "_SelfLitStrength", 0.26f },
                            { "_SaturationBoost", 1.08f },
                            { "_BrightnessGain", 1.04f },
                            { "_TopEdgeOffset", -0.013f }
                        }
                    },
                    UnlockRequirement = new UnlockRequirement
                    {
                        QuestId = "5b47891f86f7744d1b23c571",
                        Hint = "Complete quest 'Living High is Not a Crime - Part 1'",
                        HintRu = "Завершить квест «Красиво жить не запретишь. Часть 1»"
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "zircon_scale",
                    Name = "Zircon Scale",
                    Category = CamoCategory.Mastery,
                    Description = "Glossy ruby-red embossed dragon scales over matte charcoal swirl attachments inlaid with metallic crimson veins.",
                    PreviewColorHex = "#A80A14",
                    PreviewAccentHex = "#1E2024",
                    ThumbnailPath = "textures/camos/zircon_scale_l1.png",
                    OriginalDetailStrength = 0.25f,
                    OriginalGlossStrength = 0.14f,
                    StudioReflection = 0.88f,
                    ProjectionMode = 0,
                    TriplanarScale = 4.85f,
                    DefaultTextureRotationSteps = 3,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/zircon_scale_l1.png", Tiling = 1.0f, Metallic = 0.88f, Smoothness = 0.90f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/zircon_scale_l2.png", Tiling = 2.0f, Metallic = 0.08f, Smoothness = 0.30f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#1E2024", Metallic = 0.72f, Smoothness = 0.62f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 0,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = true,
                        ApplyToLayer3 = false,
                        FresnelColorHex = "#FF2A3E",
                        FresnelPower = 3.2f,
                        FresnelIntensity = 0.35f
                    },
                    CustomShader = new CustomShaderConfig
                    {
                        BundlePath = string.Empty,
                        ShaderName = "MasteryCamo/ReliefMetallic",
                        Floats = new Dictionary<string, float>
                        {
                            { "_L1UseReliefTex", 1f },
                            { "_L1BumpStrength", 0.80f },
                            { "_L1ReliefClip", 0.62f },
                            { "_L1CreviceDepth", 0.38f },
                            { "_L1ColorGain", 1.85f },
                            { "_L1FresnelStrength", 0.45f },
                            { "_L2UseReliefTex", 1f },
                            { "_L2BumpStrength", 0.85f },
                            { "_L2AccentThreshold", 0.55f },
                            { "_L2AccentMetallic", 0.90f },
                            { "_L2AccentSmoothness", 0.84f },
                            { "_L2BaseBrightness", 1.35f },
                            { "_L2AccentGain", 1.15f }
                        },
                        Textures = new Dictionary<string, string>
                        {
                            { "_L1ReliefTex", "textures/camos/zircon_scale_l1_relief.png" },
                            { "_L2ReliefTex", "textures/camos/zircon_scale_l2_relief.png" }
                        }
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "interstellar",
                    Name = "Interstellar",
                    Category = CamoCategory.Mastery,
                    Description = "Animated cosmic nebula in magenta, royal blue, cyan, and solar orange over deep-space twinkling starfield attachments.",
                    PreviewColorHex = "#C81C8C",
                    PreviewAccentHex = "#18D0CC",
                    ThumbnailPath = "textures/camos/interstellar_l1.png",
                    OriginalDetailStrength = 0.42f,
                    OriginalGlossStrength = 0.26f,
                    StudioReflection = 0.62f,
                    ProjectionMode = 0,
                    TriplanarScale = 5.3f,
                    DefaultTextureRotationSteps = 0,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/interstellar_l1.png", Tiling = 1.0f, Metallic = 0.14f, Smoothness = 0.88f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/interstellar_l2.png", Tiling = 0.91f, Metallic = 0.16f, Smoothness = 0.62f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#141620", Metallic = 0.80f, Smoothness = 0.72f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 0,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = true,
                        ApplyToLayer3 = false,
                        FresnelColorHex = "#6A38FF",
                        FresnelPower = 3.2f,
                        FresnelIntensity = 0.30f
                    },
                    CustomShader = new CustomShaderConfig
                    {
                        BundlePath = string.Empty,
                        ShaderName = "MasteryCamo/CosmicFlow",
                        Floats = new Dictionary<string, float>
                        {
                            { "_TexAngle", 26.5f },
                            { "_FlowSpeedX", 0.035f },
                            { "_FlowSpeedY", 0.0f },
                            { "_WarpStrength", 0.08f },
                            { "_WarpScale", 2.1f },
                            { "_WarpSharpness", 1.85f },
                            { "_WarpChaos", 1.8f },
                            { "_WarpSpeed", 0.0f },
                            { "_DualLayerMix", 0.0f },
                            { "_BlackFloor", 0.03f },
                            { "_L1StarIntensity", 0.90f },
                            { "_EmissionStrength", 0.60f },
                            { "_SaturationBoost", 1.06f },
                            { "_ContrastGain", 1.08f },
                            { "_L2FlowSpeedX", -0.036f },
                            { "_L2FlowSpeedY", 0.018f },
                            { "_L2WarpStrength", 0.08f },
                            { "_L2WarpScale", 2.1f },
                            { "_L2WarpSharpness", 1.85f },
                            { "_L2StarEmission", 0.45f },
                            { "_L2TwinkleSpeed", 1.1f },
                            { "_L2BaseLift", 0.14f }
                        }
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "pearl",
                    Name = "Pearl",
                    Category = CamoCategory.Mastery,
                    Description = "Iridescent mother-of-pearl liquid flowing over crisp crystal relief with dark obsidian sculpted attachments.",
                    PreviewColorHex = "#E48CE8",
                    PreviewAccentHex = "#6CF0E4",
                    ThumbnailPath = "textures/camos/pearl_l1.png",
                    OriginalDetailStrength = 0.50f,
                    OriginalGlossStrength = 0.28f,
                    StudioReflection = 0.48f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.85f,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/pearl_l1.png", Tiling = 1.0f, Metallic = 0.14f, Smoothness = 0.90f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#1D2025", TexturePath = "textures/camos/pearl_relief.png", Tiling = 1.0f, Metallic = 0.24f, Smoothness = 0.84f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#181B22", Metallic = 0.82f, Smoothness = 0.68f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 0,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = true,
                        ApplyToLayer3 = false,
                        ParallaxDepth = 0.055f,
                        FresnelColorHex = "#E8D4FF",
                        FresnelPower = 3.2f,
                        FresnelIntensity = 0.32f
                    },
                    CustomShader = new CustomShaderConfig
                    {
                        BundlePath = string.Empty,
                        ShaderName = "MasteryCamo/DarkMatterBO6",
                        Reactive = false,
                        Floats = new Dictionary<string, float>
                        {
                            { "_VeilStrength", 0.0f },
                            { "_VeilContrast", 0.0f },
                            { "_VeilScale", 0.82f },
                            { "_VeilSpeedX", 0.0f },
                            { "_VeilSpeedY", 0.0f },
                            { "_FlowSpeedX", 0.045f },
                            { "_FlowSpeedY", 0.018f },
                            { "_WarpStrength", 0.085f },
                            { "_WarpScale", 1.6f },
                            { "_L1ReliefStrength", 0.70f },
                            { "_L1ReliefSpeed", 0.45f },
                            { "_RefractStrength", 0.085f },
                            { "_ValleyDepth", 0.34f },
                            { "_ChasmStrength", 0.0f },
                            { "_ChasmThreshold", 0.78f },
                            { "_ChasmScale", 2.8f },
                            { "_ChasmSpeed", 0.095f },
                            { "_EmissionStrength", 0.72f },
                            { "_SaturationBoost", 1.05f },
                            { "_ContrastGain", 1.04f },
                            { "_StarIntensity", 0.0f },
                            { "_EmberIntensity", 0.0f },
                            { "_EmberDensity", 0.0f },
                            { "_EmberScale", 1.0f },
                            { "_EmberSpeed", 1.0f },
                            { "_L2WaveSpeed", 1.0f },
                            { "_L2BumpStrength", 0.94f }
                        }
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "printed_3d",
                    Name = "Printed",
                    Category = CamoCategory.Event,
                    Description = "Tactile 3D-printed interlocking filament panels in satin light grey and matte-gloss charcoal polymer paired with smooth semi-matte white metal hardware.",
                    PreviewColorHex = "#C8CCD0",
                    PreviewAccentHex = "#24262B",
                    ThumbnailPath = "textures/camos/printed_3d_thumb.png",
                    OriginalDetailStrength = 0.48f,
                    OriginalGlossStrength = 0.32f,
                    StudioReflection = 0.56f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.30f,
                    DefaultTextureRotationSteps = 0,
                    Layer1 = new CamoLayerConfig { ColorHex = "#DCDFE2", TexturePath = "textures/camos/printed_3d_map.png", Tiling = 1.5f, Metallic = 0.38f, Smoothness = 0.72f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#24262B", TexturePath = "textures/camos/printed_3d_map.png", Tiling = 1.5f, Metallic = 0.08f, Smoothness = 0.74f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#D4D7DC", Metallic = 0.28f, Smoothness = 0.52f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 0,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = true,
                        ApplyToLayer3 = false
                    },
                    CustomShader = new CustomShaderConfig
                    {
                        BundlePath = string.Empty,
                        ShaderName = "MasteryCamo/Printed3D",
                        Floats = new Dictionary<string, float>
                        {
                            { "_L1BumpStrength", 1.05f },
                            { "_L2BumpStrength", 1.20f },
                            { "_L1CreviceAO", 0.42f },
                            { "_L2CreviceAO", 0.52f },
                            { "_L1GlossMin", 0.16f },
                            { "_L2GlossMin", 0.12f },
                            { "_L1AlbedoGain", 1.48f },
                            { "_L2AlbedoGain", 1.45f },
                            { "_L1GrooveMetalRatio", 0.30f },
                            { "_L2SpecLift", 0.45f }
                        }
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "mw4_bubblegum_ops",
                    Name = "Bubblegum Ops",
                    Category = CamoCategory.Special,
                    Description = "Pastel bubblegum-pink tactical blotch camouflage with magenta hardware accents.",
                    PreviewColorHex = "#F7A6D0",
                    PreviewAccentHex = "#660340",
                    ThumbnailPath = "textures/camos/mw4_bubblegum_ops_l1.png",
                    OriginalDetailStrength = 0.50f,
                    OriginalGlossStrength = 0.52f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.30f,
                    DefaultTextureRotationSteps = 1,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_bubblegum_ops_l1.png", Tiling = 1.60f, Metallic = 0.10f, Smoothness = 0.42f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#8E547A", Metallic = 0.14f, Smoothness = 0.38f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#660340", Metallic = 0.45f, Smoothness = 0.52f }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "mw4_sunset_tropic",
                    Name = "Sunset Tropic",
                    Category = CamoCategory.Topo,
                    Description = "Vibrant cyan, magenta, and violet topographic contour fade paired with dark charcoal attachments.",
                    PreviewColorHex = "#2EAAC8",
                    PreviewAccentHex = "#C22AE6",
                    ThumbnailPath = "textures/camos/mw4_sunset_tropic_l1.png",
                    OriginalDetailStrength = 0.46f,
                    OriginalGlossStrength = 0.48f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.30f,
                    DefaultTextureRotationSteps = 1,
                    DefaultTextureOffsetY = 0.75f,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_sunset_tropic_l1.png", Tiling = 1.0f, Metallic = 0.18f, Smoothness = 0.52f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_sunset_tropic_l2.png", Tiling = 1.0f, Metallic = 0.14f, Smoothness = 0.36f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#241C30", Metallic = 0.55f, Smoothness = 0.52f }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "mw4_frosted",
                    Name = "Frosted",
                    Category = CamoCategory.Special,
                    Description = "Glossy pastel pink icing gradient dusted with rainbow sprinkles and warm cocoa hardware.",
                    PreviewColorHex = "#F5A8C4",
                    PreviewAccentHex = "#824029",
                    ThumbnailPath = "textures/camos/mw4_frosted_l1.png",
                    OriginalDetailStrength = 0.44f,
                    OriginalGlossStrength = 0.42f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.30f,
                    DefaultTextureRotationSteps = 1,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_frosted_l1.png", Tiling = 1.65f, Metallic = 0.08f, Smoothness = 0.60f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#3A1C12", TexturePath = "textures/camos/mw4_frosted_l1.png", Tiling = 1.65f, Metallic = 0.10f, Smoothness = 0.56f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#34180F", Metallic = 0.28f, Smoothness = 0.48f }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "mw4_sticker_shock",
                    Name = "Sticker Shock",
                    Category = CamoCategory.Special,
                    Description = "Loud pop-art sticker-bomb wrap paired with scattered decals over brushed grey attachments.",
                    PreviewColorHex = "#E8D038",
                    PreviewAccentHex = "#34A8EB",
                    ThumbnailPath = "textures/camos/mw4_sticker_shock_l1.png",
                    OriginalDetailStrength = 0.42f,
                    OriginalGlossStrength = 0.42f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.30f,
                    DefaultTextureRotationSteps = 1,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_sticker_shock_l1.png", Tiling = 1.70f, Metallic = 0.10f, Smoothness = 0.64f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_sticker_shock_l2.png", Tiling = 1.50f, Metallic = 0.18f, Smoothness = 0.60f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#2B2E34", Metallic = 0.55f, Smoothness = 0.54f }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "mw4_oni",
                    Name = "Oni",
                    Category = CamoCategory.Special,
                    Description = "Crimson and bone-white demon mask collage over stealth charcoal furniture and deep red hardware.",
                    PreviewColorHex = "#B81D18",
                    PreviewAccentHex = "#212124",
                    ThumbnailPath = "textures/camos/mw4_oni_l1.png",
                    OriginalDetailStrength = 0.46f,
                    OriginalGlossStrength = 0.48f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.30f,
                    DefaultTextureRotationSteps = 1,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_oni_l1.png", Tiling = 1.55f, Metallic = 0.14f, Smoothness = 0.46f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#151316", Metallic = 0.12f, Smoothness = 0.30f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#5E0A08", Metallic = 0.52f, Smoothness = 0.54f }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "mw4_fire_topo",
                    Name = "Fire Topo",
                    Category = CamoCategory.Topo,
                    Description = "Molten orange topographic contour lines etched over dark obsidian surfaces.",
                    PreviewColorHex = "#D96A1C",
                    PreviewAccentHex = "#1A1614",
                    ThumbnailPath = "textures/camos/mw4_fire_topo_l1.png",
                    OriginalDetailStrength = 0.48f,
                    OriginalGlossStrength = 0.44f,
                    ProjectionMode = 0,
                    TriplanarScale = 2.70f,
                    DefaultTextureRotationSteps = 0,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_fire_topo_l1.png", Tiling = 1.60f, Metallic = 0.18f, Smoothness = 0.58f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_fire_topo_l2.png", Tiling = 1.60f, Metallic = 0.12f, Smoothness = 0.36f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#261812", Metallic = 0.55f, Smoothness = 0.52f }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "mw4_hot_rod",
                    Name = "Hot Rod",
                    Category = CamoCategory.Special,
                    Description = "Glossy candy-red finish wrapped in classic amber-orange pinstriped flames.",
                    PreviewColorHex = "#A81410",
                    PreviewAccentHex = "#F5A61C",
                    ThumbnailPath = "textures/camos/mw4_hot_rod_l1.png",
                    OriginalDetailStrength = 0.46f,
                    OriginalGlossStrength = 0.42f,
                    ProjectionMode = 0,
                    TriplanarScale = 2.65f,
                    DefaultTextureRotationSteps = 1,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_hot_rod_l1.png", Tiling = 2.00f, Metallic = 0.24f, Smoothness = 0.62f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_hot_rod_l1.png", Tiling = 2.00f, Metallic = 0.20f, Smoothness = 0.56f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#23252A", Metallic = 0.68f, Smoothness = 0.64f }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "mw4_disperse",
                    Name = "Disperse",
                    Category = CamoCategory.Special,
                    Description = "Stealth matte-black finish speckled with contrasting glossy micro-hexagons that catch the light.",
                    PreviewColorHex = "#1A1C20",
                    PreviewAccentHex = "#484C54",
                    ThumbnailPath = "textures/camos/mw4_disperse_thumb.png",
                    OriginalDetailStrength = 0.42f,
                    OriginalGlossStrength = 0.20f,
                    StudioReflection = 0.68f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.30f,
                    DefaultTextureRotationSteps = 0,
                    Layer1 = new CamoLayerConfig { ColorHex = "#C4C8CE", TexturePath = "textures/camos/mw4_disperse_l1_map.png", Tiling = 1.90f, Metallic = 0.24f, Smoothness = 0.88f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#B0B4BA", TexturePath = "textures/camos/mw4_disperse_l2_map.png", Tiling = 1.90f, Metallic = 0.14f, Smoothness = 0.62f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#1C1E22", Metallic = 0.48f, Smoothness = 0.46f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 0,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = true,
                        ApplyToLayer3 = false
                    },
                    CustomShader = new CustomShaderConfig
                    {
                        BundlePath = string.Empty,
                        ShaderName = "MasteryCamo/Printed3D",
                        Floats = new Dictionary<string, float>
                        {
                            { "_L1BumpStrength", 0.35f },
                            { "_L2BumpStrength", 0.45f },
                            { "_L1CreviceAO", 0.10f },
                            { "_L2CreviceAO", 0.15f },
                            { "_L1GlossMin", 0.10f },
                            { "_L2GlossMin", 0.12f },
                            { "_L1AlbedoGain", 2.00f },
                            { "_L2AlbedoGain", 2.00f },
                            { "_L1GrooveMetalRatio", 0.10f },
                            { "_L2SpecLift", 0.55f }
                        }
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "mw4_urban_flamingo",
                    Name = "Urban Flamingo",
                    Category = CamoCategory.Tiger,
                    Description = "High-contrast black, slate, and blush-pink shattered brush camouflage.",
                    PreviewColorHex = "#F0A8C8",
                    PreviewAccentHex = "#1C1A20",
                    ThumbnailPath = "textures/camos/mw4_urban_flamingo_l1.png",
                    OriginalDetailStrength = 0.48f,
                    OriginalGlossStrength = 0.46f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.30f,
                    DefaultTextureRotationSteps = 1,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_urban_flamingo_l1.png", Tiling = 1.70f, Metallic = 0.12f, Smoothness = 0.50f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_urban_flamingo_l1.png", Tiling = 1.70f, Metallic = 0.12f, Smoothness = 0.46f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#222026", Metallic = 0.52f, Smoothness = 0.50f }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "mw4_currents",
                    Name = "Currents",
                    Category = CamoCategory.Topo,
                    Description = "Swirling seafoam and teal ocean currents paired with deep patina furniture.",
                    PreviewColorHex = "#5A988E",
                    PreviewAccentHex = "#2D5E58",
                    ThumbnailPath = "textures/camos/mw4_currents_l1.png",
                    OriginalDetailStrength = 0.48f,
                    OriginalGlossStrength = 0.44f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.30f,
                    DefaultTextureRotationSteps = 0,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_currents_l1.png", Tiling = 1.75f, Metallic = 0.16f, Smoothness = 0.54f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = "textures/camos/mw4_currents_l2.png", Tiling = 1.40f, Metallic = 0.14f, Smoothness = 0.46f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#253B38", Metallic = 0.52f, Smoothness = 0.52f }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "mw4_black_topo",
                    Name = "Black Topo",
                    Category = CamoCategory.Topo,
                    Description = "Low-profile charcoal topographic contours with subtle satin-vs-matte contrast and fine engraved relief.",
                    PreviewColorHex = "#2E3236",
                    PreviewAccentHex = "#5A6066",
                    ThumbnailPath = "textures/camos/mw4_black_topo_thumb.png",
                    OriginalDetailStrength = 0.46f,
                    OriginalGlossStrength = 0.26f,
                    StudioReflection = 0.58f,
                    ProjectionMode = 0,
                    TriplanarScale = 3.30f,
                    DefaultTextureRotationSteps = 0,
                    Layer1 = new CamoLayerConfig { ColorHex = "#9EA4AC", TexturePath = "textures/camos/mw4_black_topo_l1_map.png", Tiling = 1.60f, Metallic = 0.18f, Smoothness = 0.78f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#7E848C", TexturePath = "textures/camos/mw4_black_topo_l2_map.png", Tiling = 1.60f, Metallic = 0.12f, Smoothness = 0.64f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#22252A", Metallic = 0.50f, Smoothness = 0.48f },
                    Mastery = new MasteryEffectConfig
                    {
                        Mode = 0,
                        ApplyToLayer1 = true,
                        ApplyToLayer2 = true,
                        ApplyToLayer3 = false
                    },
                    CustomShader = new CustomShaderConfig
                    {
                        BundlePath = string.Empty,
                        ShaderName = "MasteryCamo/Printed3D",
                        Floats = new Dictionary<string, float>
                        {
                            { "_L1BumpStrength", 0.25f },
                            { "_L2BumpStrength", 0.65f },
                            { "_L1CreviceAO", 0.15f },
                            { "_L2CreviceAO", 0.25f },
                            { "_L1GlossMin", 0.14f },
                            { "_L2GlossMin", 0.14f },
                            { "_L1AlbedoGain", 1.65f },
                            { "_L2AlbedoGain", 1.75f },
                            { "_L1GrooveMetalRatio", 0.25f },
                            { "_L2SpecLift", 0.40f }
                        }
                    }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "tactical_two_tone",
                    Name = "Tactical Two-Tone",
                    Category = CamoCategory.Solid,
                    Description = "Flat dark earth receiver paired with ranger olive furniture.",
                    PreviewColorHex = "#8C7A5B",
                    PreviewAccentHex = "#4E5A40",
                    OriginalDetailStrength = 0.78f,
                    OriginalGlossStrength = 0.80f,
                    ProjectionMode = 0,
                    TriplanarScale = 4.0f,
                    Layer1 = new CamoLayerConfig { ColorHex = "#8C7A5B", Metallic = 0.24f, Smoothness = 0.48f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#4E5A40", Metallic = 0.24f, Smoothness = 0.48f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#2A2C30", Metallic = 0.62f, Smoothness = 0.48f }
                },
                new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = "obsidian_matte",
                    Name = "Matte Black",
                    Category = CamoCategory.Solid,
                    Description = "Low-sheen stealth black finish across all paintable zones.",
                    PreviewColorHex = "#222428",
                    PreviewAccentHex = "#3A3E48",
                    OriginalDetailStrength = 0.65f,
                    OriginalGlossStrength = 0.75f,
                    ProjectionMode = 0,
                    TriplanarScale = 4.0f,
                    Layer1 = new CamoLayerConfig { ColorHex = "#222428", Metallic = 0.18f, Smoothness = 0.28f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#1A1B1F", Metallic = 0.14f, Smoothness = 0.25f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#383B44", Metallic = 0.52f, Smoothness = 0.44f }
                },
                CreateSolidTestPreset("bot_test_scav", "Tier 0: Scav (Olive)", "Test camo for Scav bots (Tier 0).", "#556B2F", "#3E4F22"),
                CreateSolidTestPreset("bot_test_pmc_t1", "Tier 1: PMC 1-14 (Sand)", "Test camo for PMC level 1-14 (Tier 1).", "#C8B478", "#9E8D5C"),
                CreateSolidTestPreset("bot_test_pmc_t2", "Tier 2: PMC 15-24 (Teal)", "Test camo for PMC level 15-24 (Tier 2).", "#229696", "#186E6E"),
                CreateSolidTestPreset("bot_test_pmc_t3", "Tier 3: PMC 25-34 (Blue)", "Test camo for PMC level 25-34 (Tier 3).", "#2864E6", "#1D48A8"),
                CreateSolidTestPreset("bot_test_pmc_t4", "Tier 4: PMC 35-44 (Green)", "Test camo for PMC level 35-44 (Tier 4).", "#1EB85A", "#158541"),
                CreateSolidTestPreset("bot_test_pmc_t5", "Tier 5: PMC 45-54 (Yellow)", "Test camo for PMC level 45-54 (Tier 5).", "#E8C400", "#B59800"),
                CreateSolidTestPreset("bot_test_pmc_t6", "Tier 6: PMC 55-64 (Orange)", "Test camo for PMC level 55-64 (Tier 6).", "#F26619", "#BA4C10"),
                CreateSolidTestPreset("bot_test_pmc_t7", "Tier 7: PMC 65-74 (Red)", "Test camo for PMC level 65-74 (Tier 7).", "#DE2438", "#A31928"),
                CreateSolidTestPreset("bot_test_pmc_t8", "Tier 8: PMC 75+ (Magenta)", "Test camo for PMC level 75+ (Tier 8).", "#D628CC", "#9C1C94"),
                CreateSolidTestPreset("bot_test_raider", "Tier R: Raider/Rogue (Cyan)", "Test camo for Raiders, Rogues, and Cultists.", "#18D6EB", "#119DAD"),
                CreateSolidTestPreset("bot_test_guard", "Tier G: Boss Guard (Violet)", "Test camo for Boss Guards / Followers.", "#7C3CE8", "#5929AD"),
                CreateSolidTestPreset("bot_test_boss", "Tier B: Boss (Rose)", "Test camo for Bosses.", "#FF3D8A", "#BD2A64")
            };

            defaults.AddRange(BotCamoPresets.CreateAll(CurrentPresetSchemaVersion));

            _builtInPresetIds.Clear();
            _builtInDefaults.Clear();

            foreach (var preset in defaults)
            {
                _builtInPresetIds.Add(preset.Id);
                _builtInDefaults[preset.Id] = ClonePreset(preset);

                string path = Path.Combine(_camosDir, preset.Id + ".json");
                if (File.Exists(path))
                {
                    InspectBuiltInFile(path, out bool needsUpgrade, out bool isCorrupt);
                    if (!needsUpgrade && !isCorrupt)
                        continue;

                    if (isCorrupt)
                        TryBackupCorruptPreset(path, preset.Id);
                }

                File.WriteAllText(path, JsonHelper.Serialize(preset, indented: true));
            }
        }

        private void TryLoadBuiltInFallbackFromFile(string file)
        {
            string stem = Path.GetFileNameWithoutExtension(file);
            if (!string.IsNullOrEmpty(stem) && _builtInDefaults.TryGetValue(stem, out CamoPreset fallback))
                _byId[fallback.Id] = ClonePreset(fallback);
        }

        private static CamoPreset ClonePreset(CamoPreset src)
        {
            string json = JsonHelper.Serialize(src);
            return JsonHelper.Deserialize<CamoPreset>(json) ?? src;
        }

        private void TryBackupCorruptPreset(string filePath, string presetId)
        {
            try
            {
                Directory.CreateDirectory(_backupsDir);
                string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
                string backupPath = Path.Combine(_backupsDir, $"{presetId}.corrupt-{stamp}.bak");
                for (int i = 1; File.Exists(backupPath) && i < 100; i++)
                    backupPath = Path.Combine(_backupsDir, $"{presetId}.corrupt-{stamp}-{i}.bak");

                if (!File.Exists(backupPath))
                    File.Copy(filePath, backupPath, false);

                _logger.LogWarning($"Backed up corrupt built-in preset '{filePath}' to '{backupPath}' before restoring default.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to back up corrupt preset '{filePath}': {ex.Message}");
            }
        }

        private static CamoPreset CreateSolidTestPreset(string id, string name, string desc, string primaryHex, string secondaryHex)
        {
            return new CamoPreset
            {
                PresetSchemaVersion = CurrentPresetSchemaVersion,
                Id = id,
                Name = name,
                Category = CamoCategory.Solid,
                Description = desc,
                PreviewColorHex = primaryHex,
                PreviewAccentHex = secondaryHex,
                OriginalDetailStrength = 0.45f,
                OriginalGlossStrength = 0.55f,
                ProjectionMode = 0,
                TriplanarScale = 4.0f,
                Layer1 = new CamoLayerConfig { ColorHex = primaryHex, Metallic = 0.18f, Smoothness = 0.42f },
                Layer2 = new CamoLayerConfig { ColorHex = secondaryHex, Metallic = 0.22f, Smoothness = 0.40f },
                Layer3 = new CamoLayerConfig { ColorHex = "#24262B", Metallic = 0.50f, Smoothness = 0.45f }
            };
        }

        private static void InspectBuiltInFile(string path, out bool needsUpgrade, out bool isCorrupt)
        {
            needsUpgrade = false;
            isCorrupt = false;
            try
            {
                var existing = JsonHelper.Deserialize<CamoPreset>(File.ReadAllText(path));
                if (existing == null)
                {
                    isCorrupt = true;
                    return;
                }
                needsUpgrade = existing.PresetSchemaVersion < CurrentPresetSchemaVersion;
            }
            catch
            {
                isCorrupt = true;
            }
        }

        private void LoadAddonPresetsFromDisk()
        {
            if (!Directory.Exists(_addonsDir))
                return;

            string[] addonDirs = Directory.GetDirectories(_addonsDir);
            Array.Sort(addonDirs, StringComparer.OrdinalIgnoreCase);

            for (int a = 0; a < addonDirs.Length; a++)
            {
                string addonDir = addonDirs[a];
                string addonName = Path.GetFileName(addonDir);
                string addonCamosDir = Path.Combine(addonDir, "camos");
                if (Directory.Exists(addonCamosDir))
                {
                    foreach (string file in Directory.GetFiles(addonCamosDir, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
                    {
                        try
                        {
                            var preset = JsonHelper.Deserialize<CamoPreset>(File.ReadAllText(file));
                            if (preset == null || string.IsNullOrWhiteSpace(preset.Id))
                                continue;

                            if (string.IsNullOrWhiteSpace(preset.Name))
                                preset.Name = preset.Id;
                            if (string.IsNullOrWhiteSpace(preset.SourcePack))
                                preset.SourcePack = addonName;
                            preset.BaseDir = addonDir;

                            _byId[preset.Id] = preset;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning($"Failed to parse addon camo preset '{file}': {ex.Message}");
                        }
                    }
                }

                string addonTexDir = Path.Combine(addonDir, "textures", "camos");
                if (Directory.Exists(addonTexDir))
                    LoadTexturePresetsFromDirectory(addonTexDir, addonDir, addonName);
            }
        }

        private void LoadTexturePresetsFromDisk()
        {
            string localCamosDir = Path.Combine(_pluginDir, "textures", "camos");
            if (Directory.Exists(localCamosDir))
                LoadTexturePresetsFromDirectory(localCamosDir, _pluginDir, string.Empty);
        }

        private void LoadTexturePresetsFromDirectory(string camosTexDir, string assetBaseDir, string defaultPackName)
        {
            var existingTexturePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CamoPreset existing in _byId.Values)
            {
                string p1 = NormalizeRelPath(existing.Layer1?.TexturePath);
                if (!string.IsNullOrEmpty(p1))
                    existingTexturePaths.Add(p1);
                string p2 = NormalizeRelPath(existing.Layer2?.TexturePath);
                if (!string.IsNullOrEmpty(p2))
                    existingTexturePaths.Add(p2);
                string p3 = NormalizeRelPath(existing.Layer3?.TexturePath);
                if (!string.IsNullOrEmpty(p3))
                    existingTexturePaths.Add(p3);
                string pt = NormalizeRelPath(existing.ThumbnailPath);
                if (!string.IsNullOrEmpty(pt))
                    existingTexturePaths.Add(pt);
                if (existing.CustomShader?.Textures != null)
                {
                    foreach (string customTex in existing.CustomShader.Textures.Values)
                    {
                        string pc = NormalizeRelPath(customTex);
                        if (!string.IsNullOrEmpty(pc))
                            existingTexturePaths.Add(pc);
                    }
                }
            }

            string[] images = Directory.GetFiles(camosTexDir, "*.*", SearchOption.AllDirectories)
                .Where(p => p.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                            p.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                            p.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            foreach (string file in images)
            {
                string relUnderBase = MakeRelativeNormalized(assetBaseDir, file).Replace('\\', '/');
                if (existingTexturePaths.Contains(relUnderBase))
                    continue;

                string baseName = Path.GetFileNameWithoutExtension(file);
                string fileName = Path.GetFileName(file);
                string parentDirName = Path.GetFileName(Path.GetDirectoryName(file) ?? string.Empty);
                string folderName = (string.Equals(parentDirName, "camos", StringComparison.OrdinalIgnoreCase) ||
                                     string.Equals(parentDirName, "pack", StringComparison.OrdinalIgnoreCase))
                    ? defaultPackName
                    : parentDirName;

                string id = SanitizeId(baseName);
                if (string.IsNullOrEmpty(id))
                    id = SanitizeId(folderName + "_" + fileName.GetHashCode());
                if (_byId.ContainsKey(id))
                {
                    if (!string.IsNullOrEmpty(folderName))
                        id = SanitizeId(folderName + "_" + baseName);
                    if (_byId.ContainsKey(id))
                        continue;
                }

                CamoCategory category = InferCategory(folderName, baseName);
                string descPack = string.IsNullOrEmpty(folderName) ? fileName : $"{folderName} / {fileName}";

                _byId[id] = new CamoPreset
                {
                    PresetSchemaVersion = CurrentPresetSchemaVersion,
                    Id = id,
                    Name = FormatDisplayName(baseName),
                    Category = category,
                    SourcePack = folderName,
                    BaseDir = string.Equals(assetBaseDir, _pluginDir, StringComparison.OrdinalIgnoreCase) ? string.Empty : assetBaseDir,
                    Description = $"Texture camo ({descPack}).",
                    PreviewColorHex = "#3B4A42",
                    PreviewAccentHex = "#90A498",
                    ThumbnailPath = relUnderBase,
                    OriginalDetailStrength = 0.60f,
                    OriginalGlossStrength = 0.70f,
                    ProjectionMode = 0,
                    TriplanarScale = 4.0f,
                    Layer1 = new CamoLayerConfig { ColorHex = "#FFFFFF", TexturePath = relUnderBase, Metallic = 0.15f, Smoothness = 0.42f, Tiling = 1.0f },
                    Layer2 = new CamoLayerConfig { ColorHex = "#D2D5DC", TexturePath = relUnderBase, Metallic = 0.25f, Smoothness = 0.38f, Tiling = 1.0f },
                    Layer3 = new CamoLayerConfig { ColorHex = "#52565E", Metallic = 0.55f, Smoothness = 0.48f }
                };
            }
        }

        private static CamoCategory InferCategory(string folderName, string baseName)
        {
            if (string.Equals(folderName, "Colors", StringComparison.OrdinalIgnoreCase))
                return CamoCategory.Solid;

            string token = $"{folderName} {baseName}";
            if (token.IndexOf("spray", StringComparison.OrdinalIgnoreCase) >= 0)
                return CamoCategory.Spray;
            if (token.IndexOf("flora", StringComparison.OrdinalIgnoreCase) >= 0 ||
                token.IndexOf("woodland", StringComparison.OrdinalIgnoreCase) >= 0)
                return CamoCategory.Flora;
            if (token.IndexOf("digital", StringComparison.OrdinalIgnoreCase) >= 0 &&
                baseName.IndexOf("red_digital", StringComparison.OrdinalIgnoreCase) < 0)
                return CamoCategory.Digital;
            if (token.IndexOf("splinter", StringComparison.OrdinalIgnoreCase) >= 0)
                return CamoCategory.Splinter;
            if (token.IndexOf("stripes", StringComparison.OrdinalIgnoreCase) >= 0)
                return CamoCategory.Stripes;
            if (token.IndexOf("topo", StringComparison.OrdinalIgnoreCase) >= 0)
                return CamoCategory.Topo;
            if (token.IndexOf("tiger", StringComparison.OrdinalIgnoreCase) >= 0)
                return CamoCategory.Tiger;

            return CamoCategory.Special;
        }

        private static string NormalizeRelPath(string raw)
        {
            return string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim().Replace('\\', '/');
        }

        private static string MakeRelativeNormalized(string rootDir, string filePath)
        {
            string fullRoot = Path.GetFullPath(rootDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string fullFile = Path.GetFullPath(filePath);
            if (fullFile.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                return fullFile.Substring(fullRoot.Length);
            return Path.GetFileName(fullFile);
        }

        private string ResolvePresetTexturePath(CamoPreset preset)
        {
            string texPath = ResolveAssetPath(preset.ThumbnailPath, preset.BaseDir);
            if (string.IsNullOrEmpty(texPath))
                texPath = ResolveAssetPath(preset.Layer1?.TexturePath, preset.BaseDir);
            return texPath;
        }

        public string ResolveAssetPath(string rawPath, string baseDir = null)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
                return null;

            string clean = rawPath.Trim();
            if (Path.IsPathRooted(clean))
                return clean;

            if (!string.IsNullOrWhiteSpace(baseDir))
            {
                string addonCandidate = Path.Combine(baseDir, clean);
                if (File.Exists(addonCandidate))
                    return addonCandidate;
            }

            return Path.Combine(_pluginDir, clean);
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

        public string SavePreset(CamoPreset preset)
        {
            if (preset == null || string.IsNullOrWhiteSpace(preset.Id))
                return string.Empty;

            string targetDir = (_builtInPresetIds.Contains(preset.Id) || !string.IsNullOrWhiteSpace(preset.BaseDir)) ? _overridesDir : _camosDir;
            Directory.CreateDirectory(targetDir);
            preset.PresetSchemaVersion = Math.Max(preset.PresetSchemaVersion, CurrentPresetSchemaVersion);
            string path = Path.Combine(targetDir, preset.Id + ".json");
            File.WriteAllText(path, JsonHelper.Serialize(preset, indented: true));

            _byId[preset.Id] = preset;
            bool updatedInList = false;
            for (int i = 0; i < _presets.Count; i++)
            {
                if (string.Equals(_presets[i].Id, preset.Id, StringComparison.OrdinalIgnoreCase))
                {
                    _presets[i] = preset;
                    updatedInList = true;
                    break;
                }
            }
            if (!updatedInList)
                _presets.Add(preset);

            if (_thumbnails.TryGetValue(preset.Id, out Texture2D oldThumb))
            {
                if (oldThumb != null)
                    UnityEngine.Object.Destroy(oldThumb);
                _thumbnails.Remove(preset.Id);
            }

            ReloadGeneration++;
            return path;
        }

        public bool ReloadPresetFromDisk(string presetId)
        {
            return ReloadPresetFromDisk(presetId, out _);
        }

        public bool ReloadPresetFromDisk(string presetId, out string loadedPath)
        {
            loadedPath = string.Empty;
            if (string.IsNullOrWhiteSpace(presetId))
                return false;

            string prevBaseDir = _byId.TryGetValue(presetId, out CamoPreset prevPreset) ? prevPreset.BaseDir : string.Empty;
            string overridePath = Path.Combine(_overridesDir, presetId + ".json");
            string path = File.Exists(overridePath) ? overridePath : Path.Combine(_camosDir, presetId + ".json");
            if (!File.Exists(path) && !string.IsNullOrWhiteSpace(prevBaseDir))
                path = Path.Combine(prevBaseDir, "camos", presetId + ".json");
            if (!File.Exists(path))
                return false;

            try
            {
                var parsed = JsonHelper.Deserialize<CamoPreset>(File.ReadAllText(path));
                if (parsed == null || string.IsNullOrWhiteSpace(parsed.Id))
                    return false;

                if (string.IsNullOrWhiteSpace(parsed.Name))
                    parsed.Name = parsed.Id;
                parsed.BaseDir = prevBaseDir;

                _byId[parsed.Id] = parsed;
                for (int i = 0; i < _presets.Count; i++)
                {
                    if (string.Equals(_presets[i].Id, parsed.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        _presets[i] = parsed;
                        break;
                    }
                }

                if (_thumbnails.TryGetValue(parsed.Id, out Texture2D oldThumb))
                {
                    if (oldThumb != null)
                        UnityEngine.Object.Destroy(oldThumb);
                    _thumbnails.Remove(parsed.Id);
                }

                ReloadGeneration++;
                loadedPath = path;
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to reload preset '{presetId}': {ex.Message}");
                return false;
            }
        }

        public List<string> ListTextureFiles(string searchFilter = null)
        {
            var results = new List<string>();
            string localCamosDir = Path.Combine(_pluginDir, "textures", "camos");
            if (!Directory.Exists(localCamosDir))
                return results;

            string term = searchFilter != null ? searchFilter.Trim() : string.Empty;
            string[] files = Directory.GetFiles(localCamosDir, "*.*", SearchOption.AllDirectories)
                .Where(p => p.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                            p.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                            p.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.IndexOf(Path.DirectorySeparatorChar + "pack" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0)
                .ThenBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            for (int i = 0; i < files.Length; i++)
            {
                string rel = MakeRelativeNormalized(_pluginDir, files[i]).Replace('\\', '/');
                if (!string.IsNullOrEmpty(term) && rel.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                results.Add(rel);
            }

            return results;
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
