using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Общие материалы и имена свойств шейдеров.</summary>
    public static class Materials
    {
        public static readonly int Tint = Shader.PropertyToID("_Tint");
        public static readonly int Add = Shader.PropertyToID("_Add");
        public static readonly int Emission = Shader.PropertyToID("_Emission");
        public static readonly int Cell = Shader.PropertyToID("_Cell");
        public static readonly int Back = Shader.PropertyToID("_Back");
        public static readonly int Pixels = Shader.PropertyToID("_Pixels");
        public static readonly int MainTex = Shader.PropertyToID("_MainTex");

        private static Material _lit, _glow, _screen, _decal;

        public static Material Lit { get { return _lit != null ? _lit : _lit = Create("Shaders/MMLit"); } }
        public static Material Glow { get { return _glow != null ? _glow : _glow = Create("Shaders/MMGlow"); } }
        public static Material Decal { get { return _decal != null ? _decal : _decal = Create("Shaders/MMDecal"); } }

        public static Material Screen
        {
            get
            {
                if (_screen != null) return _screen;
                _screen = Create("Shaders/MMScreen");
                var atlas = Resources.Load<Texture2D>("Textures/World/faces");
                if (atlas != null) _screen.SetTexture(MainTex, atlas);
                return _screen;
            }
        }

        public static Material Of(MeshKind kind)
        {
            return kind == MeshKind.Glow ? Glow : kind == MeshKind.Screen ? Screen : Lit;
        }

        public static Material Create(string shaderPath)
        {
            var shader = Resources.Load<Shader>(shaderPath);
            if (shader == null)
            {
                Debug.LogError("Не найден шейдер " + shaderPath);
                return null;
            }
            return new Material(shader) { name = shaderPath.Substring(shaderPath.LastIndexOf('/') + 1), hideFlags = HideFlags.DontSave };
        }

        /// <summary>Копия освещённого материала с собственной текстурой (пол, стены, дорога).</summary>
        public static Material Textured(string texturePath)
        {
            Material material = Create("Shaders/MMLit");
            var texture = Resources.Load<Texture2D>(texturePath);
            if (texture == null) Debug.LogError("Не найдена текстура " + texturePath);
            else material.SetTexture(MainTex, texture);
            return material;
        }
    }
}
