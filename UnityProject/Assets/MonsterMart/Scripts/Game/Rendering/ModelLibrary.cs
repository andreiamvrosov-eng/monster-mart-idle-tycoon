using System.Collections.Generic;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Загружает модели из Resources/Models и создаёт их экземпляры в сцене.</summary>
    public static class ModelLibrary
    {
        private static readonly Dictionary<string, ModelAsset> Cache = new Dictionary<string, ModelAsset>();

        private static readonly HashSet<string> Missing = new HashSet<string>();
        /// <summary>С этих знаков в имени модели начинается правило перекраски.</summary>
        public static readonly char[] Marks = { '#', '~', '@' };
        public static bool Exists(string name) { return Get(name, false) != null; }

        /// <summary>
        /// Модель по имени. «имя#120» — та же модель со сдвигом оттенка на 120 градусов, «имя~120» — сдвигается только фиолетовое (форма),
        /// «имя@RRGGBB@RRGGBB» — перекрашенная: первый цвет вместо фиолетового, второй вместо остальных ярких.
        /// </summary>
        public static ModelAsset Get(string name, bool required = true)
        {
            ModelAsset asset;
            if (Cache.TryGetValue(name, out asset)) return asset;
            if (!required && Missing.Contains(name)) return null;
            int mark = name.IndexOfAny(Marks);
            if (mark > 0)
            {
                ModelAsset source = Get(name.Substring(0, mark), required);
                if (source == null) return null;
                asset = Repaint(source, name, name.Substring(mark));
                Cache[name] = asset;
                return asset;
            }
            var file = Resources.Load<TextAsset>("Models/" + name);
            if (file == null)
            {
                Missing.Add(name);
                if (!required) return null;
                // Ошибка в данных не должна останавливать игру: вместо пропавшей модели показывается похожая.
                Debug.LogError("Не найдена модель " + name);
                asset = Get(Substitute(name));
                Cache[name] = asset;
                return asset;
            }
            asset = ModelAsset.Parse(name, file.bytes);
            Cache[name] = asset;
            Resources.UnloadAsset(file);
            return asset;
        }

        public static ModelInstance Spawn(string name, Transform parent)
        {
            ModelAsset asset = Get(name);
            return asset == null ? null : new ModelInstance(asset, parent);
        }

        public static void Clear()
        {
            Cache.Clear();
            Missing.Clear();
        }

        private static string Substitute(string name)
        {
            if (name.StartsWith("shelf_product_") || name.StartsWith("product_")) return "shelf_product_moon_cookies";
            if (name.StartsWith("litter_")) return "coin";
            if (name.StartsWith("decor_")) return "plant";
            if (name.StartsWith("road_")) return "road_garage";
            if (name.StartsWith("scene_") || name == "saucer" || name == "portal" || name == "black_hole" || name.StartsWith("giant_")) return "crystal";
            return Resources.Load<TextAsset>("Models/zombie") != null && name != "zombie" ? "zombie" : "box";
        }

        public static string ProductModel(string id) { return "shelf_product_" + id; }
        public static string DecorModel(string id) { return "decor_" + id; }

        // ---------- перекраска ----------

        private static ModelAsset Repaint(ModelAsset source, string name, string rule)
        {
            float turn = 0f;
            Color main = Color.white, second = Color.white;
            bool replace = rule[0] == '@', uniform = rule[0] == '~';
            if (replace)
            {
                string[] parts = rule.Split(new[] { '@' }, System.StringSplitOptions.RemoveEmptyEntries);
                main = UiTheme.Parse("#" + parts[0]);
                second = UiTheme.Parse("#" + (parts.Length > 1 ? parts[1] : parts[0]));
            }
            else turn = int.Parse(rule.Substring(1)) / 360f;

            var known = new Dictionary<int, Color32>();
            return source.Recolored(name, c =>
            {
                int key = c.r << 16 | c.g << 8 | c.b;
                Color32 result;
                if (!known.TryGetValue(key, out result))
                {
                    result = replace ? Replace(c, main, second) : Shift(c, turn, uniform);
                    known[key] = result;
                }
                result.a = c.a;
                return result;
            });
        }

        private static Color32 Shift(Color32 c, float turn, bool uniform)
        {
            float h, s, v;
            Color.RGBToHSV(c, out h, out s, out v);
            if (s < 0.16f || uniform && (h < 0.66f || h > 0.80f)) return c;
            return Color.HSVToRGB(Mathf.Repeat(h + turn, 1f), s, v);
        }

        /// <summary>Фиолетовое становится первым цветом, прочее яркое — вторым; светлота и насыщенность сохраняют рисунок.</summary>
        private static Color32 Replace(Color32 c, Color main, Color second)
        {
            float h, s, v;
            Color.RGBToHSV(c, out h, out s, out v);
            if (s < 0.22f || v < 0.12f) return c;
            bool violet = h > 0.66f && h < 0.84f;
            Color to = violet ? main : second;
            // Тени и блики исходной раскраски переносятся на любой цвет, в том числе на белый и на чёрный.
            float shade = Mathf.Clamp(v / 0.96f, 0.42f, 1.04f), shine = violet ? Mathf.Clamp01(1f - s / 0.62f) * 0.5f : 0f;
            var r = new Color(Mathf.Clamp01(to.r * shade), Mathf.Clamp01(to.g * shade), Mathf.Clamp01(to.b * shade));
            return Color.Lerp(r, Color.white, shine);
        }
    }
    /// <summary>Экземпляр модели: корень, кости и видимые части.</summary>
    public sealed class ModelInstance
    {
        public readonly ModelAsset Asset;
        public readonly GameObject Root;
        public readonly Transform Transform;
        public readonly Transform[] Bones;
        public readonly Renderer[] Renderers;
        private readonly Vector3[] _rest;
        private readonly MaterialPropertyBlock[] _blocks;

        public ModelInstance(ModelAsset asset, Transform parent)
        {
            Asset = asset;
            Root = new GameObject(asset.Name);
            Transform = Root.transform;
            Transform.SetParent(parent, false);
            Bones = new Transform[asset.Bones.Length];
            _rest = new Vector3[asset.Bones.Length];
            bool skinned = Bones.Length > 1;
            for (int i = 0; i < Bones.Length; i++)
            {
                if (!skinned) { Bones[i] = Transform; break; }
                ModelAsset.Bone bone = asset.Bones[i];
                Transform t = new GameObject(bone.name).transform;
                t.SetParent(bone.parent < 0 ? Transform : Bones[bone.parent], false);
                _rest[i] = bone.parent < 0 ? bone.position : bone.position - asset.Bones[bone.parent].position;
                t.localPosition = _rest[i];
                Bones[i] = t;
            }
            Renderers = new Renderer[asset.Parts.Length];
            _blocks = new MaterialPropertyBlock[asset.Parts.Length];
            for (int i = 0; i < Renderers.Length; i++)
            {
                ModelAsset.Part part = asset.Parts[i];
                var go = new GameObject(part.kind.ToString());
                go.transform.SetParent(Transform, false);
                Renderer renderer;
                if (skinned)
                {
                    var skin = go.AddComponent<SkinnedMeshRenderer>();
                    skin.sharedMesh = part.GetMesh(asset);
                    skin.bones = Bones;
                    skin.rootBone = Bones[0];
                    Bounds b = asset.Bounds;
                    b.center -= asset.Bones[0].position;
                    b.Expand(0.6f);
                    skin.localBounds = b;
                    skin.quality = SkinQuality.Bone1;
                    skin.updateWhenOffscreen = false;
                    renderer = skin;
                }
                else
                {
                    go.AddComponent<MeshFilter>().sharedMesh = part.GetMesh(asset);
                    renderer = go.AddComponent<MeshRenderer>();
                }
                renderer.sharedMaterial = Materials.Of(part.kind);
                Setup(renderer);
                Renderers[i] = renderer;
            }
        }

        public static void Setup(Renderer renderer)
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        public Transform Bone(string name)
        {
            int i = Asset.BoneIndex(name);
            return i < 0 ? null : Bones[i];
        }

        public Vector3 RestPosition(string name)
        {
            int i = Asset.BoneIndex(name);
            return i < 0 ? Vector3.zero : _rest[i];
        }

        public Vector3 Socket(string name)
        {
            foreach (ModelAsset.Socket s in Asset.Sockets)
                if (s.name == name) return Bones[s.bone].TransformPoint(s.position - Asset.Bones[s.bone].position);
            return Transform.position;
        }

        public Renderer RendererOf(MeshKind kind)
        {
            for (int i = 0; i < Renderers.Length; i++)
                if (Asset.Parts[i].kind == kind) return Renderers[i];
            return null;
        }

        private MaterialPropertyBlock Block(int i)
        {
            return _blocks[i] ?? (_blocks[i] = new MaterialPropertyBlock());
        }

        public void SetColor(int property, Color value)
        {
            for (int i = 0; i < Renderers.Length; i++) SetColor(i, property, value);
        }

        public void SetColor(MeshKind kind, int property, Color value)
        {
            for (int i = 0; i < Renderers.Length; i++)
                if (Asset.Parts[i].kind == kind) SetColor(i, property, value);
        }

        private void SetColor(int i, int property, Color value)
        {
            MaterialPropertyBlock block = Block(i);
            block.SetColor(property, value);
            Renderers[i].SetPropertyBlock(block);
        }

        public void SetFloat(MeshKind kind, int property, float value)
        {
            for (int i = 0; i < Renderers.Length; i++)
            {
                if (Asset.Parts[i].kind != kind) continue;
                MaterialPropertyBlock block = Block(i);
                block.SetFloat(property, value);
                Renderers[i].SetPropertyBlock(block);
            }
        }

        public void SetVector(MeshKind kind, int property, Vector4 value)
        {
            for (int i = 0; i < Renderers.Length; i++)
            {
                if (Asset.Parts[i].kind != kind) continue;
                MaterialPropertyBlock block = Block(i);
                block.SetVector(property, value);
                Renderers[i].SetPropertyBlock(block);
            }
        }
    }
}
