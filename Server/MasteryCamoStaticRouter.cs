using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Utils;

namespace MasteryCamo.Server;

/// <summary>
/// HTTP routes exposing per-profile camo and sticker assignment sync to the SPT client.
/// </summary>
[Injectable]
public sealed class MasteryCamoStaticRouter : StaticRouter
{
    public MasteryCamoStaticRouter(
        JsonUtil jsonUtil,
        HttpResponseUtil httpResponseUtil,
        CamoAssignmentService assignmentService)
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
                    bool changed = info?.Assignment != null &&
                                   assignmentService.SetAssignment(sessionId.ToString(), info.Assignment);
                    return ValueTask.FromResult(httpResponseUtil.NoBody(new CamoAckResponse { Ok = true, Changed = changed }));
                }),
            new RouteAction<ClearCamoAssignmentRequest>(
                "/masterycamo/assignments/clear",
                (_, info, sessionId, _, _) =>
                {
                    bool changed = info != null &&
                                   assignmentService.ClearAssignment(sessionId.ToString(), info.WeaponId);
                    return ValueTask.FromResult(httpResponseUtil.NoBody(new CamoAckResponse { Ok = true, Changed = changed }));
                }),
            new RouteAction<ImportCamoAssignmentsRequest>(
                "/masterycamo/assignments/import",
                (_, info, sessionId, _, _) => ValueTask.FromResult(
                    httpResponseUtil.NoBody(assignmentService.ImportMissing(sessionId.ToString(), info?.Weapons))))
        ])
    {
    }
}
