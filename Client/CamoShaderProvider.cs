using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using SPTushonka.Reflection.Il2Cpp;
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

        private readonly string _pluginDir;
        private readonly string _bundlePath;
        private readonly ManualLogSource _logger;
        private readonly Dictionary<string, AssetBundle> _extraBundles = new Dictionary<string, AssetBundle>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Shader> _extraShaders = new Dictionary<string, Shader>(StringComparer.OrdinalIgnoreCase);
        private AssetBundle _bundle;

        public Shader UberShader { get; private set; }
        public Texture2D NebulaNoiseTex { get; private set; }
        public Texture2D VeinVoronoiTex { get; private set; }
        public bool IsAvailable => UberShader != null && UberShader.isSupported;

        public CamoShaderProvider(string pluginDir, ManualLogSource logger)
        {
            _pluginDir = pluginDir;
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
                _bundle = AssetBundle.LoadFromMemory((Il2CppStructArray<byte>)File.ReadAllBytes(_bundlePath));
                if (_bundle == null)
                {
                    _logger.LogWarning($"AssetBundle.LoadFromMemory returned null for '{_bundlePath}'.");
                    return;
                }

                UberShader = FindShaderInBundle(_bundle, ShaderAssetPath, ShaderName);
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

        public Shader ResolveShader(CamoPreset preset)
        {
            CustomShaderConfig cfg = preset?.CustomShader;
            if (cfg == null || string.IsNullOrWhiteSpace(cfg.ShaderName))
            {
                int mode = preset?.Mastery != null ? preset.Mastery.Mode : 0;
                if (mode == 3)
                    return ResolveCoreShader("MasteryCamo/AnisotropicMetal", preset?.Id) ?? UberShader;
                if (mode == 5)
                    return ResolveCoreShader("MasteryCamo/HarmonicBreach", preset?.Id) ?? UberShader;
                if (mode == 7)
                    return ResolveCoreShader("MasteryCamo/PlatinumRelief", preset?.Id) ?? UberShader;
                if (mode == 8)
                    return ResolveCoreShader("MasteryCamo/DarkMatterCustom", preset?.Id) ?? UberShader;
                return UberShader;
            }

            string targetName = cfg.ShaderName.Trim();
            if (string.IsNullOrWhiteSpace(cfg.BundlePath))
                return ResolveCoreShader(targetName, preset?.Id) ?? UberShader;

            string fullBundlePath = ResolveBundlePath(cfg.BundlePath, preset.BaseDir);
            if (string.IsNullOrEmpty(fullBundlePath) || !File.Exists(fullBundlePath))
            {
                _logger.LogWarning($"Custom shader bundle '{cfg.BundlePath}' not found for preset '{preset.Id}'. Falling back to UberShader.");
                return UberShader;
            }

            string cacheKey = fullBundlePath + "|" + targetName;
            if (_extraShaders.TryGetValue(cacheKey, out Shader cachedExtra))
                return cachedExtra ?? UberShader;

            AssetBundle targetBundle = GetOrLoadExtraBundle(fullBundlePath);
            if (targetBundle == null)
            {
                _extraShaders[cacheKey] = null;
                return UberShader;
            }

            Shader found = FindShaderInBundle(targetBundle, null, targetName);
            if (found != null && found.isSupported)
            {
                _extraShaders[cacheKey] = found;
                _logger.LogInfo($"Loaded custom shader '{found.name}' from '{fullBundlePath}' for preset '{preset.Id}'.");
                return found;
            }

            _extraShaders[cacheKey] = null;
            _logger.LogWarning($"Custom shader '{targetName}' not found/supported in '{fullBundlePath}' for preset '{preset.Id}'. Falling back to UberShader.");
            return UberShader;
        }

        private Shader ResolveCoreShader(string targetName, string presetId)
        {
            string coreKey = "core|" + targetName;
            if (_extraShaders.TryGetValue(coreKey, out Shader cachedCore))
                return cachedCore;

            Shader coreShader = FindShaderInBundle(_bundle, null, targetName);
            if (coreShader != null && coreShader.isSupported)
            {
                _extraShaders[coreKey] = coreShader;
                return coreShader;
            }

            _extraShaders[coreKey] = null;
            _logger.LogWarning($"Shader '{targetName}' not found/supported in core bundle for preset '{presetId}'. Falling back to UberShader.");
            return null;
        }

        public void Dispose()
        {
            UberShader = null;
            NebulaNoiseTex = null;
            VeinVoronoiTex = null;
            _extraShaders.Clear();

            foreach (AssetBundle extra in _extraBundles.Values)
            {
                if (extra != null)
                    extra.Unload(true);
            }
            _extraBundles.Clear();

            if (_bundle != null)
            {
                _bundle.Unload(true);
                _bundle = null;
            }
        }

        private string ResolveBundlePath(string rawPath, string baseDir)
        {
            string clean = rawPath.Trim();
            if (Path.IsPathRooted(clean))
                return Path.GetFullPath(clean);

            if (!string.IsNullOrWhiteSpace(baseDir))
            {
                string addonCandidate = Path.GetFullPath(Path.Combine(baseDir, clean));
                if (File.Exists(addonCandidate))
                    return addonCandidate;
            }

            return Path.GetFullPath(Path.Combine(_pluginDir, clean));
        }

        private AssetBundle GetOrLoadExtraBundle(string fullPath)
        {
            if (_extraBundles.TryGetValue(fullPath, out AssetBundle existing))
                return existing;

            try
            {
                AssetBundle loaded = AssetBundle.LoadFromMemory((Il2CppStructArray<byte>)File.ReadAllBytes(fullPath));
                _extraBundles[fullPath] = loaded;
                if (loaded == null)
                    _logger.LogWarning($"AssetBundle.LoadFromMemory returned null for custom bundle '{fullPath}'.");
                return loaded;
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to load custom shader bundle '{fullPath}': {ex.Message}");
                _extraBundles[fullPath] = null;
                return null;
            }
        }

        private static Shader FindShaderInBundle(AssetBundle bundle, string preferredAssetPath, string shaderName)
        {
            if (bundle == null)
                return null;

            Il2CppSystem.Type shaderType = Il2CppType.Of<Shader>();
            if (!string.IsNullOrEmpty(preferredAssetPath))
            {
                Shader direct = Il2CppCast.TryAs<Shader>(bundle.LoadAsset(preferredAssetPath, shaderType));
                if (direct != null)
                    return Il2CppAssets.KeepLoaded(direct);
            }

            Shader byName = Il2CppCast.TryAs<Shader>(bundle.LoadAsset(shaderName, shaderType));
            if (byName != null)
                return Il2CppAssets.KeepLoaded(byName);

            Il2CppReferenceArray<UnityEngine.Object> all = bundle.LoadAllAssets(shaderType);
            if (all == null)
                return null;

            for (int i = 0; i < all.Length; i++)
            {
                Shader candidate = Il2CppCast.TryAs<Shader>(all[i]);
                if (candidate != null && string.Equals(candidate.name, shaderName, StringComparison.Ordinal))
                    return Il2CppAssets.KeepLoaded(candidate);
            }

            for (int i = 0; i < all.Length; i++)
            {
                Shader candidate = Il2CppCast.TryAs<Shader>(all[i]);
                if (candidate != null && candidate.name.IndexOf(shaderName, StringComparison.OrdinalIgnoreCase) >= 0)
                    return Il2CppAssets.KeepLoaded(candidate);
            }

            return null;
        }

        private Texture2D LoadTextureFallback(string assetPath, string nameToken)
        {
            if (_bundle == null)
                return null;

            Il2CppSystem.Type texType = Il2CppType.Of<Texture2D>();
            Texture2D tex = Il2CppCast.TryAs<Texture2D>(_bundle.LoadAsset(assetPath, texType));
            if (tex != null)
                return Il2CppAssets.KeepLoaded(tex);

            Il2CppReferenceArray<UnityEngine.Object> all = _bundle.LoadAllAssets(texType);
            if (all == null)
                return null;

            for (int i = 0; i < all.Length; i++)
            {
                Texture2D candidate = Il2CppCast.TryAs<Texture2D>(all[i]);
                if (candidate != null && candidate.name.IndexOf(nameToken, StringComparison.OrdinalIgnoreCase) >= 0)
                    return Il2CppAssets.KeepLoaded(candidate);
            }

            return null;
        }
    }
}
