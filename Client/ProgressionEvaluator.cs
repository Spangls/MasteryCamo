using System;
using System.Collections.Generic;
using EFT;
using EFT.Counters;
using EFT.Quests;
using SPT.Reflection.Utils;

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

        public ProgressionEvaluator(Func<bool> locksEnabled)
        {
            _locksEnabled = locksEnabled;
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

        private static Profile ResolveProfile(Profile preferred)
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

        private static bool IsQuestCompleted(Profile profile, string questId)
        {
            if (profile.QuestsData == null)
                return false;

            for (int i = 0; i < profile.QuestsData.Count; i++)
            {
                QuestDataClass q = profile.QuestsData[i];
                if (q != null &&
                    string.Equals(q.Id, questId, StringComparison.OrdinalIgnoreCase) &&
                    q.Status == EQuestStatus.Success)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasAchievement(Profile profile, string achievementId)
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

        private static int GetCounterInt(Profile profile, CounterTag tag)
        {
            try
            {
                return profile.EftStats?.OverallCounters?.GetAllInt(new object[] { tag }) ?? 0;
            }
            catch
            {
                return 0;
            }
        }
    }
}
