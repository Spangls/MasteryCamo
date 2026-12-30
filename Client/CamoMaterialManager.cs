using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using EFT.AssetsManager;
using EFT.InventoryLogic;
using UnityEngine;

namespace MasteryCamo.Client
{
    public readonly struct ResolvedPartInfo
    {
        public readonly Item Item;
        public readonly string SlotId;
        public readonly string SlotPath;
        public readonly int Depth;
        public readonly int Order;

        public ResolvedPartInfo(Item item, string slotId, string slotPath, int depth, int order)
        {
            Item = item;
            SlotId = slotId ?? string.Empty;
            SlotPath = string.IsNullOrEmpty(slotPath) ? "root" : slotPath;
            Depth = depth;
            Order = order;
        }
    }

    public sealed class WeaponModuleEntry
    {
        public string SlotPath { get; set; } = "root";
        public string SlotId { get; set; } = string.Empty;
        public string TemplateId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int Depth { get; set; }
        public int Order { get; set; }
        public PaintLayer AutoLayer { get; set; }
        public AttachmentCategory Category { get; set; }
        public List<Renderer> Renderers { get; } = new List<Renderer>();
    }

    public sealed class CamoMaterialManager : IDisposable
    {
        private sealed class RendererBackup
        {
            public Renderer Renderer;
            public int OwnerPoolId;
            public Material[] OriginalSharedMaterials;
            public List<Material> OwnedInstances;
        }

        private sealed class LiveWeaponEntry
        {
            public GameObject RootObj;
            public Weapon Weapon;
            public string RootWeaponId;
            public bool IsPreview;
        }

        private sealed class RestPoseCache
        {
            public readonly Dictionary<int, Matrix4x4> RendererToWeapon = new Dictionary<int, Matrix4x4>();
            public readonly Dictionary<string, Matrix4x4> SlotBoneToWeapon = new Dictionary<string, Matrix4x4>(StringComparer.Ordinal);
            public Vector4 WeaponLengthAxis = new Vector4(0f, 0f, 2.5f, 0f);
            public Vector4 TriplanarWrapOffsets = Vector4.zero;
            public readonly Dictionary<int, Vector4> ModuleWrapOffsets = new Dictionary<int, Vector4>();
        }

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
        private static readonly int BumpScaleId = Shader.PropertyToID("_BumpScale");
        private static readonly int SpecColorId = Shader.PropertyToID("_SpecColor");
        private static readonly int GlossnessId = Shader.PropertyToID("_Glossness");
        private static readonly int SpecularnessId = Shader.PropertyToID("_Specularness");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private static readonly int OriginalDetailStrengthId = Shader.PropertyToID("_OriginalDetailStrength");
        private static readonly int OriginalGlossStrengthId = Shader.PropertyToID("_OriginalGlossStrength");
        private static readonly int ZoneMaskTexId = Shader.PropertyToID("_ZoneMaskTex");
        private static readonly int UseZoneMaskId = Shader.PropertyToID("_UseZoneMask");
        private static readonly int FallbackLayerId = Shader.PropertyToID("_FallbackLayer");
        private static readonly int ProjectionModeId = Shader.PropertyToID("_ProjectionMode");
        private static readonly int UseWeaponSpaceId = Shader.PropertyToID("_UseWeaponSpace");
        private static readonly int TriplanarScaleId = Shader.PropertyToID("_TriplanarScale");
        private static readonly int GlobalTextureScaleId = Shader.PropertyToID("_GlobalTextureScale");
        private static readonly int GlobalTextureRotationId = Shader.PropertyToID("_GlobalTextureRotation");
        private static readonly int GlobalTextureOffsetId = Shader.PropertyToID("_GlobalTextureOffset");
        private static readonly int AttachmentToWeaponMatrixId = Shader.PropertyToID("_AttachmentToWeaponMatrix");
        private static readonly int WeaponLengthAxisId = Shader.PropertyToID("_WeaponLengthAxis");
        private static readonly int TriplanarWrapOffsetsId = Shader.PropertyToID("_TriplanarWrapOffsets");

        private static readonly int Layer1ColorId = Shader.PropertyToID("_Layer1Color");
        private static readonly int Layer1TexId = Shader.PropertyToID("_Layer1Tex");
        private static readonly int Layer1UseTexId = Shader.PropertyToID("_Layer1UseTex");
        private static readonly int Layer1TexStrengthId = Shader.PropertyToID("_Layer1TexStrength");
        private static readonly int Layer1TilingId = Shader.PropertyToID("_Layer1Tiling");
        private static readonly int Layer1MetallicId = Shader.PropertyToID("_Layer1Metallic");
        private static readonly int Layer1SmoothnessId = Shader.PropertyToID("_Layer1Smoothness");
        private static readonly int Layer1EmissionId = Shader.PropertyToID("_Layer1Emission");
        private static readonly int Layer1EmissionIntensityId = Shader.PropertyToID("_Layer1EmissionIntensity");

        private static readonly int Layer2ColorId = Shader.PropertyToID("_Layer2Color");
        private static readonly int Layer2TexId = Shader.PropertyToID("_Layer2Tex");
        private static readonly int Layer2UseTexId = Shader.PropertyToID("_Layer2UseTex");
        private static readonly int Layer2TexStrengthId = Shader.PropertyToID("_Layer2TexStrength");
        private static readonly int Layer2TilingId = Shader.PropertyToID("_Layer2Tiling");
        private static readonly int Layer2MetallicId = Shader.PropertyToID("_Layer2Metallic");
        private static readonly int Layer2SmoothnessId = Shader.PropertyToID("_Layer2Smoothness");
        private static readonly int Layer2EmissionId = Shader.PropertyToID("_Layer2Emission");
        private static readonly int Layer2EmissionIntensityId = Shader.PropertyToID("_Layer2EmissionIntensity");

        private static readonly int Layer3ColorId = Shader.PropertyToID("_Layer3Color");
        private static readonly int Layer3TexId = Shader.PropertyToID("_Layer3Tex");
        private static readonly int Layer3UseTexId = Shader.PropertyToID("_Layer3UseTex");
        private static readonly int Layer3TexStrengthId = Shader.PropertyToID("_Layer3TexStrength");
        private static readonly int Layer3TilingId = Shader.PropertyToID("_Layer3Tiling");
        private static readonly int Layer3MetallicId = Shader.PropertyToID("_Layer3Metallic");
        private static readonly int Layer3SmoothnessId = Shader.PropertyToID("_Layer3Smoothness");
        private static readonly int Layer3EmissionId = Shader.PropertyToID("_Layer3Emission");
        private static readonly int Layer3EmissionIntensityId = Shader.PropertyToID("_Layer3EmissionIntensity");

        private static readonly int MasteryTargetMaskId = Shader.PropertyToID("_MasteryTargetMask");
        private static readonly int NoiseTexId = Shader.PropertyToID("_NoiseTex");
        private static readonly int VeinTexId = Shader.PropertyToID("_VeinTex");
        private static readonly int MasteryColorDeepId = Shader.PropertyToID("_MasteryColorDeep");
        private static readonly int MasteryColorMidId = Shader.PropertyToID("_MasteryColorMid");
        private static readonly int MasteryColorHighId = Shader.PropertyToID("_MasteryColorHigh");
        private static readonly int FresnelColorId = Shader.PropertyToID("_FresnelColor");
        private static readonly int FresnelPowerId = Shader.PropertyToID("_FresnelPower");
        private static readonly int FresnelIntensityId = Shader.PropertyToID("_FresnelIntensity");
        private static readonly int ScrollParamsId = Shader.PropertyToID("_ScrollParams");
        private static readonly int ParallaxDepthId = Shader.PropertyToID("_ParallaxDepth");
        private static readonly int VeinColorId = Shader.PropertyToID("_VeinColor");
        private static readonly int VeinIntensityId = Shader.PropertyToID("_VeinIntensity");
        private static readonly int VeinSharpnessId = Shader.PropertyToID("_VeinSharpness");
        private static readonly int SparkleIntensityId = Shader.PropertyToID("_SparkleIntensity");
        private static readonly int GlitterParamsAId = Shader.PropertyToID("_GlitterParamsA");
        private static readonly int GlitterParamsBId = Shader.PropertyToID("_GlitterParamsB");
        private static readonly int GlitterReactiveParamsId = Shader.PropertyToID("_GlitterReactiveParams");
        private static readonly int GlitterHaloParamsId = Shader.PropertyToID("_GlitterHaloParams");
        private static readonly int GlitterRedHaloColorId = Shader.PropertyToID("_GlitterRedHaloColor");
        private static readonly int GlitterMagentaHaloColorId = Shader.PropertyToID("_GlitterMagentaHaloColor");
        private static readonly int StarParamsAId = Shader.PropertyToID("_StarParamsA");
        private static readonly int StarParamsBId = Shader.PropertyToID("_StarParamsB");
        private static readonly int NebulaParamsId = Shader.PropertyToID("_NebulaParams");
        private static readonly int NebulaDensityId = Shader.PropertyToID("_NebulaDensity");
        private static readonly int NebulaColorAId = Shader.PropertyToID("_NebulaColorA");
        private static readonly int NebulaColorBId = Shader.PropertyToID("_NebulaColorB");
        private static readonly int NebulaColorCId = Shader.PropertyToID("_NebulaColorC");
        private static readonly int Mode8CustomPaletteId = Shader.PropertyToID("_Mode8CustomPalette");
        private static readonly int GlitterCoreColorId = Shader.PropertyToID("_GlitterCoreColor");
        private static readonly int GlitterBodyColorId = Shader.PropertyToID("_GlitterBodyColor");
        private static readonly int L2EmberColorId = Shader.PropertyToID("_L2EmberColor");
        private static readonly int L2EmberStrengthId = Shader.PropertyToID("_L2EmberStrength");
        private static readonly int ReactiveLevelId = Shader.PropertyToID("_ReactiveLevel");
        private static readonly int StudioReflectionId = Shader.PropertyToID("_StudioReflection");
        private static readonly int InRaidId = Shader.PropertyToID("_InRaid");
        private static readonly int PreviewLiftId = Shader.PropertyToID("_PreviewLift");
        private static readonly int StencilTypeId = Shader.PropertyToID("_StencilType");
        private static readonly int MasteryStencilTypeId = Shader.PropertyToID("_MasteryStencilType");
        private static readonly int RaidSkyGlobalId = Shader.PropertyToID("_MasteryRaidSky");
        private static readonly int RaidSunDirGlobalId = Shader.PropertyToID("_MasteryRaidSunDir");
        private static bool _loggedTextureFormat;

        private static readonly int StickerCountId = Shader.PropertyToID("_StickerCount");
        private static readonly int[] StickerTexIds =
        {
            Shader.PropertyToID("_StickerTex0"),
            Shader.PropertyToID("_StickerTex1"),
            Shader.PropertyToID("_StickerTex2"),
            Shader.PropertyToID("_StickerTex3"),
            Shader.PropertyToID("_StickerTex4"),
            Shader.PropertyToID("_StickerTex5"),
            Shader.PropertyToID("_StickerTex6"),
            Shader.PropertyToID("_StickerTex7")
        };
        private static readonly int[] StickerMatrixIds =
        {
            Shader.PropertyToID("_StickerMatrix0"),
            Shader.PropertyToID("_StickerMatrix1"),
            Shader.PropertyToID("_StickerMatrix2"),
            Shader.PropertyToID("_StickerMatrix3"),
            Shader.PropertyToID("_StickerMatrix4"),
            Shader.PropertyToID("_StickerMatrix5"),
            Shader.PropertyToID("_StickerMatrix6"),
            Shader.PropertyToID("_StickerMatrix7")
        };
        private static readonly int[] StickerDirIds =
        {
            Shader.PropertyToID("_StickerDir0"),
            Shader.PropertyToID("_StickerDir1"),
            Shader.PropertyToID("_StickerDir2"),
            Shader.PropertyToID("_StickerDir3"),
            Shader.PropertyToID("_StickerDir4"),
            Shader.PropertyToID("_StickerDir5"),
            Shader.PropertyToID("_StickerDir6"),
            Shader.PropertyToID("_StickerDir7")
        };

        private readonly string _pluginDir;
        private readonly string _masksDir;
        private readonly CamoStore _store;
        private readonly TemplateLayerStore _templateLayers;
        private readonly CamoCatalog _catalog;
        private readonly StickerCatalog _stickerCatalog;
        private readonly PreviewSession _session;
        private readonly CamoShaderProvider _shaderProvider;
        private readonly ManualLogSource _logger;

