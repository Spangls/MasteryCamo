using System;
using System.Collections.Generic;
using EFT;
using EFT.Counters;
using EFT.InventoryLogic;
using EFT.Quests;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Utils;

namespace MasteryCamo.Client
{
    public struct UnlockResult
    {
        public bool IsUnlocked;
        public string TooltipDetail;
    }

    public sealed class ProgressionEvaluator
    {
        private readonly Func<bool> _locksEnabled;
        private readonly ProgressionStore _progressionStore;

        public ProgressionEvaluator(Func<bool> locksEnabled, ProgressionStore progressionStore = null)
        {
            _locksEnabled = locksEnabled;
            _progressionStore = progressionStore;
        }

        internal bool AreLocksEnabled => _locksEnabled == null || _locksEnabled();

        public UnlockResult Evaluate(CamoPreset preset, Weapon weapon, Profile activeProfile)
        {
            bool enabled = _locksEnabled == null || _locksEnabled();
            if (!enabled || preset == null)
                return new UnlockResult { IsUnlocked = true, TooltipDetail = string.Empty };

            string tier = ResolveTier(preset);
            if (!string.IsNullOrEmpty(tier) && _progressionStore != null && _progressionStore.IsSequentialMode)
            {
                Profile profile = ResolveProfile(activeProfile);
                _progressionStore.TryMigrateLegacyCountersIfNeeded(profile);
                if (_progressionStore.Config.KeepLegacyAchievementUnlocks &&
                    profile != null &&
                    !string.IsNullOrWhiteSpace(preset.UnlockRequirement?.AchievementId) &&
                    HasAchievement(profile, preset.UnlockRequirement.AchievementId))
                {
                    return new UnlockResult
                    {
                        IsUnlocked = true,
                        TooltipDetail = UiLocale.T("Unlocked via legacy achievement", "Открыто по старой ачивке")
                    };
                }

                return EvaluateSequentialTier(tier, preset, weapon, activeProfile);
            }

            return Evaluate(preset.UnlockRequirement, activeProfile);
        }

        internal static string ResolveTier(CamoPreset preset)
        {
            string explicitTier = preset?.UnlockRequirement?.ProgressionTier;
            if (!string.IsNullOrWhiteSpace(explicitTier))
                return explicitTier.Trim();

            if (string.Equals(preset?.Id, "gold_mastery", StringComparison.OrdinalIgnoreCase)) return "Gold";
            if (string.Equals(preset?.Id, "platinum_mw4", StringComparison.OrdinalIgnoreCase)) return "Platinum";
            if (string.Equals(preset?.Id, "damascus_mw19", StringComparison.OrdinalIgnoreCase)) return "Damascus";
            if (string.Equals(preset?.Id, "dark_matter", StringComparison.OrdinalIgnoreCase)) return "DarkMatter";
            return string.Empty;
        }

