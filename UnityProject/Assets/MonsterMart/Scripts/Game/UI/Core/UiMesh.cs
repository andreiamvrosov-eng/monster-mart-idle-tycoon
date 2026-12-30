using UnityEngine;
using UnityEngine.UI;

namespace MonsterMart.Game
{
    /// <summary>Построение прямоугольников для единого шейдера интерфейса (см. MMUI.shader).</summary>
    public static class UiMesh
    {
        public const float Icon = 0f, Glyph = 1f, Panel = 2f, RingKind = 3f, Stripes = 4f, Dots = 5f;
        private static UIVertex _v = UIVertex.simpleVert;

        private static float Pack(float kind, int alpha) { return kind + alpha * (0.9f / 255f); }

        private static Color32 Solid(Color32 c) { c.a = 255; return c; }

        private static Vector4 Line(Color32 c) { return new Vector4(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); }

        private static void Close(VertexHelper vh)
        {
            int n = vh.currentVertCount - 4;
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }

        private static void Vertex(VertexHelper vh, float x, float y, Color32 color, Vector4 uv, Vector4 p, Vector4 q)
        {
            _v.position = new Vector3(x, y, 0f);
            _v.color = color;
            _v.uv0 = uv;
            _v.uv1 = p;
            _v.uv2 = q;
            vh.AddVert(_v);
        }

        /// <summary>Скруглённая панель; clip — видимая часть (для полос заполнения).</summary>
        public static void Box(VertexHelper vh, float kind, Rect r, Rect clip, float radius, float border, float blur, Color32 top, Color32 bottom, Color32 line)
        {
            if (r.width <= 0f || r.height <= 0f || clip.width <= 0f) return;
            float hw = r.width * 0.5f, hh = r.height * 0.5f, cx = r.x + hw, cy = r.y + hh;
            radius = Mathf.Min(radius, Mathf.Min(hw, hh));
            // Запас в пиксель нужен для сглаживания края, у размытых теней — на всё размытие.
            float pad = blur > 0f ? blur : 1f;
            float x0 = clip.xMin <= r.xMin ? r.xMin - pad : clip.xMin, x1 = clip.xMax >= r.xMax ? r.xMax + pad : clip.xMax;
            float y0 = clip.yMin <= r.yMin ? r.yMin - pad : clip.yMin, y1 = clip.yMax >= r.yMax ? r.yMax + pad : clip.yMax;
            Vector4 q = Line(line);
            Color32 ct = Solid(top), cb = Solid(bottom);
            var pt = new Vector4(radius, border, blur, Pack(kind, top.a));
            var pb = new Vector4(radius, border, blur, Pack(kind, bottom.a));
            Vertex(vh, x0, y0, cb, new Vector4(x0 - cx, y0 - cy, hw, hh), pb, q);
            Vertex(vh, x0, y1, ct, new Vector4(x0 - cx, y1 - cy, hw, hh), pt, q);
            Vertex(vh, x1, y1, ct, new Vector4(x1 - cx, y1 - cy, hw, hh), pt, q);
            Vertex(vh, x1, y0, cb, new Vector4(x1 - cx, y0 - cy, hw, hh), pb, q);
            Close(vh);
        }

        public static void Box(VertexHelper vh, Rect r, float radius, Color32 top, Color32 bottom)
        {
            Box(vh, Panel, r, r, radius, 0f, 0f, top, bottom, new Color32(0, 0, 0, 0));
        }

        /// <summary>Наклонный блик, обрезанный формой панели.</summary>
        public static void Shine(VertexHelper vh, Rect r, float radius, float at, float width, Color32 color)
        {
            float hw = r.width * 0.5f, hh = r.height * 0.5f, cx = r.x + hw, cy = r.y + hh, tilt = r.height * 0.45f;
            radius = Mathf.Min(radius, Mathf.Min(hw, hh));
            float x = r.xMin + r.width * at;
            Color32 c = Solid(color);
            var edge = new Vector4(radius, 0f, 0f, Pack(Panel, 0));
            var mid = new Vector4(radius, 0f, 0f, Pack(Panel, color.a));
            for (int i = 0; i < 2; i++)
            {
                float a = x + (i - 1) * width, b = a + width;
                Vector4 pa = i == 0 ? edge : mid, pb = i == 0 ? mid : edge;
                Vertex(vh, a, r.yMin, c, new Vector4(a - cx, r.yMin - cy, hw, hh), pa, Vector4.zero);
                Vertex(vh, a + tilt, r.yMax, c, new Vector4(a + tilt - cx, r.yMax - cy, hw, hh), pa, Vector4.zero);
                Vertex(vh, b + tilt, r.yMax, c, new Vector4(b + tilt - cx, r.yMax - cy, hw, hh), pb, Vector4.zero);
                Vertex(vh, b, r.yMin, c, new Vector4(b - cx, r.yMin - cy, hw, hh), pb, Vector4.zero);
                Close(vh);
            }
        }

