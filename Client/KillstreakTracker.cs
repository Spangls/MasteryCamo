using System;
using BepInEx.Logging;
using EFT.InventoryLogic;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class KillstreakTracker
    {
        private readonly CamoMaterialManager _materials;
        private readonly Func<bool> _isEnabled;
        private readonly Func<int> _killsForMax;
        private readonly Func<float> _maxLevel;
        private readonly ManualLogSource _logger;

        public int CurrentRaidKills { get; private set; }
        public float CurrentReactiveLevel { get; private set; }

        public KillstreakTracker(
            CamoMaterialManager materials,
            Func<bool> isEnabled,
            Func<int> killsForMax,
            Func<float> maxLevel,
            ManualLogSource logger)
        {
            _materials = materials;
            _isEnabled = isEnabled;
            _killsForMax = killsForMax;
            _maxLevel = maxLevel;
            _logger = logger;
        }

        public void ResetRaid()
        {
            CurrentRaidKills = 0;
            CurrentReactiveLevel = 0f;
            _materials?.SetRaidReactiveLevel(0f);
        }

        public void OnLocalPlayerKill(Item weapon)
        {
            if (_isEnabled != null && !_isEnabled())
                return;

            CurrentRaidKills++;
            int targetKills = Math.Max(1, _killsForMax != null ? _killsForMax() : 12);
            float cap = Mathf.Clamp(_maxLevel != null ? _maxLevel() : 2.0f, 0.2f, 2.5f);
            float t = Mathf.Clamp01((float)CurrentRaidKills / targetKills);
            CurrentReactiveLevel = t * cap;

            _materials?.SetRaidReactiveLevel(CurrentReactiveLevel);
            _logger?.LogDebug($"Killstreak {CurrentRaidKills}/{targetKills} -> _ReactiveLevel={CurrentReactiveLevel:0.00}");
        }
    }
}
