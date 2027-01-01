using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using BepInEx.Logging;
using System.Text.Json.Serialization;
using EFT;
using EFT.Communications;
using EFT.Counters;
using EFT.InventoryLogic;
using SPTushonka.Common.Http;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class TierRequirementConfig
    {
        public int Kills { get; set; }
        public int Headshots { get; set; }
        public int PmcKills { get; set; }
        public int BossKills { get; set; }

        public bool IsMet(int kills, int headshots, int pmcKills, int bossKills)
        {
            return (Kills <= 0 || kills >= Kills) &&
                   (Headshots <= 0 || headshots >= Headshots) &&
                   (PmcKills <= 0 || pmcKills >= PmcKills) &&
                   (BossKills <= 0 || bossKills >= BossKills);
        }

        [JsonIgnore]
        public bool HasAny => Kills > 0 || Headshots > 0 || PmcKills > 0 || BossKills > 0;
    }

    public sealed class ProgressionConfigFile
    {
        public int SchemaVersion { get; set; } = 1;
        public string Mode { get; set; } = "Sequential";
        public bool SequentialCounting { get; set; } = true;
        public int ClassesRequiredForDamascus { get; set; } = 6;
        public bool IncludeGrenadeLaunchersAsBonus { get; set; } = true;
        public bool KeepLegacyAchievementUnlocks { get; set; } = false;
        public bool ShowInRaidUnlockNotifications { get; set; } = true;

        public TierRequirementConfig Gold { get; set; } = new TierRequirementConfig { Kills = 60, Headshots = 20 };
        public TierRequirementConfig Platinum { get; set; } = new TierRequirementConfig { Kills = 100, PmcKills = 30, BossKills = 3 };
        public TierRequirementConfig Damascus { get; set; } = new TierRequirementConfig { Headshots = 150 };
        public TierRequirementConfig DarkMatter { get; set; } = new TierRequirementConfig { PmcKills = 150, BossKills = 20 };
    }

    public sealed class ClientClassMasteryProgress
    {
        public int GoldKills { get; set; }
        public int GoldHeadshots { get; set; }
        public int GoldPmcKills { get; set; }
        public int GoldBossKills { get; set; }
        public bool GoldUnlocked { get; set; }

        public int PlatinumKills { get; set; }
        public int PlatinumHeadshots { get; set; }
        public int PlatinumPmcKills { get; set; }
        public int PlatinumBossKills { get; set; }
        public bool PlatinumUnlocked { get; set; }
    }

    public sealed class ClientMasteryProgressionData
    {
        public int SchemaVersion { get; set; } = 1;
        public Dictionary<string, ClientClassMasteryProgress> Classes { get; set; } =
            new Dictionary<string, ClientClassMasteryProgress>(StringComparer.OrdinalIgnoreCase);

        public int DamascusKills { get; set; }
        public int DamascusHeadshots { get; set; }
        public int DamascusPmcKills { get; set; }
        public int DamascusBossKills { get; set; }
        public bool DamascusUnlocked { get; set; }

        public int DarkMatterKills { get; set; }
        public int DarkMatterHeadshots { get; set; }
        public int DarkMatterPmcKills { get; set; }
        public int DarkMatterBossKills { get; set; }
        public bool DarkMatterUnlocked { get; set; }

        public long UpdatedUtcTicks { get; set; }
    }

    public sealed class ProgressionStore
    {
        private sealed class SetProgressionRequest
        {
            public ClientMasteryProgressionData Progression { get; set; }
        }

        public const int CurrentSchemaVersion = 2;

        private const string RouteGet = "/masterycamo/progression";
        private const string RouteSave = "/masterycamo/progression/save";

        public static readonly string[] CoreWeaponClasses =
        {
            "assaultRifle",
            "assaultCarbine",
            "smg",
            "shotgun",
            "marksmanRifle",
            "sniperRifle",
            "machinegun",
            "pistol"
        };

        private static readonly HashSet<string> CoreClassSet = new HashSet<string>(CoreWeaponClasses, StringComparer.OrdinalIgnoreCase);
        private static readonly long SyncCooldownTicks = TimeSpan.FromSeconds(5).Ticks;

        private readonly string _configPath;
        private readonly string _profilesDir;
        private readonly ManualLogSource _logger;
        private readonly object _sync = new object();

        private ClientMasteryProgressionData _data = new ClientMasteryProgressionData();
        private string _activeProfileId = string.Empty;
        private bool _dirty;
        private bool _pushInFlight;
        private long _lastSyncUtcTicks;

        public ProgressionConfigFile Config { get; private set; } = new ProgressionConfigFile();
        public bool HasSyncedFromServer { get; private set; }
        public bool IsSequentialMode => string.Equals(Config?.Mode, "Sequential", StringComparison.OrdinalIgnoreCase);

        public ProgressionStore(ManualLogSource logger)
        {
            string configDir = Path.Combine(BepInEx.Paths.ConfigPath, "MasteryCamo");
            _configPath = Path.Combine(configDir, "progression.json");
            _profilesDir = Path.Combine(configDir, "profiles");
            _logger = logger;
        }

        public void LoadConfig()
        {
            try
            {
                if (!File.Exists(_configPath))
                {
                    Config = new ProgressionConfigFile();
                    WriteDefaultConfig();
                    ReevaluateUnlocks();
                    return;
                }

                string json = File.ReadAllText(_configPath);
                ProgressionConfigFile parsed = JsonHelper.Deserialize<ProgressionConfigFile>(json);
                if (parsed == null)
                {
                    Config = new ProgressionConfigFile();
                    ReevaluateUnlocks();
                    return;
                }

                parsed.Mode = string.Equals(parsed.Mode, "Global", StringComparison.OrdinalIgnoreCase)
                    ? "Global"
                    : "Sequential";
                parsed.ClassesRequiredForDamascus = Mathf.Clamp(parsed.ClassesRequiredForDamascus, 1, 9);
                parsed.Gold = parsed.Gold ?? new TierRequirementConfig { Kills = 60, Headshots = 20 };
                parsed.Platinum = parsed.Platinum ?? new TierRequirementConfig { Kills = 100, PmcKills = 30, BossKills = 3 };
                parsed.Damascus = parsed.Damascus ?? new TierRequirementConfig { Headshots = 150 };
                parsed.DarkMatter = parsed.DarkMatter ?? new TierRequirementConfig { PmcKills = 150, BossKills = 20 };
                Config = parsed;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning($"Failed to load progression config '{_configPath}': {ex.Message}");
                Config = new ProgressionConfigFile();
            }

            ReevaluateUnlocks();
        }

        private void WriteDefaultConfig()
        {
            try
            {
                string dir = Path.GetDirectoryName(_configPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                File.WriteAllText(_configPath, JsonHelper.Serialize(Config, indented: true));
            }
            catch (Exception ex)
            {
                _logger?.LogWarning($"Failed to write default progression config '{_configPath}': {ex.Message}");
            }
        }

        public void LoadProfileCache()
        {
            string sessionId = SanitizeProfileId(RequestHandler.SessionId);
            if (string.IsNullOrEmpty(sessionId))
            {
                _activeProfileId = string.Empty;
                _data = new ClientMasteryProgressionData();
                return;
            }

            _activeProfileId = sessionId;
            string path = GetCachePath(sessionId);
            if (!File.Exists(path))
            {
                _data = new ClientMasteryProgressionData();
                return;
            }

            try
            {
                ClientMasteryProgressionData parsed = JsonHelper.Deserialize<ClientMasteryProgressionData>(File.ReadAllText(path));
                if (parsed != null)
                {
                    parsed.Classes = parsed.Classes != null
                        ? new Dictionary<string, ClientClassMasteryProgress>(parsed.Classes, StringComparer.OrdinalIgnoreCase)
                        : new Dictionary<string, ClientClassMasteryProgress>(StringComparer.OrdinalIgnoreCase);
                    _data = parsed;
                    ReevaluateUnlocks();
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning($"Failed to read local progression cache '{path}': {ex.Message}");
                _data = new ClientMasteryProgressionData();
            }
        }

        public void ReloadConfigAndSync()
        {
            LoadConfig();
            SyncFromServer(force: true);
        }

        public bool SyncFromServer(bool force)
        {
            string sessionId = SanitizeProfileId(RequestHandler.SessionId);
            if (string.IsNullOrEmpty(sessionId))
                return false;

            if (!force && HasSyncedFromServer && (DateTime.UtcNow.Ticks - _lastSyncUtcTicks) < SyncCooldownTicks)
                return true;

            if (!string.Equals(_activeProfileId, sessionId, StringComparison.Ordinal))
                LoadProfileCache();

            try
            {
                string raw = RequestHandler.GetJson(RouteGet);
                if (string.IsNullOrWhiteSpace(raw))
                    return false;

                ClientMasteryProgressionData serverData = JsonHelper.Deserialize<ClientMasteryProgressionData>(raw);
                if (serverData == null)
                    return false;

                bool localAhead;
                lock (_sync)
                {
                    localAhead = MergeFrom(serverData);
                    ReevaluateUnlocks();
                    SaveCacheLocked(sessionId);
                    HasSyncedFromServer = true;
                    _lastSyncUtcTicks = DateTime.UtcNow.Ticks;
                }

                bool migrated = TryMigrateLegacyCountersIfNeeded(ProgressionEvaluator.ResolveProfile(null));
                if (localAhead && !migrated)
                {
                    _dirty = true;
                    FlushToServer();
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning($"Failed to sync Mastery progression from server: {ex.Message}");
                return false;
            }
        }

        public void FlushToServer()
        {
            string sessionId = SanitizeProfileId(RequestHandler.SessionId);
            if (string.IsNullOrEmpty(sessionId) || !_dirty || _pushInFlight)
                return;

            string payloadJson;
            lock (_sync)
            {
                if (!_dirty)
                    return;

                _dirty = false;
                _pushInFlight = true;
                payloadJson = JsonHelper.Serialize(new SetProgressionRequest { Progression = _data });
            }

            Task.Run(() =>
            {
                try
                {
                    RequestHandler.PostJson(RouteSave, payloadJson);
                }
                catch (Exception ex)
                {
                    lock (_sync) { _dirty = true; }
                    _logger?.LogWarning($"Failed to save Mastery progression to server: {ex.Message}");
                }
                finally
                {
                    lock (_sync) { _pushInFlight = false; }
                }
            });
        }

        public void RecordKill(Player victim, Item weaponItem, EBodyPart bodyPart)
        {
            Weapon weapon = Il2CppCast.TryAs<Weapon>(weaponItem);
            if (!IsSequentialMode || weapon == null)
                return;

            string sessionId = SanitizeProfileId(RequestHandler.SessionId);
            if (!string.IsNullOrEmpty(sessionId) && !string.Equals(_activeProfileId, sessionId, StringComparison.Ordinal))
                LoadProfileCache();

            string weapClass = NormalizeWeaponClass(weapon.WeapClass);
            if (!IsTrackedClass(weapClass))
                return;

            TryMigrateLegacyCountersIfNeeded(ProgressionEvaluator.ResolveProfile(null));

            bool isHeadshot = bodyPart == EBodyPart.Head;
            ProfileSettings settings = victim?.Profile?.Info?.Settings;
            WildSpawnType? role = settings != null ? (WildSpawnType?)settings.Role : null;
            EPlayerSide side = victim?.Profile?.Info != null ? victim.Profile.Info.Side : EPlayerSide.Savage;
            bool isBoss = role.HasValue && BotCamoDistributor.IsBossRole(role.Value);
            bool isPmc = !isBoss && BotCamoDistributor.IsPmcVictim(role, side);

            var notifications = new List<string>();
            bool unlockedAny = false;

            lock (_sync)
            {
                ClientClassMasteryProgress cls = GetOrCreateClassLocked(weapClass);
                bool seq = Config.SequentialCounting;
                int platRequired = Math.Max(1, Config.ClassesRequiredForDamascus);

                bool goldWasUnlocked = cls.GoldUnlocked;
                bool platWasUnlocked = cls.PlatinumUnlocked;
                bool damWasUnlocked = _data.DamascusUnlocked;
                bool dmWasUnlocked = _data.DarkMatterUnlocked;
                int platBefore = CountUnlockedPlatinumClassesLocked();

                bool countedGlobal = false;

                // 1. Gold (per weapon class)
                if (!cls.GoldUnlocked)
                {
                    cls.GoldKills++;
                    if (isHeadshot) cls.GoldHeadshots++;
                    if (isPmc) cls.GoldPmcKills++;
                    if (isBoss) cls.GoldBossKills++;
                    if (Config.Gold.IsMet(cls.GoldKills, cls.GoldHeadshots, cls.GoldPmcKills, cls.GoldBossKills))
                    {
                        cls.GoldUnlocked = true;
                        unlockedAny = true;
                        notifications.Add(UiLocale.F(
                            "MasteryCamo: Gold unlocked for {0}!",
                            "MasteryCamo: Золото открыто для класса «{0}»!",
                            GetLocalizedClassName(weapClass)));
                    }
                }

                // 2. Platinum (per weapon class)
                if (!cls.PlatinumUnlocked && (!seq || goldWasUnlocked))
                {
                    cls.PlatinumKills++;
                    if (isHeadshot) cls.PlatinumHeadshots++;
                    if (isPmc) cls.PlatinumPmcKills++;
                    if (isBoss) cls.PlatinumBossKills++;
                    if (Config.Platinum.IsMet(cls.PlatinumKills, cls.PlatinumHeadshots, cls.PlatinumPmcKills, cls.PlatinumBossKills))
                    {
                        cls.PlatinumUnlocked = true;
                        unlockedAny = true;
                        int platNow = CountUnlockedPlatinumClassesLocked();
                        notifications.Add(UiLocale.F(
                            "MasteryCamo: Platinum unlocked for {0}! ({1}/{2})",
                            "MasteryCamo: Платина открыта для класса «{0}»! ({1}/{2})",
                            GetLocalizedClassName(weapClass), platNow, platRequired));
                    }
                }

                // 3. Damascus (global after N Platinum classes)
                if (!_data.DamascusUnlocked && (!seq || platBefore >= platRequired))
                {
                    _data.DamascusKills++;
                    if (isHeadshot) _data.DamascusHeadshots++;
                    if (isPmc) _data.DamascusPmcKills++;
                    if (isBoss) _data.DamascusBossKills++;
                    countedGlobal = true;
                    if (CountUnlockedPlatinumClassesLocked() >= platRequired &&
                        Config.Damascus.IsMet(_data.DamascusKills, _data.DamascusHeadshots, _data.DamascusPmcKills, _data.DamascusBossKills))
                    {
                        _data.DamascusUnlocked = true;
                        unlockedAny = true;
                        notifications.Add(UiLocale.T(
                            "MasteryCamo: Damascus unlocked for all weapons!",
                            "MasteryCamo: Дамаск открыт для всего оружия!"));
                    }
                }

                // 4. Dark Matter (global after Damascus)
                if (!_data.DarkMatterUnlocked && (!seq || damWasUnlocked))
                {
                    if (!seq || !countedGlobal)
                    {
                        _data.DarkMatterKills++;
                        if (isHeadshot) _data.DarkMatterHeadshots++;
                        if (isPmc) _data.DarkMatterPmcKills++;
                        if (isBoss) _data.DarkMatterBossKills++;
                    }

                    if (_data.DamascusUnlocked &&
                        Config.DarkMatter.IsMet(_data.DarkMatterKills, _data.DarkMatterHeadshots, _data.DarkMatterPmcKills, _data.DarkMatterBossKills))
                    {
                        _data.DarkMatterUnlocked = true;
                        unlockedAny = true;
                        notifications.Add(UiLocale.T(
                            "MasteryCamo: Dark Matter unlocked for all weapons!",
                            "MasteryCamo: Тёмная материя открыта для всего оружия!"));
                    }
                }

                _data.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
                _dirty = true;
                if (!string.IsNullOrEmpty(_activeProfileId))
                    SaveCacheLocked(_activeProfileId);
            }

            if (Config.ShowInRaidUnlockNotifications && notifications.Count > 0)
            {
                for (int i = 0; i < notifications.Count; i++)
                    ShowToast(notifications[i]);
            }

            if (unlockedAny)
                FlushToServer();
        }

        public bool IsTrackedClass(string weapClass)
        {
            if (string.IsNullOrWhiteSpace(weapClass))
                return false;

            if (CoreClassSet.Contains(weapClass))
                return true;

            return Config.IncludeGrenadeLaunchersAsBonus &&
                   string.Equals(weapClass, "grenadeLauncher", StringComparison.OrdinalIgnoreCase);
        }

        public bool HasAnyGoldUnlocked()
        {
            lock (_sync)
            {
                foreach (var kvp in _data.Classes)
                {
                    if (kvp.Value != null && kvp.Value.GoldUnlocked)
                        return true;
                }
                return false;
            }
        }

        public bool HasAnyPlatinumUnlocked()
        {
            lock (_sync)
            {
                foreach (var kvp in _data.Classes)
                {
                    if (kvp.Value != null && kvp.Value.PlatinumUnlocked)
                        return true;
                }
                return false;
            }
        }

        public ClientClassMasteryProgress GetClassProgress(string weapClass)
        {
            lock (_sync)
            {
                if (!string.IsNullOrWhiteSpace(weapClass) &&
                    _data.Classes.TryGetValue(NormalizeWeaponClass(weapClass), out ClientClassMasteryProgress cls) &&
                    cls != null)
                {
                    return cls;
                }
                return new ClientClassMasteryProgress();
            }
        }

        public ClientMasteryProgressionData SnapshotGlobal()
        {
            lock (_sync)
            {
                return _data;
            }
        }

        public int CountUnlockedGoldClasses()
        {
            lock (_sync)
            {
                int count = 0;
                foreach (KeyValuePair<string, ClientClassMasteryProgress> kvp in _data.Classes)
                {
                    if (kvp.Value == null || !kvp.Value.GoldUnlocked)
                        continue;

                    if (CoreClassSet.Contains(kvp.Key) ||
                        (Config.IncludeGrenadeLaunchersAsBonus && string.Equals(kvp.Key, "grenadeLauncher", StringComparison.OrdinalIgnoreCase)))
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public int CountUnlockedPlatinumClasses()
        {
            lock (_sync)
            {
                return CountUnlockedPlatinumClassesLocked();
            }
        }

        private int CountUnlockedPlatinumClassesLocked()
        {
            int count = 0;
            foreach (KeyValuePair<string, ClientClassMasteryProgress> kvp in _data.Classes)
            {
                if (kvp.Value == null || !kvp.Value.PlatinumUnlocked)
                    continue;

                if (CoreClassSet.Contains(kvp.Key) ||
                    (Config.IncludeGrenadeLaunchersAsBonus && string.Equals(kvp.Key, "grenadeLauncher", StringComparison.OrdinalIgnoreCase)))
                {
                    count++;
                }
            }
            return count;
        }

        public static string NormalizeWeaponClass(string raw)
        {
            return string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim();
        }

        public static string GetLocalizedClassName(string weapClass)
        {
            switch (NormalizeWeaponClass(weapClass).ToLowerInvariant())
            {
                case "assaultrifle": return UiLocale.T("Assault Rifles", "Штурмовые винтовки");
                case "assaultcarbine": return UiLocale.T("Assault Carbines", "Штурмовые карабины");
                case "smg": return UiLocale.T("SMGs", "Пистолеты-пулемёты");
                case "shotgun": return UiLocale.T("Shotguns", "Дробовики");
                case "marksmanrifle": return UiLocale.T("Marksman Rifles", "Марксманские винтовки");
                case "sniperrifle": return UiLocale.T("Bolt-Action Rifles", "Болтовые винтовки");
                case "machinegun": return UiLocale.T("Machine Guns", "Пулемёты");
                case "pistol": return UiLocale.T("Pistols", "Пистолеты");
                case "grenadelauncher": return UiLocale.T("Grenade Launchers", "Гранатомёты");
                case "specialweapon": return UiLocale.T("Special Weapons", "Специальное оружие");
                default: return string.IsNullOrWhiteSpace(weapClass) ? UiLocale.T("Unknown", "Неизвестно") : weapClass;
            }
        }

        private ClientClassMasteryProgress GetOrCreateClassLocked(string weapClass)
        {
            if (!_data.Classes.TryGetValue(weapClass, out ClientClassMasteryProgress cls) || cls == null)
            {
                cls = new ClientClassMasteryProgress();
                _data.Classes[weapClass] = cls;
            }
            return cls;
        }

        private void ReevaluateUnlocks()
        {
            lock (_sync)
            {
                if (_data.Classes == null)
                    _data.Classes = new Dictionary<string, ClientClassMasteryProgress>(StringComparer.OrdinalIgnoreCase);

                foreach (KeyValuePair<string, ClientClassMasteryProgress> kvp in _data.Classes)
                {
                    ClientClassMasteryProgress cls = kvp.Value;
                    if (cls == null)
                        continue;

                    if (!cls.GoldUnlocked && Config.Gold.IsMet(cls.GoldKills, cls.GoldHeadshots, cls.GoldPmcKills, cls.GoldBossKills))
                        cls.GoldUnlocked = true;

                    if (!cls.PlatinumUnlocked &&
                        (!Config.SequentialCounting || cls.GoldUnlocked) &&
                        Config.Platinum.IsMet(cls.PlatinumKills, cls.PlatinumHeadshots, cls.PlatinumPmcKills, cls.PlatinumBossKills))
                    {
                        cls.PlatinumUnlocked = true;
                    }
                }

                int platCount = CountUnlockedPlatinumClassesLocked();
                int platReq = Math.Max(1, Config.ClassesRequiredForDamascus);
                if (!_data.DamascusUnlocked &&
                    platCount >= platReq &&
                    Config.Damascus.IsMet(_data.DamascusKills, _data.DamascusHeadshots, _data.DamascusPmcKills, _data.DamascusBossKills))
                {
                    _data.DamascusUnlocked = true;
                }

                if (!_data.DarkMatterUnlocked &&
                    (!Config.SequentialCounting || _data.DamascusUnlocked) &&
                    Config.DarkMatter.IsMet(_data.DarkMatterKills, _data.DarkMatterHeadshots, _data.DarkMatterPmcKills, _data.DarkMatterBossKills))
                {
                    _data.DarkMatterUnlocked = true;
                }
            }
        }

        public bool TryMigrateLegacyCountersIfNeeded(Profile profile)
        {
            if (_data.SchemaVersion >= CurrentSchemaVersion)
                return false;

            if (!HasSyncedFromServer)
            {
                SyncFromServer(force: false);
                if (!HasSyncedFromServer || _data.SchemaVersion >= CurrentSchemaVersion)
                    return false;
            }

            profile = ProgressionEvaluator.ResolveProfile(profile);
            if (profile?.EftStats?.OverallCounters == null)
                return false;

            int profilePmc = Math.Max(0, ProgressionEvaluator.GetCounterInt(profile, CounterTag.KilledPmc));
            int profileBoss = Math.Max(0, ProgressionEvaluator.GetCounterInt(profile, CounterTag.KilledBoss));
            int totalMoved = 0;
            double pmcShare = 0.0;

            lock (_sync)
            {
                if (_data.SchemaVersion >= CurrentSchemaVersion)
                    return false;

                if (_data.Classes == null)
                    _data.Classes = new Dictionary<string, ClientClassMasteryProgress>(StringComparer.OrdinalIgnoreCase);

                pmcShare = (profilePmc + profileBoss) > 0
                    ? (double)profilePmc / (profilePmc + profileBoss)
                    : 0.0;

                foreach (KeyValuePair<string, ClientClassMasteryProgress> kvp in _data.Classes)
                {
                    ClientClassMasteryProgress cls = kvp.Value;
                    if (cls == null)
                        continue;

                    int m = MigratePair(cls.GoldPmcKills, cls.GoldBossKills, pmcShare, out int gp, out int gb);
                    if (m > 0) { cls.GoldPmcKills = gp; cls.GoldBossKills = gb; totalMoved += m; }

                    m = MigratePair(cls.PlatinumPmcKills, cls.PlatinumBossKills, pmcShare, out int pp, out int pb);
                    if (m > 0) { cls.PlatinumPmcKills = pp; cls.PlatinumBossKills = pb; totalMoved += m; }
                }

                int dm = MigratePair(_data.DamascusPmcKills, _data.DamascusBossKills, pmcShare, out int dp, out int db);
                if (dm > 0) { _data.DamascusPmcKills = dp; _data.DamascusBossKills = db; totalMoved += dm; }

                int dmm = MigratePair(_data.DarkMatterPmcKills, _data.DarkMatterBossKills, pmcShare, out int dmp, out int dmb);
                if (dmm > 0) { _data.DarkMatterPmcKills = dmp; _data.DarkMatterBossKills = dmb; totalMoved += dmm; }

                _data.SchemaVersion = CurrentSchemaVersion;
                _data.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
                ReevaluateUnlocks();
                _dirty = true;
                if (!string.IsNullOrEmpty(_activeProfileId))
                    SaveCacheLocked(_activeProfileId);
            }

            if (totalMoved > 0)
            {
                _logger?.LogInfo($"Migrated v1 Mastery progression counters (profile PMC={profilePmc}, Boss={profileBoss}, share={pmcShare:P0}): moved {totalMoved} kills from BossKills to PmcKills.");
            }

            FlushToServer();
            return true;
        }

        private static int MigratePair(int pmc, int boss, double pmcShare, out int newPmc, out int newBoss)
        {
            newPmc = pmc;
            newBoss = boss;
            if (pmc > 0 || boss <= 0 || pmcShare <= 0.0)
                return 0;

            int moved = Math.Clamp((int)Math.Round(boss * pmcShare), 0, boss);
            newPmc = pmc + moved;
            newBoss = boss - moved;
            return moved;
        }

        private bool MergeFrom(ClientMasteryProgressionData incoming)
        {
            if (incoming == null)
                return false;

            if (_data.SchemaVersion >= CurrentSchemaVersion && incoming.SchemaVersion < CurrentSchemaVersion)
                return true;

            if (incoming.SchemaVersion >= CurrentSchemaVersion && _data.SchemaVersion < CurrentSchemaVersion)
            {
                incoming.Classes = incoming.Classes != null
                    ? new Dictionary<string, ClientClassMasteryProgress>(incoming.Classes, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, ClientClassMasteryProgress>(StringComparer.OrdinalIgnoreCase);
                _data = incoming;
                return false;
            }

            bool localAhead = false;
            if (incoming.Classes != null)
            {
                foreach (KeyValuePair<string, ClientClassMasteryProgress> kvp in incoming.Classes)
                {
                    if (string.IsNullOrWhiteSpace(kvp.Key) || kvp.Value == null)
                        continue;

                    ClientClassMasteryProgress dst = GetOrCreateClassLocked(kvp.Key);
                    ClientClassMasteryProgress src = kvp.Value;
                    if (src.GoldKills > dst.GoldKills) dst.GoldKills = src.GoldKills; else if (dst.GoldKills > src.GoldKills) localAhead = true;
                    if (src.GoldHeadshots > dst.GoldHeadshots) dst.GoldHeadshots = src.GoldHeadshots; else if (dst.GoldHeadshots > src.GoldHeadshots) localAhead = true;
                    if (src.GoldPmcKills > dst.GoldPmcKills) dst.GoldPmcKills = src.GoldPmcKills; else if (dst.GoldPmcKills > src.GoldPmcKills) localAhead = true;
                    if (src.GoldBossKills > dst.GoldBossKills) dst.GoldBossKills = src.GoldBossKills; else if (dst.GoldBossKills > src.GoldBossKills) localAhead = true;
                    if (src.GoldUnlocked && !dst.GoldUnlocked) dst.GoldUnlocked = true; else if (dst.GoldUnlocked && !src.GoldUnlocked) localAhead = true;

                    if (src.PlatinumKills > dst.PlatinumKills) dst.PlatinumKills = src.PlatinumKills; else if (dst.PlatinumKills > src.PlatinumKills) localAhead = true;
                    if (src.PlatinumHeadshots > dst.PlatinumHeadshots) dst.PlatinumHeadshots = src.PlatinumHeadshots; else if (dst.PlatinumHeadshots > src.PlatinumHeadshots) localAhead = true;
                    if (src.PlatinumPmcKills > dst.PlatinumPmcKills) dst.PlatinumPmcKills = src.PlatinumPmcKills; else if (dst.PlatinumPmcKills > src.PlatinumPmcKills) localAhead = true;
                    if (src.PlatinumBossKills > dst.PlatinumBossKills) dst.PlatinumBossKills = src.PlatinumBossKills; else if (dst.PlatinumBossKills > src.PlatinumBossKills) localAhead = true;
                    if (src.PlatinumUnlocked && !dst.PlatinumUnlocked) dst.PlatinumUnlocked = true; else if (dst.PlatinumUnlocked && !src.PlatinumUnlocked) localAhead = true;
                }
            }

            foreach (KeyValuePair<string, ClientClassMasteryProgress> kvp in _data.Classes)
            {
                if (incoming.Classes == null || !incoming.Classes.ContainsKey(kvp.Key))
                    localAhead = true;
            }

            if (incoming.DamascusKills > _data.DamascusKills) _data.DamascusKills = incoming.DamascusKills; else if (_data.DamascusKills > incoming.DamascusKills) localAhead = true;
            if (incoming.DamascusHeadshots > _data.DamascusHeadshots) _data.DamascusHeadshots = incoming.DamascusHeadshots; else if (_data.DamascusHeadshots > incoming.DamascusHeadshots) localAhead = true;
            if (incoming.DamascusPmcKills > _data.DamascusPmcKills) _data.DamascusPmcKills = incoming.DamascusPmcKills; else if (_data.DamascusPmcKills > incoming.DamascusPmcKills) localAhead = true;
            if (incoming.DamascusBossKills > _data.DamascusBossKills) _data.DamascusBossKills = incoming.DamascusBossKills; else if (_data.DamascusBossKills > incoming.DamascusBossKills) localAhead = true;
            if (incoming.DamascusUnlocked && !_data.DamascusUnlocked) _data.DamascusUnlocked = true; else if (_data.DamascusUnlocked && !incoming.DamascusUnlocked) localAhead = true;

            if (incoming.DarkMatterKills > _data.DarkMatterKills) _data.DarkMatterKills = incoming.DarkMatterKills; else if (_data.DarkMatterKills > incoming.DarkMatterKills) localAhead = true;
            if (incoming.DarkMatterHeadshots > _data.DarkMatterHeadshots) _data.DarkMatterHeadshots = incoming.DarkMatterHeadshots; else if (_data.DarkMatterHeadshots > incoming.DarkMatterHeadshots) localAhead = true;
            if (incoming.DarkMatterPmcKills > _data.DarkMatterPmcKills) _data.DarkMatterPmcKills = incoming.DarkMatterPmcKills; else if (_data.DarkMatterPmcKills > incoming.DarkMatterPmcKills) localAhead = true;
            if (incoming.DarkMatterBossKills > _data.DarkMatterBossKills) _data.DarkMatterBossKills = incoming.DarkMatterBossKills; else if (_data.DarkMatterBossKills > incoming.DarkMatterBossKills) localAhead = true;
            if (incoming.DarkMatterUnlocked && !_data.DarkMatterUnlocked) _data.DarkMatterUnlocked = true; else if (_data.DarkMatterUnlocked && !incoming.DarkMatterUnlocked) localAhead = true;

            _data.SchemaVersion = Math.Max(_data.SchemaVersion, Math.Max(incoming.SchemaVersion, 1));
            _data.UpdatedUtcTicks = Math.Max(_data.UpdatedUtcTicks, incoming.UpdatedUtcTicks);
            return localAhead;
        }

        private void SaveCacheLocked(string profileId)
        {
            string path = GetCachePath(profileId);
            string tmp = path + ".tmp";
            try
            {
                Directory.CreateDirectory(_profilesDir);
                File.WriteAllText(tmp, JsonHelper.Serialize(_data, indented: true));
                if (File.Exists(path))
                {
                    File.Copy(tmp, path, overwrite: true);
                    File.Delete(tmp);
                }
                else
                {
                    File.Move(tmp, path);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning($"Failed to save local progression cache '{path}': {ex.Message}");
            }
        }

        private static void ShowToast(string message)
        {
            try
            {
                NotificationManager.DisplayMessageNotification(
                    message,
                    ENotificationDurationType.Long,
                    ENotificationIconType.Achievement,
                    new Color(1.0f, 0.78f, 0.22f, 1.0f),
                    false);
            }
            catch
            {
                // Ignore if notification manager isn't ready.
            }
        }

        private string GetCachePath(string profileId) => Path.Combine(_profilesDir, profileId + ".progression.json");

        private static string SanitizeProfileId(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            var clean = raw.Trim();
            for (int i = 0; i < clean.Length; i++)
            {
                char c = clean[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!ok)
                    return string.Empty;
            }
            return clean;
        }
    }
}
