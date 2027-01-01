using UnityEngine;
using UnityEngine.UI;

namespace MonsterMart.Game
{
    /// <summary>Основа всех рисуемых элементов: один материал и одна текстура на весь интерфейс.</summary>
    public abstract class UiGraphic : MaskableGraphic
    {
        public override Material defaultMaterial { get { return UiAssets.Material; } }
        public override Texture mainTexture { get { return Texture2D.whiteTexture; } }

        protected override void UpdateGeometry() { base.UpdateGeometry(); }

        protected static Color32 Fade(Color32 c, float alpha)
        {
            c.a = (byte)Mathf.Clamp(c.a * alpha, 0f, 255f);
            return c;
        }
    }

    /// <summary>Оформление панели или кнопки.</summary>
    public struct ShapeStyle
    {
        public Color32 top, bottom, line, shadow, edge, gloss;
        public float radius, border, shadowBlur, shadowDrop, edgeHeight;
        /// <summary>Узор поверх заливки: 0 — нет, иначе шаг точек.</summary>
        public float dots;
        public Color32 dotColor;
    }

    /// <summary>Скруглённая панель с тенью, рамкой, объёмным нижним краем и бликом.</summary>
    public sealed class UiShape : UiGraphic
    {
        private ShapeStyle _style;
        private float _pressed;

        public ShapeStyle Style { get { return _style; } set { _style = value; SetVerticesDirty(); } }

        /// <summary>Нажатие: 0 — отпущена, 1 — утоплена до нижнего края.</summary>
        public float Pressed
        {
            get { return _pressed; }
            set { if (Mathf.Approximately(_pressed, value)) return; _pressed = value; SetVerticesDirty(); }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Color tint = color;
            float a = tint.a;
            if (_style.shadow.a > 0)
            {
                var s = new Rect(r.x, r.y - _style.shadowDrop, r.width, r.height);
                UiMesh.Box(vh, UiMesh.Panel, s, s, _style.radius, 0f, _style.shadowBlur, Fade(_style.shadow, a), Fade(_style.shadow, a), new Color32(0, 0, 0, 0));
            }
            Rect body = r;
            if (_style.edgeHeight > 0f)
            {
                UiMesh.Box(vh, UiMesh.Panel, r, r, _style.radius, _style.border, 0f, Fade(_style.edge, a), Fade(_style.edge, a), Fade(_style.line, a));
                body.yMin += _style.edgeHeight * (1f - _pressed);
                body.yMax -= _style.edgeHeight * _pressed * 0.6f;
            }
            UiMesh.Box(vh, UiMesh.Panel, body, body, _style.radius, _style.border, 0f, Tint(_style.top, tint), Tint(_style.bottom, tint), Fade(_style.line, a));
            if (_style.dots > 0f)
                UiMesh.Box(vh, UiMesh.Dots, body, body, _style.radius, _style.dots, 0f, Fade(_style.dotColor, a), Fade(_style.dotColor, a * 0.2f), new Color32(0, 0, 0, 0));
            if (_style.gloss.a > 0)
            {
                float inset = _style.border + 4f;
                var g = new Rect(body.x + inset, body.y + body.height * 0.5f, body.width - inset * 2f, body.height * 0.5f - inset);
                UiMesh.Box(vh, UiMesh.Panel, g, g, Mathf.Max(4f, _style.radius - inset), 0f, 0f, Fade(_style.gloss, a), Fade(_style.gloss, a * 0.12f), new Color32(0, 0, 0, 0));
            }
        }

        private static Color32 Tint(Color32 c, Color t)
        {
            return new Color32((byte)(c.r * t.r), (byte)(c.g * t.g), (byte)(c.b * t.b), (byte)(c.a * t.a));
        }
    }

    /// <summary>Иконка из общего атласа; вписывается в прямоугольник с сохранением пропорций.</summary>
    public sealed class UiIcon : UiGraphic
    {
        private string _name = "";
        private float _grey;
        private Color32 _overlay = new Color32(0, 0, 0, 0);
        private float _shadow;

        public string Icon { get { return _name; } set { if (_name == value) return; _name = value; SetVerticesDirty(); } }
        /// <summary>0 — обычная, 1 — чёрно-белая (недоступно).</summary>
        public float Grey { get { return _grey; } set { if (_grey == value) return; _grey = value; SetVerticesDirty(); } }
        /// <summary>Цвет поверх иконки: силуэт закрытого предмета, вспышка.</summary>
        public Color32 Overlay
        {
            get { return _overlay; }
            set
            {
                if (_overlay.r == value.r && _overlay.g == value.g && _overlay.b == value.b && _overlay.a == value.a) return;
                _overlay = value;
                SetVerticesDirty();
            }
        }
        /// <summary>Мягкая тень снизу, в долях размера.</summary>
        public float Shadow { get { return _shadow; } set { _shadow = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect uv;
            if (_name.Length == 0 || !UiAssets.TryGetIcon(_name, out uv)) return;
            Rect r = GetPixelAdjustedRect();
            float size = Mathf.Min(r.width, r.height);
            r = new Rect(r.center.x - size * 0.5f, r.center.y - size * 0.5f, size, size);
            if (_shadow > 0f)
            {
                var s = new Rect(r.x, r.y - size * _shadow, size, size);
                UiMesh.Sprite(vh, s, uv, new Color32(255, 255, 255, (byte)(80 * color.a)), 0f, new Color32(14, 6, 32, 255));
            }
            UiMesh.Sprite(vh, r, uv, color, _grey, _overlay);
        }
    }

