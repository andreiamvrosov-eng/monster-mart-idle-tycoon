using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Какая картинка, название и цвет у каждой вещи игры: награды, облика, события, мира, улучшения.</summary>
    public static class Art
    {
        // Редкость -----------------------------------------------------------------------

        public static Color32 Of(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return UiTheme.Hex(0x9AA6BF);
                case Rarity.Uncommon: return UiTheme.Hex(0x4ADE80);
                case Rarity.Rare: return UiTheme.Hex(0x38BDF8);
                case Rarity.Epic: return UiTheme.Hex(0xB06BFF);
                case Rarity.Legendary: return UiTheme.Hex(0xFFD447);
                case Rarity.Mythic: return UiTheme.Hex(0xFF4F6E);
                // Секретная редкость переливается всеми цветами.
                case Rarity.Secret: return Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.16f, 1f), 0.55f, 1f);
                default: return UiTheme.Hex(0x6D28D9);
            }
        }

        public static string NameOf(Rarity r) { return L.Get("rarity." + r.ToString().ToLowerInvariant()); }

        // Миры, события, сезоны ----------------------------------------------------------

        public static string World(int number) { return number <= 1 ? "shop" : "world_" + number; }

        public static string Event(string id)
        {
            switch (id)
            {
                case EventManager.Zombies: return "customer_zombie";
                case EventManager.GoldenMinute: return "coins";
                case EventManager.GiantId: return "giant_hand";
                case EventManager.Gravity: return "decor_balloons";
                case EventManager.PortalId: return "portal";
                case EventManager.NightSale: return "moon";
                case EventManager.Riot: return "customer_robot";
                case EventManager.SpaceDelivery: return "saucer";
                case EventManager.GoldenGuest: return "customer_golden_monster";
                case EventManager.CrystalRain: return "crystals2";
                case EventManager.DragonDay: return "customer_dragon";
                case EventManager.Reverse: return "loop";
                case EventManager.BlackHole: return "black_hole";
                case EventManager.GiantsShop: return "customer_huge_robot";
                default: return "party";
            }
        }

        public static string Season(string id)
        {
            switch (id)
            {
                case "cyber": return "chip";
                case "dragon": return "customer_dragon";
                case "galaxy": return "planet";
                case "glitch": return "customer_unknown_404";
                case "winter": return "customer_snowman";
                case "ocean": return "world_7";
                default: return "party";
            }
        }

        // Улучшения ----------------------------------------------------------------------

        public static string Upgrade(UpgradeDefinition d, int tier)
        {
            switch (d.id)
            {
                case "checkout": return "checkout_" + Mathf.Min(3, tier);
                case "tap_power": return "hand";
                case "signboard": return "sign";
                case "lighting": return "lamp";
                case "storage": return "storage";
                case "delivery": return "drone";
                case "baskets": return "basket";
                case "combo": return "flame";
                case "turbo": return "bolt";
                case "decor": return "decor_fountain";
                case "staff_training": return "medal";
                case "automation": return "cog";
                case "reputation": return "crown";
                case "technology": return "chip";
                case "parking": return "car";
                case "self_checkout": return "register";
                case "bulk_scan": return "scanner";
                case "teleports": return "pad";
                default: return "star";
            }
        }

        public static string Upgrade(string category)
        {
            switch (category)
            {
                case "shelves": return "shelf_1";
                case "checkout": return "register";
                case "speed": return "hand";
                case "storage": return "storage";
                case "delivery": return "drone";
                case "lighting": return "lamp";
                case "decor": return "decor_fountain";
                case "staff": return "medal";
                case "basket": return "basket";
                case "automation": return "cog";
                case "parking": return "car";
                case "teleport": return "pad";
                case "technology": return "chip";
                case "reputation": return "crown";
                case "turbo": return "bolt";
                default: return "shop";
            }
        }

        // Показатели: задания и достижения -----------------------------------------------

        public static string Count(string metric)
        {
            switch (metric)
            {
                case Metric.Sold: return "basket";
                case Metric.Served: return "customer_zombie";
                case Metric.Earned: return "coin";
                case Metric.Taps: return "hand";
                case Metric.BestCombo:
                case Metric.ComboSteps: return "flame";
                case Metric.Turbo: return "bolt";
                case Metric.ShopLevel: return "shop";
                case Metric.ProfileLevel: return "road";
                case Metric.ProductsOpen: return "product_rainbow_jelly";
                case Metric.Hired: return "employee_octavia";
                case Metric.GuestsMet: return "album";
                case Metric.RareGuests: return "heart";
                case Metric.LegendaryGuests: return "crown";
                case Metric.MythicGuests: return "customer_dragon";
                case Metric.SecretGuests: return "customer_unknown_404";
                case Metric.WorldsOpen: return "planet";
                case Metric.WorldsDone: return "medal";
                case Metric.Events: return "party";
                case Metric.EventKinds: return "ticket";
                case Metric.Giants: return "giant_hand";
                case Metric.Litter: return "litter";
                case Metric.Repairs: return "cog";
                case Metric.Restocks: return "box";
                case Metric.Deliveries: return "drone";
                case Metric.FiveStars: return "star";
                case Metric.Upgrades: return "arrow";
                case Metric.ShelfUpgrades: return "shelf_2";
                case Metric.ShopUpgrades: return "hammer";
                case Metric.MaxShelf: return "shelf_3";
                case Metric.Quests: return "quests";
                case Metric.Eggs: return "key";
                case Metric.Looks: return "look_byte_king";
                case Metric.DecorPlaced: return "decor_fountain";
                case Metric.Prestiges: return "core";
                case Metric.DailyGifts: return "calendar";
                case Metric.PlayHours: return "moon";
                case Metric.SpecialSold: return "gift";
                case Metric.FloorCoins: return "coins";
                case Metric.Photos: return "camera";
                default: return "star";
            }
        }

        // Оформление ----------------------------------------------------------------------

        /// <summary>Картинка облика; для полов, стен, света и рамок — символ, а сам вид показывает цветной образец.</summary>
        public static string Look(CosmeticDefinition c)
        {
            switch (c.kind)
            {
                case CosmeticKind.ByteLook:
                case CosmeticKind.Sign:
                case CosmeticKind.Checkout:
                case CosmeticKind.Furniture: return "look_" + c.id;
                case CosmeticKind.Cart: return c.id == "cart_golden" ? "look_cart_golden" : "basket";
                case CosmeticKind.Lighting: return "lamp";
                case CosmeticKind.SaleEffect: return c.style == "hearts" ? "heart" : c.style == "stars" ? "star" : c.style == "gold" ? "coins" : c.style == "galaxy" ? "planet" : c.style == "fire" ? "flame" : c.style == "void" ? "portal" : c.style == "snow" ? "world_5" : c.style == "confetti" ? "party" : "coin";
                case CosmeticKind.Title: return "medal";
                case CosmeticKind.Frame: return "logo";
                case CosmeticKind.Sticker: return "nova";
                default: return "";
            }
        }

        /// <summary>Пол и стены показываются образцом цвета.</summary>
        public static bool IsSwatch(CosmeticDefinition c)
        {
            return c.kind == CosmeticKind.Floor || c.kind == CosmeticKind.Wall || c.kind == CosmeticKind.Lighting || c.kind == CosmeticKind.Frame || c.kind == CosmeticKind.Title;
        }

        public static ShapeStyle Swatch(CosmeticDefinition c, float radius)
        {
            Color32 a = UiTheme.Parse(c.color), b = UiTheme.Parse(c.color2);
            var s = new ShapeStyle { top = a, bottom = c.kind == CosmeticKind.Lighting ? b : Color32.Lerp(a, b, 0.55f), line = Color32.Lerp(b, UiTheme.White, 0.25f), radius = radius, border = 4f };
            if (c.kind == CosmeticKind.Frame) { s.top = UiTheme.Hex(0x2C1B5E); s.bottom = UiTheme.Hex(0x1B0F3D); s.line = a; s.border = 12f; }
            else if (c.kind == CosmeticKind.Floor || c.kind == CosmeticKind.Wall) { s.dots = c.kind == CosmeticKind.Floor ? 40f : 26f; s.dotColor = new Color32(b.r, b.g, b.b, 130); }
            return s;
        }

        // Награды -------------------------------------------------------------------------

        public static string Reward(GameDatabase db, RewardKind kind, string id)
        {
            switch (kind)
            {
                case RewardKind.Coins: return "coin";
                case RewardKind.Crystals: return "crystal";
                case RewardKind.Reputation: return "heart";
                case RewardKind.Experience: return "star";
                case RewardKind.Cores: return "core";
                case RewardKind.Decor: return "decor_" + id;
                case RewardKind.Guest: return "customer_" + id;
                case RewardKind.MoneyBoost: return "coins";
                case RewardKind.ExperienceBoost: return "star";
                case RewardKind.StaffBoost: return "medal";
                case RewardKind.FreeDelivery: return "drone";
                default:
                    CosmeticDefinition c = db.Cosmetic(id);
                    if (c == null) return "gift";
                    string icon = Look(c);
                    return icon.Length > 0 ? icon : "bucket";
            }
        }

        /// <summary>Короткая подпись под картинкой награды: количество или срок.</summary>
        public static string Amount(GameSimulation sim, RewardItem r)
        {
            return Amount(r.kind, r.kind == RewardKind.Coins ? sim.RewardBox.CoinsOf(r) : BigNumber.FromDouble(r.amount), r.seconds, r.id, sim.Database);
        }

        public static string Amount(GameSimulation sim, GrantedReward r) { return Amount(r.Kind, r.Amount, r.Seconds, r.Id, sim.Database); }

        private static string Amount(RewardKind kind, BigNumber amount, double seconds, string id, GameDatabase db)
        {
            switch (kind)
            {
                case RewardKind.Coins:
                case RewardKind.Crystals:
                case RewardKind.Reputation:
                case RewardKind.Cores: return "+" + L.Num(amount);
                case RewardKind.Experience: return "+" + L.Num(amount) + " XP";
                case RewardKind.MoneyBoost:
                case RewardKind.ExperienceBoost: return "×2 " + NumberFormatter.Time(seconds);
                case RewardKind.StaffBoost: return "×" + NumberFormatter.Decimal(BoostManager.StaffPower, 1) + " " + NumberFormatter.Time(seconds);
                case RewardKind.FreeDelivery: return NumberFormatter.Time(seconds);
                default: return Name(db, kind, id);
            }
        }

        /// <summary>Полное название награды.</summary>
        public static string Name(GameDatabase db, RewardKind kind, string id)
        {
            switch (kind)
            {
                case RewardKind.Decor: return L.Get("decor." + id);
                case RewardKind.Guest: return L.Get("customer." + id + ".name");
                case RewardKind.Cosmetic: return L.Get("look." + id);
                default: return L.Get("reward." + kind.ToString().ToLowerInvariant());
            }
        }

        // Магазин ---------------------------------------------------------------------------

        public static string Store(string id)
        {
            switch (id)
            {
                case "vip_permanent": return "crown";
                case "double_money_permanent": return "coins";
                case "double_xp_permanent": return "star";
                case "nova_ultimate_bundle": return "chest";
                case "golden_checkout": return "look_checkout_golden";
                case "neon_furniture": return "look_shelves_neon";
                case "cyber_byte": return "look_byte_cyber";
                case "galaxy_decoration": return "look_shelves_space";
                case "vip_design": return "decor_golden_cart";
                case "full_design": return "bucket";
                case "crystals_100": return "crystal";
                case "crystals_300": return "crystals2";
                case "crystals_700": return "crystals3";
                default: return "chest";
            }
        }

        /// <summary>Круглая рамка профиля выбранного цвета. У VIP она золотая.</summary>
        public static ShapeStyle Frame(GameSimulation sim, float size)
        {
            ShapeStyle s = UiTheme.Round(UiTheme.ButtonViolet(), size);
            CosmeticDefinition frame = sim.Cosmetics.Selected(CosmeticKind.Frame);
            if (frame == null) return s;
            Color32 c = UiTheme.Parse(frame.color);
            float k = size / 104f;
            s.line = c;
            s.border = (sim.Cosmetics.IsStandard(CosmeticKind.Frame) ? 5f : 9f) * k;
            s.shadow = new Color32(c.r, c.g, c.b, 130);
            s.shadowBlur = 16f * k;
            return s;
        }

        public static string Egg(EggDefinition e)
        {
            switch (e.id)
            {
                case "byte_shades": return "look_byte_shades";
                case "byte_dance": return "look_byte_party";
                case "byte_enough": return "byte";
                case "battery_robot":
                case "battery_store": return "product_batteries";
                case "one_product": return "shelf_2";
                case "secret_department": return "shelf_3";
                case "sold_404": return "customer_unknown_404";
                case "ice_king": return "customer_ice_monster";
                case "all_customers": return "album";
                case "golden_store": return "look_checkout_golden";
                case "violet_store": return "look_checkout_violet";
                case "hidden_button": return "register";
                case "ten_signs": return "sign";
                case "storage_room": return "storage";
                case "space_cat": return "customer_space_cat";
                case "three_dragons": return "customer_dragon";
                case "decor_combo": return "decor_byte_statue";
                case "byte_mode": return "look_byte_secret";
                default: return "nova";
            }
        }
    }
}
