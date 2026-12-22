using System.Text.Json.Serialization;
using SPTarkov.Server.Core.Models.Utils;

namespace MasteryCamo.Server;

/// <summary>
/// Persisted decal slot configuration matching MasteryCamo.Client.StickerSlotConfig.
/// </summary>
public sealed class StickerSlotData
{
    public string StickerId { get; set; } = string.Empty;
    public float PosX { get; set; }
    public float PosY { get; set; }
    public float PosZ { get; set; }
    public float DirX { get; set; } = 1.0f;
    public float DirY { get; set; }
    public float DirZ { get; set; }
    public float UpX { get; set; }
    public float UpY { get; set; } = 1.0f;
    public float UpZ { get; set; }
    public float Scale { get; set; } = 0.055f;
    public float RotationDeg { get; set; }
    public float Depth { get; set; } = 0.18f;
    public float Opacity { get; set; } = 0.92f;
    public bool MirrorOppositeSide { get; set; }
}

/// <summary>
/// Persisted per-weapon camo and sticker assignment matching MasteryCamo.Client.WeaponCamoAssignment.
/// </summary>
public sealed class WeaponCamoAssignmentData
{
    public string WeaponId { get; set; } = string.Empty;
    public string WeaponTpl { get; set; } = string.Empty;
    public string PresetId { get; set; } = string.Empty;
    public bool PaintOptics { get; set; } = true;
    public bool PaintMuzzles { get; set; } = true;
    public bool PaintMagazines { get; set; } = true;
    public bool PaintTactical { get; set; } = true;
    public bool PaintForegrips { get; set; } = true;
    public float TextureScale { get; set; } = 1.0f;
    public int TextureRotationSteps { get; set; }
    public float TextureOffsetX { get; set; }
    public float TextureOffsetY { get; set; }
    public Dictionary<string, int>? ModuleOverrides { get; set; }
    public Dictionary<string, int>? CategoryOverrides { get; set; }
    public List<StickerSlotData> Stickers { get; set; } = new();
    public long UpdatedUtcTicks { get; set; }
}

public sealed class ClassMasteryProgressData
{
    public int GoldKills { get; set; }
    public int GoldHeadshots { get; set; }
    public int GoldPmcKills { get; set; }
    public int GoldBossKills { get; set; }
    public bool GoldUnlocked { get; set; }

    public int PlatinumKills { get; set; }
    public int PlatinumHeadshots { get; set; }
    public int PlatinumPmcKills { get; set; }
    public int PlatinumBossKills { get; set; }
    public bool PlatinumUnlocked { get; set; }
}

public sealed class MasteryProgressionData
{
    public int SchemaVersion { get; set; } = 1;
    public Dictionary<string, ClassMasteryProgressData> Classes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public int DamascusKills { get; set; }
    public int DamascusHeadshots { get; set; }
    public int DamascusPmcKills { get; set; }
    public int DamascusBossKills { get; set; }
    public bool DamascusUnlocked { get; set; }

    public int DarkMatterKills { get; set; }
    public int DarkMatterHeadshots { get; set; }
    public int DarkMatterPmcKills { get; set; }
    public int DarkMatterBossKills { get; set; }
    public bool DarkMatterUnlocked { get; set; }

    public long UpdatedUtcTicks { get; set; }
}

/// <summary>
/// Root profile assignment store payload shared between server and client.
/// </summary>
public sealed class CamoStoreData
{
    public int SchemaVersion { get; set; } = 1;
    public Dictionary<string, WeaponCamoAssignmentData> Weapons { get; set; } = new(StringComparer.Ordinal);
    public MasteryProgressionData? Progression { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LoadFailed { get; set; }
}

public sealed class SetProgressionRequest : IRequestData
{
    public MasteryProgressionData? Progression { get; set; }
}

public sealed class SetCamoAssignmentRequest : IRequestData
{
    public WeaponCamoAssignmentData? Assignment { get; set; }
}

public sealed class ClearCamoAssignmentRequest : IRequestData
{
    public string WeaponId { get; set; } = string.Empty;
}

public sealed class ImportCamoAssignmentsRequest : IRequestData
{
    public Dictionary<string, WeaponCamoAssignmentData>? Weapons { get; set; }
}

public sealed class CamoAckResponse
{
    public bool Ok { get; set; }
    public bool Changed { get; set; }
}
