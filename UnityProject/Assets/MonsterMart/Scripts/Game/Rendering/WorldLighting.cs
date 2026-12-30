using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Свет мира. Мир освещается собственными шейдерами, поэтому источники передаются
    /// глобальными параметрами: это быстрее стандартных источников Unity на слабых телефонах.
    /// </summary>
    public sealed class WorldLighting
    {
        public const int MaxLights = 6;

        private static readonly int LightPos = Shader.PropertyToID("_MMLightPos");
        private static readonly int LightCol = Shader.PropertyToID("_MMLightCol");
        private static readonly int KeyDir = Shader.PropertyToID("_MMKeyDir");
        private static readonly int KeyCol = Shader.PropertyToID("_MMKeyCol");
        private static readonly int Sky = Shader.PropertyToID("_MMSky");
        private static readonly int Ground = Shader.PropertyToID("_MMGround");
        private static readonly int ViewDir = Shader.PropertyToID("_MMViewDir");
        private static readonly int Rim = Shader.PropertyToID("_MMRim");
        private static readonly int FogCol = Shader.PropertyToID("_MMFogCol");
        private static readonly int FogArea = Shader.PropertyToID("_MMFogArea");

        /// <summary>Цвет воздуха: им заливается фон и в него уходит даль.</summary>
        public Color background = new Color32(0x17, 0x10, 0x27, 255);
        private readonly Vector4[] _positions = new Vector4[MaxLights];
        private readonly Vector4[] _colors = new Vector4[MaxLights];

        public Color sky = new Color(0.66f, 0.62f, 0.86f);
        public Color ground = new Color(0.36f, 0.28f, 0.52f);
        public Color key = new Color(0.62f, 0.55f, 0.50f);
        public Color rim = new Color(0.55f, 0.42f, 0.95f);
        /// <summary>Направление на основной свет. То же значение используют запечённые тени (Tools/Art/mm/bake.py).</summary>
        public Vector3 keyDirection = new Vector3(-0.60f, 0.85f, -0.08f);
        public Vector2 fogCentre = new Vector2(3.5f, 3.5f);
        public float fogStart = 9f, fogEnd = 19f;
        /// <summary>Общая яркость: 0 — свет выключен (вступление), 1 — обычная.</summary>
        public float exposure = 1f;
        /// <summary>Общий оттенок света: в TURBO магазин заливает золотом.</summary>
        public Color tint = Color.white;

        public void SetLight(int index, Vector3 position, float radius, Color color, float intensity)
        {
            if (index < 0 || index >= MaxLights) return;
            _positions[index] = new Vector4(position.x, position.y, position.z, 1f / Mathf.Max(0.01f, radius * radius));
            _colors[index] = new Vector4(color.r * intensity, color.g * intensity, color.b * intensity, 0f);
        }

        public void Apply(Vector3 cameraForward)
        {
            Shader.SetGlobalVectorArray(LightPos, _positions);
            Shader.SetGlobalVectorArray(LightCol, _colors);
            Shader.SetGlobalVector(KeyDir, keyDirection.normalized);
            Color level = tint * exposure;
            Shader.SetGlobalVector(KeyCol, (Vector4)(key * level));
            Shader.SetGlobalVector(Sky, (Vector4)(sky * level));
            Shader.SetGlobalVector(Ground, (Vector4)(ground * level));
            Shader.SetGlobalVector(ViewDir, -cameraForward.normalized);
            Shader.SetGlobalVector(Rim, (Vector4)(rim * exposure));
            Shader.SetGlobalVector(FogCol, (Vector4)background);
            Shader.SetGlobalVector(FogArea, new Vector4(fogCentre.x, fogCentre.y, fogStart, 1f / Mathf.Max(0.01f, fogEnd - fogStart)));
        }
    }
}
