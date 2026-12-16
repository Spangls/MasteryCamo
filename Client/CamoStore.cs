using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using Newtonsoft.Json;

namespace MasteryCamo.Client
{
    public sealed class CamoStore
    {
        private readonly string _filePath;
        private readonly ManualLogSource _logger;
        private CamoStoreFile _data = new CamoStoreFile();

        public CamoStore(string pluginDir, ManualLogSource logger)
        {
            _filePath = Path.Combine(pluginDir, "data", "assignments.json");
            _logger = logger;
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    _data = new CamoStoreFile();
                    return;
                }

                string json = File.ReadAllText(_filePath);
                var parsed = JsonConvert.DeserializeObject<CamoStoreFile>(json);
                _data = parsed ?? new CamoStoreFile();
                if (_data.Weapons == null)
                    _data.Weapons = new Dictionary<string, WeaponCamoAssignment>(StringComparer.Ordinal);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to load camo assignments from '{_filePath}': {ex.Message}");
                _data = new CamoStoreFile();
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
                _logger.LogWarning($"Failed to save camo assignments to '{_filePath}': {ex.Message}");
            }
        }

        public WeaponCamoAssignment Get(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
                return null;

            return _data.Weapons.TryGetValue(weaponId, out var assignment) ? assignment : null;
        }

        public void Set(WeaponCamoAssignment assignment)
        {
            if (assignment == null || string.IsNullOrEmpty(assignment.WeaponId))
                return;

            assignment.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
            _data.Weapons[assignment.WeaponId] = assignment;
            Save();
        }

        public bool Clear(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
                return false;

            if (!_data.Weapons.Remove(weaponId))
                return false;

            Save();
            return true;
        }

        private const uint IconHashVersionSalt = 2u;

        public int ComputeIconHashMix(string weaponId, int reloadGeneration)
        {
            WeaponCamoAssignment a = Get(weaponId);
            if (a == null || string.IsNullOrEmpty(a.PresetId))
                return 0;

            unchecked
            {
                uint hash = 2166136261u;
                hash = (hash ^ IconHashVersionSalt) * 16777619u;
                for (int i = 0; i < a.PresetId.Length; i++)
                {
                    hash ^= char.ToLowerInvariant(a.PresetId[i]);
                    hash *= 16777619u;
                }

                uint flags = (a.PaintOptics ? 1u : 0u)
                           | (a.PaintMuzzles ? 2u : 0u)
                           | (a.PaintMagazines ? 4u : 0u)
                           | (a.PaintTactical ? 8u : 0u);
                hash = (hash ^ flags) * 16777619u;

                float clampedScale = a.TextureScale > 0.05f ? a.TextureScale : 1.0f;
                uint scaleInt = (uint)Math.Round(clampedScale * 100.0);
                hash = (hash ^ scaleInt) * 16777619u;

                ulong ticks = (ulong)a.UpdatedUtcTicks;
                hash = (hash ^ (uint)(ticks & 0xFFFFFFFFUL)) * 16777619u;
                hash = (hash ^ (uint)(ticks >> 32)) * 16777619u;

                if (reloadGeneration > 1)
                    hash = (hash ^ (uint)reloadGeneration) * 16777619u;

                int result = (int)hash;
                return result == 0 ? 1 : result;
            }
        }
    }
}
