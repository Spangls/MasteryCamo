using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;

namespace MasteryCamo.Server;

/// <summary>
/// HTTP routes exposing per-profile camo, sticker, and progression sync to the SPT client.
/// </summary>
[Injectable]
public sealed class MasteryCamoStaticRouter : StaticRouter
{
    private const string GoldAchievementId = "6a7b8c9d0000000000000001";
    private const string PlatinumAchievementId = "6a7b8c9d0000000000000002";
    private const string DamascusAchievementId = "6a7b8c9d0000000000000003";
    private const string DarkMatterAchievementId = "6a7b8c9d0000000000000004";

    public MasteryCamoStaticRouter(
        JsonUtil jsonUtil,
        HttpResponseUtil httpResponseUtil,
        CamoAssignmentService assignmentService,
        SaveServer saveServer)
        : base(jsonUtil,
        [
            new RouteAction<EmptyRequestData>(
                "/masterycamo/assignments",
                (_, _, sessionId, _, _) => ValueTask.FromResult(
                    httpResponseUtil.NoBody(assignmentService.GetProfileStore(sessionId.ToString())))),
            new RouteAction<SetCamoAssignmentRequest>(
                "/masterycamo/assignments/set",
                (_, info, sessionId, _, _) =>
                {
                    bool changed = false;
                    bool ok = info?.Assignment != null &&
                              assignmentService.TrySetAssignment(sessionId.ToString(), info.Assignment, out changed);
                    return ValueTask.FromResult(httpResponseUtil.NoBody(new CamoAckResponse { Ok = ok, Changed = ok && changed }));
                }),
            new RouteAction<ClearCamoAssignmentRequest>(
                "/masterycamo/assignments/clear",
                (_, info, sessionId, _, _) =>
                {
                    bool changed = false;
                    bool ok = info != null &&
                              assignmentService.TryClearAssignment(sessionId.ToString(), info.WeaponId, out changed);
                    return ValueTask.FromResult(httpResponseUtil.NoBody(new CamoAckResponse { Ok = ok, Changed = ok && changed }));
                }),
            new RouteAction<ImportCamoAssignmentsRequest>(
                "/masterycamo/assignments/import",
                (_, info, sessionId, _, _) => ValueTask.FromResult(
                    httpResponseUtil.NoBody(assignmentService.ImportMissing(sessionId.ToString(), info?.Weapons)))),
            new RouteAction<EmptyRequestData>(
                "/masterycamo/progression",
                (_, _, sessionId, _, _) => ValueTask.FromResult(
                    httpResponseUtil.NoBody(assignmentService.GetProgression(sessionId.ToString())))),
            new RouteAction<SetProgressionRequest>(
                "/masterycamo/progression/save",
                (_, info, sessionId, _, _) =>
                {
                    bool changed = false;
                    MasteryProgressionData? merged = null;
                    bool ok = info?.Progression != null &&
                              assignmentService.TrySetProgression(sessionId.ToString(), info.Progression, out changed, out merged);
                    if (ok && merged != null)
                        TryGrantAchievements(saveServer, sessionId, merged);

                    return ValueTask.FromResult(httpResponseUtil.NoBody(new CamoAckResponse { Ok = ok, Changed = ok && changed }));
                })
        ])
    {
    }

    private static void TryGrantAchievements(SaveServer saveServer, MongoId sessionId, MasteryProgressionData progress)
    {
        SptProfile? profile = saveServer.GetProfile(sessionId);
        PmcData? pmc = profile?.CharacterData?.PmcData;
        if (pmc == null)
            return;

        pmc.Achievements ??= new Dictionary<MongoId, long>();
        long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        bool anyGold = false;
        bool anyPlatinum = false;
        if (progress.Classes != null)
        {
            foreach (ClassMasteryProgressData cls in progress.Classes.Values)
            {
                if (cls == null)
                    continue;
                if (cls.GoldUnlocked)
                    anyGold = true;
                if (cls.PlatinumUnlocked)
                    anyPlatinum = true;
            }
        }

        if (anyGold)
            pmc.Achievements.TryAdd(new MongoId(GoldAchievementId), nowUnix);
        if (anyPlatinum)
            pmc.Achievements.TryAdd(new MongoId(PlatinumAchievementId), nowUnix);
        if (progress.DamascusUnlocked)
            pmc.Achievements.TryAdd(new MongoId(DamascusAchievementId), nowUnix);
        if (progress.DarkMatterUnlocked)
            pmc.Achievements.TryAdd(new MongoId(DarkMatterAchievementId), nowUnix);
    }
}