    /// <summary>Полоса заполнения.</summary>
    public sealed class UiBar : UiGraphic
    {
        private float _value;
        private Color32 _top = UiTheme.Green, _bottom = UiTheme.GreenDark, _back = new Color32(12, 6, 30, 200), _line = new Color32(255, 255, 255, 40);
        private bool _stripes;

        public float Value
        {
            get { return _value; }
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Abs(_value - value) < 0.0015f && value != 0f && value != 1f) return;
                if (_value == value) return;
                _value = value;
                SetVerticesDirty();
            }
        }

        public bool Stripes { get { return _stripes; } set { if (_stripes == value) return; _stripes = value; SetVerticesDirty(); } }

        public void Paint(Color32 top, Color32 bottom) { _top = top; _bottom = bottom; SetVerticesDirty(); }

        public void Paint(Color32 top, Color32 bottom, Color32 back, Color32 line) { _back = back; _line = line; Paint(top, bottom); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float a = color.a, round = r.height * 0.5f;
            UiMesh.Box(vh, UiMesh.Panel, r, r, round, _line.a > 0 ? 2f : 0f, 0f, Fade(_back, a), Fade(_back, a), Fade(_line, a));
            if (_value <= 0f) return;
            float pad = Mathf.Min(4f, r.height * 0.14f);
            var f = new Rect(r.x + pad, r.y + pad, r.width - pad * 2f, r.height - pad * 2f);
            // Короткое заполнение остаётся аккуратной «пилюлей», длинное — ровно срезано внутри рамки.
            float w = Mathf.Max(f.height, f.width * _value);
            var fill = new Rect(f.x, f.y, w, f.height);
            UiMesh.Box(vh, UiMesh.Panel, fill, fill, f.height * 0.5f, 0f, 0f, Fade(_top, a), Fade(_bottom, a), new Color32(0, 0, 0, 0));
            if (_stripes) UiMesh.Box(vh, UiMesh.Stripes, fill, fill, f.height * 0.5f, f.height * 1.6f, 0f, new Color32(255, 255, 255, (byte)(46 * a)), new Color32(255, 255, 255, (byte)(46 * a)), new Color32(0, 0, 0, 0));
            var gloss = new Rect(fill.x + 3f, fill.y + fill.height * 0.55f, fill.width - 6f, fill.height * 0.32f);
            UiMesh.Box(vh, gloss, gloss.height, new Color32(255, 255, 255, (byte)(95 * a)), new Color32(255, 255, 255, (byte)(30 * a)));
        }
    }

    /// <summary>Кольцо прогресса.</summary>
    public sealed class UiRing : UiGraphic
    {
        private float _value;
        private float _thickness = 12f;
        private Color32 _back = new Color32(12, 6, 30, 170);

        public float Value
        {
            get { return _value; }
            set { value = Mathf.Clamp01(value); if (_value == value) return; _value = value; SetVerticesDirty(); }
        }

        public float Thickness { get { return _thickness; } set { _thickness = value; SetVerticesDirty(); } }
        public Color32 Back { get { return _back; } set { _back = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float radius = Mathf.Min(r.width, r.height) * 0.5f - _thickness * 0.5f;
            UiMesh.Ring(vh, r.center, radius, _thickness, _value, color, Fade(_back, color.a));
        }
    }

    /// <summary>Лучи праздничного сияния: ярче в центре, исчезают к краям.</summary>
    public sealed class UiRays : UiGraphic
    {
        private int _count = 12;

        public int Count { get { return _count; } set { _count = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Vector2 c = r.center;
            float radius = Mathf.Min(r.width, r.height) * 0.5f, half = Mathf.PI / _count * 0.52f;
            Color32 inner = color, outer = Fade(inner, 0f);
            for (int i = 0; i < _count; i++)
            {
                float a = i * Mathf.PI * 2f / _count;
                UiMesh.Ray(vh, c, new Vector2(Mathf.Cos(a - half), Mathf.Sin(a - half)) * radius, new Vector2(Mathf.Cos(a + half), Mathf.Sin(a + half)) * radius, inner, outer);
            }
        }
    }

    /// <summary>Невидимая область, принимающая касания.</summary>
    public sealed class UiTouchArea : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh) { vh.Clear(); }
        public override Texture mainTexture { get { return Texture2D.whiteTexture; } }
    }
}
