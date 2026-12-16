using System;
using EFT.InventoryLogic;
using EFT.UI;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class PreviewSession
    {
        private const float WaitTimeoutSeconds = 5f;
        private float _waitStartedRealtime;
        private bool _iconRefreshPending;

        public bool IsWaitingForPreview { get; private set; }
        public bool IsOpen { get; private set; }
        public bool IsPointerOverUI { get; set; }
        public Weapon StashWeapon { get; private set; }
        public Weapon CurrentWeapon { get; private set; }
        public string CurrentWeaponId { get; private set; } = string.Empty;
        public GameObject PreviewRootObject { get; private set; }
        public Transform PreviewRotator { get; private set; }
        public Camera PreviewCamera { get; private set; }

        public void OpenForWeapon(ItemUiContext uiContext, Weapon weapon)
        {
            if (uiContext == null || weapon == null)
                return;

            StashWeapon = weapon;
            _iconRefreshPending = false;
            CurrentWeapon = weapon;
            CurrentWeaponId = weapon.Id;
            IsWaitingForPreview = true;
            IsOpen = false;
            IsPointerOverUI = false;
            _waitStartedRealtime = Time.realtimeSinceStartup;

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

        public bool TryAcceptPreview(Item item, GameObject previewObj, Transform rotator, Camera previewCamera)
        {
            CheckWaitTimeout();
            if (!IsWaitingForPreview || !(item is Weapon weapon))
                return false;

            IsWaitingForPreview = false;
            IsOpen = true;
            CurrentWeapon = weapon;
            CurrentWeaponId = weapon.Id;
            PreviewRootObject = previewObj;
            PreviewRotator = rotator;
            PreviewCamera = previewCamera;
            return true;
        }

        public void Close()
        {
            FlushIconRefresh();
            IsWaitingForPreview = false;
            IsOpen = false;
            IsPointerOverUI = false;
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
