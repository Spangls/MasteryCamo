using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using EFT.InventoryLogic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace MasteryCamo.Client
{
    public sealed class TemplateLayerRule
    {
        [JsonConverter(typeof(StringEnumConverter))]
        public ModuleLayerOverride Layer { get; set; } = ModuleLayerOverride.Auto;

        public string Name { get; set; } = string.Empty;
    }

    public sealed class TemplateLayerStoreFile
    {
        public int SchemaVersion { get; set; } = 1;
        public Dictionary<string, TemplateLayerRule> Templates { get; set; } = new Dictionary<string, TemplateLayerRule>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, Dictionary<string, TemplateLayerRule>> PresetTemplates { get; set; } = new Dictionary<string, Dictionary<string, TemplateLayerRule>>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> Categories { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, Dictionary<string, string>> PresetCategories { get; set; } = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class TemplateLayerStore
    {
        private readonly string _filePath;
        private readonly ManualLogSource _logger;
        private TemplateLayerStoreFile _data = new TemplateLayerStoreFile();

        public int Count => _data.Templates.Count;
        public int Version { get; private set; }

        public TemplateLayerStore(ManualLogSource logger)
        {
            _filePath = Path.Combine(BepInEx.Paths.ConfigPath, "MasteryCamo", "template_layers.json");
            _logger = logger;
        }

        public void Load()
        {
            Version++;
            if (!File.Exists(_filePath))
            {
                _data = new TemplateLayerStoreFile();
                return;
            }

            try
            {
                string json = File.ReadAllText(_filePath);
                TemplateLayerStoreFile parsed = JsonConvert.DeserializeObject<TemplateLayerStoreFile>(json);
                if (parsed == null)
                {
                    _data = new TemplateLayerStoreFile();
                    return;
                }

                parsed.Templates = parsed.Templates != null
                    ? new Dictionary<string, TemplateLayerRule>(parsed.Templates, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, TemplateLayerRule>(StringComparer.OrdinalIgnoreCase);
                var normalizedPresets = new Dictionary<string, Dictionary<string, TemplateLayerRule>>(StringComparer.OrdinalIgnoreCase);
                if (parsed.PresetTemplates != null)
                {
                    foreach (KeyValuePair<string, Dictionary<string, TemplateLayerRule>> outer in parsed.PresetTemplates)
                    {
                        if (string.IsNullOrWhiteSpace(outer.Key) || outer.Value == null)
                            continue;

                        var inner = new Dictionary<string, TemplateLayerRule>(StringComparer.OrdinalIgnoreCase);
                        foreach (KeyValuePair<string, TemplateLayerRule> entry in outer.Value)
                        {
                            if (!string.IsNullOrWhiteSpace(entry.Key) && entry.Value != null)
                                inner[entry.Key] = entry.Value;
                        }

                        if (inner.Count > 0)
                            normalizedPresets[outer.Key] = inner;
                    }
                }
                parsed.PresetTemplates = normalizedPresets;
                var normalizedCats = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (parsed.Categories != null)
                {
                    foreach (KeyValuePair<string, string> entry in parsed.Categories)
                    {
                        if (!string.IsNullOrWhiteSpace(entry.Key) && !string.IsNullOrWhiteSpace(entry.Value))
                            normalizedCats[entry.Key] = entry.Value;
                    }
                }
                parsed.Categories = normalizedCats;

                var normalizedPresetCats = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
                if (parsed.PresetCategories != null)
                {
                    foreach (KeyValuePair<string, Dictionary<string, string>> outer in parsed.PresetCategories)
                    {
                        if (string.IsNullOrWhiteSpace(outer.Key) || outer.Value == null)
                            continue;

                        var inner = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach (KeyValuePair<string, string> entry in outer.Value)
                        {
                            if (!string.IsNullOrWhiteSpace(entry.Key) && !string.IsNullOrWhiteSpace(entry.Value))
                                inner[entry.Key] = entry.Value;
                        }

                        if (inner.Count > 0)
                            normalizedPresetCats[outer.Key] = inner;
                    }
                }
                parsed.PresetCategories = normalizedPresetCats;
                _data = parsed;
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to load template layer rules from '{_filePath}': {ex.Message}");
                _data = new TemplateLayerStoreFile();
            }
        }

        public void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonConvert.SerializeObject(_data, Formatting.Indented);
                File.WriteAllText(_filePath, json);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to save template layer rules to '{_filePath}': {ex.Message}");
            }
        }

        public ModuleLayerOverride Get(string templateId)
        {
            if (string.IsNullOrWhiteSpace(templateId) || _data.Templates == null || _data.Templates.Count == 0)
                return ModuleLayerOverride.Auto;

            if (!_data.Templates.TryGetValue(templateId, out TemplateLayerRule rule) || rule == null)
                return ModuleLayerOverride.Auto;

            int raw = (int)rule.Layer;
            if (raw < (int)ModuleLayerOverride.Auto || raw > (int)ModuleLayerOverride.Stock)
                return ModuleLayerOverride.Auto;

            return rule.Layer;
        }

        public bool Set(string templateId, ModuleLayerOverride layer, string displayName)
        {
            if (string.IsNullOrWhiteSpace(templateId))
                return false;

            if (_data.Templates == null)
                _data.Templates = new Dictionary<string, TemplateLayerRule>(StringComparer.OrdinalIgnoreCase);

            if (layer == ModuleLayerOverride.Auto)
            {
                if (!_data.Templates.Remove(templateId))
                    return false;

                Version++;
                Save();
                return true;
            }

            string cleanName = displayName ?? string.Empty;
            if (_data.Templates.TryGetValue(templateId, out TemplateLayerRule existing) &&
                existing != null &&
                existing.Layer == layer &&
                string.Equals(existing.Name ?? string.Empty, cleanName, StringComparison.Ordinal))
            {
                return false;
            }

            _data.Templates[templateId] = new TemplateLayerRule
            {
                Layer = layer,
                Name = cleanName
            };
            Version++;
            Save();
            return true;
        }

        public ModuleLayerOverride GetForPreset(string presetId, string templateId)
        {
            if (string.IsNullOrWhiteSpace(presetId) ||
                string.IsNullOrWhiteSpace(templateId) ||
                _data.PresetTemplates == null ||
                _data.PresetTemplates.Count == 0)
            {
                return ModuleLayerOverride.Auto;
            }

            if (!_data.PresetTemplates.TryGetValue(presetId, out Dictionary<string, TemplateLayerRule> map) ||
                map == null ||
                !map.TryGetValue(templateId, out TemplateLayerRule rule) ||
                rule == null)
            {
                return ModuleLayerOverride.Auto;
            }

            int raw = (int)rule.Layer;
            if (raw < (int)ModuleLayerOverride.Auto || raw > (int)ModuleLayerOverride.Stock)
                return ModuleLayerOverride.Auto;

            return rule.Layer;
        }

        public ModuleLayerOverride GetEffective(string templateId, string presetId)
        {
            ModuleLayerOverride presetRule = GetForPreset(presetId, templateId);
            return presetRule != ModuleLayerOverride.Auto ? presetRule : Get(templateId);
        }

        public bool SetForPreset(string presetId, string templateId, ModuleLayerOverride layer, string displayName)
        {
            if (string.IsNullOrWhiteSpace(presetId) || string.IsNullOrWhiteSpace(templateId))
                return false;

            if (_data.PresetTemplates == null)
                _data.PresetTemplates = new Dictionary<string, Dictionary<string, TemplateLayerRule>>(StringComparer.OrdinalIgnoreCase);

            if (layer == ModuleLayerOverride.Auto)
            {
                if (!_data.PresetTemplates.TryGetValue(presetId, out Dictionary<string, TemplateLayerRule> existingMap) ||
                    existingMap == null ||
                    !existingMap.Remove(templateId))
                {
                    return false;
                }

                if (existingMap.Count == 0)
                    _data.PresetTemplates.Remove(presetId);

                Version++;
                Save();
                return true;
            }

            if (!_data.PresetTemplates.TryGetValue(presetId, out Dictionary<string, TemplateLayerRule> map) || map == null)
            {
                map = new Dictionary<string, TemplateLayerRule>(StringComparer.OrdinalIgnoreCase);
                _data.PresetTemplates[presetId] = map;
            }

            string cleanName = displayName ?? string.Empty;
            if (map.TryGetValue(templateId, out TemplateLayerRule existing) &&
                existing != null &&
                existing.Layer == layer &&
                string.Equals(existing.Name ?? string.Empty, cleanName, StringComparison.Ordinal))
            {
                return false;
            }

            map[templateId] = new TemplateLayerRule
            {
                Layer = layer,
                Name = cleanName
            };
            Version++;
            Save();
            return true;
        }

        private static readonly AttachmentCategory[] PaintableCategories =
        {
            AttachmentCategory.Optic,
            AttachmentCategory.Muzzle,
            AttachmentCategory.Magazine,
            AttachmentCategory.Tactical,
            AttachmentCategory.Foregrip
        };

        private static ModuleLayerOverride ParseLayerString(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return ModuleLayerOverride.Auto;

            if (Enum.TryParse(raw.Trim(), true, out ModuleLayerOverride parsed))
            {
                int v = (int)parsed;
                if (v >= (int)ModuleLayerOverride.Auto && v <= (int)ModuleLayerOverride.Stock)
                    return parsed;
            }

            if (int.TryParse(raw.Trim(), out int numeric) &&
                numeric >= (int)ModuleLayerOverride.Auto && numeric <= (int)ModuleLayerOverride.Stock)
            {
                return (ModuleLayerOverride)numeric;
            }

            return ModuleLayerOverride.Auto;
        }

        public ModuleLayerOverride GetCategory(AttachmentCategory category)
        {
            if (category == AttachmentCategory.Core || _data.Categories == null || _data.Categories.Count == 0)
                return ModuleLayerOverride.Auto;

            return _data.Categories.TryGetValue(category.ToString(), out string raw)
                ? ParseLayerString(raw)
                : ModuleLayerOverride.Auto;
        }

        public ModuleLayerOverride GetCategoryForPreset(string presetId, AttachmentCategory category)
        {
            if (category == AttachmentCategory.Core ||
                string.IsNullOrWhiteSpace(presetId) ||
                _data.PresetCategories == null ||
                _data.PresetCategories.Count == 0)
            {
                return ModuleLayerOverride.Auto;
            }

            if (!_data.PresetCategories.TryGetValue(presetId, out Dictionary<string, string> map) ||
                map == null ||
                !map.TryGetValue(category.ToString(), out string raw))
            {
                return ModuleLayerOverride.Auto;
            }

            return ParseLayerString(raw);
        }

        public ModuleLayerOverride GetEffectiveCategory(AttachmentCategory category, string presetId)
        {
            ModuleLayerOverride presetRule = GetCategoryForPreset(presetId, category);
            return presetRule != ModuleLayerOverride.Auto ? presetRule : GetCategory(category);
        }

        public bool SetCategory(AttachmentCategory category, ModuleLayerOverride layer)
        {
            if (category == AttachmentCategory.Core)
                return false;

            if (_data.Categories == null)
                _data.Categories = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            string key = category.ToString();
            if (layer == ModuleLayerOverride.Auto)
            {
                if (!_data.Categories.Remove(key))
                    return false;

                Version++;
                Save();
                return true;
            }

            string val = layer.ToString();
            if (_data.Categories.TryGetValue(key, out string existing) &&
                string.Equals(existing, val, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            _data.Categories[key] = val;
            Version++;
            Save();
            return true;
        }

        public bool SetCategoryForPreset(string presetId, AttachmentCategory category, ModuleLayerOverride layer)
        {
            if (category == AttachmentCategory.Core || string.IsNullOrWhiteSpace(presetId))
                return false;

            if (_data.PresetCategories == null)
                _data.PresetCategories = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

            string key = category.ToString();
            if (layer == ModuleLayerOverride.Auto)
            {
                if (!_data.PresetCategories.TryGetValue(presetId, out Dictionary<string, string> existingMap) ||
                    existingMap == null ||
                    !existingMap.Remove(key))
                {
                    return false;
                }

                if (existingMap.Count == 0)
                    _data.PresetCategories.Remove(presetId);

                Version++;
                Save();
                return true;
            }

            if (!_data.PresetCategories.TryGetValue(presetId, out Dictionary<string, string> map) || map == null)
            {
                map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                _data.PresetCategories[presetId] = map;
            }

            string val = layer.ToString();
            if (map.TryGetValue(key, out string existing) &&
                string.Equals(existing, val, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            map[key] = val;
            Version++;
            Save();
            return true;
        }

        public int ComputeWeaponHashMix(Weapon weapon, string presetId = null)
        {
            bool hasGlobal = _data.Templates != null && _data.Templates.Count > 0;
            bool hasPreset = _data.PresetTemplates != null && _data.PresetTemplates.Count > 0;
            bool hasCats = _data.Categories != null && _data.Categories.Count > 0;
            bool hasPresetCats = _data.PresetCategories != null && _data.PresetCategories.Count > 0;
            if (weapon == null || (!hasGlobal && !hasPreset && !hasCats && !hasPresetCats))
                return 0;

            var matched = new SortedDictionary<string, ModuleLayerOverride>(StringComparer.OrdinalIgnoreCase);

            try
            {
                string rootTpl = weapon.StringTemplateId;
                ModuleLayerOverride rootRule = GetEffective(rootTpl, presetId);
                if (rootRule != ModuleLayerOverride.Auto)
                    matched[rootTpl] = rootRule;

                IEnumerable<Mod> mods = weapon.Mods;
                if (mods != null)
                {
                    foreach (Mod mod in mods)
                    {
                        if (mod == null)
                            continue;

                        string tpl = mod.StringTemplateId;
                        if (string.IsNullOrEmpty(tpl))
                            continue;

                        ModuleLayerOverride rule = GetEffective(tpl, presetId);
                        if (rule != ModuleLayerOverride.Auto)
                            matched[tpl] = rule;
                    }
                }
            }
            catch
            {
                // Ignore transient inventory enumeration errors while building icon hashes.
            }

            int catMaskCount = 0;
            for (int i = 0; i < PaintableCategories.Length; i++)
            {
                if (GetEffectiveCategory(PaintableCategories[i], presetId) != ModuleLayerOverride.Auto)
                    catMaskCount++;
            }

            if (matched.Count == 0 && catMaskCount == 0)
                return 0;

            unchecked
            {
                uint hash = 2166136261u;
                hash = (hash ^ (uint)Version) * 16777619u;
                if (!string.IsNullOrEmpty(presetId))
                {
                    for (int i = 0; i < presetId.Length; i++)
                    {
                        hash ^= char.ToLowerInvariant(presetId[i]);
                        hash *= 16777619u;
                    }
                }
                for (int i = 0; i < PaintableCategories.Length; i++)
                {
                    ModuleLayerOverride catRule = GetEffectiveCategory(PaintableCategories[i], presetId);
                    if (catRule == ModuleLayerOverride.Auto)
                        continue;

                    hash = (hash ^ (uint)(i + 17)) * 16777619u;
                    hash = (hash ^ (uint)(int)catRule) * 16777619u;
                }
                foreach (KeyValuePair<string, ModuleLayerOverride> kvp in matched)
                {
                    string key = kvp.Key;
                    for (int i = 0; i < key.Length; i++)
                    {
                        hash ^= char.ToLowerInvariant(key[i]);
                        hash *= 16777619u;
                    }
                    hash = (hash ^ (uint)(int)kvp.Value) * 16777619u;
                }

                int result = (int)hash;
                return result == 0 ? 1 : result;
            }
        }
    }
}
