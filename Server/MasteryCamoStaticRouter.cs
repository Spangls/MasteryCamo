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
                    httpResponseUtil.NoBody(assignmentService.ImportMissing(sessionId.ToString(), info?.Weapons))))
        ])
    {
    }
}
