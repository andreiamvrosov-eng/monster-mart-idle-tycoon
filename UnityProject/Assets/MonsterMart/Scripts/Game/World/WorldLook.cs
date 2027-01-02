using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Свет и цвет воздуха одного мира.</summary>
    public struct WorldPalette
    {
        public Color Sky, Ground, Key, Rim, Back;

        public static WorldPalette Lerp(WorldPalette a, WorldPalette b, float k)
        {
            return new WorldPalette
            {
                Sky = Color.Lerp(a.Sky, b.Sky, k), Ground = Color.Lerp(a.Ground, b.Ground, k), Key = Color.Lerp(a.Key, b.Key, k),
                Rim = Color.Lerp(a.Rim, b.Rim, k), Back = Color.Lerp(a.Back, b.Back, k)
            };
        }
    }

    /// <summary>Двор вокруг магазина: земля, дорожки перед входом и полоса за стенами.</summary>
    public struct YardStyle
    {
        public string Pattern;
        public Color Ground, A, B, Grout, Lawn;
        public float Gloss, Glow;
    }

    /// <summary>Как выглядит каждый из десяти миров снаружи магазина.</summary>
    public static class WorldLook
    {
        public static WorldPalette Of(int world)
        {
            switch (world)
            {
                case 2: return P(0.58f, 0.64f, 0.98f, 0.30f, 0.27f, 0.56f, 0.54f, 0.54f, 0.66f, 0.35f, 0.55f, 1.00f, "#0E1230");
                case 3: return P(0.60f, 0.80f, 0.74f, 0.27f, 0.38f, 0.35f, 0.66f, 0.64f, 0.46f, 0.35f, 0.85f, 0.55f, "#0E211B");
                case 4: return P(0.74f, 0.62f, 0.60f, 0.43f, 0.29f, 0.25f, 0.68f, 0.52f, 0.38f, 0.95f, 0.60f, 0.30f, "#1D1410");
                case 5: return P(0.72f, 0.84f, 1.03f, 0.42f, 0.50f, 0.68f, 0.62f, 0.62f, 0.64f, 0.50f, 0.80f, 1.00f, "#16294A");
                case 6: return P(0.76f, 0.54f, 0.58f, 0.50f, 0.25f, 0.23f, 0.72f, 0.50f, 0.36f, 1.00f, 0.45f, 0.25f, "#240C10");
                case 7: return P(0.52f, 0.80f, 0.94f, 0.22f, 0.40f, 0.52f, 0.52f, 0.66f, 0.64f, 0.25f, 0.85f, 0.95f, "#06263A");
                case 8: return P(0.64f, 0.68f, 0.92f, 0.29f, 0.31f, 0.52f, 0.68f, 0.66f, 0.68f, 0.55f, 0.60f, 1.00f, "#0A0C1C");
                case 9: return P(0.82f, 0.62f, 0.96f, 0.45f, 0.27f, 0.58f, 0.66f, 0.56f, 0.64f, 1.00f, 0.45f, 0.85f, "#220E33");
                case 10: return P(0.74f, 0.62f, 1.02f, 0.39f, 0.25f, 0.62f, 0.68f, 0.58f, 0.68f, 0.75f, 0.45f, 1.00f, "#120722");
                default: return P(0.54f, 0.56f, 0.90f, 0.30f, 0.25f, 0.52f, 0.58f, 0.52f, 0.52f, 0.50f, 0.45f, 1.00f, "#171027");
            }
        }

        private static WorldPalette P(float sr, float sg, float sb, float gr, float gg, float gb, float kr, float kg, float kb, float rr, float rg, float rb, string back)
        {
            return new WorldPalette { Sky = new Color(sr, sg, sb), Ground = new Color(gr, gg, gb), Key = new Color(kr, kg, kb), Rim = new Color(rr, rg, rb), Back = UiTheme.Parse(back) };
        }

        /// <summary>Сила ламп магазина: на светлом полу льда и кристаллов полная яркость слепит.</summary>
        public static float LampsOf(int world)
        {
            return world == 5 ? 0.45f : world == 7 || world == 9 ? 0.75f : 1f;
        }

        public static YardStyle YardOf(int world)
        {
            switch (world)
            {
                case 2: return Y("tiles", "#1B2148", "#3F4A8C", "#394380", "#38BDF8", "#26306B", 0.45f, 0.10f);
                case 3: return Y("stones", "#24543A", "#8E9A78", "#7D8A69", "#24543A", "#2F6B45", 0.10f, 0f);
                case 4: return Y("stones", "#3A2820", "#7A5F4E", "#6B5243", "#3A2820", "#45301F", 0.12f, 0f);
                case 5: return Y("tiles", "#86A9D6", "#B6D4F0", "#A6C8E8", "#D9ECFB", "#DCEBFA", 0.70f, 0f);
                case 6: return Y("tiles", "#2A1216", "#4F3840", "#47313A", "#FF7A2E", "#3A1B1E", 0.25f, 0.42f);
                case 7: return Y("stones", "#8A8462", "#7FB4BC", "#6FA5B0", "#8A8462", "#9A926C", 0.35f, 0f);
                case 8: return Y("plates", "#0C0F22", "#646B90", "#5A6184", "#5CC8FF", "#2A2F4C", 0.65f, 0.30f);
                case 9: return Y("tiles", "#2C1444", "#8656AC", "#7A4AA0", "#FF8AE0", "#43206A", 0.75f, 0.22f);
                case 10: return Y("plates", "#160A2C", "#432A78", "#3B246C", "#FFD447", "#24123F", 0.80f, 0.28f);
                default: return Y("tiles", "#2A1F45", "#5C4C86", "#544580", "#2A1F45", "#2C3563", 0.25f, 0f);
            }
        }

        private static YardStyle Y(string pattern, string ground, string a, string b, string grout, string lawn, float gloss, float glow)
        {
            return new YardStyle
            {
                Pattern = pattern, Ground = UiTheme.Parse(ground), A = UiTheme.Parse(a), B = UiTheme.Parse(b), Grout = UiTheme.Parse(grout), Lawn = UiTheme.Parse(lawn),
                Gloss = gloss, Glow = glow
            };
        }

        /// <summary>Крупные и мелкие предметы пейзажа: из них складываются окрестности.</summary>
        public static string[] BigOf(string world)
        {
            return new[] { "scene_" + world + "_a", "scene_" + world + "_b", "scene_" + world + "_c", "scene_" + world + "_d" };
        }

        public static string[] SmallOf(string world) { return new[] { "scene_" + world + "_s", "scene_" + world + "_t" }; }
    }
}
