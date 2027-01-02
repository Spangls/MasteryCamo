using System;
using System.Collections;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class MasteryCamoBehaviour : MonoBehaviour
    {
        public MasteryCamoBehaviour(IntPtr ptr) : base(ptr) { }

        private void Update() => Plugin.Instance?.OnUpdate();
        private void OnGUI() => Plugin.Instance?.OnGui();
        private void OnDestroy() => Plugin.Instance?.OnBehaviourDestroy();
    }

    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BasePlugin
    {
        public const string PluginGuid = "com.spangls.masterycamo";
        public const string PluginName = "Spangls-MasteryCamo";
        public const string PluginVersion = "2.2.0";

        public static Plugin Instance { get; private set; }

        public string PluginDir { get; private set; }
        public CamoStore Store { get; private set; }
        public TemplateLayerStore TemplateLayers { get; private set; }
        public FavoriteCamoStore Favorites { get; private set; }
        public CamoCatalog Catalog { get; private set; }
        public StickerCatalog Stickers { get; private set; }
        public PreviewSession Session { get; private set; }
        public CamoShaderProvider ShaderProvider { get; private set; }
        public CamoMaterialManager Materials { get; private set; }
        public ProgressionEvaluator Progression { get; private set; }
        public ProgressionStore ProgressionStore { get; private set; }
        public KillstreakTracker Killstreaks { get; private set; }
        public BotCamoDistributor BotCamos { get; private set; }
        public Sprite ContextMenuIcon { get; private set; }

        private static readonly string[] AnimeCamoIds = { "cat_girl_smile" };

        public ConfigEntry<UiLanguageMode> Language { get; private set; }
        public ConfigEntry<bool> AllowWinterSnowOnWeapons { get; private set; }
        public ConfigEntry<bool> HideAnimeCamos { get; private set; }
        public ConfigEntry<string> HiddenCamos { get; private set; }
        public ConfigEntry<Color> PreviewHighlightColor { get; private set; }
        public ConfigEntry<PreviewLightingMode> PreviewLighting { get; private set; }
        public ConfigEntry<bool> UnlockAll { get; private set; }
        public ConfigEntry<bool> EnablePresetEditor { get; private set; }
        public ConfigEntry<bool> ShowEditorTooltips { get; private set; }
        public ConfigEntry<KeyboardShortcut> CaptureScreenshotKey { get; private set; }
        public ConfigEntry<bool> EnableKillstreakReactivity { get; private set; }
        public ConfigEntry<int> KillsForMaxReactivity { get; private set; }
        public ConfigEntry<float> MaxReactiveLevel { get; private set; }
        public ConfigEntry<bool> EnableBotCamos { get; private set; }
        public ConfigEntry<bool> PersistLootedBotCamos { get; private set; }
        public ConfigEntry<int> ChanceScav { get; private set; }
        public ConfigEntry<int> ChancePmcTier1 { get; private set; }
        public ConfigEntry<int> ChancePmcTier2 { get; private set; }
        public ConfigEntry<int> ChancePmcTier3 { get; private set; }
        public ConfigEntry<int> ChancePmcTier4 { get; private set; }
        public ConfigEntry<int> ChancePmcTier5 { get; private set; }
        public ConfigEntry<int> ChancePmcTier6 { get; private set; }
        public ConfigEntry<int> ChancePmcTier7 { get; private set; }
        public ConfigEntry<int> ChancePmcTier8 { get; private set; }
        public ConfigEntry<int> ChanceRaider { get; private set; }
        public ConfigEntry<int> ChanceGuard { get; private set; }
        public ConfigEntry<int> ChanceBoss { get; private set; }

        private CamoPreviewUI _previewUi;
        private Texture2D _iconTexture;
        private MasteryCamoBehaviour _behaviour;
        private bool _captureInProgress;
        private bool _syncingHiddenCamos;

        internal ManualLogSource Logger => Log;

        internal void LogInfo(string message) => Logger.LogInfo(message);
        internal void LogWarning(string message) => Logger.LogWarning(message);

        public override void Load()
        {
            Instance = this;
            PluginDir = Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? Path.Combine(BepInEx.Paths.PluginPath, "MasteryCamo");

            Language = Config.Bind(
                "General",
                "Language",
                UiLanguageMode.Auto,
                "UI language for the MasteryCamo window (Auto follows Escape from Tarkov's language and falls back to English).");
            UiLocale.SetLanguageProvider(() => Language.Value);

            AllowWinterSnowOnWeapons = Config.Bind(
                "General",
                "AllowWinterSnowOnWeapons",
                false,
                "Allow winter snow cover to accumulate on top surfaces of painted weapons in raid (false = match stock EFT weapons with no snow, true = enable snow effect on painted weapons).");

            HideAnimeCamos = Config.Bind(
                "CamoFilter",
                "HideAnimeCamos",
                false,
                "Preset toggle: hide anime-themed camos (adds/removes cat_girl_smile in HiddenCamos).");

            HiddenCamos = Config.Bind(
                "CamoFilter",
                "HiddenCamos",
                string.Empty,
                "Comma-separated list of camo preset IDs to hide from the camo UI, Challenges tab, and bot spawns (e.g. cat_girl_smile, mw4_bubblegum_ops).");

            PreviewHighlightColor = Config.Bind(
                "Preview",
                "HighlightColor",
                new Color(1.0f, 0.72f, 0.14f, 1.0f),
                "Highlight color for hovered weapon modules in the Parts tab (mesh tint and 3D boundary outline).");

            PreviewLighting = Config.Bind(
                "Preview",
                "LightingMode",
                PreviewLightingMode.Studio,
                "Lighting preset used inside the MasteryCamo weapon preview (Stock, Studio).");

            UnlockAll = Config.Bind(
                "Progression",
                "UnlockAll",
                false,
                "Unlock all camo presets and preset stickers (ignores quests, achievements, and kill requirements).");

            EnablePresetEditor = Config.Bind(
                "Debug",
                "EnablePresetEditor",
                false,
                "Show live Camo Preset Editor tab in the MASTERY CAMO window for tweaking colors, gloss, metallic, textures, and mastery effects.");

            ShowEditorTooltips = Config.Bind(
                "Debug",
                "ShowEditorTooltips",
                false,
                "Show detailed parameter tooltips when hovering over controls in the live Camo Preset Editor tab.");

            CaptureScreenshotKey = Config.Bind(
                "Debug",
                "CaptureScreenshotKey",
                new KeyboardShortcut(KeyCode.F10),
                "Hotkey to save a lossless PNG capture into plugins/MasteryCamo/captures/ (active when EnablePresetEditor is enabled).");

            EnableKillstreakReactivity = Config.Bind(
                "Reactivity",
                "EnableKillstreakReactivity",
                true,
                "Scale mastery camo glow and sparkle dynamically with raid killstreaks.");

            KillsForMaxReactivity = Config.Bind(
                "Reactivity",
                "KillsForMaxReactivity",
                12,
                new ConfigDescription("Number of raid kills needed to reach maximum reactivity.", new AcceptableValueRange<int>(1, 20)));

            MaxReactiveLevel = Config.Bind(
                "Reactivity",
                "MaxReactiveLevel",
                2.0f,
                new ConfigDescription("Maximum _ReactiveLevel multiplier driven by raid kills.", new AcceptableValueRange<float>(0.5f, 2.5f)));

            EnableBotCamos = Config.Bind(
                "BotCamos",
                "EnableBotCamos",
                true,
                "Assign random tiered camos from BepInEx/config/MasteryCamo/bot_tiers.json to spawned AI weapons.");

            PersistLootedBotCamos = Config.Bind(
                "BotCamos",
                "PersistLootedBotCamos",
                true,
                "Save camos on looted bot weapons permanently when extracting alive.");

            var pctRange = new AcceptableValueRange<int>(0, 100);
            ChanceScav = Config.Bind("BotCamos", "ChanceScav", 5, new ConfigDescription("Tier 0 (Scav) weapon camo spawn chance (%).", pctRange));
            ChancePmcTier1 = Config.Bind("BotCamos", "ChancePmcTier1", 12, new ConfigDescription("Tier 1 (PMC lvl 1-14) weapon camo spawn chance (%).", pctRange));
            ChancePmcTier2 = Config.Bind("BotCamos", "ChancePmcTier2", 12, new ConfigDescription("Tier 2 (PMC lvl 15-24) weapon camo spawn chance (%).", pctRange));
            ChancePmcTier3 = Config.Bind("BotCamos", "ChancePmcTier3", 12, new ConfigDescription("Tier 3 (PMC lvl 25-34) weapon camo spawn chance (%).", pctRange));
            ChancePmcTier4 = Config.Bind("BotCamos", "ChancePmcTier4", 12, new ConfigDescription("Tier 4 (PMC lvl 35-44) weapon camo spawn chance (%).", pctRange));
            ChancePmcTier5 = Config.Bind("BotCamos", "ChancePmcTier5", 12, new ConfigDescription("Tier 5 (PMC lvl 45-54) weapon camo spawn chance (%).", pctRange));
            ChancePmcTier6 = Config.Bind("BotCamos", "ChancePmcTier6", 12, new ConfigDescription("Tier 6 (PMC lvl 55-64) weapon camo spawn chance (%).", pctRange));
            ChancePmcTier7 = Config.Bind("BotCamos", "ChancePmcTier7", 12, new ConfigDescription("Tier 7 (PMC lvl 65-74) weapon camo spawn chance (%).", pctRange));
            ChancePmcTier8 = Config.Bind("BotCamos", "ChancePmcTier8", 12, new ConfigDescription("Tier 8 (PMC lvl 75+) weapon camo spawn chance (%).", pctRange));
            ChanceRaider = Config.Bind("BotCamos", "ChanceRaider", 25, new ConfigDescription("Tier R (Raider/Rogue/Cultist) weapon camo spawn chance (%).", pctRange));
            ChanceGuard = Config.Bind("BotCamos", "ChanceGuard", 25, new ConfigDescription("Tier G (Boss Guard) weapon camo spawn chance (%).", pctRange));
            ChanceBoss = Config.Bind("BotCamos", "ChanceBoss", 75, new ConfigDescription("Tier B (Boss) weapon camo spawn chance (%).", pctRange));

            Store = new CamoStore(PluginDir, Logger);
            Store.Load();
            Store.SyncFromServer(force: true);

            TemplateLayers = new TemplateLayerStore(Logger);
            TemplateLayers.Load();

            Favorites = new FavoriteCamoStore(Logger);
            Favorites.Load();

            Catalog = new CamoCatalog(PluginDir, Logger);
            Catalog.Reload();

            if (HideAnimeCamos.Value)
                SyncPresetToggleToHiddenList(true, AnimeCamoIds);
            else
                SyncHiddenListToPresetToggles();

            HideAnimeCamos.SettingChanged += (_, __) =>
            {
                if (_syncingHiddenCamos)
                    return;
                SyncPresetToggleToHiddenList(HideAnimeCamos.Value, AnimeCamoIds);
            };
            HiddenCamos.SettingChanged += (_, __) =>
            {
                if (_syncingHiddenCamos)
                    return;
                SyncHiddenListToPresetToggles();
            };

            Stickers = new StickerCatalog(PluginDir, Logger);
            Stickers.Reload();

            Session = new PreviewSession();
            ShaderProvider = new CamoShaderProvider(PluginDir, Logger);
            ShaderProvider.Load();

            Materials = new CamoMaterialManager(PluginDir, Store, TemplateLayers, Catalog, Stickers, Session, ShaderProvider, Logger);
            AllowWinterSnowOnWeapons.SettingChanged += (_, __) => Materials?.RefreshWinterSnowState();
            ProgressionStore = new ProgressionStore(Logger);
            ProgressionStore.LoadConfig();
            ProgressionStore.LoadProfileCache();
            ProgressionStore.SyncFromServer(force: true);
            Progression = new ProgressionEvaluator(() => !UnlockAll.Value, ProgressionStore);
            Killstreaks = new KillstreakTracker(
                Materials,
                () => EnableKillstreakReactivity.Value,
                () => KillsForMaxReactivity.Value,
                () => MaxReactiveLevel.Value,
                Logger);

            BotCamos = new BotCamoDistributor(
                Catalog,
                Store,
                () => EnableBotCamos.Value,
                () => PersistLootedBotCamos.Value,
                GetBotTierChance,
                Logger);
            BotCamos.Load();

            _previewUi = new CamoPreviewUI(
                PluginDir,
                Catalog,
                Stickers,
                Store,
                TemplateLayers,
                Favorites,
                Session,
                Materials,
                ShaderProvider,
                Progression,
                () => EnablePresetEditor.Value,
                () => ShowEditorTooltips.Value,
                Logger);
            CreateContextMenuIcon();

            PatchHooks.EnableAll();
            _behaviour = AddComponent<MasteryCamoBehaviour>();
            Logger.LogInfo($"{PluginName} {PluginVersion} initialized ({Catalog.Presets.Count} presets, {Stickers.Stickers.Count} stickers).");
        }

        internal void OnUpdate()
        {
            Materials?.TickRaidLighting(Time.deltaTime);
            TasksChallengesManager.TickPendingThumbnails();
            if (Session != null && Session.IsOpen)
                Session.RenderHoverHighlight();

            if (EnablePresetEditor != null && EnablePresetEditor.Value &&
                CaptureScreenshotKey != null && CaptureScreenshotKey.Value.IsDown())
            {
                string tag = (Session != null && Session.IsOpen) ? "editor" : "game";
                RequestCapture(tag, burstCount: 1);
            }
        }

        public string RequestCapture(string tag = "shot", int burstCount = 1, float intervalSec = 1.5f)
        {
            if (_captureInProgress)
                return UiLocale.T("Capture already in progress...", "Снимок уже выполняется...");

            if (_behaviour == null)
                return UiLocale.T("Capture unavailable (behaviour missing).", "Снимок недоступен.");

            int count = Mathf.Clamp(burstCount, 1, 5);
            _behaviour.StartCoroutine(CaptureRoutine(string.IsNullOrWhiteSpace(tag) ? "shot" : tag, count, Mathf.Max(0.25f, intervalSec)).WrapToIl2Cpp());
            return count > 1
                ? UiLocale.F("Capturing {0} frames to captures\\...", "Снимаю серию из {0} кадров в captures\\...", count)
                : UiLocale.T("Saved screenshot to captures\\", "Снимок сохранён в captures\\");
        }

        private IEnumerator CaptureRoutine(string tag, int burstCount, float intervalSec)
        {
            _captureInProgress = true;
            try
            {
                string dir = Path.Combine(PluginDir, "captures");
                Directory.CreateDirectory(dir);
                string stamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");

                for (int i = 0; i < burstCount; i++)
                {
                    if (i > 0)
                        yield return new WaitForSecondsRealtime(intervalSec);

                    yield return new WaitForEndOfFrame();

                    int w = Screen.width;
                    int h = Screen.height;
                    if (w <= 0 || h <= 0)
                        continue;

                    var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                    try
                    {
                        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                        tex.Apply(false, false);
                        byte[] png = Il2CppCast.EncodePngBytes(tex);
                        string suffix = burstCount > 1 ? $"_{i + 1}" : string.Empty;
                        string filePath = Path.Combine(dir, $"cap_{stamp}_{tag}{suffix}.png");
                        File.WriteAllBytes(filePath, png);
                        Logger.LogInfo($"Saved capture: {filePath}");
                    }
                    finally
                    {
                        UnityEngine.Object.Destroy(tex);
                    }
                }
            }
            finally
            {
                _captureInProgress = false;
            }
        }

        internal void OnGui()
        {
            if (Session != null && Session.IsOpen)
                _previewUi?.Draw();
        }

        private static System.Collections.Generic.List<string> ParseHiddenCamoList(string raw)
        {
            var result = new System.Collections.Generic.List<string>();
            if (string.IsNullOrWhiteSpace(raw))
                return result;

            var seen = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] parts = raw.Split(new[] { ',', ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string id = parts[i].Trim();
                if (id.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                    id = id.Substring(0, id.Length - 5).Trim();
                if (!string.IsNullOrEmpty(id) && seen.Add(id))
                    result.Add(id);
            }
            return result;
        }

        private void SyncPresetToggleToHiddenList(bool enabled, string[] presetIds)
        {
            if (HiddenCamos == null || presetIds == null)
                return;

            var ids = ParseHiddenCamoList(HiddenCamos.Value);
            bool changed = false;
            if (enabled)
            {
                var set = new System.Collections.Generic.HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < presetIds.Length; i++)
                {
                    if (set.Add(presetIds[i]))
                    {
                        ids.Add(presetIds[i]);
                        changed = true;
                    }
                }
            }
            else
            {
                var remove = new System.Collections.Generic.HashSet<string>(presetIds, StringComparer.OrdinalIgnoreCase);
                int removed = ids.RemoveAll(id => remove.Contains(id));
                changed = removed > 0;
            }

            if (changed)
            {
                _syncingHiddenCamos = true;
                try
                {
                    HiddenCamos.Value = string.Join(", ", ids);
                }
                finally
                {
                    _syncingHiddenCamos = false;
                }
            }

            ApplyHiddenCamosToCatalog(ids);
        }

        private void SyncHiddenListToPresetToggles()
        {
            var ids = ParseHiddenCamoList(HiddenCamos?.Value);
            var set = new System.Collections.Generic.HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);

            bool allAnimeHidden = true;
            for (int i = 0; i < AnimeCamoIds.Length; i++)
            {
                if (!set.Contains(AnimeCamoIds[i]))
                {
                    allAnimeHidden = false;
                    break;
                }
            }

            if (HideAnimeCamos != null && HideAnimeCamos.Value != allAnimeHidden)
            {
                _syncingHiddenCamos = true;
                try
                {
                    HideAnimeCamos.Value = allAnimeHidden;
                }
                finally
                {
                    _syncingHiddenCamos = false;
                }
            }

            ApplyHiddenCamosToCatalog(ids);
        }

        private void ApplyHiddenCamosToCatalog(System.Collections.Generic.List<string> ids)
        {
            Catalog?.SetHiddenPresets(ids);
            TasksChallengesManager.RefreshVisibleViews();
        }

        private int GetBotTierChance(BotCamoTier tier)
        {
            switch (tier)
            {
                case BotCamoTier.Scav: return ChanceScav.Value;
                case BotCamoTier.PmcT1: return ChancePmcTier1.Value;
                case BotCamoTier.PmcT2: return ChancePmcTier2.Value;
                case BotCamoTier.PmcT3: return ChancePmcTier3.Value;
                case BotCamoTier.PmcT4: return ChancePmcTier4.Value;
                case BotCamoTier.PmcT5: return ChancePmcTier5.Value;
                case BotCamoTier.PmcT6: return ChancePmcTier6.Value;
                case BotCamoTier.PmcT7: return ChancePmcTier7.Value;
                case BotCamoTier.PmcT8: return ChancePmcTier8.Value;
                case BotCamoTier.Raider: return ChanceRaider.Value;
                case BotCamoTier.Guard: return ChanceGuard.Value;
                case BotCamoTier.Boss: return ChanceBoss.Value;
                default: return 0;
            }
        }

        internal void OnBehaviourDestroy()
        {
            Session?.Close();
            TasksChallengesManager.Dispose();
            _previewUi?.Dispose();
            Materials?.Dispose();
            ShaderProvider?.Dispose();
            Stickers?.Dispose();
            Catalog?.Dispose();
            if (ContextMenuIcon != null)
                UnityEngine.Object.Destroy(ContextMenuIcon);
            if (_iconTexture != null)
                UnityEngine.Object.Destroy(_iconTexture);
            _behaviour = null;
            Instance = null;
        }

        private void CreateContextMenuIcon()
        {
            const int size = 16;
            _iconTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            var clear = new Color(0f, 0f, 0f, 0f);
            var outer = new Color(0.75f, 0.35f, 0.98f, 1f);
            var inner = new Color(0.20f, 0.88f, 1.0f, 1f);
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Mathf.Abs(x - center) + Mathf.Abs(y - center);
                    Color px = dist <= 3.0f ? inner : (dist <= 6.5f ? outer : clear);
                    _iconTexture.SetPixel(x, y, px);
                }
            }

            _iconTexture.Apply(false, true);
            ContextMenuIcon = Sprite.Create(_iconTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            if (ContextMenuIcon != null)
                ContextMenuIcon.hideFlags = HideFlags.HideAndDontSave;
        }
    }
}
