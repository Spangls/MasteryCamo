using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using EFT;
using EFT.InventoryLogic;
using SPTushonka.Reflection.Il2Cpp;

namespace MasteryCamo.Client
{
    public enum BotCamoTier
    {
        Scav,
        PmcT1,
        PmcT2,
        PmcT3,
        PmcT4,
        PmcT5,
        PmcT6,
        PmcT7,
        PmcT8,
        Raider,
        Guard,
        Boss
    }

    public sealed class BotTierConfigFile
    {
        public int SchemaVersion { get; set; } = 0;
        public bool PaintOptics { get; set; } = true;
        public bool PaintMuzzles { get; set; } = true;
        public bool PaintMagazines { get; set; } = true;
        public bool PaintTactical { get; set; } = true;
        public bool PaintForegrips { get; set; } = true;
        public Dictionary<string, List<string>> Tiers { get; set; } = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, List<string>> RoleOverrides { get; set; } = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class BotCamoDistributor
    {
        private const int CurrentSchemaVersion = 3;

        private static readonly (BotCamoTier Tier, string Key, string[] DefaultPresetIds)[] TierDefinitions =
        {
            (BotCamoTier.Scav, "scav", new[] { "spray_khaki", "spray_desert", "spray_winter", "spray_urban" }),
            (BotCamoTier.PmcT1, "pmc_t1", new[] { "flora_classic", "flora_desert", "flora_winter", "flora_cobalt" }),
            (BotCamoTier.PmcT2, "pmc_t2", new[] { "digital_woodland", "digital_desert", "digital_urban", "digital_arctic" }),
            (BotCamoTier.PmcT3, "pmc_t3", new[] { "splinter_nordic", "splinter_sand", "splinter_hazard", "splinter_glacier" }),
            (BotCamoTier.PmcT4, "pmc_t4", new[] { "stripes_field", "stripes_dune", "stripes_ash", "stripes_volt" }),
            (BotCamoTier.PmcT5, "pmc_t5", new[] { "topo_woodland", "topo_desert", "topo_frost", "topo_azure" }),
            (BotCamoTier.PmcT6, "pmc_t6", new[] { "tiger_jungle", "tiger_desert", "tiger_urban", "tiger_cobalt" }),
            (BotCamoTier.PmcT7, "pmc_t7", new[] { "hex_graphite_gold", "hex_arctic_cyan", "reptile_viper", "reptile_ash" }),
            (BotCamoTier.PmcT8, "pmc_t8", new[] { "dragon_ember", "dragon_cerulean", "hex_graphite_gold", "hex_arctic_cyan" }),
            (BotCamoTier.Raider, "raider", new[] { "digital_urban", "topo_woodland", "topo_frost", "tiger_urban", "hex_graphite_gold", "obsidian_matte" }),
            (BotCamoTier.Guard, "guard", new[] { "stripes_field", "stripes_ash", "topo_woodland", "topo_desert", "reptile_viper", "reptile_ash" }),
            (BotCamoTier.Boss, "boss", new[] { "gold_mastery", "platinum_mw4", "damascus_mw19", "harmonic_breach" })
        };

        private static readonly (string RoleKey, string[] PresetIds)[] DefaultRoleOverrides =
        {
            ("bossBully", new[] { "gold_mastery" }),
            ("bossKolontay", new[] { "platinum_mw4" }),
            ("bossKojaniy", new[] { "damascus_mw19" }),
            ("bossBoar", new[] { "harmonic_breach" }),
            ("bossBoarSniper", new[] { "harmonic_breach" }),
            ("bossTagilla", new[] { "solar_nova" }),
            ("bossTagillaAgro", new[] { "solar_nova" }),
            ("infectedTagilla", new[] { "solar_nova" }),
            ("bossKilla", new[] { "dark_matter" }),
            ("bossKillaAgro", new[] { "dark_matter" }),
            ("bossGluhar", new[] { "splinter_nordic", "splinter_sand", "splinter_glacier" }),
            ("bossPartisan", new[] { "flora_classic" }),
            ("bossSanitar", new[] { "hex_arctic_cyan" }),
            ("gifter", new[] { "spray_winter" }),
            ("bossKnight", Array.Empty<string>()),
            ("followerBigPipe", Array.Empty<string>()),
            ("followerBirdEye", Array.Empty<string>()),
            ("bossZryachiy", Array.Empty<string>()),
            ("peacefullZryachiyEvent", Array.Empty<string>()),
            ("ravangeZryachiyEvent", Array.Empty<string>()),
            ("bossWedge", new[] { "printed_3d" }),
            ("bossWedgeLab", new[] { "printed_3d" }),
            ("bossBullyBlackDiv", Array.Empty<string>()),
            ("bossScourgeEventLab", Array.Empty<string>()),
            ("followerBullyBlackDiv", Array.Empty<string>()),
            ("followerWedgeLab", Array.Empty<string>()),
            ("followerScourgeEventLab", Array.Empty<string>()),
            ("pmcBotBlackDiv", Array.Empty<string>()),
            ("pmcBotBlackDivSeason", Array.Empty<string>())
        };

        private static readonly HashSet<WildSpawnType> BossRoles = new HashSet<WildSpawnType>
        {
            WildSpawnType.bossBully,
            WildSpawnType.bossKilla,
            WildSpawnType.bossKojaniy,
            WildSpawnType.bossGluhar,
            WildSpawnType.bossSanitar,
            WildSpawnType.bossTagilla,
            WildSpawnType.bossKnight,
            WildSpawnType.followerBigPipe,
            WildSpawnType.followerBirdEye,
            WildSpawnType.bossZryachiy,
            WildSpawnType.bossBoar,
            WildSpawnType.bossBoarSniper,
            WildSpawnType.bossKolontay,
            WildSpawnType.bossPartisan,
            WildSpawnType.bossTagillaAgro,
            WildSpawnType.bossKillaAgro,
            WildSpawnType.infectedTagilla,
            WildSpawnType.gifter,
            WildSpawnType.bossTest,
            WildSpawnType.peacefullZryachiyEvent,
            WildSpawnType.ravangeZryachiyEvent,
            WildSpawnType.bossWedge,
            WildSpawnType.bossWedgeLab,
            WildSpawnType.bossBullyBlackDiv,
            WildSpawnType.bossScourgeEventLab
        };

        private static readonly HashSet<WildSpawnType> GuardRoles = new HashSet<WildSpawnType>
        {
            WildSpawnType.followerBully,
            WildSpawnType.followerKojaniy,
            WildSpawnType.followerGluharAssault,
            WildSpawnType.followerGluharSecurity,
            WildSpawnType.followerGluharScout,
            WildSpawnType.followerGluharSnipe,
            WildSpawnType.followerSanitar,
            WildSpawnType.followerTagilla,
            WildSpawnType.followerZryachiy,
            WildSpawnType.followerBoar,
            WildSpawnType.followerBoarClose1,
            WildSpawnType.followerBoarClose2,
            WildSpawnType.followerKolontayAssault,
            WildSpawnType.followerKolontaySecurity,
            WildSpawnType.tagillaHelperAgro,
            WildSpawnType.followerTest,
            WildSpawnType.followerBullyBlackDiv,
            WildSpawnType.followerWedgeLab,
            WildSpawnType.followerScourgeEventLab
        };

        private static readonly HashSet<WildSpawnType> RaiderRoles = new HashSet<WildSpawnType>
        {
            WildSpawnType.pmcBot,
            WildSpawnType.exUsec,
            WildSpawnType.sectantWarrior,
            WildSpawnType.sectantPriest,
            WildSpawnType.sectactPriestEvent,
            WildSpawnType.sectantPredvestnik,
            WildSpawnType.sectantPrizrak,
            WildSpawnType.sectantOni,
            WildSpawnType.arenaFighter,
            WildSpawnType.arenaFighterEvent,
            WildSpawnType.infectedPmc,
            WildSpawnType.pmcBotBlackDiv,
            WildSpawnType.pmcBotBlackDivSeason
        };

        private readonly string _filePath;
        private readonly CamoCatalog _catalog;
        private readonly CamoStore _store;
        private readonly Func<bool> _isEnabled;
        private readonly Func<bool> _persistLooted;
        private readonly Func<BotCamoTier, int> _getChance;
        private readonly ManualLogSource _logger;
        private readonly System.Random _rng = new System.Random();
        private BotTierConfigFile _config = new BotTierConfigFile();

        public BotCamoDistributor(
            CamoCatalog catalog,
            CamoStore store,
            Func<bool> isEnabled,
            Func<bool> persistLooted,
            Func<BotCamoTier, int> getChance,
            ManualLogSource logger)
        {
            _filePath = Path.Combine(BepInEx.Paths.ConfigPath, "MasteryCamo", "bot_tiers.json");
            _catalog = catalog;
            _store = store;
            _isEnabled = isEnabled;
            _persistLooted = persistLooted;
            _getChance = getChance;
            _logger = logger;
        }

        public void Load()
        {
            bool dirty = false;
            if (File.Exists(_filePath))
            {
                try
                {
                    var parsed = JsonHelper.Deserialize<BotTierConfigFile>(File.ReadAllText(_filePath));
                    _config = parsed ?? new BotTierConfigFile();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Failed to parse bot tiers config '{_filePath}': {ex.Message}");
                    _config = new BotTierConfigFile();
                    dirty = true;
                }
            }
            else
            {
                _config = new BotTierConfigFile();
                dirty = true;
            }

            if (_config.Tiers == null)
            {
                _config.Tiers = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                dirty = true;
            }
            else
            {
                _config.Tiers = new Dictionary<string, List<string>>(_config.Tiers, StringComparer.OrdinalIgnoreCase);
            }

            if (_config.RoleOverrides == null)
            {
                _config.RoleOverrides = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                dirty = true;
            }
            else
            {
                _config.RoleOverrides = new Dictionary<string, List<string>>(_config.RoleOverrides, StringComparer.OrdinalIgnoreCase);
            }

            bool upgradingSchema = _config.SchemaVersion < CurrentSchemaVersion;
            for (int i = 0; i < TierDefinitions.Length; i++)
            {
                var def = TierDefinitions[i];
                if (!_config.Tiers.TryGetValue(def.Key, out var existingList) ||
                    (upgradingSchema && IsOnlyLegacyTestPresets(existingList)))
                {
                    _config.Tiers[def.Key] = new List<string>(def.DefaultPresetIds);
                    dirty = true;
                }
            }

            if (upgradingSchema)
            {
                for (int i = 0; i < DefaultRoleOverrides.Length; i++)
                {
                    var ov = DefaultRoleOverrides[i];
                    if (!_config.RoleOverrides.ContainsKey(ov.RoleKey))
                    {
                        _config.RoleOverrides[ov.RoleKey] = new List<string>(ov.PresetIds);
                        dirty = true;
                    }
                }

                _config.SchemaVersion = CurrentSchemaVersion;
                dirty = true;
            }

            if (dirty)
                Save();

            _logger.LogInfo($"Loaded bot tier camo config ({_config.Tiers.Count} tiers, {_config.RoleOverrides.Count} role overrides) from '{_filePath}'.");
        }

        public void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                File.WriteAllText(_filePath, JsonHelper.Serialize(_config, indented: true));
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to save bot tier camo config '{_filePath}': {ex.Message}");
            }
        }

