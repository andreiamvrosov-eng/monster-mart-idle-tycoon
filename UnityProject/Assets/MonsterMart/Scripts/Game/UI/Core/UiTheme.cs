using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Цвета и готовые оформления интерфейса.</summary>
    public static class UiTheme
    {
        public static readonly Color32 Background = Hex(0x171027), Violet = Hex(0x8B5CF6), Neon = Hex(0xA855F7), Green = Hex(0x73FF57), Gold = Hex(0xFFD447),
            Blue = Hex(0x38BDF8), Teal = Hex(0x25D9DE), Red = Hex(0xFF4267), White = Hex(0xF8FAFC);
        public static readonly Color32 GreenDark = Hex(0x2FB92A), GoldDark = Hex(0xFF9F1C), RedDark = Hex(0xC91F4A), VioletDark = Hex(0x5B2FC4), BlueDark = Hex(0x1C78D8);
        /// <summary>Второстепенный текст на тёмных панелях.</summary>
        public static readonly Color32 Muted = Hex(0xB9A9E6);
        /// <summary>Тёмная обводка заголовков и цифр.</summary>
        public static readonly Color32 Ink = Hex(0x24104F);
        public static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 Shadow = new Color32(8, 3, 22, 150);

        public static Color32 Hex(int rgb, byte a = 255) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, a); }

        /// <summary>Цвет из строки вида #RRGGBB (данные товаров и рангов).</summary>
        public static Color32 Parse(string hex)
        {
            int v = 0;
            for (int i = 1; i < 7 && i < hex.Length; i++)
            {
                int c = hex[i];
                v = v << 4 | (c <= '9' ? c - '0' : (c & 0xDF) - 'A' + 10);
            }
            return Hex(v);
        }

        /// <summary>Силуэт гостя, которого игрок ещё не встретил: очертания видны, лицо — нет.</summary>
        public static Color32 Silhouette(bool met) { return met ? Clear : Hex(0x7350D6, 246); }

        /// <summary>Большая панель: тёмно-фиолетовое стекло.</summary>
        public static ShapeStyle Panel(float radius = 44f)
        {
            return new ShapeStyle { top = Hex(0x33206B, 250), bottom = Hex(0x1D1140, 250), line = Hex(0x7C55E8, 235), radius = radius, border = 4f, shadow = new Color32(5, 2, 16, 170), shadowBlur = 34f, shadowDrop = 8f, dots = 46f, dotColor = new Color32(160, 120, 255, 16) };
        }

        /// <summary>Карточка внутри панели.</summary>
        public static ShapeStyle Card()
        {
            return new ShapeStyle { top = Hex(0x4A3192, 255), bottom = Hex(0x36216F, 255), line = Hex(0x7E5FE0, 150), radius = 30f, border = 3f, shadow = new Color32(8, 3, 22, 110), shadowBlur = 12f, shadowDrop = 5f };
        }

        public static ShapeStyle CardLocked()
        {
            return new ShapeStyle { top = Hex(0x2A1B55, 235), bottom = Hex(0x221547, 235), line = Hex(0x5B4794, 110), radius = 30f, border = 3f };
        }

        public static ShapeStyle CardGold()
        {
            return new ShapeStyle { top = Hex(0x6B3FC0, 255), bottom = Hex(0x44248C, 255), line = Hex(0xFFD447, 235), radius = 30f, border = 4f, shadow = new Color32(255, 190, 40, 70), shadowBlur = 18f };
        }

        /// <summary>Углубление под иконку.</summary>
        public static ShapeStyle Slot(float radius = 26f)
        {
            return new ShapeStyle { top = Hex(0x1B0F3D, 215), bottom = Hex(0x2C1B5E, 215), line = Hex(0x7657CF, 90), radius = radius, border = 2f };
        }

        /// <summary>«Пилюля» под счётчики валют.</summary>
        public static ShapeStyle Pill()
        {
            return new ShapeStyle { top = Hex(0x37226F, 236), bottom = Hex(0x1C1040, 236), line = Hex(0x8B68EE, 200), radius = 60f, border = 3f, shadow = Shadow, shadowBlur = 14f, shadowDrop = 4f, gloss = new Color32(255, 255, 255, 22) };
        }

        private static ShapeStyle Button(int top, int bottom, int edge, int line)
        {
            return new ShapeStyle { top = Hex(top), bottom = Hex(bottom), edge = Hex(edge), line = Hex(line), radius = 28f, border = 3f, edgeHeight = 11f, shadow = Shadow, shadowBlur = 12f, shadowDrop = 6f, gloss = new Color32(255, 255, 255, 74) };
        }

        public static ShapeStyle ButtonGreen() { return Button(0x7BEB55, 0x35B92F, 0x1C7A25, 0x176420); }
        public static ShapeStyle ButtonViolet() { return Button(0xA47BFF, 0x7440E6, 0x45209C, 0x3A1A86); }
        public static ShapeStyle ButtonGold() { return Button(0xFFE06A, 0xFFAE1F, 0xB86A06, 0x8F5205); }
        public static ShapeStyle ButtonBlue() { return Button(0x62CBFF, 0x2589E8, 0x12509E, 0x0F4487); }
        public static ShapeStyle ButtonRed() { return Button(0xFF7A93, 0xE92E57, 0x931436, 0x7D102D); }

        public static ShapeStyle ButtonGrey()
        {
            ShapeStyle s = Button(0x6C5F92, 0x4C4070, 0x2D2449, 0x281F42);
            s.gloss = new Color32(255, 255, 255, 26);
            return s;
        }

        /// <summary>Круглая кнопка диаметра d.</summary>
        public static ShapeStyle Round(ShapeStyle s, float d)
        {
            s.radius = d * 0.5f;
            s.edgeHeight = Mathf.Min(12f, d * 0.09f);
            return s;
        }

        public static ShapeStyle Radius(ShapeStyle s, float r) { s.radius = r; return s; }

        public static ShapeStyle Flat(Color32 c, float radius)
        {
            return new ShapeStyle { top = c, bottom = c, radius = radius };
        }

        public static ShapeStyle Badge(Color32 c)
        {
            return new ShapeStyle { top = Color32.Lerp(c, White, 0.25f), bottom = c, line = White, radius = 60f, border = 3f, shadow = Shadow, shadowBlur = 8f, shadowDrop = 3f };
        }
    }
}
