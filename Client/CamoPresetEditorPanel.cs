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
                default: return idx.ToString();
            }
        }

        private const int MasteryModeCount = 8;

        private static readonly string[] MasteryColorNames =
        {
            "Deep",
            "Mid",
            "High",
            "Vein",
            "Fresnel"
        };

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
            if (DrawFloatSlider(UiLocale.T("Studio refl.", "Студийный блик"), ref studioRefl, 0f, 2f, 0.02f, studioTip, captureHover, ref hoveredTooltip))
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
            if (DrawFloatSlider(UiLocale.T("Emission", "Свечение"), ref emitInt, 0f, 3f, 0.02f, emitTip, captureHover, ref hoveredTooltip))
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

                Rect modeRowRect = GUILayoutUtility.GetLastRect();
                if (captureHover && Event.current.type == EventType.Repaint && _mouseInScrollView && modeRowRect.Contains(Event.current.mousePosition))
                {
                    hoveredTooltip = UiLocale.T(
                        "Mastery Shader Mode (click to cycle)\n0: Off = standard 3-layer camo\n1: DarkMatter = cosmic nebula + veins + stars\n2: Polyatomic = Voronoi crystal facets\n3: Metal = anisotropic metallic sheen\n4: Timascus = dual-depth parallax bands\n5: HarmonicBreach = converging animated mosaic\n6: Gloss/Matte = etched chrome/gloss (Mid + High) over matte base (Deep)\n7: Platinum Relief = light-responsive etched platinum metal (L1) + gloss-contour/pebbled-matte polymer (L2)",
                        "Режим Mastery-шейдера (клик переключает)\n0: Выкл = обычный 3-слойный камо\n1: DarkMatter = космос + жилы + звёзды\n2: Polyatomic = кристаллы Вороного\n3: Metal = усиленный металлик-перелив\n4: Timascus = двухслойный параллакс\n5: HarmonicBreach = сходящаяся анимация плиток\n6: Глянец/Мат = травление/хром (Mid + High) по матовой базе (Deep)\n7: Рельефная платина = светозависимая платина с контурами (L1) + глянцевые линии/фактурный мат (L2)");
                }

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
                string fIntTip = UiLocale.T(
                    "Fresnel Intensity (0.00-2.00)\nStrength of the grazing-angle colored rim iridescence along weapon edges.\n0.00 = no rim shift\n0.60-1.00 = noticeable edge sheen\n2.00 = strong neon rim glow",
                    "Сила эффекта Френеля (0.00-2.00)\nЯркость цветного перелива по краям и граням под острым углом.\n0.00 = выкл\n0.60-1.00 = заметный перелив граней\n2.00 = сильное неоновое свечение краёв");
                if (DrawFloatSlider(UiLocale.T("Fresnel str.", "Френель сила"), ref fInt, 0f, 2f, 0.02f, fIntTip, captureHover, ref hoveredTooltip))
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

                bool isHarmonic = m.Mode == 5;
                float minScroll = isHarmonic ? 0.05f : 0f;
                float scroll = Mathf.Max(m.ScrollAx, minScroll);
                string scrollTip = isHarmonic
                    ? UiLocale.T(
                        "Wave Speed (0.05-0.50)\nAnimation speed for Harmonic Breach converging wave sweeps (Mode 5).\n0.05 = minimum slow sweep (continuous animation)\n0.10-0.18 = smooth pulse\n0.40-0.50 = fast pulse",
                        "Скорость волны (0.05-0.50)\nСкорость сходящихся волн Harmonic Breach (режим 5).\n0.05 = минимальная медленная волна (постоянная анимация)\n0.10-0.18 = плавный импульс\n0.40-0.50 = быстрый перелив")
                    : UiLocale.T(
                        "Scroll / Wave Speed (0.00-0.50)\nAnimation speed for drifting cosmic plasma (Mode 1/4).\n0.00 = frozen animation\n0.05-0.15 = smooth flow\n0.40-0.50 = fast pulse",
                        "Скорость волны / анимации (0.00-0.50)\nСкорость течения космоса (режим 1/4).\n0.00 = анимация на паузе\n0.05-0.15 = плавное течение\n0.40-0.50 = быстрый перелив");
                if (DrawFloatSlider(UiLocale.T("Wave speed", "Скорость волны"), ref scroll, minScroll, 0.5f, 0.005f, scrollTip, captureHover, ref hoveredTooltip))
                {
                    m.ScrollAx = scroll;
                    dirty = true;
                }

                float parallax = m.ParallaxDepth;
                string parallaxTip = UiLocale.T(
                    "Parallax Depth (0.00-0.15)\nSimulated depth of inner starfield/crystal layers beneath the surface when tilting the gun (Modes 1, 2, 4).\n0.00 = flat texture\n0.04-0.08 = crisp 3D depth\n0.15 = extreme depth (can ghost on thin parts)",
                    "Глубина параллакса (0.00-0.15)\nИмитация глубины внутреннего слоя под лаком при наклоне оружия (режимы 1, 2, 4).\n0.00 = плоский рисунок\n0.04-0.08 = аккуратный 3D-объём\n0.15 = сильная глубина (может двоиться на тонких деталях)");
                if (DrawFloatSlider(UiLocale.T("Parallax", "Параллакс"), ref parallax, 0f, 0.15f, 0.002f, parallaxTip, captureHover, ref hoveredTooltip))
                {
                    m.ParallaxDepth = parallax;
                    dirty = true;
                }

                float veinInt = m.VeinIntensity;
                string veinTip = UiLocale.T(
                    "Vein Intensity (0.00-3.00)\nBrightness of glowing plasma veins / crystal cell edges (Modes 1, 2).\n0.00 = hidden veins\n1.00-2.00 = bright emissive veins\n3.00 = maximum overdrive glow",
                    "Интенсивность жил / граней (0.00-3.00)\nЯркость светящихся прожилок и границ кристаллов (режимы 1, 2).\n0.00 = скрыть жилы\n1.00-2.00 = яркие светящиеся линии\n3.00 = максимальное свечение");
                if (DrawFloatSlider(UiLocale.T("Vein str.", "Интенс. жил"), ref veinInt, 0f, 3f, 0.02f, veinTip, captureHover, ref hoveredTooltip))
                {
                    m.VeinIntensity = veinInt;
                    dirty = true;
                }

                float sparkle = m.SparkleIntensity;
                string sparkleTip = UiLocale.T(
                    "Sparkle Intensity (0.00-2.00)\nBrightness of twinkling micro-stars and metallic glitter flakes (Mode 1).\n0.00 = no sparkles\n0.50-1.25 = starry shimmer\n2.00 = intense glitter",
                    "Яркость искр / звёзд (0.00-2.00)\nМерцающие микрозвёзды и металлические блёстки (режим 1).\n0.00 = без искр\n0.50-1.25 = звёздное мерцание\n2.00 = яркие блёстки");
                if (DrawFloatSlider(UiLocale.T("Sparkles", "Искры"), ref sparkle, 0f, 2f, 0.02f, sparkleTip, captureHover, ref hoveredTooltip))
                {
                    m.SparkleIntensity = sparkle;
                    dirty = true;
                }
            }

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
            GUILayout.Label($"{label}: {value:0.00}", GUILayout.Width(134f));
            float raw = GUILayout.HorizontalSlider(value, min, max);
            float snapped = Mathf.Clamp(Mathf.Round(raw / step) * step, min, max);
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
