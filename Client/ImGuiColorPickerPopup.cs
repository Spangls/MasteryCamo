using System;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class ImGuiColorPickerPopup : IDisposable
    {
        private const int WheelTexSize = 160;
        private const float WheelDisplaySize = 156f;
        private const float ValueBarWidth = 20f;

        private string _title = string.Empty;
        private Color _originalColor = Color.white;
        private float _h;
        private float _s;
        private float _v = 1f;
        private string _hexField = "#FFFFFF";
        private bool _draggingWheel;
        private bool _draggingValue;

        private bool _stylesReady;
        private Texture2D _bgTex;
        private Texture2D _wheelTex;
        private Texture2D _valueBarTex;
        private GUIStyle _popupStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _swatchStyle;

        public bool IsOpen { get; private set; }
        public string ActiveFieldKey { get; private set; } = string.Empty;
        public Rect PopupRect { get; private set; }

        public void OpenOrToggle(string fieldKey, string title, Color currentColor)
        {
            if (IsOpen && string.Equals(ActiveFieldKey, fieldKey, StringComparison.Ordinal))
            {
                Close();
                return;
            }

            IsOpen = true;
            ActiveFieldKey = fieldKey ?? string.Empty;
            _title = title ?? string.Empty;
            _originalColor = new Color(currentColor.r, currentColor.g, currentColor.b, 1f);
            SetFromColor(_originalColor);
            _draggingWheel = false;
            _draggingValue = false;
        }

        public void Close()
        {
            IsOpen = false;
            ActiveFieldKey = string.Empty;
            PopupRect = Rect.zero;
            _draggingWheel = false;
            _draggingValue = false;
        }

        public void SyncColor(string fieldKey, Color currentColor)
        {
            if (IsOpen && string.Equals(ActiveFieldKey, fieldKey, StringComparison.Ordinal))
                SetFromColor(new Color(currentColor.r, currentColor.g, currentColor.b, 1f));
        }

        public bool Draw(Rect rightPanelRect, out string changedHex)
        {
            changedHex = null;
            if (!IsOpen)
            {
                PopupRect = Rect.zero;
                return false;
            }

            EnsureResources();

            const float width = 266f;
            const float height = 336f;
            float x = Mathf.Max(16f, rightPanelRect.x - width - 10f);
            float y = Mathf.Clamp(rightPanelRect.y + 40f, 56f, Mathf.Max(56f, Screen.height - height - 24f));
            PopupRect = new Rect(x, y, width, height);

            Event ev = Event.current;
            if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape)
            {
                ev.Use();
                Close();
                return false;
            }

            bool changed = false;
            Color currentCol = Color.HSVToRGB(_h, _s, _v);

            GUILayout.BeginArea(PopupRect, _popupStyle);
            GUILayout.BeginVertical();

            // Header
            GUILayout.BeginHorizontal();
            GUILayout.Label(_title, _titleStyle, GUILayout.ExpandWidth(true));
            if (GUILayout.Button("X", GUILayout.Width(24f), GUILayout.Height(20f)))
            {
                Close();
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
                GUILayout.EndArea();
                return false;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);

            // Wheel + Value Bar + Current/Original Swatches
            GUILayout.BeginHorizontal();

            Rect wheelRect = GUILayoutUtility.GetRect(WheelDisplaySize, WheelDisplaySize, GUILayout.Width(WheelDisplaySize), GUILayout.Height(WheelDisplaySize));
            GUI.DrawTexture(wheelRect, _wheelTex, ScaleMode.StretchToFill);
            changed |= HandleWheelInput(wheelRect, ref currentCol);
            DrawWheelMarker(wheelRect);

            GUILayout.Space(6f);

            Rect valueRect = GUILayoutUtility.GetRect(ValueBarWidth, WheelDisplaySize, GUILayout.Width(ValueBarWidth), GUILayout.Height(WheelDisplaySize));
            Color prevGuiCol = GUI.color;
            GUI.color = Color.HSVToRGB(_h, _s, 1f);
            GUI.DrawTexture(valueRect, _valueBarTex, ScaleMode.StretchToFill);
            GUI.color = prevGuiCol;
            changed |= HandleValueBarInput(valueRect, ref currentCol);
            DrawValueMarker(valueRect);

            GUILayout.Space(6f);

            GUILayout.BeginVertical(GUILayout.Width(54f));
            GUI.color = currentCol;
            GUILayout.Box(GUIContent.none, _swatchStyle, GUILayout.Width(52f), GUILayout.Height(68f));
            GUI.color = prevGuiCol;

            GUILayout.Space(4f);
            Rect origRect = GUILayoutUtility.GetRect(52f, 68f, GUILayout.Width(52f), GUILayout.Height(68f));
            if (GUI.Button(origRect, GUIContent.none))
            {
                SetFromColor(_originalColor);
                currentCol = _originalColor;
                changed = true;
            }
            GUI.color = new Color(_originalColor.r, _originalColor.g, _originalColor.b, 1f);
            GUI.DrawTexture(new Rect(origRect.x + 2f, origRect.y + 2f, origRect.width - 4f, origRect.height - 4f), Texture2D.whiteTexture);
            float origLuma = 0.299f * _originalColor.r + 0.587f * _originalColor.g + 0.114f * _originalColor.b;
            GUI.color = origLuma > 0.55f ? Color.black : Color.white;
            GUI.Label(origRect, UiLocale.T("Orig", "Исх."), new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 11 });
            GUI.color = prevGuiCol;
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            GUILayout.Space(6f);

            // Hex row
            GUILayout.BeginHorizontal();
            GUILayout.Label("Hex:", GUILayout.Width(36f));
            string editedHex = GUILayout.TextField(_hexField ?? "#FFFFFF", 9, GUILayout.Width(86f));
            if (!string.Equals(editedHex, _hexField, StringComparison.Ordinal))
            {
                _hexField = editedHex;
                if (editedHex.StartsWith("#") && editedHex.Length == 7 && ColorUtility.TryParseHtmlString(editedHex, out Color parsed))
                {
                    SetFromColor(parsed);
                    currentCol = parsed;
                    changed = true;
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            // Compact RGB sliders
            int r = Mathf.RoundToInt(currentCol.r * 255f);
            int g = Mathf.RoundToInt(currentCol.g * 255f);
            int b = Mathf.RoundToInt(currentCol.b * 255f);

            bool rgbChanged = false;
            rgbChanged |= DrawRgbRow("R", ref r);
            rgbChanged |= DrawRgbRow("G", ref g);
            rgbChanged |= DrawRgbRow("B", ref b);
            if (rgbChanged)
            {
                Color next = new Color(r / 255f, g / 255f, b / 255f, 1f);
                SetFromColor(next);
                currentCol = next;
                changed = true;
            }

            GUILayout.FlexibleSpace();

            // Bottom buttons
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(UiLocale.T("Reset", "Сброс"), GUILayout.Height(24f)))
            {
                SetFromColor(_originalColor);
                currentCol = _originalColor;
                changed = true;
            }
            if (GUILayout.Button(UiLocale.T("Done", "Готово"), GUILayout.Height(24f)))
            {
                Close();
            }
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();
            GUILayout.EndArea();

            if (changed)
            {
                _hexField = ToHex(currentCol);
                changedHex = _hexField;
            }

            return changed;
        }

        public void Dispose()
        {
            Close();
            DestroyTex(ref _bgTex);
            DestroyTex(ref _wheelTex);
            DestroyTex(ref _valueBarTex);
            _stylesReady = false;
        }

        private bool HandleWheelInput(Rect rect, ref Color currentCol)
        {
            Event ev = Event.current;
            if (ev.type == EventType.MouseUp && ev.button == 0 && _draggingWheel)
            {
                _draggingWheel = false;
                ev.Use();
                return false;
            }

            Vector2 center = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f - 2f;

            if (ev.type == EventType.MouseDown && ev.button == 0 && rect.Contains(ev.mousePosition))
            {
                float dist = Vector2.Distance(ev.mousePosition, center);
                if (dist <= radius + 4f)
                {
                    _draggingWheel = true;
                    SampleWheel(ev.mousePosition, center, radius, ref currentCol);
                    ev.Use();
                    return true;
                }
            }
            else if (ev.type == EventType.MouseDrag && ev.button == 0 && _draggingWheel)
            {
                SampleWheel(ev.mousePosition, center, radius, ref currentCol);
                ev.Use();
                return true;
            }

            return false;
        }

        private void SampleWheel(Vector2 mousePos, Vector2 center, float radius, ref Color currentCol)
        {
            Vector2 d = (mousePos - center) / Mathf.Max(radius, 1f);
            float dist = Mathf.Clamp01(d.magnitude);
            _h = Mathf.Repeat(Mathf.Atan2(d.y, d.x) / (2f * Mathf.PI), 1f);
            _s = dist;
            currentCol = Color.HSVToRGB(_h, _s, _v);
        }

        private bool HandleValueBarInput(Rect rect, ref Color currentCol)
        {
            Event ev = Event.current;
            if (ev.type == EventType.MouseUp && ev.button == 0 && _draggingValue)
            {
                _draggingValue = false;
                ev.Use();
                return false;
            }

            if (ev.type == EventType.MouseDown && ev.button == 0 && rect.Contains(ev.mousePosition))
            {
                _draggingValue = true;
                _v = 1f - Mathf.Clamp01((ev.mousePosition.y - rect.y) / Mathf.Max(rect.height, 1f));
                currentCol = Color.HSVToRGB(_h, _s, _v);
                ev.Use();
                return true;
            }

            if (ev.type == EventType.MouseDrag && ev.button == 0 && _draggingValue)
            {
                _v = 1f - Mathf.Clamp01((ev.mousePosition.y - rect.y) / Mathf.Max(rect.height, 1f));
                currentCol = Color.HSVToRGB(_h, _s, _v);
                ev.Use();
                return true;
            }

            return false;
        }

        private void DrawWheelMarker(Rect rect)
        {
            Vector2 center = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f - 2f;
            float angle = _h * 2f * Mathf.PI;
            float mx = center.x + Mathf.Cos(angle) * _s * radius;
            float my = center.y + Mathf.Sin(angle) * _s * radius;

            Color prev = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(mx - 5f, my - 5f, 10f, 10f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(mx - 3f, my - 3f, 6f, 6f), Texture2D.whiteTexture);
            GUI.color = prev;
        }

        private void DrawValueMarker(Rect rect)
        {
            float y = rect.y + (1f - _v) * rect.height;
            Color prev = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(rect.x - 1f, y - 2f, rect.width + 2f, 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(rect.x, y - 1f, rect.width, 2f), Texture2D.whiteTexture);
            GUI.color = prev;
        }

        private static bool DrawRgbRow(string channel, ref int value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{channel}: {value}", GUILayout.Width(44f));
            int next = Mathf.RoundToInt(GUILayout.HorizontalSlider(value, 0f, 255f));
            GUILayout.EndHorizontal();

            if (next != value)
            {
                value = next;
                return true;
            }
            return false;
        }

        private void SetFromColor(Color color)
        {
            Color.RGBToHSV(color, out float h, out float s, out float v);
            if (s > 0.001f)
                _h = h;
            _s = s;
            _v = v;
            _hexField = ToHex(color);
        }

        private static string ToHex(Color c)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255);
            int g = Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255);
            int b = Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255);
            return $"#{r:X2}{g:X2}{b:X2}";
        }

        private void EnsureResources()
        {
            if (_stylesReady)
                return;

            _bgTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _bgTex.SetPixel(0, 0, new Color(0.08f, 0.09f, 0.11f, 0.96f));
            _bgTex.Apply(false, true);

            _wheelTex = BuildColorWheelTexture(WheelTexSize);
            _valueBarTex = BuildValueBarTexture(16, WheelTexSize);

            _popupStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _bgTex },
                padding = new RectOffset(10, 10, 8, 8)
            };

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.95f, 0.93f, 0.88f) }
            };

            _swatchStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = Texture2D.whiteTexture }
            };

            _stylesReady = true;
        }

        private static Texture2D BuildColorWheelTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float radius = center - 2f;

            for (int y = 0; y < size; y++)
            {
                // Flip y so atan2 matches Unity OnGUI screen coordinates (top-down).
                float guiDy = -(y - center) / radius;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / radius;
                    float dist = Mathf.Sqrt(dx * dx + guiDy * guiDy);
                    if (dist <= 1.0f)
                    {
                        float hue = Mathf.Repeat(Mathf.Atan2(guiDy, dx) / (2f * Mathf.PI), 1f);
                        float edgeAlpha = Mathf.Clamp01((1.0f - dist) * radius);
                        Color col = Color.HSVToRGB(hue, dist, 1f);
                        col.a = edgeAlpha;
                        pixels[y * size + x] = col;
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildValueBarTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (float)y / (height - 1);
                var col = new Color(v, v, v, 1f);
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = col;
            }

            tex.SetPixels(pixels);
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
