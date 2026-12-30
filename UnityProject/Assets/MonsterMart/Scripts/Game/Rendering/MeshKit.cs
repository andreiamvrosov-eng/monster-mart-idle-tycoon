using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Плоскость стены или пола: где начинается, куда идёт вправо и вверх и куда смотрит.</summary>
    public struct Surface
    {
        public Vector3 Origin, Right, Up, Normal;

        public Vector3 At(float x, float y, float depth) { return Origin + Right * x + Up * y + Normal * depth; }

        /// <summary>Стена вдоль оси X, лицом к камере (в сторону -Z).</summary>
        public static Surface Back(float x, float y, float z) { return new Surface { Origin = new Vector3(x, y, z), Right = Vector3.right, Up = Vector3.up, Normal = Vector3.back }; }
        /// <summary>Стена вдоль оси Z, лицом к камере (в сторону -X). Начало — дальний угол, вправо — к камере.</summary>
        public static Surface Side(float x, float y, float z) { return new Surface { Origin = new Vector3(x, y, z), Right = Vector3.back, Up = Vector3.up, Normal = Vector3.left }; }
        /// <summary>Пол лицом вверх: x — вправо, y — вдоль Z.</summary>
        public static Surface Floor(float x, float y, float z) { return new Surface { Origin = new Vector3(x, y, z), Right = Vector3.right, Up = Vector3.forward, Normal = Vector3.up }; }
    }

    /// <summary>
    /// Собирает сетку прямо в игре: плитка, кирпичи, балки, трубки и готовые модели складываются в одну
    /// сетку с мягким затенением, поэтому большое здание рисуется за один-два вызова.
    /// </summary>
    public sealed class MeshKit
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color32> _colors = new List<Color32>();
        private readonly List<Vector4> _uv = new List<Vector4>();
        private readonly List<int> _triangles = new List<int>();

        /// <summary>Затенение в точке: 1 — открытое место, 0 — глубокий угол. null — без затенения.</summary>
        public Func<Vector3, Vector3, float> Shade;
        public Color Color = Color.white;
        public float Gloss = 0.2f;
        /// <summary>Собственное свечение, 0–4.</summary>
        public float Emit;
        /// <summary>Сила ореола для сеток вида Glow (хранится в прозрачности). Меньше нуля — обычная сетка.</summary>
        public float Halo = -1f;
        /// <summary>Ореол гаснет к краям трубки или шара. Для плоских пятен света выключается.</summary>
        public bool HaloFade = true;

        public int Count { get { return _vertices.Count; } }

        public MeshKit Paint(Color color, float gloss = 0.2f, float emit = 0f)
        {
            Color = color;
            Gloss = gloss;
            Emit = emit;
            return this;
        }

        private int Vertex(Vector3 p, Vector3 n)
        {
            _vertices.Add(p);
            _normals.Add(n);
            Color32 c = Color;
            if (Halo >= 0f) c.a = (byte)Mathf.RoundToInt(Mathf.Clamp01(Halo) * 255f);
            else c.a = Shade == null ? (byte)255 : (byte)Mathf.RoundToInt(Mathf.Clamp01(Shade(p, n)) * 255f);
            _colors.Add(c);
            _uv.Add(new Vector4(0.5f, 0.5f, Halo >= 0f ? (HaloFade ? 1f : 0f) : Gloss, Mathf.Clamp01(Emit * 0.25f)));
            return _vertices.Count - 1;
        }

        /// <summary>Добавить вершину вручную; вернуть её номер.</summary>
        public int Add(Vector3 point, Vector3 normal) { return Vertex(point, normal); }

        /// <summary>Соединить три вершины; лицевая сторона определяется по их нормалям.</summary>
        public void Join(int a, int b, int c) { Triangle(a, b, c); }

        private void Triangle(int a, int b, int c)
        {
            Vector3 n = Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]);
            _triangles.Add(a);
            if (Vector3.Dot(n, _normals[a] + _normals[b] + _normals[c]) >= 0f) { _triangles.Add(b); _triangles.Add(c); }
            else { _triangles.Add(c); _triangles.Add(b); }
        }

        /// <summary>Четырёхугольник: вершины по кругу.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int i = Vertex(a, normal);
            Vertex(b, normal);
            Vertex(c, normal);
            Vertex(d, normal);
            Triangle(i, i + 1, i + 2);
            Triangle(i, i + 2, i + 3);
        }

        /// <summary>Плоскость, разбитая на клетки: нужна там, где затенение меняется плавно.</summary>
        public void Grid(Surface s, float x, float y, float w, float h, float depth, float step)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt(w / step)), ny = Mathf.Max(1, Mathf.CeilToInt(h / step)), start = Count;
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++) Vertex(s.At(x + w * i / nx, y + h * j / ny, depth), s.Normal);
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = start + j * (nx + 1) + i;
                    Triangle(a, a + 1, a + nx + 2);
                    Triangle(a, a + nx + 2, a + nx + 1);
                }
        }

        /// <summary>Плитка: выпуклый прямоугольник с фасками. x, y — центр на поверхности.</summary>
        public void Tile(Surface s, float x, float y, float w, float h, float from, float to, float bevel)
        {
            float a = w * 0.5f, b = h * 0.5f;
            float ia = Mathf.Max(0f, a - bevel), ib = Mathf.Max(0f, b - bevel);
            Quad(s.At(x - ia, y - ib, to), s.At(x + ia, y - ib, to), s.At(x + ia, y + ib, to), s.At(x - ia, y + ib, to), s.Normal);
            Vector3 l = s.Right * -1f, d = s.Up * -1f;
            Bevel(s, x - a, y - b, x + a, y - b, x + ia, y - ib, x - ia, y - ib, from, to, d);
            Bevel(s, x + a, y - b, x + a, y + b, x + ia, y + ib, x + ia, y - ib, from, to, s.Right);
            Bevel(s, x + a, y + b, x - a, y + b, x - ia, y + ib, x + ia, y + ib, from, to, s.Up);
            Bevel(s, x - a, y + b, x - a, y - b, x - ia, y - ib, x - ia, y + ib, from, to, l);
        }

        private void Bevel(Surface s, float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, float from, float to, Vector3 side)
        {
            Vector3 low = (side + s.Normal * 0.35f).normalized, high = (side * 0.5f + s.Normal).normalized;
            int i = Vertex(s.At(x0, y0, from), low);
            Vertex(s.At(x1, y1, from), low);
            Vertex(s.At(x2, y2, to), high);
            Vertex(s.At(x3, y3, to), high);
            Triangle(i, i + 1, i + 2);
            Triangle(i, i + 2, i + 3);
        }

        /// <summary>Брусок со скруглёнными рёбрами. Длинные стороны делятся на части шагом step.</summary>
        public void Box(Vector3 center, Vector3 size, float bevel = 0.02f, float step = 0f)
        {
            Vector3 h = size * 0.5f;
            Face(center, Vector3.right, Vector3.up, Vector3.back, h.x, h.y, h.z, bevel, step);
            Face(center, Vector3.left, Vector3.up, Vector3.forward, h.x, h.y, h.z, bevel, step);
            Face(center, Vector3.back, Vector3.up, Vector3.left, h.z, h.y, h.x, bevel, step);
            Face(center, Vector3.forward, Vector3.up, Vector3.right, h.z, h.y, h.x, bevel, step);
            Face(center, Vector3.right, Vector3.forward, Vector3.up, h.x, h.z, h.y, bevel, step);
            Face(center, Vector3.right, Vector3.back, Vector3.down, h.x, h.z, h.y, bevel, step);
        }

        private void Face(Vector3 c, Vector3 r, Vector3 u, Vector3 n, float a, float b, float d, float bevel, float step)
        {
            bevel = Mathf.Min(bevel, Mathf.Min(a, b) * 0.9f);
            float ia = a - bevel, ib = b - bevel, e = bevel * 0.5f;
            var s = new Surface { Origin = c + n * d, Right = r, Up = u, Normal = n };
            if (step > 0f) Grid(s, -ia, -ib, ia * 2f, ib * 2f, 0f, step);
            else Quad(s.At(-ia, -ib, 0f), s.At(ia, -ib, 0f), s.At(ia, ib, 0f), s.At(-ia, ib, 0f), n);
            if (bevel <= 0f) return;
            // Половина фаски на каждой грани: соседние грани сходятся посередине ребра.
            Strip(s.At(-ia, -ib, 0f), s.At(ia, -ib, 0f), s.At(a - e, -b + e, -e), s.At(-a + e, -b + e, -e), n, (n - u).normalized);
            Strip(s.At(ia, ib, 0f), s.At(-ia, ib, 0f), s.At(-a + e, b - e, -e), s.At(a - e, b - e, -e), n, (n + u).normalized);
            Strip(s.At(ia, -ib, 0f), s.At(ia, ib, 0f), s.At(a - e, b - e, -e), s.At(a - e, -b + e, -e), n, (n + r).normalized);
            Strip(s.At(-ia, ib, 0f), s.At(-ia, -ib, 0f), s.At(-a + e, -b + e, -e), s.At(-a + e, b - e, -e), n, (n - r).normalized);
        }

        private void Strip(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inner, Vector3 outer)
        {
            int i = Vertex(a, inner);
            Vertex(b, inner);
            Vertex(c, outer);
            Vertex(d, outer);
            Triangle(i, i + 1, i + 2);
            Triangle(i, i + 2, i + 3);
        }

        /// <summary>Плоская фигура (выпуклая или звезда) на поверхности: контур по кругу.</summary>
        public void Shape(Surface s, float x, float y, Vector2[] outline, float depth)
        {
            int center = Vertex(s.At(x, y, depth), s.Normal), n = outline.Length;
            for (int i = 0; i < n; i++) Vertex(s.At(x + outline[i].x, y + outline[i].y, depth), s.Normal);
            for (int i = 0; i < n; i++) Triangle(center, center + 1 + i, center + 1 + (i + 1) % n);
        }

        /// <summary>Мягкое пятно света: в центре яркое, к краю исчезает.</summary>
        public void Pool(Surface s, float x, float y, float radius, float depth, float strength, int points = 18)
        {
            float keep = Halo;
            HaloFade = false;
            Halo = strength;
            int center = Vertex(s.At(x, y, depth), s.Normal);
            Halo = strength * 0.45f;
            int middle = Count;
            for (int i = 0; i < points; i++) Vertex(s.At(x + Mathf.Cos(i * Mathf.PI * 2f / points) * radius * 0.5f, y + Mathf.Sin(i * Mathf.PI * 2f / points) * radius * 0.5f, depth), s.Normal);
            Halo = 0f;
            int edge = Count;
            for (int i = 0; i < points; i++) Vertex(s.At(x + Mathf.Cos(i * Mathf.PI * 2f / points) * radius, y + Mathf.Sin(i * Mathf.PI * 2f / points) * radius, depth), s.Normal);
            for (int i = 0; i < points; i++)
            {
                int n = (i + 1) % points;
                Triangle(center, middle + i, middle + n);
                Triangle(middle + i, edge + i, edge + n);
                Triangle(middle + i, edge + n, middle + n);
            }
            Halo = keep;
            HaloFade = true;
        }

        public static Vector2[] Star(int points, float radius, float inner, float turn = 0f)
        {
            var result = new Vector2[points * 2];
            for (int i = 0; i < result.Length; i++)
            {
                float a = Mathf.PI * 0.5f + turn + i * Mathf.PI / points, r = (i & 1) == 0 ? radius : radius * inner;
                result[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return result;
        }

        public static Vector2[] Circle(int points, float radius, float squash = 1f)
        {
            var result = new Vector2[points];
            for (int i = 0; i < points; i++)
            {
                float a = i * Mathf.PI * 2f / points;
                result[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * squash);
            }
            return result;
        }

        /// <summary>Труба по точкам.</summary>
        public void Tube(IList<Vector3> path, float radius, int sides = 6, bool closed = false)
        {
            int n = path.Count, start = Count;
            Vector3 up = Vector3.up;
            for (int i = 0; i < n; i++)
            {
                Vector3 before = path[closed ? (i + n - 1) % n : Mathf.Max(0, i - 1)], after = path[closed ? (i + 1) % n : Mathf.Min(n - 1, i + 1)];
                Vector3 dir = (after - before).normalized;
                if (Mathf.Abs(Vector3.Dot(dir, up)) > 0.95f) up = Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up;
                Vector3 side = Vector3.Cross(dir, up).normalized;
                up = Vector3.Cross(side, dir).normalized;
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides;
                    Vector3 o = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    Vertex(path[i] + o * radius, o);
                }
            }
            int rings = closed ? n : n - 1;
            for (int i = 0; i < rings; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = start + i * sides + k, b = start + i * sides + (k + 1) % sides;
                    int c = start + (i + 1) % n * sides + (k + 1) % sides, d = start + (i + 1) % n * sides + k;
                    Triangle(a, b, c);
                    Triangle(a, c, d);
                }
        }

        public void Tube(Vector3 a, Vector3 b, float radius, int sides = 6) { Tube(new[] { a, b }, radius, sides); }

        /// <summary>Тело вращения вокруг вертикали: профиль снизу вверх (x — радиус, y — высота).</summary>
        public void Lathe(Vector3 center, Vector2[] profile, int sides)
        {
            int start = Count, n = profile.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 t = profile[Mathf.Min(n - 1, i + 1)] - profile[Mathf.Max(0, i - 1)];
                Vector2 o = new Vector2(t.y, -t.x).normalized;
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    Vertex(center + new Vector3(c * profile[i].x, profile[i].y, s * profile[i].x), new Vector3(c * o.x, o.y, s * o.x));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = start + i * (sides + 1) + k, b = a + 1, c = b + sides + 1, d = a + sides + 1;
                    Triangle(a, b, c);
                    Triangle(a, c, d);
                }
        }

        public void Ball(Vector3 center, float radius, int sides = 10)
        {
            int rings = Mathf.Max(4, sides / 2 + 1);
            var profile = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float a = -Mathf.PI * 0.5f + Mathf.PI * i / rings;
                profile[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
            }
            Lathe(center, profile, sides);
        }

        /// <summary>Добавить готовую модель: место, поворот, размер, оттенок.</summary>
        public void Append(ModelAsset model, MeshKind kind, Vector3 position, float yaw, Vector3 scale, Color tint)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            var squash = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            foreach (ModelAsset.Part part in model.Parts)
            {
                if (part.kind != kind) continue;
                int start = Count;
                for (int i = 0; i < part.vertices.Length; i++)
                {
                    _vertices.Add(position + turn * Vector3.Scale(part.vertices[i], scale));
                    _normals.Add((turn * Vector3.Scale(part.normals[i], squash)).normalized);
                    Color32 c = part.colors[i];
                    c.r = (byte)Mathf.Min(255f, c.r * tint.r);
                    c.g = (byte)Mathf.Min(255f, c.g * tint.g);
                    c.b = (byte)Mathf.Min(255f, c.b * tint.b);
                    _colors.Add(c);
                    _uv.Add(part.uv[i]);
                }
                for (int i = 0; i < part.triangles.Length; i++) _triangles.Add(start + part.triangles[i]);
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _uv);
            mesh.SetTriangles(_triangles, 0, true);
            return mesh;
        }

        /// <summary>Готовый предмет сцены из собранной сетки. Пустая сетка не создаётся.</summary>
        public GameObject Spawn(string name, Transform parent, MeshKind kind)
        {
            if (Count == 0) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Build(name);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Materials.Of(kind);
            ModelInstance.Setup(renderer);
            return go;
        }
    }
}
