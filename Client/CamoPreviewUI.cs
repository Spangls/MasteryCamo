using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class CamoPreviewUI : IDisposable
    {
        private readonly string _pluginDir;
        private readonly CamoCatalog _catalog;
        private readonly CamoStore _store;
        private readonly PreviewSession _session;
        private readonly CamoMaterialManager _materials;
        private readonly CamoShaderProvider _shaderProvider;
        private readonly ManualLogSource _logger;

        private CamoCategory _selectedCategory = CamoCategory.All;
        private string _searchQuery = string.Empty;
        private string _debugStatus = string.Empty;
        private Vector2 _scrollPos;

        private bool _stylesReady;
        private Texture2D _bgTex;
        private Texture2D _cardTex;
        private Texture2D _selectedTex;
        private Texture2D _tooltipTex;
        private GUIStyle _panelStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _subHeaderStyle;
        private GUIStyle _tileButtonStyle;
        private GUIStyle _tileSelectedStyle;
        private GUIStyle _tooltipStyle;
        private GUIStyle _mutedStyle;

        public CamoPreviewUI(
            string pluginDir,
            CamoCatalog catalog,
            CamoStore store,
            PreviewSession session,
            CamoMaterialManager materials,
            CamoShaderProvider shaderProvider,
            ManualLogSource logger)
        {
            _pluginDir = pluginDir;
            _catalog = catalog;
            _store = store;
            _session = session;
            _materials = materials;
            _shaderProvider = shaderProvider;
            _logger = logger;
        }

        public void Draw()
        {
            if (!_session.IsOpen || _session.CurrentWeapon == null)
            {
                _session.IsPointerOverUI = false;
                return;
            }

            EnsureStyles();

            float panelWidth = Mathf.Clamp(Screen.width * 0.27f, 340f, 440f);
            float panelHeight = Mathf.Max(260f, Screen.height - 260f);
            var panelRect = new Rect(Screen.width - panelWidth - 16f, 56f, panelWidth, panelHeight);

            var screenMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            _session.IsPointerOverUI = panelRect.Contains(screenMouse);

            Weapon weapon = _session.CurrentWeapon;
            WeaponCamoAssignment currentAssignment = _store.Get(weapon.Id);
            string activePresetId = currentAssignment?.PresetId;
            CamoPreset activePreset = _catalog.FindById(activePresetId);
            CamoPreset hoveredPreset = null;

            GUILayout.BeginArea(panelRect, _panelStyle);
            GUILayout.BeginVertical();

            DrawHeader(weapon, activePreset);
            GUILayout.Space(4f);
            DrawCategoryToggles(currentAssignment);
            DrawTextureScaleSlider(currentAssignment, activePreset);
            GUILayout.Space(6f);
            DrawFilters();
            GUILayout.Space(6f);

            List<CamoPreset> filtered = FilterPresets();
            hoveredPreset = DrawTileGrid(filtered, panelWidth - 20f, activePresetId);

            GUILayout.Space(6f);
            DrawFooter(weapon);

            GUILayout.EndVertical();
            GUILayout.EndArea();

            if (hoveredPreset != null)
                DrawHoverTooltip(hoveredPreset, screenMouse);
        }

        public void Dispose()
        {
            DestroyTex(ref _bgTex);
            DestroyTex(ref _cardTex);
            DestroyTex(ref _selectedTex);
            DestroyTex(ref _tooltipTex);
            _stylesReady = false;
        }

        private void DrawHeader(Weapon weapon, CamoPreset activePreset)
        {
            string weaponName = weapon.ShortName.Localized(null);
            if (string.IsNullOrEmpty(weaponName))
                weaponName = weapon.ShortName;

            GUILayout.Label($"MASTERY CAMO: {weaponName}", _headerStyle);

            GUILayout.BeginHorizontal();
            string statusText = activePreset != null ? $"Выбрано: {activePreset.Name}" : "Выбрано: Сток";
            GUILayout.Label(statusText, _subHeaderStyle);
            GUILayout.FlexibleSpace();
            GUI.enabled = activePreset != null;
            if (GUILayout.Button("Сброс", GUILayout.Width(72f), GUILayout.Height(24f)))
            {
                if (_store.Clear(weapon.Id))
                {
                    _session.MarkIconDirty();
                    _materials.RefreshActivePreview();
                }
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private void DrawCategoryToggles(WeaponCamoAssignment assignment)
        {
            if (assignment == null)
                return;

            GUILayout.BeginHorizontal();
            bool optics = GUILayout.Toggle(assignment.PaintOptics, "Оптика");
            bool muzzles = GUILayout.Toggle(assignment.PaintMuzzles, "Дульник");
            bool mags = GUILayout.Toggle(assignment.PaintMagazines, "Магазин");
            bool tactical = GUILayout.Toggle(assignment.PaintTactical, "Тактика");
            GUILayout.EndHorizontal();

            if (optics != assignment.PaintOptics ||
                muzzles != assignment.PaintMuzzles ||
                mags != assignment.PaintMagazines ||
                tactical != assignment.PaintTactical)
            {
                assignment.PaintOptics = optics;
                assignment.PaintMuzzles = muzzles;
                assignment.PaintMagazines = mags;
                assignment.PaintTactical = tactical;
                _store.Set(assignment);
                _session.MarkIconDirty();
                _materials.RefreshActivePreview();
            }
        }

        private void DrawTextureScaleSlider(WeaponCamoAssignment assignment, CamoPreset preset)
        {
            if (assignment == null || !HasTextureLayer(preset))
                return;

            float currentScale = assignment.TextureScale > 0.05f ? Mathf.Clamp(assignment.TextureScale, 0.25f, 6.0f) : 1.0f;

            GUILayout.Space(2f);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Масштаб: {currentScale:0.00}x", GUILayout.Width(96f));
            float nextRaw = GUILayout.HorizontalSlider(currentScale, 0.25f, 6.0f);
            float nextScale = Mathf.Round(nextRaw * 20f) / 20f;
            if (GUILayout.Button("1x", GUILayout.Width(32f), GUILayout.Height(18f)))
                nextScale = 1.0f;
            GUILayout.EndHorizontal();

            if (Mathf.Abs(nextScale - currentScale) >= 0.04f)
            {
                assignment.TextureScale = nextScale;
                _store.Set(assignment);
                _session.MarkIconDirty();
                _materials.RefreshActivePreview();
            }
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

        private void DrawFilters()
        {
            GUILayout.BeginHorizontal();
            foreach (CamoCategory cat in Enum.GetValues(typeof(CamoCategory)))
            {
                bool active = _selectedCategory == cat;
                Color prevBg = GUI.backgroundColor;
                GUI.backgroundColor = active ? new Color(0.85f, 0.55f, 0.15f) : Color.white;
                if (GUILayout.Button(GetCategoryLabel(cat), GUILayout.Height(24f)))
                {
                    _selectedCategory = cat;
                    _scrollPos.y = 0f;
                }
                GUI.backgroundColor = prevBg;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Поиск:", GUILayout.Width(48f));
            _searchQuery = GUILayout.TextField(_searchQuery ?? string.Empty);
            if (!string.IsNullOrEmpty(_searchQuery) && GUILayout.Button("X", GUILayout.Width(24f)))
                _searchQuery = string.Empty;
            GUILayout.EndHorizontal();
        }

        private List<CamoPreset> FilterPresets()
        {
            IEnumerable<CamoPreset> query = _catalog.Presets;
            if (_selectedCategory != CamoCategory.All)
                query = query.Where(p => p.Category == _selectedCategory);

            if (!string.IsNullOrWhiteSpace(_searchQuery))
            {
                string term = _searchQuery.Trim();
                query = query.Where(p =>
                    (p.Name != null && p.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (p.Id != null && p.Id.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0));
            }

            return query.ToList();
        }

        private CamoPreset DrawTileGrid(List<CamoPreset> presets, float innerWidth, string activePresetId)
        {
            CamoPreset hovered = null;
            const int columns = 3;
            const float spacing = 8f;
            float tileSize = Mathf.Floor((innerWidth - 22f - spacing * (columns - 1)) / columns);
            tileSize = Mathf.Clamp(tileSize, 76f, 118f);

            int rows = Mathf.Max(1, Mathf.CeilToInt(presets.Count / (float)columns));
            float contentHeight = rows * (tileSize + spacing) + 8f;

            Rect viewRect = GUILayoutUtility.GetRect(innerWidth, 100f, GUILayout.ExpandHeight(true));
            var contentRect = new Rect(0f, 0f, viewRect.width - 18f, contentHeight);
            bool mouseInViewport = viewRect.Contains(Event.current.mousePosition);

            _scrollPos = GUI.BeginScrollView(viewRect, _scrollPos, contentRect);

            if (presets.Count == 0)
            {
                GUI.Label(new Rect(8f, 8f, contentRect.width - 16f, 30f), "Ничего не найдено.", _mutedStyle);
            }
            else
            {
                for (int i = 0; i < presets.Count; i++)
                {
                    int col = i % columns;
                    int row = i / columns;
                    var tileRect = new Rect(col * (tileSize + spacing), row * (tileSize + spacing), tileSize, tileSize);

                    CamoPreset preset = presets[i];
                    bool isSelected = string.Equals(preset.Id, activePresetId, StringComparison.OrdinalIgnoreCase);
                    Texture2D thumb = _catalog.GetThumbnail(preset.Id);

                    if (GUI.Button(tileRect, GUIContent.none, isSelected ? _tileSelectedStyle : _tileButtonStyle))
                        SelectPreset(preset);

                    if (thumb != null)
                    {
                        var imgRect = new Rect(tileRect.x + 4f, tileRect.y + 4f, tileRect.width - 8f, tileRect.height - 8f);
                        GUI.DrawTexture(imgRect, thumb, ScaleMode.ScaleAndCrop);
                    }

                    if (mouseInViewport && tileRect.Contains(Event.current.mousePosition))
                        hovered = preset;
                }
            }

            GUI.EndScrollView();
            return hovered;
        }

        private void SelectPreset(CamoPreset preset)
        {
            Weapon weapon = _session.CurrentWeapon;
            if (weapon == null || preset == null)
                return;

            WeaponCamoAssignment existing = _store.Get(weapon.Id) ?? new WeaponCamoAssignment
            {
                WeaponId = weapon.Id,
                WeaponTpl = weapon.StringTemplateId
            };
            existing.PresetId = preset.Id;
            _store.Set(existing);
            _session.MarkIconDirty();
            _materials.RefreshActivePreview();
        }

        private void DrawFooter(Weapon weapon)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Перезагрузить пресеты/маски", GUILayout.Height(24f)))
            {
                _catalog.Reload();
                _materials.ClearTextureCache();
                _session.MarkIconDirty();
                _materials.RefreshActivePreview();
                _debugStatus = $"Обновлено: {_catalog.Presets.Count} пресетов и маски.";
            }

            if (GUILayout.Button("Дамп текстур (_MainTex)", GUILayout.Height(24f)))
            {
                _debugStatus = TextureDumper.DumpWeaponTextures(
                    _pluginDir, _session.PreviewRootObject, weapon, _materials, _logger);
            }
            GUILayout.EndHorizontal();

            string defaultStatus = (_shaderProvider != null && _shaderProvider.IsAvailable)
                ? "Шейдер: MasteryUberCamo активен."
                : "Внимание: bundles\\masterycamo_shaders.bundle не найден (fallback режим).";
            string footerNote = string.IsNullOrEmpty(_debugStatus) ? defaultStatus : _debugStatus;
            GUILayout.Label(footerNote, _mutedStyle);
        }

        private void DrawHoverTooltip(CamoPreset preset, Vector2 screenMouse)
        {
            string desc = string.IsNullOrWhiteSpace(preset.Description) ? string.Empty : $"\n{preset.Description}";
            string text = $"{preset.Name} [{preset.Category}]{desc}";

            const float width = 270f;
            float height = _tooltipStyle.CalcHeight(new GUIContent(text), width - 16f) + 12f;
            float x = Mathf.Clamp(screenMouse.x - width - 14f, 8f, Screen.width - width - 8f);
            float y = Mathf.Clamp(screenMouse.y + 12f, 8f, Screen.height - height - 8f);

            GUI.Box(new Rect(x, y, width, height), text, _tooltipStyle);
        }

        private static string GetCategoryLabel(CamoCategory cat)
        {
            switch (cat)
            {
                case CamoCategory.All: return "Все";
                case CamoCategory.Mastery: return "Mastery";
                case CamoCategory.Military: return "Military";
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
