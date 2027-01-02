using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Товары на полке: до 15 штук одной сеткой. У каждой штуки своя кость, поэтому предметы
    /// появляются и исчезают по одному, а рисуется полка за один вызов.
    /// </summary>
    public sealed class ProductCluster
    {
        public const int Slots = 15;
        private const int PerRow = 5;

        private sealed class Shape { public Mesh Mesh; public MeshKind Kind; }

        private static readonly Dictionary<string, List<Shape>> Cache = new Dictionary<string, List<Shape>>();
        // Сначала заполняется средний ряд, затем верхний и нижний: на полупустой полке товар остаётся на виду.
        private static readonly int[] Order = { 7, 6, 8, 5, 9, 12, 11, 13, 10, 14, 2, 1, 3, 0, 4 };

        private readonly Transform _root;
        private readonly Transform[] _bones = new Transform[Slots];
        private readonly Vector3[] _rest = new Vector3[Slots];
        private readonly Spring[] _size = new Spring[Slots];
        private readonly float[] _delay = new float[Slots];
        private readonly bool[] _visible = new bool[Slots];
        private readonly List<GameObject> _renderers = new List<GameObject>();
        private string _product;
        private bool _settled = true;

        public ProductCluster(Transform parent)
        {
            _root = new GameObject("Products").transform;
            _root.SetParent(parent, false);
            for (int i = 0; i < Slots; i++)
            {
                _bones[i] = new GameObject("slot" + i).transform;
                _bones[i].SetParent(_root, false);
                _bones[i].localScale = Vector3.zero;
            }
        }

        public int Count { get; private set; }

        /// <summary>Расставить места по точкам крепления полки.</summary>
        public void Attach(ModelInstance shelf)
        {
            foreach (ModelAsset.Socket s in shelf.Asset.Sockets)
            {
                int index;
                if (s.name.Length < 2 || s.name[0] != 's' || !int.TryParse(s.name.Substring(1), out index) || index >= Slots) continue;
                _bones[index].localPosition = _rest[index] = s.position;
                _bones[index].localRotation = Quaternion.Euler(0f, (index * 37 % 11 - 5) * 2.4f, 0f);
            }
        }

        public void SetProduct(string product)
        {
            if (_product == product) return;
            _product = product;
            foreach (GameObject go in _renderers) Object.Destroy(go);
            _renderers.Clear();
            for (int i = 0; i < Slots; i++) { _visible[i] = false; _size[i].Reset(0f); _bones[i].localScale = Vector3.zero; }
            Count = 0;
            if (product == null) return;
            foreach (Shape shape in ShapesOf(product))
            {
                var go = new GameObject(shape.Kind.ToString());
                go.transform.SetParent(_root, false);
                var skin = go.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh = shape.Mesh;
                skin.bones = _bones;
                skin.rootBone = _root;
                skin.localBounds = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(2.4f, 2.6f, 1.4f));
                skin.quality = SkinQuality.Bone1;
                skin.updateWhenOffscreen = false;
                skin.sharedMaterial = Materials.Of(shape.Kind);
                ModelInstance.Setup(skin);
                _renderers.Add(go);
            }
        }

        /// <summary>Показать count предметов. Новые появляются по очереди, лишние исчезают.</summary>
        public void SetCount(int count, bool animate, float delay = 0f)
        {
            count = Mathf.Clamp(count, 0, Slots);
            float wait = delay;
            for (int i = 0; i < Slots; i++)
            {
                int slot = Order[i];
                bool visible = i < count;
                if (visible == _visible[slot]) continue;
                _visible[slot] = visible;
                if (!animate)
                {
                    _size[slot].Reset(visible ? 1f : 0f);
                    _bones[slot].localScale = Vector3.one * _size[slot].Value;
                    continue;
                }
                _delay[slot] = visible ? wait : 0f;
                _size[slot].Speed = 0f;
                if (visible) wait += 0.028f;
            }
            Count = count;
            _settled = false;
        }

        /// <summary>Невесомость: предметы всплывают и медленно вращаются. 0 — стоят на местах.</summary>
        public void Float(float amount, float time)
        {
            for (int i = 0; i < Slots; i++)
            {
                float a = time * (0.7f + i % 4 * 0.13f) + i * 1.7f;
                _bones[i].localPosition = _rest[i] + new Vector3(Mathf.Sin(a) * 0.10f, 0.30f + Mathf.Sin(a * 1.3f) * 0.16f + i / PerRow * 0.12f, -0.28f + Mathf.Cos(a * 0.8f) * 0.12f) * amount;
                _bones[i].localRotation = Quaternion.Euler(Mathf.Sin(a * 0.6f) * 40f * amount, (i * 37 % 11 - 5) * 2.4f + a * 40f * amount, Mathf.Cos(a * 0.7f) * 40f * amount);
            }
        }

        /// <summary>Место предмета, который исчезнет следующим.</summary>
        public Vector3 LastItem { get { return _bones[Order[Mathf.Clamp(Count - 1, 0, Slots - 1)]].position; } }

        public void Tick(float dt)
        {
            if (_settled) return;
            bool settled = true;
            for (int i = 0; i < Slots; i++)
            {
                float target = _visible[i] ? 1f : 0f;
                if (_delay[i] > 0f) { _delay[i] -= dt; settled = false; continue; }
                if (_size[i].Resting(target))
                {
                    if (_size[i].Value != target) { _size[i].Reset(target); _bones[i].localScale = Vector3.one * target; }
                    continue;
                }
                settled = false;
                // Пружина с лёгким перелётом: предмет «выпрыгивает» на полку.
                _size[i].Tick(target, 420f, 24f, dt);
                if (_size[i].Value < 0f) _size[i].Reset(0f);
                _bones[i].localScale = Vector3.one * _size[i].Value;
            }
            _settled = settled;
        }

        private static List<Shape> ShapesOf(string product)
        {
            List<Shape> shapes;
            if (Cache.TryGetValue(product, out shapes)) return shapes;
            shapes = new List<Shape>();
            ModelAsset source = ModelLibrary.Get("shelf_product_" + product);
            foreach (ModelAsset.Part part in source.Parts) shapes.Add(new Shape { Kind = part.kind, Mesh = Multiply(source.Name, part) });
            Cache[product] = shapes;
            return shapes;
        }

        private static Mesh Multiply(string name, ModelAsset.Part part)
        {
            int n = part.vertices.Length, m = part.triangles.Length;
            var vertices = new Vector3[n * Slots];
            var normals = new Vector3[n * Slots];
            var colors = new Color32[n * Slots];
            var uv = new Vector4[n * Slots];
            var weights = new BoneWeight[n * Slots];
            var triangles = new int[m * Slots];
            for (int s = 0; s < Slots; s++)
            {
                System.Array.Copy(part.vertices, 0, vertices, s * n, n);
                System.Array.Copy(part.normals, 0, normals, s * n, n);
                System.Array.Copy(part.colors, 0, colors, s * n, n);
                System.Array.Copy(part.uv, 0, uv, s * n, n);
                for (int i = 0; i < n; i++) weights[s * n + i] = new BoneWeight { boneIndex0 = s, weight0 = 1f };
                for (int i = 0; i < m; i++) triangles[s * m + i] = part.triangles[i] + s * n;
            }
            var bind = new Matrix4x4[Slots];
            for (int i = 0; i < Slots; i++) bind[i] = Matrix4x4.identity;
            var mesh = new Mesh { name = name + "_x15" };
            if (vertices.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0, false);
            mesh.boneWeights = weights;
            mesh.bindposes = bind;
            mesh.bounds = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(2.4f, 2.6f, 1.4f));
            return mesh;
        }

        public static void ClearCache() { Cache.Clear(); }
    }
}
