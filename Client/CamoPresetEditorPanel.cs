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
        private const string FieldGlitterCore = "glitter_core";
        private const string FieldGlitterBody = "glitter_body";
        private const string FieldGlitterRedHalo = "glitter_red_halo";
        private const string FieldGlitterMagentaHalo = "glitter_magenta_halo";
        private const string FieldNebulaColorA = "nebula_color_a";
        private const string FieldNebulaColorB = "nebula_color_b";
        private const string FieldNebulaColorC = "nebula_color_c";
        private const string FieldL2EmberColor = "l2_ember_color";
        private const string FieldCustomColorPrefix = "custom_color:";

        private readonly CamoCatalog _catalog;
        private readonly CamoMaterialManager _materials;
        private readonly PreviewSession _session;
        private readonly Func<bool> _isTooltipsEnabled;
        private readonly ImGuiColorPickerPopup _colorPicker = new ImGuiColorPickerPopup();

        private Vector2 _scrollPos;
        private bool _mouseInScrollView;
        private int _selectedLayer;
        private int _selectedMasteryColor;
        private string _lastPresetId = string.Empty;
        private bool _showTexturePicker;
        private string _texSearchQuery = string.Empty;
        private Vector2 _texListScroll;
        private List<string> _cachedTextureFiles;
        private readonly Dictionary<string, Vector2> _customSliderBounds = new Dictionary<string, Vector2>(StringComparer.OrdinalIgnoreCase);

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
                case 6: return UiLocale.T("6: Gloss/Matte", "6: Глянец/Мат");
                case 7: return UiLocale.T("7: Platinum Relief", "7: Рельефная платина");
                case 8: return "8: DarkMatter BO6";
                default: return idx.ToString();
            }
        }

        private const int MasteryModeCount = 9;

        [Flags]
        private enum MasteryColorMask
        {
            None = 0,
            Deep = 1 << 0,
            Mid = 1 << 1,
            High = 1 << 2,
            Vein = 1 << 3,
            Fresnel = 1 << 4,
            All = Deep | Mid | High | Vein | Fresnel
        }

        [Flags]
        private enum MasterySliderMask
        {
            None = 0,
            Fresnel = 1 << 0,
            ScrollSpeed = 1 << 1,
            Parallax = 1 << 2,
            VeinIntensity = 1 << 3,
            Sparkles = 1 << 4,
            DarkMatterBo6Glitter = 1 << 5
        }

        private readonly struct MasteryModeUiSpec
        {
            public readonly bool ShowLayers;
            public readonly MasteryColorMask Colors;
            public readonly MasterySliderMask Sliders;

            public MasteryModeUiSpec(bool showLayers, MasteryColorMask colors, MasterySliderMask sliders)
            {
                ShowLayers = showLayers;
                Colors = colors;
                Sliders = sliders;
            }
        }

        private static readonly string[] MasteryColorNames =
        {
            "Deep",
            "Mid",
            "High",
            "Vein",
            "Fresnel"
        };

        private static MasteryModeUiSpec GetModeUiSpec(int mode)
        {
            switch (mode)
            {
                case 0:
                    return new MasteryModeUiSpec(false, MasteryColorMask.None, MasterySliderMask.None);
                case 1:
                    return new MasteryModeUiSpec(
                        true,
                        MasteryColorMask.All,
                        MasterySliderMask.Fresnel | MasterySliderMask.ScrollSpeed | MasterySliderMask.Parallax | MasterySliderMask.VeinIntensity | MasterySliderMask.Sparkles);
                case 2:
                    return new MasteryModeUiSpec(
                        true,
                        MasteryColorMask.All,
                        MasterySliderMask.Fresnel | MasterySliderMask.ScrollSpeed | MasterySliderMask.Parallax | MasterySliderMask.VeinIntensity);
                case 3:
                    return new MasteryModeUiSpec(true, MasteryColorMask.Fresnel, MasterySliderMask.Fresnel);
                case 4:
                    return new MasteryModeUiSpec(
                        true,
                        MasteryColorMask.Deep | MasteryColorMask.Mid | MasteryColorMask.High | MasteryColorMask.Fresnel,
                        MasterySliderMask.Fresnel | MasterySliderMask.Parallax);
                case 5:
                    return new MasteryModeUiSpec(
                        true,
                        MasteryColorMask.All,
                        MasterySliderMask.Fresnel | MasterySliderMask.ScrollSpeed);
                case 6:
                    return new MasteryModeUiSpec(
                        true,
                        MasteryColorMask.Deep | MasteryColorMask.Mid | MasteryColorMask.High,
                        MasterySliderMask.None);
                case 7:
                    return new MasteryModeUiSpec(
                        true,
                        MasteryColorMask.Deep | MasteryColorMask.Mid | MasteryColorMask.High | MasteryColorMask.Fresnel,
                        MasterySliderMask.Fresnel);
                case 8:
                    return new MasteryModeUiSpec(
                        true,
                        MasteryColorMask.All,
                        MasterySliderMask.Fresnel | MasterySliderMask.ScrollSpeed | MasterySliderMask.Parallax | MasterySliderMask.VeinIntensity | MasterySliderMask.Sparkles | MasterySliderMask.DarkMatterBo6Glitter);
                default:
                    return new MasteryModeUiSpec(
                        true,
                        MasteryColorMask.All,
                        MasterySliderMask.Fresnel | MasterySliderMask.ScrollSpeed | MasterySliderMask.Parallax | MasterySliderMask.VeinIntensity | MasterySliderMask.Sparkles);
            }
        }

        private static bool HasColor(MasteryColorMask mask, int idx) => ((int)mask & (1 << idx)) != 0;

        private static int CountColors(MasteryColorMask mask)
        {
            int count = 0;
            for (int i = 0; i < MasteryColorNames.Length; i++)
            {
                if (HasColor(mask, i))
                    count++;
            }
            return count;
        }

        private static int GetFirstColorIndex(MasteryColorMask mask)
        {
            for (int i = 0; i < MasteryColorNames.Length; i++)
            {
                if (HasColor(mask, i))
                    return i;
            }
            return 0;
        }

        private bool IsColorPickerOpenFor(string fieldKey)
        {
            return _colorPicker.IsOpen && string.Equals(_colorPicker.ActiveFieldKey, fieldKey, StringComparison.Ordinal);
        }

        private bool IsMode8ColorPickerOpen()
        {
            return IsColorPickerOpenFor(FieldGlitterCore)
                || IsColorPickerOpenFor(FieldGlitterBody)
                || IsColorPickerOpenFor(FieldGlitterRedHalo)
                || IsColorPickerOpenFor(FieldGlitterMagentaHalo)
                || IsColorPickerOpenFor(FieldNebulaColorA)
                || IsColorPickerOpenFor(FieldNebulaColorB)
                || IsColorPickerOpenFor(FieldNebulaColorC)
                || IsColorPickerOpenFor(FieldL2EmberColor);
        }

        public CamoPresetEditorPanel(CamoCatalog catalog, CamoMaterialManager materials, PreviewSession session, Func<bool> isTooltipsEnabled)
        {
            _catalog = catalog;
            _materials = materials;
            _session = session;
            _isTooltipsEnabled = isTooltipsEnabled;
        }

        public void ClosePopups() => _colorPicker.Close();

        public void Dispose() => _colorPicker.Dispose();

        public void Draw(CamoPreset preset, out string statusMessage, out string hoveredTooltip)
        {
            statusMessage = null;
            hoveredTooltip = null;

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
                _customSliderBounds.Clear();
                _colorPicker.Close();
            }

            bool dirty = false;
            bool captureHover = _isTooltipsEnabled != null && _isTooltipsEnabled() && !_colorPicker.IsOpen;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(UiLocale.T("Save JSON", "Сохранить JSON"), GUILayout.Height(24f)))
            {
                string savedPath = _catalog.SavePreset(preset);
                _session.MarkIconDirty();
                _materials.RefreshActivePreview();
                statusMessage = string.IsNullOrEmpty(savedPath)
                    ? UiLocale.T("Save failed.", "Ошибка сохранения.")
                    : UiLocale.F("Saved: {0}", "Сохранено: {0}", _catalog.GetDisplayRelativePath(savedPath));
            }
            if (GUILayout.Button(UiLocale.T("Copy JSON", "Копировать JSON"), GUILayout.Height(24f)))
            {
                GUIUtility.systemCopyBuffer = JsonConvert.SerializeObject(preset, Formatting.Indented);
                statusMessage = UiLocale.T("JSON copied to clipboard.", "JSON скопирован в буфер обмена.");
            }
            if (GUILayout.Button(UiLocale.T("Revert", "Отменить"), GUILayout.Width(72f), GUILayout.Height(24f)))
            {
                if (_catalog.ReloadPresetFromDisk(preset.Id, out string loadedPath))
                {
                    _customSliderBounds.Clear();
                    _session.MarkIconDirty();
                    _materials.RefreshActivePreview();
                    statusMessage = UiLocale.F("Reverted from {0}", "Откачено из {0}", _catalog.GetDisplayRelativePath(loadedPath));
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
            string detailTip = UiLocale.T(
                "OriginalDetailStrength (0.00-1.00)\nControls how strongly EFT's original normal map, scratches, engravings, and wear show through.\n0.00 = completely smooth paint\n0.45-0.60 = crisp factory markings\n1.00 = maximum stock relief",
                "OriginalDetailStrength (0.00-1.00)\nНасколько сильно через камо проступают родной рельеф (normal map), царапины, насечки и гравировки EFT.\n0.00 = идеально гладкая заливка\n0.45-0.60 = чёткие заводские детали\n1.00 = максимум родного износа");
            if (DrawFloatSlider(UiLocale.T("Wear/detail", "Рельеф/износ"), ref detail, 0f, 1f, 0.01f, detailTip, captureHover, ref hoveredTooltip))
            {
                preset.OriginalDetailStrength = detail;
                dirty = true;
            }

            float origGloss = preset.OriginalGlossStrength;
            string origGlossTip = UiLocale.T(
                "OriginalGlossStrength (0.00-1.00)\nBlends EFT's original surface roughness map into the camo.\n0.00 = pure preset Gloss (uniform finish even on matte polymer)\n0.50-0.75 = balanced factory variation\n1.00 = mostly follows original weapon roughness",
                "OriginalGlossStrength (0.00-1.00)\nПодмешивает родную карту глянца/шершавости EFT поверх настроек пресета.\n0.00 = чистый глянец пресета (равномерный металл/лак даже на матовом пластике)\n0.50-0.75 = баланс с родной фактурой\n1.00 = почти полностью родная шероховатость");
            if (DrawFloatSlider(UiLocale.T("Stock gloss", "Родной глянец"), ref origGloss, 0f, 1f, 0.01f, origGlossTip, captureHover, ref hoveredTooltip))
            {
                preset.OriginalGlossStrength = origGloss;
                dirty = true;
            }

            float studioRefl = preset.StudioReflection;
            string studioTip = UiLocale.T(
                "StudioReflection (0.00-2.00)\nAdds virtual studio softbox highlights so dark metallics and gloss black plastics stay readable in dim EFT lighting.\n0.00 = off (EFT world reflections only)\n0.30-0.85 = soft showroom sheen\n1.50-2.00 = bright mirror specular bands",
                "StudioReflection (0.00-2.00)\nДобавляет виртуальные студийные блики (софтбоксы), чтобы тёмные металлы и глянцевый пластик читались в полумраке EFT.\n0.00 = выкл (только свет сцены EFT)\n0.30-0.85 = мягкий студийный блик\n1.50-2.00 = яркий зеркальный блеск");
            if (DrawFloatSlider(UiLocale.T("Studio refl.", "Студийный блик"), ref studioRefl, 0f, 2f, 0.01f, studioTip, captureHover, ref hoveredTooltip))
            {
                preset.StudioReflection = studioRefl;
                dirty = true;
            }

            float baseScale = preset.TriplanarScale;
            string scaleTip = UiLocale.T(
                "TriplanarScale (0.25-8.00)\nBase pattern density in weapon coordinates (multiplied by the user Scale slider).\nLower = larger, zoomed-in pattern\nHigher = finer, more repeated pattern",
                "TriplanarScale (0.25-8.00)\nБазовая плотность узора в координатах оружия (дополнительно умножается на слайдер Масштаб).\nМеньше = крупнее рисунок\nБольше = мельче и чаще повторы");
            if (DrawFloatSlider(UiLocale.T("Base scale", "Баз. масштаб"), ref baseScale, 0.25f, 8f, 0.05f, scaleTip, captureHover, ref hoveredTooltip))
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
            string metallicTip = UiLocale.T(
                "Layer Metallic (0.00-1.00)\nControls metallic light response vs painted polymer/enamel.\n0.00 = matte/gloss paint or plastic\n0.50 = anodized / satin alloy\n0.90-1.00 = bare chrome, gold, or Damascus steel",
                "Metallic слоя (0.00-1.00)\nПереход между краской/пластиком и чистым металлом.\n0.00 = краска или пластик\n0.50 = анодированный / сатиновый сплав\n0.90-1.00 = чистый металл (хром, золото, дамаск)");
            if (DrawFloatSlider(UiLocale.T("Metallic", "Металлик"), ref metallic, 0f, 1f, 0.01f, metallicTip, captureHover, ref hoveredTooltip))
            {
                layer.Metallic = metallic;
                dirty = true;
            }

            float smoothness = layer.Smoothness;
            string smoothTip = UiLocale.T(
                "Layer Smoothness / Gloss (0.00-1.00)\nControls micro-roughness and sharpness of specular reflections.\n0.00-0.25 = matte chalk/rubber\n0.45-0.65 = satin finish\n0.85-1.00 = wet lacquer / mirror polish",
                "Глянец / Smoothness слоя (0.00-1.00)\nУправляет шириной и резкостью бликов на поверхности.\n0.00-0.25 = матовый\n0.45-0.65 = полуматовый / сатин\n0.85-1.00 = мокрый лак / зеркальная полировка");
            if (DrawFloatSlider(UiLocale.T("Gloss", "Глянец"), ref smoothness, 0f, 1f, 0.01f, smoothTip, captureHover, ref hoveredTooltip))
            {
                layer.Smoothness = smoothness;
                dirty = true;
            }

            float tiling = layer.Tiling > 0.05f ? layer.Tiling : 1f;
            string tilingTip = UiLocale.T(
                "Layer Tiling (0.20-6.00)\nExtra texture repeat multiplier for this layer only, stacked on top of Base Scale.\n1.00 = default\n> 1.00 = denser pattern on this layer",
                "Тайлинг слоя (0.20-6.00)\nОтдельный множитель повторения текстуры только для этого слоя поверх базового масштаба.\n1.00 = по умолчанию\n> 1.00 = мельче рисунок на этом слое");
            if (DrawFloatSlider(UiLocale.T("Tiling", "Тайлинг"), ref tiling, 0.2f, 6f, 0.05f, tilingTip, captureHover, ref hoveredTooltip))
            {
                layer.Tiling = tiling;
                dirty = true;
            }

            float texStrength = Mathf.Clamp01(layer.TextureStrength);
            string texStrengthTip = UiLocale.T(
                "Layer PNG Strength (0.00-1.00)\nBlends the layer PNG texture toward the solid layer color.\n0.00 = solid layer color only (hides PNG)\n0.30-0.50 = subtle faded pattern\n1.00 = full PNG contrast",
                "Сила PNG слоя (0.00-1.00)\nСмешивает текстуру PNG с основным цветом слоя.\n0.00 = только цвет слоя (скрыть PNG)\n0.30-0.50 = приглушённый узор\n1.00 = полная контрастность PNG");
            if (DrawFloatSlider(UiLocale.T("PNG Strength", "Сила PNG"), ref texStrength, 0f, 1f, 0.01f, texStrengthTip, captureHover, ref hoveredTooltip))
            {
                layer.TextureStrength = texStrength;
                dirty = true;
            }

            float emitInt = layer.EmissionIntensity;
            string emitTip = UiLocale.T(
                "Layer Emission Intensity (0.00-3.00)\nSelf-illumination glow visible in dark rooms and night raids (uses Emit color below).\n0.00 = no glow\n0.50 = subtle neon accent\n2.00-3.00 = bright bloom glow",
                "Интенсивность свечения слоя (0.00-3.00)\nСамосвечение слоя, заметное в темноте и ночных рейдах (цвет задаётся ниже).\n0.00 = без свечения\n0.50 = мягкая подсветка\n2.00-3.00 = яркое свечение с блумом");
            if (DrawFloatSlider(UiLocale.T("Emission", "Свечение"), ref emitInt, 0f, 3f, 0.01f, emitTip, captureHover, ref hoveredTooltip))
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
                    modeIdx = m.Mode;
                    _colorPicker.Close();
                    dirty = true;
                }
                GUILayout.EndHorizontal();

                Rect modeRowRect = GUILayoutUtility.GetLastRect();
                if (captureHover && Event.current.type == EventType.Repaint && _mouseInScrollView && modeRowRect.Contains(Event.current.mousePosition))
                {
                    hoveredTooltip = UiLocale.T(
                        "Mastery Shader Mode (click to cycle)\n0: Off = standard 3-layer camo\n1: DarkMatter = cosmic nebula + veins + stars\n2: Polyatomic = Voronoi crystal facets\n3: Metal = anisotropic metallic sheen\n4: Timascus = dual-depth parallax bands\n5: HarmonicBreach = converging animated mosaic\n6: Gloss/Matte = etched chrome/gloss (Mid + High) over matte base (Deep)\n7: Platinum Relief = light-responsive etched platinum metal (L1) + gloss-contour/pebbled-matte polymer (L2)\n8: DarkMatter BO6 = viscous fluid flow + stardust + reactive glitters & halos",
                        "Режим Mastery-шейдера (клик переключает)\n0: Выкл = обычный 3-слойный камо\n1: DarkMatter = космос + жилы + звёзды\n2: Polyatomic = кристаллы Вороного\n3: Metal = усиленный металлик-перелив\n4: Timascus = двухслойный параллакс\n5: HarmonicBreach = сходящаяся анимация плиток\n6: Глянец/Мат = травление/хром (Mid + High) по матовой базе (Deep)\n7: Рельефная платина = светозависимая платина с контурами (L1) + глянцевые линии/фактурный мат (L2)\n8: DarkMatter BO6 = вязкая материя + звёзды + реактивные блёстки и ореолы");
                }

                MasteryModeUiSpec spec = GetModeUiSpec(modeIdx);
                bool isDarkMatterBo6 = modeIdx == 8;

                if (spec.ShowLayers)
                {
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
                }

                if (spec.Colors != MasteryColorMask.None)
                {
                    if (!HasColor(spec.Colors, _selectedMasteryColor))
                    {
                        _selectedMasteryColor = GetFirstColorIndex(spec.Colors);
                        if (IsColorPickerOpenFor(FieldMasteryColor))
                            _colorPicker.Close();
                    }

                    if (CountColors(spec.Colors) > 1)
                    {
                        GUILayout.BeginHorizontal();
                        for (int i = 0; i < MasteryColorNames.Length; i++)
                        {
                            if (!HasColor(spec.Colors, i))
                                continue;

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
                    }

                    string mHex = GetMasteryColor(m, _selectedMasteryColor);
                    string masterySlot = MasteryColorNames[_selectedMasteryColor];
                    if (DrawColorRow(FieldMasteryColor, $"{masterySlot}:", $"Mastery: {masterySlot}", ref mHex))
                    {
                        SetMasteryColor(m, _selectedMasteryColor, mHex);
                        dirty = true;
                    }
                }
                else if (IsColorPickerOpenFor(FieldMasteryColor))
                {
                    _colorPicker.Close();
                }

                if ((spec.Sliders & MasterySliderMask.Fresnel) != 0)
                {
                    float fInt = m.FresnelIntensity;
                    string fIntTip = UiLocale.T(
                        "Fresnel Intensity (0.00-2.00)\nStrength of the grazing-angle colored rim iridescence along weapon edges.\n0.00 = no rim shift\n0.60-1.00 = noticeable edge sheen\n2.00 = strong neon rim glow",
                        "Сила эффекта Френеля (0.00-2.00)\nЯркость цветного перелива по краям и граням под острым углом.\n0.00 = выкл\n0.60-1.00 = заметный перелив граней\n2.00 = сильное неоновое свечение краёв");
                    if (DrawFloatSlider(UiLocale.T("Fresnel str.", "Френель сила"), ref fInt, 0f, 2f, 0.01f, fIntTip, captureHover, ref hoveredTooltip))
                    {
                        m.FresnelIntensity = fInt;
                        dirty = true;
                    }

                    float fPow = m.FresnelPower;
                    string fPowTip = UiLocale.T(
                        "Fresnel Power (0.50-8.00)\nControls how wide or narrow the grazing-angle rim band stays.\n0.50-1.50 = wide tint across the surface\n3.00-4.50 = focused on weapon edges\n8.00 = razor-thin edge outline",
                        "Степень Френеля (0.50-8.00)\nШирина зоны перелива по краям модели.\n0.50-1.50 = широкий оттенок на всю поверхность\n3.00-4.50 = акцент на гранях\n8.00 = очень тонкая каёмка");
                    if (DrawFloatSlider(UiLocale.T("Fresnel pow.", "Френель степ."), ref fPow, 0.5f, 8f, 0.05f, fPowTip, captureHover, ref hoveredTooltip))
                    {
                        m.FresnelPower = fPow;
                        dirty = true;
                    }
                }

                if ((spec.Sliders & MasterySliderMask.ScrollSpeed) != 0)
                {
                    float scroll = Mathf.Max(m.ScrollAx, 0f);
                    string scrollTip = UiLocale.T(
                        "Animation Speed (0.00-0.50)\nBase speed of animated camo motion (fluid flow, waves, or pulsing drift).\n0.00 = paused\n0.05-0.15 = smooth pace\n0.40-0.50 = fast animation",
                        "Скорость анимации (0.00-0.50)\nБазовая скорость движения анимированного камуфляжа (течение, волны, переливы).\n0.00 = пауза\n0.05-0.15 = плавный темп\n0.40-0.50 = быстрая анимация");
                    if (DrawFloatSlider(UiLocale.T("Anim. speed", "Скор. анимации"), ref scroll, 0f, 0.5f, 0.005f, scrollTip, captureHover, ref hoveredTooltip))
                    {
                        m.ScrollAx = scroll;
                        dirty = true;
                    }
                }

                if ((spec.Sliders & MasterySliderMask.Parallax) != 0)
                {
                    float parallax = m.ParallaxDepth;
                    string parallaxTip = UiLocale.T(
                        "Parallax Depth (0.00-0.15)\nSimulated depth of inner layers beneath the surface when tilting the gun (Modes 1, 2, 4, 8).\n0.00 = flat texture\n0.04-0.08 = crisp 3D depth\n0.15 = extreme depth (can ghost on thin parts)",
                        "Глубина параллакса (0.00-0.15)\nИмитация глубины внутреннего слоя под лаком при наклоне оружия (режимы 1, 2, 4, 8).\n0.00 = плоский рисунок\n0.04-0.08 = аккуратный 3D-объём\n0.15 = сильная глубина (может двоиться на тонких деталях)");
                    if (DrawFloatSlider(UiLocale.T("Parallax", "Параллакс"), ref parallax, 0f, 0.15f, 0.002f, parallaxTip, captureHover, ref hoveredTooltip))
                    {
                        m.ParallaxDepth = parallax;
                        dirty = true;
                    }
                }

                if ((spec.Sliders & MasterySliderMask.VeinIntensity) != 0)
                {
                    float veinInt = m.VeinIntensity;
                    string veinLabel = isDarkMatterBo6
                        ? UiLocale.T("FX Glow", "Свечение FX")
                        : UiLocale.T("Vein str.", "Интенс. жил");
                    string veinTip = isDarkMatterBo6
                        ? UiLocale.T(
                            "FX Glow (0.00-3.00)\nOverall self-illumination multiplier for Dark Matter BO6 (shader clamps minimum to 0.10).\n1.00 = default balance\n1.50-3.00 = brighter emissive look",
                            "Свечение FX (0.00-3.00)\nОбщий множитель самосвечения Dark Matter BO6 (в шейдере минимум ограничен до 0.10).\n1.00 = базовый баланс\n1.50-3.00 = более яркое свечение")
                        : UiLocale.T(
                            "Vein Intensity (0.00-3.00)\nBrightness of glowing plasma veins / crystal cell edges (Modes 1, 2).\n0.00 = hidden veins\n1.00-2.00 = bright emissive veins\n3.00 = maximum overdrive glow",
                            "Интенсивность жил / граней (0.00-3.00)\nЯркость светящихся прожилок и границ кристаллов (режимы 1, 2).\n0.00 = скрыть жилы\n1.00-2.00 = яркие светящиеся линии\n3.00 = максимальное свечение");
                    if (DrawFloatSlider(veinLabel, ref veinInt, 0f, 3f, 0.01f, veinTip, captureHover, ref hoveredTooltip))
                    {
                        m.VeinIntensity = veinInt;
                        dirty = true;
                    }
                }

                if ((spec.Sliders & MasterySliderMask.Sparkles) != 0)
                {
                    float sparkle = m.SparkleIntensity;
                    string sparkleTip = isDarkMatterBo6
                        ? UiLocale.T(
                            "Glitter Intensity (0.00-2.00)\nBrightness of golden-orange metallic flakes inside Dark Matter (does not affect background stars).\n0.00 = disable glitters\n1.00 = balanced gold-orange shimmer",
                            "Интенсивность блёсток (0.00-2.00)\nЯркость золотисто-оранжевых блёсток внутри материи (не влияет на фоновые звёзды).\n0.00 = полностью выключить блёстки\n1.00 = сбалансированное сияние")
                        : UiLocale.T(
                            "Sparkle Intensity (0.00-2.00)\nBrightness of twinkling micro-stars and metallic glitter flakes (Mode 1).\n0.00 = no sparkles\n0.50-1.25 = starry shimmer\n2.00 = intense glitter",
                            "Яркость искр / звёзд (0.00-2.00)\nМерцающие микрозвёзды и металлические блёстки (режим 1).\n0.00 = без искр\n0.50-1.25 = звёздное мерцание\n2.00 = яркие блёстки");
                    string sparkleLabel = isDarkMatterBo6 ? UiLocale.T("Glitter", "Блёстки") : UiLocale.T("Sparkles", "Искры");
                    if (DrawFloatSlider(sparkleLabel, ref sparkle, 0f, 2f, 0.01f, sparkleTip, captureHover, ref hoveredTooltip))
                    {
                        m.SparkleIntensity = sparkle;
                        dirty = true;
                    }
                }

                if ((spec.Sliders & MasterySliderMask.DarkMatterBo6Glitter) != 0)
                {
                    DrawDarkMatterBo6Controls(m, captureHover, ref hoveredTooltip, ref dirty);
                }
                else if (IsMode8ColorPickerOpen())
                {
                    _colorPicker.Close();
                }
            }

            DrawCustomShaderControls(preset, captureHover, ref hoveredTooltip, ref dirty);

            GUILayout.EndScrollView();
            Rect scrollRect = GUILayoutUtility.GetLastRect();
            if (Event.current.type == EventType.Repaint)
                _mouseInScrollView = scrollRect.Contains(Event.current.mousePosition);

            if (dirty)
            {
                _session.MarkIconDirty();
                _materials.RefreshActivePreview();
            }
        }

        private void DrawDarkMatterBo6Controls(
            MasteryEffectConfig m,
            bool captureHover,
            ref string hoveredTooltip,
            ref bool dirty)
        {
            bool customPal = GUILayout.Toggle(m.UseCustomPalette, UiLocale.T("Custom L1 palette", "Своя палитра L1"));
            if (customPal != m.UseCustomPalette)
            {
                m.UseCustomPalette = customPal;
                dirty = true;
            }

            float gDens = m.GlitterDensity;
            if (DrawFloatSlider(
                UiLocale.T("Glitter dens.", "Плотн. блёсток"),
                ref gDens, 0f, 2.5f, 0.05f,
                UiLocale.T("Glitter Density (0.00-2.50)\nMultiplier for golden-orange flake count across all reactivity levels.", "Плотность блёсток (0.00-2.50)\nМножитель количества золотисто-оранжевых блёсток на всех уровнях реактивности."),
                captureHover, ref hoveredTooltip))
            {
                m.GlitterDensity = gDens;
                dirty = true;
            }

            float gSize = m.GlitterSize;
            if (DrawFloatSlider(
                UiLocale.T("Glitter size", "Размер блёсток"),
                ref gSize, 0.2f, 2.5f, 0.05f,
                UiLocale.T("Glitter Size (0.20-2.50)\nGlobal size multiplier for metallic flakes (keeps 70/25/5 small/med/large distribution).", "Размер блёсток (0.20-2.50)\nОбщий масштаб частиц (сохраняет распределение 70/25/5 мелкие/средние/крупные)."),
                captureHover, ref hoveredTooltip))
            {
                m.GlitterSize = gSize;
                dirty = true;
            }

            float gSpeed = m.GlitterSpeed;
            if (DrawFloatSlider(
                UiLocale.T("Glitter speed", "Скор. блёсток"),
                ref gSpeed, 0f, 3f, 0.05f,
                UiLocale.T("Glitter Speed (0.00-3.00)\nHow fast golden-orange flakes drift along the fluid flow.", "Скорость движения блёсток (0.00-3.00)\nСкорость переноса блёсток потоками жидкости."),
                captureHover, ref hoveredTooltip))
            {
                m.GlitterSpeed = gSpeed;
                dirty = true;
            }

            float gTwInt = m.GlitterTwinkleIntensity;
            if (DrawFloatSlider(
                UiLocale.T("Twinkle str.", "Сила мерцания"),
                ref gTwInt, 0f, 1.5f, 0.01f,
                UiLocale.T("Twinkle Intensity (0.00-1.50)\nAmplitude of individual flake brightness modulation and specular glint flashes.", "Интенсивность мерцания (0.00-1.50)\nГлубина индивидуального перелива яркости и вспышек бликов."),
                captureHover, ref hoveredTooltip))
            {
                m.GlitterTwinkleIntensity = gTwInt;
                dirty = true;
            }

            float gTwSpd = m.GlitterTwinkleSpeed;
            if (DrawFloatSlider(
                UiLocale.T("Twinkle spd.", "Скор. мерцания"),
                ref gTwSpd, 0f, 3f, 0.05f,
                UiLocale.T("Twinkle Speed (0.00-3.00)\nFrequency multiplier for smooth per-flake twinkling (period ~0.8-2.5s at 1.00).", "Скорость мерцания (0.00-3.00)\nМножитель частоты плавного мерцания (период ~0.8-2.5 с при 1.00)."),
                captureHover, ref hoveredTooltip))
            {
                m.GlitterTwinkleSpeed = gTwSpd;
                dirty = true;
            }

            float gDef = m.GlitterDeformation;
            if (DrawFloatSlider(
                UiLocale.T("Glitter deform", "Деформ. блёсток"),
                ref gDef, 0f, 2f, 0.01f,
                UiLocale.T("Glitter Deformation (0.00-2.00)\nLimits how strongly fluid swirls nudge/warp flake coordinates without stretching them into stripes.", "Сила деформации блёсток (0.00-2.00)\nОграничивает влияние завихрений жидкости на форму блёсток (0.25 = без вытягивания в полосы)."),
                captureHover, ref hoveredTooltip))
            {
                m.GlitterDeformation = gDef;
                dirty = true;
            }

            GUILayout.Space(4f);
            float gMaxDens = m.GlitterMaxDensity;
            if (DrawFloatSlider(
                UiLocale.T("Max dens.", "Макс. плотность"),
                ref gMaxDens, 1f, 8f, 0.1f,
                UiLocale.T("Max Glitter Density at R=2.0 (1.00-8.00)\nControls peak cluster density without regenerating particle positions.", "Макс. плотность блёсток при R=2.0 (1.00-8.00)\nУправляет пиковой плотностью скоплений без перегенерации расположения."),
                captureHover, ref hoveredTooltip))
            {
                m.GlitterMaxDensity = gMaxDens;
                dirty = true;
            }

            float gMaxSize = m.GlitterMaxSize;
            if (DrawFloatSlider(
                UiLocale.T("Max size", "Макс. размер"),
                ref gMaxSize, 0.5f, 3f, 0.05f,
                UiLocale.T("Max Glitter Size at R=2.0 (0.50-3.00).", "Макс. размер блёсток при R=2.0 (0.50-3.00)."),
                captureHover, ref hoveredTooltip))
            {
                m.GlitterMaxSize = gMaxSize;
                dirty = true;
            }

            float gMaxBright = m.GlitterMaxBrightness;
            if (DrawFloatSlider(
                UiLocale.T("Max bright.", "Макс. яркость"),
                ref gMaxBright, 0f, 4f, 0.05f,
                UiLocale.T("Max Glitter Brightness at R=2.0 (0.00-4.00).", "Макс. яркость блёсток при R=2.0 (0.00-4.00)."),
                captureHover, ref hoveredTooltip))
            {
                m.GlitterMaxBrightness = gMaxBright;
                dirty = true;
            }

            float gMaxStretch = m.GlitterMaxStretch;
            if (DrawFloatSlider(
                UiLocale.T("Max stretch", "Макс. вытяг."),
                ref gMaxStretch, 0.5f, 4f, 0.05f,
                UiLocale.T("Max Flow-Aligned Elongation at R=2.0 (0.50-4.00).", "Макс. вытягивание вдоль потока при R=2.0 (0.50-4.00)."),
                captureHover, ref hoveredTooltip))
            {
                m.GlitterMaxStretch = gMaxStretch;
                dirty = true;
            }

            string gCoreHex = m.GlitterCoreColorHex ?? "#FFD044";
            if (DrawColorRow(FieldGlitterCore, UiLocale.T("Glitter core:", "Ядро блёст.:"), UiLocale.T("Glitter Core Color", "Цвет ядра блёсток"), ref gCoreHex))
            {
                m.GlitterCoreColorHex = gCoreHex;
                dirty = true;
            }

            string gBodyHex = m.GlitterBodyColorHex ?? "#FF7400";
            if (DrawColorRow(FieldGlitterBody, UiLocale.T("Glitter body:", "Тело блёст.:"), UiLocale.T("Glitter Body Color", "Цвет тела блёсток"), ref gBodyHex))
            {
                m.GlitterBodyColorHex = gBodyHex;
                dirty = true;
            }

            bool halosOn = GUILayout.Toggle(m.GlitterHalosEnabled, UiLocale.T("Glitter halos", "Ореолы блёсток"));
            if (halosOn != m.GlitterHalosEnabled)
            {
                m.GlitterHalosEnabled = halosOn;
                dirty = true;
            }

            if (m.GlitterHalosEnabled)
            {
                float rStr = m.GlitterRedHaloStrength;
                if (DrawFloatSlider(
                    UiLocale.T("Red halo str.", "Красн. ореол"),
                    ref rStr, 0f, 3f, 0.05f,
                    UiLocale.T("Inner Red Halo Strength at R=2.0 (0.00-3.00).", "Сила ближнего красного ореола при R=2.0 (0.00-3.00)."),
                    captureHover, ref hoveredTooltip))
                {
                    m.GlitterRedHaloStrength = rStr;
                    dirty = true;
                }

                float mStr = m.GlitterMagentaHaloStrength;
                if (DrawFloatSlider(
                    UiLocale.T("Mag. halo str.", "Мал. ореол"),
                    ref mStr, 0f, 3f, 0.05f,
                    UiLocale.T("Outer Magenta Halo Strength at R=2.0 (0.00-3.00).", "Сила дальнего малинового ореола при R=2.0 (0.00-3.00)."),
                    captureHover, ref hoveredTooltip))
                {
                    m.GlitterMagentaHaloStrength = mStr;
                    dirty = true;
                }

                float rRad = m.GlitterRedHaloRadius;
                if (DrawFloatSlider(
                    UiLocale.T("Red halo rad.", "Рад. красн."),
                    ref rRad, 1f, 4f, 0.05f,
                    UiLocale.T("Inner Red Halo Radius Multiplier (1.00-4.00).", "Множитель радиуса красного ореола (1.00-4.00)."),
                    captureHover, ref hoveredTooltip))
                {
                    m.GlitterRedHaloRadius = rRad;
                    dirty = true;
                }

                float mRad = m.GlitterMagentaHaloRadius;
                if (DrawFloatSlider(
                    UiLocale.T("Mag. halo rad.", "Рад. мал."),
                    ref mRad, 1f, 6f, 0.05f,
                    UiLocale.T("Outer Magenta Halo Radius Multiplier (1.00-6.00).", "Множитель радиуса малинового ореола (1.00-6.00)."),
                    captureHover, ref hoveredTooltip))
                {
                    m.GlitterMagentaHaloRadius = mRad;
                    dirty = true;
                }

                string rHex = m.GlitterRedHaloColorHex ?? "#FF183C";
                if (DrawColorRow(FieldGlitterRedHalo, UiLocale.T("Red halo:", "Красн.:"), UiLocale.T("Glitter Red Halo", "Красный ореол блёсток"), ref rHex))
                {
                    m.GlitterRedHaloColorHex = rHex;
                    dirty = true;
                }

                string mHexCol = m.GlitterMagentaHaloColorHex ?? "#FF006E";
                if (DrawColorRow(FieldGlitterMagentaHalo, UiLocale.T("Mag. halo:", "Малин.:"), UiLocale.T("Glitter Magenta Halo", "Малиновый ореол блёсток"), ref mHexCol))
                {
                    m.GlitterMagentaHaloColorHex = mHexCol;
                    dirty = true;
                }
            }
            else if (IsColorPickerOpenFor(FieldGlitterRedHalo) || IsColorPickerOpenFor(FieldGlitterMagentaHalo))
            {
                _colorPicker.Close();
            }

            GUILayout.Space(4f);
            bool starsOn = GUILayout.Toggle(m.StarsEnabled, UiLocale.T("Starfield", "Звёздный слой"));
            if (starsOn != m.StarsEnabled)
            {
                m.StarsEnabled = starsOn;
                dirty = true;
            }

            if (m.StarsEnabled)
            {
                float sInt = m.StarIntensity;
                if (DrawFloatSlider(
                    UiLocale.T("Star bright.", "Яркость звёзд"),
                    ref sInt, 0f, 2.5f, 0.05f,
                    UiLocale.T("Starfield Intensity (0.00-2.50)\nBrightness multiplier for deep background white/cool stars (independent of reactivity).", "Яркость звёзд (0.00-2.50)\nМножитель яркости фоновых белых/холодных звёзд (не зависит от реактивности)."),
                    captureHover, ref hoveredTooltip))
                {
                    m.StarIntensity = sInt;
                    dirty = true;
                }

                float sDens = m.StarDensity;
                if (DrawFloatSlider(
                    UiLocale.T("Star dens.", "Плотн. звёзд"),
                    ref sDens, 0f, 3f, 0.05f,
                    UiLocale.T("Starfield Density (0.00-3.00)\nControls how many background stars appear without changing their size.", "Плотность звёзд (0.00-3.00)\nКоличество звёзд на фоне без изменения их размера."),
                    captureHover, ref hoveredTooltip))
                {
                    m.StarDensity = sDens;
                    dirty = true;
                }

                float sSize = m.StarSize;
                if (DrawFloatSlider(
                    UiLocale.T("Star size", "Размер звёзд"),
                    ref sSize, 0.4f, 2.5f, 0.05f,
                    UiLocale.T("Starfield Size (0.40-2.50)\nGlobal size multiplier for background stars (preserves 80/18/2 small/med/large distribution).", "Размер звёзд (0.40-2.50)\nОбщий масштаб фоновых звёзд (сохраняет распределение 80/18/2)."),
                    captureHover, ref hoveredTooltip))
                {
                    m.StarSize = sSize;
                    dirty = true;
                }

                float sPar = m.StarParallax;
                if (DrawFloatSlider(
                    UiLocale.T("Star paral.", "Парал. звёзд"),
                    ref sPar, 0f, 4f, 0.05f,
                    UiLocale.T("Starfield Parallax Multiplier (0.00-4.00)\nDepth offset relative to matter parallax (1.50 = stars sit behind the fluid; 0.00 = flat).", "Параллакс звёзд (0.00-4.00)\nМножитель глубины относительно параллакса материи (1.50 = глубже жидкости; 0.00 = выкл)."),
                    captureHover, ref hoveredTooltip))
                {
                    m.StarParallax = sPar;
                    dirty = true;
                }

                float sOcc = m.StarOcclusion;
                if (DrawFloatSlider(
                    UiLocale.T("Star occl.", "Скрытие мат."),
                    ref sOcc, 0f, 1.5f, 0.05f,
                    UiLocale.T("Matter Occlusion Strength (0.00-1.50)\nHow strongly dense purple flows and bright veins obscure stars behind them.", "Скрытие звёзд материей (0.00-1.50)\nНасколько сильно плотные потоки и яркие прожилки перекрывают звёзды."),
                    captureHover, ref hoveredTooltip))
                {
                    m.StarOcclusion = sOcc;
                    dirty = true;
                }

                float sTw = m.StarTwinkle;
                if (DrawFloatSlider(
                    UiLocale.T("Star twinkle", "Мерц. звёзд"),
                    ref sTw, 0f, 2f, 0.05f,
                    UiLocale.T("Starfield Twinkle (0.00-2.00)\nAmplitude of gentle independent star brightness variation (0.00 = steady).", "Мерцание звёзд (0.00-2.00)\nСила плавного независимого мерцания звёзд (0.00 = без мерцания)."),
                    captureHover, ref hoveredTooltip))
                {
                    m.StarTwinkle = sTw;
                    dirty = true;
                }

                float sDrift = m.StarDriftSpeed;
                if (DrawFloatSlider(
                    UiLocale.T("Star drift", "Дрейф звёзд"),
                    ref sDrift, 0f, 1f, 0.05f,
                    UiLocale.T("Starfield Drift Speed (0.00-1.00)\nIndependent slow drift speed (0.00 = stationary space background).", "Дрейф звёзд (0.00-1.00)\nСкорость независимого медленного смещения звёздного поля (0.00 = неподвижно)."),
                    captureHover, ref hoveredTooltip))
                {
                    m.StarDriftSpeed = sDrift;
                    dirty = true;
                }
            }

            GUILayout.Space(4f);
            bool nebOn = GUILayout.Toggle(m.NebulaEnabled, UiLocale.T("Cosmic nebula", "Косм. туманность"));
            if (nebOn != m.NebulaEnabled)
            {
                m.NebulaEnabled = nebOn;
                dirty = true;
            }

            if (m.NebulaEnabled)
            {
                float nInt = Mathf.Clamp01(m.NebulaIntensity);
                if (DrawFloatSlider(
                    UiLocale.T("Tint strength", "Сила окраш."),
                    ref nInt, 0f, 1f, 0.01f,
                    UiLocale.T("Tint Strength (0.00-1.00)\nHow strongly the cosmic nebula color mask shifts the hue of fluid streams while preserving luminance and contrast.", "Сила окрашивания (0.00-1.00)\nНасколько сильно цветовая маска туманности меняет оттенок потоков материи с сохранением яркости и контраста."),
                    captureHover, ref hoveredTooltip))
                {
                    m.NebulaIntensity = nInt;
                    dirty = true;
                }

                float nDens = m.NebulaDensity;
                if (DrawFloatSlider(
                    UiLocale.T("Nebula dens.", "Плотн. туман."),
                    ref nDens, 0f, 2f, 0.05f,
                    UiLocale.T("Nebula Density (0.00-2.00)\nControls cloud coverage across the weapon (~40-60% at 1.00 while preserving dark space gaps).", "Плотность туманности (0.00-2.00)\nУправляет покрытием поверхности облаками (~40-60% при 1.00 с сохранением тёмных промежутков)."),
                    captureHover, ref hoveredTooltip))
                {
                    m.NebulaDensity = nDens;
                    dirty = true;
                }

                float nScale = m.NebulaScale;
                if (DrawFloatSlider(
                    UiLocale.T("Nebula scale", "Масшт. туман."),
                    ref nScale, 0.25f, 3f, 0.05f,
                    UiLocale.T("Nebula Scale (0.25-3.00)\nCloud size multiplier (1.00 = ~2-4x larger than fluid swirls).", "Масштаб туманности (0.25-3.00)\nРазмер облаков (1.00 = примерно в 2-4 раза крупнее потоков материи)."),
                    captureHover, ref hoveredTooltip))
                {
                    m.NebulaScale = nScale;
                    dirty = true;
                }

                float nSpeed = m.NebulaSpeed;
                if (DrawFloatSlider(
                    UiLocale.T("Nebula speed", "Скор. туман."),
                    ref nSpeed, 0f, 1.5f, 0.01f,
                    UiLocale.T("Nebula Speed (0.00-1.50)\nIndependent slow cloud drift speed (0.20 = ~15-25% of fluid speed).", "Скорость туманности (0.00-1.50)\nНезависимая скорость дрейфа облаков (0.20 = ~15-25% от скорости материи)."),
                    captureHover, ref hoveredTooltip))
                {
                    m.NebulaSpeed = nSpeed;
                    dirty = true;
                }

                float nPar = m.NebulaParallax;
                if (DrawFloatSlider(
                    UiLocale.T("Nebula paral.", "Парал. туман."),
                    ref nPar, 0f, 3f, 0.05f,
                    UiLocale.T("Nebula Parallax Multiplier (0.00-3.00)\nIntermediate depth between fluid (1.00) and stars (1.50).", "Параллакс туманности (0.00-3.00)\nПромежуточная глубина между материей и звёздами."),
                    captureHover, ref hoveredTooltip))
                {
                    m.NebulaParallax = nPar;
                    dirty = true;
                }

                string nebHexA = m.NebulaColorAHex ?? "#273BFF";
                if (DrawColorRow(FieldNebulaColorA, UiLocale.T("Nebula 1:", "Туман. 1:"), UiLocale.T("Nebula Blue", "Туманность: синий"), ref nebHexA))
                {
                    m.NebulaColorAHex = nebHexA;
                    dirty = true;
                }

                string nebHexB = m.NebulaColorBHex ?? "#7955FF";
                if (DrawColorRow(FieldNebulaColorB, UiLocale.T("Nebula 2:", "Туман. 2:"), UiLocale.T("Nebula Lavender", "Туманность: лавандовый"), ref nebHexB))
                {
                    m.NebulaColorBHex = nebHexB;
                    dirty = true;
                }

                string nebHexC = m.NebulaColorCHex ?? "#ED42C4";
                if (DrawColorRow(FieldNebulaColorC, UiLocale.T("Nebula 3:", "Туман. 3:"), UiLocale.T("Nebula Rose", "Туманность: розовый"), ref nebHexC))
                {
                    m.NebulaColorCHex = nebHexC;
                    dirty = true;
                }
            }
            else if (IsColorPickerOpenFor(FieldNebulaColorA)
                || IsColorPickerOpenFor(FieldNebulaColorB)
                || IsColorPickerOpenFor(FieldNebulaColorC))
            {
                _colorPicker.Close();
            }

            GUILayout.Space(4f);
            float l2Emb = m.L2EmberStrength;
            if (DrawFloatSlider(
                UiLocale.T("L2 embers", "Тление L2"),
                ref l2Emb, 0f, 3f, 0.05f,
                UiLocale.T("L2 Crevice Ember Strength (0.00-3.00)\nSmoldering reactive glow inside the deepest relief folds on Layer 2.", "Тление L2 (0.00-3.00)\nРеактивное тление углей в глубоких складках рельефа на слое L2."),
                captureHover, ref hoveredTooltip))
            {
                m.L2EmberStrength = l2Emb;
                dirty = true;
            }

            if (m.L2EmberStrength > 0.001f)
            {
                string embHex = m.L2EmberColorHex ?? "#FF4A08";
                if (DrawColorRow(FieldL2EmberColor, UiLocale.T("Ember col:", "Цвет тления:"), UiLocale.T("L2 Ember Color", "Цвет тления L2"), ref embHex))
                {
                    m.L2EmberColorHex = embHex;
                    dirty = true;
                }
            }
            else if (IsColorPickerOpenFor(FieldL2EmberColor))
            {
                _colorPicker.Close();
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

        private bool DrawFloatSlider(
            string label,
            ref float value,
            float min,
            float max,
            float step,
            string tooltip,
            bool captureHover,
            ref string hoveredTooltip)
        {
            GUILayout.BeginHorizontal();
            string valueText = step < 0.009f
                ? value.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)
                : value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            GUILayout.Label($"{label}: {valueText}", GUILayout.Width(134f));
            float raw = GUILayout.HorizontalSlider(value, min, max);
            float snapped = Mathf.Clamp(Mathf.Round(raw / step) * step, min, max);
            if (Mathf.Abs(snapped) < step * 0.25f)
                snapped = 0f;
            GUILayout.EndHorizontal();

            Rect rowRect = GUILayoutUtility.GetLastRect();
            if (captureHover && Event.current.type == EventType.Repaint && _mouseInScrollView && !string.IsNullOrEmpty(tooltip) && rowRect.Contains(Event.current.mousePosition))
                hoveredTooltip = tooltip;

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
            else if (string.Equals(key, FieldGlitterCore, StringComparison.Ordinal) && preset.Mastery != null)
            {
                preset.Mastery.GlitterCoreColorHex = changedHex;
            }
            else if (string.Equals(key, FieldGlitterBody, StringComparison.Ordinal) && preset.Mastery != null)
            {
                preset.Mastery.GlitterBodyColorHex = changedHex;
            }
            else if (string.Equals(key, FieldGlitterRedHalo, StringComparison.Ordinal) && preset.Mastery != null)
            {
                preset.Mastery.GlitterRedHaloColorHex = changedHex;
            }
            else if (string.Equals(key, FieldGlitterMagentaHalo, StringComparison.Ordinal) && preset.Mastery != null)
            {
                preset.Mastery.GlitterMagentaHaloColorHex = changedHex;
            }
            else if (string.Equals(key, FieldNebulaColorA, StringComparison.Ordinal) && preset.Mastery != null)
            {
                preset.Mastery.NebulaColorAHex = changedHex;
            }
            else if (string.Equals(key, FieldNebulaColorB, StringComparison.Ordinal) && preset.Mastery != null)
            {
                preset.Mastery.NebulaColorBHex = changedHex;
            }
            else if (string.Equals(key, FieldNebulaColorC, StringComparison.Ordinal) && preset.Mastery != null)
            {
                preset.Mastery.NebulaColorCHex = changedHex;
            }
            else if (string.Equals(key, FieldL2EmberColor, StringComparison.Ordinal) && preset.Mastery != null)
            {
                preset.Mastery.L2EmberColorHex = changedHex;
            }
            else if (key.StartsWith(FieldCustomColorPrefix, StringComparison.Ordinal) && preset.CustomShader?.Colors != null)
            {
                string propName = key.Substring(FieldCustomColorPrefix.Length);
                preset.CustomShader.Colors[propName] = changedHex;
            }
            else
            {
                return;
            }

            _session.MarkIconDirty();
            _materials.RefreshActivePreview();
        }

        private void DrawCustomShaderControls(
            CamoPreset preset,
            bool captureHover,
            ref string hoveredTooltip,
            ref bool dirty)
        {
            CustomShaderConfig cfg = preset?.CustomShader;
            if (cfg == null || string.IsNullOrWhiteSpace(cfg.ShaderName))
                return;

            GUILayout.Space(8f);
            string header = string.IsNullOrWhiteSpace(cfg.BundlePath)
                ? cfg.ShaderName
                : $"{cfg.ShaderName} ({System.IO.Path.GetFileName(cfg.BundlePath)})";
            GUILayout.Label(UiLocale.F("Shader: {0}", "Шейдер: {0}", header));

            if (cfg.Floats != null && cfg.Floats.Count > 0)
            {
                var keys = new List<string>(cfg.Floats.Keys);
                keys.Sort(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < keys.Count; i++)
                {
                    string k = keys[i];
                    float val = cfg.Floats[k];
                    float min;
                    float max;
                    float step;
                    if (ContainsIgnoreCase(k, "Angle"))
                    {
                        min = -180f;
                        max = 180f;
                        step = 0.5f;
                    }
                    else if (ContainsIgnoreCase(k, "Offset"))
                    {
                        min = -0.10f;
                        max = 0.10f;
                        step = 0.001f;
                    }
                    else if (ContainsIgnoreCase(k, "FlowSpeed"))
                    {
                        min = -0.5f;
                        max = 0.5f;
                        step = 0.005f;
                    }
                    else if (ContainsIgnoreCase(k, "Scroll"))
                    {
                        min = -1f;
                        max = 1f;
                        step = 0.01f;
                    }
                    else if (ContainsIgnoreCase(k, "Twinkle"))
                    {
                        min = 0f;
                        max = 3f;
                        step = 0.01f;
                    }
                    else if (ContainsIgnoreCase(k, "WarpStrength"))
                    {
                        min = 0f;
                        max = 0.5f;
                        step = 0.01f;
                    }
                    else if (ContainsIgnoreCase(k, "Speed"))
                    {
                        min = -1f;
                        max = 1f;
                        step = 0.01f;
                    }
                    else if (ContainsIgnoreCase(k, "Scale") || ContainsIgnoreCase(k, "Sharpness") || ContainsIgnoreCase(k, "Chaos"))
                    {
                        min = 0f;
                        max = 5f;
                        step = 0.01f;
                    }
                    else if (ContainsIgnoreCase(k, "Use"))
                    {
                        min = 0f;
                        max = 1f;
                        step = 1f;
                    }
                    else if (ContainsIgnoreCase(k, "Clip") || ContainsIgnoreCase(k, "Depth") || ContainsIgnoreCase(k, "Threshold")
                        || ContainsIgnoreCase(k, "Metallic") || ContainsIgnoreCase(k, "Smoothness") || ContainsIgnoreCase(k, "Floor")
                        || ContainsIgnoreCase(k, "Lift") || ContainsIgnoreCase(k, "Mix"))
                    {
                        min = 0f;
                        max = 1f;
                        step = 0.01f;
                    }
                    else if (ContainsIgnoreCase(k, "Gain") || ContainsIgnoreCase(k, "Brightness"))
                    {
                        min = 0f;
                        max = 3f;
                        step = 0.01f;
                    }
                    else if (ContainsIgnoreCase(k, "Saturation") || ContainsIgnoreCase(k, "Strength") || ContainsIgnoreCase(k, "Intensity")
                        || ContainsIgnoreCase(k, "Emission") || ContainsIgnoreCase(k, "Glow"))
                    {
                        min = 0f;
                        max = 2f;
                        step = 0.01f;
                    }
                    else
                    {
                        if (!_customSliderBounds.TryGetValue(k, out Vector2 bounds))
                        {
                            float bMin = val < 0f ? -2f : 0f;
                            float bMax = val < 0f ? 2f : (val <= 2f ? 2f : Mathf.Ceil(val * 1.5f));
                            bounds = new Vector2(bMin, bMax);
                            _customSliderBounds[k] = bounds;
                        }
                        min = bounds.x;
                        max = bounds.y;
                        step = 0.01f;
                    }
                    string shortLabel = k.TrimStart('_');
                    if (DrawFloatSlider(shortLabel, ref val, min, max, step, k, captureHover, ref hoveredTooltip))
                    {
                        cfg.Floats[k] = val;
                        dirty = true;
                    }
                }
            }

            if (cfg.Colors != null && cfg.Colors.Count > 0)
            {
                var keys = new List<string>(cfg.Colors.Keys);
                keys.Sort(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < keys.Count; i++)
                {
                    string k = keys[i];
                    string hex = cfg.Colors[k] ?? "#FFFFFF";
                    string shortLabel = k.TrimStart('_');
                    if (DrawColorRow(FieldCustomColorPrefix + k, shortLabel + ":", k, ref hex))
                    {
                        cfg.Colors[k] = hex;
                        dirty = true;
                    }
                }
            }
        }

        private static bool ContainsIgnoreCase(string text, string value)
        {
            return text != null && text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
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
