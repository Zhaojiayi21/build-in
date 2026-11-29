using UnityEngine;

namespace RopeParticleDemo
{
    /// <summary>
    /// Small immediate-mode UI kit shared by both demos. Everything scales from
    /// the screen height so the layout stays usable at 1280x720 through 4K.
    /// </summary>
    public static class DemoUI
    {
        public static float U = 1f;

        public static readonly Color Ink = new Color(0.93f, 0.96f, 1f, 1f);
        public static readonly Color Muted = new Color(0.55f, 0.65f, 0.75f, 1f);
        public static readonly Color Faint = new Color(0.35f, 0.43f, 0.52f, 1f);
        public static readonly Color Amber = new Color(1f, 0.68f, 0.32f, 1f);
        public static readonly Color Cyan = new Color(0.35f, 0.88f, 1f, 1f);
        public static readonly Color Rose = new Color(1f, 0.42f, 0.57f, 1f);
        public static readonly Color Violet = new Color(0.69f, 0.53f, 1f, 1f);
        public static readonly Color PanelFill = new Color(0.045f, 0.065f, 0.09f, 0.93f);
        public static readonly Color PanelBorder = new Color(1f, 1f, 1f, 0.10f);

        static Font _font;
        static Texture2D _round;
        static Texture2D _circle;
        static Texture2D _white;
        static GUIStyle _panel;
        static GUIStyle _label;
        static GUIStyle _labelBold;
        static GUIStyle _wrap;
        static bool _ready;
        static string _activeSlider;

        public static void Initialize(Font font)
        {
            _font = font;
            _round = BuildRoundedTexture(64, 18);
            _circle = BuildCircleTexture(64);
            _white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _white.SetPixel(0, 0, Color.white);
            _white.Apply();
        }

        public static void SetScale(float scale)
        {
            U = Mathf.Clamp(scale, 0.62f, 1.35f);
        }

