using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Перевод координат магазина в мир Unity.</summary>
    public static class WorldMath
    {
        public static Vector3 At(Vec2 p, float y = 0f) { return new Vector3(p.x, y, p.z); }

        public static Quaternion Facing(Vec2 dir) { return Quaternion.Euler(0f, YawOf(dir), 0f); }

        public static float YawOf(Vec2 dir) { return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; }

        /// <summary>Расстояние вдоль луча до коробки (центр и половина размера) или -1.</summary>
        public static float Hit(Ray ray, Vector3 centre, Vector3 half)
        {
            float near = 0f, far = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                float o = ray.origin[i] - centre[i], d = ray.direction[i], h = half[i];
                if (Mathf.Abs(d) < 1e-6f)
                {
                    if (Mathf.Abs(o) > h) return -1f;
                    continue;
                }
                float a = (-h - o) / d, b = (h - o) / d;
                if (a > b) { float t = a; a = b; b = t; }
                near = Mathf.Max(near, a);
                far = Mathf.Min(far, b);
                if (near > far) return -1f;
            }
            return near;
        }
    }

    /// <summary>
    /// Предмет обстановки с запечённой тенью на полу. Замена на новую ступень сопровождается
    /// «пружинкой», пылью и звёздами.
    /// </summary>
    public sealed class Prop
    {
        private static readonly Dictionary<string, Material> ShadowMaterials = new Dictionary<string, Material>();
        private static readonly List<GameObject> Shadows = new List<GameObject>();
        private static bool _shadowsOn = true;
        private static readonly Color ShadowTint = new Color(0.085f, 0.035f, 0.19f, 0.72f);

        public readonly Transform Holder;
        public ModelInstance Model { get; private set; }
        public string Name { get; private set; }
        private GameObject _shadow;
        private bool _withShadow;
        private int _yaw;
        public Prop(string holderName, Transform parent, Vector3 position, int yaw)
        {
            Holder = new GameObject(holderName).transform;
            Holder.SetParent(parent, false);
            _yaw = -1;
            Place(position, yaw);
        }

        /// <summary>Переставить предмет. При повороте берётся другая запечённая тень.</summary>
        public void Place(Vector3 position, int yaw)
        {
            Holder.localPosition = position;
            yaw = ((yaw % 360) + 360) % 360;
            if (yaw == _yaw) return;
            _yaw = yaw;
            Holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (Model == null || !_withShadow) return;
            if (_shadow != null) Object.Destroy(_shadow);
            _shadow = CreateShadow(Name);
        }
        /// <summary>Показать модель; null — убрать.</summary>
        public void Show(string model, bool withShadow = true)
        {
            if (Name == model) return;
            Name = model;
            if (Model != null) Object.Destroy(Model.Root);
            if (_shadow != null) Object.Destroy(_shadow);
            Model = null;
            _shadow = null;
            _withShadow = withShadow;
            if (model == null) return;
            Model = ModelLibrary.Spawn(model, Holder);
            if (withShadow) _shadow = CreateShadow(model);
        }

        public void Swap(string model, float radius, bool withShadow = true)
        {
            if (Name == model) return;
            Show(model, withShadow);
            FxSystem.Rebuild(Holder.position, radius);
            Transform t = Model.Transform;
            Tween.Run(t, 1, 0.55f, Ease.OutBack, k => t.localScale = new Vector3(0.8f + 0.2f * k, Mathf.LerpUnclamped(0.35f, 1f, k), 0.8f + 0.2f * k));
        }

        private GameObject CreateShadow(string model)
        {
            // У перекрашенной модели та же форма, значит, и тень та же.
            int mark = model.IndexOfAny(ModelLibrary.Marks);
            string name = "shadow_" + (mark > 0 ? model.Substring(0, mark) : model) + (_yaw != 0 ? "_" + _yaw : "");
            Material material;
            if (!ShadowMaterials.TryGetValue(name, out material))
            {
                var texture = Resources.Load<Texture2D>("Textures/World/" + name);
                if (texture != null)
                {
                    texture.wrapMode = TextureWrapMode.Clamp;
                    material = Materials.Create("Shaders/MMDecal");
                    material.SetTexture(Materials.MainTex, texture);
                    material.SetColor(Materials.Tint, ShadowTint);
                }
                ShadowMaterials[name] = material;
            }
            if (material == null) return null;
            Vector3 a = Local(Model, "sh0"), b = Local(Model, "sh1");
            var go = new GameObject("Shadow");
            go.transform.SetParent(Holder, false);
            var mesh = new Mesh { name = name };
            const float Y = 0.006f;
            mesh.SetVertices(new[] { new Vector3(a.x, Y, a.z), new Vector3(a.x, Y, b.z), new Vector3(b.x, Y, b.z), new Vector3(b.x, Y, a.z) });
            var white = new Color32(255, 255, 255, 255);
            mesh.SetColors(new[] { white, white, white, white });
            mesh.SetUVs(0, new[] { new Vector4(0f, 0f), new Vector4(0f, 1f), new Vector4(1f, 1f), new Vector4(1f, 0f) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0, true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            ModelInstance.Setup(r);
            go.SetActive(_shadowsOn);
            Shadows.Add(go);
            return go;
        }

        private static Vector3 Local(ModelInstance model, string socket)
        {
            foreach (ModelAsset.Socket s in model.Asset.Sockets) if (s.name == socket) return s.position;
            return Vector3.zero;
        }

        /// <summary>Включить или выключить тени обстановки (настройка графики).</summary>
        public static void SetShadows(bool on)
        {
            _shadowsOn = on;
            for (int i = Shadows.Count - 1; i >= 0; i--)
            {
                if (Shadows[i] == null) Shadows.RemoveAt(i);
                else Shadows[i].SetActive(on);
            }
        }

        public static void ClearCache()
        {
            ShadowMaterials.Clear();
            Shadows.Clear();
        }
    }
}