        private readonly Dictionary<string, string> _clonedToOriginalId = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<int, RendererBackup> _patchedRenderers = new Dictionary<int, RendererBackup>();
        private readonly Dictionary<int, HashSet<int>> _renderersByPoolId = new Dictionary<int, HashSet<int>>();
        private readonly Dictionary<int, string> _weaponRootByPoolId = new Dictionary<int, string>();
        private readonly Dictionary<string, Texture2D> _layerTextures = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Texture2D> _zoneMasks = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, LiveWeaponEntry> _liveWeapons = new Dictionary<int, LiveWeaponEntry>();
        private readonly Dictionary<int, RestPoseCache> _restPosesByRootKey = new Dictionary<int, RestPoseCache>();
        private Texture2D _whiteFallbackTex;
        private float _raidReactiveLevel;
        private float _previewReactiveLevel;
        private float _raidLightTimer;
        private float _smoothedRaidBright = 0.5f;
        private float _smoothedDaySky;
        private Color _smoothedRaidSkyColor = Color.white;
        private Vector3 _smoothedSunDir = new Vector3(0.42f, 0.68f, 0.58f);
        private bool _loggedRaidLightDiag;

        public float PreviewReactiveLevel => _previewReactiveLevel;

        public CamoMaterialManager(
            string pluginDir,
            CamoStore store,
            TemplateLayerStore templateLayers,
            CamoCatalog catalog,
            StickerCatalog stickerCatalog,
            PreviewSession session,
            CamoShaderProvider shaderProvider,
            ManualLogSource logger)
        {
            _pluginDir = pluginDir;
            _masksDir = Path.Combine(pluginDir, "masks");
            _store = store;
            _templateLayers = templateLayers;
            _catalog = catalog;
            _stickerCatalog = stickerCatalog;
            _session = session;
            _shaderProvider = shaderProvider;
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

        public static string BuildSlotPath(EFT.InventoryLogic.IContainer container, out int depth)
        {
            depth = 0;
            if (container == null)
                return "root";

            var segments = new List<string>(4);
            EFT.InventoryLogic.IContainer cur = container;
            for (int hop = 0; hop < 12 && cur != null; hop++)
            {
                if (!string.IsNullOrEmpty(cur.ID))
                    segments.Add(cur.ID);

                Item parentItem = cur.ParentItem;
                if (parentItem == null || Il2CppCast.Is<Weapon>(parentItem))
                    break;

                cur = parentItem.Parent?.Container;
            }

            if (segments.Count == 0)
                return "root";

            segments.Reverse();
            depth = segments.Count;
            return string.Join("/", segments);
        }

        public Dictionary<Transform, ResolvedPartInfo> BuildSlotLookup(GameObject weaponRootObj)
        {
            var lookup = new Dictionary<Transform, ResolvedPartInfo>();
            if (weaponRootObj == null)
                return lookup;

            var visitedPools = new HashSet<int>();
            int nextOrder = 1;
            foreach (AssetPoolObject poolObj in weaponRootObj.GetComponentsInChildren<AssetPoolObject>(true))
                CollectContainerBones(poolObj, visitedPools, lookup, ref nextOrder);

            return lookup;
        }

        public List<WeaponModuleEntry> BuildModuleList(GameObject weaponRootObj, Weapon weapon)
        {
            var result = new List<WeaponModuleEntry>();
            if (weaponRootObj == null || weapon == null)
                return result;

            Dictionary<Transform, ResolvedPartInfo> slotLookup = BuildSlotLookup(weaponRootObj);
            var byPath = new Dictionary<string, WeaponModuleEntry>(StringComparer.OrdinalIgnoreCase);

            foreach (Renderer renderer in weaponRootObj.GetComponentsInChildren<Renderer>(true))
            {
                if (!CamoLayerClassifier.IsPaintableRenderer(renderer))
                    continue;

                Material[] mats = GetOriginalSharedMaterials(renderer);
                if (!HasAnyPaintableMaterial(mats))
                    continue;

                ResolvedPartInfo part = ResolvePartForTransform(renderer.transform, weaponRootObj.transform, slotLookup, weapon);
                if (!byPath.TryGetValue(part.SlotPath, out WeaponModuleEntry entry))
                {
                    PaintLayer autoLayer = CamoLayerClassifier.ClassifySlot(part.SlotId, part.Item, out AttachmentCategory category);
                    string displayName = ResolvePartDisplayName(part);
                    entry = new WeaponModuleEntry
                    {
                        SlotPath = part.SlotPath,
                        SlotId = part.SlotId,
                        TemplateId = part.Item != null ? part.Item.StringTemplateId : weapon.StringTemplateId,
                        DisplayName = displayName,
                        Depth = part.Depth,
                        Order = part.Order,
                        AutoLayer = autoLayer,
                        Category = category
                    };
                    byPath[part.SlotPath] = entry;
                    result.Add(entry);
                }

                if (!IsLowerLodName(renderer.name))
                    entry.Renderers.Add(renderer);
            }

            result.Sort((a, b) =>
            {
                int cmp = a.Order.CompareTo(b.Order);
                if (cmp != 0)
                    return cmp;
                cmp = a.Depth.CompareTo(b.Depth);
                return cmp != 0 ? cmp : string.Compare(a.SlotPath, b.SlotPath, StringComparison.OrdinalIgnoreCase);
            });

            return result;
        }

        private static bool HasAnyPaintableMaterial(Material[] mats)
        {
            if (mats == null || mats.Length == 0)
                return false;

            for (int i = 0; i < mats.Length; i++)
            {
                if (CamoLayerClassifier.IsPaintableMaterial(mats[i]))
                    return true;
            }
            return false;
        }

        private static string ResolvePartDisplayName(ResolvedPartInfo part)
        {
            if (part.Item != null)
            {
                string localized = part.Item.ShortName.Localized(null);
                if (!string.IsNullOrWhiteSpace(localized))
                    return localized;
                if (!string.IsNullOrWhiteSpace(part.Item.ShortName))
                    return part.Item.ShortName;
            }

            return !string.IsNullOrEmpty(part.SlotId) ? part.SlotId : part.SlotPath;
        }

        private static bool IsLowerLodName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            return name.IndexOf("LOD1", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("LOD2", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("LOD3", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public void ApplyToWeaponObject(GameObject weaponRootObj, Weapon weapon, bool isPreview = false)
        {
            if (weaponRootObj == null || weapon == null)
                return;

            string rootWeaponId = ResolveOriginalWeaponId(weapon.Id);
            _liveWeapons[weaponRootObj.GetInstanceID()] = new LiveWeaponEntry
            {
                RootObj = weaponRootObj,
                Weapon = weapon,
                RootWeaponId = rootWeaponId,
                IsPreview = isPreview
            };

            AssetPoolObject rootPool = weaponRootObj.GetComponent<AssetPoolObject>() ?? weaponRootObj.GetComponentInChildren<AssetPoolObject>(true);
            if (rootPool != null)
                _weaponRootByPoolId[rootPool.GetInstanceID()] = rootWeaponId;

            Transform spaceTransform = ResolveWeaponSpaceTransform(weaponRootObj);
            int fallbackOwnerId = rootPool != null ? rootPool.GetInstanceID() : weaponRootObj.GetInstanceID();
            RestPoseCache restCache = CaptureOrGetRestPoseCache(weaponRootObj, fallbackOwnerId, spaceTransform);

            RestoreHierarchy(weaponRootObj);

            WeaponCamoAssignment assignment = _store.Get(rootWeaponId);
            if (assignment == null || !assignment.HasAnyEffect)
                return;

            CamoPreset preset = _catalog.FindById(assignment.PresetId);
            bool hasStickers = assignment.HasActiveStickers && _shaderProvider != null && _shaderProvider.IsAvailable;
            if (preset == null && !hasStickers)
                return;

            Dictionary<Transform, ResolvedPartInfo> slotLookup = BuildSlotLookup(weaponRootObj);
            float textureScale = NormalizeTextureScale(assignment.TextureScale);
            var paintedL1Ids = new HashSet<int>();

            foreach (Renderer renderer in weaponRootObj.GetComponentsInChildren<Renderer>(true))
            {
                if (!CamoLayerClassifier.IsPaintableRenderer(renderer))
                    continue;

                ResolvedPartInfo part = ResolvePartForTransform(renderer.transform, weaponRootObj.transform, slotLookup, weapon);
                PaintLayer layer = CamoLayerClassifier.ResolveModuleLayer(
                    assignment,
                    _templateLayers,
                    part.SlotPath,
                    part.SlotId,
                    part.Item,
                    out _,
                    out bool isExplicitOverride);
                if (layer == PaintLayer.None)
                    continue;

                if (layer == PaintLayer.Layer1)
                    paintedL1Ids.Add(renderer.GetInstanceID());

                string partTpl = part.Item != null ? part.Item.StringTemplateId : weapon.StringTemplateId;
                AssetPoolObject ownerPool = renderer.GetComponentInParent<AssetPoolObject>();
                int ownerPoolId = ownerPool != null ? ownerPool.GetInstanceID() : fallbackOwnerId;
                ApplyLayerToRenderer(
                    renderer,
                    ownerPoolId,
                    partTpl,
                    assignment,
                    preset,
                    layer,
                    textureScale,
                    spaceTransform,
                    restCache,
                    overrideAttachmentToWeapon: null,
                    isPreview: isPreview,
                    isExplicitOverride: isExplicitOverride);
            }

            if (paintedL1Ids.Count > 0)
                RefreshWeaponLengthAxis(weaponRootObj, spaceTransform, restCache, paintedL1Ids, refreshWrapOffsets: false, preset: preset);
        }

        public void OnSetupMod(Firearms firearms, Slot slot, GameObject modObject)
        {
            if (firearms == null || modObject == null || firearms.WeaponPrefab == null)
                return;

            RestoreHierarchy(modObject);

            int rootPoolId = firearms.WeaponPrefab.GetInstanceID();
            if (!_weaponRootByPoolId.TryGetValue(rootPoolId, out string rootWeaponId))
                return;

            GameObject weaponRootObj = firearms.WeaponPrefab.gameObject;
            Transform spaceTransform = ResolveWeaponSpaceTransform(weaponRootObj);
            _restPosesByRootKey.TryGetValue(rootPoolId, out RestPoseCache restCache);

            WeaponCamoAssignment assignment = _store.Get(rootWeaponId);
            CamoPreset preset = assignment != null && assignment.HasAnyEffect ? _catalog.FindById(assignment.PresetId) : null;
            RefreshWeaponLengthAxis(weaponRootObj, spaceTransform, restCache, preset: preset);

            if (assignment == null || !assignment.HasAnyEffect)
                return;

            bool hasStickers = assignment.HasActiveStickers && _shaderProvider != null && _shaderProvider.IsAvailable;
            if (preset == null && !hasStickers)
                return;

            Dictionary<Transform, ResolvedPartInfo> slotLookup = BuildSlotLookup(weaponRootObj);
            string slotPath = BuildSlotPath(slot, out int slotDepth);
            if (!slotLookup.ContainsKey(modObject.transform))
                slotLookup[modObject.transform] = new ResolvedPartInfo(slot?.ContainedItem, slot?.ID, slotPath, slotDepth, 1);

            Weapon rootWeapon = _liveWeapons.TryGetValue(weaponRootObj.GetInstanceID(), out LiveWeaponEntry liveEntry)
                ? liveEntry.Weapon
                : FindRootWeapon(slot?.ParentItem);

            bool hasRestAnchor = TryResolveRestSlotBone(firearms, slot, restCache, out Transform liveAnchorBone, out Matrix4x4 restAnchorToWeapon);
            if (hasRestAnchor && restCache != null && liveAnchorBone != null)
            {
                Matrix4x4 childBaseToWeapon = restAnchorToWeapon * liveAnchorBone.worldToLocalMatrix;
                var visitedModPools = new HashSet<int>();
                foreach (AssetPoolObject childPool in modObject.GetComponentsInChildren<AssetPoolObject>(true))
                    CollectRestSlotBones(childPool, visitedModPools, childBaseToWeapon, restCache.SlotBoneToWeapon);
            }

            float textureScale = NormalizeTextureScale(assignment.TextureScale);

            foreach (Renderer renderer in modObject.GetComponentsInChildren<Renderer>(true))
            {
                if (!CamoLayerClassifier.IsPaintableRenderer(renderer))
                    continue;

                ResolvedPartInfo part = ResolvePartForTransform(renderer.transform, weaponRootObj.transform, slotLookup, rootWeapon);
                PaintLayer layer = CamoLayerClassifier.ResolveModuleLayer(
                    assignment,
                    _templateLayers,
                    part.SlotPath,
                    part.SlotId,
                    part.Item,
                    out _,
                    out bool isExplicitOverride);
                if (layer == PaintLayer.None)
                    continue;

                Matrix4x4? overrideMatrix = null;
                if (hasRestAnchor && liveAnchorBone != null)
                {
                    SkinnedMeshRenderer smr = Il2CppCast.TryAs<SkinnedMeshRenderer>(renderer);
                    Transform srcTransform = smr != null && smr.rootBone != null
                        ? smr.rootBone
                        : renderer.transform;
                    overrideMatrix = restAnchorToWeapon * (liveAnchorBone.worldToLocalMatrix * srcTransform.localToWorldMatrix);
                    if (restCache != null)
                        restCache.RendererToWeapon[renderer.GetInstanceID()] = overrideMatrix.Value;
                }

                AssetPoolObject ownerPool = renderer.GetComponentInParent<AssetPoolObject>();
                int ownerPoolId = ownerPool != null ? ownerPool.GetInstanceID() : rootPoolId;
                string partTpl = part.Item != null
                    ? part.Item.StringTemplateId
                    : (rootWeapon != null ? rootWeapon.StringTemplateId : string.Empty);

                ApplyLayerToRenderer(
                    renderer,
                    ownerPoolId,
                    partTpl,
                    assignment,
                    preset,
                    layer,
                    textureScale,
                    spaceTransform,
                    restCache,
                    overrideMatrix,
                    isPreview: false,
                    isExplicitOverride: isExplicitOverride);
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

        public void OnAfterRemoveMod(Firearms firearms, Slot slot)
        {
            if (firearms?.WeaponPrefab == null)
                return;

            int rootPoolId = firearms.WeaponPrefab.GetInstanceID();
            if (!_weaponRootByPoolId.ContainsKey(rootPoolId))
                return;

            GameObject weaponRootObj = firearms.WeaponPrefab.gameObject;
            Transform spaceTransform = ResolveWeaponSpaceTransform(weaponRootObj);
            _restPosesByRootKey.TryGetValue(rootPoolId, out RestPoseCache restCache);
            RefreshWeaponLengthAxis(weaponRootObj, spaceTransform, restCache);
        }

        private static Weapon FindRootWeapon(Item item)
        {
            Item cur = item;
            for (int hop = 0; hop < 12 && cur != null; hop++)
            {
                Weapon weapon = Il2CppCast.TryAs<Weapon>(cur);
                if (weapon != null)
                    return weapon;
                cur = cur.Parent?.Container?.ParentItem;
            }
            return null;
        }

        private static bool TryResolveRestSlotBone(
            Firearms firearms,
            Slot slot,
            RestPoseCache restCache,
            out Transform liveAnchorBone,
            out Matrix4x4 restAnchorToWeapon)
        {
            liveAnchorBone = null;
            restAnchorToWeapon = Matrix4x4.identity;
            if (firearms?.ContainerCollectionView == null || slot == null || restCache == null)
                return false;

            ContainerCollectionView.SlotView slotView = firearms.ContainerCollectionView.GetViewForSlot(slot);
            string slotPath = BuildSlotPath(slot, out _);
            if (!string.IsNullOrEmpty(slotPath) &&
                slotPath != "root" &&
                slotView?.Bone != null &&
                restCache.SlotBoneToWeapon.TryGetValue(slotPath, out restAnchorToWeapon))
            {
                liveAnchorBone = slotView.Bone;
                return true;
            }

            // Newly mounted sub-slot branch: derive its rest matrix from the nearest cached ancestor slot.
            Item parentItem = slot.ParentItem;
            for (int hop = 0; hop < 12 && parentItem != null && !Il2CppCast.Is<Weapon>(parentItem); hop++)
            {
                Slot ancestorSlot = Il2CppCast.TryAs<Slot>(parentItem.Parent?.Container as Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase);
                if (ancestorSlot == null)
                    break;

                string ancestorPath = BuildSlotPath(ancestorSlot, out _);
                ContainerCollectionView.SlotView ancestorView = firearms.ContainerCollectionView.GetViewForSlot(ancestorSlot);
                if (!string.IsNullOrEmpty(ancestorPath) &&
                    ancestorPath != "root" &&
                    ancestorView?.Bone != null &&
                    restCache.SlotBoneToWeapon.TryGetValue(ancestorPath, out Matrix4x4 ancestorRest))
                {
                    if (slotView?.Bone != null)
                    {
                        restAnchorToWeapon = ancestorRest * (ancestorView.Bone.worldToLocalMatrix * slotView.Bone.localToWorldMatrix);
                        if (!string.IsNullOrEmpty(slotPath) && slotPath != "root")
                            restCache.SlotBoneToWeapon[slotPath] = restAnchorToWeapon;
                        liveAnchorBone = slotView.Bone;
                        return true;
                    }

                    restAnchorToWeapon = ancestorRest;
                    liveAnchorBone = ancestorView.Bone;
                    return true;
                }

                parentItem = ancestorSlot.ParentItem;
            }

            return false;
        }

        private static bool IsMasteryCamoShader(Material mat) =>
            mat != null && mat.shader != null && mat.shader.name.StartsWith("MasteryCamo/", StringComparison.Ordinal);

        private static Vector4 ApplyWaveCenterOffset(Vector4 axis, CamoPreset preset)
        {
            float delta = preset?.Mastery != null ? Mathf.Clamp(preset.Mastery.WaveCenterOffset, -2f, 2f) : 0f;
            if (Mathf.Abs(delta) > 1e-4f)
                axis.w += delta;
            return axis;
        }

        private void RefreshWeaponLengthAxis(
            GameObject weaponRootObj,
            Transform spaceTransform,
            RestPoseCache restCache,
            HashSet<int> paintedL1RendererIds = null,
            bool refreshWrapOffsets = true,
            CamoPreset preset = null)
        {
            if (weaponRootObj == null || spaceTransform == null)
                return;

            Vector4 axis = ComputeWeaponLengthAxis(weaponRootObj, spaceTransform, restCache, paintedL1RendererIds);
            Vector4 matAxis = ApplyWaveCenterOffset(axis, preset);
            Vector4 wrapOffsets = refreshWrapOffsets
                ? ComputeWeaponWrapOffsets(weaponRootObj, spaceTransform, restCache)
                : (restCache != null ? restCache.TriplanarWrapOffsets : Vector4.zero);
            if (restCache != null)
            {
                restCache.WeaponLengthAxis = axis;
                if (refreshWrapOffsets)
                    restCache.TriplanarWrapOffsets = wrapOffsets;
            }

            if (_shaderProvider == null || !_shaderProvider.IsAvailable)
                return;

            foreach (Renderer renderer in weaponRootObj.GetComponentsInChildren<Renderer>(true))
            {
                if (!_patchedRenderers.TryGetValue(renderer.GetInstanceID(), out RendererBackup backup) || backup.OwnedInstances == null)
                    continue;

                Vector4 rWrap = (restCache != null && restCache.ModuleWrapOffsets.TryGetValue(backup.OwnerPoolId, out Vector4 modWrap))
                    ? modWrap
                    : wrapOffsets;
                for (int i = 0; i < backup.OwnedInstances.Count; i++)
                {
                    Material mat = backup.OwnedInstances[i];
                    if (IsMasteryCamoShader(mat))
                    {
                        mat.SetVector(WeaponLengthAxisId, matAxis);
                        if (refreshWrapOffsets)
                            mat.SetVector(TriplanarWrapOffsetsId, rWrap);
                    }
                }
            }
        }

        public void OnPoolObjectReleased(AssetPoolObject poolObj)
        {
            if (poolObj == null)
                return;

            int poolId = poolObj.GetInstanceID();
            _weaponRootByPoolId.Remove(poolId);
            _liveWeapons.Remove(poolObj.gameObject.GetInstanceID());
            _restPosesByRootKey.Remove(poolId);
            _restPosesByRootKey.Remove(poolObj.gameObject.GetInstanceID());

            if (_renderersByPoolId.TryGetValue(poolId, out HashSet<int> rendererIds))
            {
                _renderersByPoolId.Remove(poolId);
                var snapshot = new List<int>(rendererIds);
                for (int i = 0; i < snapshot.Count; i++)
                {
                    int rid = snapshot[i];
                    if (_patchedRenderers.TryGetValue(rid, out RendererBackup backup) && backup.OwnerPoolId == poolId)
                        RestoreRendererById(rid);
                }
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
            bool refreshedPreview = false;
            if (_session.IsOpen && _session.CurrentWeapon != null)
            {
                string targetRootId = ResolveOriginalWeaponId(_session.CurrentWeapon.Id);
                int previewId = _session.PreviewRootObject != null ? _session.PreviewRootObject.GetInstanceID() : 0;

                var staleIds = new List<int>();
                var matching = new List<LiveWeaponEntry>();

                foreach (var kvp in _liveWeapons)
                {
                    if (kvp.Value.RootObj == null)
                    {
                        staleIds.Add(kvp.Key);
                        continue;
                    }

                    if (string.Equals(kvp.Value.RootWeaponId, targetRootId, StringComparison.Ordinal))
                        matching.Add(kvp.Value);
                }

                for (int i = 0; i < staleIds.Count; i++)
                    _liveWeapons.Remove(staleIds[i]);

                for (int i = 0; i < matching.Count; i++)
                {
                    LiveWeaponEntry entry = matching[i];
                    bool isPreviewObj = previewId != 0 && entry.RootObj.GetInstanceID() == previewId;
                    if (isPreviewObj)
                        refreshedPreview = true;
                    ApplyToWeaponObject(entry.RootObj, entry.Weapon, isPreview: isPreviewObj);
                }
            }

            if (!refreshedPreview && _session.IsOpen && _session.PreviewRootObject != null && _session.CurrentWeapon != null)
                ApplyToWeaponObject(_session.PreviewRootObject, _session.CurrentWeapon, isPreview: true);
        }

        public void RefreshAllLiveWeapons()
        {
            var staleIds = new List<int>();
            var entries = new List<LiveWeaponEntry>(_liveWeapons.Count);

            foreach (var kvp in _liveWeapons)
            {
                if (kvp.Value.RootObj == null || kvp.Value.Weapon == null)
                {
                    staleIds.Add(kvp.Key);
                    continue;
                }
                entries.Add(kvp.Value);
            }

            for (int i = 0; i < staleIds.Count; i++)
                _liveWeapons.Remove(staleIds[i]);

            int previewId = (_session.IsOpen && _session.PreviewRootObject != null)
                ? _session.PreviewRootObject.GetInstanceID()
                : 0;

            for (int i = 0; i < entries.Count; i++)
            {
                LiveWeaponEntry entry = entries[i];
                bool isPreviewObj = previewId != 0 && entry.RootObj.GetInstanceID() == previewId;
                ApplyToWeaponObject(entry.RootObj, entry.Weapon, isPreview: isPreviewObj);
            }

            if (_session.IsOpen && _session.PreviewRootObject != null && _session.CurrentWeapon != null &&
                !_liveWeapons.ContainsKey(_session.PreviewRootObject.GetInstanceID()))
            {
                ApplyToWeaponObject(_session.PreviewRootObject, _session.CurrentWeapon, isPreview: true);
            }
        }

        public void UpdateStickersLive(Weapon weapon)
        {
            if (weapon == null || _shaderProvider == null || !_shaderProvider.IsAvailable)
                return;

            string targetRootId = ResolveOriginalWeaponId(weapon.Id);
            WeaponCamoAssignment assignment = _store.Get(targetRootId);
            if (assignment == null || !assignment.HasAnyEffect)
            {
                RefreshActivePreview();
                return;
            }

            var staleIds = new List<int>();
            int updatedMaterials = 0;
            bool missingPatchedWeapon = false;

            foreach (var kvp in _liveWeapons)
            {
                if (kvp.Value.RootObj == null)
                {
                    staleIds.Add(kvp.Key);
                    continue;
                }

                if (!string.Equals(kvp.Value.RootWeaponId, targetRootId, StringComparison.Ordinal))
                    continue;

                int weaponUpdated = 0;
                foreach (Renderer renderer in kvp.Value.RootObj.GetComponentsInChildren<Renderer>(true))
                {
                    if (!_patchedRenderers.TryGetValue(renderer.GetInstanceID(), out RendererBackup backup) || backup.OwnedInstances == null)
                        continue;

                    for (int i = 0; i < backup.OwnedInstances.Count; i++)
                    {
                        Material mat = backup.OwnedInstances[i];
                        if (IsMasteryCamoShader(mat))
                        {
                            BindStickers(mat, assignment);
                            weaponUpdated++;
                            updatedMaterials++;
                        }
                    }
                }

                if (weaponUpdated == 0)
                    missingPatchedWeapon = true;
            }

            for (int i = 0; i < staleIds.Count; i++)
                _liveWeapons.Remove(staleIds[i]);

            if (updatedMaterials == 0 || missingPatchedWeapon)
                RefreshActivePreview();
        }

        public bool UpdatePatternTransformLive(Weapon weapon)
        {
            if (weapon == null || _shaderProvider == null || !_shaderProvider.IsAvailable)
                return false;

            string targetRootId = ResolveOriginalWeaponId(weapon.Id);
            WeaponCamoAssignment assignment = _store.Get(targetRootId);
            if (assignment == null || !assignment.HasAnyEffect)
                return false;

            CamoPreset preset = _catalog.FindById(assignment.PresetId);
            float textureScale = NormalizeTextureScale(assignment.TextureScale);
            int presetRot = preset != null ? (preset.DefaultTextureRotationSteps & 3) : 0;
            int userRot = assignment.TextureRotationSteps & 3;
            float totalRot = (presetRot + userRot) & 3;
            float baseOffX = preset != null ? preset.DefaultTextureOffsetX : 0f;
            float baseOffY = preset != null ? preset.DefaultTextureOffsetY : 0f;
            var offsetVec = new Vector4(baseOffX + assignment.TextureOffsetX, baseOffY + assignment.TextureOffsetY, 0f, 0f);

            var staleIds = new List<int>();
            int updatedMaterials = 0;
            bool missingPatchedWeapon = false;

            foreach (var kvp in _liveWeapons)
            {
                if (kvp.Value.RootObj == null)
                {
                    staleIds.Add(kvp.Key);
                    continue;
                }

                if (!string.Equals(kvp.Value.RootWeaponId, targetRootId, StringComparison.Ordinal))
                    continue;

                int weaponUpdated = 0;
                foreach (Renderer renderer in kvp.Value.RootObj.GetComponentsInChildren<Renderer>(true))
                {
                    if (!_patchedRenderers.TryGetValue(renderer.GetInstanceID(), out RendererBackup backup) || backup.OwnedInstances == null)
                        continue;

                    for (int i = 0; i < backup.OwnedInstances.Count; i++)
                    {
                        Material mat = backup.OwnedInstances[i];
                        if (IsMasteryCamoShader(mat))
                        {
                            mat.SetFloat(GlobalTextureScaleId, textureScale);
                            mat.SetFloat(GlobalTextureRotationId, totalRot);
                            mat.SetVector(GlobalTextureOffsetId, offsetVec);
                            weaponUpdated++;
                            updatedMaterials++;
                        }
                    }
                }

                if (weaponUpdated == 0)
                    missingPatchedWeapon = true;
            }

            for (int i = 0; i < staleIds.Count; i++)
                _liveWeapons.Remove(staleIds[i]);

            return updatedMaterials > 0 && !missingPatchedWeapon;
        }

        public static bool SupportsReactivity(CamoPreset preset)
        {
            if (preset?.CustomShader != null && preset.CustomShader.Reactive)
                return true;

            MasteryEffectConfig m = preset?.Mastery;
            if (m == null)
                return false;

            if (m.Mode != 5 && m.Mode != 8)
                return false;

            return m.ApplyToLayer1 || m.ApplyToLayer2 || m.ApplyToLayer3;
        }

        public void SetPreviewReactiveLevel(float level)
        {
            _previewReactiveLevel = Mathf.Clamp(level, 0f, 2.5f);
            PushReactiveLevel(targetIsPreview: true, _previewReactiveLevel);
        }

        public void SetRaidReactiveLevel(float level)
        {
            _raidReactiveLevel = Mathf.Clamp(level, 0f, 2.5f);
            PushReactiveLevel(targetIsPreview: false, _raidReactiveLevel);
        }

        public void SyncRaidLightingState()
        {
            PushFloatToLiveWeapons(targetIsPreview: false, InRaidId, IsActiveRaid() ? 1.0f : 0.0f);
            UpdateRaidLightingGlobals(immediate: true, deltaTime: 0f);
        }

        public void TickRaidLighting(float deltaTime)
        {
            if (!IsActiveRaid())
            {
                _loggedRaidLightDiag = false;
                _raidLightTimer = 0f;
                return;
            }

            if (_loggedRaidLightDiag)
            {
                _raidLightTimer -= deltaTime;
                if (_raidLightTimer > 0f)
                    return;
            }

            _raidLightTimer = 0.15f;
            UpdateRaidLightingGlobals(immediate: !_loggedRaidLightDiag, deltaTime: 0.15f);
        }

        private void UpdateRaidLightingGlobals(bool immediate, float deltaTime)
        {
            if (!IsActiveRaid())
            {
                _loggedRaidLightDiag = false;
                return;
            }

            try
            {
                bool isIndoor = Singleton<GameWorld>.Instantiated &&
                                Singleton<GameWorld>.Instance?.MainPlayer != null &&
                                Singleton<GameWorld>.Instance.MainPlayer.Environment == EnvironmentType.Indoor;

                float targetBright = 0.42f;
                float targetDaySky = 0.0f;
                Color targetSkyColor = new Color(0.88f, 0.90f, 0.94f);
                Vector3 targetSunDir = new Vector3(0.42f, 0.68f, 0.58f);

                bool hasLegacyTod = TOD_Sky.Instantiated && TOD_Sky.Instance != null;
                bool hasSkyProvider = !hasLegacyTod && TODSkyProvider.IsAvailable && TODSkyProvider.Instance != null;
                bool hasTod = hasLegacyTod || hasSkyProvider;
                if (hasLegacyTod)
                {
                    TOD_Sky sky = TOD_Sky.Instance;
                    float dayT = Mathf.Clamp01(sky.LerpValue);
                    Color amb = sky.AmbientColor;
                    Color sunCol = sky.LightColor;
                    float lightInt = Mathf.Clamp01(sky.LightIntensity);
                    Vector3 dir = sky.LightDirection;
                    if (dir.sqrMagnitude > 0.001f)
                    {
                        targetSunDir = dir.normalized;
                        if (targetSunDir.y < 0.22f)
                            targetSunDir.y = 0.22f;
                        targetSunDir.Normalize();
                    }

                    Color rawSky = Color.Lerp(amb, Color.Lerp(amb, sunCol, 0.35f), lightInt);
                    float rawMax = Mathf.Max(rawSky.r, Mathf.Max(rawSky.g, rawSky.b));
                    targetSkyColor = rawMax > 0.02f
                        ? new Color(rawSky.r / rawMax, rawSky.g / rawMax, rawSky.b / rawMax, 1f)
                        : Color.white;

                    float outdoorBright = Mathf.Lerp(0.04f, 0.92f, Mathf.Pow(dayT, 0.72f)) * Mathf.Lerp(0.78f, 1.0f, lightInt);
                    float indoorBright = Mathf.Lerp(0.24f, 0.44f, dayT);
                    targetBright = isIndoor ? indoorBright : outdoorBright;
                    targetDaySky = isIndoor ? 0.0f : Mathf.SmoothStep(0.15f, 0.65f, dayT);
                }
                else if (hasSkyProvider)
                {
                    ITODSky sky = TODSkyProvider.Instance;
                    Light sunLight = sky.LightObject;
                    float sunVis = Mathf.Clamp01(sky.SunVisibility);
                    float lightInt = sunLight != null ? Mathf.Clamp01(sunLight.intensity) : sunVis;
                    float dayT = sunVis > 0.01f ? sunVis : (sky.IsDay ? Mathf.Max(lightInt, 0.25f) : 0.0f);
                    Color amb = RenderSettings.ambientSkyColor;
                    if (Mathf.Max(amb.r, Mathf.Max(amb.g, amb.b)) < 0.02f)
                        amb = RenderSettings.ambientEquatorColor;
                    Color sunCol = sunLight != null ? sunLight.color : Color.white;
                    Vector3 dir = sky.SunDirection;
                    if (dir.sqrMagnitude <= 0.001f && sunLight != null)
                        dir = -sunLight.transform.forward;
                    if (dir.sqrMagnitude > 0.001f)
                    {
                        targetSunDir = dir.normalized;
                        if (targetSunDir.y < 0.22f)
                            targetSunDir.y = 0.22f;
                        targetSunDir.Normalize();
                    }

                    Color rawSky = Color.Lerp(amb, Color.Lerp(amb, sunCol, 0.35f), lightInt);
                    float rawMax = Mathf.Max(rawSky.r, Mathf.Max(rawSky.g, rawSky.b));
                    targetSkyColor = rawMax > 0.02f
                        ? new Color(rawSky.r / rawMax, rawSky.g / rawMax, rawSky.b / rawMax, 1f)
                        : Color.white;

                    float outdoorBright = Mathf.Lerp(0.04f, 0.92f, Mathf.Pow(dayT, 0.72f)) * Mathf.Lerp(0.78f, 1.0f, lightInt);
                    float indoorBright = Mathf.Lerp(0.24f, 0.44f, dayT);
                    targetBright = isIndoor ? indoorBright : outdoorBright;
                    targetDaySky = isIndoor ? 0.0f : Mathf.SmoothStep(0.15f, 0.65f, dayT);
                }
                else
                {
                    Color amb = RenderSettings.ambientSkyColor;
                    if (Mathf.Max(amb.r, Mathf.Max(amb.g, amb.b)) < 0.02f)
                        amb = RenderSettings.ambientEquatorColor;
                    float ambLum = amb.r * 0.299f + amb.g * 0.587f + amb.b * 0.114f;
                    targetBright = Mathf.Clamp(Mathf.Max(ambLum * 1.4f, 0.38f), 0.22f, 0.65f);
                    targetDaySky = 0.0f;
                }

                float blend = immediate ? 1f : Mathf.Clamp01(deltaTime * 4.0f);
                _smoothedRaidBright = Mathf.Lerp(_smoothedRaidBright, targetBright, blend);
                _smoothedDaySky = Mathf.Lerp(_smoothedDaySky, targetDaySky, blend);
                _smoothedRaidSkyColor = Color.Lerp(_smoothedRaidSkyColor, targetSkyColor, blend);
                _smoothedSunDir = Vector3.Slerp(_smoothedSunDir, targetSunDir, blend);
                if (_smoothedSunDir.sqrMagnitude > 0.001f)
                    _smoothedSunDir.Normalize();

                Shader.SetGlobalVector(RaidSkyGlobalId, new Vector4(_smoothedRaidSkyColor.r, _smoothedRaidSkyColor.g, _smoothedRaidSkyColor.b, _smoothedRaidBright));
                Shader.SetGlobalVector(RaidSunDirGlobalId, new Vector4(_smoothedSunDir.x, _smoothedSunDir.y, _smoothedSunDir.z, _smoothedDaySky));

                if (!_loggedRaidLightDiag && hasTod)
                {
                    _loggedRaidLightDiag = true;
                    string skySrc = hasLegacyTod ? "TOD_Sky" : "TODSkyProvider";
                    _logger.LogDebug($"Raid lighting sync ({skySrc}): indoor={isIndoor}, bright={_smoothedRaidBright:F2}, daySky={_smoothedDaySky:F2}, skyHue=({_smoothedRaidSkyColor.r:F2},{_smoothedRaidSkyColor.g:F2},{_smoothedRaidSkyColor.b:F2})");
                }
            }
            catch (Exception ex)
            {
                if (!_loggedRaidLightDiag)
                {
                    _loggedRaidLightDiag = true;
                    _logger.LogWarning($"Failed to update raid lighting globals: {ex.Message}");
                }
            }
        }

        private static bool IsActiveRaid()
        {
            return Singleton<AbstractGame>.Instantiated && Singleton<AbstractGame>.Instance.InRaid;
        }

        private static bool IsHideoutObject(GameObject obj)
        {
            if (obj == null || IsActiveRaid())
                return false;

            string sceneName = obj.scene.name;
            if (!string.IsNullOrEmpty(sceneName) &&
                (sceneName.IndexOf("hideout", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 sceneName.IndexOf("bunker", StringComparison.OrdinalIgnoreCase) >= 0))
                return true;

            return obj.GetComponentInParent<Player>() != null;
        }

        private static bool IsWinterSnowAllowed()
        {
            return Plugin.Instance?.AllowWinterSnowOnWeapons?.Value == true;
        }

        private static float ResolveWeaponStencilType(Material src, bool allowSnow)
        {
            if (allowSnow)
                return 0f;

            if (src != null && src.HasProperty(StencilTypeId))
            {
                float srcStencil = src.GetFloat(StencilTypeId);
                if (srcStencil > 0.5f)
                    return srcStencil;
            }

            return 2f; // AmbientHighlight.StencilType.Hands
        }

        public void RefreshWinterSnowState()
        {
            if (_shaderProvider == null || !_shaderProvider.IsAvailable)
                return;

            bool allowSnow = IsWinterSnowAllowed();
            var visitedMatIds = new HashSet<int>();
            int ownedUpdated = 0;
            int sharedUpdated = 0;
            int extraPlayerUpdated = 0;

            foreach (var kvp in _patchedRenderers)
            {
                RendererBackup backup = kvp.Value;
                if (backup == null || backup.Renderer == null)
                    continue;

                if (backup.OwnedInstances != null)
                {
                    for (int i = 0; i < backup.OwnedInstances.Count; i++)
                    {
                        Material mat = backup.OwnedInstances[i];
                        if (!IsMasteryCamoShader(mat) || !mat.HasProperty(MasteryStencilTypeId))
                            continue;

                        if (!visitedMatIds.Add(mat.GetInstanceID()))
                            continue;

                        Material origMat = (backup.OriginalSharedMaterials != null && i < backup.OriginalSharedMaterials.Length)
                            ? backup.OriginalSharedMaterials[i]
                            : null;
                        mat.SetFloat(MasteryStencilTypeId, ResolveWeaponStencilType(origMat, allowSnow));
                        ownedUpdated++;
                    }
                }

                Material[] curMats = backup.Renderer.sharedMaterials;
                if (curMats == null || curMats.Length == 0)
                    continue;

                bool touchedRenderer = false;
                for (int i = 0; i < curMats.Length; i++)
                {
                    Material mat = curMats[i];
                    if (!IsMasteryCamoShader(mat) || !mat.HasProperty(MasteryStencilTypeId))
                        continue;

                    touchedRenderer = true;
                    if (!visitedMatIds.Add(mat.GetInstanceID()))
                        continue;

                    Material origMat = (backup.OriginalSharedMaterials != null && i < backup.OriginalSharedMaterials.Length)
                        ? backup.OriginalSharedMaterials[i]
                        : null;
                    mat.SetFloat(MasteryStencilTypeId, ResolveWeaponStencilType(origMat, allowSnow));
                    sharedUpdated++;
                }

                if (touchedRenderer)
                    backup.Renderer.sharedMaterials = curMats;
            }

            if (Singleton<GameWorld>.Instantiated && Singleton<GameWorld>.Instance?.MainPlayer != null)
            {
                foreach (Renderer renderer in Singleton<GameWorld>.Instance.MainPlayer.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer == null)
                        continue;

                    Material[] curMats = renderer.sharedMaterials;
                    if (curMats == null || curMats.Length == 0)
                        continue;

                    _patchedRenderers.TryGetValue(renderer.GetInstanceID(), out RendererBackup backup);
                    bool touchedRenderer = false;
                    for (int i = 0; i < curMats.Length; i++)
                    {
                        Material mat = curMats[i];
                        if (!IsMasteryCamoShader(mat) || !mat.HasProperty(MasteryStencilTypeId))
                            continue;

                        touchedRenderer = true;
                        if (!visitedMatIds.Add(mat.GetInstanceID()))
                            continue;

                        Material origMat = (backup?.OriginalSharedMaterials != null && i < backup.OriginalSharedMaterials.Length)
                            ? backup.OriginalSharedMaterials[i]
                            : null;
                        mat.SetFloat(MasteryStencilTypeId, ResolveWeaponStencilType(origMat, allowSnow));
                        extraPlayerUpdated++;
                    }

                    if (touchedRenderer)
                        renderer.sharedMaterials = curMats;
                }
            }

            _logger.LogInfo($"Winter snow on weapons {(allowSnow ? "enabled" : "disabled")} (updated {ownedUpdated} owned, {sharedUpdated} active shared, {extraPlayerUpdated} player-only materials).");
        }

        private void PushReactiveLevel(bool targetIsPreview, float level)
        {
            PushFloatToLiveWeapons(targetIsPreview, ReactiveLevelId, level);
        }

        private void PushFloatToLiveWeapons(bool targetIsPreview, int propertyId, float value)
        {
            if (_shaderProvider == null || !_shaderProvider.IsAvailable)
                return;

            var staleIds = new List<int>();
            foreach (var kvp in _liveWeapons)
            {
                if (kvp.Value.RootObj == null)
                {
                    staleIds.Add(kvp.Key);
                    continue;
                }

                if (kvp.Value.IsPreview != targetIsPreview)
                    continue;

                foreach (Renderer renderer in kvp.Value.RootObj.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer == null)
                        continue;

                    if (_patchedRenderers.TryGetValue(renderer.GetInstanceID(), out RendererBackup backup) && backup.OwnedInstances != null)
                    {
                        for (int i = 0; i < backup.OwnedInstances.Count; i++)
                        {
                            Material mat = backup.OwnedInstances[i];
                            if (IsMasteryCamoShader(mat))
                                mat.SetFloat(propertyId, value);
                        }
                    }

                    Material[] curMats = renderer.sharedMaterials;
                    if (curMats != null)
                    {
                        for (int i = 0; i < curMats.Length; i++)
                        {
                            Material mat = curMats[i];
                            if (IsMasteryCamoShader(mat))
                                mat.SetFloat(propertyId, value);
                        }
                    }
                }
            }

            for (int i = 0; i < staleIds.Count; i++)
                _liveWeapons.Remove(staleIds[i]);
        }

        public void ClearTextureCache()
        {
            foreach (Texture2D tex in _layerTextures.Values)
            {
                if (tex != null)
                    UnityEngine.Object.Destroy(tex);
            }
            _layerTextures.Clear();

            foreach (Texture2D mask in _zoneMasks.Values)
            {
                if (mask != null)
                    UnityEngine.Object.Destroy(mask);
            }
            _zoneMasks.Clear();
            _stickerCatalog?.ClearFullTextureCache();
        }

        public void RestoreAllPatchedRenderers()
        {
            var allRendererIds = new List<int>(_patchedRenderers.Keys);
            for (int i = 0; i < allRendererIds.Count; i++)
                RestoreRendererById(allRendererIds[i]);
        }

        public void Dispose()
        {
            var allRendererIds = new List<int>(_patchedRenderers.Keys);
            for (int i = 0; i < allRendererIds.Count; i++)
                RestoreRendererById(allRendererIds[i]);

            _renderersByPoolId.Clear();
            _weaponRootByPoolId.Clear();
            _liveWeapons.Clear();
            _restPosesByRootKey.Clear();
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
            Dictionary<Transform, ResolvedPartInfo> lookup,
            ref int nextOrder)
        {
            if (poolObj == null || !visitedPools.Add(poolObj.GetInstanceID()))
                return;

            ContainerCollectionView view = poolObj.ContainerCollectionView;
            if (view == null || view.ContainerBones == null)
                return;

            foreach (var kvp in view.ContainerBones)
            {
                string slotId = kvp.Key?.ID ?? string.Empty;
                string slotPath = BuildSlotPath(kvp.Key, out int depth);
                ContainerCollectionView.SlotView slotView = kvp.Value;
                if (slotView == null)
                    continue;

                var info = new ResolvedPartInfo(slotView.Item, slotId, slotPath, depth, nextOrder++);

                if (slotView.ItemView != null)
                {
                    if (!lookup.ContainsKey(slotView.ItemView))
                        lookup[slotView.ItemView] = info;

                    foreach (AssetPoolObject childPool in slotView.ItemView.GetComponentsInChildren<AssetPoolObject>(true))
                        CollectContainerBones(childPool, visitedPools, lookup, ref nextOrder);
                }

                if (slotView.Bone != null && !lookup.ContainsKey(slotView.Bone))
                    lookup[slotView.Bone] = info;
            }
        }

        public static ResolvedPartInfo ResolvePartForTransform(
            Transform target,
            Transform root,
            Dictionary<Transform, ResolvedPartInfo> slotLookup,
            Weapon rootWeapon)
        {
            Transform cur = target;
            while (cur != null)
            {
                if (slotLookup.TryGetValue(cur, out ResolvedPartInfo entry))
                    return entry;

                if (cur == root)
                    break;
                cur = cur.parent;
            }

            return new ResolvedPartInfo(rootWeapon, string.Empty, "root", 0, 0);
        }

        private RestPoseCache CaptureOrGetRestPoseCache(GameObject weaponRootObj, int cacheKey, Transform spaceTransform)
        {
            if (weaponRootObj == null || spaceTransform == null)
                return null;

            if (_restPosesByRootKey.TryGetValue(cacheKey, out RestPoseCache existing))
            {
                existing.WeaponLengthAxis = ComputeWeaponLengthAxis(weaponRootObj, spaceTransform, existing);
                existing.TriplanarWrapOffsets = ComputeWeaponWrapOffsets(weaponRootObj, spaceTransform, existing);
                return existing;
            }

            var cache = new RestPoseCache();
            Matrix4x4 worldToWeapon = spaceTransform.worldToLocalMatrix;

            foreach (Renderer renderer in weaponRootObj.GetComponentsInChildren<Renderer>(true))
            {
                if (!CamoLayerClassifier.IsPaintableRenderer(renderer))
                    continue;

                SkinnedMeshRenderer smr = Il2CppCast.TryAs<SkinnedMeshRenderer>(renderer);
                Transform srcTransform = smr != null && smr.rootBone != null
                    ? smr.rootBone
                    : renderer.transform;
                cache.RendererToWeapon[renderer.GetInstanceID()] = worldToWeapon * srcTransform.localToWorldMatrix;
            }

            var visitedPools = new HashSet<int>();
            foreach (AssetPoolObject poolObj in weaponRootObj.GetComponentsInChildren<AssetPoolObject>(true))
                CollectRestSlotBones(poolObj, visitedPools, worldToWeapon, cache.SlotBoneToWeapon);

            cache.WeaponLengthAxis = ComputeWeaponLengthAxis(weaponRootObj, spaceTransform, cache);
            cache.TriplanarWrapOffsets = ComputeWeaponWrapOffsets(weaponRootObj, spaceTransform, cache);
            _restPosesByRootKey[cacheKey] = cache;
            return cache;
        }

        private static Vector4 ComputeWeaponLengthAxis(
            GameObject weaponRootObj,
            Transform spaceTransform,
            RestPoseCache restCache = null,
            HashSet<int> paintedL1RendererIds = null)
        {
            if (weaponRootObj == null || spaceTransform == null)
                return new Vector4(0f, 0f, 2.5f, 0f);

            Bounds l1Bounds = new Bounds(Vector3.zero, Vector3.zero);
            Bounds allBounds = new Bounds(Vector3.zero, Vector3.zero);
            bool hasL1 = false;
            bool hasAll = false;
            Matrix4x4 worldToRoot = spaceTransform.worldToLocalMatrix;

            Renderer[] renderers = weaponRootObj.GetComponentsInChildren<Renderer>(true);
            if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null || !r.enabled || IsLowerLodName(r.name) ||
                        !CamoLayerClassifier.IsPaintableRenderer(r) ||
                        !StickerPlacer.TryGetRendererLocalBounds(r, out Bounds lb))
                        continue;

                    int rid = r.GetInstanceID();
                    bool isL1 = paintedL1RendererIds != null && paintedL1RendererIds.Contains(rid);

                    SkinnedMeshRenderer smr = Il2CppCast.TryAs<SkinnedMeshRenderer>(r);
                    Transform srcTransform = smr != null && smr.rootBone != null
                        ? smr.rootBone
                        : r.transform;
                    Matrix4x4 toRoot = (restCache != null && restCache.RendererToWeapon.TryGetValue(rid, out Matrix4x4 cachedToRoot))
                        ? cachedToRoot
                        : (worldToRoot * srcTransform.localToWorldMatrix);

                    Vector3 c = lb.center;
                    Vector3 e = lb.extents;
                    for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 corner = toRoot.MultiplyPoint3x4(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                        if (!hasAll)
                        {
                            allBounds = new Bounds(corner, Vector3.zero);
                            hasAll = true;
                        }
                        else
                        {
                            allBounds.Encapsulate(corner);
                        }

                        if (isL1)
                        {
                            if (!hasL1)
                            {
                                l1Bounds = new Bounds(corner, Vector3.zero);
                                hasL1 = true;
                            }
                            else
                            {
                                l1Bounds.Encapsulate(corner);
                            }
                        }
                    }
                }
            }

            if (!hasAll && !hasL1)
                return new Vector4(0f, 0f, 2.5f, 0f);

            Bounds b = hasL1 ? l1Bounds : allBounds;
            Vector3 ext = b.extents;
            if (ext.y >= 0.04f)
            {
                float halfY = Mathf.Max(ext.y, 0.04f);
                return new Vector4(0f, 1f / halfY, 0f, b.center.y / halfY);
            }
            if (ext.x >= ext.y && ext.x >= ext.z)
            {
                float halfLen = Mathf.Max(ext.x, 0.04f);
                return new Vector4(1f / halfLen, 0f, 0f, b.center.x / halfLen);
            }
            if (ext.y >= ext.x && ext.y >= ext.z)
            {
                float halfLen = Mathf.Max(ext.y, 0.04f);
                return new Vector4(0f, 1f / halfLen, 0f, b.center.y / halfLen);
            }
            float halfZ = Mathf.Max(ext.z, 0.04f);
            return new Vector4(0f, 0f, 1f / halfZ, b.center.z / halfZ);
        }

        private static readonly string[] TopBoundsExcludeTokens =
        {
            "scope", "sight", "mount", "tactical", "flashlight", "laser",
            "muzzle", "silencer", "flashhider", "compensator", "barrel",
            "magazine", "mag_", "foregrip", "pistol_grip",
            "stock", "bipod", "charge"
        };

        private static readonly string[] SeparateArchTokens =
        {
            "scope", "sight", "mount", "tactical", "flashlight", "laser",
            "muzzle", "silencer", "flashhider", "compensator", "barrel",
            "magazine", "mag_", "foregrip", "pistol_grip", "stock", "bipod"
        };

        private static Vector4 ComputeArchFromBounds(Bounds b, float widthScale, float minArchH, float maxArchH, float minArchR, float maxArchR)
        {
            float centerX = b.center.x;
            float halfW = Mathf.Clamp(b.extents.x * widthScale, minArchR, maxArchR);
            float archH = Mathf.Clamp(Mathf.Min(halfW, b.extents.z * 0.90f), minArchH, maxArchH);
            float archZ = b.max.z - archH;
            float archR = Mathf.Clamp(halfW, minArchR, maxArchR);
            return new Vector4(centerX, archZ, archR, 0f);
        }

        private static Vector4 ComputeWeaponWrapOffsets(GameObject weaponRootObj, Transform spaceTransform, RestPoseCache restCache)
        {
            restCache?.ModuleWrapOffsets.Clear();
            if (weaponRootObj == null || spaceTransform == null)
                return Vector4.zero;

            AssetPoolObject rootPool = weaponRootObj.GetComponent<AssetPoolObject>();
            Renderer[] renderers = weaponRootObj.GetComponentsInChildren<Renderer>(true);
            Bounds bodyBounds = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBody = false;
            var moduleBounds = new Dictionary<int, Bounds>();
            Matrix4x4 worldToRoot = spaceTransform.worldToLocalMatrix;

            if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null || !CamoLayerClassifier.IsPaintableRenderer(r) || !StickerPlacer.TryGetRendererLocalBounds(r, out Bounds lb))
                        continue;

                    AssetPoolObject ownerPool = r.GetComponentInParent<AssetPoolObject>();
                    bool isRootPool = rootPool != null && ownerPool == rootPool;
                    bool isReceiver = false;
                    bool excluded = false;
                    bool separateArch = false;

                    Transform cur = r.transform;
                    while (cur != null && cur != weaponRootObj.transform)
                    {
                        string lower = cur.name.ToLowerInvariant();
                        if (!excluded)
                        {
                            for (int t = 0; t < TopBoundsExcludeTokens.Length; t++)
                            {
                                if (lower.Contains(TopBoundsExcludeTokens[t]))
                                {
                                    excluded = true;
                                    break;
                                }
                            }
                        }
                        if (!separateArch)
                        {
                            for (int t = 0; t < SeparateArchTokens.Length; t++)
                            {
                                if (lower.Contains(SeparateArchTokens[t]))
                                {
                                    separateArch = true;
                                    break;
                                }
                            }
                        }
                        if (lower.Contains("reciever") || lower.Contains("receiver"))
                            isReceiver = true;
                        cur = cur.parent;
                    }

                    bool includeBody = r.enabled && !excluded && (isRootPool || isReceiver);
                    bool includeModule = ownerPool != null && ownerPool != rootPool && separateArch;
                    if (!includeBody && !includeModule)
                        continue;

                    SkinnedMeshRenderer smr = Il2CppCast.TryAs<SkinnedMeshRenderer>(r);
                    Transform srcTransform = smr != null && smr.rootBone != null
                        ? smr.rootBone
                        : r.transform;
                    Matrix4x4 toRoot = (restCache != null && restCache.RendererToWeapon.TryGetValue(r.GetInstanceID(), out Matrix4x4 cachedToRoot))
                        ? cachedToRoot
                        : (worldToRoot * srcTransform.localToWorldMatrix);

                    Vector3 c = lb.center;
                    Vector3 e = lb.extents;
                    int modPoolId = includeModule ? ownerPool.GetInstanceID() : 0;
                    Bounds modB = new Bounds(Vector3.zero, Vector3.zero);
                    bool hasMod = includeModule && moduleBounds.TryGetValue(modPoolId, out modB);

                    for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 corner = toRoot.MultiplyPoint3x4(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                        if (includeBody)
                        {
                            if (!hasBody)
                            {
                                bodyBounds = new Bounds(corner, Vector3.zero);
                                hasBody = true;
                            }
                            else
                            {
                                bodyBounds.Encapsulate(corner);
                            }
                        }
                        if (includeModule)
                        {
                            if (!hasMod)
                            {
                                modB = new Bounds(corner, Vector3.zero);
                                hasMod = true;
                            }
                            else
                            {
                                modB.Encapsulate(corner);
                            }
                        }
                    }

                    if (includeModule && hasMod)
                        moduleBounds[modPoolId] = modB;
                }
            }

            if (restCache != null)
            {
                foreach (var kvp in moduleBounds)
                    restCache.ModuleWrapOffsets[kvp.Key] = ComputeArchFromBounds(kvp.Value, 0.85f, 0.008f, 0.032f, 0.008f, 0.032f);
            }

            if (!hasBody)
                bodyBounds = StickerPlacer.ComputeAggregateLocalBounds(weaponRootObj, spaceTransform);

            return ComputeArchFromBounds(bodyBounds, 0.80f, 0.012f, 0.022f, 0.012f, 0.024f);
        }