        public static bool IsBossRole(WildSpawnType role)
        {
            if (BossRoles.Contains(role))
                return true;

            if (role == WildSpawnType.sectantPriest ||
                role == WildSpawnType.sectactPriestEvent ||
                role == WildSpawnType.sectantPredvestnik ||
                role == WildSpawnType.sectantPrizrak ||
                role == WildSpawnType.sectantOni)
                return true;

            return role.ToString().StartsWith("boss", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsPmcVictim(WildSpawnType? role, EPlayerSide side)
        {
            if (role.HasValue)
            {
                WildSpawnType r = role.Value;
                if (IsBossRole(r))
                    return false;
                if (GuardRoles.Contains(r) || r.ToString().StartsWith("follower", StringComparison.OrdinalIgnoreCase))
                    return false;
                if (RaiderRoles.Contains(r))
                    return false;
                if (r == WildSpawnType.pmcBEAR || r == WildSpawnType.pmcUSEC || r.IsPmcBot())
                    return true;
            }

            return side == EPlayerSide.Bear || side == EPlayerSide.Usec;
        }

        public static BotCamoTier ClassifyBot(WildSpawnType role, EPlayerSide side, int level)
        {
            if (BossRoles.Contains(role))
                return BotCamoTier.Boss;

            if (GuardRoles.Contains(role))
                return BotCamoTier.Guard;

            if (RaiderRoles.Contains(role))
                return BotCamoTier.Raider;

            if (role == WildSpawnType.pmcBEAR ||
                role == WildSpawnType.pmcUSEC ||
                side == EPlayerSide.Bear ||
                side == EPlayerSide.Usec)
            {
                if (level <= 14) return BotCamoTier.PmcT1;
                if (level <= 24) return BotCamoTier.PmcT2;
                if (level <= 34) return BotCamoTier.PmcT3;
                if (level <= 44) return BotCamoTier.PmcT4;
                if (level <= 54) return BotCamoTier.PmcT5;
                if (level <= 64) return BotCamoTier.PmcT6;
                if (level <= 74) return BotCamoTier.PmcT7;
                return BotCamoTier.PmcT8;
            }

            return BotCamoTier.Scav;
        }

        public void TryAssignForBot(Profile profile)
        {
            if (profile == null || _isEnabled == null || !_isEnabled())
                return;

            WildSpawnType role = profile.Info?.Settings?.Role ?? WildSpawnType.assault;
            EPlayerSide side = profile.Info?.Side ?? EPlayerSide.Savage;
            int level = profile.Info?.Level ?? 1;

            BotCamoTier tier = ClassifyBot(role, side, level);
            int chance = Math.Max(0, Math.Min(100, _getChance != null ? _getChance(tier) : 0));
            if (chance <= 0)
                return;

            List<string> candidates = ResolveCandidates(role, tier);
            if (candidates.Count == 0)
                return;

            var allItems = profile.Inventory?.AllRealPlayerItems;
            if (allItems == null)
                return;

            var seenWeaponIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (Item item in Il2CppConversions.ToManagedList(allItems))
            {
                Weapon weapon = Il2CppCast.TryAs<Weapon>(item);
                if (weapon == null || string.IsNullOrEmpty(weapon.Id) || !seenWeaponIds.Add(weapon.Id))
                    continue;

                if (_store.Get(weapon.Id) != null)
                    continue;

                if (chance < 100 && _rng.Next(100) >= chance)
                    continue;

                string chosenPresetId = candidates[_rng.Next(candidates.Count)];
                _store.SetEphemeral(new WeaponCamoAssignment
                {
                    WeaponId = weapon.Id,
                    PresetId = chosenPresetId,
                    PaintOptics = _config.PaintOptics,
                    PaintMuzzles = _config.PaintMuzzles,
                    PaintMagazines = _config.PaintMagazines,
                    PaintTactical = _config.PaintTactical,
                    PaintForegrips = _config.PaintForegrips
                });

                _logger.LogInfo($"Bot camo: role={role}, side={side}, lvl={level}, tier={tier}, weapon={weapon.TemplateId} ({weapon.Id}), camo={chosenPresetId}");
            }
        }

        public void PromoteExtractedWeapons(Player mainPlayer, bool skipAliveCheck = false)
        {
            if (_persistLooted == null || !_persistLooted())
                return;

            if (mainPlayer == null)
                return;

            if (!skipAliveCheck && (mainPlayer.HealthController == null || !mainPlayer.HealthController.IsAlive))
                return;

            var allItems = mainPlayer.Profile?.Inventory?.AllRealPlayerItems;
            if (allItems == null)
                return;

            int promoted = 0;
            foreach (Item item in Il2CppConversions.ToManagedList(allItems))
            {
                Weapon weapon = Il2CppCast.TryAs<Weapon>(item);
                if (weapon != null && !string.IsNullOrEmpty(weapon.Id) && _store.PromoteEphemeral(weapon.Id))
                    promoted++;
            }

            if (promoted > 0)
                _logger.LogInfo($"Persisted {promoted} looted bot weapon camo(s) on extraction.");
        }

        private List<string> ResolveCandidates(WildSpawnType role, BotCamoTier tier)
        {
            List<string> raw = null;
            string roleKey = role.ToString();
            if (_config.RoleOverrides != null && _config.RoleOverrides.TryGetValue(roleKey, out var roleList))
            {
                raw = roleList;
            }
            else
            {
                string tierKey = GetTierKey(tier);
                if (_config.Tiers != null && _config.Tiers.TryGetValue(tierKey, out var tierList))
                    raw = tierList;
            }

            var resolved = new List<string>();
            if (raw == null)
                return resolved;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < raw.Count; i++)
            {
                string presetId = _catalog.ResolvePresetIdFromToken(raw[i]);
                if (!string.IsNullOrEmpty(presetId) && !_catalog.IsHidden(presetId) && seen.Add(presetId))
                    resolved.Add(presetId);
            }

            return resolved;
        }

        private static bool IsOnlyLegacyTestPresets(List<string> list)
        {
            if (list == null || list.Count == 0)
                return true;

            for (int i = 0; i < list.Count; i++)
            {
                string id = list[i];
                if (string.IsNullOrEmpty(id) || !id.StartsWith("bot_test_", StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            return true;
        }

        private static string GetTierKey(BotCamoTier tier)
        {
            for (int i = 0; i < TierDefinitions.Length; i++)
            {
                if (TierDefinitions[i].Tier == tier)
                    return TierDefinitions[i].Key;
            }

            return "scav";
        }
    }
}
