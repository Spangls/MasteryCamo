using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BepInEx.Logging;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class CamoPreviewUI : IDisposable
    {
        private enum UiTab
        {
            Camos,
            Modules,
            Stickers,
            Editor
        }

        private enum StickerFilter
        {
            All,
            Presets,
            Custom
        }

        private const int MaxStickerSlots = 8;

        private readonly string _pluginDir;
        private readonly CamoCatalog _catalog;
        private readonly StickerCatalog _stickerCatalog;
        private readonly CamoStore _store;
        private readonly TemplateLayerStore _templateLayers;
        private readonly FavoriteCamoStore _favorites;
        private readonly PreviewSession _session;
        private readonly CamoMaterialManager _materials;
        private readonly CamoShaderProvider _shaderProvider;
        private readonly ProgressionEvaluator _progression;
        private readonly Func<bool> _isEditorEnabled;
        private readonly CamoPresetEditorPanel _editorPanel;
        private readonly CamoModulesPanel _modulesPanel;
        private readonly ManualLogSource _logger;

        private UiTab _activeTab = UiTab.Camos;
        private CamoCategory _selectedCategory = CamoCategory.All;
        private StickerFilter _stickerFilter = StickerFilter.All;
        private string _camoSearchQuery = string.Empty;
        private string _stickerSearchQuery = string.Empty;
        private int _selectedStickerSlot;
        private string _debugStatus = string.Empty;
        private Vector2 _camoScrollPos;
        private float _camoCullTop;
        private Vector2 _stickerScrollPos;

        private bool _isDraggingSticker;
        private Vector2 _lastPickHoverMouse;
        private bool _hasPickHoverSample;
        private WeaponModuleEntry _pickHoveredModule;
        private WeaponCamoAssignment _pendingCommitAssignment;
        private float _pendingCommitAtRealtime;

        private bool _stylesReady;
        private Texture2D _bgTex;
        private Texture2D _cardTex;
        private Texture2D _selectedTex;
        private Texture2D _favoriteBorderTex;
        private Texture2D _tooltipTex;
        private GUIStyle _panelStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _subHeaderStyle;
        private GUIStyle _tileButtonStyle;
        private GUIStyle _tileSelectedStyle;
        private GUIStyle _tooltipStyle;
        private GUIStyle _mutedStyle;
        private GUIStyle _lockBadgeStyle;

        public CamoPreviewUI(
            string pluginDir,
            CamoCatalog catalog,
            StickerCatalog stickerCatalog,
            CamoStore store,
            TemplateLayerStore templateLayers,
            FavoriteCamoStore favorites,
            PreviewSession session,
            CamoMaterialManager materials,
            CamoShaderProvider shaderProvider,
            ProgressionEvaluator progression,
            Func<bool> isEditorEnabled,
            Func<bool> isEditorTooltipsEnabled,
            ManualLogSource logger)
        {
            _pluginDir = pluginDir;
            _catalog = catalog;
            _stickerCatalog = stickerCatalog;
            _store = store;
            _templateLayers = templateLayers;
            _favorites = favorites;
            _session = session;
            _materials = materials;
            _shaderProvider = shaderProvider;
            _progression = progression;
            _isEditorEnabled = isEditorEnabled;
            _editorPanel = new CamoPresetEditorPanel(catalog, materials, session, isEditorTooltipsEnabled);
            _modulesPanel = new CamoModulesPanel(store, templateLayers, session, materials);
            _logger = logger;
            _session.BeforeCloseOrSwitch += OnSessionBeforeCloseOrSwitch;
        }

        private void OnSessionBeforeCloseOrSwitch()
        {
            _isDraggingSticker = false;
            FlushPendingCommit();
        }

        public void Draw()
        {
            if (!_session.IsOpen || _session.CurrentWeapon == null)
            {
                FlushPendingCommit();
                _isDraggingSticker = false;
                _session.IsPointerOverUI = false;
                _session.IsStickerPickMode = false;
                _session.IsModulePickMode = false;
                _session.ClearHoveredModule();
                _editorPanel.ClosePopups();
                return;
            }

            EnsureStyles();

            float rightWidth = Mathf.Clamp(Screen.width * 0.27f, 340f, 440f);
            float rightHeight = Mathf.Max(260f, Screen.height - 260f);
            var rightPanelRect = new Rect(Screen.width - rightWidth - 16f, 56f, rightWidth, rightHeight);

            float leftWidth = Mathf.Clamp(Screen.width * 0.23f, 315f, 380f);
            float leftHeight = Mathf.Clamp(rightHeight * 0.50f, 405f, 470f);
            var leftPanelRect = new Rect(16f, 56f, leftWidth, leftHeight);

            var screenMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);

            Weapon weapon = _session.CurrentWeapon;
            WeaponCamoAssignment currentAssignment = _store.Get(weapon.Id);
            string activePresetId = currentAssignment?.PresetId;
            CamoPreset activePreset = _catalog.FindById(activePresetId);
            string hoveredTooltip = null;

            if (_activeTab == UiTab.Editor && (_isEditorEnabled == null || !_isEditorEnabled()))
                _activeTab = UiTab.Camos;

            if (_activeTab != UiTab.Editor)
                _editorPanel.ClosePopups();
            if (_activeTab != UiTab.Modules)
            {
                _session.IsModulePickMode = false;
                _session.ClearHoveredModule();
            }
            if (_activeTab != UiTab.Stickers)
            {
                _isDraggingSticker = false;
                _session.IsStickerPickMode = false;
            }

            Rect colorPopupRect = _activeTab == UiTab.Editor ? _editorPanel.ColorPickerRect : Rect.zero;
            _session.IsPointerOverUI = IsOverAnyUi(screenMouse, leftPanelRect, rightPanelRect, colorPopupRect);

            // Top-left panel: weapon header, studio light, category toggles, pattern controls, quick tools
            GUILayout.BeginArea(leftPanelRect, _panelStyle);
            GUILayout.BeginVertical();

            DrawHeader(weapon, currentAssignment, activePreset);
            GUILayout.Space(4f);
            DrawLightingModeSelector();
            GUILayout.Space(4f);
            DrawCategoryToggles(currentAssignment);
            DrawTextureScaleSlider(weapon, currentAssignment, activePreset);
            DrawReactivePreviewSlider(activePreset);
            GUILayout.FlexibleSpace();
            DrawLeftToolButtons(weapon);

            GUILayout.EndVertical();
            GUILayout.EndArea();

            // Right workspace panel: mode tabs, main tab body, slim status footer
            GUILayout.BeginArea(rightPanelRect, _panelStyle);
            GUILayout.BeginVertical();

            DrawModeTabs(currentAssignment);
            GUILayout.Space(6f);

            if (_activeTab == UiTab.Camos)
            {
                DrawCamoFilters();
                GUILayout.Space(6f);

                List<CamoPreset> filtered = FilterPresets();
                hoveredTooltip = DrawCamoTileGrid(filtered, rightWidth - 20f, activePresetId);
            }
            else if (_activeTab == UiTab.Modules)
            {
                bool allowClearHover = !(_session.IsModulePickMode && !_session.IsPointerOverUI);
                _modulesPanel.Draw(weapon, currentAssignment, activePreset, _mutedStyle, allowClearHover, out string modStatus);
                if (!string.IsNullOrEmpty(modStatus))
                    _debugStatus = modStatus;
            }
            else if (_activeTab == UiTab.Stickers)
            {
                hoveredTooltip = DrawStickersTab(weapon, currentAssignment, rightWidth - 20f);
            }
            else
            {
                _editorPanel.Draw(activePreset, out string editorStatus, out string editorTooltip);
                if (!string.IsNullOrEmpty(editorStatus))
                    _debugStatus = editorStatus;
                if (!string.IsNullOrEmpty(editorTooltip))
                    hoveredTooltip = editorTooltip;
            }

            GUILayout.Space(4f);
            DrawStatusBar();

            GUILayout.EndVertical();
            GUILayout.EndArea();

            if (_activeTab == UiTab.Editor)
                _editorPanel.DrawPopupOverlay(activePreset, rightPanelRect);

            colorPopupRect = _activeTab == UiTab.Editor ? _editorPanel.ColorPickerRect : Rect.zero;
            bool overAnyUi = IsOverAnyUi(screenMouse, leftPanelRect, rightPanelRect, colorPopupRect);
            _session.IsPointerOverUI = overAnyUi;

            HandleWeaponPickInput(leftPanelRect, rightPanelRect, colorPopupRect, weapon);
            HandleModulePickInput(leftPanelRect, rightPanelRect, colorPopupRect, weapon, ref hoveredTooltip);
            PollPendingSliderCommit();

            if (!string.IsNullOrEmpty(hoveredTooltip))
                DrawHoverTooltip(hoveredTooltip, screenMouse);
        }

        public void Dispose()
        {
            if (_session != null)
                _session.BeforeCloseOrSwitch -= OnSessionBeforeCloseOrSwitch;
            FlushPendingCommit();
            _editorPanel?.Dispose();
            DestroyTex(ref _bgTex);
            DestroyTex(ref _cardTex);
            DestroyTex(ref _selectedTex);
            DestroyTex(ref _favoriteBorderTex);
            DestroyTex(ref _tooltipTex);
            _stylesReady = false;
        }

        private static bool IsOverAnyUi(Vector2 pos, Rect leftPanelRect, Rect rightPanelRect, Rect popupRect)
        {
            return leftPanelRect.Contains(pos) ||
                   rightPanelRect.Contains(pos) ||
                   (popupRect.width > 0f && popupRect.height > 0f && popupRect.Contains(pos));
        }

        private void DrawHeader(Weapon weapon, WeaponCamoAssignment assignment, CamoPreset activePreset)
        {
            string weaponName = weapon.ShortName.Localized(null);
            if (string.IsNullOrEmpty(weaponName))
                weaponName = weapon.ShortName;

            GUILayout.Label($"MASTERY CAMO: {weaponName}", _headerStyle);

            int stickerCount = CountActiveStickers(assignment);
            string camoLabel = activePreset != null ? activePreset.Name : UiLocale.T("Stock", "Сток");
            string statusText = stickerCount > 0
                ? UiLocale.F("Selected: {0} + {1} st.", "Выбрано: {0} + {1} накл.", camoLabel, stickerCount)
                : UiLocale.F("Selected: {0}", "Выбрано: {0}", camoLabel);

            GUILayout.BeginHorizontal();
            GUILayout.Label(statusText, _subHeaderStyle);
            GUILayout.FlexibleSpace();

            if (activePreset != null && GUILayout.Button(UiLocale.T("No camo", "Без камо"), GUILayout.Width(72f), GUILayout.Height(24f)))
                ClearCamoOnly(weapon.Id);

            bool hasAny = assignment != null && assignment.HasAnyEffect;
            GUI.enabled = hasAny;
            if (GUILayout.Button(UiLocale.T("Reset", "Сброс"), GUILayout.Width(64f), GUILayout.Height(24f)))
            {
                _pendingCommitAssignment = null;
                _isDraggingSticker = false;
                if (_store.Clear(weapon.Id))
                {
                    _session.MarkIconDirty();
                    _materials.RefreshActivePreview();
                }
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private void DrawLightingModeSelector()
        {
            PreviewLightingMode current = _session.LightingMode;
            Color prevBg = GUI.backgroundColor;

            GUILayout.BeginHorizontal();
            GUILayout.Label(UiLocale.T("Light:", "Свет:"), GUILayout.Width(44f));

            DrawLightingButton(PreviewLightingMode.Stock, current, UiLocale.T("Stock", "Сток"));
            DrawLightingButton(PreviewLightingMode.Studio, current, UiLocale.T("Studio", "Студия"));

            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();
        }

        private void DrawLightingButton(PreviewLightingMode mode, PreviewLightingMode current, string label)
        {
            GUI.backgroundColor = current == mode ? new Color(0.85f, 0.55f, 0.15f) : Color.white;
            if (GUILayout.Button(label, GUILayout.Height(22f)) && current != mode)
                _session.SetLightingMode(mode);
        }

        private void DrawModeTabs(WeaponCamoAssignment assignment)
        {
            int stickerCount = CountActiveStickers(assignment);
            int overrideCount = assignment?.ModuleOverrides != null ? assignment.ModuleOverrides.Count : 0;
            bool editorEnabled = _isEditorEnabled != null && _isEditorEnabled();

            GUILayout.BeginHorizontal();
            Color prevBg = GUI.backgroundColor;

            GUI.backgroundColor = _activeTab == UiTab.Camos ? new Color(0.85f, 0.55f, 0.15f) : Color.white;
            string camosLabel = editorEnabled ? UiLocale.T("Camo", "Камо") : UiLocale.T("Camos", "Камуфляжи");
            if (GUILayout.Button(camosLabel, GUILayout.Height(26f)))
            {
                FlushPendingCommit();
                _activeTab = UiTab.Camos;
            }

            GUI.backgroundColor = _activeTab == UiTab.Modules ? new Color(0.85f, 0.55f, 0.15f) : Color.white;
            string partsBase = UiLocale.T("Parts", "Модули");
            string partsLabel = overrideCount > 0 ? $"{partsBase} ({overrideCount})" : partsBase;
            if (GUILayout.Button(partsLabel, GUILayout.Height(26f)))
            {
                FlushPendingCommit();
                _activeTab = UiTab.Modules;
            }

            GUI.backgroundColor = _activeTab == UiTab.Stickers ? new Color(0.85f, 0.55f, 0.15f) : Color.white;
            string stickersLabel = editorEnabled
                ? UiLocale.F("Stick. ({0})", "Накл. ({0})", stickerCount)
                : UiLocale.F("Stickers ({0}/{1})", "Наклейки ({0}/{1})", stickerCount, MaxStickerSlots);
            if (GUILayout.Button(stickersLabel, GUILayout.Height(26f)))
                _activeTab = UiTab.Stickers;

            if (editorEnabled)
            {
                GUI.backgroundColor = _activeTab == UiTab.Editor ? new Color(0.85f, 0.55f, 0.15f) : Color.white;
                if (GUILayout.Button(UiLocale.T("Editor", "Редактор"), GUILayout.Width(68f), GUILayout.Height(26f)))
                {
                    FlushPendingCommit();
                    _activeTab = UiTab.Editor;
                }
            }

            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();
        }

        private void DrawCategoryToggles(WeaponCamoAssignment assignment)
        {
            if (assignment == null || !assignment.HasAnyEffect)
                return;

            GUILayout.Label(
                UiLocale.T("LMB=gun | Ctrl=camo | Shift=all", "ЛКМ=ствол | Ctrl=камо | Shift=все"),
                _mutedStyle);

            DrawCategoryLayerRow(assignment, AttachmentCategory.Optic, UiLocale.T("Optics", "Оптика"));
            DrawCategoryLayerRow(assignment, AttachmentCategory.Muzzle, UiLocale.T("Muzzle", "Дульник"));
            DrawCategoryLayerRow(assignment, AttachmentCategory.Magazine, UiLocale.T("Magazine", "Магазин"));
            DrawCategoryLayerRow(assignment, AttachmentCategory.Tactical, UiLocale.T("Tactical", "Тактика"));
            DrawCategoryLayerRow(assignment, AttachmentCategory.Foregrip, UiLocale.T("Foregrip", "Рукоятка"));
        }

        private void DrawCategoryLayerRow(WeaponCamoAssignment assignment, AttachmentCategory category, string label)
        {
            ModuleLayerOverride localOv = assignment.GetCategoryOverride(category);
            ModuleLayerOverride presetOv = _templateLayers != null
                ? _templateLayers.GetCategoryForPreset(assignment.PresetId, category)
                : ModuleLayerOverride.Auto;
            ModuleLayerOverride globalOv = _templateLayers != null
                ? _templateLayers.GetCategory(category)
                : ModuleLayerOverride.Auto;

            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(64f));

            Color prevBg = GUI.backgroundColor;
            DrawCategoryOverrideButton(assignment, category, label, ModuleLayerOverride.Auto, localOv, presetOv, globalOv, UiLocale.T("Auto", "Авто"));
            DrawCategoryOverrideButton(assignment, category, label, ModuleLayerOverride.Layer1, localOv, presetOv, globalOv, UiLocale.T("L1", "С1"));
            DrawCategoryOverrideButton(assignment, category, label, ModuleLayerOverride.Layer2, localOv, presetOv, globalOv, UiLocale.T("L2", "С2"));
            DrawCategoryOverrideButton(assignment, category, label, ModuleLayerOverride.Layer3, localOv, presetOv, globalOv, UiLocale.T("L3", "С3"));
            DrawCategoryOverrideButton(assignment, category, label, ModuleLayerOverride.Stock, localOv, presetOv, globalOv, UiLocale.T("Stock", "Сток"));
            GUI.backgroundColor = prevBg;

            GUILayout.EndHorizontal();
        }

        private void DrawCategoryOverrideButton(
            WeaponCamoAssignment assignment,
            AttachmentCategory category,
            string categoryLabel,
            ModuleLayerOverride option,
            ModuleLayerOverride localOv,
            ModuleLayerOverride presetOv,
            ModuleLayerOverride globalOv,
            string btnLabel)
        {
            if (localOv != ModuleLayerOverride.Auto && option == localOv)
                GUI.backgroundColor = new Color(0.85f, 0.55f, 0.15f);
            else if (localOv == ModuleLayerOverride.Auto && presetOv != ModuleLayerOverride.Auto && option == presetOv)
                GUI.backgroundColor = new Color(0.68f, 0.36f, 0.90f);
            else if (localOv == ModuleLayerOverride.Auto && presetOv == ModuleLayerOverride.Auto && globalOv != ModuleLayerOverride.Auto && option == globalOv)
                GUI.backgroundColor = new Color(0.22f, 0.70f, 0.78f);
            else if (localOv == ModuleLayerOverride.Auto && presetOv == ModuleLayerOverride.Auto && globalOv == ModuleLayerOverride.Auto && option == ModuleLayerOverride.Auto)
                GUI.backgroundColor = new Color(0.35f, 0.65f, 0.85f);
            else
                GUI.backgroundColor = Color.white;

            if (!GUILayout.Button(btnLabel, GUILayout.Height(19f)))
                return;

            bool ctrlHeld = Event.current.control || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            bool shiftHeld = Event.current.shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (ctrlHeld)
            {
                if (_templateLayers == null || string.IsNullOrEmpty(assignment.PresetId))
                    return;

                bool presetChanged = _templateLayers.SetCategoryForPreset(assignment.PresetId, category, option);
                bool clearedLocal = assignment.GetCategoryOverride(category) != ModuleLayerOverride.Auto &&
                                    assignment.SetCategoryOverride(category, ModuleLayerOverride.Auto);
                if (clearedLocal)
                {
                    _pendingCommitAssignment = null;
                    _store.Set(assignment);
                }

                if (!presetChanged && !clearedLocal)
                    return;

                _session.MarkIconDirty();
                _materials.RefreshAllLiveWeapons();
                _debugStatus = option == ModuleLayerOverride.Auto
                    ? UiLocale.F("Camo category cleared: {0}", "Правило категории для камо снято: {0}", categoryLabel)
                    : UiLocale.F("This camo - {0}: {1}", "Этот камо - {0}: {1}", categoryLabel, btnLabel);
                return;
            }

            if (shiftHeld)
            {
                if (_templateLayers == null)
                    return;

                bool globalChanged = _templateLayers.SetCategory(category, option);
                bool clearedLocal = assignment.GetCategoryOverride(category) != ModuleLayerOverride.Auto &&
                                    assignment.SetCategoryOverride(category, ModuleLayerOverride.Auto);
                if (clearedLocal)
                {
                    _pendingCommitAssignment = null;
                    _store.Set(assignment);
                }

                if (!globalChanged && !clearedLocal)
                    return;

                _session.MarkIconDirty();
                _materials.RefreshAllLiveWeapons();
                if (option == ModuleLayerOverride.Auto)
                {
                    _debugStatus = UiLocale.F("Global category cleared: {0}", "Глобальное правило категории снято: {0}", categoryLabel);
                }
                else
                {
                    string baseMsg = UiLocale.F("Global (all camos) {0}: {1}", "Глобально (все камо) {0}: {1}", categoryLabel, btnLabel);
                    _debugStatus = presetOv != ModuleLayerOverride.Auto
                        ? baseMsg + UiLocale.T(" (overridden by camo rule)", " (перекрыто правилом камо)")
                        : baseMsg;
                }
                return;
            }

            if (!assignment.SetCategoryOverride(category, option))
                return;

            _pendingCommitAssignment = null;
            _store.Set(assignment);
            _session.MarkIconDirty();
            _materials.RefreshActivePreview();
            _debugStatus = $"{categoryLabel}: {btnLabel}";
        }

        private void DrawTextureScaleSlider(Weapon weapon, WeaponCamoAssignment assignment, CamoPreset preset)
        {
            if (assignment == null || !HasTextureLayer(preset))
                return;

            float currentScale = assignment.TextureScale > 0.05f ? Mathf.Clamp(assignment.TextureScale, 0.25f, 6.0f) : 1.0f;
            int rotationSteps = assignment.TextureRotationSteps & 3;
            bool immediateSave = false;
            bool deferredSave = false;

            GUILayout.Space(2f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(UiLocale.F("Scale: {0:0.00}x", "Масштаб: {0:0.00}x", currentScale), GUILayout.Width(96f));
            float nextRaw = GUILayout.HorizontalSlider(currentScale, 0.25f, 6.0f);
            float nextScale = Mathf.Round(nextRaw * 20f) / 20f;
            bool resetScale = GUILayout.Button("1x", GUILayout.Width(32f), GUILayout.Height(18f));
            if (resetScale)
                nextScale = 1.0f;
            if (GUILayout.Button($"↻ {rotationSteps * 90}°", GUILayout.Width(58f), GUILayout.Height(18f)))
            {
                assignment.TextureRotationSteps = (rotationSteps + 1) & 3;
                immediateSave = true;
            }
            GUILayout.EndHorizontal();

            if (resetScale)
            {
                if (Mathf.Abs(currentScale - 1.0f) >= 0.005f)
                {
                    assignment.TextureScale = 1.0f;
                    immediateSave = true;
                }
            }
            else if (Mathf.Abs(nextScale - currentScale) >= 0.04f)
            {
                assignment.TextureScale = nextScale;
                deferredSave = true;
            }

            if (immediateSave)
            {
                _pendingCommitAssignment = null;
                _store.Set(assignment);
                _session.MarkIconDirty();
                if (!_materials.UpdatePatternTransformLive(weapon))
                    _materials.RefreshActivePreview();
            }
            else if (deferredSave)
            {
                _store.SetMemoryOnly(assignment);
                _pendingCommitAssignment = assignment;
                _pendingCommitAtRealtime = Time.realtimeSinceStartup + 0.35f;
                if (!_materials.UpdatePatternTransformLive(weapon))
                    _materials.RefreshActivePreview();
            }

            float curX = Mathf.Clamp01(assignment.TextureOffsetX);
            float curY = Mathf.Clamp01(assignment.TextureOffsetY);

            GUILayout.Space(2f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(UiLocale.T("Offset X:", "Сдвиг X:"), GUILayout.Width(58f));
            float nextX = Mathf.Round(GUILayout.HorizontalSlider(curX, 0f, 1f) * 100f) / 100f;
            GUILayout.Label("Y:", GUILayout.Width(16f));
            float nextY = Mathf.Round(GUILayout.HorizontalSlider(curY, 0f, 1f) * 100f) / 100f;
            bool resetOffset = GUILayout.Button("0", GUILayout.Width(24f), GUILayout.Height(18f));
            GUILayout.EndHorizontal();

            if (resetOffset)
            {
                if (Mathf.Abs(curX) >= 0.005f || Mathf.Abs(curY) >= 0.005f)
                {
                    assignment.TextureOffsetX = 0f;
                    assignment.TextureOffsetY = 0f;
                    _pendingCommitAssignment = null;
                    _store.Set(assignment);
                    _session.MarkIconDirty();
                    if (!_materials.UpdatePatternTransformLive(weapon))
                        _materials.RefreshActivePreview();
                }
            }
            else if (Mathf.Abs(nextX - curX) >= 0.005f || Mathf.Abs(nextY - curY) >= 0.005f)
            {
                assignment.TextureOffsetX = nextX;
                assignment.TextureOffsetY = nextY;
                _store.SetMemoryOnly(assignment);
                _pendingCommitAssignment = assignment;
                _pendingCommitAtRealtime = Time.realtimeSinceStartup + 0.35f;
                if (!_materials.UpdatePatternTransformLive(weapon))
                    _materials.RefreshActivePreview();
            }
        }

        private void DrawReactivePreviewSlider(CamoPreset preset)
        {
            if (_shaderProvider == null || !_shaderProvider.IsAvailable || !CamoMaterialManager.SupportsReactivity(preset))
            {
                if (_materials.PreviewReactiveLevel > 0.001f)
                    _materials.SetPreviewReactiveLevel(0f);
                return;
            }

            float maxReactive = Mathf.Clamp(Plugin.Instance?.MaxReactiveLevel?.Value ?? 2.0f, 0.5f, 2.5f);
            float current = _materials.PreviewReactiveLevel;
            if (current > maxReactive)
            {
                current = maxReactive;
                _materials.SetPreviewReactiveLevel(maxReactive);
            }

            GUILayout.Space(2f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(UiLocale.F("Reactivity: {0:0.00}", "Реактивность: {0:0.00}", current), GUILayout.Width(106f));
            float next = Mathf.Round(GUILayout.HorizontalSlider(current, 0f, maxReactive) * 20f) / 20f;
            if (GUILayout.Button("0", GUILayout.Width(28f), GUILayout.Height(18f)))
                next = 0f;
            GUILayout.EndHorizontal();

            if (Mathf.Abs(next - current) >= 0.04f)
                _materials.SetPreviewReactiveLevel(next);
        }

        private static bool HasTextureLayer(CamoPreset preset)
        {
            if (preset == null)
                return false;

            return (preset.Mastery != null && preset.Mastery.Mode > 0) ||
                   !string.IsNullOrWhiteSpace(preset.Layer1?.TexturePath) ||
                   !string.IsNullOrWhiteSpace(preset.Layer2?.TexturePath) ||
                   !string.IsNullOrWhiteSpace(preset.Layer3?.TexturePath);
        }

        private void DrawCamoFilters()
        {
            DrawCategoryRow(CamoCategory.All, CamoCategory.Mastery, CamoCategory.Unique, CamoCategory.Event);
            GUILayout.Space(2f);
            DrawCategoryRow(CamoCategory.Spray, CamoCategory.Flora, CamoCategory.Digital, CamoCategory.Splinter, CamoCategory.Stripes);
            GUILayout.Space(2f);
            DrawCategoryRow(CamoCategory.Topo, CamoCategory.Tiger, CamoCategory.Special, CamoCategory.Solid);

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(UiLocale.T("Search:", "Поиск:"), GUILayout.Width(52f));
            _camoSearchQuery = GUILayout.TextField(_camoSearchQuery ?? string.Empty);
            if (!string.IsNullOrEmpty(_camoSearchQuery) && GUILayout.Button("X", GUILayout.Width(24f)))
                _camoSearchQuery = string.Empty;
            GUILayout.EndHorizontal();
        }

        private void DrawCategoryRow(params CamoCategory[] categories)
        {
            GUILayout.BeginHorizontal();
            foreach (CamoCategory cat in categories)
            {
                bool active = _selectedCategory == cat;
                Color prevBg = GUI.backgroundColor;
                GUI.backgroundColor = active ? new Color(0.85f, 0.55f, 0.15f) : Color.white;
                if (GUILayout.Button(GetCategoryLabel(cat), GUILayout.Height(22f)))
                {
                    _selectedCategory = cat;
                    _camoScrollPos.y = 0f;
                }
                GUI.backgroundColor = prevBg;
            }
            GUILayout.EndHorizontal();
        }

        private List<CamoPreset> FilterPresets()
        {
            IEnumerable<CamoPreset> query = _catalog.Presets.Where(p => !_catalog.IsHidden(p.Id));
            if (_selectedCategory != CamoCategory.All)
                query = query.Where(p => p.Category == _selectedCategory);

            if (!string.IsNullOrWhiteSpace(_camoSearchQuery))
            {
                string term = _searchTrimmed(_camoSearchQuery);
                query = query.Where(p =>
                    (p.Name != null && p.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (p.Id != null && p.Id.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (!string.IsNullOrEmpty(p.SourcePack) && p.SourcePack.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0));
            }

            if (_favorites != null && _favorites.Count > 0)
                query = query.OrderByDescending(p => _favorites.IsFavorite(p.Id));

            return query.ToList();
        }

        private static string _searchTrimmed(string value) => value.Trim();

        private string DrawCamoTileGrid(List<CamoPreset> presets, float innerWidth, string activePresetId)
        {
            string hoveredTooltip = null;
            const int columns = 3;
            const float spacing = 8f;
            float tileSize = Mathf.Floor((innerWidth - 22f - spacing * (columns - 1)) / columns);
            tileSize = Mathf.Clamp(tileSize, 76f, 118f);

            int rows = Mathf.Max(1, Mathf.CeilToInt(presets.Count / (float)columns));
            float contentHeight = rows * (tileSize + spacing) + 8f;

            Rect viewRect = GUILayoutUtility.GetRect(innerWidth, 100f, GUILayout.ExpandHeight(true));
            var contentRect = new Rect(0f, 0f, viewRect.width - 18f, contentHeight);
            bool mouseInViewport = viewRect.Contains(Event.current.mousePosition);

            _camoScrollPos = GUI.BeginScrollView(viewRect, _camoScrollPos, contentRect);
            if (Event.current.type == EventType.Layout)
                _camoCullTop = _camoScrollPos.y;

            if (presets.Count == 0)
            {
                GUI.Label(new Rect(8f, 8f, contentRect.width - 16f, 30f), UiLocale.T("Nothing found.", "Ничего не найдено."), _mutedStyle);
            }
            else
            {
                float visibleMinY = _camoCullTop - tileSize;
                float visibleMaxY = _camoCullTop + viewRect.height + tileSize;

                for (int i = 0; i < presets.Count; i++)
                {
                    int col = i % columns;
                    int row = i / columns;
                    var tileRect = new Rect(col * (tileSize + spacing), row * (tileSize + spacing), tileSize, tileSize);
                    if (tileRect.yMax < visibleMinY || tileRect.y > visibleMaxY)
                        continue;

                    CamoPreset preset = presets[i];
                    bool isSelected = string.Equals(preset.Id, activePresetId, StringComparison.OrdinalIgnoreCase);
                    bool isFavorite = _favorites != null && _favorites.IsFavorite(preset.Id);
                    Texture2D thumb = _catalog.GetThumbnail(preset.Id);
                    UnlockResult unlock = _progression != null
                        ? _progression.Evaluate(preset, _session.CurrentWeapon, _session.ActiveProfile)
                        : new UnlockResult { IsUnlocked = true, TooltipDetail = string.Empty };

                    Event ev = Event.current;
                    if (mouseInViewport && ev.type == EventType.MouseDown && ev.button == 1 && tileRect.Contains(ev.mousePosition))
                    {
                        if (_favorites != null)
                        {
                            bool nowFavorite = _favorites.Toggle(preset.Id);
                            _debugStatus = nowFavorite
                                ? UiLocale.F("Added to favorites: {0}", "Добавлено в избранное: {0}", preset.Name)
                                : UiLocale.F("Removed from favorites: {0}", "Убрано из избранного: {0}", preset.Name);
                        }
                        ev.Use();
                    }

                    Color prevColor = GUI.color;
                    if (!unlock.IsUnlocked)
                        GUI.color = new Color(0.55f, 0.55f, 0.58f, 0.85f);

                    if (GUI.Button(tileRect, GUIContent.none, isSelected ? _tileSelectedStyle : _tileButtonStyle) && ev.button == 0)
                    {
                        if (unlock.IsUnlocked)
                        {
                            SelectPreset(preset);
                        }
                        else
                        {
                            _debugStatus = string.IsNullOrEmpty(unlock.TooltipDetail)
                                ? UiLocale.F("Locked: {0}", "Закрыто: {0}", preset.Name)
                                : UiLocale.F("Locked: {0}", "Закрыто: {0}", unlock.TooltipDetail);
                        }
                    }

                    if (thumb != null)
                    {
                        var imgRect = new Rect(tileRect.x + 4f, tileRect.y + 4f, tileRect.width - 8f, tileRect.height - 8f);
                        GUI.DrawTexture(imgRect, thumb, ScaleMode.ScaleAndCrop);
                    }

                    GUI.color = prevColor;

                    if (isFavorite && !isSelected && _favoriteBorderTex != null)
                    {
                        GUI.DrawTexture(new Rect(tileRect.x + 2f, tileRect.y + 2f, tileRect.width - 4f, 2f), _favoriteBorderTex);
                        GUI.DrawTexture(new Rect(tileRect.x + 2f, tileRect.yMax - 4f, tileRect.width - 4f, 2f), _favoriteBorderTex);
                        GUI.DrawTexture(new Rect(tileRect.x + 2f, tileRect.y + 4f, 2f, tileRect.height - 8f), _favoriteBorderTex);
                        GUI.DrawTexture(new Rect(tileRect.xMax - 4f, tileRect.y + 4f, 2f, tileRect.height - 8f), _favoriteBorderTex);
                    }

                    if (!unlock.IsUnlocked)
                    {
                        var badgeRect = new Rect(tileRect.x + 4f, tileRect.y + tileRect.height - 22f, tileRect.width - 8f, 18f);
                        GUI.Box(badgeRect, UiLocale.T("LOCKED", "ЗАКРЫТО"), _lockBadgeStyle);
                    }

                    if (mouseInViewport && tileRect.Contains(ev.mousePosition))
                    {
                        string favTag = isFavorite ? UiLocale.T(" [Favorite]", " [Избранное]") : string.Empty;
                        string packSuffix = string.IsNullOrEmpty(preset.SourcePack) ? string.Empty : $" / {preset.SourcePack}";
                        string desc = string.IsNullOrWhiteSpace(preset.Description) ? string.Empty : $"\n{preset.Description}";
                        string lockLine = !string.IsNullOrEmpty(unlock.TooltipDetail)
                            ? (unlock.IsUnlocked
                                ? $"\n{UiLocale.T("[Unlocked]", "[Открыто]")} {unlock.TooltipDetail}"
                                : $"\n{UiLocale.T("[LOCKED]", "[ЗАКРЫТО]")} {unlock.TooltipDetail}")
                            : string.Empty;
                        string favHint = isFavorite
                            ? UiLocale.T("\nRMB: remove from favorites", "\nПКМ: убрать из избранного")
                            : UiLocale.T("\nRMB: add to favorites", "\nПКМ: в избранное");
                        hoveredTooltip = $"{preset.Name}{favTag} [{preset.Category}{packSuffix}]{desc}{lockLine}{favHint}";
                    }
                }
            }

            GUI.EndScrollView();
            return hoveredTooltip;
        }

        private string DrawStickersTab(Weapon weapon, WeaponCamoAssignment assignment, float innerWidth)
        {
            if (_shaderProvider == null || !_shaderProvider.IsAvailable)
            {
                GUILayout.Label(UiLocale.T("Stickers require MasteryUberCamo shader bundle.", "Наклейки требуют MasteryUberCamo shader bundle."), _mutedStyle);
                return null;
            }

            Color prevBg = GUI.backgroundColor;
            for (int rowStart = 0; rowStart < MaxStickerSlots; rowStart += 4)
            {
                GUILayout.BeginHorizontal();
                for (int i = rowStart; i < rowStart + 4 && i < MaxStickerSlots; i++)
                {
                    StickerSlotConfig slotCfg = (assignment?.Stickers != null && i < assignment.Stickers.Count) ? assignment.Stickers[i] : null;
                    bool hasSticker = slotCfg != null && !string.IsNullOrEmpty(slotCfg.StickerId);
                    bool selected = _selectedStickerSlot == i;

                    GUI.backgroundColor = selected
                        ? new Color(0.85f, 0.55f, 0.15f)
                        : (hasSticker ? new Color(0.35f, 0.65f, 0.85f) : Color.white);

                    string label = hasSticker
                        ? UiLocale.F("Slot {0} *", "Слот {0} *", i + 1)
                        : UiLocale.F("Slot {0}", "Слот {0}", i + 1);
                    if (GUILayout.Button(label, GUILayout.Height(22f)))
                        _selectedStickerSlot = i;
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(2f);
            }
            GUI.backgroundColor = prevBg;

            GUILayout.Space(2f);
            StickerSlotConfig activeSlot = (assignment?.Stickers != null && _selectedStickerSlot < assignment.Stickers.Count)
                ? assignment.Stickers[_selectedStickerSlot]
                : null;
            bool slotOccupied = activeSlot != null && !string.IsNullOrEmpty(activeSlot.StickerId);

            GUILayout.BeginHorizontal();
            GUI.backgroundColor = _session.IsStickerPickMode ? new Color(0.25f, 0.85f, 0.45f) : Color.white;
            string pickLabel = _session.IsStickerPickMode
                ? UiLocale.T("Click/drag: ON (RMB)", "Клик/удержание: ВКЛ (ПКМ)")
                : UiLocale.T("Place by click", "Разместить кликом");
            if (GUILayout.Button(pickLabel, GUILayout.Height(24f)))
            {
                _session.IsStickerPickMode = !_session.IsStickerPickMode;
                if (!_session.IsStickerPickMode)
                    _isDraggingSticker = false;
            }
            GUI.backgroundColor = prevBg;

            GUI.enabled = slotOccupied;
            if (GUILayout.Button(UiLocale.T("Remove", "Убрать"), GUILayout.Width(76f), GUILayout.Height(24f)))
                ClearStickerSlot(weapon, _selectedStickerSlot);
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            if (slotOccupied)
                DrawActiveStickerControls(weapon, assignment, activeSlot);

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = _stickerFilter == StickerFilter.All ? new Color(0.85f, 0.55f, 0.15f) : Color.white;
            if (GUILayout.Button(UiLocale.T("All", "Все"), GUILayout.Height(22f)))
            {
                _stickerFilter = StickerFilter.All;
                _stickerScrollPos.y = 0f;
            }
            GUI.backgroundColor = _stickerFilter == StickerFilter.Presets ? new Color(0.85f, 0.55f, 0.15f) : Color.white;
            if (GUILayout.Button(UiLocale.T("Presets", "Пресеты"), GUILayout.Height(22f)))
            {
                _stickerFilter = StickerFilter.Presets;
                _stickerScrollPos.y = 0f;
            }
            GUI.backgroundColor = _stickerFilter == StickerFilter.Custom ? new Color(0.85f, 0.55f, 0.15f) : Color.white;
            if (GUILayout.Button(UiLocale.T("Custom", "Свои"), GUILayout.Height(22f)))
            {
                _stickerFilter = StickerFilter.Custom;
                _stickerScrollPos.y = 0f;
            }
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            GUILayout.Space(3f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(UiLocale.T("Folder (Custom)", "Папка (Свои)"), GUILayout.Height(22f)))
                OpenStickersFolder();
            if (GUILayout.Button(UiLocale.T("Reload list", "Обновить список"), GUILayout.Height(22f)))
                ReloadStickersFromUi();
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(UiLocale.T("Search:", "Поиск:"), GUILayout.Width(52f));
            _stickerSearchQuery = GUILayout.TextField(_stickerSearchQuery ?? string.Empty);
            if (!string.IsNullOrEmpty(_stickerSearchQuery) && GUILayout.Button("X", GUILayout.Width(24f)))
                _stickerSearchQuery = string.Empty;
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            return DrawStickerTileGrid(weapon, FilterStickers(), innerWidth, activeSlot?.StickerId);
        }

        private void DrawActiveStickerControls(Weapon weapon, WeaponCamoAssignment assignment, StickerSlotConfig slot)
        {
            GUILayout.Space(4f);
            bool liveChanged = false;
            bool immediateSave = false;

            float scale = Mathf.Clamp(slot.Scale, 0.015f, 0.22f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(UiLocale.F("Size: {0:0.0} cm", "Размер: {0:0.0} см", scale * 100f), GUILayout.Width(104f));
            float nextScale = Mathf.Round(GUILayout.HorizontalSlider(scale, 0.015f, 0.22f) * 200f) / 200f;
            GUILayout.EndHorizontal();
            if (Mathf.Abs(nextScale - scale) >= 0.004f)
            {
                slot.Scale = nextScale;
                liveChanged = true;
            }

            float rot = Mathf.Clamp(slot.RotationDeg, -180f, 180f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(UiLocale.F("Rotation: {0:0}°", "Поворот: {0:0}°", rot), GUILayout.Width(104f));
            float nextRot = Mathf.Round(GUILayout.HorizontalSlider(rot, -180f, 180f));
            if (GUILayout.Button("0°", GUILayout.Width(30f), GUILayout.Height(18f)))
            {
                nextRot = 0f;
                immediateSave = true;
            }
            GUILayout.EndHorizontal();
            if (Mathf.Abs(nextRot - rot) >= 1f)
            {
                slot.RotationDeg = nextRot;
                liveChanged = true;
            }

            float opacity = Mathf.Clamp(slot.Opacity, 0.10f, 1.0f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(UiLocale.F("Opacity: {0:0}%", "Прозр.: {0:0}%", opacity * 100f), GUILayout.Width(104f));
            float nextOpacity = Mathf.Round(GUILayout.HorizontalSlider(opacity, 0.10f, 1.0f) * 20f) / 20f;
            GUILayout.EndHorizontal();
            if (Mathf.Abs(nextOpacity - opacity) >= 0.04f)
            {
                slot.Opacity = nextOpacity;
                liveChanged = true;
            }

            GUILayout.BeginHorizontal();
            bool nextMirror = GUILayout.Toggle(slot.MirrorOppositeSide, UiLocale.T("Mirror both sides", "На обе стороны"), GUILayout.Width(134f));
            if (nextMirror != slot.MirrorOppositeSide)
            {
                slot.MirrorOppositeSide = nextMirror;
                slot.Depth = StickerPlacer.ComputeAutoDepth(_session.PreviewRootObject, new Vector3(slot.DirX, slot.DirY, slot.DirZ));
                liveChanged = true;
                immediateSave = true;
            }

            const float nudgeStep = 0.006f;
            GUILayout.Label(UiLocale.T("Move:", "Сдвиг:"), GUILayout.Width(44f));
            if (GUILayout.Button("<", GUILayout.Height(20f))) { StickerPlacer.ApplyNudge(slot, -nudgeStep, 0f); liveChanged = true; immediateSave = true; }
            if (GUILayout.Button(">", GUILayout.Height(20f))) { StickerPlacer.ApplyNudge(slot, nudgeStep, 0f); liveChanged = true; immediateSave = true; }
            if (GUILayout.Button("^", GUILayout.Height(20f))) { StickerPlacer.ApplyNudge(slot, 0f, nudgeStep); liveChanged = true; immediateSave = true; }
            if (GUILayout.Button("v", GUILayout.Height(20f))) { StickerPlacer.ApplyNudge(slot, 0f, -nudgeStep); liveChanged = true; immediateSave = true; }
            GUILayout.EndHorizontal();

            if (liveChanged)
            {
                _materials.UpdateStickersLive(weapon);
                if (immediateSave)
                {
                    _pendingCommitAssignment = null;
                    _store.Set(assignment);
                    _session.MarkIconDirty();
                }
                else
                {
                    _pendingCommitAssignment = assignment;
                    _pendingCommitAtRealtime = Time.realtimeSinceStartup + 0.25f;
                }
            }
        }

        private List<StickerInfo> FilterStickers()
        {
            if (_stickerCatalog == null)
                return new List<StickerInfo>();

            IEnumerable<StickerInfo> query = _stickerCatalog.Stickers;
            if (_stickerFilter == StickerFilter.Presets)
                query = query.Where(s => !s.IsCustom);
            else if (_stickerFilter == StickerFilter.Custom)
                query = query.Where(s => s.IsCustom);

            if (!string.IsNullOrWhiteSpace(_stickerSearchQuery))
            {
                string term = _stickerSearchQuery.Trim();
                query = query.Where(s =>
                    (s.DisplayName != null && s.DisplayName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (s.Id != null && s.Id.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0));
            }
            return query.ToList();
        }

        private string DrawStickerTileGrid(Weapon weapon, List<StickerInfo> stickers, float innerWidth, string activeStickerId)
        {
            string hoveredTooltip = null;
            const int columns = 3;
            const float spacing = 8f;
            float tileSize = Mathf.Floor((innerWidth - 22f - spacing * (columns - 1)) / columns);
            tileSize = Mathf.Clamp(tileSize, 72f, 110f);

            int rows = Mathf.Max(1, Mathf.CeilToInt(stickers.Count / (float)columns));
            float contentHeight = rows * (tileSize + spacing) + 8f;

            Rect viewRect = GUILayoutUtility.GetRect(innerWidth, 100f, GUILayout.ExpandHeight(true));
            var contentRect = new Rect(0f, 0f, viewRect.width - 18f, contentHeight);
            bool mouseInViewport = viewRect.Contains(Event.current.mousePosition);

            _stickerScrollPos = GUI.BeginScrollView(viewRect, _stickerScrollPos, contentRect);

            if (stickers.Count == 0)
            {
                GUI.Label(new Rect(8f, 8f, contentRect.width - 16f, 30f), UiLocale.T("No stickers found (textures/stickers).", "Наклейки не найдены (textures/stickers)."), _mutedStyle);
            }
            else
            {
                for (int i = 0; i < stickers.Count; i++)
                {
                    int col = i % columns;
                    int row = i / columns;
                    var tileRect = new Rect(col * (tileSize + spacing), row * (tileSize + spacing), tileSize, tileSize);

                    StickerInfo sticker = stickers[i];
                    bool isSelected = !string.IsNullOrEmpty(activeStickerId) &&
                                      string.Equals(sticker.Id, activeStickerId, StringComparison.OrdinalIgnoreCase);
                    UnlockResult unlock = EvaluateStickerUnlock(sticker);

                    Color prevColor = GUI.color;
                    if (!unlock.IsUnlocked)
                        GUI.color = new Color(0.55f, 0.55f, 0.58f, 0.85f);

                    if (GUI.Button(tileRect, GUIContent.none, isSelected ? _tileSelectedStyle : _tileButtonStyle))
                    {
                        if (unlock.IsUnlocked)
                        {
                            SelectStickerForSlot(weapon, _selectedStickerSlot, sticker);
                        }
                        else
                        {
                            _debugStatus = string.IsNullOrEmpty(unlock.TooltipDetail)
                                ? UiLocale.F("Locked: {0}", "Закрыто: {0}", sticker.DisplayName)
                                : UiLocale.F("Locked: {0}", "Закрыто: {0}", unlock.TooltipDetail);
                        }
                    }

                    if (sticker.Thumbnail != null)
                    {
                        var imgRect = new Rect(tileRect.x + 6f, tileRect.y + 6f, tileRect.width - 12f, tileRect.height - 12f);
                        GUI.DrawTexture(imgRect, sticker.Thumbnail, ScaleMode.ScaleToFit);
                    }

                    GUI.color = prevColor;

                    if (!unlock.IsUnlocked)
                    {
                        var badgeRect = new Rect(tileRect.x + 4f, tileRect.y + tileRect.height - 22f, tileRect.width - 8f, 18f);
                        GUI.Box(badgeRect, UiLocale.T("LOCKED", "ЗАКРЫТО"), _lockBadgeStyle);
                    }

                    if (mouseInViewport && tileRect.Contains(Event.current.mousePosition))
                    {
                        string originTag = sticker.IsCustom ? UiLocale.T(" [Custom]", " [Пользовательская]") : string.Empty;
                        string lockLine = !string.IsNullOrEmpty(unlock.TooltipDetail)
                            ? (unlock.IsUnlocked
                                ? $"\n{UiLocale.T("[Unlocked]", "[Открыто]")} {unlock.TooltipDetail}"
                                : $"\n{UiLocale.T("[LOCKED]", "[ЗАКРЫТО]")} {unlock.TooltipDetail}")
                            : string.Empty;
                        hoveredTooltip = $"{sticker.DisplayName}{originTag}\n{sticker.Id}{lockLine}";
                    }
                }
            }

            GUI.EndScrollView();
            return hoveredTooltip;
        }

        private UnlockResult EvaluateStickerUnlock(StickerInfo sticker)
        {
            if (sticker == null)
                return new UnlockResult { IsUnlocked = false, TooltipDetail = string.Empty };

            return sticker.IsCustom || _progression == null
                ? new UnlockResult { IsUnlocked = true, TooltipDetail = string.Empty }
                : _progression.Evaluate(sticker.UnlockRequirement, _session.ActiveProfile);
        }

        private StickerInfo FindFirstAvailableSticker()
        {
            if (_stickerCatalog == null)
                return null;

            for (int i = 0; i < _stickerCatalog.Stickers.Count; i++)
            {
                StickerInfo candidate = _stickerCatalog.Stickers[i];
                if (EvaluateStickerUnlock(candidate).IsUnlocked)
                    return candidate;
            }
            return null;
        }

        private void HandleWeaponPickInput(Rect leftPanelRect, Rect rightPanelRect, Rect popupRect, Weapon weapon)
        {
            if (!_session.IsStickerPickMode || _session.PreviewRootObject == null || _session.PreviewCamera == null)
            {
                _isDraggingSticker = false;
                return;
            }

            Event ev = Event.current;
            if (ev.type == EventType.MouseUp && ev.button == 0 && _isDraggingSticker)
            {
                _isDraggingSticker = false;
                WeaponCamoAssignment current = _store.Get(weapon.Id) ?? _pendingCommitAssignment;
                if (current != null && current.HasAnyEffect)
                {
                    _pendingCommitAssignment = null;
                    _store.Set(current);
                    _session.MarkIconDirty();
                }
                ev.Use();
                return;
            }

            if (IsOverAnyUi(ev.mousePosition, leftPanelRect, rightPanelRect, popupRect))
                return;

            if (ev.type == EventType.MouseDown && ev.button == 1)
            {
                _isDraggingSticker = false;
                _session.IsStickerPickMode = false;
                ev.Use();
                return;
            }

            bool isStart = ev.type == EventType.MouseDown && ev.button == 0;
            bool isDrag = ev.type == EventType.MouseDrag && ev.button == 0 && _isDraggingSticker;
            if (!isStart && !isDrag)
                return;

            if (isStart)
                _isDraggingSticker = true;

            ev.Use();
            if (!StickerPlacer.TryRaycastWeapon(
                _session.PreviewRootObject,
                _session.PreviewCamera,
                ev.mousePosition,
                out Vector3 localPos,
                out Vector3 localNormal,
                out Vector3 localUpHint))
            {
                if (isStart)
                    _debugStatus = UiLocale.T("Missed model: click on the weapon or press RMB.", "Мимо модели: кликните по оружию или нажмите ПКМ.");
                return;
            }

            WeaponCamoAssignment existing = _pendingCommitAssignment ?? _store.Get(weapon.Id);
            string existingStickerId = (existing?.Stickers != null && _selectedStickerSlot < existing.Stickers.Count)
                ? existing.Stickers[_selectedStickerSlot]?.StickerId
                : null;

            StickerInfo fallback = null;
            if (string.IsNullOrEmpty(existingStickerId))
            {
                if (_stickerCatalog == null || _stickerCatalog.Stickers.Count == 0)
                {
                    _isDraggingSticker = false;
                    _debugStatus = UiLocale.T("No stickers loaded in textures/stickers.", "Нет загруженных наклеек в textures/stickers.");
                    return;
                }

                fallback = FindFirstAvailableSticker();
                if (fallback == null)
                {
                    _isDraggingSticker = false;
                    _debugStatus = UiLocale.T("No unlocked stickers available for this slot.", "Нет открытых наклеек для этого слота.");
                    return;
                }
            }

            WeaponCamoAssignment assignment = existing ?? GetOrCreateAssignment(weapon);
            StickerSlotConfig slot = EnsureStickerSlot(assignment, _selectedStickerSlot);
            if (string.IsNullOrEmpty(slot.StickerId) && fallback != null)
                slot.StickerId = fallback.Id;

            ApplyPlacement(slot, localPos, localNormal, localUpHint, _session.PreviewRootObject);
            _pendingCommitAssignment = assignment;
            _store.SetMemoryOnly(assignment);
            _materials.UpdateStickersLive(weapon);
            _debugStatus = UiLocale.F("Slot {0}: hold LMB to drag.", "Слот {0}: удерживайте ЛКМ для перетаскивания.", _selectedStickerSlot + 1);
        }

        private void HandleModulePickInput(Rect leftPanelRect, Rect rightPanelRect, Rect popupRect, Weapon weapon, ref string hoveredTooltip)
        {
            if (_activeTab != UiTab.Modules || !_session.IsModulePickMode || _session.PreviewRootObject == null || _session.PreviewCamera == null)
            {
                _hasPickHoverSample = false;
                _pickHoveredModule = null;
                return;
            }

            Event ev = Event.current;
            if (IsOverAnyUi(ev.mousePosition, leftPanelRect, rightPanelRect, popupRect))
            {
                _hasPickHoverSample = false;
                return;
            }

            if (ev.type == EventType.Repaint &&
                (!_hasPickHoverSample || (ev.mousePosition - _lastPickHoverMouse).sqrMagnitude >= 1.0f))
            {
                _lastPickHoverMouse = ev.mousePosition;
                _hasPickHoverSample = true;
                _pickHoveredModule = _modulesPanel.ResolveModuleAtScreenPos(
                    weapon,
                    _session.PreviewRootObject,
                    _session.PreviewCamera,
                    ev.mousePosition);

                if (_pickHoveredModule != null && _pickHoveredModule.Renderers.Count > 0)
                    _session.SetHoveredModule(_pickHoveredModule.SlotPath, _pickHoveredModule.Renderers);
                else
                    _session.ClearHoveredModule();
            }

            if (_pickHoveredModule != null && string.IsNullOrEmpty(hoveredTooltip))
                hoveredTooltip = CamoModulesPanel.FormatModuleTooltip(_store.Get(weapon.Id), _templateLayers, _pickHoveredModule);

            if (ev.type == EventType.MouseDown && ev.button == 1)
            {
                _session.IsModulePickMode = false;
                _hasPickHoverSample = false;
                _pickHoveredModule = null;
                _session.ClearHoveredModule();
                ev.Use();
                return;
            }

            if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                ev.Use();
                _modulesPanel.TryPickFromClick(weapon, _session.PreviewRootObject, _session.PreviewCamera, ev.mousePosition, out string pickStatus);
                if (!string.IsNullOrEmpty(pickStatus))
                    _debugStatus = pickStatus;
            }
        }

        private void PollPendingSliderCommit()
        {
            if (_pendingCommitAssignment == null || _isDraggingSticker)
                return;

            bool mouseReleased = Event.current.type == EventType.MouseUp && Event.current.button == 0;
            if (mouseReleased || Time.realtimeSinceStartup >= _pendingCommitAtRealtime)
                FlushPendingCommit();
        }

        private void FlushPendingCommit()
        {
            if (_pendingCommitAssignment == null)
                return;

            WeaponCamoAssignment toSave = _pendingCommitAssignment;
            _pendingCommitAssignment = null;
            if (toSave.HasAnyEffect)
                _store.Set(toSave);
            _session.MarkIconDirty();
        }

        private void OpenStickersFolder()
        {
            if (_stickerCatalog == null)
                return;

            try
            {
                string dir = _stickerCatalog.CustomStickersDir;
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"")
                {
                    UseShellExecute = true
                });
                _debugStatus = UiLocale.T("Opened custom stickers folder.", "Открыта папка пользовательских наклеек.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to open stickers directory: {ex.Message}");
                _debugStatus = UiLocale.T("Failed to open stickers folder.", "Не удалось открыть папку наклеек.");
            }
        }

        private void ReloadStickersFromUi()
        {
            if (_stickerCatalog == null)
                return;

            _stickerCatalog.Reload();
            _materials.RefreshActivePreview();
            _debugStatus = UiLocale.F("Stickers reloaded: {0}.", "Обновлено наклеек: {0}.", _stickerCatalog.Stickers.Count);
        }

        private void SelectPreset(CamoPreset preset)
        {
            Weapon weapon = _session.CurrentWeapon;
            if (weapon == null || preset == null)
                return;

            FlushPendingCommit();
            WeaponCamoAssignment existing = GetOrCreateAssignment(weapon);
            existing.PresetId = preset.Id;
            _store.Set(existing);
            _session.MarkIconDirty();
            _materials.RefreshActivePreview();
        }

        private void ClearCamoOnly(string weaponId)
        {
            FlushPendingCommit();
            WeaponCamoAssignment existing = _store.Get(weaponId);
            if (existing == null)
                return;

            existing.PresetId = string.Empty;
            if (!existing.HasAnyEffect)
                _store.Clear(weaponId);
            else
                _store.Set(existing);

            _session.MarkIconDirty();
            _materials.RefreshActivePreview();
        }

        private void SelectStickerForSlot(Weapon weapon, int slotIndex, StickerInfo sticker)
        {
            if (weapon == null || sticker == null)
                return;

            FlushPendingCommit();
            WeaponCamoAssignment assignment = GetOrCreateAssignment(weapon);
            StickerSlotConfig slot = EnsureStickerSlot(assignment, slotIndex);
            bool needsInitialPlacement = string.IsNullOrEmpty(slot.StickerId);

            slot.StickerId = sticker.Id;
            if (needsInitialPlacement)
            {
                StickerPlacer.ComputeSideSnap(_session, StickerSide.Left, out Vector3 pos, out Vector3 normal, out Vector3 upHint);
                ApplyPlacement(slot, pos, normal, upHint, _session.PreviewRootObject);
            }
            else if (slot.Depth < 0.16f)
            {
                slot.Depth = StickerPlacer.ComputeAutoDepth(_session.PreviewRootObject, new Vector3(slot.DirX, slot.DirY, slot.DirZ));
            }

            _store.Set(assignment);
            _session.MarkIconDirty();
            _materials.UpdateStickersLive(weapon);
        }

        private void ClearStickerSlot(Weapon weapon, int slotIndex)
        {
            if (weapon == null)
                return;

            FlushPendingCommit();
            WeaponCamoAssignment assignment = _store.Get(weapon.Id);
            if (assignment?.Stickers == null || slotIndex < 0 || slotIndex >= assignment.Stickers.Count)
                return;

            assignment.Stickers[slotIndex].StickerId = string.Empty;
            if (!assignment.HasAnyEffect)
                _store.Clear(weapon.Id);
            else
                _store.Set(assignment);

            _session.MarkIconDirty();
            _materials.UpdateStickersLive(weapon);
        }

        private WeaponCamoAssignment GetOrCreateAssignment(Weapon weapon)
        {
            return _store.Get(weapon.Id) ?? new WeaponCamoAssignment
            {
                WeaponId = weapon.Id,
                WeaponTpl = weapon.StringTemplateId
            };
        }

        private static StickerSlotConfig EnsureStickerSlot(WeaponCamoAssignment assignment, int slotIndex)
        {
            if (assignment.Stickers == null)
                assignment.Stickers = new List<StickerSlotConfig>(MaxStickerSlots);

            while (assignment.Stickers.Count <= slotIndex)
                assignment.Stickers.Add(new StickerSlotConfig());

            if (assignment.Stickers[slotIndex] == null)
                assignment.Stickers[slotIndex] = new StickerSlotConfig();

            return assignment.Stickers[slotIndex];
        }

        private static void ApplyPlacement(StickerSlotConfig slot, Vector3 pos, Vector3 normal, Vector3 upHint, GameObject weaponRoot)
        {
            slot.PosX = pos.x;
            slot.PosY = pos.y;
            slot.PosZ = pos.z;
            slot.DirX = normal.x;
            slot.DirY = normal.y;
            slot.DirZ = normal.z;
            slot.UpX = upHint.x;
            slot.UpY = upHint.y;
            slot.UpZ = upHint.z;
            slot.Depth = StickerPlacer.ComputeAutoDepth(weaponRoot, normal);
            if (slot.Scale <= 0.005f)
                slot.Scale = 0.055f;
            if (slot.Opacity <= 0.01f)
                slot.Opacity = 0.92f;
        }

        private static int CountActiveStickers(WeaponCamoAssignment assignment)
        {
            if (assignment?.Stickers == null)
                return 0;

            int count = 0;
            for (int i = 0; i < assignment.Stickers.Count && i < MaxStickerSlots; i++)
            {
                if (assignment.Stickers[i] != null && !string.IsNullOrEmpty(assignment.Stickers[i].StickerId))
                    count++;
            }
            return count;
        }

        private void DrawLeftToolButtons(Weapon weapon)
        {
            bool editorEnabled = Plugin.Instance != null &&
                                 Plugin.Instance.EnablePresetEditor != null &&
                                 Plugin.Instance.EnablePresetEditor.Value;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(UiLocale.T("Reload presets/masks", "Перезагрузить"), GUILayout.Height(22f)))
            {
                _materials.RestoreAllPatchedRenderers();
                _shaderProvider?.Load();
                _catalog.Reload();
                Plugin.Instance?.BotCamos?.Load();
                _stickerCatalog?.Reload();
                _templateLayers?.Load();
                _favorites?.Load();
                Plugin.Instance?.ProgressionStore?.ReloadConfigAndSync();
                _modulesPanel.InvalidateCache();
                _materials.ClearTextureCache();
                _session.MarkIconDirty();
                _materials.RefreshAllLiveWeapons();
                int stCount = _stickerCatalog != null ? _stickerCatalog.Stickers.Count : 0;
                _debugStatus = UiLocale.F("Reloaded: {0} presets, {1} stickers.", "Обновлено: {0} пресетов, {1} наклеек.", _catalog.Presets.Count, stCount);
            }

            if (editorEnabled && GUILayout.Button(UiLocale.T("Dump (_MainTex)", "Дамп (_MainTex)"), GUILayout.Height(22f)))
            {
                _debugStatus = TextureDumper.DumpWeaponTextures(
                    _pluginDir, _session.PreviewRootObject, weapon, _materials, _logger);
            }
            GUILayout.EndHorizontal();

            if (!editorEnabled)
                return;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(UiLocale.T("Shot (F10)", "Снимок (F10)"), GUILayout.Height(22f)))
            {
                _debugStatus = Plugin.Instance != null
                    ? Plugin.Instance.RequestCapture("editor", 1)
                    : string.Empty;
            }

            if (GUILayout.Button(UiLocale.T("3x Burst", "Серия 3x"), GUILayout.Height(22f)))
            {
                _debugStatus = Plugin.Instance != null
                    ? Plugin.Instance.RequestCapture("editor", 3, 1.5f)
                    : string.Empty;
            }
            GUILayout.EndHorizontal();
        }

        private void DrawStatusBar()
        {
            string defaultStatus = (_shaderProvider != null && _shaderProvider.IsAvailable)
                ? UiLocale.T("Shader: MasteryUberCamo active.", "Шейдер: MasteryUberCamo активен.")
                : UiLocale.T("Warning: bundles\\masterycamo_shaders.bundle not found (fallback mode).", "Внимание: bundles\\masterycamo_shaders.bundle не найден (fallback режим).");
            string footerNote = string.IsNullOrEmpty(_debugStatus) ? defaultStatus : _debugStatus;
            GUILayout.Label(footerNote, _mutedStyle);
        }

        private void DrawHoverTooltip(string text, Vector2 screenMouse)
        {
            const float width = 300f;
            float height = _tooltipStyle.CalcHeight(new GUIContent(text), width - 16f) + 12f;
            float x = Mathf.Clamp(screenMouse.x - width - 14f, 8f, Screen.width - width - 8f);
            float y = Mathf.Clamp(screenMouse.y + 12f, 8f, Screen.height - height - 8f);

            GUI.Box(new Rect(x, y, width, height), text, _tooltipStyle);
        }

        private static string GetCategoryLabel(CamoCategory cat)
        {
            switch (cat)
            {
                case CamoCategory.All: return UiLocale.T("All", "Все");
                case CamoCategory.Mastery: return "Mastery";
                case CamoCategory.Unique: return "Unique";
                case CamoCategory.Event: return "Event";
                case CamoCategory.Spray: return "Spray";
                case CamoCategory.Flora: return "Flora";
                case CamoCategory.Digital: return "Digital";
                case CamoCategory.Splinter: return "Splinter";
                case CamoCategory.Stripes: return "Stripes";
                case CamoCategory.Topo: return "Topo";
                case CamoCategory.Tiger: return "Tiger";
                case CamoCategory.Special: return "Special";
                case CamoCategory.Solid: return "Solid";
                default: return cat.ToString();
            }
        }

        private void EnsureStyles()
        {
            if (_stylesReady)
                return;

            _bgTex = MakeSolidTex(new Color(0.08f, 0.09f, 0.11f, 0.92f));
            _cardTex = MakeSolidTex(new Color(0.14f, 0.16f, 0.19f, 0.95f));
            _selectedTex = MakeSolidTex(new Color(0.85f, 0.55f, 0.15f, 0.95f));
            _favoriteBorderTex = MakeSolidTex(new Color(0.98f, 0.84f, 0.22f, 0.95f));
            _tooltipTex = MakeSolidTex(new Color(0.05f, 0.05f, 0.07f, 0.96f));

            _panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _bgTex },
                padding = new RectOffset(10, 10, 10, 10)
            };

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.95f, 0.93f, 0.88f) }
            };

            _subHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal = { textColor = new Color(0.85f, 0.72f, 0.42f) }
            };

            _tileButtonStyle = new GUIStyle(GUI.skin.button)
            {
                normal = { background = _cardTex },
                hover = { background = _cardTex },
                active = { background = _selectedTex },
                padding = new RectOffset(2, 2, 2, 2)
            };

            _tileSelectedStyle = new GUIStyle(_tileButtonStyle)
            {
                normal = { background = _selectedTex },
                hover = { background = _selectedTex }
            };

            _tooltipStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _tooltipTex, textColor = Color.white },
                wordWrap = true,
                alignment = TextAnchor.UpperLeft,
                fontSize = 12,
                padding = new RectOffset(8, 8, 6, 6)
            };

            _mutedStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                wordWrap = true,
                normal = { textColor = new Color(0.66f, 0.68f, 0.72f) }
            };

            _lockBadgeStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _tooltipTex, textColor = new Color(1.0f, 0.42f, 0.42f) },
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(2, 2, 1, 1)
            };

            _stylesReady = true;
        }

        private static Texture2D MakeSolidTex(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply(false, true);
            return tex;
        }

        private static void DestroyTex(ref Texture2D tex)
        {
            if (tex != null)
            {
                UnityEngine.Object.Destroy(tex);
                tex = null;
            }
        }
    }
}
