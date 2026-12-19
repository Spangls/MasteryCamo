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
    private enum DiskLoadStatus
    {
        Loaded,
        Missing,
        Failed
    }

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
        TryGetProfileStore(profileId, out CamoStoreData store);
        return store;
    }

    public bool TryGetProfileStore(string profileId, out CamoStoreData store)
    {
        if (!IsValidProfileId(profileId))
        {
            store = new CamoStoreData { LoadFailed = true };
            return false;
        }

        lock (_sync)
        {
            if (!TryLoadOrCreateLocked(profileId, out CamoStoreData? loaded) || loaded == null)
            {
                store = new CamoStoreData { LoadFailed = true };
                return false;
            }

            store = SnapshotStore(loaded);
            return true;
        }
    }

    public bool SetAssignment(string profileId, WeaponCamoAssignmentData? assignment)
    {
        return TrySetAssignment(profileId, assignment, out bool changed) && changed;
    }

    public bool TrySetAssignment(string profileId, WeaponCamoAssignmentData? assignment, out bool changed)
    {
        changed = false;
        if (!IsValidProfileId(profileId) || assignment == null || string.IsNullOrWhiteSpace(assignment.WeaponId))
            return false;

        lock (_sync)
        {
            if (!TryLoadOrCreateLocked(profileId, out CamoStoreData? store) || store == null)
                return false;

            CamoStoreData candidate = SnapshotStore(store);
            assignment.UpdatedUtcTicks = assignment.UpdatedUtcTicks > 0 ? assignment.UpdatedUtcTicks : DateTime.UtcNow.Ticks;
            assignment.Stickers ??= new List<StickerSlotData>();
            candidate.Weapons[assignment.WeaponId] = assignment;
            if (!SaveLocked(profileId, candidate))
                return false;

            _profiles[profileId] = candidate;
            changed = true;
            return true;
        }
    }

    public bool ClearAssignment(string profileId, string? weaponId)
    {
        return TryClearAssignment(profileId, weaponId, out bool changed) && changed;
    }

    public bool TryClearAssignment(string profileId, string? weaponId, out bool changed)
    {
        changed = false;
        if (!IsValidProfileId(profileId) || string.IsNullOrWhiteSpace(weaponId))
            return false;

        lock (_sync)
        {
            if (!TryLoadOrCreateLocked(profileId, out CamoStoreData? store) || store == null)
                return false;

            if (!store.Weapons.ContainsKey(weaponId))
                return true;

            CamoStoreData candidate = SnapshotStore(store);
            candidate.Weapons.Remove(weaponId);
            if (!SaveLocked(profileId, candidate))
                return false;

            _profiles[profileId] = candidate;
            changed = true;
            return true;
        }
    }

    public CamoStoreData ImportMissing(string profileId, Dictionary<string, WeaponCamoAssignmentData>? incoming)
    {
        if (!IsValidProfileId(profileId))
            return new CamoStoreData { LoadFailed = true };

        lock (_sync)
        {
            if (!TryLoadOrCreateLocked(profileId, out CamoStoreData? store) || store == null)
                return new CamoStoreData { LoadFailed = true };

            if (incoming == null || incoming.Count == 0)
                return SnapshotStore(store);

            CamoStoreData candidate = SnapshotStore(store);
            int added = 0;
            foreach (KeyValuePair<string, WeaponCamoAssignmentData> kvp in incoming)
            {
                WeaponCamoAssignmentData? item = kvp.Value;
                if (item == null)
                    continue;

                string weaponId = !string.IsNullOrWhiteSpace(item.WeaponId) ? item.WeaponId : kvp.Key;
                if (string.IsNullOrWhiteSpace(weaponId) || candidate.Weapons.ContainsKey(weaponId))
                    continue;

                item.WeaponId = weaponId;
                item.Stickers ??= new List<StickerSlotData>();
                if (item.UpdatedUtcTicks <= 0)
                    item.UpdatedUtcTicks = DateTime.UtcNow.Ticks;

                candidate.Weapons[weaponId] = item;
                added++;
            }

            if (added > 0)
            {
                if (!SaveLocked(profileId, candidate))
                    return new CamoStoreData { LoadFailed = true };

                _profiles[profileId] = candidate;
                logger.Info($"[MasteryCamo.Server] Imported {added} legacy weapon camo assignment(s) into profile '{profileId}'.");
            }

            return SnapshotStore(candidate);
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

            CamoStoreData candidate = SnapshotStore(store);
            foreach ((string oldId, string newId, string tpl) in remaps)
            {
                if (string.IsNullOrWhiteSpace(oldId) || string.IsNullOrWhiteSpace(newId) || string.Equals(oldId, newId, StringComparison.Ordinal))
                    continue;

                if (!candidate.Weapons.TryGetValue(oldId, out WeaponCamoAssignmentData? existing) || existing == null)
                    continue;

                if (!string.IsNullOrEmpty(existing.WeaponTpl) &&
                    !string.IsNullOrEmpty(tpl) &&
                    !string.Equals(existing.WeaponTpl, tpl, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                WeaponCamoAssignmentData cloned = CloneAssignment(existing);
                candidate.Weapons.Remove(oldId);
                cloned.WeaponId = newId;
                cloned.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
                candidate.Weapons[newId] = cloned;
                remapped++;
            }

            if (remapped > 0)
            {
                if (!SaveLocked(profileId, candidate))
                    return 0;

                _profiles[profileId] = candidate;
                logger.Info($"[MasteryCamo.Server] Remapped {remapped} weapon camo assignment(s) for profile '{profileId}' after mail/insurance ID replacement.");
            }
        }

        return remapped;
    }

    private bool TryLoadOrCreateLocked(string profileId, out CamoStoreData? store)
    {
        if (_profiles.TryGetValue(profileId, out store))
            return true;

        DiskLoadStatus status = TryReadFromDisk(profileId, out CamoStoreData? loaded);
        if (status == DiskLoadStatus.Loaded && loaded != null)
        {
            loaded.Weapons ??= new Dictionary<string, WeaponCamoAssignmentData>(StringComparer.Ordinal);
            _profiles[profileId] = loaded;
            store = loaded;
            return true;
        }

        if (status == DiskLoadStatus.Missing)
        {
            var created = new CamoStoreData();
            _profiles[profileId] = created;
            store = created;
            return true;
        }

        store = null;
        return false;
    }

    private bool TryGetExistingStoreLocked(string profileId, out CamoStoreData? store)
    {
        if (_profiles.TryGetValue(profileId, out store))
            return true;

        DiskLoadStatus status = TryReadFromDisk(profileId, out store);
        if (status == DiskLoadStatus.Loaded && store != null)
        {
            store.Weapons ??= new Dictionary<string, WeaponCamoAssignmentData>(StringComparer.Ordinal);
            _profiles[profileId] = store;
            return true;
        }

        store = null;
        return false;
    }

    private DiskLoadStatus TryReadFromDisk(string profileId, out CamoStoreData? data)
    {
        data = null;
        string filePath = GetProfileFilePath(profileId);
        if (!File.Exists(filePath))
            return DiskLoadStatus.Missing;

        try
        {
            string json = File.ReadAllText(filePath);
            CamoStoreData? parsed = JsonSerializer.Deserialize<CamoStoreData>(json, JsonOptions);
            if (parsed == null)
            {
                logger.Warning($"[MasteryCamo.Server] Camo assignments file '{filePath}' deserialized to null.");
                TryBackupCorruptFile(filePath);
                return DiskLoadStatus.Failed;
            }

            data = new CamoStoreData
            {
                SchemaVersion = parsed.SchemaVersion > 0 ? parsed.SchemaVersion : 1,
                Weapons = parsed.Weapons != null
                    ? new Dictionary<string, WeaponCamoAssignmentData>(parsed.Weapons, StringComparer.Ordinal)
                    : new Dictionary<string, WeaponCamoAssignmentData>(StringComparer.Ordinal)
            };
            return DiskLoadStatus.Loaded;
        }
        catch (Exception ex)
        {
            logger.Warning($"[MasteryCamo.Server] Failed to read camo assignments from '{filePath}': {ex.Message}");
            TryBackupCorruptFile(filePath);
            return DiskLoadStatus.Failed;
        }
    }

    private void TryBackupCorruptFile(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                return;

            string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            string backupPath = $"{filePath}.corrupt-{stamp}.bak";
            for (int i = 1; File.Exists(backupPath) && i < 100; i++)
                backupPath = $"{filePath}.corrupt-{stamp}-{i}.bak";

            if (!File.Exists(backupPath))
                File.Copy(filePath, backupPath, overwrite: false);
        }
        catch (Exception ex)
        {
            logger.Warning($"[MasteryCamo.Server] Failed to back up corrupt file '{filePath}': {ex.Message}");
        }
    }

    private bool SaveLocked(string profileId, CamoStoreData store)
    {
        string filePath = GetProfileFilePath(profileId);
        string tmpPath = filePath + ".tmp";
        try
        {
            Directory.CreateDirectory(_storageDir);
            string json = JsonSerializer.Serialize(store, JsonOptions);
            File.WriteAllText(tmpPath, json);
            File.Move(tmpPath, filePath, overwrite: true);
            return true;
        }
        catch (Exception ex)
        {
            logger.Warning($"[MasteryCamo.Server] Failed to save camo assignments to '{filePath}': {ex.Message}");
            try
            {
                if (File.Exists(tmpPath))
                    File.Delete(tmpPath);
            }
            catch
            {
                // Ignore cleanup error.
            }
            return false;
        }
    }

    private static WeaponCamoAssignmentData CloneAssignment(WeaponCamoAssignmentData src)
    {
        string json = JsonSerializer.Serialize(src, JsonOptions);
        return JsonSerializer.Deserialize<WeaponCamoAssignmentData>(json, JsonOptions) ?? new WeaponCamoAssignmentData();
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
