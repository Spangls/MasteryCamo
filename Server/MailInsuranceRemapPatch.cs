using System.Reflection;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Dialog;
using SPTarkov.Server.Core.Services.Commerce;

namespace MasteryCamo.Server;

/// <summary>
/// Tracks weapon Item.Id remaps performed by MailSendService when insurance/mail clones items with ReplaceIDs.
/// </summary>
internal static class MailInsuranceRemapPatch
{
    private static readonly object PatchLock = new();
    private static CamoAssignmentService? _assignmentService;
    private static ISptLogger<MasteryAchievementsMod>? _logger;
    private static bool _applied;

    public static void Enable(CamoAssignmentService assignmentService, ISptLogger<MasteryAchievementsMod> logger)
    {
        lock (PatchLock)
        {
            _assignmentService = assignmentService;
            _logger = logger;
            if (_applied)
                return;

            MethodInfo? target = AccessTools.Method(
                typeof(MailSendService),
                "ProcessItemsBeforeAddingToMail",
                [typeof(MessageType?), typeof(SendMessageDetails)]);

            if (target == null)
            {
                logger.Warning("[MasteryCamo.Server] Could not locate MailSendService.ProcessItemsBeforeAddingToMail; insurance camo remapping disabled.");
                return;
            }

            var harmony = new Harmony("com.spangls.masterycamo.mailremap");
            harmony.Patch(
                target,
                prefix: new HarmonyMethod(typeof(MailInsuranceRemapPatch), nameof(Prefix)),
                postfix: new HarmonyMethod(typeof(MailInsuranceRemapPatch), nameof(Postfix)));

            _applied = true;
            logger.Info("[MasteryCamo.Server] Enabled mail/insurance weapon ID remap hook.");
        }
    }

    private static void Prefix(SendMessageDetails? messageDetails, out List<(string OldId, string Tpl)>? __state)
    {
        __state = null;
        List<Item>? items = messageDetails?.Items;
        if (items == null || items.Count == 0)
            return;

        var snapshot = new List<(string OldId, string Tpl)>(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            Item? item = items[i];
            snapshot.Add(item != null
                ? (item.Id.ToString(), item.Template.ToString())
                : (string.Empty, string.Empty));
        }

        __state = snapshot;
    }

    private static void Postfix(SendMessageDetails? messageDetails, List<(string OldId, string Tpl)>? __state)
    {
        try
        {
            if (__state == null || _assignmentService == null)
                return;

            List<Item>? items = messageDetails?.Items;
            if (items == null || items.Count != __state.Count)
                return;

            string profileId = messageDetails!.RecipientId.ToString();
            if (string.IsNullOrEmpty(profileId))
                return;

            List<(string OldId, string NewId, string Template)>? remaps = null;
            for (int i = 0; i < items.Count; i++)
            {
                Item? item = items[i];
                if (item == null)
                    continue;

                (string oldId, string oldTpl) = __state[i];
                if (string.IsNullOrEmpty(oldId))
                    continue;

                string newId = item.Id.ToString();
                string newTpl = item.Template.ToString();
                if (string.Equals(oldId, newId, StringComparison.Ordinal))
                    continue;

                if (!string.IsNullOrEmpty(oldTpl) &&
                    !string.IsNullOrEmpty(newTpl) &&
                    !string.Equals(oldTpl, newTpl, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                remaps ??= new List<(string, string, string)>();
                remaps.Add((oldId, newId, newTpl));
            }

            if (remaps != null && remaps.Count > 0)
                _assignmentService.RemapWeaponIds(profileId, remaps);
        }
        catch (Exception ex)
        {
            _logger?.Warning($"[MasteryCamo.Server] Error during mail weapon ID remap: {ex.Message}");
        }
    }
}
