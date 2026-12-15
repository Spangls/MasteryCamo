using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace MasteryCamo.Client
{
    public enum CamoCategory
    {
        All,
        Mastery,
        Military,
        Special,
        Solid
    }

    public sealed class CamoLayerConfig
    {
        public string ColorHex { get; set; } = "#FFFFFF";
        public string TexturePath { get; set; } = string.Empty;
        public float Metallic { get; set; }
        public float Smoothness { get; set; } = 0.45f;
        public string EmissionHex { get; set; } = "#000000";
        public float EmissionIntensity { get; set; }
        public float Tiling { get; set; } = 1.0f;
        public float ScrollSpeedX { get; set; }
        public float ScrollSpeedY { get; set; }
    }

    public sealed class UnlockRequirement
    {
        public string QuestId { get; set; } = string.Empty;
        public string AchievementId { get; set; } = string.Empty;
        public int KillsRequired { get; set; }
    }

    public sealed class CamoPreset
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        [JsonConverter(typeof(StringEnumConverter))]
        public CamoCategory Category { get; set; } = CamoCategory.Military;

        public string Description { get; set; } = string.Empty;
        public string PreviewColorHex { get; set; } = "#444444";
        public string PreviewAccentHex { get; set; } = "#888888";
        public string ThumbnailPath { get; set; } = string.Empty;
        public CamoLayerConfig Layer1 { get; set; } = new CamoLayerConfig();
        public CamoLayerConfig Layer2 { get; set; } = new CamoLayerConfig();
        public CamoLayerConfig Layer3 { get; set; } = new CamoLayerConfig();
        public UnlockRequirement UnlockRequirement { get; set; }
    }

    public sealed class WeaponCamoAssignment
    {
        public string WeaponId { get; set; } = string.Empty;
        public string WeaponTpl { get; set; } = string.Empty;
        public string PresetId { get; set; } = string.Empty;
        public bool PaintOptics { get; set; } = true;
        public bool PaintMuzzles { get; set; } = true;
        public bool PaintMagazines { get; set; } = true;
        public bool PaintTactical { get; set; } = true;
        public float TextureScale { get; set; } = 1.0f;
        public long UpdatedUtcTicks { get; set; }
    }

    public sealed class CamoStoreFile
    {
        public int SchemaVersion { get; set; } = 1;
        public Dictionary<string, WeaponCamoAssignment> Weapons { get; set; } = new Dictionary<string, WeaponCamoAssignment>(StringComparer.Ordinal);
    }
}
