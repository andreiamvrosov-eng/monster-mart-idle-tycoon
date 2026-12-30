using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Строит здание магазина по планировке: зал любого размера, второй этаж с лестницей, подвал перед входом
    /// и павильон справа. Всё складывается в одну сетку, поэтому большой магазин рисуется так же быстро, как гараж.
    /// </summary>
    public sealed partial class RoomBuilder
    {
        public const float WallHeight = 3f;
        private const float Thick = 0.2f;

        /// <summary>Плоскость, рядом с которой собирается тень.</summary>
        private struct Occluder
        {
            public Vector3 Point, Normal, Min, Max;
        }

        private readonly ShopLayout _layout;
        private readonly RoomStyle _style;
        private readonly MeshKit _kit = new MeshKit();
        private readonly MeshKit _glow = new MeshKit { Halo = 0.5f };
        private readonly List<Occluder> _occluders = new List<Occluder>();
        private readonly List<FloorRect> _pieces = new List<FloorRect>(), _spare = new List<FloorRect>();
        private readonly System.Random _random;

        private RoomBuilder(ShopLayout layout, RoomStyle style, int seed)
        {
            _layout = layout;
            _style = style;
            _random = new System.Random(seed);
            _kit.Shade = Shade;
        }

        /// <summary>Построить здание. Предмет сцены содержит обычную сетку и сетку свечения.</summary>
        public static GameObject Build(ShopLayout layout, RoomStyle style, Transform parent)
        {
            var b = new RoomBuilder(layout, style, 7);
            b.Assemble();
            var root = new GameObject("Building");
            root.transform.SetParent(parent, false);
            b._kit.Spawn("Lit", root.transform, MeshKind.Lit);
            b._glow.Spawn("Glow", root.transform, MeshKind.Glow);
            return root;
        }

        private float Next() { return (float)_random.NextDouble(); }
        private float Next(float from, float to) { return from + (to - from) * Next(); }

        private static Color Mix(Color a, Color b, float k) { return Color.Lerp(a, b, k); }
        private static Color Dim(Color c, float k) { return new Color(Mathf.Min(1f, c.r * k), Mathf.Min(1f, c.g * k), Mathf.Min(1f, c.b * k), 1f); }
        private Color Jitter(Color c, float k) { return Dim(c, 1f + Next(-k, k)); }

        /// <summary>Цвет радуги: измерение бесконечности и праздничные украшения.</summary>
        public static Color Hue(float h)
        {
            h = Mathf.Repeat(h, 1f) * 6f;
            float x = 1f - Mathf.Abs(Mathf.Repeat(h, 2f) - 1f);
            Color c = h < 1f ? new Color(1f, x, 0f) : h < 2f ? new Color(x, 1f, 0f) : h < 3f ? new Color(0f, 1f, x) : h < 4f ? new Color(0f, x, 1f) : h < 5f ? new Color(x, 0f, 1f) : new Color(1f, 0f, x);
            return Mix(c, Color.white, 0.22f);
        }

        private Color AccentAt(Vector3 p, bool second = false)
        {
            if (_style.Rainbow) return Hue((p.x + p.z * 0.8f + p.y * 0.6f) * 0.09f);
            return second ? _style.Accent2 : _style.Accent;
        }

        // ---------- затенение ----------

        private void Occlude(Vector3 point, Vector3 normal, Vector3 min, Vector3 max)
        {
            _occluders.Add(new Occluder { Point = point, Normal = normal, Min = min - Vector3.one * 0.25f, Max = max + Vector3.one * 0.25f });
        }

        private void OccludeFloor(FloorRect r, float y) { Occlude(new Vector3(r.X0, y, r.Z0), Vector3.up, new Vector3(r.X0, y, r.Z0), new Vector3(r.X1, y + 9f, r.Z1)); }
        private void OccludeBack(float x0, float x1, float z, float y0, float y1) { Occlude(new Vector3(x0, y0, z), Vector3.back, new Vector3(x0, y0, z - 9f), new Vector3(x1, y1, z)); }
        private void OccludeSide(float x, float z0, float z1, float y0, float y1) { Occlude(new Vector3(x, y0, z0), Vector3.left, new Vector3(x - 9f, y0, z0), new Vector3(x, y1, z1)); }

        private float Shade(Vector3 p, Vector3 n)
        {
            float light = 1f;
            for (int i = 0; i < _occluders.Count; i++)
            {
                Occluder o = _occluders[i];
                if (p.x < o.Min.x || p.y < o.Min.y || p.z < o.Min.z || p.x > o.Max.x || p.y > o.Max.y || p.z > o.Max.z) continue;
                float facing = Vector3.Dot(n, o.Normal);
                if (facing > 0.75f) continue;
                float d = Vector3.Dot(p - o.Point, o.Normal);
                if (d < -0.03f) continue;
                light *= 1f - (facing < -0.3f ? 0.25f : 0.46f) * Mathf.Exp(-Mathf.Max(0f, d) / 0.42f);
            }
            return Mathf.Max(0.3f, light);
        }

        // ---------- здание целиком ----------

        private void Assemble()
        {
            ShopLayout l = _layout;
            float w = l.Width, d = l.Depth;
            ShopZone floor2 = null, basement = null, annex = null;
            foreach (ShopZone z in l.Zones)
            {
                if (z.Id == "floor2") floor2 = z;
                else if (z.Id == "basement") basement = z;
                else if (z.Id == "annex") annex = z;
            }
            float back = floor2 != null ? floor2.Floor.Z1 : d, high = floor2 != null ? floor2.Height : 0f, right = annex != null ? annex.Floor.X1 : w;

            // Плоскости для затенения: сначала все, потом сами детали.
            OccludeFloor(l.Zones[0].Floor, 0f);
            OccludeBack(0f, w, d, 0f, floor2 != null ? high : WallHeight);
            OccludeSide(w, 0f, d, 0f, annex != null ? 0.95f : WallHeight);
            if (floor2 != null)
            {
                OccludeFloor(floor2.Floor, high);
                OccludeBack(0f, w, back, high, high + WallHeight);
                OccludeSide(w, d, back, high, high + WallHeight);
            }
            if (annex != null)
            {
                OccludeFloor(annex.Floor, 0f);
                OccludeBack(w, right, d, 0f, WallHeight);
                OccludeSide(right, 0f, d, 0f, WallHeight);
            }
            if (basement != null)
            {
                OccludeFloor(basement.Floor, basement.Height);
                OccludeBack(0f, w, basement.Floor.Z1, basement.Height, 0f);
                OccludeSide(w, basement.Floor.Z0, basement.Floor.Z1, basement.Height, 0f);
            }

            var holes = new List<FloorRect>();
            foreach (ShopLink link in l.Links) if (link.Stairs) holes.Add(link.Area);
            // Лестница на второй этаж стоит на полу зала: отверстие нужно только там, где ступени ниже пола.
            var hallHoles = new List<FloorRect>();
            if (basement != null) hallHoles.Add(new FloorRect(holes[holes.Count - 1].X0, -1f, holes[holes.Count - 1].X1, holes[holes.Count - 1].Z1));
            Floor(l.Zones[0].Floor, 0f, hallHoles, 1f);

            Edge(new Vector3(0f, 0f, 0f), new Vector3(right, 0f, 0f), Vector3.back);
            Edge(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, d), Vector3.left);
            if (floor2 == null) FullWall(Surface.Back(0f, 0f, d), w, WallHeight, true);
            else
            {
                Floor(floor2.Floor, high, holes, 1f);
                Riser(w, d, high, holes[0]);
                FullWall(Surface.Back(0f, high, back), w, WallHeight, true);
                FullWall(Surface.Side(w, high, back), back - d, WallHeight, false);
                Undercroft(d, back, high);
            }
            if (annex == null) FullWall(Surface.Side(w, 0f, d), d, WallHeight, false);
            else
            {
                Floor(annex.Floor, 0f, null, 1f);
                FullWall(Surface.Back(w, 0f, d), right - w, WallHeight, false);
                FullWall(Surface.Side(right, 0f, d), d, WallHeight, false);
                Partition(w, d);
            }
            if (basement != null) Pit(basement, w, holes[holes.Count - 1]);
            foreach (ShopLink link in l.Links) if (link.Stairs) Stairs(link);
        }

        // ---------- пол ----------

        private void Floor(FloorRect r, float y, List<FloorRect> holes, float light)
        {
            Surface s = Surface.Floor(0f, y, 0f);
            float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
            string pattern = _style.Floor;
            if (pattern == "planks" || pattern == "stone")
            {
                bool planks = pattern == "planks";
                float row = planks ? 0.24f : 0.62f;
                int rows = Mathf.Max(1, Mathf.RoundToInt(d / row));
                row = d / rows;
                for (int j = 0; j < rows; j++)
                {
                    float x = r.X0 - (planks ? Next(0f, 1.4f) : Next(0f, 0.6f));
                    while (x < r.X1 - 0.01f)
                    {
                        float len = planks ? Next(1.3f, 2.1f) : Next(0.55f, 1.15f), end = x + len;
                        if (r.X1 - end < 0.3f) end = r.X1;
                        Color c = Dim(Jitter(Mix(_style.FloorA, _style.FloorB, Next()), planks ? 0.05f : 0.08f), light);
                        FloorTile(s, new FloorRect(Mathf.Max(r.X0, x), r.Z0 + j * row, Mathf.Min(r.X1, end), r.Z0 + (j + 1) * row), holes, c, planks ? 0.007f : 0.028f, planks ? 0.006f : 0.016f, light);
                        x = end;
                    }
                }
                return;
            }
            int nx = Mathf.Max(1, Mathf.RoundToInt(w / _style.TileSize)), nz = Mathf.Max(1, Mathf.RoundToInt(d / _style.TileSize));
            float sx = w / nx, sz = d / nz;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    bool odd = ((i + j) & 1) == 1;
                    Color c;
                    switch (pattern)
                    {
                        case "tiles": c = Jitter(Mix(_style.FloorA, _style.FloorB, Next()), 0.015f); break;
                        case "grid":
                        case "stars": c = Jitter(odd ? _style.FloorA : _style.FloorB, 0.05f); break;
                        default: c = Jitter(odd ? _style.FloorA : _style.FloorB, 0.03f); break;
                    }
                    var cell = new FloorRect(r.X0 + i * sx, r.Z0 + j * sz, r.X0 + (i + 1) * sx, r.Z0 + (j + 1) * sz);
                    FloorTile(s, cell, holes, Dim(c, light), 0.010f, 0.005f, light);
                    if (Covered(cell, holes)) continue;
                    Vector2 mid = new Vector2((cell.X0 + cell.X1) * 0.5f, (cell.Z0 + cell.Z1) * 0.5f);
                    if (pattern == "diamonds" && odd && i > 0 && j > 0)
                    {
                        _kit.Paint(((i + j) & 2) == 0 ? _style.Accent : _style.Accent2, 0.8f, _style.Neon > 0.9f ? 0.35f : 0.05f);
                        _kit.Shape(s, cell.X0, cell.Z0, new[] { new Vector2(0.12f, 0f), new Vector2(0f, 0.12f), new Vector2(-0.12f, 0f), new Vector2(0f, -0.12f) }, 0.0025f);
                    }
                    else if (pattern == "stars" && Next() < 0.42f)
                    {
                        _kit.Paint(Mix(_style.Accent2, Color.white, Next(0.2f, 0.8f)), 0.5f, Next(0.7f, 1.3f));
                        float size = Next(0.035f, 0.10f);
                        _kit.Shape(s, mid.x + Next(-0.25f, 0.25f) * sx, mid.y + Next(-0.25f, 0.25f) * sz, MeshKit.Star(size > 0.07f ? 5 : 4, size, 0.42f, Next(0f, 1f)), 0.003f);
                    }
                }
        }

        private static bool Covered(FloorRect r, List<FloorRect> holes)
        {
            if (holes == null) return false;
            for (int i = 0; i < holes.Count; i++) if (r.Overlaps(holes[i], 0f)) return true;
            return false;
        }

        /// <summary>Одна плитка с затиркой под ней. Отверстия под лестницы вырезаются.</summary>
        private void FloorTile(Surface s, FloorRect r, List<FloorRect> holes, Color color, float bevel, float gap, float light)
        {
            _pieces.Clear();
            _pieces.Add(r);
            if (holes != null)
                for (int h = 0; h < holes.Count; h++)
                {
                    FloorRect o = holes[h];
                    _spare.Clear();
                    for (int i = 0; i < _pieces.Count; i++)
                    {
                        FloorRect p = _pieces[i];
                        if (!p.Overlaps(o, 0f)) { _spare.Add(p); continue; }
                        if (p.X0 < o.X0) _spare.Add(new FloorRect(p.X0, p.Z0, o.X0, p.Z1));
                        if (p.X1 > o.X1) _spare.Add(new FloorRect(o.X1, p.Z0, p.X1, p.Z1));
                        float a = Mathf.Max(p.X0, o.X0), b = Mathf.Min(p.X1, o.X1);
                        if (p.Z0 < o.Z0) _spare.Add(new FloorRect(a, p.Z0, b, o.Z0));
                        if (p.Z1 > o.Z1) _spare.Add(new FloorRect(a, o.Z1, b, p.Z1));
                    }
                    _pieces.Clear();
                    _pieces.AddRange(_spare);
                }
            for (int i = 0; i < _pieces.Count; i++)
            {
                FloorRect p = _pieces[i];
                float w = p.X1 - p.X0, d = p.Z1 - p.Z0;
                if (w < 0.03f || d < 0.03f) continue;
                Color grout = _style.Rainbow ? AccentAt(s.At(p.X0, p.Z0, 0f)) : _style.Grout;
                _kit.Paint(Dim(grout, light), 0.1f, _style.GroutGlow * light);
                _kit.Quad(s.At(p.X0, p.Z0, -0.012f), s.At(p.X1, p.Z0, -0.012f), s.At(p.X1, p.Z1, -0.012f), s.At(p.X0, p.Z1, -0.012f), Vector3.up);
                _kit.Paint(color, _style.FloorGloss);
                _kit.Tile(s, (p.X0 + p.X1) * 0.5f, (p.Z0 + p.Z1) * 0.5f, w - gap * 2f, d - gap * 2f, -0.012f, 0f, Mathf.Min(bevel, 0.4f * Mathf.Min(w, d)));
            }
        }

        /// <summary>Боковина пола на открытой стороне, с неоновой линией у богатых магазинов.</summary>
        private void Edge(Vector3 a, Vector3 b, Vector3 outside)
        {
            Vector3 mid = (a + b) * 0.5f, along = b - a;
            float len = along.magnitude;
            var size = Mathf.Abs(along.x) > Mathf.Abs(along.z) ? new Vector3(len + 0.2f, 0.30f, 0.10f) : new Vector3(0.10f, 0.30f, len + 0.2f);
            _kit.Paint(_style.Slab, 0.35f);
            _kit.Box(mid + outside * 0.05f + Vector3.down * 0.153f, size, 0.015f, 1f);
            if (_style.SlabGlow > 0f) Neon(a + outside * 0.115f + Vector3.down * 0.09f, b + outside * 0.115f + Vector3.down * 0.09f, _style.SlabGlow, 0.018f, 0.12f, true);
        }

        /// <summary>Неоновая трубка с ореолом.</summary>
        private void Neon(Vector3 a, Vector3 b, float power, float radius = 0.016f, float halo = 0.11f, bool second = false)
        {
            int parts = _style.Rainbow ? Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 0.8f)) : 1;
            for (int i = 0; i < parts; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)parts), q = Vector3.Lerp(a, b, (i + 1) / (float)parts);
                Color c = AccentAt((p + q) * 0.5f, second);
                _kit.Paint(Mix(c, Color.white, 0.15f), 0.4f, power);
                Func<Vector3, Vector3, float> shade = _kit.Shade;
                _kit.Shade = null;
                _kit.Tube(p, q, radius, 6);
                _kit.Shade = shade;
                _glow.Color = c;
                _glow.Halo = 0.34f * Mathf.Min(1f, power);
                _glow.Tube(p, q, halo, 8);
            }
        }

        // ---------- второй этаж, подвал, павильон ----------

        /// <summary>Стена под вторым этажом, перила и край верхнего пола.</summary>
        private void Riser(float w, float d, float high, FloorRect stairs)
        {
            Surface s = Surface.Back(0f, 0f, d);
            WallFace(s, w, high - 0.12f);
            _kit.Paint(_style.Trim, 0.5f);
            _kit.Box(new Vector3(stairs.X0 * 0.5f, high - 0.065f, d - 0.01f), new Vector3(stairs.X0, 0.13f, 0.16f), 0.02f);
            _kit.Box(new Vector3((stairs.X1 + w) * 0.5f, high - 0.065f, d - 0.01f), new Vector3(w - stairs.X1, 0.13f, 0.16f), 0.02f, 1f);
            if (_style.Neon > 0f) Neon(new Vector3(stairs.X1, high - 0.07f, d - 0.105f), new Vector3(w, high - 0.07f, d - 0.105f), _style.Neon);
            Railing(new Vector3(stairs.X1 + 0.04f, high, d + 0.05f), new Vector3(w - 0.05f, high, d + 0.05f), 0.8f);
        }

        /// <summary>Перила: стойки, поручень и лёгкое стекло.</summary>
        private void Railing(Vector3 a, Vector3 b, float height)
        {
            Vector3 along = b - a, up = Vector3.up * height;
            int posts = Mathf.Max(1, Mathf.RoundToInt(along.magnitude / 1.3f));
            Color metal = Mix(_style.Trim, Color.white, 0.25f);
            for (int i = 0; i <= posts; i++)
            {
                Vector3 p = a + along * (i / (float)posts);
                _kit.Paint(metal, 0.8f);
                _kit.Tube(p, p + up, 0.022f, 6);
                _kit.Ball(p + up, 0.036f, 8);
            }
            _kit.Paint(metal, 0.85f);
            _kit.Tube(a + up, b + up, 0.026f, 6);
            _glow.Color = Mix(_style.Accent2, Color.white, 0.5f);
            _glow.HaloFade = false;
            _glow.Halo = 0.10f;
            Vector3 low = Vector3.up * 0.08f, top = Vector3.up * (height - 0.06f);
            Vector3 normal = Vector3.Cross(Vector3.up, along).normalized;
            if (Vector3.Dot(normal, new Vector3(-1f, 0f, -1f)) < 0f) normal = -normal;
            _glow.Quad(a + low, b + low, b + top, a + top, normal);
            _glow.HaloFade = true;
        }

        /// <summary>Боковая сторона второго этажа: стена с окнами на улицу.</summary>
        private void Undercroft(float d, float back, float high)
        {
            Surface s = Surface.Side(0f, 0f, back);
            float len = back - d;
            WallFace(s, len, high - 0.12f, false);
            for (int i = 0; i < 3; i++) Window(s, len * (i + 0.5f) / 3f, 0.78f, 1.15f, 0.62f);
            _kit.Paint(_style.Trim, 0.5f);
            _kit.Box(new Vector3(0f, high - 0.065f, (d + back) * 0.5f), new Vector3(0.18f, 0.13f, len + 0.1f), 0.02f, 1f);
            _kit.Paint(_style.Cap, 0.4f, _style.CapGlow);
            _kit.Box(new Vector3(0.05f, high + 0.05f, (d + back) * 0.5f), new Vector3(0.10f, 0.10f, len), 0.02f, 1f);
        }

        /// <summary>Перегородка с колоннами между залом и павильоном.</summary>
        private void Partition(float w, float d)
        {
            FloorRect gate = new FloorRect(w, 4.6f, w, 7f);
            foreach (ShopLink link in _layout.Links) if (!link.Stairs) gate = link.Area;
            const float H = 0.95f;
            float[] from = { 0f, gate.Z1 }, to = { gate.Z0, d };
            for (int i = 0; i < 2; i++)
            {
                float len = to[i] - from[i];
                WallFace(Surface.Side(w - 0.06f, 0f, to[i]), len, H, false);
                _kit.Paint(Dim(_style.WallA, 0.9f), 0.2f);
                _kit.Box(new Vector3(w + 0.02f, H * 0.5f, (from[i] + to[i]) * 0.5f), new Vector3(0.14f, H, len), 0.01f, 0.8f);
                _kit.Paint(_style.Cap, 0.4f, _style.CapGlow);
                _kit.Box(new Vector3(w, H + 0.03f, (from[i] + to[i]) * 0.5f), new Vector3(0.24f, 0.07f, len + 0.06f), 0.02f, 0.8f);
            }
            Color shaft = Mix(_style.WallB, Color.white, 0.3f);
            foreach (float z in new[] { 0.14f, gate.Z0 - 0.02f, gate.Z1 + 0.02f, d - 0.16f }) Column(new Vector3(w, 0f, z), WallHeight, 0.13f, shaft);
            _kit.Paint(_style.Trim, 0.5f);
            _kit.Box(new Vector3(w, WallHeight + 0.04f, d * 0.5f), new Vector3(0.26f, 0.24f, d + 0.06f), 0.03f, 0.8f);
            _kit.Paint(_style.Cap, 0.4f, _style.CapGlow);
            _kit.Box(new Vector3(w, WallHeight + 0.18f, d * 0.5f), new Vector3(0.32f, 0.06f, d + 0.12f), 0.02f, 0.8f);
            Neon(new Vector3(w - 0.145f, WallHeight + 0.02f, 0.05f), new Vector3(w - 0.145f, WallHeight + 0.02f, d - 0.05f), Mathf.Max(0.6f, _style.Neon));
        }

        private void Column(Vector3 foot, float height, float radius, Color shaft)
        {
            _kit.Paint(shaft, 0.6f);
            _kit.Lathe(foot, new[] { new Vector2(radius, 0.12f), new Vector2(radius * 0.94f, height * 0.5f), new Vector2(radius, height - 0.14f) }, 14);
            _kit.Paint(_style.Trim, 0.7f);
            foreach (float y in new[] { 0f, height - 0.16f })
                _kit.Lathe(foot + Vector3.up * y, new[] { new Vector2(radius * 1.35f, 0f), new Vector2(radius * 1.42f, 0.03f), new Vector2(radius * 1.42f, 0.09f), new Vector2(radius * 1.1f, 0.15f), new Vector2(0f, 0.16f) }, 14);
        }

        /// <summary>Подвал: открытый нижний зал перед магазином.</summary>
        private void Pit(ShopZone zone, float w, FloorRect stairs)
        {
            FloorRect r = zone.Floor;
            float h = -zone.Height;
            Floor(r, zone.Height, null, 0.88f);
            // Дальняя подпорная стена разорвана лестницей.
            WallFace(Surface.Back(0f, zone.Height, r.Z1), stairs.X0, h, false);
            WallFace(new Surface { Origin = new Vector3(stairs.X1, zone.Height, r.Z1), Right = Vector3.right, Up = Vector3.up, Normal = Vector3.back }, w - stairs.X1, h, false);
            WallFace(Surface.Side(w, zone.Height, r.Z1), r.Z1 - r.Z0, h, false);
            // Дорожка между подвалом и залом.
            Floor(new FloorRect(0f, r.Z1, w, -0.1f), -0.004f, new List<FloorRect> { stairs }, 1f);
            _kit.Paint(_style.Slab, 0.3f);
            _kit.Box(new Vector3(stairs.X1 + 0.03f, -0.23f, (r.Z1 + stairs.Z1) * 0.5f), new Vector3(0.06f, 0.46f, stairs.Z1 - r.Z1), 0.01f);
            _kit.Box(new Vector3(stairs.X0 - 0.03f, -0.23f, (r.Z1 + stairs.Z1) * 0.5f), new Vector3(0.06f, 0.46f, stairs.Z1 - r.Z1), 0.01f);
            // Бортик вокруг проёма.
            _kit.Paint(_style.Trim, 0.5f);
            _kit.Box(new Vector3(-0.09f, 0.03f, (r.Z0 + r.Z1) * 0.5f), new Vector3(0.18f, 0.16f, r.Z1 - r.Z0 + 0.36f), 0.03f, 1f);
            _kit.Box(new Vector3(w * 0.5f, 0.03f, r.Z0 - 0.09f), new Vector3(w + 0.36f, 0.16f, 0.18f), 0.03f, 1f);
            _kit.Box(new Vector3(w + 0.09f, 0.03f, (r.Z0 + r.Z1) * 0.5f), new Vector3(0.18f, 0.16f, r.Z1 - r.Z0 + 0.36f), 0.03f, 1f);
            float glow = Mathf.Max(0.7f, _style.Neon);
            Neon(new Vector3(-0.185f, 0.05f, r.Z0 - 0.1f), new Vector3(-0.185f, 0.05f, r.Z1), glow, 0.018f, 0.12f, true);
            Neon(new Vector3(-0.1f, 0.05f, r.Z0 - 0.185f), new Vector3(w + 0.1f, 0.05f, r.Z0 - 0.185f), glow, 0.018f, 0.12f, true);
            Railing(new Vector3(stairs.X1 + 0.1f, 0f, r.Z1 + 0.06f), new Vector3(w - 0.05f, 0f, r.Z1 + 0.06f), 0.62f);
        }

        private void Stairs(ShopLink link)
        {
            FloorRect r = link.Area;
            float from = link.HeightAtStart, to = link.HeightAtEnd, w = r.X1 - r.X0, x = (r.X0 + r.X1) * 0.5f;
            int n = Mathf.RoundToInt((to - from) / 0.15f);
            float run = (r.Z1 - r.Z0) / n, rise = (to - from) / n;
            for (int i = 0; i < n; i++)
            {
                float top = from + rise * (i + 1) - (i == n - 1 ? 0.004f : 0f), z = r.Z0 + run * (i + 0.5f);
                _kit.Paint(Dim(_style.Trim, 0.82f + 0.02f * i), 0.4f);
                _kit.Box(new Vector3(x, (from + top) * 0.5f, z), new Vector3(w, top - from, run + 0.004f), 0.012f, 0.6f);
                _kit.Paint(AccentAt(new Vector3(x, top, z)), 0.5f, Mathf.Max(0.55f, _style.Neon));
                _kit.Box(new Vector3(x, top + 0.002f, z - run * 0.5f + 0.035f), new Vector3(w - 0.12f, 0.012f, 0.035f), 0.004f);
            }
            Vector3 a = new Vector3(r.X1 - 0.04f, from, r.Z0 + 0.1f), b = new Vector3(r.X1 - 0.04f, to, r.Z1 - 0.15f);
            Railing(a, b, 0.72f);
        }
    }
}