        private static void CollectRestSlotBones(
            AssetPoolObject poolObj,
            HashSet<int> visitedPools,
            Matrix4x4 worldToWeapon,
            Dictionary<string, Matrix4x4> slotBoneToWeapon)
        {
            if (poolObj == null || !visitedPools.Add(poolObj.GetInstanceID()))
                return;

            ContainerCollectionView view = poolObj.ContainerCollectionView;
            if (view == null || view.ContainerBones == null)
                return;

            foreach (var kvp in view.ContainerBones)
            {
                string slotPath = BuildSlotPath(kvp.Key, out _);
                ContainerCollectionView.SlotView slotView = kvp.Value;
                if (slotView == null)
                    continue;

                if (!string.IsNullOrEmpty(slotPath) && slotPath != "root" && slotView.Bone != null && !slotBoneToWeapon.ContainsKey(slotPath))
                    slotBoneToWeapon[slotPath] = worldToWeapon * slotView.Bone.localToWorldMatrix;

                if (slotView.ItemView != null)
                {
                    foreach (AssetPoolObject childPool in slotView.ItemView.GetComponentsInChildren<AssetPoolObject>(true))
                        CollectRestSlotBones(childPool, visitedPools, worldToWeapon, slotBoneToWeapon);
                }
            }
        }

