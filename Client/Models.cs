using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace MasteryCamo.Client
{
    public enum ModuleLayerOverride
    {
        Auto = 0,
        Layer1 = 1,
        Layer2 = 2,
        Layer3 = 3,
        Stock = 4
    }

    public enum CamoCategory
    {
        All,
        Mastery,
        Unique,
        Event,
        Spray,
        Flora,
        Digital,
        Splinter,
        Stripes,
        Topo,
        Tiger,
        Special,
        Solid
    }

    internal sealed class CamoCategoryConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(CamoCategory) || objectType == typeof(CamoCategory?);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return CamoCategory.Special;

            if (reader.TokenType == JsonToken.Integer)
            {
                int val = Convert.ToInt32(reader.Value);
                return Enum.IsDefined(typeof(CamoCategory), val) ? (CamoCategory)val : CamoCategory.Special;
            }

            if (reader.TokenType == JsonToken.String)
            {
                string raw = (reader.Value as string)?.Trim() ?? string.Empty;
                if (string.Equals(raw, "Military", StringComparison.OrdinalIgnoreCase))
                    return CamoCategory.Solid;
                if (string.Equals(raw, "SprayPaint", StringComparison.OrdinalIgnoreCase))
                    return CamoCategory.Spray;
                if (string.Equals(raw, "Woodland", StringComparison.OrdinalIgnoreCase))
                    return CamoCategory.Flora;
                if (Enum.TryParse(raw, true, out CamoCategory parsed) && Enum.IsDefined(typeof(CamoCategory), parsed))
                    return parsed;
            }

            return CamoCategory.Special;
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            writer.WriteValue(value != null ? value.ToString() : CamoCategory.Special.ToString());
        }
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
        public float TextureStrength { get; set; } = 1.0f;
        public float ScrollSpeedX { get; set; }
        public float ScrollSpeedY { get; set; }
    }

    public sealed class UnlockRequirement
    {
        public string QuestId { get; set; } = string.Empty;
        public string AchievementId { get; set; } = string.Empty;
        public string ProgressionTier { get; set; } = string.Empty;
        public int KillsRequired { get; set; }
        public int PmcKillsRequired { get; set; }
        public int BossKillsRequired { get; set; }
        public int HeadshotsRequired { get; set; }
        public string Hint { get; set; } = string.Empty;
        public string HintRu { get; set; } = string.Empty;

        [JsonIgnore]
        public bool HasAnyCondition =>
            !string.IsNullOrWhiteSpace(QuestId) ||
            !string.IsNullOrWhiteSpace(AchievementId) ||
            !string.IsNullOrWhiteSpace(ProgressionTier) ||
            KillsRequired > 0 ||
            PmcKillsRequired > 0 ||
            BossKillsRequired > 0 ||
            HeadshotsRequired > 0;
    }

    public sealed class StickerPresetEntry
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public UnlockRequirement UnlockRequirement { get; set; }
    }

    public sealed class StickerPresetsManifest
    {
        public int SchemaVersion { get; set; } = 1;
        public List<StickerPresetEntry> Presets { get; set; } = new List<StickerPresetEntry>();
    }

    public sealed class MasteryEffectConfig
    {
        public int Mode { get; set; }
        public bool ApplyToLayer1 { get; set; } = true;
        public bool ApplyToLayer2 { get; set; }
        public bool ApplyToLayer3 { get; set; }
        public string DeepColorHex { get; set; } = "#0A031F";
        public string MidColorHex { get; set; } = "#5C0FB8";
        public string HighColorHex { get; set; } = "#EB2EFA";
        public string FresnelColorHex { get; set; } = "#1FE0FF";
        public float FresnelPower { get; set; } = 2.6f;
        public float FresnelIntensity { get; set; } = 1.15f;
        public float ScrollAx { get; set; } = 0.06f;
        public float ScrollAy { get; set; } = 0.04f;
        public float ScrollBx { get; set; } = -0.04f;
        public float ScrollBy { get; set; } = 0.07f;
        public float WaveCenterOffset { get; set; }
        public float ParallaxDepth { get; set; } = 0.035f;
        public string VeinColorHex { get; set; } = "#C747FF";
        public float VeinIntensity { get; set; } = 1.45f;
        public float VeinSharpness { get; set; } = 4.0f;
        public float SparkleIntensity { get; set; } = 0.45f;
        public float GlitterDensity { get; set; } = 1.0f;
        public float GlitterSize { get; set; } = 1.0f;
        public float GlitterSpeed { get; set; } = 1.0f;
        public float GlitterTwinkleIntensity { get; set; } = 0.45f;
        public float GlitterTwinkleSpeed { get; set; } = 1.0f;
        public float GlitterDeformation { get; set; } = 0.25f;
        public float GlitterMaxDensity { get; set; } = 3.5f;
        public float GlitterMaxSize { get; set; } = 1.3f;
        public float GlitterMaxBrightness { get; set; } = 1.5f;
        public float GlitterMaxStretch { get; set; } = 1.8f;
        public bool GlitterHalosEnabled { get; set; } = true;
        public float GlitterRedHaloStrength { get; set; } = 1.0f;
        public float GlitterMagentaHaloStrength { get; set; } = 0.6f;
        public float GlitterRedHaloRadius { get; set; } = 1.8f;
        public float GlitterMagentaHaloRadius { get; set; } = 3.2f;
        public string GlitterRedHaloColorHex { get; set; } = "#FF183C";
        public string GlitterMagentaHaloColorHex { get; set; } = "#FF006E";
        public bool StarsEnabled { get; set; } = true;
        public float StarIntensity { get; set; } = 1.0f;
        public float StarDensity { get; set; } = 1.0f;
        public float StarSize { get; set; } = 1.0f;
        public float StarParallax { get; set; } = 1.5f;
        public float StarOcclusion { get; set; } = 1.0f;
        public float StarTwinkle { get; set; } = 1.0f;
        public float StarDriftSpeed { get; set; } = 0.0f;
        public bool NebulaEnabled { get; set; } = true;
        public float NebulaIntensity { get; set; } = 0.60f;
        public float NebulaDensity { get; set; } = 1.0f;
        public float NebulaScale { get; set; } = 1.0f;
        public float NebulaSpeed { get; set; } = 0.24f;
        public float NebulaParallax { get; set; } = 1.10f;
        public string NebulaColorAHex { get; set; } = "#273BFF";
        public string NebulaColorBHex { get; set; } = "#7955FF";
        public string NebulaColorCHex { get; set; } = "#ED42C4";
        public bool UseCustomPalette { get; set; }
        public string GlitterCoreColorHex { get; set; } = "#FFD044";
        public string GlitterBodyColorHex { get; set; } = "#FF7400";
        public string L2EmberColorHex { get; set; } = "#FF4A08";
        public float L2EmberStrength { get; set; }
    }

    public sealed class CustomShaderConfig
    {
        public string BundlePath { get; set; } = string.Empty;
        public string ShaderName { get; set; } = string.Empty;
        public bool Reactive { get; set; }
        public Dictionary<string, float> Floats { get; set; } = new Dictionary<string, float>();
        public Dictionary<string, string> Colors { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, float[]> Vectors { get; set; } = new Dictionary<string, float[]>();
        public Dictionary<string, string> Textures { get; set; } = new Dictionary<string, string>();
    }

    public sealed class CamoPreset
    {
        public int PresetSchemaVersion { get; set; }
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        [JsonConverter(typeof(CamoCategoryConverter))]
        public CamoCategory Category { get; set; } = CamoCategory.Special;

        public string Description { get; set; } = string.Empty;
        public string PreviewColorHex { get; set; } = "#444444";
        public string PreviewAccentHex { get; set; } = "#888888";
        public string ThumbnailPath { get; set; } = string.Empty;
        public string SourcePack { get; set; } = string.Empty;
        [JsonIgnore]
        public string BaseDir { get; set; } = string.Empty;
        public float OriginalDetailStrength { get; set; } = 0.55f;
        public float OriginalGlossStrength { get; set; } = 0.65f;
        public float StudioReflection { get; set; }
        public int ProjectionMode { get; set; }
        public float TriplanarScale { get; set; } = 4.0f;
        public int DefaultTextureRotationSteps { get; set; }
        public float DefaultTextureOffsetX { get; set; }
        public float DefaultTextureOffsetY { get; set; }
        public CamoLayerConfig Layer1 { get; set; } = new CamoLayerConfig();
        public CamoLayerConfig Layer2 { get; set; } = new CamoLayerConfig();
        public CamoLayerConfig Layer3 { get; set; } = new CamoLayerConfig();
        public MasteryEffectConfig Mastery { get; set; }
        public CustomShaderConfig CustomShader { get; set; }
        public UnlockRequirement UnlockRequirement { get; set; }
    }

    public sealed class StickerSlotConfig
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

    public sealed class WeaponCamoAssignment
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
        public Dictionary<string, int> ModuleOverrides { get; set; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, int> CategoryOverrides { get; set; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public List<StickerSlotConfig> Stickers { get; set; } = new List<StickerSlotConfig>();
        public long UpdatedUtcTicks { get; set; }

        public ModuleLayerOverride GetModuleOverride(string slotPath)
        {
            if (ModuleOverrides == null || ModuleOverrides.Count == 0)
                return ModuleLayerOverride.Auto;

            string key = string.IsNullOrWhiteSpace(slotPath) ? "root" : slotPath;
            if (!ModuleOverrides.TryGetValue(key, out int raw))
                return ModuleLayerOverride.Auto;

            if (raw < (int)ModuleLayerOverride.Auto || raw > (int)ModuleLayerOverride.Stock)
                return ModuleLayerOverride.Auto;

            return (ModuleLayerOverride)raw;
        }

        public bool SetModuleOverride(string slotPath, ModuleLayerOverride value)
        {
            string key = string.IsNullOrWhiteSpace(slotPath) ? "root" : slotPath;
            if (ModuleOverrides == null)
                ModuleOverrides = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            if (value == ModuleLayerOverride.Auto)
                return ModuleOverrides.Remove(key);

            int next = (int)value;
            if (ModuleOverrides.TryGetValue(key, out int existing) && existing == next)
                return false;

            ModuleOverrides[key] = next;
            return true;
        }

        public ModuleLayerOverride GetCategoryOverride(AttachmentCategory category)
        {
            if (category == AttachmentCategory.Core)
                return ModuleLayerOverride.Auto;

            string key = category.ToString();
            if (CategoryOverrides != null && CategoryOverrides.TryGetValue(key, out int raw))
            {
                if (raw >= (int)ModuleLayerOverride.Auto && raw <= (int)ModuleLayerOverride.Stock)
                    return (ModuleLayerOverride)raw;
            }

            switch (category)
            {
                case AttachmentCategory.Optic: return PaintOptics ? ModuleLayerOverride.Auto : ModuleLayerOverride.Stock;
                case AttachmentCategory.Muzzle: return PaintMuzzles ? ModuleLayerOverride.Auto : ModuleLayerOverride.Stock;
                case AttachmentCategory.Magazine: return PaintMagazines ? ModuleLayerOverride.Auto : ModuleLayerOverride.Stock;
                case AttachmentCategory.Tactical: return PaintTactical ? ModuleLayerOverride.Auto : ModuleLayerOverride.Stock;
                case AttachmentCategory.Foregrip: return PaintForegrips ? ModuleLayerOverride.Auto : ModuleLayerOverride.Stock;
                default: return ModuleLayerOverride.Auto;
            }
        }

        public bool SetCategoryOverride(AttachmentCategory category, ModuleLayerOverride value)
        {
            if (category == AttachmentCategory.Core)
                return false;

            string key = category.ToString();
            if (CategoryOverrides == null)
                CategoryOverrides = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            ModuleLayerOverride prev = GetCategoryOverride(category);
            bool dictChanged;
            if (value == ModuleLayerOverride.Auto)
            {
                dictChanged = CategoryOverrides.Remove(key);
            }
            else
            {
                int next = (int)value;
                if (CategoryOverrides.TryGetValue(key, out int existing) && existing == next)
                {
                    dictChanged = false;
                }
                else
                {
                    CategoryOverrides[key] = next;
                    dictChanged = true;
                }
            }

            bool paint = value != ModuleLayerOverride.Stock;
            bool boolChanged = false;
            switch (category)
            {
                case AttachmentCategory.Optic:
                    boolChanged = PaintOptics != paint;
                    PaintOptics = paint;
                    break;
                case AttachmentCategory.Muzzle:
                    boolChanged = PaintMuzzles != paint;
                    PaintMuzzles = paint;
                    break;
                case AttachmentCategory.Magazine:
                    boolChanged = PaintMagazines != paint;
                    PaintMagazines = paint;
                    break;
                case AttachmentCategory.Tactical:
                    boolChanged = PaintTactical != paint;
                    PaintTactical = paint;
                    break;
                case AttachmentCategory.Foregrip:
                    boolChanged = PaintForegrips != paint;
                    PaintForegrips = paint;
                    break;
            }

            return dictChanged || boolChanged || prev != value;
        }

        public bool HasActiveStickers
        {
            get
            {
                if (Stickers == null)
                    return false;
                for (int i = 0; i < Stickers.Count; i++)
                {
                    if (Stickers[i] != null && !string.IsNullOrEmpty(Stickers[i].StickerId))
                        return true;
                }
                return false;
            }
        }

        public bool HasAnyEffect => !string.IsNullOrEmpty(PresetId) || HasActiveStickers;
    }

    public sealed class CamoStoreFile
    {
        public int SchemaVersion { get; set; } = 1;
        public string ProfileId { get; set; } = string.Empty;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool LoadFailed { get; set; }
        public Dictionary<string, WeaponCamoAssignment> Weapons { get; set; } = new Dictionary<string, WeaponCamoAssignment>(StringComparer.Ordinal);
    }
}
