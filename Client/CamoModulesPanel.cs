using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class CamoModulesPanel
    {
        private readonly CamoStore _store;
        private readonly TemplateLayerStore _templateLayers;
        private readonly PreviewSession _session;
        private readonly CamoMaterialManager _materials;

        private int _cachedRootId;
        private string _cachedWeaponId = string.Empty;
        private List<WeaponModuleEntry> _modules = new List<WeaponModuleEntry>();
        private Dictionary<Transform, ResolvedPartInfo> _cachedSlotLookup;
        private Vector2 _scrollPos;
        private bool _mouseInViewport;
        private bool _mouseInPickedCard;
        private string _pickedSlotPath = string.Empty;

        public CamoModulesPanel(CamoStore store, TemplateLayerStore templateLayers, PreviewSession session, CamoMaterialManager materials)
        {
            _store = store;
            _templateLayers = templateLayers;
            _session = session;
            _materials = materials;
        }

        public void InvalidateCache()
        {
            _cachedRootId = 0;
            _cachedWeaponId = string.Empty;
            _modules.Clear();
            _cachedSlotLookup = null;
            _pickedSlotPath = string.Empty;
        }

        public void Draw(Weapon weapon, WeaponCamoAssignment assignment, CamoPreset activePreset, GUIStyle mutedStyle, bool allowClearHover, out string statusMessage)
        {
            statusMessage = null;

            if (activePreset == null)
            {
                _session.ClearHoveredModule();
                GUILayout.Space(8f);
                GUILayout.Label(UiLocale.T("Select a camo in the 'Camos' tab first.", "Сначала выберите камуфляж на вкладке «Камуфляжи»."));
                GUILayout.FlexibleSpace();
                return;
            }

            EnsureModuleList(weapon);

            Color prevBg = GUI.backgroundColor;
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = _session.IsModulePickMode ? new Color(0.25f, 0.85f, 0.45f) : Color.white;
            string pickLabel = _session.IsModulePickMode
                ? UiLocale.T("Click weapon: ON (RMB)", "Клик по оружию: ВКЛ (ПКМ)")
                : UiLocale.T("Pick on weapon", "Выбрать кликом");
            if (GUILayout.Button(pickLabel, GUILayout.Height(24f)))
                _session.IsModulePickMode = !_session.IsModulePickMode;
            GUI.backgroundColor = prevBg;

            int overrideCount = assignment?.ModuleOverrides != null ? assignment.ModuleOverrides.Count : 0;
            GUI.enabled = overrideCount > 0;
            if (GUILayout.Button(UiLocale.T("Reset all", "Сбросить все"), GUILayout.Width(96f), GUILayout.Height(24f)))
            {
                assignment.ModuleOverrides.Clear();
                _store.Set(assignment);
                _session.MarkIconDirty();
                _materials.RefreshActivePreview();
                statusMessage = UiLocale.T("Module overrides reset.", "Переопределения модулей сброшены.");
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.Space(2f);
            GUILayout.Label(
                UiLocale.T("Hover to highlight. L1=Primary, L2=Secondary, L3=Hardware.", "Наведите для подсветки. С1=Основа, С2=Обвесы, С3=Детали."),
                mutedStyle);
            GUILayout.Label(
                UiLocale.T("LMB = weapon | Ctrl+LMB = this camo | Shift+LMB = all camos", "ЛКМ = этот ствол | Ctrl+ЛКМ = этот камо | Shift+ЛКМ = все камо"),
                mutedStyle);

            WeaponModuleEntry hoveredEntry = null;

            WeaponModuleEntry pickedEntry = FindModuleByPath(_pickedSlotPath);
            if (pickedEntry != null)
            {
                GUILayout.Space(4f);
                DrawPickedCard(weapon, assignment, pickedEntry, mutedStyle, out bool hoveredCard, out string cardStatus);
                if (hoveredCard)
                    hoveredEntry = pickedEntry;
                if (!string.IsNullOrEmpty(cardStatus))
                    statusMessage = cardStatus;
            }

            GUILayout.Space(4f);
            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

            if (_modules.Count == 0)
            {
                GUILayout.Label(UiLocale.T("No paintable modules found.", "Подходящие модули не найдены."), mutedStyle);
            }
            else
            {
                for (int i = 0; i < _modules.Count; i++)
                {
                    WeaponModuleEntry entry = _modules[i];
                    if (DrawModuleRow(weapon, assignment, entry, mutedStyle, isPickedCard: false, out string rowStatus) &&
                        !string.IsNullOrEmpty(rowStatus))
                    {
                        statusMessage = rowStatus;
                    }

                    Rect rowRect = GUILayoutUtility.GetLastRect();
                    if (Event.current.type == EventType.Repaint && _mouseInViewport && rowRect.Contains(Event.current.mousePosition))
                        hoveredEntry = entry;
                }
            }

            GUILayout.EndScrollView();
            Rect scrollRect = GUILayoutUtility.GetLastRect();
            if (Event.current.type == EventType.Repaint)
                _mouseInViewport = scrollRect.Contains(Event.current.mousePosition);

            if (Event.current.type == EventType.Repaint)
            {
                if (hoveredEntry != null && hoveredEntry.Renderers.Count > 0)
                    _session.SetHoveredModule(hoveredEntry.SlotPath, hoveredEntry.Renderers);
                else if (allowClearHover)
                    _session.ClearHoveredModule();
            }
        }

        public WeaponModuleEntry ResolveModuleAtScreenPos(Weapon weapon, GameObject weaponRoot, Camera previewCamera, Vector2 guiMousePos)
        {
            if (weapon == null || weaponRoot == null || previewCamera == null)
                return null;

            EnsureModuleList(weapon);

            if (!StickerPlacer.TryRaycastRenderer(weaponRoot, previewCamera, guiMousePos, out Renderer hitRenderer))
                return null;

            Dictionary<Transform, ResolvedPartInfo> slotLookup = _cachedSlotLookup ?? _materials.BuildSlotLookup(weaponRoot);
            ResolvedPartInfo part = CamoMaterialManager.ResolvePartForTransform(
                hitRenderer.transform,
                weaponRoot.transform,
                slotLookup,
                weapon);

            return FindModuleByPath(part.SlotPath);
        }

        public static string FormatModuleTooltip(WeaponCamoAssignment assignment, TemplateLayerStore templateLayers, WeaponModuleEntry entry)
        {
            if (entry == null)
                return string.Empty;

            ModuleLayerOverride localOv = assignment != null
                ? assignment.GetModuleOverride(entry.SlotPath)
                : ModuleLayerOverride.Auto;

            if (localOv != ModuleLayerOverride.Auto)
                return $"{entry.DisplayName} [{GetOverrideShortLabel(localOv)}]";

            ModuleLayerOverride presetOv = templateLayers != null
                ? templateLayers.GetForPreset(assignment?.PresetId, entry.TemplateId)
                : ModuleLayerOverride.Auto;
            ModuleLayerOverride globalOv = templateLayers != null
                ? templateLayers.Get(entry.TemplateId)
                : ModuleLayerOverride.Auto;

            string stateLabel = presetOv != ModuleLayerOverride.Auto
                ? UiLocale.F("Camo: {0}", "Камо: {0}", GetOverrideShortLabel(presetOv))
                : (globalOv != ModuleLayerOverride.Auto
                    ? UiLocale.F("Global: {0}", "Глоб: {0}", GetOverrideShortLabel(globalOv))
                    : GetAutoSummary(assignment, templateLayers, entry));

            return $"{entry.DisplayName} [{stateLabel}]";
        }

        public bool TryPickFromClick(Weapon weapon, GameObject weaponRoot, Camera previewCamera, Vector2 guiMousePos, out string statusMessage)
        {
            statusMessage = null;
            if (weapon == null || weaponRoot == null || previewCamera == null)
                return false;

            EnsureModuleList(weapon);

            if (!StickerPlacer.TryRaycastRenderer(weaponRoot, previewCamera, guiMousePos, out Renderer hitRenderer))
            {
                statusMessage = UiLocale.T("Missed model: click on a weapon part or press RMB.", "Мимо модели: кликните по детали оружия или нажмите ПКМ.");
                return false;
            }

            Dictionary<Transform, ResolvedPartInfo> slotLookup = _cachedSlotLookup ?? _materials.BuildSlotLookup(weaponRoot);
            ResolvedPartInfo part = CamoMaterialManager.ResolvePartForTransform(
                hitRenderer.transform,
                weaponRoot.transform,
                slotLookup,
                weapon);

            WeaponModuleEntry entry = FindModuleByPath(part.SlotPath);
            if (entry == null)
            {
                statusMessage = UiLocale.T("Selected part has no paintable materials.", "Выбранная деталь не имеет окрашиваемых материалов.");
                return false;
            }

            _pickedSlotPath = entry.SlotPath;
            statusMessage = UiLocale.F("Picked module: {0}", "Выбран модуль: {0}", entry.DisplayName);
            return true;
        }

        private void DrawPickedCard(
            Weapon weapon,
            WeaponCamoAssignment assignment,
            WeaponModuleEntry pickedEntry,
            GUIStyle mutedStyle,
            out bool isHovered,
            out string statusMessage)
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label(UiLocale.F("Picked: {0}", "Выбрано: {0}", pickedEntry.DisplayName));
            if (GUILayout.Button("X", GUILayout.Width(22f), GUILayout.Height(18f)))
                _pickedSlotPath = string.Empty;
            GUILayout.EndHorizontal();

            DrawModuleRow(weapon, assignment, pickedEntry, mutedStyle, isPickedCard: true, out statusMessage);
            GUILayout.EndVertical();

            Rect cardRect = GUILayoutUtility.GetLastRect();
            if (Event.current.type == EventType.Repaint)
                _mouseInPickedCard = cardRect.Contains(Event.current.mousePosition);
            isHovered = _mouseInPickedCard;
        }

        private bool DrawModuleRow(
            Weapon weapon,
            WeaponCamoAssignment assignment,
            WeaponModuleEntry entry,
            GUIStyle mutedStyle,
            bool isPickedCard,
            out string statusMessage)
        {
            statusMessage = null;
            bool changed = false;

            ModuleLayerOverride localOverride = assignment != null
                ? assignment.GetModuleOverride(entry.SlotPath)
                : ModuleLayerOverride.Auto;
            ModuleLayerOverride presetOverride = _templateLayers != null
                ? _templateLayers.GetForPreset(assignment?.PresetId, entry.TemplateId)
                : ModuleLayerOverride.Auto;
            ModuleLayerOverride globalOverride = _templateLayers != null
                ? _templateLayers.Get(entry.TemplateId)
                : ModuleLayerOverride.Auto;

            bool isPickedHighlight = !isPickedCard &&
                                     !string.IsNullOrEmpty(_pickedSlotPath) &&
                                     string.Equals(_pickedSlotPath, entry.SlotPath, StringComparison.OrdinalIgnoreCase);

            GUILayout.BeginVertical(GUI.skin.box);

            if (!isPickedCard)
            {
                string indent = entry.Depth > 1 ? new string(' ', Math.Min(entry.Depth - 1, 4) * 2) + "- " : string.Empty;
                string prefix = isPickedHighlight ? "> " : string.Empty;
                string autoText = presetOverride != ModuleLayerOverride.Auto
                    ? UiLocale.F("Camo: {0}", "Камо: {0}", GetOverrideShortLabel(presetOverride))
                    : (globalOverride != ModuleLayerOverride.Auto
                        ? UiLocale.F("Global: {0}", "Глоб: {0}", GetOverrideShortLabel(globalOverride))
                        : GetAutoSummary(assignment, _templateLayers, entry));

                GUILayout.BeginHorizontal();
                GUILayout.Label($"{prefix}{indent}{entry.DisplayName}", GUILayout.ExpandWidth(true));
                GUILayout.Label(autoText, mutedStyle, GUILayout.ExpandWidth(false));
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            Color prevBg = GUI.backgroundColor;

            changed |= DrawOverrideButton(weapon, assignment, entry, ModuleLayerOverride.Auto, localOverride, presetOverride, globalOverride, UiLocale.T("Auto", "Авто"), ref statusMessage);
            changed |= DrawOverrideButton(weapon, assignment, entry, ModuleLayerOverride.Layer1, localOverride, presetOverride, globalOverride, UiLocale.T("L1", "С1"), ref statusMessage);
            changed |= DrawOverrideButton(weapon, assignment, entry, ModuleLayerOverride.Layer2, localOverride, presetOverride, globalOverride, UiLocale.T("L2", "С2"), ref statusMessage);
            changed |= DrawOverrideButton(weapon, assignment, entry, ModuleLayerOverride.Layer3, localOverride, presetOverride, globalOverride, UiLocale.T("L3", "С3"), ref statusMessage);
            changed |= DrawOverrideButton(weapon, assignment, entry, ModuleLayerOverride.Stock, localOverride, presetOverride, globalOverride, UiLocale.T("Stock", "Сток"), ref statusMessage);

            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            return changed;
        }

        private bool DrawOverrideButton(
            Weapon weapon,
            WeaponCamoAssignment assignment,
            WeaponModuleEntry entry,
            ModuleLayerOverride option,
            ModuleLayerOverride localOverride,
            ModuleLayerOverride presetOverride,
            ModuleLayerOverride globalOverride,
            string label,
            ref string statusMessage)
        {
            if (localOverride != ModuleLayerOverride.Auto && option == localOverride)
            {
                GUI.backgroundColor = new Color(0.85f, 0.55f, 0.15f);
            }
            else if (localOverride == ModuleLayerOverride.Auto && presetOverride != ModuleLayerOverride.Auto && option == presetOverride)
            {
                GUI.backgroundColor = new Color(0.68f, 0.36f, 0.90f);
            }
            else if (localOverride == ModuleLayerOverride.Auto && presetOverride == ModuleLayerOverride.Auto && globalOverride != ModuleLayerOverride.Auto && option == globalOverride)
            {
                GUI.backgroundColor = new Color(0.22f, 0.70f, 0.78f);
            }
            else if (localOverride == ModuleLayerOverride.Auto && presetOverride == ModuleLayerOverride.Auto && globalOverride == ModuleLayerOverride.Auto && option == ModuleLayerOverride.Auto)
            {
                GUI.backgroundColor = new Color(0.35f, 0.65f, 0.85f);
            }
            else
            {
                GUI.backgroundColor = Color.white;
            }

            if (!GUILayout.Button(label, GUILayout.Height(20f)))
                return false;

            if (assignment == null || weapon == null)
                return false;

            bool ctrlHeld = Event.current.control || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            bool shiftHeld = Event.current.shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (ctrlHeld)
            {
                if (_templateLayers == null || string.IsNullOrEmpty(entry.TemplateId) || string.IsNullOrEmpty(assignment.PresetId))
                    return false;

                bool presetChanged = _templateLayers.SetForPreset(assignment.PresetId, entry.TemplateId, option, entry.DisplayName);
                bool clearedLocal = assignment.GetModuleOverride(entry.SlotPath) != ModuleLayerOverride.Auto &&
                                    assignment.SetModuleOverride(entry.SlotPath, ModuleLayerOverride.Auto);
                if (clearedLocal)
                    _store.Set(assignment);

                if (!presetChanged && !clearedLocal)
                    return false;

                _session.MarkIconDirty();
                _materials.RefreshAllLiveWeapons();
                statusMessage = option == ModuleLayerOverride.Auto
                    ? UiLocale.F("Camo rule cleared: {0}", "Правило для камо снято: {0}", entry.DisplayName)
                    : UiLocale.F("This camo - {0}: {1}", "Этот камо - {0}: {1}", entry.DisplayName, GetOverrideShortLabel(option));
                return true;
            }

            if (shiftHeld)
            {
                if (_templateLayers == null || string.IsNullOrEmpty(entry.TemplateId))
                    return false;

                bool tplChanged = _templateLayers.Set(entry.TemplateId, option, entry.DisplayName);
                bool clearedLocal = assignment.GetModuleOverride(entry.SlotPath) != ModuleLayerOverride.Auto &&
                                    assignment.SetModuleOverride(entry.SlotPath, ModuleLayerOverride.Auto);
                if (clearedLocal)
                    _store.Set(assignment);

                if (!tplChanged && !clearedLocal)
                    return false;

                _session.MarkIconDirty();
                _materials.RefreshAllLiveWeapons();
                if (option == ModuleLayerOverride.Auto)
                {
                    statusMessage = UiLocale.F("Global rule cleared: {0}", "Глобальное правило снято: {0}", entry.DisplayName);
                }
                else
                {
                    string baseMsg = UiLocale.F("Global (all camos) {0}: {1}", "Глобально (все камо) {0}: {1}", entry.DisplayName, GetOverrideShortLabel(option));
                    statusMessage = presetOverride != ModuleLayerOverride.Auto
                        ? baseMsg + UiLocale.T(" (overridden by camo rule)", " (перекрыто правилом камо)")
                        : baseMsg;
                }
                return true;
            }

            if (!assignment.SetModuleOverride(entry.SlotPath, option))
                return false;

            _store.Set(assignment);
            _session.MarkIconDirty();
            _materials.RefreshActivePreview();
            statusMessage = $"{entry.DisplayName}: {GetOverrideShortLabel(option)}";
            return true;
        }

        private void EnsureModuleList(Weapon weapon)
        {
            GameObject root = _session.PreviewRootObject;
            int rootId = root != null ? root.GetInstanceID() : 0;
            string weaponId = weapon != null ? weapon.Id : string.Empty;

            if (rootId == 0 || weapon == null)
            {
                _modules.Clear();
                _cachedSlotLookup = null;
                _cachedRootId = 0;
                _cachedWeaponId = string.Empty;
                return;
            }

            if (rootId == _cachedRootId && string.Equals(weaponId, _cachedWeaponId, StringComparison.Ordinal) && _modules.Count > 0)
                return;

            _cachedRootId = rootId;
            _cachedWeaponId = weaponId;
            _cachedSlotLookup = _materials.BuildSlotLookup(root);
            _modules = _materials.BuildModuleList(root, weapon);
        }

        private WeaponModuleEntry FindModuleByPath(string slotPath)
        {
            if (string.IsNullOrEmpty(slotPath))
                return null;

            for (int i = 0; i < _modules.Count; i++)
            {
                if (string.Equals(_modules[i].SlotPath, slotPath, StringComparison.OrdinalIgnoreCase))
                    return _modules[i];
            }
            return null;
        }

        private static string GetAutoSummary(WeaponCamoAssignment assignment, TemplateLayerStore templateLayers, WeaponModuleEntry entry)
        {
            if (entry.Category != AttachmentCategory.Core)
            {
                ModuleLayerOverride catOv = assignment != null
                    ? assignment.GetCategoryOverride(entry.Category)
                    : ModuleLayerOverride.Auto;
                if (catOv == ModuleLayerOverride.Auto && templateLayers != null)
                    catOv = templateLayers.GetEffectiveCategory(entry.Category, assignment?.PresetId);

                if (catOv != ModuleLayerOverride.Auto)
                    return UiLocale.F("Cat: {0}", "Кат: {0}", GetOverrideShortLabel(catOv));
            }

            if (entry.AutoLayer == PaintLayer.None)
                return UiLocale.T("Auto: Stock", "Авто: Сток");

            return UiLocale.F("Auto: L{0}", "Авто: С{0}", (int)entry.AutoLayer);
        }

        private static string GetOverrideShortLabel(ModuleLayerOverride ov)
        {
            switch (ov)
            {
                case ModuleLayerOverride.Layer1: return UiLocale.T("L1", "С1");
                case ModuleLayerOverride.Layer2: return UiLocale.T("L2", "С2");
                case ModuleLayerOverride.Layer3: return UiLocale.T("L3", "С3");
                case ModuleLayerOverride.Stock: return UiLocale.T("Stock", "Сток");
                default: return UiLocale.T("Auto", "Авто");
            }
        }
    }
}
