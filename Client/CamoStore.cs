using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Logging;
using Newtonsoft.Json;
using SPT.Common.Http;

namespace MasteryCamo.Client
{
    public sealed class CamoStore
    {
        private sealed class CamoAckResponse
        {
            public bool Ok { get; set; }
            public bool Changed { get; set; }
        }

        private sealed class PendingMutation
        {
            public string ProfileId;
            public long Sequence;
            public bool IsClear;
            public string WeaponId;
            public WeaponCamoAssignment AssignmentSnapshot;
        }

        private const string RouteGet = "/masterycamo/assignments";
        private const string RouteSet = "/masterycamo/assignments/set";
        private const string RouteClear = "/masterycamo/assignments/clear";
        private const string RouteImport = "/masterycamo/assignments/import";
        private static readonly long SyncCooldownTicks = TimeSpan.FromSeconds(2).Ticks;

        private readonly string _configDir;
        private readonly string _profilesDir;
        private readonly string _legacyConfigFilePath;
        private readonly string _legacyMigratedFilePath;
        private readonly string _legacyPluginFilePath;
        private readonly ManualLogSource _logger;
        private readonly object _pushLock = new object();
        private readonly Dictionary<string, PendingMutation> _pendingMutations = new Dictionary<string, PendingMutation>(StringComparer.Ordinal);
        private Task _pendingPush = Task.CompletedTask;
        private long _mutationSeq;
        private CamoStoreFile _data = new CamoStoreFile();
        private readonly Dictionary<string, WeaponCamoAssignment> _ephemeralWeapons = new Dictionary<string, WeaponCamoAssignment>(StringComparer.Ordinal);
        private string _activeProfileId = string.Empty;
        private bool _loadedFromUnmigratedLegacy;
        private long _lastSyncUtcTicks;
        private bool _loggedSyncWarning;

        public bool HasSyncedFromServer { get; private set; }

        public CamoStore(string pluginDir, ManualLogSource logger)
        {
            _configDir = Path.Combine(BepInEx.Paths.ConfigPath, "MasteryCamo");
            _profilesDir = Path.Combine(_configDir, "profiles");
            _legacyConfigFilePath = Path.Combine(_configDir, "assignments.json");
            _legacyMigratedFilePath = Path.Combine(_configDir, "assignments.legacy.migrated.json");
            _legacyPluginFilePath = Path.Combine(pluginDir, "data", "assignments.json");
            _logger = logger;
        }

        public void Load()
        {
            string sessionId = SanitizeProfileId(RequestHandler.SessionId);
            if (!string.IsNullOrEmpty(sessionId))
            {
                LoadForProfile(sessionId);
                return;
            }

            _activeProfileId = string.Empty;
            _loadedFromUnmigratedLegacy = false;
            _data = new CamoStoreFile();
        }

        private void LoadForProfile(string profileId)
        {
            _activeProfileId = profileId;
            _loadedFromUnmigratedLegacy = false;

            string profilePath = GetProfileCachePath(profileId);
            if (TryReadStoreFile(profilePath, out CamoStoreFile loaded, out bool corrupt))
            {
                loaded.ProfileId = profileId;
                _data = loaded;
                return;
            }

            if (corrupt)
            {
                _data = new CamoStoreFile { ProfileId = profileId };
                return;
            }

            if (!HasAnyProfileCacheFiles() && !File.Exists(_legacyMigratedFilePath))
            {
                if (TryReadLegacyStore(_legacyConfigFilePath, profileId, out CamoStoreFile legacy) ||
                    TryReadLegacyStore(_legacyPluginFilePath, profileId, out legacy))
                {
                    legacy.ProfileId = profileId;
                    _data = legacy;
                    _loadedFromUnmigratedLegacy = true;
                    _logger.LogInfo($"Loaded legacy camo assignments for one-time migration into profile '{profileId}'.");
                    return;
                }
            }

            _data = new CamoStoreFile { ProfileId = profileId };
        }

