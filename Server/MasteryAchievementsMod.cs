using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Routers;
using SPTarkov.Server.Core.Utils;
using IoPath = System.IO.Path;

namespace MasteryCamo.Server;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public sealed class MasteryAchievementsMod(
    TemplateTable templateTable,
    LocaleTable localeTable,
    ImageRouter imageRouter,
    JsonUtil jsonUtil,
    CamoAssignmentService assignmentService,
    ISptLogger<MasteryAchievementsMod> logger) : IOnLoad
{
    private static readonly HashSet<string> ValidImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg"
    };

    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string modDir = IoPath.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? AppContext.BaseDirectory;
        string dbDir = IoPath.Combine(modDir, "db");

        int addedAchievements = await LoadAchievementsAsync(IoPath.Combine(dbDir, "achievements.json"), cancellationToken);
        int registeredImages = RegisterImages(IoPath.Combine(dbDir, "images"));
        await RegisterLocalesAsync(IoPath.Combine(dbDir, "locales"), cancellationToken);

        MailInsuranceRemapPatch.Enable(assignmentService, logger);
        logger.Info($"[MasteryCamo.Server] Loaded {addedAchievements} Mastery achievements and {registeredImages} icons.");
    }

    private async Task<int> LoadAchievementsAsync(string achievementsPath, CancellationToken cancellationToken)
    {
        if (!File.Exists(achievementsPath))
        {
            logger.Warning($"[MasteryCamo.Server] Achievements file not found: '{achievementsPath}'");
            return 0;
        }

        List<Achievement>? loaded = await jsonUtil.DeserializeFromFileAsync<List<Achievement>>(achievementsPath, cancellationToken);
        if (loaded == null || loaded.Count == 0)
            return 0;

        var existingIds = new HashSet<MongoId>(templateTable.Achievements.Select(a => a.Id));
        int count = 0;
        foreach (Achievement ach in loaded)
        {
            if (ach == null || !existingIds.Add(ach.Id))
                continue;

            templateTable.Achievements.Add(ach);
            count++;
        }

        return count;
    }

    private int RegisterImages(string imagesDir)
    {
        if (!Directory.Exists(imagesDir))
            return 0;

        int count = 0;
        foreach (string file in Directory.GetFiles(imagesDir, "*.*", SearchOption.TopDirectoryOnly))
        {
            if (!ValidImageExtensions.Contains(IoPath.GetExtension(file)))
                continue;

            string key = "/files/achievement/" + IoPath.GetFileNameWithoutExtension(file);
            imageRouter.AddRoute(key, file);
            count++;
        }

        return count;
    }

    private async Task RegisterLocalesAsync(string localesDir, CancellationToken cancellationToken)
    {
        string ruPath = IoPath.Combine(localesDir, "ru.json");
        string enPath = IoPath.Combine(localesDir, "en.json");

        Dictionary<string, string>? ru = File.Exists(ruPath)
            ? await jsonUtil.DeserializeFromFileAsync<Dictionary<string, string>>(ruPath, cancellationToken)
            : null;
        Dictionary<string, string>? en = File.Exists(enPath)
            ? await jsonUtil.DeserializeFromFileAsync<Dictionary<string, string>>(enPath, cancellationToken)
            : null;

        if ((ru == null || ru.Count == 0) && (en == null || en.Count == 0))
            return;

        foreach ((string lang, var lazyLocale) in localeTable.Global)
        {
            Dictionary<string, string>? entries = string.Equals(lang, "ru", StringComparison.OrdinalIgnoreCase)
                ? (ru ?? en)
                : (en ?? ru);

            if (entries == null || entries.Count == 0)
                continue;

            Dictionary<string, string> captured = entries;
            lazyLocale.AddTransformer(dict =>
            {
                if (dict != null)
                {
                    foreach (KeyValuePair<string, string> kvp in captured)
                        dict[kvp.Key] = kvp.Value;
                }
                return dict!;
            });
        }
    }
}