        private UnlockResult EvaluateSequentialTier(string tier, CamoPreset preset, Weapon weapon, Profile activeProfile)
        {
            ProgressionConfigFile cfg = _progressionStore.Config;
            string weapClass = ProgressionStore.NormalizeWeaponClass(weapon?.WeapClass);
            string classLabel = ProgressionStore.GetLocalizedClassName(weapClass);
            bool tracked = _progressionStore.IsTrackedClass(weapClass);

            if (string.Equals(tier, "Gold", StringComparison.OrdinalIgnoreCase))
            {
                if (!tracked)
                {
                    bool anyGold = _progressionStore.HasAnyGoldUnlocked();
                    return new UnlockResult
                    {
                        IsUnlocked = anyGold,
                        TooltipDetail = anyGold
                            ? UiLocale.F("Unlocked ({0})", "Открыто ({0})", classLabel)
                            : UiLocale.T("Unlock Gold on any weapon class first", "Сначала откройте Золото на любом классе оружия")
                    };
                }

                ClientClassMasteryProgress cls = _progressionStore.GetClassProgress(weapClass);
                if (cls.GoldUnlocked)
                {
                    return new UnlockResult
                    {
                        IsUnlocked = true,
                        TooltipDetail = UiLocale.F("Gold unlocked ({0})", "Золото открыто ({0})", classLabel)
                    };
                }

                string reqStr = FormatCounters(cfg.Gold, cls.GoldKills, cls.GoldHeadshots, cls.GoldPmcKills, cls.GoldBossKills);
                return new UnlockResult
                {
                    IsUnlocked = false,
                    TooltipDetail = UiLocale.F("Gold ({0}): {1}", "Золото ({0}): {1}", classLabel, reqStr)
                };
            }

            if (string.Equals(tier, "Platinum", StringComparison.OrdinalIgnoreCase))
            {
                if (!tracked)
                {
                    bool anyPlat = _progressionStore.HasAnyPlatinumUnlocked();
                    return new UnlockResult
                    {
                        IsUnlocked = anyPlat,
                        TooltipDetail = anyPlat
                            ? UiLocale.F("Unlocked ({0})", "Открыто ({0})", classLabel)
                            : UiLocale.T("Unlock Platinum on any weapon class first", "Сначала откройте Платину на любом классе оружия")
                    };
                }

                ClientClassMasteryProgress cls = _progressionStore.GetClassProgress(weapClass);
                if (cls.PlatinumUnlocked)
                {
                    return new UnlockResult
                    {
                        IsUnlocked = true,
                        TooltipDetail = UiLocale.F("Platinum unlocked ({0})", "Платина открыта ({0})", classLabel)
                    };
                }

                if (cfg.SequentialCounting && !cls.GoldUnlocked)
                {
                    return new UnlockResult
                    {
                        IsUnlocked = false,
                        TooltipDetail = UiLocale.F("Unlock Gold for {0} first", "Сначала откройте Золото ({0})", classLabel)
                    };
                }

                string reqStr = FormatCounters(cfg.Platinum, cls.PlatinumKills, cls.PlatinumHeadshots, cls.PlatinumPmcKills, cls.PlatinumBossKills);
                return new UnlockResult
                {
                    IsUnlocked = false,
                    TooltipDetail = UiLocale.F("Platinum ({0}): {1}", "Платина ({0}): {1}", classLabel, reqStr)
                };
            }

            ClientMasteryProgressionData g = _progressionStore.SnapshotGlobal();
            if (string.Equals(tier, "Damascus", StringComparison.OrdinalIgnoreCase))
            {
                if (g.DamascusUnlocked)
                {
                    return new UnlockResult
                    {
                        IsUnlocked = true,
                        TooltipDetail = UiLocale.T("Damascus unlocked (all weapons)", "Дамаск открыт (всё оружие)")
                    };
                }

                int platCount = _progressionStore.CountUnlockedPlatinumClasses();
                int platReq = Math.Max(1, cfg.ClassesRequiredForDamascus);
                if (cfg.SequentialCounting && platCount < platReq)
                {
                    return new UnlockResult
                    {
                        IsUnlocked = false,
                        TooltipDetail = UiLocale.F("Platinum classes: {0}/{1}", "Классы с Платиной: {0}/{1}", platCount, platReq)
                    };
                }

                string reqStr = FormatCounters(cfg.Damascus, g.DamascusKills, g.DamascusHeadshots, g.DamascusPmcKills, g.DamascusBossKills);
                string prefix = platCount < platReq
                    ? UiLocale.F("Platinum {0}/{1}, ", "Платина {0}/{1}, ", platCount, platReq)
                    : string.Empty;
                return new UnlockResult
                {
                    IsUnlocked = false,
                    TooltipDetail = UiLocale.F("Damascus: {0}{1}", "Дамаск: {0}{1}", prefix, reqStr)
                };
            }

            if (string.Equals(tier, "DarkMatter", StringComparison.OrdinalIgnoreCase))
            {
                if (g.DarkMatterUnlocked)
                {
                    return new UnlockResult
                    {
                        IsUnlocked = true,
                        TooltipDetail = UiLocale.T("Dark Matter unlocked (all weapons)", "Тёмная материя открыта (всё оружие)")
                    };
                }

                if (cfg.SequentialCounting && !g.DamascusUnlocked)
                {
                    return new UnlockResult
                    {
                        IsUnlocked = false,
                        TooltipDetail = UiLocale.T("Unlock Damascus first", "Сначала откройте Дамаск")
                    };
                }

                string reqStr = FormatCounters(cfg.DarkMatter, g.DarkMatterKills, g.DarkMatterHeadshots, g.DarkMatterPmcKills, g.DarkMatterBossKills);
                return new UnlockResult
                {
                    IsUnlocked = false,
                    TooltipDetail = UiLocale.F("Dark Matter: {0}", "Тёмная материя: {0}", reqStr)
                };
            }

            return Evaluate(preset.UnlockRequirement, activeProfile);
        }