        private void ApplyLayerToRenderer(
            Renderer renderer,
            int ownerPoolId,
            string partTpl,
            WeaponCamoAssignment assignment,
            CamoPreset preset,
            PaintLayer baseLayer,
            float textureScale,
            Transform weaponRootTransform,
            RestPoseCache restCache = null,
            Matrix4x4? overrideAttachmentToWeapon = null,
            bool isPreview = false,
            bool isExplicitOverride = false)
        {
            Material[] originals = renderer.sharedMaterials;
            if (originals == null || originals.Length == 0)
                return;

            SkinnedMeshRenderer smr = Il2CppCast.TryAs<SkinnedMeshRenderer>(renderer);
            Transform srcTransform = smr != null && smr.rootBone != null
                ? smr.rootBone
                : renderer.transform;
            Matrix4x4 attachmentToWeapon;
            if (overrideAttachmentToWeapon.HasValue)
            {
                attachmentToWeapon = overrideAttachmentToWeapon.Value;
            }
            else if (restCache != null && restCache.RendererToWeapon.TryGetValue(renderer.GetInstanceID(), out Matrix4x4 cachedMatrix))
            {
                attachmentToWeapon = cachedMatrix;
            }
            else
            {
                attachmentToWeapon = weaponRootTransform != null
                    ? weaponRootTransform.worldToLocalMatrix * srcTransform.localToWorldMatrix
                    : Matrix4x4.identity;
            }

            var replaced = new Material[originals.Length];
            var owned = new List<Material>(originals.Length);
            bool useUber = _shaderProvider != null && _shaderProvider.IsAvailable;

            for (int i = 0; i < originals.Length; i++)
            {
                Material src = originals[i];
                if (!CamoLayerClassifier.IsPaintableMaterial(src))
                {
                    replaced[i] = src;
                    continue;
                }

                Texture2D zoneMask = (!isExplicitOverride && useUber && preset != null) ? FindZoneMask(partTpl, src.name) : null;
                PaintLayer effectiveLayer = (isExplicitOverride || zoneMask != null)
                    ? baseLayer
                    : CamoLayerClassifier.RefineLayerByMaterial(baseLayer, src.name, renderer.name);

                if (effectiveLayer == PaintLayer.None)
                {
                    replaced[i] = src;
                    continue;
                }

                Material inst;
                if (useUber)
                {
                    PaintLayer shaderFallback = preset != null ? effectiveLayer : PaintLayer.None;
                    Vector4 weaponLengthAxis = restCache != null ? restCache.WeaponLengthAxis : new Vector4(0f, 0f, 2.5f, 0f);
                    Vector4 triplanarWrapOffsets = restCache != null
                        ? (restCache.ModuleWrapOffsets.TryGetValue(ownerPoolId, out Vector4 modWrap) ? modWrap : restCache.TriplanarWrapOffsets)
                        : Vector4.zero;
                    float previewLift = isPreview ? 1.0f : (IsHideoutObject(renderer.gameObject) ? 0.75f : 0.0f);
                    inst = CreateUberMaterial(src, assignment, preset, shaderFallback, textureScale, zoneMask, weaponRootTransform != null, attachmentToWeapon, weaponLengthAxis, triplanarWrapOffsets, isPreview, previewLift);
                }
                else if (preset != null)
                {
                    CamoLayerConfig cfg = GetLayerConfig(preset, effectiveLayer);
                    if (cfg == null)
                    {
                        replaced[i] = src;
                        continue;
                    }

                    inst = new Material(src) { name = src.name + "_MasteryCamo" };
                    ApplyFallbackLayerProperties(inst, cfg, textureScale, preset?.BaseDir);
                }
                else
                {
                    replaced[i] = src;
                    continue;
                }

                replaced[i] = inst;
                owned.Add(inst);
            }

            if (owned.Count == 0)
                return;

            renderer.sharedMaterials = replaced;

            int rendererId = renderer.GetInstanceID();
            if (_patchedRenderers.TryGetValue(rendererId, out RendererBackup prevBackup) && prevBackup.OwnerPoolId != ownerPoolId)
                DetachRendererFromPool(prevBackup.OwnerPoolId, rendererId);

            _patchedRenderers[rendererId] = new RendererBackup
            {
                Renderer = renderer,
                OwnerPoolId = ownerPoolId,
                OriginalSharedMaterials = originals,
                OwnedInstances = owned
            };

            if (!_renderersByPoolId.TryGetValue(ownerPoolId, out HashSet<int> set))
            {
                set = new HashSet<int>();
                _renderersByPoolId[ownerPoolId] = set;
            }
            set.Add(rendererId);
        }

