using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using EFT;
using EFT.AssetsManager;
using EFT.InventoryLogic;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class CamoMaterialManager : IDisposable
    {
        private sealed class RendererBackup
        {
            public Renderer Renderer;
            public Material[] OriginalSharedMaterials;
            public List<Material> OwnedInstances;
            public int PoolObjectId;
        }

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int SpecColorId = Shader.PropertyToID("_SpecColor");
        private static readonly int GlossnessId = Shader.PropertyToID("_Glossness");
        private static readonly int SpecularnessId = Shader.PropertyToID("_Specularness");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private readonly string _pluginDir;
        private readonly CamoStore _store;
        private readonly CamoCatalog _catalog;
        private readonly PreviewSession _session;
        private readonly ManualLogSource _logger;

        private readonly Dictionary<string, string> _clonedToOriginalId = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<int, RendererBackup> _patchedRenderers = new Dictionary<int, RendererBackup>();
        private readonly Dictionary<int, List<int>> _renderersByPoolId = new Dictionary<int, List<int>>();
        private readonly Dictionary<int, string> _weaponRootByPoolId = new Dictionary<int, string>();
        private readonly Dictionary<string, Texture2D> _layerTextures = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private Texture2D _whiteFallbackTex;

        public CamoMaterialManager(string pluginDir, CamoStore store, CamoCatalog catalog, PreviewSession session, ManualLogSource logger)
        {
            _pluginDir = pluginDir;
            _store = store;
            _catalog = catalog;
            _session = session;
            _logger = logger;
        }

        public void RegisterClonedItem(string clonedId, string originalId)
        {
            if (string.IsNullOrEmpty(clonedId) || string.IsNullOrEmpty(originalId) || clonedId == originalId)
                return;

            if (_clonedToOriginalId.Count > 2048)
                _clonedToOriginalId.Clear();

            _clonedToOriginalId[clonedId] = originalId;
        }

        public string ResolveOriginalWeaponId(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return string.Empty;

            string current = itemId;
            for (int hop = 0; hop < 8; hop++)
            {
                if (!_clonedToOriginalId.TryGetValue(current, out string parent) || string.IsNullOrEmpty(parent) || parent == current)
                    break;
                current = parent;
            }
            return current;
        }

        public bool IsPatchedRenderer(Renderer renderer)
        {
            return renderer != null && _patchedRenderers.ContainsKey(renderer.GetInstanceID());
        }

        public Material[] GetOriginalSharedMaterials(Renderer renderer)
        {
            if (renderer == null)
                return Array.Empty<Material>();

            return _patchedRenderers.TryGetValue(renderer.GetInstanceID(), out var backup)
                ? backup.OriginalSharedMaterials
                : renderer.sharedMaterials;
        }

        public Dictionary<Transform, (Item Item, string SlotId)> BuildSlotLookup(GameObject weaponRootObj)
        {
            var lookup = new Dictionary<Transform, (Item Item, string SlotId)>();
            if (weaponRootObj == null)
                return lookup;

            var visitedPools = new HashSet<int>();
            foreach (AssetPoolObject poolObj in weaponRootObj.GetComponentsInChildren<AssetPoolObject>(true))
                CollectContainerBones(poolObj, visitedPools, lookup);

            return lookup;
        }

        public void ApplyToWeaponObject(GameObject weaponRootObj, Weapon weapon, bool isPreview = false)
        {
            if (weaponRootObj == null || weapon == null)
                return;

            string rootWeaponId = ResolveOriginalWeaponId(weapon.Id);
            AssetPoolObject rootPool = weaponRootObj.GetComponent<AssetPoolObject>() ?? weaponRootObj.GetComponentInChildren<AssetPoolObject>(true);
            if (rootPool != null)
                _weaponRootByPoolId[rootPool.GetInstanceID()] = rootWeaponId;

            RestoreHierarchy(weaponRootObj);

            WeaponCamoAssignment assignment = _store.Get(rootWeaponId);
            CamoPreset preset = _catalog.FindById(assignment?.PresetId);
            if (assignment == null || preset == null)
                return;

            Dictionary<Transform, (Item Item, string SlotId)> slotLookup = BuildSlotLookup(weaponRootObj);
            int fallbackOwnerId = rootPool != null ? rootPool.GetInstanceID() : weaponRootObj.GetInstanceID();
            float textureScale = assignment.TextureScale > 0.05f ? Mathf.Clamp(assignment.TextureScale, 0.25f, 6.0f) : 1.0f;

            foreach (Renderer renderer in weaponRootObj.GetComponentsInChildren<Renderer>(true))
            {
                if (!CamoLayerClassifier.IsPaintableRenderer(renderer))
                    continue;

                (Item partItem, string slotId) = ResolvePartForTransform(renderer.transform, weaponRootObj.transform, slotLookup, weapon);
                PaintLayer layer = CamoLayerClassifier.ClassifySlot(slotId, partItem, out AttachmentCategory category);
                if (layer == PaintLayer.None || !CamoLayerClassifier.ShouldPaintCategory(assignment, category))
                    continue;

                AssetPoolObject ownerPool = renderer.GetComponentInParent<AssetPoolObject>();
                int ownerPoolId = ownerPool != null ? ownerPool.GetInstanceID() : fallbackOwnerId;
                ApplyLayerToRenderer(renderer, ownerPoolId, preset, layer, textureScale);
            }
        }

        public void OnSetupMod(Firearms firearms, Slot slot, GameObject modObject)
        {
            if (firearms == null || modObject == null || firearms.WeaponPrefab == null)
                return;

            if (!_weaponRootByPoolId.TryGetValue(firearms.WeaponPrefab.GetInstanceID(), out string rootWeaponId))
                return;

            WeaponCamoAssignment assignment = _store.Get(rootWeaponId);
            CamoPreset preset = _catalog.FindById(assignment?.PresetId);
            if (assignment == null || preset == null)
                return;

            PaintLayer layer = CamoLayerClassifier.ClassifySlot(slot?.ID, slot?.ContainedItem, out AttachmentCategory category);
            if (layer == PaintLayer.None || !CamoLayerClassifier.ShouldPaintCategory(assignment, category))
                return;

            RestoreHierarchy(modObject);

            AssetPoolObject modPool = modObject.GetComponent<AssetPoolObject>() ?? modObject.GetComponentInParent<AssetPoolObject>() ?? firearms.WeaponPrefab;
            int ownerPoolId = modPool != null ? modPool.GetInstanceID() : firearms.WeaponPrefab.GetInstanceID();
            float textureScale = assignment.TextureScale > 0.05f ? Mathf.Clamp(assignment.TextureScale, 0.25f, 6.0f) : 1.0f;

            foreach (Renderer renderer in modObject.GetComponentsInChildren<Renderer>(true))
            {
                if (CamoLayerClassifier.IsPaintableRenderer(renderer))
                    ApplyLayerToRenderer(renderer, ownerPoolId, preset, layer, textureScale);
            }
        }

        public void OnRemoveMod(Firearms firearms, Slot slot)
        {
            if (firearms == null || slot == null || firearms.ContainerCollectionView == null)
                return;

            ContainerCollectionView.SlotView slotView = firearms.ContainerCollectionView.GetViewForSlot(slot);
            if (slotView != null && slotView.ItemView != null)
                RestoreHierarchy(slotView.ItemView.gameObject);
        }

        public void OnPoolObjectReleased(AssetPoolObject poolObj)
        {
            if (poolObj == null)
                return;

            int poolId = poolObj.GetInstanceID();
            _weaponRootByPoolId.Remove(poolId);

            if (_renderersByPoolId.TryGetValue(poolId, out List<int> rendererIds))
            {
                _renderersByPoolId.Remove(poolId);
                for (int i = 0; i < rendererIds.Count; i++)
                    RestoreRendererById(rendererIds[i]);
            }

            RestoreHierarchy(poolObj.gameObject);
        }

        public void RestoreHierarchy(GameObject rootObj)
        {
            if (rootObj == null)
                return;

            foreach (Renderer renderer in rootObj.GetComponentsInChildren<Renderer>(true))
                RestoreRendererById(renderer.GetInstanceID());
        }

        public void RefreshActivePreview()
        {
            if (_session.IsOpen && _session.PreviewRootObject != null && _session.CurrentWeapon != null)
                ApplyToWeaponObject(_session.PreviewRootObject, _session.CurrentWeapon, isPreview: true);
        }

        public void ClearTextureCache()
        {
            foreach (Texture2D tex in _layerTextures.Values)
            {
                if (tex != null)
                    UnityEngine.Object.Destroy(tex);
            }
            _layerTextures.Clear();
        }

        public void Dispose()
        {
            var allRendererIds = new List<int>(_patchedRenderers.Keys);
            for (int i = 0; i < allRendererIds.Count; i++)
                RestoreRendererById(allRendererIds[i]);

            _renderersByPoolId.Clear();
            _weaponRootByPoolId.Clear();
            _clonedToOriginalId.Clear();
            ClearTextureCache();
            if (_whiteFallbackTex != null)
            {
                UnityEngine.Object.Destroy(_whiteFallbackTex);
                _whiteFallbackTex = null;
            }
        }

        private static void CollectContainerBones(
            AssetPoolObject poolObj,
            HashSet<int> visitedPools,
            Dictionary<Transform, (Item Item, string SlotId)> lookup)
        {
            if (poolObj == null || !visitedPools.Add(poolObj.GetInstanceID()))
                return;

            ContainerCollectionView view = poolObj.ContainerCollectionView;
            if (view == null || view.ContainerBones == null)
                return;

            foreach (var kvp in view.ContainerBones)
            {
                string slotId = kvp.Key?.ID ?? string.Empty;
                ContainerCollectionView.SlotView slotView = kvp.Value;
                if (slotView == null)
                    continue;

                if (slotView.ItemView != null)
                {
                    if (!lookup.ContainsKey(slotView.ItemView))
                        lookup[slotView.ItemView] = (slotView.Item, slotId);

                    foreach (AssetPoolObject childPool in slotView.ItemView.GetComponentsInChildren<AssetPoolObject>(true))
                        CollectContainerBones(childPool, visitedPools, lookup);
                }

                if (slotView.Bone != null && !lookup.ContainsKey(slotView.Bone))
                    lookup[slotView.Bone] = (slotView.Item, slotId);
            }
        }

        public static (Item Item, string SlotId) ResolvePartForTransform(
            Transform target,
            Transform root,
            Dictionary<Transform, (Item Item, string SlotId)> slotLookup,
            Weapon rootWeapon)
        {
            Transform cur = target;
            while (cur != null)
            {
                if (slotLookup.TryGetValue(cur, out var entry))
                    return entry;

                if (cur == root)
                    break;
                cur = cur.parent;
            }

            return (rootWeapon, string.Empty);
        }

        private void ApplyLayerToRenderer(Renderer renderer, int ownerPoolId, CamoPreset preset, PaintLayer layer, float textureScale)
        {
            CamoLayerConfig cfg = GetLayerConfig(preset, layer);
            if (cfg == null)
                return;

            Material[] originals = renderer.sharedMaterials;
            if (originals == null || originals.Length == 0)
                return;

            var replaced = new Material[originals.Length];
            var owned = new List<Material>(originals.Length);

            for (int i = 0; i < originals.Length; i++)
            {
                Material src = originals[i];
                if (!CamoLayerClassifier.IsPaintableMaterial(src))
                {
                    replaced[i] = src;
                    continue;
                }

                var inst = new Material(src) { name = src.name + "_MasteryCamo" };
                ApplyLayerProperties(inst, cfg, textureScale);
                replaced[i] = inst;
                owned.Add(inst);
            }

            if (owned.Count == 0)
                return;

            renderer.sharedMaterials = replaced;

            int rendererId = renderer.GetInstanceID();
            _patchedRenderers[rendererId] = new RendererBackup
            {
                Renderer = renderer,
                OriginalSharedMaterials = originals,
                OwnedInstances = owned,
                PoolObjectId = ownerPoolId
            };

            if (!_renderersByPoolId.TryGetValue(ownerPoolId, out List<int> list))
            {
                list = new List<int>();
                _renderersByPoolId[ownerPoolId] = list;
            }
            list.Add(rendererId);
        }

        private void ApplyLayerProperties(Material mat, CamoLayerConfig cfg, float textureScale)
        {
            Color baseColor = ParseColor(cfg.ColorHex, Color.white);
            if (mat.HasProperty(ColorId))
            {
                Color orig = mat.GetColor(ColorId);
                baseColor.a = orig.a;
                mat.SetColor(ColorId, baseColor);
            }

            Texture2D layerTex = GetOrLoadLayerTexture(cfg.TexturePath);
            if (mat.HasProperty(MainTexId))
            {
                if (layerTex != null)
                {
                    float tiling = (cfg.Tiling > 0.01f ? cfg.Tiling : 1f) * textureScale;
                    float aspect = Mathf.Clamp(layerTex.height > 0 ? (float)layerTex.width / layerTex.height : 1f, 0.1f, 10f);
                    float scaleX = aspect < 1f ? tiling / aspect : tiling;
                    float scaleY = aspect > 1f ? tiling * aspect : tiling;
                    mat.SetTexture(MainTexId, layerTex);
                    mat.SetTextureScale(MainTexId, new Vector2(scaleX, scaleY));
                }
                else
                {
                    mat.SetTexture(MainTexId, GetWhiteFallbackTexture());
                    mat.SetTextureScale(MainTexId, Vector2.one);
                }
            }

            float smoothness = Mathf.Clamp01(cfg.Smoothness);
            float metallic = Mathf.Clamp01(cfg.Metallic);

            if (mat.HasProperty(GlossnessId))
                mat.SetFloat(GlossnessId, smoothness);
            if (mat.HasProperty(SpecularnessId))
                mat.SetFloat(SpecularnessId, Mathf.Lerp(0.15f, 1.0f, metallic));
            if (mat.HasProperty(SpecColorId) && metallic > 0.5f)
                mat.SetColor(SpecColorId, Color.Lerp(Color.gray, baseColor, metallic));

            if (mat.HasProperty(MetallicId))
                mat.SetFloat(MetallicId, metallic);
            if (mat.HasProperty(GlossinessId))
                mat.SetFloat(GlossinessId, smoothness);

            if (mat.HasProperty(EmissionColorId) && cfg.EmissionIntensity > 0.01f)
            {
                Color emission = ParseColor(cfg.EmissionHex, Color.magenta) * cfg.EmissionIntensity;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, emission);
            }
        }

        private Texture2D GetWhiteFallbackTexture()
        {
            if (_whiteFallbackTex == null)
            {
                _whiteFallbackTex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
                _whiteFallbackTex.SetPixel(0, 0, Color.white);
                _whiteFallbackTex.Apply(false, true);
            }
            return _whiteFallbackTex;
        }

        private Texture2D GetOrLoadLayerTexture(string rawPath)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
                return null;

            string fullPath = Path.IsPathRooted(rawPath) ? rawPath : Path.Combine(_pluginDir, rawPath);
            if (_layerTextures.TryGetValue(fullPath, out Texture2D cached))
                return cached;

            if (!File.Exists(fullPath))
                return null;

            try
            {
                byte[] bytes = File.ReadAllBytes(fullPath);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (ImageConversion.LoadImage(tex, bytes, false))
                {
                    tex.wrapMode = TextureWrapMode.Repeat;
                    tex.filterMode = FilterMode.Bilinear;
                    _layerTextures[fullPath] = tex;
                    return tex;
                }

                UnityEngine.Object.Destroy(tex);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to load layer texture '{fullPath}': {ex.Message}");
            }

            return null;
        }

        private void RestoreRendererById(int rendererId)
        {
            if (!_patchedRenderers.TryGetValue(rendererId, out RendererBackup backup))
                return;

            _patchedRenderers.Remove(rendererId);

            if (backup.Renderer != null && backup.OriginalSharedMaterials != null)
                backup.Renderer.sharedMaterials = backup.OriginalSharedMaterials;

            if (backup.OwnedInstances != null)
            {
                for (int i = 0; i < backup.OwnedInstances.Count; i++)
                {
                    if (backup.OwnedInstances[i] != null)
                        UnityEngine.Object.Destroy(backup.OwnedInstances[i]);
                }
            }
        }

        private static CamoLayerConfig GetLayerConfig(CamoPreset preset, PaintLayer layer)
        {
            switch (layer)
            {
                case PaintLayer.Layer1: return preset.Layer1;
                case PaintLayer.Layer2: return preset.Layer2 ?? preset.Layer1;
                case PaintLayer.Layer3: return preset.Layer3 ?? preset.Layer2 ?? preset.Layer1;
                default: return null;
            }
        }

        private static Color ParseColor(string hex, Color fallback)
        {
            return !string.IsNullOrWhiteSpace(hex) && ColorUtility.TryParseHtmlString(hex, out Color parsed) ? parsed : fallback;
        }
    }
}