        private bool TryReadLegacyStore(string path, string profileId, out CamoStoreFile result)
        {
            result = null;
            if (!TryReadStoreFile(path, out CamoStoreFile parsed, out _))
                return false;

            if (!string.IsNullOrEmpty(parsed.ProfileId) && !string.Equals(parsed.ProfileId, profileId, StringComparison.Ordinal))
                return false;

            result = parsed;
            return true;
        }

        private bool HasAnyProfileCacheFiles()
        {
            try
            {
                return Directory.Exists(_profilesDir) && Directory.GetFiles(_profilesDir, "*.json").Length > 0;
            }
            catch
            {
                return false;
            }
        }

        private string GetProfileCachePath(string profileId) => Path.Combine(_profilesDir, profileId + ".json");

        private static string SanitizeProfileId(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                bool ok = (c >= 'a' && c <= 'z') ||
                          (c >= 'A' && c <= 'Z') ||
                          (c >= '0' && c <= '9') ||
                          c == '_' || c == '-';
                if (!ok)
                    return string.Empty;
            }
            return raw;
        }

        private bool EnsureActiveProfileMatchesSession()
        {
            string sessionId = SanitizeProfileId(RequestHandler.SessionId);
            if (string.IsNullOrEmpty(sessionId))
                return false;

            if (!string.Equals(_activeProfileId, sessionId, StringComparison.Ordinal))
            {
                if (!string.IsNullOrEmpty(_activeProfileId))
                    WaitForPendingPush(1500);

                _ephemeralWeapons.Clear();
                HasSyncedFromServer = false;
                _lastSyncUtcTicks = 0;
                LoadForProfile(sessionId);
            }
            return true;
        }

        public void Save()
        {
            string profileId = !string.IsNullOrEmpty(_activeProfileId)
                ? _activeProfileId
                : SanitizeProfileId(RequestHandler.SessionId);
            if (string.IsNullOrEmpty(profileId))
                return;

            string filePath = GetProfileCachePath(profileId);
            string tmpPath = filePath + ".tmp";
            try
            {
                Directory.CreateDirectory(_profilesDir);
                _data.ProfileId = profileId;
                string json = JsonConvert.SerializeObject(_data, Formatting.Indented);
                File.WriteAllText(tmpPath, json);
                ReplaceFileAtomic(tmpPath, filePath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to save camo assignments to '{filePath}': {ex.Message}");
                try
                {
                    if (File.Exists(tmpPath))
                        File.Delete(tmpPath);
                }
                catch
                {
                    // Ignore cleanup error.
                }
            }
        }

        private static void ReplaceFileAtomic(string tmpPath, string targetPath)
        {
            if (File.Exists(targetPath))
            {
                try
                {
                    File.Replace(tmpPath, targetPath, null);
                    return;
                }
                catch
                {
                    File.Copy(tmpPath, targetPath, true);
                    File.Delete(tmpPath);
                    return;
                }
            }

            File.Move(tmpPath, targetPath);
        }

        public WeaponCamoAssignment Get(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
                return null;

            if (_data.Weapons.TryGetValue(weaponId, out var assignment))
                return assignment;

            return _ephemeralWeapons.TryGetValue(weaponId, out var ephemeral) ? ephemeral : null;
        }

        public void SetEphemeral(WeaponCamoAssignment assignment)
        {
            if (assignment == null || string.IsNullOrEmpty(assignment.WeaponId))
                return;

            assignment.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
            _ephemeralWeapons[assignment.WeaponId] = assignment;
        }

        public bool PromoteEphemeral(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId) || !_ephemeralWeapons.TryGetValue(weaponId, out var ephemeral))
                return false;

            _ephemeralWeapons.Remove(weaponId);
            if (_data.Weapons.ContainsKey(weaponId))
                return false;

