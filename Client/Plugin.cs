using System.IO;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace MasteryCamo.Client
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.masterycamo.client";
        public const string PluginName = "MasteryCamo";
        public const string PluginVersion = "0.1.0";

        public static Plugin Instance { get; private set; }

        public string PluginDir { get; private set; }
        public CamoStore Store { get; private set; }
        public TemplateLayerStore TemplateLayers { get; private set; }
        public CamoCatalog Catalog { get; private set; }
        public StickerCatalog Stickers { get; private set; }
        public PreviewSession Session { get; private set; }
        public CamoShaderProvider ShaderProvider { get; private set; }
        public CamoMaterialManager Materials { get; private set; }
        public ProgressionEvaluator Progression { get; private set; }
        public KillstreakTracker Killstreaks { get; private set; }
        public Sprite ContextMenuIcon { get; private set; }

        public ConfigEntry<UiLanguageMode> Language { get; private set; }
        public ConfigEntry<float> PreviewStudioLight { get; private set; }
        public ConfigEntry<Color> PreviewHighlightColor { get; private set; }
        public ConfigEntry<bool> UnlockAll { get; private set; }
        public ConfigEntry<bool> EnablePresetEditor { get; private set; }
        public ConfigEntry<bool> ShowEditorTooltips { get; private set; }
        public ConfigEntry<bool> EnableKillstreakReactivity { get; private set; }
        public ConfigEntry<int> KillsForMaxReactivity { get; private set; }
        public ConfigEntry<float> MaxReactiveLevel { get; private set; }

        private CamoPreviewUI _previewUi;
        private Texture2D _iconTexture;

        internal void LogInfo(string message) => Logger.LogInfo(message);
        internal void LogWarning(string message) => Logger.LogWarning(message);

        private void Awake()
        {
            Instance = this;
            PluginDir = Path.GetDirectoryName(Info.Location) ?? Directory.GetCurrentDirectory();

            Language = Config.Bind(
                "General",
                "Language",
                UiLanguageMode.Auto,
                "UI language for the MasteryCamo window (Auto follows Escape from Tarkov's language and falls back to English).");
            UiLocale.SetLanguageProvider(() => Language.Value);

            PreviewStudioLight = Config.Bind(
                "Preview",
                "StudioLight",
                1.0f,
                new ConfigDescription(
                    "Studio lighting intensity in the MASTERY CAMO 3D preview window (0 = stock dark EFT room, 1 = balanced daylight spotlights, 2.5 = bright inspection light).",
                    new AcceptableValueRange<float>(0.0f, 2.5f)));
            PreviewStudioLight.SettingChanged += (_, __) => Session?.SetStudioLightIntensity(PreviewStudioLight.Value);

            PreviewHighlightColor = Config.Bind(
                "Preview",
                "HighlightColor",
                new Color(1.0f, 0.72f, 0.14f, 1.0f),
                "Highlight color for hovered weapon modules in the Parts tab (mesh tint and 3D boundary outline).");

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

            EnableKillstreakReactivity = Config.Bind(
                "Reactivity",
                "EnableKillstreakReactivity",
                true,
                "Scale mastery camo glow and sparkle dynamically with raid killstreaks.");

            KillsForMaxReactivity = Config.Bind(
                "Reactivity",
                "KillsForMaxReactivity",
                6,
                new ConfigDescription("Number of raid kills needed to reach maximum reactivity.", new AcceptableValueRange<int>(1, 20)));

            MaxReactiveLevel = Config.Bind(
                "Reactivity",
                "MaxReactiveLevel",
                2.0f,
                new ConfigDescription("Maximum _ReactiveLevel multiplier driven by raid kills.", new AcceptableValueRange<float>(0.5f, 2.5f)));

            Store = new CamoStore(PluginDir, Logger);
            Store.Load();
            Store.SyncFromServer(force: true);

            TemplateLayers = new TemplateLayerStore(Logger);
            TemplateLayers.Load();

            Catalog = new CamoCatalog(PluginDir, Logger);
            Catalog.Reload();

            Stickers = new StickerCatalog(PluginDir, Logger);
            Stickers.Reload();

            Session = new PreviewSession();
            ShaderProvider = new CamoShaderProvider(PluginDir, Logger);
            ShaderProvider.Load();

            Materials = new CamoMaterialManager(PluginDir, Store, TemplateLayers, Catalog, Stickers, Session, ShaderProvider, Logger);
            Progression = new ProgressionEvaluator(() => !UnlockAll.Value);
            Killstreaks = new KillstreakTracker(
                Materials,
                () => EnableKillstreakReactivity.Value,
                () => KillsForMaxReactivity.Value,
                () => MaxReactiveLevel.Value,
                Logger);

            _previewUi = new CamoPreviewUI(
                PluginDir,
                Catalog,
                Stickers,
                Store,
                TemplateLayers,
                Session,
                Materials,
                ShaderProvider,
                Progression,
                () => EnablePresetEditor.Value,
                () => ShowEditorTooltips.Value,
                Logger);
            CreateContextMenuIcon();

            PatchHooks.EnableAll();
            Logger.LogInfo($"{PluginName} {PluginVersion} initialized ({Catalog.Presets.Count} presets, {Stickers.Stickers.Count} stickers).");
        }

        private void Update()
        {
            if (Session != null && Session.IsOpen)
                Session.RenderHoverHighlight();
        }

        private void OnGUI()
        {
            if (Session != null && Session.IsOpen)
                _previewUi?.Draw();
        }

        private void OnDestroy()
        {
            Session?.Close();
            _previewUi?.Dispose();
            Materials?.Dispose();
            ShaderProvider?.Dispose();
            Stickers?.Dispose();
            Catalog?.Dispose();
            if (ContextMenuIcon != null)
                Destroy(ContextMenuIcon);
            if (_iconTexture != null)
                Destroy(_iconTexture);
            Instance = null;
        }

        private void CreateContextMenuIcon()
        {
            const int size = 16;
            _iconTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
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
        }
    }
}
