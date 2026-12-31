using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Logging;

namespace MasteryCamo.Client
{
    public sealed class FavoriteCamoStoreFile
    {
        public int SchemaVersion { get; set; } = 1;
        public List<string> PresetIds { get; set; } = new List<string>();
    }

    public sealed class FavoriteCamoStore
    {
        private readonly string _filePath;
        private readonly ManualLogSource _logger;
        private readonly HashSet<string> _favorites = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public int Count => _favorites.Count;

        public FavoriteCamoStore(ManualLogSource logger)
        {
            _filePath = Path.Combine(BepInEx.Paths.ConfigPath, "MasteryCamo", "favorites.json");
            _logger = logger;
        }

        public void Load()
        {
            _favorites.Clear();
            if (!File.Exists(_filePath))
                return;

            try
            {
                string json = File.ReadAllText(_filePath);
                FavoriteCamoStoreFile parsed = JsonHelper.Deserialize<FavoriteCamoStoreFile>(json);
                if (parsed?.PresetIds == null)
                    return;

                foreach (string id in parsed.PresetIds)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                        _favorites.Add(id.Trim());
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to load favorite camos from '{_filePath}': {ex.Message}");
            }
        }

        public bool IsFavorite(string presetId)
        {
            return !string.IsNullOrEmpty(presetId) && _favorites.Contains(presetId);
        }

        public bool Toggle(string presetId)
        {
            if (string.IsNullOrWhiteSpace(presetId))
                return false;

            string key = presetId.Trim();
            bool added;
            if (_favorites.Contains(key))
            {
                _favorites.Remove(key);
                added = false;
            }
            else
            {
                _favorites.Add(key);
                added = true;
            }

            Save();
            return added;
        }

        private void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                var file = new FavoriteCamoStoreFile
                {
                    SchemaVersion = 1,
                    PresetIds = _favorites.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToList()
                };

                string tmp = _filePath + ".tmp";
                File.WriteAllText(tmp, JsonHelper.Serialize(file, indented: true));
                File.Move(tmp, _filePath, overwrite: true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to save favorite camos to '{_filePath}': {ex.Message}");
            }
        }
    }
}