            Set(ephemeral);
            return true;
        }

        public void ClearEphemeral()
        {
            _ephemeralWeapons.Clear();
        }

        public void SetMemoryOnly(WeaponCamoAssignment assignment)
        {
            if (assignment == null || string.IsNullOrEmpty(assignment.WeaponId))
                return;

            assignment.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
            _data.Weapons[assignment.WeaponId] = assignment;
        }

        public void Set(WeaponCamoAssignment assignment)
        {
            if (assignment == null || string.IsNullOrEmpty(assignment.WeaponId))
                return;

            EnsureActiveProfileMatchesSession();
            SetMemoryOnly(assignment);
            Save();

            if (string.IsNullOrEmpty(_activeProfileId))
                return;

            WeaponCamoAssignment snapshot = CloneAssignment(assignment);
            string payload = JsonConvert.SerializeObject(new { Assignment = snapshot });
            long seq = RecordPendingMutation(_activeProfileId, assignment.WeaponId, isClear: false, snapshot);
            EnqueueServerPush(_activeProfileId, assignment.WeaponId, seq, RouteSet, payload);
        }

        public bool Clear(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
                return false;

            EnsureActiveProfileMatchesSession();
            bool removedEphemeral = _ephemeralWeapons.Remove(weaponId);
            if (!_data.Weapons.Remove(weaponId))
                return removedEphemeral;

            Save();

            if (!string.IsNullOrEmpty(_activeProfileId))
            {
                string payload = JsonConvert.SerializeObject(new { WeaponId = weaponId });
                long seq = RecordPendingMutation(_activeProfileId, weaponId, isClear: true, null);
                EnqueueServerPush(_activeProfileId, weaponId, seq, RouteClear, payload);
            }
            return true;
        }

        public bool SyncFromServer(bool force = false)
        {
            if (!EnsureActiveProfileMatchesSession())
                return false;

            string sessionId = _activeProfileId;
            long nowTicks = DateTime.UtcNow.Ticks;
            if (!force && HasSyncedFromServer && (nowTicks - _lastSyncUtcTicks) < SyncCooldownTicks)
                return false;

            WaitForPendingPush(2000);
            RetryPendingMutationsSync(sessionId);

            try
            {
                string response = RequestHandler.GetJson(RouteGet);
                if (string.IsNullOrWhiteSpace(response))
                    return false;

                CamoStoreFile serverData = JsonConvert.DeserializeObject<CamoStoreFile>(response);
                if (serverData == null || serverData.LoadFailed)
                {
                    if (!_loggedSyncWarning)
                    {
                        _loggedSyncWarning = true;
                        _logger.LogWarning("Server reported storage failure when loading camo assignments; keeping local cache.");
                    }
                    return false;
                }

                bool serverEmpty = serverData.Weapons == null || serverData.Weapons.Count == 0;
                bool canImportLocal = _loadedFromUnmigratedLegacy || string.Equals(_data.ProfileId, sessionId, StringComparison.Ordinal);

                // One-time import only from unmigrated legacy file or this profile's own local cache.
                if (!HasSyncedFromServer &&
                    serverEmpty &&
                    _data.Weapons != null &&
                    _data.Weapons.Count > 0 &&
                    canImportLocal)
                {
                    string importPayload = JsonConvert.SerializeObject(new { Weapons = _data.Weapons });
                    string importResponse = RequestHandler.PostJson(RouteImport, importPayload);
                    CamoStoreFile imported = !string.IsNullOrWhiteSpace(importResponse)
                        ? JsonConvert.DeserializeObject<CamoStoreFile>(importResponse)
                        : null;
                    if (imported == null || imported.LoadFailed)
                    {
                        if (!_loggedSyncWarning)
                        {
                            _loggedSyncWarning = true;
                            _logger.LogWarning("Failed to import local camo assignments into server profile; keeping local cache.");
                        }
                        return false;
                    }

                    serverData = imported;
                    if (_loadedFromUnmigratedLegacy)
                    {
                        MarkLegacyFileMigrated();
                        _loadedFromUnmigratedLegacy = false;
                    }
                }

                serverData.Weapons = serverData.Weapons != null
                    ? new Dictionary<string, WeaponCamoAssignment>(serverData.Weapons, StringComparer.Ordinal)
                    : new Dictionary<string, WeaponCamoAssignment>(StringComparer.Ordinal);

                ApplyPendingMutationsOverlay(sessionId, serverData.Weapons);

                serverData.ProfileId = sessionId;
                _data = serverData;
                HasSyncedFromServer = true;
                _lastSyncUtcTicks = DateTime.UtcNow.Ticks;
                _loggedSyncWarning = false;
                Save();
                return true;
            }
            catch (Exception ex)
            {
                if (!_loggedSyncWarning)
                {
                    _loggedSyncWarning = true;
                    _logger.LogWarning($"Failed to sync camo assignments from server: {ex.Message}");
                }
                return false;
            }
        }

        private void MarkLegacyFileMigrated()
        {
            try
            {
                if (File.Exists(_legacyConfigFilePath) && !File.Exists(_legacyMigratedFilePath))
                    File.Move(_legacyConfigFilePath, _legacyMigratedFilePath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to archive migrated legacy file '{_legacyConfigFilePath}': {ex.Message}");
            }
        }

        private bool TryReadStoreFile(string path, out CamoStoreFile result, out bool corrupt)
        {
            result = null;
            corrupt = false;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return false;

            try
            {
                string json = File.ReadAllText(path);
                CamoStoreFile parsed = JsonConvert.DeserializeObject<CamoStoreFile>(json);
                if (parsed == null)
                {
                    corrupt = true;
                    TryBackupCorruptFile(path);
                    return false;
                }

                if (parsed.Weapons == null)
                    parsed.Weapons = new Dictionary<string, WeaponCamoAssignment>(StringComparer.Ordinal);
                else
                    parsed.Weapons = new Dictionary<string, WeaponCamoAssignment>(parsed.Weapons, StringComparer.Ordinal);

                result = parsed;
                return true;
            }
            catch (Exception ex)
            {
                corrupt = true;
                _logger.LogWarning($"Failed to load camo assignments from '{path}': {ex.Message}");
                TryBackupCorruptFile(path);
                return false;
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
                    File.Copy(filePath, backupPath, false);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to back up corrupt file '{filePath}': {ex.Message}");
            }
        }

        private static WeaponCamoAssignment CloneAssignment(WeaponCamoAssignment src)
        {
            string json = JsonConvert.SerializeObject(src);
            return JsonConvert.DeserializeObject<WeaponCamoAssignment>(json) ?? src;
        }

        private long RecordPendingMutation(string profileId, string weaponId, bool isClear, WeaponCamoAssignment snapshot)
        {
            lock (_pushLock)
            {
                long seq = ++_mutationSeq;
                _pendingMutations[weaponId] = new PendingMutation
                {
                    ProfileId = profileId,
                    Sequence = seq,
                    IsClear = isClear,
                    WeaponId = weaponId,
                    AssignmentSnapshot = snapshot
                };
                return seq;
            }
        }

        private void ConfirmPendingMutation(string profileId, string weaponId, long seq)
        {
            lock (_pushLock)
            {
                if (_pendingMutations.TryGetValue(weaponId, out PendingMutation cur) &&
                    cur.Sequence == seq &&
                    string.Equals(cur.ProfileId, profileId, StringComparison.Ordinal))
                {
                    _pendingMutations.Remove(weaponId);
                }
            }
        }

        private void RetryPendingMutationsSync(string profileId)
        {
            List<PendingMutation> pending = null;
            lock (_pushLock)
            {
                foreach (PendingMutation m in _pendingMutations.Values)
                {
                    if (string.Equals(m.ProfileId, profileId, StringComparison.Ordinal))
                    {
                        if (pending == null)
                            pending = new List<PendingMutation>();
                        pending.Add(m);
                    }
                }
            }

            if (pending == null)
                return;

            pending.Sort((a, b) => a.Sequence.CompareTo(b.Sequence));
            for (int i = 0; i < pending.Count; i++)
            {
                PendingMutation m = pending[i];
                string route = m.IsClear ? RouteClear : RouteSet;
                string payload = m.IsClear
                    ? JsonConvert.SerializeObject(new { WeaponId = m.WeaponId })
                    : JsonConvert.SerializeObject(new { Assignment = m.AssignmentSnapshot });
                try
                {
                    string response = RequestHandler.PostJson(route, payload);
                    if (IsAckOk(response))
                        ConfirmPendingMutation(m.ProfileId, m.WeaponId, m.Sequence);
                }
                catch (Exception ex)
                {
                    if (!_loggedSyncWarning)
                    {
                        _loggedSyncWarning = true;
                        _logger.LogWarning($"Failed to retry camo mutation to '{route}': {ex.Message}");
                    }
                }
            }
        }

        private void ApplyPendingMutationsOverlay(string profileId, Dictionary<string, WeaponCamoAssignment> target)
        {
            lock (_pushLock)
            {
                foreach (PendingMutation m in _pendingMutations.Values)
                {
                    if (!string.Equals(m.ProfileId, profileId, StringComparison.Ordinal))
                        continue;

                    if (m.IsClear)
                        target.Remove(m.WeaponId);
                    else if (m.AssignmentSnapshot != null)
                        target[m.WeaponId] = CloneAssignment(m.AssignmentSnapshot);
                }
            }
        }

        private static bool IsAckOk(string response)
        {
            if (string.IsNullOrWhiteSpace(response))
                return false;

            try
            {
                CamoAckResponse ack = JsonConvert.DeserializeObject<CamoAckResponse>(response);
                return ack != null && ack.Ok;
            }
            catch
            {
                return false;
            }
        }

        private void EnqueueServerPush(string profileId, string weaponId, long seq, string route, string jsonPayload)
        {
            if (string.IsNullOrEmpty(RequestHandler.SessionId))
                return;

            lock (_pushLock)
            {
                _pendingPush = _pendingPush.ContinueWith(_ => PushPayloadAsync(profileId, weaponId, seq, route, jsonPayload)).Unwrap();
            }
        }

        private async Task PushPayloadAsync(string profileId, string weaponId, long seq, string route, string jsonPayload)
        {
            try
            {
                string response = await RequestHandler.PostJsonAsync(route, jsonPayload).ConfigureAwait(false);
                if (IsAckOk(response))
                {
                    ConfirmPendingMutation(profileId, weaponId, seq);
                }
                else if (!_loggedSyncWarning)
                {
                    _loggedSyncWarning = true;
                    _logger.LogWarning($"Server rejected camo mutation on '{route}'; keeping pending retry.");
                }
            }
            catch (Exception ex)
            {
                if (!_loggedSyncWarning)
                {
                    _loggedSyncWarning = true;
                    _logger.LogWarning($"Failed to push camo assignments to '{route}': {ex.Message}");
                }
            }
        }

        private bool WaitForPendingPush(int timeoutMs)
        {
            Task pushTask;
            lock (_pushLock)
            {
                pushTask = _pendingPush;
            }

            if (pushTask == null || pushTask.IsCompleted)
                return true;

            try
            {
                return pushTask.Wait(timeoutMs);
            }
            catch
            {
                // PushPayloadAsync handles logging.
                return true;
            }
        }

        private const uint IconHashVersionSalt = 5u;

        public int ComputeIconHashMix(string weaponId, int reloadGeneration)
        {
            WeaponCamoAssignment a = Get(weaponId);
            if (a == null || !a.HasAnyEffect)
                return 0;

            unchecked
            {
                uint hash = 2166136261u;
                hash = (hash ^ IconHashVersionSalt) * 16777619u;

                if (!string.IsNullOrEmpty(a.PresetId))
                {
                    for (int i = 0; i < a.PresetId.Length; i++)
                    {
                        hash ^= char.ToLowerInvariant(a.PresetId[i]);
                        hash *= 16777619u;
                    }
                }

                uint flags = (a.PaintOptics ? 1u : 0u)
                           | (a.PaintMuzzles ? 2u : 0u)
                           | (a.PaintMagazines ? 4u : 0u)
                           | (a.PaintTactical ? 8u : 0u)
                           | (a.PaintForegrips ? 16u : 0u);
                hash = (hash ^ flags) * 16777619u;

                float clampedScale = a.TextureScale > 0.05f ? a.TextureScale : 1.0f;
                uint scaleInt = (uint)Math.Round(clampedScale * 100.0);
                hash = (hash ^ scaleInt) * 16777619u;
                hash = (hash ^ (uint)(a.TextureRotationSteps & 3)) * 16777619u;
                hash = (hash ^ (uint)Math.Round(a.TextureOffsetX * 100.0)) * 16777619u;
                hash = (hash ^ (uint)Math.Round(a.TextureOffsetY * 100.0)) * 16777619u;

                if (a.ModuleOverrides != null && a.ModuleOverrides.Count > 0)
                {
                    var keys = new List<string>(a.ModuleOverrides.Keys);
                    keys.Sort(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < keys.Count; i++)
                    {
                        string key = keys[i];
                        int ov = a.ModuleOverrides[key];
                        if (ov == 0 || string.IsNullOrEmpty(key))
                            continue;

                        for (int c = 0; c < key.Length; c++)
                        {
                            hash ^= char.ToLowerInvariant(key[c]);
                            hash *= 16777619u;
                        }
                        hash = (hash ^ (uint)ov) * 16777619u;
                    }
                }

                if (a.CategoryOverrides != null && a.CategoryOverrides.Count > 0)
                {
                    var catKeys = new List<string>(a.CategoryOverrides.Keys);
                    catKeys.Sort(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < catKeys.Count; i++)
                    {
                        string key = catKeys[i];
                        int ov = a.CategoryOverrides[key];
                        if (ov == 0 || string.IsNullOrEmpty(key))
                            continue;

                        for (int c = 0; c < key.Length; c++)
                        {
                            hash ^= char.ToLowerInvariant(key[c]);
                            hash *= 16777619u;
                        }
                        hash = (hash ^ (uint)ov) * 16777619u;
                    }
                }

                if (a.Stickers != null)
                {
                    for (int i = 0; i < a.Stickers.Count && i < 8; i++)
                    {
                        StickerSlotConfig s = a.Stickers[i];
                        if (s == null || string.IsNullOrEmpty(s.StickerId))
                            continue;

                        hash = (hash ^ (uint)(i + 1)) * 16777619u;
                        for (int c = 0; c < s.StickerId.Length; c++)
                        {
                            hash ^= char.ToLowerInvariant(s.StickerId[c]);
                            hash *= 16777619u;
                        }
                        hash = (hash ^ (uint)Math.Round(s.PosX * 1000.0)) * 16777619u;
                        hash = (hash ^ (uint)Math.Round(s.PosY * 1000.0)) * 16777619u;
                        hash = (hash ^ (uint)Math.Round(s.PosZ * 1000.0)) * 16777619u;
                        hash = (hash ^ (uint)Math.Round(s.DirX * 100.0)) * 16777619u;
                        hash = (hash ^ (uint)Math.Round(s.DirY * 100.0)) * 16777619u;
                        hash = (hash ^ (uint)Math.Round(s.DirZ * 100.0)) * 16777619u;
                        hash = (hash ^ (uint)Math.Round(s.Scale * 1000.0)) * 16777619u;
                        hash = (hash ^ (uint)Math.Round(s.RotationDeg * 10.0)) * 16777619u;
                        hash = (hash ^ (uint)Math.Round(s.Depth * 1000.0)) * 16777619u;
                        hash = (hash ^ (uint)Math.Round(s.Opacity * 100.0)) * 16777619u;
                        hash = (hash ^ (s.MirrorOppositeSide ? 1u : 0u)) * 16777619u;
                    }
                }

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