        /// <summary>Луч: треугольник с плавным угасанием от центра к краю.</summary>
        public static void Ray(VertexHelper vh, Vector2 centre, Vector2 a, Vector2 b, Color32 inner, Color32 outer)
        {
            // Координаты «глубоко внутри» большой панели: шейдер закрашивает треугольник целиком.
            var inside = new Vector4(0f, 0f, 1000f, 1000f);
            var pi = new Vector4(0f, 0f, 0f, Pack(Panel, inner.a));
            var po = new Vector4(0f, 0f, 0f, Pack(Panel, outer.a));
            Vertex(vh, centre.x, centre.y, Solid(inner), inside, pi, Vector4.zero);
            Vertex(vh, centre.x + a.x, centre.y + a.y, Solid(outer), inside, po, Vector4.zero);
            Vertex(vh, centre.x + b.x, centre.y + b.y, Solid(outer), inside, po, Vector4.zero);
            int n = vh.currentVertCount - 3;
            vh.AddTriangle(n, n + 2, n + 1);
        }

        public static void Ring(VertexHelper vh, Vector2 centre, float radius, float thickness, float fill, Color32 color, Color32 back)
        {
            float e = radius + thickness * 0.5f + 1.5f;
            Color32 c = Solid(color);
            var p = new Vector4(fill, 0f, 0f, Pack(RingKind, color.a));
            Vector4 q = Line(back);
            Vertex(vh, centre.x - e, centre.y - e, c, new Vector4(-e, -e, radius, thickness), p, q);
            Vertex(vh, centre.x - e, centre.y + e, c, new Vector4(-e, e, radius, thickness), p, q);
            Vertex(vh, centre.x + e, centre.y + e, c, new Vector4(e, e, radius, thickness), p, q);
            Vertex(vh, centre.x + e, centre.y - e, c, new Vector4(e, -e, radius, thickness), p, q);
            Close(vh);
        }

        public static void Sprite(VertexHelper vh, Rect r, Rect uv, Color32 tint, float grey, Color32 overlay)
        {
            Color32 c = Solid(tint);
            var p = new Vector4(grey, 0f, 0f, Pack(Icon, tint.a));
            Vector4 q = Line(overlay);
            Vertex(vh, r.xMin, r.yMin, c, new Vector4(uv.xMin, uv.yMin, 0f, 0f), p, q);
            Vertex(vh, r.xMin, r.yMax, c, new Vector4(uv.xMin, uv.yMax, 0f, 0f), p, q);
            Vertex(vh, r.xMax, r.yMax, c, new Vector4(uv.xMax, uv.yMax, 0f, 0f), p, q);
            Vertex(vh, r.xMax, r.yMin, c, new Vector4(uv.xMax, uv.yMin, 0f, 0f), p, q);
            Close(vh);
        }

        public static void Letter(VertexHelper vh, Rect r, Rect uv, Color32 top, Color32 bottom, float bold, float outline, float blur, Color32 line)
        {
            Color32 ct = Solid(top), cb = Solid(bottom);
            var pt = new Vector4(bold, outline, blur, Pack(Glyph, top.a));
            var pb = new Vector4(bold, outline, blur, Pack(Glyph, bottom.a));
            Vector4 q = Line(line);
            Vertex(vh, r.xMin, r.yMin, cb, new Vector4(uv.xMin, uv.yMin, 0f, 0f), pb, q);
            Vertex(vh, r.xMin, r.yMax, ct, new Vector4(uv.xMin, uv.yMax, 0f, 0f), pt, q);
            Vertex(vh, r.xMax, r.yMax, ct, new Vector4(uv.xMax, uv.yMax, 0f, 0f), pt, q);
            Vertex(vh, r.xMax, r.yMin, cb, new Vector4(uv.xMax, uv.yMin, 0f, 0f), pb, q);
            Close(vh);
        }
    }
}
