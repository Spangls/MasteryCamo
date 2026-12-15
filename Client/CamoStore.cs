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
    }
}