        private Material CreateUberMaterial(
            Material src,
            WeaponCamoAssignment assignment,
            CamoPreset preset,
            PaintLayer fallbackLayer,
            float textureScale,
            Texture2D zoneMask,
            bool useWeaponSpace,
            Matrix4x4 attachmentToWeapon,
            Vector4 weaponLengthAxis,
            Vector4 triplanarWrapOffsets,
            bool isPreview,
            float previewLift = 0f)
        {
            Shader targetShader = _shaderProvider.ResolveShader(preset) ?? _shaderProvider.UberShader;
            var mat = new Material(targetShader) { name = src.name + "_MasteryUber" };

            Texture origMain = src.HasProperty(MainTexId) ? src.GetTexture(MainTexId) : null;
            mat.SetTexture(MainTexId, origMain != null ? origMain : GetWhiteFallbackTexture());

            if (src.HasProperty(BumpMapId))
            {
                Texture origBump = src.GetTexture(BumpMapId);
                if (origBump != null)
                    mat.SetTexture(BumpMapId, origBump);
            }

            mat.SetFloat(BumpScaleId, 1.0f);
            mat.SetFloat(OriginalDetailStrengthId, preset != null ? Mathf.Clamp01(preset.OriginalDetailStrength) : 0.55f);
            mat.SetFloat(OriginalGlossStrengthId, preset != null ? Mathf.Clamp01(preset.OriginalGlossStrength) : 0.65f);

            if (preset != null && zoneMask != null)
            {
                mat.SetTexture(ZoneMaskTexId, zoneMask);
                mat.SetFloat(UseZoneMaskId, 1.0f);
            }
            else
            {
                mat.SetFloat(UseZoneMaskId, 0.0f);
            }

            mat.SetFloat(FallbackLayerId, (float)(int)fallbackLayer);
            mat.SetFloat(ProjectionModeId, preset != null ? preset.ProjectionMode : 0f);
            mat.SetFloat(StudioReflectionId, preset != null ? Mathf.Clamp(preset.StudioReflection, 0f, 2.0f) : 0f);
            bool activeRaidMat = !isPreview && IsActiveRaid();
            mat.SetFloat(InRaidId, activeRaidMat ? 1.0f : 0.0f);
            mat.SetFloat(PreviewLiftId, Mathf.Clamp01(previewLift));
            bool allowSnow = IsWinterSnowAllowed();
            float stencilVal = ResolveWeaponStencilType(src, allowSnow);
            if (mat.HasProperty(MasteryStencilTypeId))
                mat.SetFloat(MasteryStencilTypeId, stencilVal);

            if (activeRaidMat && !_loggedRaidLightDiag)
                UpdateRaidLightingGlobals(immediate: true, deltaTime: 0f);
            mat.SetFloat(UseWeaponSpaceId, useWeaponSpace ? 1.0f : 0.0f);
            mat.SetFloat(TriplanarScaleId, preset != null && preset.TriplanarScale > 0.05f ? preset.TriplanarScale : 4.0f);
            mat.SetFloat(GlobalTextureScaleId, textureScale);
            int presetRot = preset != null ? (preset.DefaultTextureRotationSteps & 3) : 0;
            int userRot = assignment != null ? (assignment.TextureRotationSteps & 3) : 0;
            mat.SetFloat(GlobalTextureRotationId, (presetRot + userRot) & 3);
            float offX = (preset != null ? preset.DefaultTextureOffsetX : 0f) + (assignment != null ? assignment.TextureOffsetX : 0f);
            float offY = (preset != null ? preset.DefaultTextureOffsetY : 0f) + (assignment != null ? assignment.TextureOffsetY : 0f);
            mat.SetVector(GlobalTextureOffsetId, new Vector4(offX, offY, 0f, 0f));
            mat.SetMatrix(AttachmentToWeaponMatrixId, attachmentToWeapon);
            mat.SetVector(WeaponLengthAxisId, ApplyWaveCenterOffset(weaponLengthAxis, preset));
            mat.SetVector(TriplanarWrapOffsetsId, triplanarWrapOffsets);

            if (preset != null)
            {
                BindUberLayer(
                    mat, preset.Layer1, preset.BaseDir,
                    Layer1ColorId, Layer1TexId, Layer1UseTexId, Layer1TexStrengthId, Layer1TilingId,
                    Layer1MetallicId, Layer1SmoothnessId, Layer1EmissionId, Layer1EmissionIntensityId);

                BindUberLayer(
                    mat, preset.Layer2 ?? preset.Layer1, preset.BaseDir,
                    Layer2ColorId, Layer2TexId, Layer2UseTexId, Layer2TexStrengthId, Layer2TilingId,
                    Layer2MetallicId, Layer2SmoothnessId, Layer2EmissionId, Layer2EmissionIntensityId);

                BindUberLayer(
                    mat, preset.Layer3 ?? preset.Layer2 ?? preset.Layer1, preset.BaseDir,
                    Layer3ColorId, Layer3TexId, Layer3UseTexId, Layer3TexStrengthId, Layer3TilingId,
                    Layer3MetallicId, Layer3SmoothnessId, Layer3EmissionId, Layer3EmissionIntensityId);

                if (_shaderProvider.NebulaNoiseTex != null)
                    mat.SetTexture(NoiseTexId, _shaderProvider.NebulaNoiseTex);
                if (_shaderProvider.VeinVoronoiTex != null)
                    mat.SetTexture(VeinTexId, _shaderProvider.VeinVoronoiTex);

                MasteryEffectConfig mastery = preset.Mastery;
                bool hasCustomShader = preset.CustomShader != null && !string.IsNullOrWhiteSpace(preset.CustomShader.ShaderName);
                if (mastery != null && (mastery.Mode > 0 || hasCustomShader))
                {
                    mat.SetVector(MasteryTargetMaskId, new Vector4(
                        mastery.ApplyToLayer1 ? 1f : 0f,
                        mastery.ApplyToLayer2 ? 1f : 0f,
                        mastery.ApplyToLayer3 ? 1f : 0f,
                        0f));

                    mat.SetColor(MasteryColorDeepId, ParseColor(mastery.DeepColorHex, new Color(0.04f, 0.01f, 0.12f)));
                    mat.SetColor(MasteryColorMidId, ParseColor(mastery.MidColorHex, new Color(0.36f, 0.06f, 0.72f)));
                    mat.SetColor(MasteryColorHighId, ParseColor(mastery.HighColorHex, new Color(0.92f, 0.18f, 0.98f)));
                    mat.SetColor(FresnelColorId, ParseColor(mastery.FresnelColorHex, new Color(0.12f, 0.88f, 1.0f)));
                    mat.SetFloat(FresnelPowerId, Mathf.Clamp(mastery.FresnelPower, 0.5f, 8.0f));
                    mat.SetFloat(FresnelIntensityId, Mathf.Clamp(mastery.FresnelIntensity, 0f, 3.0f));
                    mat.SetVector(ScrollParamsId, new Vector4(mastery.ScrollAx, mastery.ScrollAy, mastery.ScrollBx, mastery.ScrollBy));
                    mat.SetFloat(ParallaxDepthId, Mathf.Clamp(mastery.ParallaxDepth, 0f, 0.15f));
                    mat.SetColor(VeinColorId, ParseColor(mastery.VeinColorHex, new Color(0.78f, 0.28f, 1.0f)));
                    mat.SetFloat(VeinIntensityId, Mathf.Clamp(mastery.VeinIntensity, 0f, 4.0f));
                    mat.SetFloat(VeinSharpnessId, Mathf.Clamp(mastery.VeinSharpness, 1f, 10.0f));
                    mat.SetFloat(SparkleIntensityId, Mathf.Clamp(mastery.SparkleIntensity, 0f, 2.0f));
                    mat.SetVector(GlitterParamsAId, new Vector4(
                        Mathf.Clamp(mastery.GlitterDensity, 0f, 2.5f),
                        Mathf.Clamp(mastery.GlitterSize, 0.2f, 2.5f),
                        Mathf.Clamp(mastery.GlitterSpeed, 0f, 3.0f),
                        Mathf.Clamp(mastery.GlitterDeformation, 0f, 2.0f)));
                    mat.SetVector(GlitterParamsBId, new Vector4(
                        Mathf.Clamp(mastery.GlitterTwinkleIntensity, 0f, 1.5f),
                        Mathf.Clamp(mastery.GlitterTwinkleSpeed, 0f, 3.0f),
                        0f,
                        0f));
                    mat.SetVector(GlitterReactiveParamsId, new Vector4(
                        Mathf.Clamp(mastery.GlitterMaxDensity, 1f, 8f),
                        Mathf.Clamp(mastery.GlitterMaxSize, 0.5f, 3f),
                        Mathf.Clamp(mastery.GlitterMaxBrightness, 0f, 4f),
                        Mathf.Clamp(mastery.GlitterMaxStretch, 0.5f, 4f)));
                    float redStr = mastery.GlitterHalosEnabled ? Mathf.Clamp(mastery.GlitterRedHaloStrength, 0f, 3f) : 0f;
                    float magStr = mastery.GlitterHalosEnabled ? Mathf.Clamp(mastery.GlitterMagentaHaloStrength, 0f, 3f) : 0f;
                    mat.SetVector(GlitterHaloParamsId, new Vector4(
                        redStr,
                        magStr,
                        Mathf.Clamp(mastery.GlitterRedHaloRadius, 1f, 4f),
                        Mathf.Clamp(mastery.GlitterMagentaHaloRadius, 1f, 6f)));
                    mat.SetColor(GlitterRedHaloColorId, ParseColor(mastery.GlitterRedHaloColorHex, new Color(1f, 0.094f, 0.235f)));
                    mat.SetColor(GlitterMagentaHaloColorId, ParseColor(mastery.GlitterMagentaHaloColorHex, new Color(1f, 0f, 0.431f)));
                    float starInt = mastery.StarsEnabled ? Mathf.Clamp(mastery.StarIntensity, 0f, 2.5f) : 0f;
                    mat.SetVector(StarParamsAId, new Vector4(
                        starInt,
                        Mathf.Clamp(mastery.StarDensity, 0f, 3.0f),
                        Mathf.Clamp(mastery.StarSize, 0.4f, 2.5f),
                        Mathf.Clamp(mastery.StarParallax, 0f, 4.0f)));
                    mat.SetVector(StarParamsBId, new Vector4(
                        Mathf.Clamp(mastery.StarOcclusion, 0f, 1.5f),
                        Mathf.Clamp(mastery.StarTwinkle, 0f, 2.0f),
                        Mathf.Clamp(mastery.StarDriftSpeed, 0f, 1.0f),
                        0f));
                    float nebInt = mastery.NebulaEnabled ? Mathf.Clamp01(mastery.NebulaIntensity) : 0f;
                    mat.SetVector(NebulaParamsId, new Vector4(
                        nebInt,
                        Mathf.Clamp(mastery.NebulaScale, 0.25f, 3.0f),
                        Mathf.Clamp(mastery.NebulaSpeed, 0f, 1.5f),
                        Mathf.Clamp(mastery.NebulaParallax, 0f, 3.0f)));
                    mat.SetFloat(NebulaDensityId, Mathf.Clamp(mastery.NebulaDensity, 0f, 2.0f));
                    mat.SetColor(NebulaColorAId, ParseColor(mastery.NebulaColorAHex, new Color(0.153f, 0.231f, 1.0f)));
                    mat.SetColor(NebulaColorBId, ParseColor(mastery.NebulaColorBHex, new Color(0.475f, 0.333f, 1.0f)));
                    mat.SetColor(NebulaColorCId, ParseColor(mastery.NebulaColorCHex, new Color(0.929f, 0.259f, 0.769f)));
                    mat.SetFloat(Mode8CustomPaletteId, mastery.UseCustomPalette ? 1f : 0f);
                    mat.SetColor(GlitterCoreColorId, ParseColor(mastery.GlitterCoreColorHex, new Color(1f, 0.816f, 0.267f)));
                    mat.SetColor(GlitterBodyColorId, ParseColor(mastery.GlitterBodyColorHex, new Color(1f, 0.455f, 0f)));
                    mat.SetColor(L2EmberColorId, ParseColor(mastery.L2EmberColorHex, new Color(1f, 0.290f, 0.031f)));
                    mat.SetFloat(L2EmberStrengthId, Mathf.Clamp(mastery.L2EmberStrength, 0f, 3f));
                    mat.SetFloat(ReactiveLevelId, isPreview ? _previewReactiveLevel : _raidReactiveLevel);
                }
            }

            BindCustomShaderProperties(mat, preset);
            BindStickers(mat, assignment);
            return mat;
        }

