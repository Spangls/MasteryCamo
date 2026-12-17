using System;
using System.IO;
using BepInEx.Logging;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class CamoShaderProvider : IDisposable
    {
        private const string BundleRelativePath = @"bundles\masterycamo_shaders.bundle";
        private const string ShaderAssetPath = "Assets/MasteryCamo/Shaders/MasteryUberCamo.shader";
        private const string ShaderName = "MasteryCamo/UberWeaponCamo";
        private const string NebulaAssetPath = "Assets/MasteryCamo/Textures/mc_nebula_noise.png";
        private const string VeinAssetPath = "Assets/MasteryCamo/Textures/mc_veins_voronoi.png";

        private readonly string _bundlePath;
        private readonly ManualLogSource _logger;
        private AssetBundle _bundle;

        public Shader UberShader { get; private set; }
        public Texture2D NebulaNoiseTex { get; private set; }
        public Texture2D VeinVoronoiTex { get; private set; }
        public bool IsAvailable => UberShader != null && UberShader.isSupported;

        public CamoShaderProvider(string pluginDir, ManualLogSource logger)
        {
            _bundlePath = Path.Combine(pluginDir, BundleRelativePath);
            _logger = logger;
        }

        public void Load()
        {
            Dispose();

            if (!File.Exists(_bundlePath))
            {
                _logger.LogWarning($"Shader bundle not found at '{_bundlePath}'. Running in fallback material mode.");
                return;
            }

            try
            {
                // Load into memory so the .bundle file is not held open on disk while EFT runs (enables live reload).
                _bundle = AssetBundle.LoadFromMemory(File.ReadAllBytes(_bundlePath));
                if (_bundle == null)
                {
                    _logger.LogWarning($"AssetBundle.LoadFromMemory returned null for '{_bundlePath}'.");
                    return;
                }

                UberShader = _bundle.LoadAsset<Shader>(ShaderAssetPath);
                if (UberShader == null)
                {
                    foreach (Shader candidate in _bundle.LoadAllAssets<Shader>())
                    {
                        if (candidate != null && string.Equals(candidate.name, ShaderName, StringComparison.Ordinal))
                        {
                            UberShader = candidate;
                            break;
                        }
                    }
                }

                NebulaNoiseTex = LoadTextureFallback(NebulaAssetPath, "mc_nebula_noise");
                VeinVoronoiTex = LoadTextureFallback(VeinAssetPath, "mc_veins_voronoi");

                if (IsAvailable)
                {
                    _logger.LogInfo($"Loaded shader '{UberShader.name}' from '{_bundlePath}'.");
                }
                else
                {
                    string reason = UberShader == null ? "shader asset missing" : "shader unsupported on current GPU";
                    _logger.LogWarning($"MasteryCamo shader unavailable ({reason}). Falling back to native material tint.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to load shader bundle '{_bundlePath}': {ex.Message}");
                Dispose();
            }
        }

        public void Dispose()
        {
            UberShader = null;
            NebulaNoiseTex = null;
            VeinVoronoiTex = null;

            if (_bundle != null)
            {
                _bundle.Unload(true);
                _bundle = null;
            }
        }

        private Texture2D LoadTextureFallback(string assetPath, string nameToken)
        {
            if (_bundle == null)
                return null;

            Texture2D tex = _bundle.LoadAsset<Texture2D>(assetPath);
            if (tex != null)
                return tex;

            foreach (Texture2D candidate in _bundle.LoadAllAssets<Texture2D>())
            {
                if (candidate != null && candidate.name.IndexOf(nameToken, StringComparison.OrdinalIgnoreCase) >= 0)
                    return candidate;
            }

            return null;
        }
    }
}
