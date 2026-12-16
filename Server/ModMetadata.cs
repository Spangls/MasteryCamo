using SemanticVersioning;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SemVersion = SemanticVersioning.Version;

namespace MasteryCamo.Server;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.masterycamo.server";
    public string Name { get; init; } = "MasteryCamo";
    public string Author { get; init; } = "MasteryCamo";
    public List<string>? Contributors { get; init; }
    public SemVersion Version { get; init; } = new("0.1.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.0");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; } = "https://github.com/Spangls/MasteryCamo";
    public bool? IsBundleMod { get; init; }
    public bool HasPrepatcher { get; init; }
    public string License { get; init; } = "MIT";
}
