using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using EFT;
using EFT.InventoryLogic;
using Newtonsoft.Json;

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
        public int SchemaVersion { get; set; } = 1;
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
        private static readonly (BotCamoTier Tier, string Key, string DefaultPresetId)[] TierDefinitions =
        {
            (BotCamoTier.Scav, "scav", "bot_test_scav"),
            (BotCamoTier.PmcT1, "pmc_t1", "bot_test_pmc_t1"),
            (BotCamoTier.PmcT2, "pmc_t2", "bot_test_pmc_t2"),
            (BotCamoTier.PmcT3, "pmc_t3", "bot_test_pmc_t3"),
            (BotCamoTier.PmcT4, "pmc_t4", "bot_test_pmc_t4"),
            (BotCamoTier.PmcT5, "pmc_t5", "bot_test_pmc_t5"),
            (BotCamoTier.PmcT6, "pmc_t6", "bot_test_pmc_t6"),
            (BotCamoTier.PmcT7, "pmc_t7", "bot_test_pmc_t7"),
            (BotCamoTier.PmcT8, "pmc_t8", "bot_test_pmc_t8"),
            (BotCamoTier.Raider, "raider", "bot_test_raider"),
            (BotCamoTier.Guard, "guard", "bot_test_guard"),
            (BotCamoTier.Boss, "boss", "bot_test_boss")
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
            WildSpawnType.ravangeZryachiyEvent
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
            WildSpawnType.followerTest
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
            WildSpawnType.infectedPmc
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
                    var parsed = JsonConvert.DeserializeObject<BotTierConfigFile>(File.ReadAllText(_filePath));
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

            for (int i = 0; i < TierDefinitions.Length; i++)
            {
                var def = TierDefinitions[i];
                if (!_config.Tiers.ContainsKey(def.Key))
                {
                    _config.Tiers[def.Key] = new List<string> { def.DefaultPresetId };
                    dirty = true;
                }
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

                File.WriteAllText(_filePath, JsonConvert.SerializeObject(_config, Formatting.Indented));
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to save bot tier camo config '{_filePath}': {ex.Message}");
            }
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

            IEnumerable<Item> allItems = profile.Inventory?.AllRealPlayerItems;
            if (allItems == null)
                return;

            var seenWeaponIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (Item item in allItems)
            {
                if (!(item is Weapon weapon) || string.IsNullOrEmpty(weapon.Id) || !seenWeaponIds.Add(weapon.Id))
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

            IEnumerable<Item> allItems = mainPlayer.Profile?.Inventory?.AllRealPlayerItems;
            if (allItems == null)
                return;

            int promoted = 0;
            foreach (Item item in allItems)
            {
                if (item is Weapon weapon && !string.IsNullOrEmpty(weapon.Id) && _store.PromoteEphemeral(weapon.Id))
                    promoted++;
            }

            if (promoted > 0)
                _logger.LogInfo($"Persisted {promoted} looted bot weapon camo(s) on extraction.");
        }

        private List<string> ResolveCandidates(WildSpawnType role, BotCamoTier tier)
        {
            List<string> raw = null;
            string roleKey = role.ToString();
            if (_config.RoleOverrides != null &&
                _config.RoleOverrides.TryGetValue(roleKey, out var roleList) &&
                roleList != null &&
                roleList.Count > 0)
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
                if (!string.IsNullOrEmpty(presetId) && seen.Add(presetId))
                    resolved.Add(presetId);
            }

            return resolved;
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
