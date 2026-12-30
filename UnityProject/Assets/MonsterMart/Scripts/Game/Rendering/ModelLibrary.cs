using System.Collections.Generic;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Загружает модели из Resources/Models и создаёт их экземпляры в сцене.</summary>
    public static class ModelLibrary
    {
        private static readonly Dictionary<string, ModelAsset> Cache = new Dictionary<string, ModelAsset>();

        public static bool Exists(string name) { return Get(name, false) != null; }

        public static ModelAsset Get(string name, bool required = true)
        {
            ModelAsset asset;
            if (Cache.TryGetValue(name, out asset)) return asset;
            var file = Resources.Load<TextAsset>("Models/" + name);
            if (file == null)
            {
                if (required) Debug.LogError("Не найдена модель " + name);
                return null;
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

        public static void Clear() { Cache.Clear(); }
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