        private static string FormatCounters(TierRequirementConfig req, int kills, int hs, int pmc, int boss)
        {
            var parts = new List<string>(4);
            if (req.Kills > 0)
                parts.Add(UiLocale.F("Kills {0}/{1}", "Убийства {0}/{1}", Math.Min(kills, req.Kills), req.Kills));
            if (req.Headshots > 0)
                parts.Add(UiLocale.F("HS {0}/{1}", "В голову {0}/{1}", Math.Min(hs, req.Headshots), req.Headshots));
            if (req.PmcKills > 0)
                parts.Add(UiLocale.F("PMC {0}/{1}", "ЧВК {0}/{1}", Math.Min(pmc, req.PmcKills), req.PmcKills));
            if (req.BossKills > 0)
                parts.Add(UiLocale.F("Boss {0}/{1}", "Боссы {0}/{1}", Math.Min(boss, req.BossKills), req.BossKills));
            return string.Join(", ", parts);
        }

        public UnlockResult Evaluate(UnlockRequirement req, Profile activeProfile)
        {
            bool enabled = _locksEnabled == null || _locksEnabled();
            if (!enabled || req == null || !req.HasAnyCondition)
                return new UnlockResult { IsUnlocked = true, TooltipDetail = string.Empty };

            Profile profile = ResolveProfile(activeProfile);
            if (profile == null)
                return new UnlockResult { IsUnlocked = true, TooltipDetail = string.Empty };

            bool unlocked = true;
            var details = new List<string>();

            if (!string.IsNullOrWhiteSpace(req.QuestId))
            {
                bool questDone = IsQuestCompleted(profile, req.QuestId);
                if (!questDone)
                    unlocked = false;
                details.Add(UiLocale.F("Quest {0}: {1}", "Квест {0}: {1}",
                    req.QuestId,
                    questDone ? UiLocale.T("completed", "выполнен") : UiLocale.T("not completed", "не выполнен")));
            }

            if (!string.IsNullOrWhiteSpace(req.AchievementId))
            {
                bool achDone = HasAchievement(profile, req.AchievementId);
                if (!achDone)
                    unlocked = false;
                details.Add(UiLocale.F("Achievement {0}: {1}", "Достижение {0}: {1}",
                    req.AchievementId,
                    achDone ? UiLocale.T("unlocked", "получено") : UiLocale.T("locked", "не получено")));
            }

            if (req.KillsRequired > 0)
            {
                int cur = GetCounterInt(profile, CounterTag.Kills);
                if (cur < req.KillsRequired)
                    unlocked = false;
                details.Add(UiLocale.F("Kills: {0}/{1}", "Убийства: {0}/{1}", Math.Min(cur, req.KillsRequired), req.KillsRequired));
            }

            if (req.PmcKillsRequired > 0)
            {
                int cur = GetCounterInt(profile, CounterTag.KilledPmc);
                if (cur < req.PmcKillsRequired)
                    unlocked = false;
                details.Add(UiLocale.F("PMCs: {0}/{1}", "ЧВК: {0}/{1}", Math.Min(cur, req.PmcKillsRequired), req.PmcKillsRequired));
            }

            if (req.BossKillsRequired > 0)
            {
                int cur = GetCounterInt(profile, CounterTag.KilledBoss);
                if (cur < req.BossKillsRequired)
                    unlocked = false;
                details.Add(UiLocale.F("Bosses: {0}/{1}", "Боссы: {0}/{1}", Math.Min(cur, req.BossKillsRequired), req.BossKillsRequired));
            }

            if (req.HeadshotsRequired > 0)
            {
                int cur = GetCounterInt(profile, CounterTag.HeadShots);
                if (cur < req.HeadshotsRequired)
                    unlocked = false;
                details.Add(UiLocale.F("Headshots: {0}/{1}", "Хедшоты: {0}/{1}", Math.Min(cur, req.HeadshotsRequired), req.HeadshotsRequired));
            }

            bool hasNumericCounters = req.KillsRequired > 0 ||
                                      req.PmcKillsRequired > 0 ||
                                      req.BossKillsRequired > 0 ||
                                      req.HeadshotsRequired > 0;

            string localizedHint = UiLocale.IsRussian && !string.IsNullOrWhiteSpace(req.HintRu)
                ? req.HintRu
                : (!string.IsNullOrWhiteSpace(req.Hint) ? req.Hint : req.HintRu);

            string summary;
            if (!string.IsNullOrWhiteSpace(localizedHint))
                summary = hasNumericCounters ? $"{localizedHint} ({string.Join(", ", details)})" : localizedHint;
            else
                summary = string.Join(", ", details);

            return new UnlockResult
            {
                IsUnlocked = unlocked,
                TooltipDetail = summary
            };
        }

