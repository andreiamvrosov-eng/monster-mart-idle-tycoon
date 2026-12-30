using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Общий материал интерфейса, атлас иконок и шрифт.</summary>
    public static class UiAssets
    {
        private static Material _material;
        private static Texture2D _icons;
        private static Dictionary<string, Rect> _iconRects;
        private static SdfFont _font;

        public static SdfFont Font { get { return _font ?? (_font = SdfFont.Load("Fonts/nunito")); } }

        public static Texture2D Icons
        {
            get
            {
                if (_icons == null) LoadIcons();
                return _icons;
            }
        }

        public static Material Material
        {
            get
            {
                if (_material != null) return _material;
                _material = Materials.Create("Shaders/MMUI");
                _material.SetTexture("_FontTex", Font.Texture);
                _material.SetTexture("_IconTex", Icons);
                _material.SetVector("_FontInfo", new Vector4(Font.Texture.width, Font.Texture.height, Font.Spread * 2f, 0f));
                return _material;
            }
        }

        /// <summary>Координаты иконки в атласе (0..1).</summary>
        public static bool TryGetIcon(string name, out Rect uv)
        {
            if (_iconRects == null) LoadIcons();
            return _iconRects.TryGetValue(name, out uv);
        }

        private static void LoadIcons()
        {
            _icons = Resources.Load<Texture2D>("Textures/UI/icons");
            _icons.wrapMode = TextureWrapMode.Clamp;
            _iconRects = new Dictionary<string, Rect>();
            var table = Resources.Load<TextAsset>("Textures/UI/icons");
            float w = _icons.width, h = _icons.height;
            foreach (string line in table.text.Split('\n'))
            {
                string[] p = line.Trim().Split(' ');
                if (p.Length < 5) continue;
                _iconRects[p[0]] = new Rect(Number(p[1]) / w, Number(p[2]) / h, Number(p[3]) / w, Number(p[4]) / h);
            }
        }

        private static float Number(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
    }

    /// <summary>Шрифт в виде поля расстояний: два начертания в одном атласе (Tools/Art/font.py).</summary>
    public sealed class SdfFont
    {
        public struct Glyph
        {
            public Rect uv;
            /// <summary>Левый верхний угол и размер прямоугольника буквы в долях кегля.</summary>
            public float x, y, w, h;
            public float advance;
        }

        public sealed class Face
        {
            public float ascent, descent, capHeight, xHeight;
            internal readonly short[] index = new short[0x2300];
            internal Glyph[] glyphs;
            internal readonly Dictionary<int, float> kerning = new Dictionary<int, float>();

            public bool Has(char c) { return c < index.Length && index[c] > 0; }

            public Glyph Get(char c)
            {
                int i = c < index.Length ? index[c] : (short)0;
                if (i == 0) i = index['?'];
                return glyphs[i];
            }

            public float Kerning(char a, char b)
            {
                float k;
                return kerning.TryGetValue(a << 16 | b, out k) ? k : 0f;
            }
        }

        public Texture2D Texture { get; private set; }
        public float Em { get; private set; }
        public float Spread { get; private set; }
        public Face[] Faces { get; private set; }

        public static SdfFont Load(string path)
        {
            var font = new SdfFont { Texture = Resources.Load<Texture2D>(path) };
            font.Texture.wrapMode = TextureWrapMode.Clamp;
            byte[] d = Resources.Load<TextAsset>(path).bytes;
            int at = 4;
            float w = BitConverter.ToUInt16(d, at), h = BitConverter.ToUInt16(d, at + 2);
            font.Em = BitConverter.ToSingle(d, at + 4);
            font.Spread = BitConverter.ToSingle(d, at + 8);
            font.Faces = new Face[d[at + 12]];
            at += 13;
            for (int f = 0; f < font.Faces.Length; f++)
            {
                var face = new Face
                {
                    ascent = BitConverter.ToSingle(d, at), descent = BitConverter.ToSingle(d, at + 4),
                    capHeight = BitConverter.ToSingle(d, at + 8), xHeight = BitConverter.ToSingle(d, at + 12)
                };
                int count = BitConverter.ToUInt16(d, at + 16);
                at += 18;
                face.glyphs = new Glyph[count + 1];
                for (int i = 1; i <= count; i++, at += 24)
                {
                    uint code = BitConverter.ToUInt32(d, at);
                    float x = BitConverter.ToUInt16(d, at + 4), y = BitConverter.ToUInt16(d, at + 6), gw = BitConverter.ToUInt16(d, at + 8), gh = BitConverter.ToUInt16(d, at + 10);
                    face.glyphs[i] = new Glyph
                    {
                        uv = new Rect(x / w, y / h, gw / w, gh / h), w = gw / font.Em, h = gh / font.Em,
                        x = BitConverter.ToSingle(d, at + 12), y = BitConverter.ToSingle(d, at + 16), advance = BitConverter.ToSingle(d, at + 20)
                    };
                    if (code < face.index.Length) face.index[code] = (short)i;
                }
                int pairs = BitConverter.ToInt32(d, at);
                at += 4;
                for (int i = 0; i < pairs; i++, at += 6)
                    face.kerning[BitConverter.ToUInt16(d, at) << 16 | BitConverter.ToUInt16(d, at + 2)] = BitConverter.ToInt16(d, at + 4) / 1000f;
                font.Faces[f] = face;
            }
            return font;
        }
    }
}
