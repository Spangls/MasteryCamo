using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;

namespace MasteryCamo.Server;

[Injectable]
public sealed class MasteryAchievementSyncRouter(ISptLogger<MasteryAchievementSyncRouter> logger) : SaveLoadRouter
{
    private readonly record struct ConditionRule(string ConditionId, string CounterKey, int RequiredValue);

    private sealed record AchievementRule(string AchievementId, string DisplayName, ConditionRule[] Conditions);

    private static readonly AchievementRule[] Rules =
    [
        new(
            "6a7b8c9d0000000000000001",
            "Mastery: Gold",
            [
                new("6a7b8c9d0000000000000101", "Kills", 100),
                new("6a7b8c9d0000000000000111", "HeadShots", 25)
            ]),
        new(
            "6a7b8c9d0000000000000002",
            "Mastery: Platinum",
            [
                new("6a7b8c9d0000000000000102", "Kills", 300),
                new("6a7b8c9d0000000000000112", "KilledPmc", 50)
            ]),
        new(
            "6a7b8c9d0000000000000003",
            "Mastery: Damascus",
            [
                new("6a7b8c9d0000000000000104", "Kills", 500),
                new("6a7b8c9d0000000000000113", "HeadShots", 100),
                new("6a7b8c9d0000000000000114", "KilledBoss", 20)
            ]),
        new(
            "6a7b8c9d0000000000000004",
            "Mastery: Dark Matter",
            [
                new("6a7b8c9d0000000000000106", "Kills", 1000),
                new("6a7b8c9d0000000000000115", "KilledPmc", 200),
                new("6a7b8c9d0000000000000107", "KilledBoss", 50)
            ])
    ];

    protected override List<HandledRoute> GetHandledRoutes() =>
    [
        new("masterycamo-achievement-sync", false)
    ];

    protected override SptProfile HandleLoadInternal(SptProfile profile)
    {
        PmcData? pmc = profile?.CharacterData?.PmcData;
        if (pmc == null)
            return profile!;

        Dictionary<string, long> stats = ReadOverallStats(pmc);
        pmc.TaskConditionCounters ??= new Dictionary<MongoId, TaskConditionCounter>();
        pmc.Achievements ??= new Dictionary<MongoId, long>();

        long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        int grantedCount = 0;
        int updatedCounters = 0;

        foreach (AchievementRule rule in Rules)
        {
            var achId = new MongoId(rule.AchievementId);
            bool allMet = true;

            foreach (ConditionRule cond in rule.Conditions)
            {
                var condId = new MongoId(cond.ConditionId);
                stats.TryGetValue(cond.CounterKey, out long statVal);
                double targetVal = Math.Min((double)statVal, cond.RequiredValue);

                if (pmc.TaskConditionCounters.TryGetValue(condId, out TaskConditionCounter? existing) && existing != null)
                {
                    double existingVal = existing.Value ?? 0d;
                    if (targetVal > existingVal)
                    {
                        existing.Value = targetVal;
                        updatedCounters++;
                    }
                    else
                    {
                        targetVal = existingVal;
                    }
                }
                else
                {
                    pmc.TaskConditionCounters[condId] = new TaskConditionCounter
                    {
                        Id = condId,
                        Type = "CounterCreator",
                        SourceId = achId,
                        Value = targetVal
                    };
                    updatedCounters++;
                }

                if (targetVal < cond.RequiredValue)
                    allMet = false;
            }

            if (allMet && !pmc.Achievements.ContainsKey(achId))
            {
                pmc.Achievements[achId] = nowUnix;
                grantedCount++;
            }
        }

        if (grantedCount > 0 || updatedCounters > 0)
        {
            string pmcName = pmc.Info?.Nickname ?? "PMC";
            logger.Info($"[MasteryCamo.Server] Synced profile '{pmcName}': {grantedCount} Mastery achievements granted, {updatedCounters} counters updated.");
        }

        return profile!;
    }

    private static Dictionary<string, long> ReadOverallStats(PmcData pmc)
    {
        var result = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        IEnumerable<CounterKeyValue>? items = pmc.Stats?.Eft?.OverallCounters?.Items;
        if (items == null)
            return result;

        foreach (CounterKeyValue item in items)
        {
            if (item?.Key == null || item.Key.Count != 1)
                continue;

            string? singleKey = item.Key.FirstOrDefault();
            if (!string.IsNullOrEmpty(singleKey))
                result[singleKey] = item.Value ?? 0L;
        }

        return result;
    }
}