        internal static Profile ResolveProfile(Profile preferred)
        {
            if (preferred != null)
                return preferred;

            try
            {
                return ClientAppUtils.GetMainApp()?.Session?.Profile;
            }
            catch
            {
                return null;
            }
        }

        internal static bool IsQuestCompleted(Profile profile, string questId)
        {
            return GetQuestStatus(profile, questId) == EQuestStatus.Success;
        }

        internal static EQuestStatus? GetQuestStatus(Profile profile, string questId)
        {
            if (profile?.QuestsData == null || string.IsNullOrWhiteSpace(questId))
                return null;

            for (int i = 0; i < profile.QuestsData.Count; i++)
            {
                QuestStatusData q = profile.QuestsData[i];
                if (q != null && string.Equals(q.Id, questId, StringComparison.OrdinalIgnoreCase))
                    return q.Status;
            }

            return null;
        }

        internal static string TryGetQuestName(Profile profile, string questId)
        {
            if (profile?.QuestsData == null || string.IsNullOrWhiteSpace(questId))
                return string.Empty;

            for (int i = 0; i < profile.QuestsData.Count; i++)
            {
                QuestStatusData q = profile.QuestsData[i];
                if (q != null && string.Equals(q.Id, questId, StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        string localized = q.Template?.Name?.Localized(null);
                        if (!string.IsNullOrWhiteSpace(localized))
                            return localized;
                    }
                    catch
                    {
                        // Ignore localization lookup failures.
                    }
                }
            }

            return string.Empty;
        }

        internal static bool HasAchievement(Profile profile, string achievementId)
        {
            if (profile.AchievementsData == null)
                return false;

            foreach (var kvp in profile.AchievementsData)
            {
                if (kvp.Value > 0 &&
                    string.Equals(kvp.Key.ToString(), achievementId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        internal static int GetCounterInt(Profile profile, CounterTag tag)
        {
            try
            {
                return profile.EftStats?.OverallCounters?.GetAllInt(new Il2CppSystem.Object[] { Il2CppConversions.BoxIl2Cpp(tag) }) ?? 0;
            }
            catch
            {
                return 0;
            }
        }
    }
}
