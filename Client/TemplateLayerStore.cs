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

        public int ComputeWeaponHashMix(Weapon weapon)
        {
            if (weapon == null || _data.Templates == null || _data.Templates.Count == 0)
                return 0;

            var matched = new SortedDictionary<string, ModuleLayerOverride>(StringComparer.OrdinalIgnoreCase);

            try
            {
                string rootTpl = weapon.StringTemplateId;
                ModuleLayerOverride rootRule = Get(rootTpl);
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

                        ModuleLayerOverride rule = Get(tpl);
                        if (rule != ModuleLayerOverride.Auto)
                            matched[tpl] = rule;
                    }
                }
            }
            catch
            {
                // Ignore transient inventory enumeration errors while building icon hashes.
            }

            if (matched.Count == 0)
                return 0;

            unchecked
            {
                uint hash = 2166136261u;
                hash = (hash ^ (uint)Version) * 16777619u;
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
