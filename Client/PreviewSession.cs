using System;
using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class PreviewSession
    {
        private const float WaitTimeoutSeconds = 5f;
        private float _waitStartedRealtime;
        private bool _iconRefreshPending;
        private PreviewPartHighlighter _partHighlighter;
        private PreviewLightingController _lightingController;

        public event Action BeforeCloseOrSwitch;

        public Profile ActiveProfile { get; private set; }
        public PreviewLightingMode LightingMode => _lightingController?.CurrentMode ?? (Plugin.Instance?.PreviewLighting?.Value ?? PreviewLightingMode.Studio);

        public bool IsWaitingForPreview { get; private set; }
        public bool IsOpen { get; private set; }
        public bool IsPointerOverUI { get; set; }
        public bool IsStickerPickMode { get; set; }
        public bool IsModulePickMode { get; set; }
        public bool IsPickModeActive => IsStickerPickMode || IsModulePickMode;
        public Weapon StashWeapon { get; private set; }
        public Weapon CurrentWeapon { get; private set; }
        public string CurrentWeaponId { get; private set; } = string.Empty;
        public GameObject PreviewRootObject { get; private set; }
        public Transform PreviewRotator { get; private set; }
        public Camera PreviewCamera { get; private set; }
        public Vector3 WeaponViewerSideLocal { get; private set; } = Vector3.right;
        public Vector3 WeaponUpLocal { get; private set; } = Vector3.up;
        public Vector3 WeaponBarrelLocal { get; private set; } = Vector3.forward;

        public void OpenForWeapon(ItemUiContext uiContext, Weapon weapon)
        {
            if (uiContext == null || weapon == null)
                return;

            BeforeCloseOrSwitch?.Invoke();
            if (IsOpen || _iconRefreshPending)
                FlushIconRefresh();

            ActiveProfile = uiContext._profile;
            StashWeapon = weapon;
            _iconRefreshPending = false;
            CurrentWeapon = weapon;
            CurrentWeaponId = weapon.Id;
            IsWaitingForPreview = true;
            IsOpen = false;
            IsPointerOverUI = false;
            IsStickerPickMode = false;
            IsModulePickMode = false;
            _waitStartedRealtime = Time.realtimeSinceStartup;

            Plugin.Instance?.Materials?.SetPreviewReactiveLevel(0f);
            Plugin.Instance?.Stickers?.ReloadIfChanged();
            uiContext.ModWeapon(weapon);
        }

        public void MarkIconDirty()
        {
            _iconRefreshPending = true;
        }

        public void FlushIconRefresh()
        {
            if (!_iconRefreshPending || StashWeapon == null)
                return;

            _iconRefreshPending = false;
            try
            {
                StashWeapon.RaiseRefreshEvent(refreshIcon: true, checkMagazine: false);
            }
            catch (Exception ex)
            {
                Plugin.Instance?.LogWarning($"Failed to refresh weapon stash icon: {ex.Message}");
            }
        }

        public bool ShouldHideModSlots()
        {
            CheckWaitTimeout();
            return IsWaitingForPreview || IsOpen;
        }

        public bool TryAcceptPreview(Item item, GameObject previewObj, Transform rotator, Camera previewCamera, GameObject stockLightsRoot = null)
        {
            CheckWaitTimeout();
            Weapon weapon = Il2CppCast.TryAs<Weapon>(item);
            if (!IsWaitingForPreview || weapon == null)
                return false;

            IsWaitingForPreview = false;
            IsOpen = true;
            CurrentWeapon = weapon;
            CurrentWeaponId = weapon.Id;
            PreviewRootObject = previewObj;
            PreviewRotator = rotator;
            PreviewCamera = previewCamera;
            _partHighlighter?.Dispose();
            _partHighlighter = new PreviewPartHighlighter(previewCamera);
            _lightingController?.Dispose();
            PreviewLightingMode mode = Plugin.Instance?.PreviewLighting?.Value ?? PreviewLightingMode.Studio;
            try
            {
                _lightingController = new PreviewLightingController(previewCamera, rotator, previewObj, stockLightsRoot, mode);
            }
            catch (Exception ex)
            {
                Plugin.Instance?.LogWarning($"Failed to initialize preview lighting controller: {ex.Message}");
                _lightingController = null;
            }
            CaptureWeaponAxes(previewObj, previewCamera);
            return true;
        }

        public void SetLightingMode(PreviewLightingMode mode)
        {
            if (Plugin.Instance?.PreviewLighting != null)
                Plugin.Instance.PreviewLighting.Value = mode;
            _lightingController?.SetMode(mode);
        }

        public void SetHoveredModule(string slotPath, IReadOnlyList<Renderer> renderers)
        {
            _partHighlighter?.SetHovered(slotPath, renderers, PreviewRootObject);
        }

        public void ClearHoveredModule()
        {
            _partHighlighter?.Clear();
        }

        public void RenderHoverHighlight()
        {
            if (IsOpen && PreviewCamera != null)
                _partHighlighter?.Render(PreviewCamera);
        }

        private void CaptureWeaponAxes(GameObject previewObj, Camera previewCamera)
        {
            if (previewObj == null || previewCamera == null)
                return;

            Transform rootTf = CamoMaterialManager.ResolveWeaponSpaceTransform(previewObj) ?? previewObj.transform;
            Transform camTf = previewCamera.transform;
            WeaponViewerSideLocal = SnapToNearestAxis(rootTf.InverseTransformDirection(-camTf.forward));
            WeaponUpLocal = SnapToNearestAxis(rootTf.InverseTransformDirection(camTf.up));
            WeaponBarrelLocal = SnapToNearestAxis(rootTf.InverseTransformDirection(camTf.right));
        }

        private static Vector3 SnapToNearestAxis(Vector3 v)
        {
            if (v.sqrMagnitude < 1e-6f)
                return Vector3.right;

            float ax = Mathf.Abs(v.x);
            float ay = Mathf.Abs(v.y);
            float az = Mathf.Abs(v.z);

            if (ax >= ay && ax >= az)
                return new Vector3(v.x >= 0f ? 1f : -1f, 0f, 0f);
            if (ay >= ax && ay >= az)
                return new Vector3(0f, v.y >= 0f ? 1f : -1f, 0f);
            return new Vector3(0f, 0f, v.z >= 0f ? 1f : -1f);
        }

        public void Close()
        {
            BeforeCloseOrSwitch?.Invoke();
            _partHighlighter?.Dispose();
            _partHighlighter = null;
            _lightingController?.Dispose();
            _lightingController = null;
            FlushIconRefresh();
            Plugin.Instance?.Materials?.SetPreviewReactiveLevel(0f);
            IsWaitingForPreview = false;
            IsOpen = false;
            IsPointerOverUI = false;
            IsStickerPickMode = false;
            IsModulePickMode = false;
            ActiveProfile = null;
            StashWeapon = null;
            CurrentWeapon = null;
            CurrentWeaponId = string.Empty;
            PreviewRootObject = null;
            PreviewRotator = null;
            PreviewCamera = null;
        }

        private void CheckWaitTimeout()
        {
            if (IsWaitingForPreview && Time.realtimeSinceStartup - _waitStartedRealtime > WaitTimeoutSeconds)
                IsWaitingForPreview = false;
        }
    }
}
