using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Отделка магазина: рисунок и цвета пола и стен, отделка, неон. Стандартный вид зависит от уровня магазина
    /// и мира, а выбранные игроком пол и стены накладываются сверху.
    /// </summary>
    public sealed class RoomStyle
    {
        public string Floor = "checker", Wall = "panels";
        public Color FloorA, FloorB, Grout, WallA, WallB, Low, Trim, Cap, Accent, Accent2, Slab, Glass;
        public float FloorGloss = 0.6f, GroutGlow, CapGlow, Neon, SlabGlow, WallGloss = 0.3f, TileSize = 0.7f;
        public bool Columns, Windows = true, Posters = true, Flags, RoundWindows, Rainbow;

        private static Color C(string hex) { return UiTheme.Parse(hex); }

        public static RoomStyle Of(GameSimulation game)
        {
            int world = game.Worlds.Current;
            RoomStyle s = world > 1 ? OfWorld(world, game.Building.ShopLevel) : OfLevel(game.Building.ShopLevel);
            if (!game.Cosmetics.IsStandard(CosmeticKind.Floor)) s.UseFloor(game.Cosmetics.Selected(CosmeticKind.Floor));
            if (!game.Cosmetics.IsStandard(CosmeticKind.Wall)) s.UseWall(game.Cosmetics.Selected(CosmeticKind.Wall));
            s.FloorA = Soft(s.FloorA);
            s.FloorB = Soft(s.FloorB);
            return s;
        }

        /// <summary>Светлый пол под яркими лампами не должен превращаться в белое пятно: персонажи на нём теряются.</summary>
        private static Color Soft(Color c)
        {
            const float Limit = 0.60f;
            float light = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            if (light <= Limit) return c;
            float k = (Limit + (light - Limit) * 0.22f) / light;
            return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }
        /// <summary>По этой строке видно, что комнату пора перестроить.</summary>
        public static string KeyOf(GameSimulation game)
        {
            int level = game.Building.ShopLevel;
            return (level < 5 ? level : ShopLayout.StageOf(level) * 100 + LookOf(level)) + "/" + game.Worlds.Current + "/"
                + game.Cosmetics.Selected(CosmeticKind.Floor).id + "/" + game.Cosmetics.Selected(CosmeticKind.Wall).id;
        }

        /// <summary>Первые четыре уровня в обычном оформлении рисуются готовыми моделями комнат.</summary>
        public static bool IsBaked(GameSimulation game)
        {
            return game.Building.ShopLevel < 5 && game.Worlds.Current == 1 && game.Cosmetics.IsStandard(CosmeticKind.Floor) && game.Cosmetics.IsStandard(CosmeticKind.Wall);
        }

        private static readonly int[] LookSteps = { 3, 4, 5, 10, 15, 20, 25, 35, 45, 50, 60, 75, 90, 100 };

        private static int LookOf(int level)
        {
            int look = 0;
            for (int i = 0; i < LookSteps.Length; i++) if (level >= LookSteps[i]) look = i + 1;
            return look;
        }

        private RoomStyle SetFloor(string pattern, string a, string b, string grout, float gloss, float glow = 0f)
        {
            Floor = pattern;
            FloorA = C(a);
            FloorB = C(b);
            Grout = C(grout);
            FloorGloss = gloss;
            GroutGlow = glow;
            return this;
        }

        private RoomStyle SetWall(string pattern, string a, string b, string low, string trim, string cap)
        {
            Wall = pattern;
            WallA = C(a);
            WallB = C(b);
            Low = C(low);
            Trim = C(trim);
            Cap = C(cap);
            return this;
        }

        private RoomStyle SetAccent(string a, string b, float neon, string slab, string glass)
        {
            Accent = C(a);
            Accent2 = C(b);
            Neon = neon;
            Slab = C(slab);
            Glass = C(glass);
            return this;
        }

        /// <summary>Родной магазин: каждая ступень — новый облик, от гаража до торговой империи.</summary>
        private static RoomStyle OfLevel(int level)
        {
            var s = new RoomStyle();
            switch (LookOf(level))
            {
                case 0:
                    return s.SetFloor("checker", "#A797CC", "#9484BD", "#6A5A96", 0.3f)
                        .SetWall("brick", "#CDBDF4", "#BCA9EC", "#8468D8", "#6D45E0", "#F1ECFD").SetAccent("#FFD447", "#FF7AB6", 0f, "#5B45A0", "#6E7BFF");
                case 1:
                    s.Flags = true;
                    return s.SetFloor("checker", "#7D5EDB", "#D6C8F0", "#5B45A0", 0.62f)
                        .SetWall("stripes", "#CDB8FA", "#E3D6FF", "#7C58E6", "#F8FAFC", "#F8FAFC").SetAccent("#FFD447", "#FF7AB6", 0f, "#5B45A0", "#6E7BFF");
                case 2:
                    return s.SetFloor("diamonds", "#B7A6E2", "#A491D8", "#7A63C0", 0.75f)
                        .SetWall("arches", "#5236A6", "#7F63E0", "#4527A0", "#8B5CF6", "#C4B5FD").SetAccent("#25D9DE", "#A855F7", 0.55f, "#4A3690", "#7FE7F2");
                case 3:
                    s.CapGlow = 0.9f;
                    s.SlabGlow = 1.2f;
                    return s.SetFloor("checker", "#43308A", "#4C379A", "#22D3EE", 0.95f, 0.85f)
                        .SetWall("panels", "#2C1B5A", "#3D2880", "#35226F", "#5B3FB8", "#A855F7").SetAccent("#25D9DE", "#A855F7", 1.35f, "#1E1338", "#7FE7F2");
                case 4:
                    s.Flags = true;
                    return s.SetFloor("checker", "#F4F0FF", "#BFE9E0", "#9BB8C9", 0.7f)
                        .SetWall("stripes", "#E9FBF6", "#C9F2E9", "#2BB8A8", "#F8FAFC", "#F8FAFC").SetAccent("#FF7AB6", "#FFD447", 0f, "#1E8C80", "#BDE9FF");
                case 5:
                    return s.SetFloor("planks", "#D39A63", "#B67C48", "#7A4D2A", 0.45f)
                        .SetWall("brick", "#FFE6C4", "#F9D7AC", "#B4533C", "#7A3324", "#FFF3DC").SetAccent("#FFB020", "#73FF57", 0f, "#7A3324", "#FFE3A3");
                case 6:
                    s.TileSize = 1f;
                    return s.SetFloor("tiles", "#F6F7FF", "#E3E8FF", "#A9B2DD", 0.85f)
                        .SetWall("panels", "#E9E3FE", "#DCD2FE", "#7C4DF0", "#FFFFFF", "#FFFFFF").SetAccent("#25D9DE", "#8B5CF6", 0.9f, "#5B3FB8", "#BDE9FF");
                case 7:
                    s.Columns = true;
                    return s.SetFloor("diamonds", "#EADFFD", "#D3C2F8", "#9C86D6", 0.85f)
                        .SetWall("arches", "#6D3FD6", "#9B78F2", "#4C1D95", "#F6C343", "#FFE59A").SetAccent("#FFD447", "#F0ABFC", 0.7f, "#4C1D95", "#FFE3A3");
                case 8:
                    s.Columns = true;
                    s.TileSize = 1f;
                    return s.SetFloor("diamonds", "#FBF4E6", "#EFE0C6", "#CDB58B", 0.92f)
                        .SetWall("panels", "#FFF6E6", "#F6E6CB", "#8B5CF6", "#E9B949", "#F6C343").SetAccent("#F6C343", "#A855F7", 0.5f, "#8A6A2A", "#CFEFFF");
                case 9:
                    s.TileSize = 1f;
                    return s.SetFloor("checker", "#F8FAFC", "#6D5BE8", "#4338CA", 0.85f)
                        .SetWall("stripes", "#4F46E5", "#5B53EE", "#312E81", "#73FF57", "#C7FFB8").SetAccent("#73FF57", "#FFD447", 1f, "#312E81", "#D9F99D");
                case 10:
                    s.RoundWindows = true;
                    return s.SetFloor("tiles", "#6B6584", "#5C5674", "#34304A", 0.55f)
                        .SetWall("stone", "#7A7397", "#655E82", "#3A3450", "#FFB020", "#FFC65A").SetAccent("#FFB020", "#25D9DE", 1.1f, "#2A2440", "#FFD98A");
                case 11:
                    s.CapGlow = 1f;
                    s.SlabGlow = 1.1f;
                    s.TileSize = 1f;
                    return s.SetFloor("grid", "#F4F8FF", "#E6EFFC", "#22D3EE", 0.95f, 0.75f)
                        .SetWall("tech", "#F8FAFC", "#DCE7F5", "#B9C9E2", "#22D3EE", "#7FF0FF").SetAccent("#22D3EE", "#A855F7", 1.3f, "#8FA3C4", "#A5F3FC");
                case 12:
                    s.RoundWindows = true;
                    s.CapGlow = 0.9f;
                    s.SlabGlow = 1f;
                    return s.SetFloor("stars", "#1A2156", "#212A69", "#3B46A0", 0.95f, 0.25f)
                        .SetWall("circuit", "#1B2050", "#2A2F6B", "#141A45", "#818CF8", "#A5B4FC").SetAccent("#818CF8", "#22D3EE", 1.3f, "#0F1436", "#C4B5FD");
                case 13:
                    s.Columns = true;
                    s.TileSize = 1f;
                    s.CapGlow = 0.35f;
                    return s.SetFloor("tiles", "#2A2440", "#342C50", "#F6C343", 0.95f, 0.35f)
                        .SetWall("panels", "#1D1730", "#2E2547", "#140F22", "#F6C343", "#FFE59A").SetAccent("#FFD447", "#A855F7", 1.1f, "#F6C343", "#FFE3A3");
                default:
                    s.Columns = true;
                    s.CapGlow = 0.45f;
                    s.SlabGlow = 0.6f;
                    return s.SetFloor("diamonds", "#FFE9A8", "#F6C343", "#A855F7", 0.97f, 0.5f)
                        .SetWall("arches", "#4C1192", "#7C3AED", "#2E0A5E", "#FFD447", "#FFF1C2").SetAccent("#FFD447", "#FF7AB6", 1.2f, "#F6C343", "#FDE68A");
            }
        }

        /// <summary>Другие миры: отделка из того, что есть вокруг. С уровнем магазина добавляются колонны и неон.</summary>
        private static RoomStyle OfWorld(int world, int level)
        {
            var s = new RoomStyle { Columns = level >= 25 };
            switch (world)
            {
                case 2:
                    s.CapGlow = 0.9f;
                    s.SlabGlow = 1f;
                    return s.SetFloor("checker", "#2B2F6E", "#363C8C", "#818CF8", 0.95f, 0.6f)
                        .SetWall("panels", "#1E1F55", "#2F3282", "#2B2D75", "#6366F1", "#A5B4FC").SetAccent("#F0ABFC", "#22D3EE", 1.3f, "#15163F", "#FDE68A");
                case 3:
                    return s.SetFloor("planks", "#A06B3C", "#84542C", "#4A2E18", 0.35f)
                        .SetWall("logs", "#8A5A34", "#744826", "#3F7D3A", "#5BB04E", "#7BD069").SetAccent("#B6F25C", "#FF9F43", 0.6f, "#4A2E18", "#FFE08A");
                case 4:
                    return s.SetFloor("stone", "#8C7A66", "#7A6A58", "#4A3E33", 0.35f)
                        .SetWall("stone", "#9B8262", "#7F6A4E", "#5C4A36", "#D98A2B", "#F5B04A").SetAccent("#FBBF24", "#FF7A45", 0.95f, "#40352A", "#FFC46B");
                case 5:
                    s.CapGlow = 0.12f;
                    return s.SetFloor("tiles", "#E2F6FF", "#C4EAFB", "#8CCBEB", 1f)
                        .SetWall("panels", "#CFF0FF", "#B2E2F8", "#5FB4E0", "#FFFFFF", "#FFFFFF").SetAccent("#38BDF8", "#E0F2FE", 0.8f, "#7FC4E8", "#A9E4FF");
                case 6:
                    s.SlabGlow = 0.8f;
                    return s.SetFloor("grid", "#4A3636", "#543D3C", "#FF7A2F", 0.6f, 1f)
                        .SetWall("scales", "#7A3A2C", "#8F4633", "#3A2422", "#2A1A1A", "#FF9A4A").SetAccent("#FF9A3D", "#FFD447", 1.2f, "#2A1A1A", "#FFB54A");
                case 7:
                    s.RoundWindows = true;
                    return s.SetFloor("checker", "#3FBFB2", "#33A79F", "#1C7A7E", 0.85f)
                        .SetWall("scales", "#1F7D8C", "#2B95A0", "#155E6B", "#5EEAD4", "#A7F3E8").SetAccent("#5EEAD4", "#FFB4A2", 0.95f, "#14606A", "#9BE7FF");
                case 8:
                    s.RoundWindows = true;
                    s.CapGlow = 0.8f;
                    s.TileSize = 1f;
                    return s.SetFloor("grid", "#E9EEF9", "#DAE2F1", "#818CF8", 0.9f, 0.65f)
                        .SetWall("tech", "#EEF2FB", "#CFD9EA", "#8FA0C2", "#818CF8", "#C7D2FE").SetAccent("#818CF8", "#22D3EE", 1.2f, "#66759B", "#1E2A78");
                case 9:
                    s.CapGlow = 0.5f;
                    s.SlabGlow = 0.7f;
                    return s.SetFloor("diamonds", "#6B35A3", "#7E42BC", "#F9A8D4", 1f, 0.4f)
                        .SetWall("facets", "#7E3AA8", "#A654CC", "#4C1D80", "#F472B6", "#FBCFE8").SetAccent("#F9A8D4", "#A5F3FC", 1.1f, "#3B1364", "#F5D0FE");
                default:
                    s.Rainbow = true;
                    s.CapGlow = 1f;
                    s.SlabGlow = 1.1f;
                    return s.SetFloor("grid", "#130B2A", "#190F36", "#A855F7", 1f, 1f)
                        .SetWall("circuit", "#120A2A", "#1E1144", "#0B0618", "#A855F7", "#D8B4FE").SetAccent("#A855F7", "#22D3EE", 1.35f, "#0B0618", "#F0ABFC");
            }
        }

        private static Color Mix(Color a, Color b, float k) { return Color.Lerp(a, b, k); }
        private static Color Darker(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, 1f); }

        private void UseFloor(CosmeticDefinition look)
        {
            Color a = C(look.color), b = C(look.color2);
            Floor = look.style;
            FloorA = a;
            TileSize = 0.7f;
            GroutGlow = 0f;
            switch (look.style)
            {
                case "planks":
                    FloorB = b;
                    Grout = Darker(b, 0.55f);
                    FloorGloss = 0.45f;
                    break;
                case "checker":
                    FloorB = b;
                    Grout = Darker(Mix(a, b, 0.5f), 0.7f);
                    FloorGloss = 0.8f;
                    break;
                case "tiles":
                    FloorB = Mix(a, b, 0.35f);
                    Grout = b;
                    FloorGloss = 0.95f;
                    TileSize = 1f;
                    break;
                case "stars":
                    FloorB = Mix(a, b, 0.10f);
                    Grout = Mix(a, b, 0.35f);
                    FloorGloss = 0.95f;
                    break;
                default:
                    FloorB = Mix(a, b, 0.10f);
                    Grout = b;
                    GroutGlow = 1f;
                    FloorGloss = 0.95f;
                    break;
            }
            Slab = Darker(Floor == "grid" || Floor == "stars" ? b : a, 0.55f);
        }

        private void UseWall(CosmeticDefinition look)
        {
            Color a = C(look.color), b = C(look.color2);
            Wall = look.style;
            WallA = a;
            bool dark = a.r + a.g + a.b < 1.1f;
            WallB = look.style == "circuit" || look.style == "stars" ? Mix(a, b, 0.14f) : look.style == "panels" ? Mix(a, b, 0.28f) : b;
            Low = look.style == "brick" ? Darker(b, 0.8f) : dark ? Mix(a, b, 0.22f) : b;
            Trim = dark ? b : Mix(b, Color.white, 0.35f);
            Cap = Mix(b, Color.white, dark ? 0.45f : 0.7f);
            Accent = b;
            Accent2 = Mix(b, Color.white, 0.4f);
            CapGlow = dark ? 0.6f : 0f;
            Neon = dark ? 1.2f : 0f;
            Rainbow = false;
        }
    }
}