        private void BindCustomShaderProperties(Material mat, CamoPreset preset)
        {
            CustomShaderConfig cfg = preset?.CustomShader;
            if (cfg == null)
                return;

            if (cfg.Floats != null)
            {
                foreach (var kv in cfg.Floats)
                {
                    if (!string.IsNullOrWhiteSpace(kv.Key) && mat.HasProperty(kv.Key))
                        mat.SetFloat(kv.Key, kv.Value);
                }
            }

            if (cfg.Colors != null)
            {
                foreach (var kv in cfg.Colors)
                {
                    if (!string.IsNullOrWhiteSpace(kv.Key) && mat.HasProperty(kv.Key))
                        mat.SetColor(kv.Key, ParseColor(kv.Value, Color.white));
                }
            }

            if (cfg.Vectors != null)
            {
                foreach (var kv in cfg.Vectors)
                {
                    if (string.IsNullOrWhiteSpace(kv.Key) || kv.Value == null || !mat.HasProperty(kv.Key))
                        continue;

                    float[] a = kv.Value;
                    var v = new Vector4(
                        a.Length > 0 ? a[0] : 0f,
                        a.Length > 1 ? a[1] : 0f,
                        a.Length > 2 ? a[2] : 0f,
                        a.Length > 3 ? a[3] : 0f);
                    mat.SetVector(kv.Key, v);
                }
            }

            if (cfg.Textures != null)
            {
                foreach (var kv in cfg.Textures)
                {
                    if (string.IsNullOrWhiteSpace(kv.Key) || string.IsNullOrWhiteSpace(kv.Value) || !mat.HasProperty(kv.Key))
                        continue;

                    Texture2D tex = GetOrLoadLayerTexture(kv.Value, preset.BaseDir);
                    if (tex != null)
                        mat.SetTexture(kv.Key, tex);
                }
            }
        }

