using System.Reflection;
using System.Text.Json;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;

namespace MasteryCamo.Server;

/// <summary>
/// Thread-safe per-profile persistence for weapon camo and sticker assignments stored outside mod folders.
/// </summary>
[Injectable(InjectionType.Singleton)]
public sealed class CamoAssignmentService(ISptLogger<CamoAssignmentService> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly object _sync = new();
    private readonly Dictionary<string, CamoStoreData> _profiles = new(StringComparer.Ordinal);
    private readonly string _storageDir = ResolveStorageDir();

    public CamoStoreData GetProfileStore(string profileId)
    {
        if (!IsValidProfileId(profileId))
            return new CamoStoreData();

        lock (_sync)
        {
            CamoStoreData store = LoadOrCreateLocked(profileId);
            return SnapshotStore(store);
        }
    }

    public bool SetAssignment(string profileId, WeaponCamoAssignmentData? assignment)
    {
        if (!IsValidProfileId(profileId) || assignment == null || string.IsNullOrWhiteSpace(assignment.WeaponId))
            return false;

        lock (_sync)
        {
            CamoStoreData store = LoadOrCreateLocked(profileId);
            assignment.UpdatedUtcTicks = assignment.UpdatedUtcTicks > 0 ? assignment.UpdatedUtcTicks : DateTime.UtcNow.Ticks;
            assignment.Stickers ??= new List<StickerSlotData>();
            store.Weapons[assignment.WeaponId] = assignment;
            SaveLocked(profileId, store);
            return true;
        }
    }

    public bool ClearAssignment(string profileId, string? weaponId)
    {
        if (!IsValidProfileId(profileId) || string.IsNullOrWhiteSpace(weaponId))
            return false;

        lock (_sync)
        {
            CamoStoreData store = LoadOrCreateLocked(profileId);
            if (!store.Weapons.Remove(weaponId))
                return false;

            SaveLocked(profileId, store);
            return true;
        }
    }

    public CamoStoreData ImportMissing(string profileId, Dictionary<string, WeaponCamoAssignmentData>? incoming)
    {
        if (!IsValidProfileId(profileId))
            return new CamoStoreData();

        lock (_sync)
        {
            CamoStoreData store = LoadOrCreateLocked(profileId);
            if (incoming == null || incoming.Count == 0)
                return SnapshotStore(store);

            int added = 0;
            foreach (KeyValuePair<string, WeaponCamoAssignmentData> kvp in incoming)
            {
                WeaponCamoAssignmentData? item = kvp.Value;
                if (item == null)
                    continue;

                string weaponId = !string.IsNullOrWhiteSpace(item.WeaponId) ? item.WeaponId : kvp.Key;
                if (string.IsNullOrWhiteSpace(weaponId) || store.Weapons.ContainsKey(weaponId))
                    continue;

                item.WeaponId = weaponId;
                item.Stickers ??= new List<StickerSlotData>();
                if (item.UpdatedUtcTicks <= 0)
                    item.UpdatedUtcTicks = DateTime.UtcNow.Ticks;

                store.Weapons[weaponId] = item;
                added++;
            }

            if (added > 0)
            {
                SaveLocked(profileId, store);
                logger.Info($"[MasteryCamo.Server] Imported {added} legacy weapon camo assignment(s) into profile '{profileId}'.");
            }

            return SnapshotStore(store);
        }
    }

    public int RemapWeaponIds(string profileId, IReadOnlyList<(string OldId, string NewId, string Template)> remaps)
    {
        if (!IsValidProfileId(profileId) || remaps == null || remaps.Count == 0)
            return 0;

        int remapped = 0;
        lock (_sync)
        {
            if (!TryGetExistingStoreLocked(profileId, out CamoStoreData? store) || store == null || store.Weapons.Count == 0)
                return 0;

            foreach ((string oldId, string newId, string tpl) in remaps)
            {
                if (string.IsNullOrWhiteSpace(oldId) || string.IsNullOrWhiteSpace(newId) || string.Equals(oldId, newId, StringComparison.Ordinal))
                    continue;

                if (!store.Weapons.TryGetValue(oldId, out WeaponCamoAssignmentData? existing) || existing == null)
                    continue;

                if (!string.IsNullOrEmpty(existing.WeaponTpl) &&
                    !string.IsNullOrEmpty(tpl) &&
                    !string.Equals(existing.WeaponTpl, tpl, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                store.Weapons.Remove(oldId);
                existing.WeaponId = newId;
                existing.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
                store.Weapons[newId] = existing;
                remapped++;
            }

            if (remapped > 0)
            {
                SaveLocked(profileId, store);
                logger.Info($"[MasteryCamo.Server] Remapped {remapped} weapon camo assignment(s) for profile '{profileId}' after mail/insurance ID replacement.");
            }
        }

        return remapped;
    }

    private CamoStoreData LoadOrCreateLocked(string profileId)
    {
        if (_profiles.TryGetValue(profileId, out CamoStoreData? cached))
            return cached;

        CamoStoreData loaded = ReadFromDisk(profileId) ?? new CamoStoreData();
        loaded.Weapons ??= new Dictionary<string, WeaponCamoAssignmentData>(StringComparer.Ordinal);
        _profiles[profileId] = loaded;
        return loaded;
    }

    private bool TryGetExistingStoreLocked(string profileId, out CamoStoreData? store)
    {
        if (_profiles.TryGetValue(profileId, out store))
            return true;

        string filePath = GetProfileFilePath(profileId);
        if (!File.Exists(filePath))
        {
            store = null;
            return false;
        }

        store = ReadFromDisk(profileId);
        if (store != null)
        {
            store.Weapons ??= new Dictionary<string, WeaponCamoAssignmentData>(StringComparer.Ordinal);
            _profiles[profileId] = store;
            return true;
        }

        return false;
    }

    private CamoStoreData? ReadFromDisk(string profileId)
    {
        string filePath = GetProfileFilePath(profileId);
        if (!File.Exists(filePath))
            return null;

        try
        {
            string json = File.ReadAllText(filePath);
            CamoStoreData? parsed = JsonSerializer.Deserialize<CamoStoreData>(json, JsonOptions);
            if (parsed == null)
                return null;

            return new CamoStoreData
            {
                SchemaVersion = parsed.SchemaVersion > 0 ? parsed.SchemaVersion : 1,
                Weapons = parsed.Weapons != null
                    ? new Dictionary<string, WeaponCamoAssignmentData>(parsed.Weapons, StringComparer.Ordinal)
                    : new Dictionary<string, WeaponCamoAssignmentData>(StringComparer.Ordinal)
            };
        }
        catch (Exception ex)
        {
            logger.Warning($"[MasteryCamo.Server] Failed to read camo assignments from '{filePath}': {ex.Message}");
            return null;
        }
    }

    private void SaveLocked(string profileId, CamoStoreData store)
    {
        string filePath = GetProfileFilePath(profileId);
        string tmpPath = filePath + ".tmp";
        try
        {
            Directory.CreateDirectory(_storageDir);
            string json = JsonSerializer.Serialize(store, JsonOptions);
            File.WriteAllText(tmpPath, json);
            File.Move(tmpPath, filePath, overwrite: true);
        }
        catch (Exception ex)
        {
            logger.Warning($"[MasteryCamo.Server] Failed to save camo assignments to '{filePath}': {ex.Message}");
        }
    }

    private string GetProfileFilePath(string profileId) => Path.Combine(_storageDir, profileId + ".json");

    private static CamoStoreData SnapshotStore(CamoStoreData source) => new()
    {
        SchemaVersion = source.SchemaVersion,
        Weapons = new Dictionary<string, WeaponCamoAssignmentData>(source.Weapons, StringComparer.Ordinal)
    };

    private static bool IsValidProfileId(string? profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId))
            return false;

        for (int i = 0; i < profileId.Length; i++)
        {
            char c = profileId[i];
            bool ok = (c >= 'a' && c <= 'z') ||
                      (c >= 'A' && c <= 'Z') ||
                      (c >= '0' && c <= '9') ||
                      c == '_' || c == '-';
            if (!ok)
                return false;
        }

        return true;
    }

    private static string ResolveStorageDir()
    {
        string modDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? AppContext.BaseDirectory;
        DirectoryInfo? modsDir = Directory.GetParent(modDir);
        DirectoryInfo? userDir = modsDir?.Parent;
        if (modsDir != null &&
            userDir != null &&
            string.Equals(modsDir.Name, "mods", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(userDir.Name, "user", StringComparison.OrdinalIgnoreCase))
        {
            return Path.Combine(userDir.FullName, "MasteryCamo");
        }

        return Path.Combine(AppContext.BaseDirectory, "user", "MasteryCamo");
    }
}
