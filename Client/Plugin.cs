using System.IO;
using BepInEx;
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
        public CamoCatalog Catalog { get; private set; }
        public StickerCatalog Stickers { get; private set; }
        public PreviewSession Session { get; private set; }
        public CamoShaderProvider ShaderProvider { get; private set; }
        public CamoMaterialManager Materials { get; private set; }
        public Sprite ContextMenuIcon { get; private set; }

        private CamoPreviewUI _previewUi;
        private Texture2D _iconTexture;

        internal void LogWarning(string message) => Logger.LogWarning(message);

        private void Awake()
        {
            Instance = this;
            PluginDir = Path.GetDirectoryName(Info.Location) ?? Directory.GetCurrentDirectory();

            Store = new CamoStore(PluginDir, Logger);
            Store.Load();

            Catalog = new CamoCatalog(PluginDir, Logger);
            Catalog.Reload();

            Stickers = new StickerCatalog(PluginDir, Logger);
            Stickers.Reload();

            Session = new PreviewSession();
            ShaderProvider = new CamoShaderProvider(PluginDir, Logger);
            ShaderProvider.Load();

            Materials = new CamoMaterialManager(PluginDir, Store, Catalog, Stickers, Session, ShaderProvider, Logger);
            _previewUi = new CamoPreviewUI(PluginDir, Catalog, Stickers, Store, Session, Materials, ShaderProvider, Logger);
            CreateContextMenuIcon();

            PatchHooks.EnableAll();
            Logger.LogInfo($"{PluginName} {PluginVersion} initialized ({Catalog.Presets.Count} presets, {Stickers.Stickers.Count} stickers).");
        }

        private void OnGUI()
        {
            if (Session != null && Session.IsOpen)
                _previewUi?.Draw();
        }

        private void OnDestroy()
        {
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
