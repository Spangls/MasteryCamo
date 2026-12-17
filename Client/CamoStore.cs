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
        private const string RouteGet = "/masterycamo/assignments";
        private const string RouteSet = "/masterycamo/assignments/set";
        private const string RouteClear = "/masterycamo/assignments/clear";
        private const string RouteImport = "/masterycamo/assignments/import";
        private static readonly long SyncCooldownTicks = TimeSpan.FromSeconds(2).Ticks;

        private readonly string _filePath;
        private readonly string _legacyFilePath;
        private readonly ManualLogSource _logger;
        private readonly object _pushLock = new object();
        private Task _pendingPush = Task.CompletedTask;
        private CamoStoreFile _data = new CamoStoreFile();
        private readonly Dictionary<string, WeaponCamoAssignment> _ephemeralWeapons = new Dictionary<string, WeaponCamoAssignment>(StringComparer.Ordinal);
        private long _lastSyncUtcTicks;
        private bool _loggedSyncWarning;

        public bool HasSyncedFromServer { get; private set; }

        public CamoStore(string pluginDir, ManualLogSource logger)
        {
            _filePath = Path.Combine(BepInEx.Paths.ConfigPath, "MasteryCamo", "assignments.json");
            _legacyFilePath = Path.Combine(pluginDir, "data", "assignments.json");
            _logger = logger;
        }

        public void Load()
        {
            if (TryReadStoreFile(_filePath, out CamoStoreFile loaded))
            {
                _data = loaded;
                return;
            }

            if (TryReadStoreFile(_legacyFilePath, out CamoStoreFile legacy))
            {
                _data = legacy;
                Save();
                _logger.LogInfo($"Migrated camo assignments from '{_legacyFilePath}' to '{_filePath}'.");
                return;
            }

            _data = new CamoStoreFile();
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

            SetMemoryOnly(assignment);
            Save();

            string payload = JsonConvert.SerializeObject(new { Assignment = assignment });
            EnqueueServerPush(RouteSet, payload);
        }

        public bool Clear(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
                return false;

            bool removedEphemeral = _ephemeralWeapons.Remove(weaponId);
            if (!_data.Weapons.Remove(weaponId))
                return removedEphemeral;

            Save();

            string payload = JsonConvert.SerializeObject(new { WeaponId = weaponId });
            EnqueueServerPush(RouteClear, payload);
            return true;
        }

        public bool SyncFromServer(bool force = false)
        {
            if (string.IsNullOrEmpty(RequestHandler.SessionId))
                return false;

            long nowTicks = DateTime.UtcNow.Ticks;
            if (!force && HasSyncedFromServer && (nowTicks - _lastSyncUtcTicks) < SyncCooldownTicks)
                return false;

            WaitForPendingPush(1500);

            try
            {
                string response = RequestHandler.GetJson(RouteGet);
                if (string.IsNullOrWhiteSpace(response))
                    return false;

                CamoStoreFile serverData = JsonConvert.DeserializeObject<CamoStoreFile>(response);
                if (serverData == null)
                    return false;

                // One-time migration of existing local assignments to an empty server profile store.
                if (!HasSyncedFromServer &&
                    (serverData.Weapons == null || serverData.Weapons.Count == 0) &&
                    _data.Weapons != null &&
                    _data.Weapons.Count > 0)
                {
                    string importPayload = JsonConvert.SerializeObject(new { Weapons = _data.Weapons });
                    string importResponse = RequestHandler.PostJson(RouteImport, importPayload);
                    CamoStoreFile imported = !string.IsNullOrWhiteSpace(importResponse)
                        ? JsonConvert.DeserializeObject<CamoStoreFile>(importResponse)
                        : null;
                    if (imported != null)
                        serverData = imported;
                }

                serverData.Weapons = serverData.Weapons != null
                    ? new Dictionary<string, WeaponCamoAssignment>(serverData.Weapons, StringComparer.Ordinal)
                    : new Dictionary<string, WeaponCamoAssignment>(StringComparer.Ordinal);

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

        private bool TryReadStoreFile(string path, out CamoStoreFile result)
        {
            result = null;
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                    return false;

                string json = File.ReadAllText(path);
                CamoStoreFile parsed = JsonConvert.DeserializeObject<CamoStoreFile>(json);
                if (parsed == null)
                    return false;

                if (parsed.Weapons == null)
                    parsed.Weapons = new Dictionary<string, WeaponCamoAssignment>(StringComparer.Ordinal);
                else
                    parsed.Weapons = new Dictionary<string, WeaponCamoAssignment>(parsed.Weapons, StringComparer.Ordinal);

                result = parsed;
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to load camo assignments from '{path}': {ex.Message}");
                return false;
            }
        }

        private void EnqueueServerPush(string route, string jsonPayload)
        {
            if (string.IsNullOrEmpty(RequestHandler.SessionId))
                return;

            lock (_pushLock)
            {
                _pendingPush = _pendingPush.ContinueWith(_ => PushPayloadAsync(route, jsonPayload)).Unwrap();
            }
        }

        private async Task PushPayloadAsync(string route, string jsonPayload)
        {
            try
            {
                await RequestHandler.PostJsonAsync(route, jsonPayload).ConfigureAwait(false);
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

        private void WaitForPendingPush(int timeoutMs)
        {
            Task pushTask;
            lock (_pushLock)
            {
                pushTask = _pendingPush;
            }

            if (pushTask == null || pushTask.IsCompleted)
                return;

            try
            {
                pushTask.Wait(timeoutMs);
            }
            catch
            {
                // PushPayloadAsync handles logging.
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
