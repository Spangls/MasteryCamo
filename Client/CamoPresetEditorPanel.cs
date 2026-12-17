using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace MasteryCamo.Client
{
    /// <summary>
    /// Live IMGUI editor for tweaking CamoPreset layers, textures, gloss, studio reflections, and Mastery FX in real time.
    /// </summary>
    public sealed class CamoPresetEditorPanel
    {
        private readonly CamoCatalog _catalog;
        private readonly CamoMaterialManager _materials;
        private readonly PreviewSession _session;

        private Vector2 _scrollPos;
        private int _selectedLayer;
        private int _selectedMasteryColor;
        private bool _showTexturePicker;
        private string _texSearchQuery = string.Empty;
        private Vector2 _texListScroll;
        private List<string> _cachedTextureFiles;
        private GUIStyle _swatchStyle;

        private static readonly string[] MasteryModeNames =
        {
            "0: Выкл",
            "1: DarkMatter",
            "2: Polyatomic",
            "3: Metal",
            "4: Timascus",
            "5: HarmonicBreach"
        };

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

        public void Draw(CamoPreset preset, out string statusMessage)
        {
            statusMessage = null;

            if (preset == null)
            {
                GUILayout.Space(8f);
                GUILayout.Label("Сначала выберите камуфляж на вкладке «Камуфляжи».");
                GUILayout.FlexibleSpace();
                return;
            }

            if (_swatchStyle == null)
            {
                _swatchStyle = new GUIStyle(GUI.skin.box)
                {
                    normal = { background = Texture2D.whiteTexture }
                };
            }

            bool dirty = false;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Сохранить JSON", GUILayout.Height(24f)))
            {
                string savedPath = _catalog.SavePreset(preset);
                _session.MarkIconDirty();
                _materials.RefreshActivePreview();
                statusMessage = string.IsNullOrEmpty(savedPath) ? "Ошибка сохранения." : $"Сохранено: {System.IO.Path.GetFileName(savedPath)}";
            }
            if (GUILayout.Button("Копировать JSON", GUILayout.Height(24f)))
            {
                GUIUtility.systemCopyBuffer = JsonConvert.SerializeObject(preset, Formatting.Indented);
                statusMessage = "JSON скопирован в буфер обмена.";
            }
            if (GUILayout.Button("Отменить", GUILayout.Width(72f), GUILayout.Height(24f)))
            {
                if (_catalog.ReloadPresetFromDisk(preset.Id))
                {
                    _session.MarkIconDirty();
                    _materials.RefreshActivePreview();
                    statusMessage = $"Откачено из camos\\{preset.Id}.json";
                }
                else
                {
                    statusMessage = "Файл на диске не найден.";
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label($"Пресет: {preset.Name} ({preset.Id})");
            GUILayout.Space(2f);

            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

            // Global surface & shader settings
            float detail = preset.OriginalDetailStrength;
            if (DrawFloatSlider("Рельеф/износ", ref detail, 0f, 1f, 0.01f))
            {
                preset.OriginalDetailStrength = detail;
                dirty = true;
            }

            float origGloss = preset.OriginalGlossStrength;
            if (DrawFloatSlider("Родной глянец", ref origGloss, 0f, 1f, 0.01f))
            {
                preset.OriginalGlossStrength = origGloss;
                dirty = true;
            }

            float studioRefl = preset.StudioReflection;
            if (DrawFloatSlider("Студийный блик", ref studioRefl, 0f, 2f, 0.02f))
            {
                preset.StudioReflection = studioRefl;
                dirty = true;
            }

            float baseScale = preset.TriplanarScale;
            if (DrawFloatSlider("Баз. масштаб", ref baseScale, 0.25f, 8f, 0.05f))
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
                string label = i == 0 ? "Слой 1: Основа" : (i == 1 ? "Слой 2: Обвесы" : "Слой 3: Детали");
                if (GUILayout.Button(label, GUILayout.Height(22f)))
                    _selectedLayer = i;
            }
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            CamoLayerConfig layer = GetOrCreateLayer(preset, _selectedLayer);
            GUILayout.Space(4f);

            string colorHex = layer.ColorHex ?? "#FFFFFF";
            if (DrawColorEditor("Цвет:", ref colorHex))
            {
                layer.ColorHex = colorHex;
                dirty = true;
            }

            float metallic = layer.Metallic;
            if (DrawFloatSlider("Металлик", ref metallic, 0f, 1f, 0.01f))
            {
                layer.Metallic = metallic;
                dirty = true;
            }

            float smoothness = layer.Smoothness;
            if (DrawFloatSlider("Глянец", ref smoothness, 0f, 1f, 0.01f))
            {
                layer.Smoothness = smoothness;
                dirty = true;
            }

            float tiling = layer.Tiling > 0.05f ? layer.Tiling : 1f;
            if (DrawFloatSlider("Тайлинг", ref tiling, 0.2f, 6f, 0.05f))
            {
                layer.Tiling = tiling;
                dirty = true;
            }

            float emitInt = layer.EmissionIntensity;
            if (DrawFloatSlider("Свечение", ref emitInt, 0f, 3f, 0.02f))
            {
                layer.EmissionIntensity = emitInt;
                dirty = true;
            }

            if (layer.EmissionIntensity > 0.01f)
            {
                string emitHex = layer.EmissionHex ?? "#000000";
                if (DrawColorEditor("Цвет свеч.:", ref emitHex))
                {
                    layer.EmissionHex = emitHex;
                    dirty = true;
                }
            }

            // Texture picker
            GUILayout.Space(4f);
            string texLabel = string.IsNullOrWhiteSpace(layer.TexturePath) ? "(Нет)" : layer.TexturePath;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"PNG: {texLabel}", GUILayout.ExpandWidth(true));
            if (GUILayout.Button(_showTexturePicker ? "Скрыть" : "Выбрать PNG", GUILayout.Width(90f), GUILayout.Height(20f)))
            {
                _showTexturePicker = !_showTexturePicker;
                if (_showTexturePicker && _cachedTextureFiles == null)
                    _cachedTextureFiles = _catalog.ListTextureFiles(_texSearchQuery);
            }
            GUILayout.EndHorizontal();

            if (_showTexturePicker)
            {
                if (DrawTexturePicker(layer, ref dirty))
                    statusMessage = "Кэш текстур обновлён.";
            }

            // Mastery FX block
            GUILayout.Space(8f);
            if (preset.Mastery == null)
            {
                if (GUILayout.Button("Включить Mastery FX", GUILayout.Height(24f)))
                {
                    preset.Mastery = new MasteryEffectConfig { Mode = 3, ApplyToLayer1 = true };
                    dirty = true;
                }
            }
            else
            {
                MasteryEffectConfig m = preset.Mastery;
                GUILayout.BeginHorizontal();
                int modeIdx = Mathf.Clamp(m.Mode, 0, MasteryModeNames.Length - 1);
                GUILayout.Label("Mastery FX:", GUILayout.Width(76f));
                if (GUILayout.Button(MasteryModeNames[modeIdx], GUILayout.Height(20f)))
                {
                    m.Mode = (m.Mode + 1) % MasteryModeNames.Length;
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
                        _selectedMasteryColor = i;
                }
                GUI.backgroundColor = prevBg;
                GUILayout.EndHorizontal();

                string mHex = GetMasteryColor(m, _selectedMasteryColor);
                if (DrawColorEditor($"{MasteryColorNames[_selectedMasteryColor]}:", ref mHex))
                {
                    SetMasteryColor(m, _selectedMasteryColor, mHex);
                    dirty = true;
                }

                float fInt = m.FresnelIntensity;
                if (DrawFloatSlider("Френель сила", ref fInt, 0f, 2f, 0.02f))
                {
                    m.FresnelIntensity = fInt;
                    dirty = true;
                }

                float fPow = m.FresnelPower;
                if (DrawFloatSlider("Френель степ.", ref fPow, 0.5f, 8f, 0.05f))
                {
                    m.FresnelPower = fPow;
                    dirty = true;
                }

                float scroll = m.ScrollAx;
                if (DrawFloatSlider("Скорость волны", ref scroll, 0f, 0.5f, 0.005f))
                {
                    m.ScrollAx = scroll;
                    dirty = true;
                }

                float parallax = m.ParallaxDepth;
                if (DrawFloatSlider("Параллакс", ref parallax, 0f, 0.15f, 0.002f))
                {
                    m.ParallaxDepth = parallax;
                    dirty = true;
                }

                float veinInt = m.VeinIntensity;
                if (DrawFloatSlider("Интенс. жил", ref veinInt, 0f, 3f, 0.02f))
                {
                    m.VeinIntensity = veinInt;
                    dirty = true;
                }

                float sparkle = m.SparkleIntensity;
                if (DrawFloatSlider("Искры", ref sparkle, 0f, 2f, 0.02f))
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
            if (GUILayout.Button("Убрать", GUILayout.Width(54f), GUILayout.Height(18f)))
            {
                layer.TexturePath = string.Empty;
                dirty = true;
            }
            if (GUILayout.Button("Обновить", GUILayout.Width(68f), GUILayout.Height(18f)))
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
                GUILayout.Label($"Показано {limit} из {list.Count} (уточните поиск)");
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

        private bool DrawColorEditor(string label, ref string hex)
        {
            Color col = ParseHex(hex, Color.white);
            bool changed = false;

            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(76f));
            Color prevCol = GUI.color;
            GUI.color = new Color(col.r, col.g, col.b, 1f);
            GUILayout.Box(GUIContent.none, _swatchStyle, GUILayout.Width(24f), GUILayout.Height(18f));
            GUI.color = prevCol;

            string edited = GUILayout.TextField(hex ?? "#FFFFFF", 9, GUILayout.Width(78f));
            if (!string.Equals(edited, hex, StringComparison.OrdinalIgnoreCase) &&
                edited.StartsWith("#") && edited.Length == 7 &&
                ColorUtility.TryParseHtmlString(edited, out Color parsed))
            {
                hex = edited.ToUpperInvariant();
                col = parsed;
                changed = true;
            }
            GUILayout.EndHorizontal();

            int r = Mathf.RoundToInt(col.r * 255f);
            int g = Mathf.RoundToInt(col.g * 255f);
            int b = Mathf.RoundToInt(col.b * 255f);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"R:{r}", GUILayout.Width(38f));
            int nr = Mathf.RoundToInt(GUILayout.HorizontalSlider(r, 0f, 255f));
            GUILayout.Label($"G:{g}", GUILayout.Width(38f));
            int ng = Mathf.RoundToInt(GUILayout.HorizontalSlider(g, 0f, 255f));
            GUILayout.Label($"B:{b}", GUILayout.Width(38f));
            int nb = Mathf.RoundToInt(GUILayout.HorizontalSlider(b, 0f, 255f));
            GUILayout.EndHorizontal();

            if (nr != r || ng != g || nb != b)
            {
                hex = $"#{nr:X2}{ng:X2}{nb:X2}";
                changed = true;
            }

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