        static void EnsureStyles()
        {
            if (_ready || GUI.skin == null) return;

            _panel = new GUIStyle(GUI.skin.box)
            {
                border = new RectOffset(18, 18, 18, 18),
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _panel.normal.background = _round;

            _label = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                richText = true,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            _labelBold = new GUIStyle(_label) { fontStyle = FontStyle.Bold };

            _wrap = new GUIStyle(_label)
            {
                wordWrap = true,
                clipping = TextClipping.Clip,
                alignment = TextAnchor.UpperLeft
            };

            _ready = true;
        }

        public static float S(float value) => value * U;

        public static Rect R(float x, float y, float w, float h) =>
            new Rect(x * U, y * U, w * U, h * U);

        public static void Panel(Rect rect, Color fill, Color border)
        {
            EnsureStyles();
            GUI.color = new Color(0f, 0f, 0f, 0.34f);
            GUI.Box(new Rect(rect.x + 2f * U, rect.y + 6f * U, rect.width, rect.height),
                GUIContent.none, _panel);
            GUI.color = border;
            GUI.Box(rect, GUIContent.none, _panel);
            GUI.color = fill;
            GUI.Box(new Rect(rect.x + 1f * U, rect.y + 1f * U,
                rect.width - 2f * U, rect.height - 2f * U), GUIContent.none, _panel);
            GUI.color = Color.white;
        }

        public static void Fill(Rect rect, Color color)
        {
            EnsureStyles();
            GUI.color = color;
            GUI.DrawTexture(rect, _round, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }

        public static void Label(Rect rect, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false)
        {
            EnsureStyles();
            GUIStyle style = bold ? _labelBold : _label;
            style.fontSize = Mathf.Max(7, Mathf.RoundToInt(size * U));
            style.normal.textColor = color;
            style.alignment = anchor;
            style.wordWrap = false;
            GUI.Label(rect, text, style);
        }

        public static void Wrap(Rect rect, string text, int size, Color color, bool bold = false)
        {
            EnsureStyles();
            GUIStyle style = bold ? new GUIStyle(_labelBold) : new GUIStyle(_wrap);
            style.font = _font;
            style.fontSize = Mathf.Max(7, Mathf.RoundToInt(size * U));
            style.normal.textColor = color;
            style.alignment = TextAnchor.UpperLeft;
            style.wordWrap = true;
            style.clipping = TextClipping.Clip;
            GUI.Label(rect, text, style);
        }

        public static bool Button(Rect rect, string label, bool active, Color accent,
            int fontSize = 15)
        {
            EnsureStyles();
            Event e = Event.current;
            bool hover = rect.Contains(e.mousePosition);
            bool clicked = false;

            if (e.type == EventType.MouseUp && e.button == 0 && rect.Contains(e.mousePosition))
            {
                clicked = true;
                e.Use();
            }

            Color fill = active
                ? new Color(accent.r, accent.g, accent.b, 0.22f)
                : (hover ? new Color(1f, 1f, 1f, 0.105f) : new Color(1f, 1f, 1f, 0.045f));
            Color border = active
                ? new Color(accent.r, accent.g, accent.b, 0.85f)
                : (hover ? new Color(1f, 1f, 1f, 0.24f) : new Color(1f, 1f, 1f, 0.10f));

            Panel(rect, fill, border);
            Label(rect, label, fontSize, active ? accent : (hover ? Ink : new Color(0.78f, 0.84f, 0.9f)),
                TextAnchor.MiddleCenter, active);
            return clicked;
        }

        public static bool Tab(Rect rect, string label, string hotkey, bool active,
            Color accent, int fontSize = 15)
        {
            EnsureStyles();
            Event e = Event.current;
            bool hover = rect.Contains(e.mousePosition);
            bool clicked = false;
            if (e.type == EventType.MouseUp && e.button == 0 && rect.Contains(e.mousePosition))
            {
                clicked = true;
                e.Use();
            }

            Color fill = active
                ? new Color(accent.r, accent.g, accent.b, 0.16f)
                : (hover ? new Color(1f, 1f, 1f, 0.08f) : new Color(1f, 1f, 1f, 0.025f));
            Color border = active
                ? new Color(accent.r, accent.g, accent.b, 0.55f)
                : new Color(1f, 1f, 1f, 0.07f);

            Panel(rect, fill, border);
            Label(new Rect(rect.x + 14f * U, rect.y, rect.width - 28f * U, rect.height),
                label, fontSize, active ? accent : (hover ? Ink : Muted),
                TextAnchor.MiddleLeft, active);
            Label(new Rect(rect.x, rect.y, rect.width - 12f * U, rect.height),
                hotkey, 10, active ? new Color(accent.r, accent.g, accent.b, 0.75f) : Faint,
                TextAnchor.MiddleRight);
            if (active)
            {
                GUI.color = accent;
                GUI.DrawTexture(new Rect(rect.x + 12f * U, rect.y + rect.height - 2.5f * U,
                    rect.width - 24f * U, 2f * U), _white);
                GUI.color = Color.white;
            }
            return clicked;
        }

        public static float Slider(Rect rect, float value, float min, float max,
            Color accent, string id)
        {
            EnsureStyles();
            Event e = Event.current;
            float trackY = rect.y + rect.height * 0.5f;
            Rect hit = new Rect(rect.x - 5f * U, rect.y - 5f * U, rect.width + 10f * U,
                rect.height + 10f * U);
            bool hover = hit.Contains(e.mousePosition);

            if (e.type == EventType.MouseDown && e.button == 0 && hover)
            {
                _activeSlider = id;
                e.Use();
            }

            if (_activeSlider == id &&
                (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
            {
                float t = Mathf.Clamp01((e.mousePosition.x - rect.x) / Mathf.Max(1f, rect.width));
                value = Mathf.Lerp(min, max, t);
                e.Use();
            }

            if (e.type == EventType.MouseUp) _activeSlider = null;

            float pct = Mathf.InverseLerp(min, max, value);
            Rect track = new Rect(rect.x, trackY - 2.5f * U, rect.width, 5f * U);
            Fill(track, new Color(1f, 1f, 1f, 0.085f));
            if (pct > 0.001f)
                Fill(new Rect(track.x, track.y, track.width * pct, track.height),
                    new Color(accent.r, accent.g, accent.b, 0.92f));

            float knob = 7.5f * U;
            Rect knobRect = new Rect(rect.x + rect.width * pct - knob, trackY - knob,
                knob * 2f, knob * 2f);
            GUI.color = new Color(0f, 0f, 0f, 0.3f);
            GUI.DrawTexture(new Rect(knobRect.x + 1f * U, knobRect.y + 2f * U,
                knobRect.width, knobRect.height), _circle, ScaleMode.StretchToFill, true);
            GUI.color = hover || _activeSlider == id ? Color.white : new Color(0.86f, 0.9f, 0.95f);
            GUI.DrawTexture(knobRect, _circle, ScaleMode.StretchToFill, true);
            GUI.color = accent;
            GUI.DrawTexture(new Rect(knobRect.x + 3f * U, knobRect.y + 3f * U,
                knobRect.width - 6f * U, knobRect.height - 6f * U), _circle,
                ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
            return value;
        }

        public static float SliderRow(Rect row, string label, float value, float min,
            float max, string valueText, Color accent, string id)
        {
            Label(new Rect(row.x, row.y, row.width * 0.7f, 18f * U), label, 12,
                new Color(0.76f, 0.83f, 0.89f), TextAnchor.UpperLeft);
            Label(new Rect(row.x, row.y, row.width, 18f * U), valueText, 12,
                accent, TextAnchor.UpperRight, true);
            return Slider(new Rect(row.x, row.y + 25f * U, row.width, 14f * U),
                value, min, max, accent, id);
        }

        public static void Divider(Rect rect, Color color)
        {
            EnsureStyles();
            GUI.color = color;
            GUI.DrawTexture(rect, _white);
            GUI.color = Color.white;
        }

        public static void Dot(Rect rect, Color color)
        {
            EnsureStyles();
            GUI.color = color;
            GUI.DrawTexture(rect, _circle, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }

        public static void Stat(Rect rect, string label, string value, Color valueColor)
        {
            Label(new Rect(rect.x, rect.y, rect.width, 16f * U), label.ToUpperInvariant(),
                9, Faint);
            Label(new Rect(rect.x, rect.y + 15f * U, rect.width, 24f * U), value, 17,
                valueColor, TextAnchor.UpperLeft, true);
        }

        static Texture2D BuildRoundedTexture(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float a = 0f;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float px = x + (sx + 0.5f) * 0.5f;
                            float py = y + (sy + 0.5f) * 0.5f;
                            float cx = Mathf.Clamp(px, radius, size - radius);
                            float cy = Mathf.Clamp(py, radius, size - radius);
                            float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                            a += Mathf.Clamp01(radius - d + 0.5f);
                        }
                    }
                    a *= 0.25f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        static Texture2D BuildCircleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[size * size];
            float r = size * 0.5f - 1f;
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float a = 0f;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            Vector2 p = new Vector2(x + (sx + 0.5f) * 0.5f,
                                y + (sy + 0.5f) * 0.5f);
                            a += Mathf.Clamp01(r - Vector2.Distance(p, c) + 0.5f);
                        }
                    }
                    a *= 0.25f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }
    }
}