        private void BindStickers(Material mat, WeaponCamoAssignment assignment)
        {
            int activeCount = 0;
            if (assignment?.Stickers != null && _stickerCatalog != null)
            {
                for (int i = 0; i < assignment.Stickers.Count && activeCount < 8; i++)
                {
                    StickerSlotConfig slot = assignment.Stickers[i];
                    if (slot == null || string.IsNullOrEmpty(slot.StickerId))
                        continue;

                    StickerInfo info = _stickerCatalog.GetById(slot.StickerId);
                    Texture2D fullTex = info != null ? _stickerCatalog.GetFullTexture(slot.StickerId) : null;
                    if (info == null || fullTex == null)
                        continue;

                    Vector3 dir = new Vector3(slot.DirX, slot.DirY, slot.DirZ);
                    if (dir.sqrMagnitude < 1e-6f)
                        dir = Vector3.right;
                    dir.Normalize();

                    float signedOpacity = Mathf.Clamp(slot.Opacity, 0.01f, 1.0f) * (slot.MirrorOppositeSide ? -1f : 1f);
                    mat.SetTexture(StickerTexIds[activeCount], fullTex);
                    mat.SetMatrix(StickerMatrixIds[activeCount], StickerPlacer.BuildProjectionMatrix(slot, info.AspectRatio));
                    mat.SetVector(StickerDirIds[activeCount], new Vector4(dir.x, dir.y, dir.z, signedOpacity));
                    activeCount++;
                }
            }

            mat.SetFloat(StickerCountId, activeCount);
            for (int i = activeCount; i < 8; i++)
                mat.SetVector(StickerDirIds[i], Vector4.zero);
        }

