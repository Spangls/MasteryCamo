using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace MasteryCamo.Client
{
    /// <summary>
    /// Live IMGUI editor for tweaking CamoPreset layers, textures, gloss, studio reflections, and Mastery FX in real time.
    /// </summary>
    public sealed class CamoPresetEditorPanel : IDisposable
    {
        private const string FieldLayerColor = "layer_color";
        private const string FieldLayerEmit = "layer_emit";
        private const string FieldMasteryColor = "mastery_color";

        private readonly CamoCatalog _catalog;
        private readonly CamoMaterialManager _materials;
        private readonly PreviewSession _session;
        private readonly ImGuiColorPickerPopup _colorPicker = new ImGuiColorPickerPopup();

        private Vector2 _scrollPos;
        private int _selectedLayer;
        private int _selectedMasteryColor;
        private string _lastPresetId = string.Empty;
        private bool _showTexturePicker;
        private string _texSearchQuery = string.Empty;
        private Vector2 _texListScroll;
        private List<string> _cachedTextureFiles;

        public Rect ColorPickerRect => _colorPicker.IsOpen ? _colorPicker.PopupRect : Rect.zero;

        private static string GetMasteryModeName(int idx)
        {
            switch (idx)
            {
                case 0: return UiLocale.T("0: Off", "0: Выкл");
                case 1: return "1: DarkMatter";
                case 2: return "2: Polyatomic";
                case 3: return "3: Metal";
                case 4: return "4: Timascus";
                case 5: return "5: HarmonicBreach";
                default: return idx.ToString();
            }
        }

        private const int MasteryModeCount = 6;

        private static readonly string[] MasteryColorNames =
        {
            "Deep",
            "Mid",
            "High",
            "Vein",
            "Fresnel"
        };

        public CamoPresetEditorPanel(CamoCatalog catalog, CamoMaterialManager materials, PreviewSession session)
        {
            _catalog = catalog;
            _materials = materials;
            _session = session;
        }

        public void ClosePopups() => _colorPicker.Close();

        public void Dispose() => _colorPicker.Dispose();

        public void Draw(CamoPreset preset, out string statusMessage)
        {
            statusMessage = null;

            if (preset == null)
            {
                _colorPicker.Close();
                GUILayout.Space(8f);
                GUILayout.Label(UiLocale.T("Select a camo in the 'Camos' tab first.", "Сначала выберите камуфляж на вкладке «Камуфляжи»."));
                GUILayout.FlexibleSpace();
                return;
            }

            if (!string.Equals(_lastPresetId, preset.Id, StringComparison.Ordinal))
            {
                _lastPresetId = preset.Id ?? string.Empty;
                _colorPicker.Close();
            }

            bool dirty = false;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(UiLocale.T("Save JSON", "Сохранить JSON"), GUILayout.Height(24f)))
            {
                string savedPath = _catalog.SavePreset(preset);
                _session.MarkIconDirty();
                _materials.RefreshActivePreview();
                statusMessage = string.IsNullOrEmpty(savedPath)
                    ? UiLocale.T("Save failed.", "Ошибка сохранения.")
                    : UiLocale.F("Saved: {0}", "Сохранено: {0}", System.IO.Path.GetFileName(savedPath));
            }
            if (GUILayout.Button(UiLocale.T("Copy JSON", "Копировать JSON"), GUILayout.Height(24f)))
            {
                GUIUtility.systemCopyBuffer = JsonConvert.SerializeObject(preset, Formatting.Indented);
                statusMessage = UiLocale.T("JSON copied to clipboard.", "JSON скопирован в буфер обмена.");
            }
            if (GUILayout.Button(UiLocale.T("Revert", "Отменить"), GUILayout.Width(72f), GUILayout.Height(24f)))
            {
                if (_catalog.ReloadPresetFromDisk(preset.Id))
                {
                    _session.MarkIconDirty();
                    _materials.RefreshActivePreview();
                    statusMessage = UiLocale.F("Reverted from camos\\{0}.json", "Откачено из camos\\{0}.json", preset.Id);
                }
                else
                {
                    statusMessage = UiLocale.T("File not found on disk.", "Файл на диске не найден.");
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label(UiLocale.F("Preset: {0} ({1})", "Пресет: {0} ({1})", preset.Name, preset.Id));
            GUILayout.Space(2f);

            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

            // Global surface & shader settings
            float detail = preset.OriginalDetailStrength;
            if (DrawFloatSlider(UiLocale.T("Wear/detail", "Рельеф/износ"), ref detail, 0f, 1f, 0.01f))
            {
                preset.OriginalDetailStrength = detail;
                dirty = true;
            }

            float origGloss = preset.OriginalGlossStrength;
            if (DrawFloatSlider(UiLocale.T("Stock gloss", "Родной глянец"), ref origGloss, 0f, 1f, 0.01f))
            {
                preset.OriginalGlossStrength = origGloss;
                dirty = true;
            }

            float studioRefl = preset.StudioReflection;
            if (DrawFloatSlider(UiLocale.T("Studio refl.", "Студийный блик"), ref studioRefl, 0f, 2f, 0.02f))
            {
                preset.StudioReflection = studioRefl;
                dirty = true;
            }

            float baseScale = preset.TriplanarScale;
            if (DrawFloatSlider(UiLocale.T("Base scale", "Баз. масштаб"), ref baseScale, 0.25f, 8f, 0.05f))
            {
                preset.TriplanarScale = baseScale;
                dirty = true;
            }

            GUILayout.Space(6f);

            // Layer tabs
            GUILayout.BeginHorizontal();
            Color prevBg = GUI.backgroundColor;
            for (int i = 0; i < 3; i++)
            {
                GUI.backgroundColor = _selectedLayer == i ? new Color(0.85f, 0.55f, 0.15f) : Color.white;
                string label = i == 0
                    ? UiLocale.T("L1: Primary", "Слой 1: Основа")
                    : (i == 1 ? UiLocale.T("L2: Parts", "Слой 2: Обвесы") : UiLocale.T("L3: Hardware", "Слой 3: Детали"));
                if (GUILayout.Button(label, GUILayout.Height(22f)))
                {
                    if (_selectedLayer != i)
                    {
                        _selectedLayer = i;
                        _colorPicker.Close();
                    }
                }
            }
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            CamoLayerConfig layer = GetOrCreateLayer(preset, _selectedLayer);
            GUILayout.Space(4f);

            string colorHex = layer.ColorHex ?? "#FFFFFF";
            string layerTitle = UiLocale.F("Layer {0} Color", "Цвет слоя {0}", _selectedLayer + 1);
            if (DrawColorRow(FieldLayerColor, UiLocale.T("Color:", "Цвет:"), layerTitle, ref colorHex))
            {
                layer.ColorHex = colorHex;
                dirty = true;
            }

            float metallic = layer.Metallic;
            if (DrawFloatSlider(UiLocale.T("Metallic", "Металлик"), ref metallic, 0f, 1f, 0.01f))
            {
                layer.Metallic = metallic;
                dirty = true;
            }

            float smoothness = layer.Smoothness;
            if (DrawFloatSlider(UiLocale.T("Gloss", "Глянец"), ref smoothness, 0f, 1f, 0.01f))
            {
                layer.Smoothness = smoothness;
                dirty = true;
            }

            float tiling = layer.Tiling > 0.05f ? layer.Tiling : 1f;
            if (DrawFloatSlider(UiLocale.T("Tiling", "Тайлинг"), ref tiling, 0.2f, 6f, 0.05f))
            {
                layer.Tiling = tiling;
                dirty = true;
            }

            float emitInt = layer.EmissionIntensity;
            if (DrawFloatSlider(UiLocale.T("Emission", "Свечение"), ref emitInt, 0f, 3f, 0.02f))
            {
                layer.EmissionIntensity = emitInt;
                dirty = true;
            }

            if (layer.EmissionIntensity > 0.01f)
            {
                string emitHex = layer.EmissionHex ?? "#000000";
                string emitTitle = UiLocale.F("Layer {0} Emission", "Свечение слоя {0}", _selectedLayer + 1);
                if (DrawColorRow(FieldLayerEmit, UiLocale.T("Emit color:", "Цвет свеч.:"), emitTitle, ref emitHex))
                {
                    layer.EmissionHex = emitHex;
                    dirty = true;
                }
            }

            // Texture picker
            GUILayout.Space(4f);
            string texLabel = string.IsNullOrWhiteSpace(layer.TexturePath) ? UiLocale.T("(None)", "(Нет)") : layer.TexturePath;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"PNG: {texLabel}", GUILayout.ExpandWidth(true));
            if (GUILayout.Button(_showTexturePicker ? UiLocale.T("Hide", "Скрыть") : UiLocale.T("Pick PNG", "Выбрать PNG"), GUILayout.Width(90f), GUILayout.Height(20f)))
            {
                _showTexturePicker = !_showTexturePicker;
                if (_showTexturePicker && _cachedTextureFiles == null)
                    _cachedTextureFiles = _catalog.ListTextureFiles(_texSearchQuery);
            }
            GUILayout.EndHorizontal();

            if (_showTexturePicker)
            {
                if (DrawTexturePicker(layer, ref dirty))
                    statusMessage = UiLocale.T("Texture cache cleared.", "Кэш текстур обновлён.");
            }

            // Mastery FX block
            GUILayout.Space(8f);
            if (preset.Mastery == null)
            {
                if (GUILayout.Button(UiLocale.T("Enable Mastery FX", "Включить Mastery FX"), GUILayout.Height(24f)))
                {
                    preset.Mastery = new MasteryEffectConfig { Mode = 3, ApplyToLayer1 = true };
                    dirty = true;
                }
            }
            else
            {
                MasteryEffectConfig m = preset.Mastery;
                GUILayout.BeginHorizontal();
                int modeIdx = Mathf.Clamp(m.Mode, 0, MasteryModeCount - 1);
                GUILayout.Label("Mastery FX:", GUILayout.Width(76f));
                if (GUILayout.Button(GetMasteryModeName(modeIdx), GUILayout.Height(20f)))
                {
                    m.Mode = (m.Mode + 1) % MasteryModeCount;
                    dirty = true;
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                bool l1 = GUILayout.Toggle(m.ApplyToLayer1, "L1");
                bool l2 = GUILayout.Toggle(m.ApplyToLayer2, "L2");
                bool l3 = GUILayout.Toggle(m.ApplyToLayer3, "L3");
                GUILayout.EndHorizontal();

                if (l1 != m.ApplyToLayer1 || l2 != m.ApplyToLayer2 || l3 != m.ApplyToLayer3)
                {
                    m.ApplyToLayer1 = l1;
                    m.ApplyToLayer2 = l2;
                    m.ApplyToLayer3 = l3;
                    dirty = true;
                }

                GUILayout.BeginHorizontal();
                for (int i = 0; i < MasteryColorNames.Length; i++)
                {
                    GUI.backgroundColor = _selectedMasteryColor == i ? new Color(0.85f, 0.55f, 0.15f) : Color.white;
                    if (GUILayout.Button(MasteryColorNames[i], GUILayout.Height(20f)))
                    {
                        if (_selectedMasteryColor != i)
                        {
                            _selectedMasteryColor = i;
                            _colorPicker.Close();
                        }
                    }
                }
                GUI.backgroundColor = prevBg;
                GUILayout.EndHorizontal();

                string mHex = GetMasteryColor(m, _selectedMasteryColor);
                string masterySlot = MasteryColorNames[_selectedMasteryColor];
                if (DrawColorRow(FieldMasteryColor, $"{masterySlot}:", $"Mastery: {masterySlot}", ref mHex))
                {
                    SetMasteryColor(m, _selectedMasteryColor, mHex);
                    dirty = true;
                }

                float fInt = m.FresnelIntensity;
                if (DrawFloatSlider(UiLocale.T("Fresnel str.", "Френель сила"), ref fInt, 0f, 2f, 0.02f))
                {
                    m.FresnelIntensity = fInt;
                    dirty = true;
                }

                float fPow = m.FresnelPower;
                if (DrawFloatSlider(UiLocale.T("Fresnel pow.", "Френель степ."), ref fPow, 0.5f, 8f, 0.05f))
                {
                    m.FresnelPower = fPow;
                    dirty = true;
                }

                float scroll = m.ScrollAx;
                if (DrawFloatSlider(UiLocale.T("Wave speed", "Скорость волны"), ref scroll, 0f, 0.5f, 0.005f))
                {
                    m.ScrollAx = scroll;
                    dirty = true;
                }

                float parallax = m.ParallaxDepth;
                if (DrawFloatSlider(UiLocale.T("Parallax", "Параллакс"), ref parallax, 0f, 0.15f, 0.002f))
                {
                    m.ParallaxDepth = parallax;
                    dirty = true;
                }

                float veinInt = m.VeinIntensity;
                if (DrawFloatSlider(UiLocale.T("Vein str.", "Интенс. жил"), ref veinInt, 0f, 3f, 0.02f))
                {
                    m.VeinIntensity = veinInt;
                    dirty = true;
                }

                float sparkle = m.SparkleIntensity;
                if (DrawFloatSlider(UiLocale.T("Sparkles", "Искры"), ref sparkle, 0f, 2f, 0.02f))
                {
                    m.SparkleIntensity = sparkle;
                    dirty = true;
                }
            }

            GUILayout.EndScrollView();

            if (dirty)
            {
                _session.MarkIconDirty();
                _materials.RefreshActivePreview();
            }
        }

        private bool DrawTexturePicker(CamoLayerConfig layer, ref bool dirty)
        {
            bool clearedCache = false;

            GUILayout.BeginHorizontal();
            string nextSearch = GUILayout.TextField(_texSearchQuery ?? string.Empty);
            if (!string.Equals(nextSearch, _texSearchQuery, StringComparison.Ordinal))
            {
                _texSearchQuery = nextSearch;
                _cachedTextureFiles = _catalog.ListTextureFiles(_texSearchQuery);
                _texListScroll.y = 0f;
            }
            if (GUILayout.Button(UiLocale.T("Clear", "Убрать"), GUILayout.Width(54f), GUILayout.Height(18f)))
            {
                layer.TexturePath = string.Empty;
                dirty = true;
            }
            if (GUILayout.Button(UiLocale.T("Refresh", "Обновить"), GUILayout.Width(68f), GUILayout.Height(18f)))
            {
                _materials.ClearTextureCache();
                _cachedTextureFiles = _catalog.ListTextureFiles(_texSearchQuery);
                dirty = true;
                clearedCache = true;
            }
            GUILayout.EndHorizontal();

            List<string> list = _cachedTextureFiles ?? (_cachedTextureFiles = _catalog.ListTextureFiles(_texSearchQuery));
            _texListScroll = GUILayout.BeginScrollView(_texListScroll, GUILayout.Height(115f));
            int limit = Math.Min(list.Count, 80);
            for (int i = 0; i < limit; i++)
            {
                string path = list[i];
                bool selected = string.Equals(path, layer.TexturePath, StringComparison.OrdinalIgnoreCase);
                Color prevBg = GUI.backgroundColor;
                if (selected)
                    GUI.backgroundColor = new Color(0.85f, 0.55f, 0.15f);
                if (GUILayout.Button(path, GUILayout.Height(19f)))
                {
                    layer.TexturePath = path;
                    dirty = true;
                }
                GUI.backgroundColor = prevBg;
            }
            if (list.Count > limit)
                GUILayout.Label(UiLocale.F("Showing {0} of {1} (narrow search)", "Показано {0} из {1} (уточните поиск)", limit, list.Count));
            GUILayout.EndScrollView();

            return clearedCache;
        }

        private static CamoLayerConfig GetOrCreateLayer(CamoPreset preset, int idx)
        {
            if (idx == 0)
                return preset.Layer1 ?? (preset.Layer1 = new CamoLayerConfig());
            if (idx == 1)
                return preset.Layer2 ?? (preset.Layer2 = new CamoLayerConfig());
            return preset.Layer3 ?? (preset.Layer3 = new CamoLayerConfig());
        }

        private static bool DrawFloatSlider(string label, ref float value, float min, float max, float step)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}: {value:0.00}", GUILayout.Width(134f));
            float raw = GUILayout.HorizontalSlider(value, min, max);
            float snapped = Mathf.Clamp(Mathf.Round(raw / step) * step, min, max);
            GUILayout.EndHorizontal();

            if (Mathf.Abs(snapped - value) >= step * 0.45f)
            {
                value = snapped;
                return true;
            }
            return false;
        }

        public void DrawPopupOverlay(CamoPreset preset, Rect rightPanelRect)
        {
            if (!_colorPicker.Draw(rightPanelRect, out string changedHex) || preset == null)
                return;

            string key = _colorPicker.ActiveFieldKey;
            if (string.Equals(key, FieldLayerColor, StringComparison.Ordinal))
            {
                GetOrCreateLayer(preset, _selectedLayer).ColorHex = changedHex;
            }
            else if (string.Equals(key, FieldLayerEmit, StringComparison.Ordinal))
            {
                GetOrCreateLayer(preset, _selectedLayer).EmissionHex = changedHex;
            }
            else if (string.Equals(key, FieldMasteryColor, StringComparison.Ordinal) && preset.Mastery != null)
            {
                SetMasteryColor(preset.Mastery, _selectedMasteryColor, changedHex);
            }
            else
            {
                return;
            }

            _session.MarkIconDirty();
            _materials.RefreshActivePreview();
        }

        private bool DrawColorRow(string fieldKey, string label, string popupTitle, ref string hex)
        {
            Color col = ParseHex(hex, Color.white);
            bool changed = false;
            bool isPickerTarget = _colorPicker.IsOpen && string.Equals(_colorPicker.ActiveFieldKey, fieldKey, StringComparison.Ordinal);

            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(76f));

            Rect btnRect = GUILayoutUtility.GetRect(44f, 20f, GUILayout.Width(44f), GUILayout.Height(20f));
            if (GUI.Button(btnRect, GUIContent.none))
                _colorPicker.OpenOrToggle(fieldKey, popupTitle, col);

            Color prevCol = GUI.color;
            if (isPickerTarget)
            {
                GUI.color = new Color(1.0f, 0.72f, 0.14f, 1f);
                GUI.DrawTexture(btnRect, Texture2D.whiteTexture);
            }
            GUI.color = new Color(col.r, col.g, col.b, 1f);
            GUI.DrawTexture(new Rect(btnRect.x + 2f, btnRect.y + 2f, btnRect.width - 4f, btnRect.height - 4f), Texture2D.whiteTexture);
            GUI.color = prevCol;

            string edited = GUILayout.TextField(hex ?? "#FFFFFF", 9, GUILayout.Width(74f));
            if (!string.Equals(edited, hex, StringComparison.OrdinalIgnoreCase) &&
                edited.StartsWith("#") && edited.Length == 7 &&
                ColorUtility.TryParseHtmlString(edited, out Color parsed))
            {
                hex = edited.ToUpperInvariant();
                if (isPickerTarget)
                    _colorPicker.SyncColor(fieldKey, parsed);
                changed = true;
            }
            GUILayout.EndHorizontal();

            return changed;
        }

        private static string GetMasteryColor(MasteryEffectConfig m, int idx)
        {
            switch (idx)
            {
                case 0: return m.DeepColorHex ?? "#0D0F15";
                case 1: return m.MidColorHex ?? "#C8102C";
                case 2: return m.HighColorHex ?? "#FF4270";
                case 3: return m.VeinColorHex ?? "#FFFFFF";
                default: return m.FresnelColorHex ?? "#FF7096";
            }
        }

        private static void SetMasteryColor(MasteryEffectConfig m, int idx, string hex)
        {
            switch (idx)
            {
                case 0: m.DeepColorHex = hex; break;
                case 1: m.MidColorHex = hex; break;
                case 2: m.HighColorHex = hex; break;
                case 3: m.VeinColorHex = hex; break;
                default: m.FresnelColorHex = hex; break;
            }
        }

        private static Color ParseHex(string hex, Color fallback)
        {
            return !string.IsNullOrWhiteSpace(hex) && ColorUtility.TryParseHtmlString(hex, out Color c) ? c : fallback;
        }
    }
}
