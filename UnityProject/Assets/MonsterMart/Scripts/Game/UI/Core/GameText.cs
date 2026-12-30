using System;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterMart.Game
{
    /// <summary>
    /// Текст интерфейса на поле расстояний: чёткий в любом размере, с обводкой, тенью и градиентом.
    /// Разметка: &lt;#RRGGBB&gt;цвет&lt;/&gt; и иконки по имени из атласа, например &lt;coin&gt;.
    /// </summary>
    public sealed class GameText : UiGraphic
    {
        private struct Item
        {
            public SdfFont.Glyph glyph;
            public Rect icon;
            public Color32 color;
            public float x, advance;
            public char ch;
            public bool isIcon, tinted;
        }

        private struct Line { public int from, to; public float width; }

        private static Item[] s_items = new Item[256];
        private static int s_count;
        private static readonly Line[] s_lines = new Line[32];
        private static int s_lineCount;

        private string _text = "";
        private float _size = 32f;
        private int _weight;
        private TextAnchor _align = TextAnchor.MiddleCenter;
        private bool _wrap, _shrink = true;
        private float _lineSpacing = 1.14f, _tracking, _minScale = 0.55f;
        private Color32 _bottom;
        private bool _gradient;
        private Color32 _outline = UiTheme.Ink, _shadow;
        private float _outlineWidth, _shadowDrop, _shadowBlur;

        public string Text
        {
            get { return _text; }
            set
            {
                if (value == null) value = "";
                if (string.Equals(_text, value, StringComparison.Ordinal)) return;
                _text = value;
                SetVerticesDirty();
            }
        }

        public float Size { get { return _size; } set { if (_size == value) return; _size = value; SetVerticesDirty(); } }
        /// <summary>0 — Nunito Black (заголовки, числа), 1 — ExtraBold (описания).</summary>
        public int Weight { get { return _weight; } set { _weight = value; SetVerticesDirty(); } }
        public TextAnchor Align { get { return _align; } set { _align = value; SetVerticesDirty(); } }
        public bool Wrap { get { return _wrap; } set { _wrap = value; SetVerticesDirty(); } }
        /// <summary>Уменьшать буквы, если строка не помещается.</summary>
        public bool Shrink { get { return _shrink; } set { _shrink = value; SetVerticesDirty(); } }
        public float LineSpacing { get { return _lineSpacing; } set { _lineSpacing = value; SetVerticesDirty(); } }
        public float Tracking { get { return _tracking; } set { _tracking = value; SetVerticesDirty(); } }

        public GameText Gradient(Color32 top, Color32 bottom)
        {
            color = top;
            _bottom = bottom;
            _gradient = true;
            SetVerticesDirty();
            return this;
        }

        public GameText Solid(Color32 c)
        {
            _gradient = false;
            color = c;
            return this;
        }

        /// <summary>Обводка в единицах макета.</summary>
        public GameText Outline(Color32 c, float width)
        {
            _outline = c;
            _outlineWidth = width;
            SetVerticesDirty();
            return this;
        }

        public GameText Shadow(Color32 c, float drop, float blur)
        {
            _shadow = c;
            _shadowDrop = drop;
            _shadowBlur = blur;
            SetVerticesDirty();
            return this;
        }

        /// <summary>Ширина самой длинной строки без переносов.</summary>
        public float MeasureWidth()
        {
            Parse();
            Break(float.MaxValue, _size);
            return Widest();
        }

        private static float Widest()
        {
            float w = 0f;
            for (int i = 0; i < s_lineCount; i++) w = Mathf.Max(w, s_lines[i].width);
            return w;
        }

        /// <summary>Высота текста при заданной ширине.</summary>
        public float MeasureHeight(float width)
        {
            Parse();
            Break(_wrap ? width : float.MaxValue, _size);
            return s_lineCount * _size * _lineSpacing;
        }

        private void Parse()
        {
            SdfFont.Face face = UiAssets.Font.Faces[_weight];
            s_count = 0;
            Color32 current = Color.white;
            bool tinted = false;
            char before = '\0';
            for (int i = 0; i < _text.Length; i++)
            {
                char c = _text[i];
                if (s_count >= s_items.Length) Array.Resize(ref s_items, s_items.Length * 2);
                if (c == '<')
                {
                    int end = _text.IndexOf('>', i + 1);
                    if (end > 0)
                    {
                        if (_text[i + 1] == '/') { tinted = false; i = end; continue; }
                        if (_text[i + 1] == '#' && end - i >= 8) { current = UiTheme.Parse(_text.Substring(i + 1, 7)); tinted = true; i = end; continue; }
                        Rect uv;
                        if (UiAssets.TryGetIcon(_text.Substring(i + 1, end - i - 1), out uv))
                        {
                            s_items[s_count++] = new Item { isIcon = true, icon = uv, advance = 1.08f, color = Color.white, ch = '\u00A0' };
                            before = '\0';
                            i = end;
                            continue;
                        }
                    }
                }
                if (c == '\r') continue;
                var item = new Item { ch = c, color = current, tinted = tinted };
                if (c != '\n')
                {
                    item.glyph = face.Get(c);
                    item.advance = item.glyph.advance + _tracking;
                    if (before != '\0' && s_count > 0) s_items[s_count - 1].advance += face.Kerning(before, c);
                }
                s_items[s_count++] = item;
                before = c;
            }
        }

        private void Break(float width, float size)
        {
            s_lineCount = 0;
            int from = 0, space = -1;
            float x = 0f, atSpace = 0f;
            for (int i = 0; i < s_count && s_lineCount < s_lines.Length - 1; i++)
            {
                char c = s_items[i].ch;
                if (c == '\n')
                {
                    s_lines[s_lineCount++] = new Line { from = from, to = i, width = x };
                    from = i + 1;
                    x = 0f;
                    space = -1;
                    continue;
                }
                float a = s_items[i].advance * size;
                if (c == ' ') { space = i; atSpace = x; }
                else if (x + a > width + 0.5f && space >= from)
                {
                    s_lines[s_lineCount++] = new Line { from = from, to = space, width = atSpace };
                    from = space + 1;
                    x = 0f;
                    for (int k = from; k < i; k++) { s_items[k].x = x; x += s_items[k].advance * size; }
                    space = -1;
                }
                s_items[i].x = x;
                x += a;
            }
            if (from <= s_count) s_lines[s_lineCount++] = new Line { from = from, to = s_count, width = x };
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_text.Length == 0) return;
            SdfFont font = UiAssets.Font;
            SdfFont.Face face = font.Faces[_weight];
            Rect r = GetPixelAdjustedRect();
            Parse();
            float size = _size;
            Break(_wrap ? r.width : float.MaxValue, size);
            if (_shrink)
            {
                if (_wrap)
                {
                    for (int i = 0; i < 8 && size > _size * _minScale && (s_lineCount * size * _lineSpacing > r.height + size * 0.2f || Widest() > r.width + 1f); i++)
                    {
                        size *= 0.93f;
                        Break(r.width, size);
                    }
                }
                else
                {
                    float w = Widest();
                    if (w > r.width && w > 0f)
                    {
                        size = Mathf.Max(_size * _minScale, size * r.width / w);
                        Break(float.MaxValue, size);
                    }
                }
            }
            float step = size * _lineSpacing, cap = face.capHeight * size;
            int vertical = (int)_align / 3, horizontal = (int)_align % 3;
            float baseline = vertical == 0 ? r.yMax - cap - size * 0.12f
                : vertical == 1 ? r.center.y + ((s_lineCount - 1) * step + cap) * 0.5f - cap
                : r.yMin + size * 0.24f + (s_lineCount - 1) * step;
            if (_shadow.a > 0) Emit(vh, r, horizontal, baseline - _shadowDrop, size, step, cap, face, true);
            Emit(vh, r, horizontal, baseline, size, step, cap, face, false);
        }

        private void Emit(VertexHelper vh, Rect r, int horizontal, float baseline, float size, float step, float cap, SdfFont.Face face, bool shadow)
        {
            SdfFont font = UiAssets.Font;
            float toAtlas = font.Em / size, limit = font.Spread - 0.8f;
            float outline = Mathf.Min(limit, _outlineWidth * toAtlas), blur = shadow ? Mathf.Min(limit, _shadowBlur * toAtlas) : 0f;
            Color32 top = color, bottom = _gradient ? _bottom : top;
            bottom.a = top.a;
            float alpha = color.a;
            Color32 line = Fade(_outline, alpha);
            Color32 shade = Fade(_shadow, alpha);
            for (int l = 0; l < s_lineCount; l++)
            {
                Line row = s_lines[l];
                float x0 = horizontal == 0 ? r.xMin : horizontal == 1 ? r.center.x - row.width * 0.5f : r.xMax - row.width;
                float y0 = baseline - l * step;
                for (int i = row.from; i < row.to; i++)
                {
                    Item it = s_items[i];
                    if (it.isIcon)
                    {
                        float side = size * 1.04f;
                        var box = new Rect(x0 + it.x, y0 + cap * 0.5f - side * 0.5f, side, side);
                        if (!shadow) UiMesh.Sprite(vh, box, it.icon, new Color32(255, 255, 255, (byte)(255f * alpha)), 0f, UiTheme.Clear);
                        continue;
                    }
                    if (it.glyph.w <= 0f) continue;
                    float gy = y0 + it.glyph.y * size;
                    var q = new Rect(x0 + it.x + it.glyph.x * size, gy - it.glyph.h * size, it.glyph.w * size, it.glyph.h * size);
                    if (shadow)
                    {
                        UiMesh.Letter(vh, q, it.glyph.uv, shade, shade, outline * 0.8f, 0f, blur, UiTheme.Clear);
                        continue;
                    }
                    Color32 a = top, b = bottom;
                    if (it.tinted) { a = b = it.color; a.a = b.a = top.a; }
                    else if (_gradient)
                    {
                        a = Color32.Lerp(bottom, top, (q.yMax - y0) / cap);
                        b = Color32.Lerp(bottom, top, (q.yMin - y0) / cap);
                    }
                    UiMesh.Letter(vh, q, it.glyph.uv, a, b, 0f, outline, 0f, line);
                }
            }
        }
    }
}