        private void BindUberLayer(
            Material mat,
            CamoLayerConfig cfg,
            string baseDir,
            int colorId,
            int texId,
            int useTexId,
            int texStrengthId,
            int tilingId,
            int metallicId,
            int smoothnessId,
            int emissionId,
            int emissionIntId)
        {
            if (cfg == null)
                return;

            mat.SetColor(colorId, ParseColor(cfg.ColorHex, Color.white));
            mat.SetFloat(metallicId, Mathf.Clamp01(cfg.Metallic));
            mat.SetFloat(smoothnessId, Mathf.Clamp01(cfg.Smoothness));
            mat.SetColor(emissionId, ParseColor(cfg.EmissionHex, Color.black));
            mat.SetFloat(emissionIntId, Mathf.Clamp(cfg.EmissionIntensity, 0f, 4f));
            mat.SetFloat(texStrengthId, Mathf.Clamp01(cfg.TextureStrength));

            Texture2D layerTex = GetOrLoadLayerTexture(cfg.TexturePath, baseDir);
            if (layerTex != null)
            {
                float tiling = cfg.Tiling > 0.01f ? cfg.Tiling : 1f;
                float aspect = Mathf.Clamp(layerTex.height > 0 ? (float)layerTex.width / layerTex.height : 1f, 0.1f, 10f);
                float scaleX = aspect < 1f ? tiling / aspect : tiling;
                float scaleY = aspect > 1f ? tiling * aspect : tiling;

                mat.SetTexture(texId, layerTex);
                mat.SetFloat(useTexId, 1.0f);
                mat.SetVector(tilingId, new Vector4(scaleX, scaleY, 0f, 0f));
            }
            else
            {
                mat.SetFloat(useTexId, 0.0f);
                mat.SetVector(tilingId, new Vector4(1f, 1f, 0f, 0f));
            }
        }

        private void ApplyFallbackLayerProperties(Material mat, CamoLayerConfig cfg, float textureScale, string baseDir = null)
        {
            Color baseColor = ParseColor(cfg.ColorHex, Color.white);
            if (mat.HasProperty(ColorId))
            {
                Color orig = mat.GetColor(ColorId);
                baseColor.a = orig.a;
                mat.SetColor(ColorId, baseColor);
            }

            Texture2D layerTex = GetOrLoadLayerTexture(cfg.TexturePath, baseDir);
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

        private Texture2D FindZoneMask(string partTpl, string materialName)
        {
            if (string.IsNullOrEmpty(partTpl) || !Directory.Exists(_masksDir))
                return null;

            string safeMat = SanitizeToken(materialName);
            string specificKey = $"{partTpl}_{safeMat}";
            if (!string.IsNullOrEmpty(safeMat))
            {
                if (_zoneMasks.TryGetValue(specificKey, out Texture2D cachedSpecific))
                    return cachedSpecific;

                string specificPath = Path.Combine(_masksDir, specificKey + ".png");
                if (File.Exists(specificPath))
                {
                    Texture2D loaded = LoadLinearMask(specificPath);
                    _zoneMasks[specificKey] = loaded;
                    return loaded;
                }
                _zoneMasks[specificKey] = null;
            }

            if (_zoneMasks.TryGetValue(partTpl, out Texture2D cachedTpl))
                return cachedTpl;

            string tplPath = Path.Combine(_masksDir, partTpl + ".png");
            Texture2D tplMask = File.Exists(tplPath) ? LoadLinearMask(tplPath) : null;
            _zoneMasks[partTpl] = tplMask;
            return tplMask;
        }

        private Texture2D LoadLinearMask(string fullPath)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(fullPath);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true, true);
                if (Il2CppCast.LoadImageBytes(tex, bytes, markNonReadable: false))
                {
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Bilinear;
                    return tex;
                }

                UnityEngine.Object.Destroy(tex);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to load RGB mask '{fullPath}': {ex.Message}");
            }

            return null;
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

        private Texture2D GetOrLoadLayerTexture(string rawPath, string baseDir = null)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
                return null;

            string fullPath;
            if (Path.IsPathRooted(rawPath))
            {
                fullPath = rawPath;
            }
            else if (!string.IsNullOrWhiteSpace(baseDir))
            {
                string addonCandidate = Path.Combine(baseDir, rawPath);
                fullPath = File.Exists(addonCandidate) ? addonCandidate : Path.Combine(_pluginDir, rawPath);
            }
            else
            {
                fullPath = Path.Combine(_pluginDir, rawPath);
            }
            if (_layerTextures.TryGetValue(fullPath, out Texture2D cached))
                return cached;

            if (!File.Exists(fullPath))
                return null;

            try
            {
                byte[] bytes = File.ReadAllBytes(fullPath);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (Il2CppCast.LoadImageBytes(tex, bytes, markNonReadable: true))
                {
                    if (!_loggedTextureFormat)
                    {
                        _loggedTextureFormat = true;
                        _logger.LogInfo($"Layer PNG format: '{Path.GetFileName(fullPath)}' format={tex.format}, graphicsFormat={tex.graphicsFormat}");
                    }
                    tex.wrapMode = TextureWrapMode.Repeat;
                    tex.filterMode = FilterMode.Trilinear;
                    tex.anisoLevel = 8;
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

        private void DetachRendererFromPool(int poolId, int rendererId)
        {
            if (!_renderersByPoolId.TryGetValue(poolId, out HashSet<int> set))
                return;

            set.Remove(rendererId);
            if (set.Count == 0)
                _renderersByPoolId.Remove(poolId);
        }

        private void RestoreRendererById(int rendererId)
        {
            if (!_patchedRenderers.TryGetValue(rendererId, out RendererBackup backup))
                return;

            _patchedRenderers.Remove(rendererId);
            DetachRendererFromPool(backup.OwnerPoolId, rendererId);

            if (backup.Renderer != null && backup.OriginalSharedMaterials != null)
                backup.Renderer.sharedMaterials = backup.OriginalSharedMaterials;

            if (backup.OwnedInstances != null)
            {
                for (int i = 0; i < backup.OwnedInstances.Count; i++)
                {
                    Material owned = backup.OwnedInstances[i];
                    if (owned != null)
                        UnityEngine.Object.Destroy(owned);
                }
            }
        }

        public static Transform ResolveWeaponSpaceTransform(GameObject weaponRootObj)
        {
            if (weaponRootObj == null)
                return null;

            WeaponPrefab weaponPrefab = weaponRootObj.GetComponent<WeaponPrefab>() ?? weaponRootObj.GetComponentInChildren<WeaponPrefab>(true);
            if (weaponPrefab != null && weaponPrefab._localWeaponRoot != null)
                return weaponPrefab._localWeaponRoot;

            foreach (Transform t in weaponRootObj.GetComponentsInChildren<Transform>(true))
            {
                if (string.Equals(t.name, "Weapon_root", StringComparison.OrdinalIgnoreCase))
                    return t;
            }

            if (weaponPrefab != null && weaponPrefab._objectInstance != null)
                return weaponPrefab._objectInstance.transform;

            return weaponRootObj.transform;
        }

        private static float NormalizeTextureScale(float rawScale)
        {
            return rawScale > 0.05f ? Mathf.Clamp(rawScale, 0.25f, 6.0f) : 1.0f;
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

        private static string SanitizeToken(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            string cleaned = raw.Replace(" (Instance)", string.Empty);
            var chars = new char[cleaned.Length];
            for (int i = 0; i < cleaned.Length; i++)
            {
                char c = cleaned[i];
                chars[i] = char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_';
            }
            return new string(chars).Trim('_');
        }

        private static Color ParseColor(string hex, Color fallback)
        {
            return !string.IsNullOrWhiteSpace(hex) && ColorUtility.TryParseHtmlString(hex, out Color parsed) ? parsed : fallback;
        }
    }
}
