using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>
    /// Исходное наполнение игры: 50 товаров, 50 покупателей, сотрудники, 100 уровней магазина, 10 миров,
    /// события, задания, достижения, украшения. Цены растут по одной формуле, поэтому баланс легко подстроить.
    /// </summary>
    public static class DefaultContent
    {
        /// <summary>Во сколько раз дорожают новые товары и строительство за каждый уровень магазина после пятого.</summary>
        public const double GrowthPerLevel = 1.95;

        private static readonly double[] FirstPrices = { 25, 55, 125, 300, 700 };

        /// <summary>Цена продажи товара, который открывается на этом уровне магазина.</summary>
        public static double PriceAt(int level)
        {
            if (level <= FirstPrices.Length) return FirstPrices[Math.Max(1, level) - 1];
            return Nice(700d * Math.Pow(GrowthPerLevel, level - 5));
        }

        /// <summary>Округление до двух значащих цифр: 2 661 → 2 700.</summary>
        public static double Nice(double value)
        {
            if (value < 10d) return Math.Round(value);
            double scale = Math.Pow(10d, Math.Floor(Math.Log10(value)) - 1d);
            return Math.Round(Math.Round(value / scale) * scale);
        }

        public static void Fill(GameDatabase db)
        {
            FillProducts(db.products);
            FillCustomers(db.customers);
            FillEmployees(db.employees);
            FillUpgrades(db.upgrades);
            FillShopLevels(db.shopLevels);
            FillSlots(db.config.shelves);
            FillRanks(db.ranks);
            FillWorlds(db.worlds);
            FillEvents(db.events);
            FillQuests(db.quests);
            FillAchievements(db.achievements);
            FillCosmetics(db.cosmetics);
            FillDecor(db.decor);
            FillLevelRoad(db.levelRoad);
            FillCalendar(db.dailyCalendar);
            FillSeasons(db.seasons);
            FillEggs(db.eggs);
            FillStore(db.store);
            FillPacks(db.packs);
            foreach (string id in new[] { "profit", "staff", "storage", "customers", "automation" })
                db.prestige.Add(new PrestigeUpgradeDefinition { id = id, perLevel = PrestigeStep(id) });
        }

        private static double PrestigeStep(string id)
        {
            switch (id)
            {
                case "profit": return 0.15;
                case "storage": return 0.1;
                case "automation": return 0.05;
                default: return 0.04;
            }
        }

        // ---------- товары ----------

        private static void FillProducts(List<ProductDefinition> l)
        {
            const Rarity c = Rarity.Common, u = Rarity.Uncommon, r = Rarity.Rare, e = Rarity.Epic, g = Rarity.Legendary, m = Rarity.Mythic;
            // Мир 1. Заброшенный гараж.
            P(l, 1, "jelly_brains", 1, 1, c, 1f, 12, "#FF7AB6", "zombie");
            P(l, 2, "space_soda", 1, 2, c, 1.15f, 12, "#38BDF8", "skeleton", "slime");
            P(l, 3, "ghost_ice_cream", 1, 3, c, 0.95f, 10, "#E9D5FF", "little_ghost");
            P(l, 4, "moon_cookies", 1, 4, c, 1f, 12, "#FFD447", "little_ghost", "skeleton");
            P(l, 5, "batteries", 1, 5, c, 0.9f, 12, "#73FF57", "robot");
            // Мир 2. Ночной город.
            P(l, 6, "robo_donuts", 2, 7, c, 1.1f, 12, "#FF9F43", "robot", "night_cat");
            P(l, 18, "quantum_coffee", 2, 9, u, 1.05f, 12, "#B7791F", "bat", "vampire");
            P(l, 12, "fog_can", 2, 11, u, 0.9f, 12, "#94A3B8", "little_ghost", "werewolf");
            P(l, 20, "invisible_burger", 2, 13, u, 1f, 10, "#7DD3FC", "invisible_millionaire", "werewolf");
            P(l, 40, "electric_chocolate", 2, 15, u, 0.95f, 12, "#A855F7", "vampire", "electric_slime");
            // Мир 3. Лес монстров.
            P(l, 11, "glow_apples", 3, 16, c, 1.1f, 12, "#84CC16", "goblin", "mushroom_man");
            P(l, 10, "magic_cheese", 3, 18, u, 1f, 12, "#FACC15", "goblin", "mech_spider");
            P(l, 25, "magic_mushrooms", 3, 20, u, 1f, 12, "#F43F5E", "mushroom_man", "witch");
            P(l, 29, "unicorn_milk", 3, 22, r, 0.95f, 12, "#F9A8D4", "witch", "night_cat");
            P(l, 44, "lucky_cookies", 3, 24, r, 1f, 12, "#D97706", "upside_down", "goblin");
            // Мир 4. Подземное королевство.
            P(l, 14, "magnet_flakes", 4, 26, u, 1f, 12, "#EF4444", "magnet_monster", "stone_monster");
            P(l, 23, "mech_nuts", 4, 28, u, 1.05f, 14, "#CA8A04", "mech_spider", "robot");
            P(l, 26, "diamond_candy", 4, 30, r, 0.95f, 12, "#67E8F9", "diamond_golem", "slime_king");
            P(l, 16, "rainbow_jelly", 4, 32, r, 1.05f, 12, "#FB7185", "slime_king", "slime");
            P(l, 27, "golden_pizza", 4, 34, r, 1f, 10, "#FBBF24", "golden_monster", "sand_monster");
            // Мир 5. Ледяная планета.
            P(l, 9, "ice_pizza", 5, 36, r, 1f, 10, "#A5F3FC", "ice_monster", "snowman");
            P(l, 8, "crystal_water", 5, 38, u, 1.1f, 14, "#22D3EE", "snowman", "crystal_titan");
            P(l, 24, "cloud_candy", 5, 40, r, 1f, 12, "#FBCFE8", "living_fridge", "little_ghost");
            P(l, 33, "frozen_lightning", 5, 42, r, 0.95f, 12, "#60A5FA", "ice_monster", "electric_titan");
            P(l, 35, "nano_cookies", 5, 44, r, 1.05f, 14, "#34D399", "living_fridge", "alien");
            // Мир 6. Вулканический город.
            P(l, 7, "fire_candy", 6, 46, r, 1.05f, 12, "#F97316", "fire_monster", "dragon");
            P(l, 17, "dragon_chips", 6, 48, r, 1.1f, 12, "#DC2626", "dragon", "ancient_dragon");
            P(l, 30, "volcano_soup", 6, 50, r, 0.95f, 10, "#EA580C", "fire_monster", "ancient_dragon");
            P(l, 22, "plasma_tea", 6, 52, e, 1f, 12, "#E879F9", "lightning_lord", "electric_slime");
            P(l, 21, "energy_cubes", 6, 54, e, 1.05f, 14, "#FDE047", "electric_titan", "lightning_lord");
            // Мир 7. Подводная цивилизация.
            P(l, 15, "galaxy_lemonade", 7, 56, e, 1.1f, 12, "#818CF8", "space_whale", "space_pirate");
            P(l, 36, "rainbow_water", 7, 58, r, 1.05f, 14, "#2DD4BF", "slime", "space_whale");
            P(l, 32, "glow_bananas", 7, 60, r, 1f, 12, "#FEF08A", "space_pirate", "goblin");
            P(l, 28, "space_noodles", 7, 62, e, 1f, 10, "#C084FC", "little_alien", "portal_king");
            P(l, 19, "star_pasta", 7, 64, e, 1f, 10, "#FDBA74", "dimension_lord", "space_whale");
            // Мир 8. Космическая станция.
            P(l, 37, "martian_potato", 8, 66, e, 1.05f, 12, "#FB923C", "little_alien", "alien");
            P(l, 31, "antigravity_juice", 8, 68, e, 1f, 12, "#4ADE80", "space_tourist", "space_cat");
            P(l, 45, "mini_planet", 8, 70, e, 0.95f, 10, "#38BDF8", "planet_eater", "intergalactic_emperor");
            P(l, 41, "flying_cake", 8, 72, e, 1.05f, 10, "#F472B6", "space_tourist", "huge_robot");
            P(l, 42, "invisible_soda", 8, 74, e, 1f, 12, "#BAE6FD", "invisible_millionaire", "alien");
            // Мир 9. Кристальная галактика.
            P(l, 38, "crystal_watermelon", 9, 76, g, 1.05f, 10, "#10B981", "crystal_titan", "diamond_golem");
            P(l, 13, "dimension_chocolate", 9, 78, g, 1f, 12, "#7C3AED", "dimension_lord", "time_lord");
            P(l, 34, "time_caramel", 9, 80, g, 1f, 12, "#F59E0B", "time_lord", "witch");
            P(l, 39, "portal_gum", 9, 83, g, 1.05f, 14, "#A855F7", "portal_king", "dimension_lord");
            P(l, 47, "star_heart", 9, 86, g, 0.95f, 10, "#FB7185", "golden_byte", "golden_monster");
            // Мир 10. Измерение бесконечности.
            P(l, 43, "infinity_donut", 10, 88, g, 1.05f, 12, "#EC4899", "infinity_guardian", "robot");
            P(l, 46, "golden_batteries", 10, 90, m, 1f, 12, "#EAB308", "huge_robot", "golden_byte");
            P(l, 48, "void_energy", 10, 93, m, 1f, 12, "#6D28D9", "living_black_hole", "unknown_404");
            P(l, 49, "galaxy_jar", 10, 96, m, 0.95f, 10, "#4F46E5", "planet_eater", "reality_glitch");
            P(l, 50, "infinity_crystal", 10, 99, m, 1f, 10, "#22D3EE", "master_of_shops", "infinity_guardian");
        }

        private static void P(List<ProductDefinition> list, int number, string id, int world, int level, Rarity rarity,
            float popularity, int capacity, string color, params string[] lovedBy)
        {
            double sell = PriceAt(level);
            list.Add(new ProductDefinition
            {
                id = id, number = number, world = world, rarity = rarity, requiredShopLevel = level,
                sellPrice = sell, purchasePrice = level <= 5 ? new[] { 10d, 22d, 50d, 120d, 280d }[level - 1] : Nice(sell * 0.4),
                shelfCapacity = capacity, popularity = popularity, deliverySeconds = Math.Min(14f, 3f + (level <= 5 ? level : 5f + world * 0.6f)),
                lovedBy = lovedBy, color = color
            });
        }

        // ---------- покупатели ----------

        private static void FillCustomers(List<CustomerDefinition> l)
        {
            const Rarity c = Rarity.Common, u = Rarity.Uncommon, r = Rarity.Rare, e = Rarity.Epic, g = Rarity.Legendary, m = Rarity.Mythic, s = Rarity.Secret;
            //  №  имя  редкость уровень мир скорость бюджет терпение корзина вес щедрость способность сила цвет
            C(l, 1, "zombie", c, 1, 1, 1.35f, 1f, 60f, 1, 3, 1.2f, 1f, CustomerAbility.DoubleFavorite, 2f, "#73FF57");
            C(l, 2, "skeleton", c, 1, 1, 2f, 0.92f, 36f, 1, 2, 1f, 1f, CustomerAbility.SpeedTipper, 0.25f, "#F1E9D2");
            C(l, 3, "slime", c, 2, 1, 1.2f, 1.05f, 70f, 1, 3, 0.9f, 1f, CustomerAbility.StickyCoin, 0.3f, "#25D9DE");
            C(l, 4, "little_ghost", c, 3, 1, 1.65f, 1.1f, 48f, 1, 2, 0.75f, 1f, CustomerAbility.CrystalSpark, 0.1f, "#C9B8FF");
            C(l, 5, "robot", c, 4, 1, 1.5f, 1.2f, 80f, 2, 4, 0.7f, 1f, CustomerAbility.SelfScan, 2f, "#FF9F43");
            C(l, 6, "goblin", c, 6, 3, 1.9f, 0.85f, 45f, 2, 4, 0.8f, 1f, CustomerAbility.BigBasket, 1.5f, "#84CC16");
            C(l, 7, "mushroom_man", c, 8, 3, 1.1f, 1.1f, 90f, 1, 3, 0.75f, 1.1f, CustomerAbility.CalmQueue, 0.6f, "#F43F5E");
            C(l, 8, "bat", c, 7, 2, 2.3f, 0.95f, 34f, 1, 2, 0.8f, 1f, CustomerAbility.TurboCharge, 6f, "#7C3AED");
            C(l, 9, "stone_monster", c, 10, 4, 0.95f, 1.15f, 120f, 2, 4, 0.7f, 1.2f, CustomerAbility.CalmQueue, 0.5f, "#94A3B8");
            C(l, 10, "little_alien", c, 12, 8, 1.7f, 1.1f, 55f, 1, 3, 0.75f, 1.1f, CustomerAbility.Friends, 1f, "#4ADE80");

            C(l, 11, "sand_monster", u, 14, 4, 1.25f, 1.15f, 75f, 2, 4, 0.5f, 1.3f, CustomerAbility.StickyCoin, 0.5f, "#EAB308");
            C(l, 12, "electric_slime", u, 13, 6, 1.6f, 1.1f, 60f, 1, 3, 0.5f, 1.3f, CustomerAbility.TurboCharge, 12f, "#FDE047");
            C(l, 13, "night_cat", u, 9, 2, 2.1f, 1.05f, 50f, 1, 3, 0.55f, 1.3f, CustomerAbility.Sweeper, 1f, "#6366F1");
            C(l, 14, "mech_spider", u, 17, 3, 1.8f, 1.1f, 65f, 2, 4, 0.5f, 1.3f, CustomerAbility.SelfScan, 3f, "#F97316");
            C(l, 15, "snowman", u, 19, 5, 1.2f, 1.2f, 85f, 2, 4, 0.5f, 1.4f, CustomerAbility.CalmQueue, 0.4f, "#E0F2FE");

            C(l, 16, "vampire", r, 11, 2, 1.7f, 1.3f, 55f, 2, 5, 0.22f, 2f, CustomerAbility.SpeedTipper, 0.5f, "#DC2626");
            C(l, 17, "werewolf", r, 15, 2, 2.2f, 1.2f, 45f, 3, 6, 0.22f, 2f, CustomerAbility.BigBasket, 1.5f, "#A16207");
            C(l, 18, "alien", r, 18, 8, 1.6f, 1.3f, 65f, 2, 5, 0.22f, 2f, CustomerAbility.ExperienceGift, 60f, "#22C55E");
            C(l, 19, "ice_monster", r, 21, 5, 1.1f, 1.25f, 100f, 3, 5, 0.2f, 2.2f, CustomerAbility.CalmQueue, 0.2f, "#38BDF8");
            C(l, 20, "fire_monster", r, 23, 6, 1.9f, 1.25f, 42f, 3, 5, 0.2f, 2.2f, CustomerAbility.Haste, 1.4f, "#F97316");
            C(l, 21, "space_tourist", r, 25, 8, 1.4f, 1.5f, 70f, 3, 6, 0.2f, 2.4f, CustomerAbility.ReputationGift, 5f, "#F472B6");
            C(l, 22, "magnet_monster", r, 22, 4, 1.4f, 1.2f, 70f, 2, 5, 0.2f, 2f, CustomerAbility.CoinMagnet, 0.5f, "#EF4444");
            C(l, 23, "living_fridge", r, 27, 5, 1f, 1.2f, 110f, 3, 6, 0.18f, 2.2f, CustomerAbility.Refill, 12f, "#A5F3FC");

            C(l, 24, "dragon", e, 28, 6, 1.5f, 1.5f, 60f, 4, 7, 0.09f, 4f, CustomerAbility.TurboCharge, 40f, "#EF4444");
            C(l, 25, "space_pirate", e, 30, 7, 1.7f, 1.2f, 50f, 4, 8, 0.09f, 4f, CustomerAbility.StickyCoin, 1f, "#A855F7");
            C(l, 26, "huge_robot", e, 32, 8, 1.1f, 1.4f, 120f, 5, 9, 0.08f, 4f, CustomerAbility.SelfScan, 6f, "#F59E0B");
            C(l, 27, "slime_king", e, 29, 4, 1f, 1.4f, 110f, 4, 7, 0.09f, 4f, CustomerAbility.Friends, 3f, "#14B8A6");
            C(l, 28, "witch", e, 20, 3, 1.6f, 1.3f, 60f, 3, 6, 0.1f, 3.5f, CustomerAbility.CrystalSpark, 0.5f, "#7E22CE");
            C(l, 29, "electric_titan", e, 34, 6, 1.4f, 1.4f, 70f, 4, 7, 0.08f, 4.5f, CustomerAbility.TurboCharge, 60f, "#FACC15");
            C(l, 30, "diamond_golem", e, 31, 4, 0.95f, 1.6f, 130f, 4, 7, 0.08f, 5f, CustomerAbility.CrystalGift, 2f, "#67E8F9");

            C(l, 31, "time_lord", g, 40, 9, 1.3f, 1.6f, 150f, 5, 8, 0.03f, 10f, CustomerAbility.CalmQueue, 0f, "#F59E0B");
            C(l, 32, "ancient_dragon", g, 38, 6, 1.1f, 1.7f, 120f, 6, 10, 0.03f, 10f, CustomerAbility.StickyCoin, 1f, "#B91C1C");
            C(l, 33, "intergalactic_emperor", g, 44, 8, 1.1f, 2f, 90f, 6, 10, 0.03f, 12f, CustomerAbility.ReputationGift, 25f, "#9333EA");
            C(l, 34, "golden_monster", g, 36, 9, 1.3f, 2f, 90f, 5, 9, 0.03f, 15f, CustomerAbility.StickyCoin, 1.5f, "#FBBF24");
            C(l, 35, "portal_king", g, 42, 7, 1.4f, 1.7f, 90f, 5, 9, 0.03f, 10f, CustomerAbility.Friends, 5f, "#8B5CF6");
            C(l, 36, "lightning_lord", g, 46, 6, 1.8f, 1.6f, 80f, 5, 9, 0.03f, 10f, CustomerAbility.TurboCharge, 100f, "#FDE047");
            C(l, 37, "space_whale", g, 48, 7, 0.9f, 1.8f, 160f, 8, 14, 0.03f, 10f, CustomerAbility.Refill, 40f, "#3B82F6");

            C(l, 38, "planet_eater", m, 60, 9, 1f, 2f, 150f, 10, 16, 0.012f, 20f, CustomerAbility.Absorb, 3f, "#DB2777");
            C(l, 39, "infinity_guardian", m, 70, 10, 1.1f, 2f, 200f, 8, 14, 0.012f, 25f, CustomerAbility.ExperienceGift, 800f, "#06B6D4");
            C(l, 40, "crystal_titan", m, 55, 9, 0.95f, 2f, 180f, 8, 12, 0.012f, 20f, CustomerAbility.CrystalGift, 8f, "#5EEAD4");
            C(l, 41, "dimension_lord", m, 65, 7, 1.2f, 2f, 150f, 8, 14, 0.012f, 22f, CustomerAbility.EventCaller, 1f, "#C026D3");
            C(l, 42, "living_black_hole", m, 75, 10, 1f, 2.2f, 200f, 10, 18, 0.012f, 25f, CustomerAbility.Absorb, 5f, "#4C1D95");

            C(l, 43, "reality_glitch", s, 35, 10, 2.4f, 2f, 90f, 4, 12, 0.006f, 30f, CustomerAbility.EventCaller, 1f, "#F0ABFC");
            C(l, 44, "giant_register", s, 16, 1, 0.9f, 1.8f, 200f, 5, 8, 0.008f, 12f, CustomerAbility.SelfScan, 20f, "#FB923C");
            C(l, 45, "space_cat", s, 24, 8, 2f, 2f, 90f, 3, 6, 0.008f, 14f, CustomerAbility.CrystalGift, 5f, "#818CF8");
            C(l, 46, "upside_down", s, 26, 3, 1.4f, 1.6f, 90f, 4, 7, 0.008f, 15f, CustomerAbility.ReputationGift, 20f, "#FB7185");
            C(l, 47, "invisible_millionaire", s, 33, 2, 1.5f, 3f, 80f, 6, 10, 0.006f, 40f, CustomerAbility.SpeedTipper, 1f, "#E2E8F0");
            C(l, 48, "golden_byte", s, 50, 9, 1.8f, 3f, 120f, 5, 9, 0.006f, 30f, CustomerAbility.CrystalGift, 15f, "#FFD447");
            C(l, 49, "unknown_404", s, 45, 10, 1.6f, 2f, 100f, 4, 4, 0.006f, 40.4f, CustomerAbility.EventCaller, 1f, "#22D3EE");
            C(l, 50, "master_of_shops", s, 85, 10, 1.2f, 3f, 250f, 12, 20, 0.005f, 50f, CustomerAbility.ReputationGift, 100f, "#FFD447");
        }

        private static void C(List<CustomerDefinition> list, int number, string id, Rarity rarity, int level, int world, float speed,
            float budget, float patience, int min, int max, float weight, float pay, CustomerAbility ability, float power, string color)
        {
            list.Add(new CustomerDefinition
            {
                id = id, number = number, rarity = rarity, requiredShopLevel = level, world = world, speed = speed, budget = budget,
                patience = patience, basketMin = min, basketMax = max, spawnWeight = weight, payFactor = pay, ability = ability,
                abilityPower = power, color = color
            });
        }

        // ---------- сотрудники ----------

        private static void FillEmployees(List<EmployeeDefinition> l)
        {
            l.Add(new EmployeeDefinition
            {
                id = "octavia", role = EmployeeRole.Cashier, requiredShopLevel = 1, hireCost = 150, upgradeBaseCost = 90,
                workPerSecond = 0.55f, workPerLevel = 0.12f, maxLevel = 50, speed = 0f, model = "octavia", color = "#A855F7"
            });
            Loader(l, "bobo", 2, 0f, "#38BDF8");
            E(l, "bubble", EmployeeRole.Cleaner, 3, 16, 0.5f, 0.06f, 2f, "bubble", 0f, "#5EEAD4");
            E(l, "owlbert", EmployeeRole.Manager, 4, 30, 0.25f, 0.08f, 0f, "owlbert", 0f, "#F59E0B");
            E(l, "vjik", EmployeeRole.Courier, 5, 30, 1f, 0f, 3.2f, "vjik", 0f, "#FB7185", 0.3f, 0.03f);
            E(l, "gaechka", EmployeeRole.Mechanic, 8, 30, 0.3f, 0.06f, 2.2f, "gaechka", 0f, "#84CC16");
            E(l, "bip", EmployeeRole.RobotHelper, 9, 35, 0.35f, 0.05f, 2f, "bip", 0f, "#25D9DE", 0f, 0f, 8, 1);
            E(l, "oscar", EmployeeRole.Cashier, 10, 35, 0.55f, 0.12f, 0f, "octavia", 150f, "#22C55E");
            E(l, "zhuzha", EmployeeRole.Drone, 11, 35, 0.5f, 0.05f, 3f, "zhuzha", 0f, "#FFD447", 0.2f, 0.02f);
            Loader(l, "boris", 12, 200f, "#F472B6");
            E(l, "ada", EmployeeRole.Engineer, 14, 40, 0.25f, 0.05f, 1.8f, "ada", 0f, "#F97316", 0.15f, 0.015f);
            E(l, "madam_veil", EmployeeRole.StoreAdmin, 17, 40, 1f, 0f, 1.4f, "madam_veil", 0f, "#C026D3", 0.05f, 0.004f);
            E(l, "dr_flask", EmployeeRole.Scientist, 19, 45, 1f, 0f, 1.7f, "dr_flask", 0f, "#4ADE80", 0.1f, 0.02f);
            E(l, "ophelia", EmployeeRole.Cashier, 20, 45, 0.55f, 0.12f, 0f, "octavia", 60f, "#FB923C");
            E(l, "sofa", EmployeeRole.Manager, 21, 45, 0.25f, 0.08f, 0f, "owlbert", 160f, "#38BDF8");
            E(l, "foam", EmployeeRole.Cleaner, 22, 45, 0.5f, 0.06f, 2f, "bubble", 130f, "#F9A8D4");
            E(l, "phasik", EmployeeRole.Teleporter, 24, 50, 0.12f, 0.04f, 1.2f, "phasik", 0f, "#8B5CF6", 0f, 0f, 20, 2);
            Loader(l, "buba", 27, 100f, "#FACC15");
            E(l, "bop", EmployeeRole.RobotHelper, 30, 50, 0.35f, 0.05f, 2f, "bip", 200f, "#F43F5E", 0f, 0f, 8, 1);
            E(l, "shustrik", EmployeeRole.Courier, 33, 50, 1f, 0f, 3.2f, "vjik", 190f, "#38BDF8", 0.3f, 0.03f);
            E(l, "zhora", EmployeeRole.Drone, 37, 50, 0.5f, 0.05f, 3f, "zhuzha", 180f, "#A855F7", 0.2f, 0.02f);
            Loader(l, "bruno", 45, 290f, "#EF4444");
            E(l, "dr_tube", EmployeeRole.Scientist, 55, 55, 1f, 0f, 1.7f, "dr_flask", 170f, "#EC4899", 0.1f, 0.02f);
            E(l, "orest", EmployeeRole.Cashier, 60, 55, 0.55f, 0.12f, 0f, "octavia", 250f, "#25D9DE");
        }

        private static void Loader(List<EmployeeDefinition> l, string id, int level, float hue, string color)
        {
            E(l, id, EmployeeRole.Loader, level, level == 2 ? 6 : 35, 1f, 0.05f, 1.9f, "bobo", hue, color, 0f, 0f, 8, 2);
        }

        /// <summary>Цена найма и обучения задана в ценах самого дорогого товара своего уровня.</summary>
        private static void E(List<EmployeeDefinition> l, string id, EmployeeRole role, int level, double units, float work, float perLevel,
            float speed, string model, float hue, string color, float bonus = 0f, float bonusPerLevel = 0f, int carry = 0, int carryPerLevel = 0)
        {
            l.Add(new EmployeeDefinition
            {
                id = id, role = role, requiredShopLevel = level, hireCost = Nice(PriceAt(level) * units),
                upgradeBaseCost = Nice(PriceAt(level) * units * 0.35), workPerSecond = work, workPerLevel = perLevel, maxLevel = 50,
                speed = speed, model = model, hue = hue, color = color, bonus = bonus, bonusPerLevel = bonusPerLevel,
                carry = carry, carryPerLevel = carryPerLevel
            });
        }

        // ---------- улучшения ----------

        private static void FillUpgrades(List<UpgradeDefinition> l)
        {
            U(l, "checkout", "checkout", UpgradeEffect.CheckoutSpeed, 1, 60, 100, 1, 0.1, 1, 10, 25);
            U(l, "tap_power", "speed", UpgradeEffect.TapPower, 1, 45, 150, 1, 0.15);
            U(l, "signboard", "decor", UpgradeEffect.CustomerFlow, 1, 100, 60, 1, 0.05, 1, 10, 25);
            U(l, "lighting", "lighting", UpgradeEffect.Patience, 1, 80, 60, 1, 0.05, 1, 5, 15);
            U(l, "storage", "storage", UpgradeEffect.StorageCapacity, 1, 70, 200, 60, 10, 1, 5, 15);
            U(l, "delivery", "delivery", UpgradeEffect.DeliverySpeed, 2, 90, 60, 1, 0.1);
            U(l, "baskets", "basket", UpgradeEffect.ExtraItemChance, 2, 220, 80, 0, 0.04);
            U(l, "combo", "turbo", UpgradeEffect.ComboBonus, 2, 150, 60, 1, 0.05);
            U(l, "turbo", "turbo", UpgradeEffect.TurboDuration, 3, 300, 45, 15, 1);
            U(l, "decor", "decor", UpgradeEffect.Comfort, 3, 600, 50, 0, 0.004, 1, 10, 25);
            U(l, "staff_training", "staff", UpgradeEffect.StaffSpeed, 4, 2500, 100, 1, 0.03);
            U(l, "automation", "automation", UpgradeEffect.Automation, 5, 9000, 100, 1, 0.04);
            U(l, "reputation", "reputation", UpgradeEffect.RareGuests, 6, PriceAt(6) * 15, 75, 1, 0.04);
            U(l, "technology", "technology", UpgradeEffect.ProductPrice, 7, PriceAt(7) * 15, 400, 1, 0.05, 1, 25, 100);
            U(l, "parking", "parking", UpgradeEffect.ExtraCustomers, 8, PriceAt(8) * 40, 12, 0, 1, 1, 4, 8);
            U(l, "self_checkout", "checkout", UpgradeEffect.SelfCheckout, 9, PriceAt(9) * 20, 100, 0, 0.06);
            U(l, "bulk_scan", "speed", UpgradeEffect.BulkScan, 12, PriceAt(12) * 20, 50, 0, 0.02);
            U(l, "teleports", "teleport", UpgradeEffect.WalkSpeed, 16, PriceAt(16) * 25, 50, 1, 0.02, 1, 10, 25);
        }

        private static void U(List<UpgradeDefinition> l, string id, string category, UpgradeEffect effect, int level, double cost,
            int max, double start, double step, params int[] tiers)
        {
            l.Add(new UpgradeDefinition
            {
                id = id, category = category, effect = effect, requiredShopLevel = level, baseCost = cost < 1000 ? cost : Nice(cost),
                maxLevel = max, effectBase = start, effectPerLevel = step, visualTiers = tiers
            });
        }

        // ---------- уровни магазина ----------

        private static void FillShopLevels(List<ShopLevelDefinition> l)
        {
            var titles = new Dictionary<int, string>
            {
                { 1, "garage" }, { 3, "small_store" }, { 5, "night_kiosk" }, { 10, "mini_market" }, { 15, "district_store" },
                { 20, "supermarket" }, { 25, "big_supermarket" }, { 35, "mall" }, { 45, "megamarket" }, { 50, "underground" },
                { 60, "futuristic" }, { 75, "space_store" }, { 90, "corporation" }, { 100, "empire" }
            };
            double[] first = { 0, 400, 6000, 50000, 350000 };
            for (int level = 1; level <= 100; level++)
            {
                string title;
                titles.TryGetValue(level, out title);
                double cost = level <= first.Length ? first[level - 1] : Nice(PriceAt(level) * UnitsFor(level));
                l.Add(new ShopLevelDefinition { level = level, cost = cost, titleKey = title == null ? "" : "shop.stage." + title });
            }
        }

        /// <summary>Во сколько порядков вырастет цена уровня в штуках товара и на сколько уровней растянут этот рост.</summary>
        internal static double UnitsHeight = 7, UnitsLength = 28;

        /// <summary>
        /// Цена уровня в штуках самого нового товара. Сначала растёт быстро, потом всё медленнее:
        /// первые уровни открываются за минуты, сотый — за недели игры. Подобрано симулятором Tools/EconomySim.
        /// </summary>
        private static double UnitsFor(int level)
        {
            return 500d * Math.Pow(10d, UnitsHeight * (1d - Math.Exp((5 - level) / UnitsLength)));
        }

        private static void FillSlots(ShelfConfig cfg)
        {
            int[] levels = { 5, 6, 10, 12, 15, 18, 20, 23, 25, 35, 36, 38, 40, 50, 51, 53, 55, 60, 62, 64, 68 };
            foreach (int level in levels)
                cfg.slots.Add(new ShelfSlotDefinition { cost = Nice(PriceAt(level) * 35), requiredShopLevel = level });
            foreach (int level in new[] { 10, 20, 60 })
                cfg.checkouts.Add(new CheckoutSlotDefinition { cost = Nice(PriceAt(level) * 60), requiredShopLevel = level });
        }

        private static void FillRanks(List<RankDefinition> l)
        {
            AddRank(l, 1, "novice", "#CBD5E1");
            AddRank(l, 5, "seller", "#73FF57");
            AddRank(l, 10, "entrepreneur", "#25D9DE");
            AddRank(l, 20, "manager", "#38BDF8");
            AddRank(l, 30, "businessman", "#8B5CF6");
            AddRank(l, 50, "millionaire", "#A855F7");
            AddRank(l, 75, "magnate", "#FF7AB6");
            AddRank(l, 100, "billionaire", "#FFD447");
            AddRank(l, 150, "trade_emperor", "#FF9F43");
            AddRank(l, 200, "space_magnate", "#38BDF8");
            AddRank(l, 300, "legend", "#FFD447");
            AddRank(l, 400, "galaxy_lord", "#FF4267");
            AddRank(l, 500, "nova_god", "#A855F7");
        }

        private static void AddRank(List<RankDefinition> list, int level, string id, string color)
        {
            list.Add(new RankDefinition { level = level, id = id, color = color });
        }

        // ---------- миры и события ----------

        private static void FillWorlds(List<WorldDefinition> l)
        {
            W(l, 1, "garage", 1, UpgradeEffect.TapPower, 1.2, "#8B5CF6", "zombie");
            W(l, 2, "night_city", 7, UpgradeEffect.CustomerFlow, 1.15, "#6366F1", "vampire");
            W(l, 3, "monster_forest", 16, UpgradeEffect.Patience, 1.25, "#22C55E", "goblin");
            W(l, 4, "underground", 26, UpgradeEffect.StorageCapacity, 1.25, "#D97706", "slime_king");
            W(l, 5, "ice_planet", 36, UpgradeEffect.CheckoutSpeed, 1.2, "#38BDF8", "ice_monster");
            W(l, 6, "volcano_city", 46, UpgradeEffect.StaffSpeed, 1.15, "#F97316", "ancient_dragon");
            W(l, 7, "underwater", 56, UpgradeEffect.WalkSpeed, 1.2, "#14B8A6", "space_whale");
            W(l, 8, "space_station", 66, UpgradeEffect.DeliverySpeed, 1.5, "#818CF8", "huge_robot");
            W(l, 9, "crystal_galaxy", 76, UpgradeEffect.RareGuests, 1.5, "#EC4899", "crystal_titan");
            W(l, 10, "infinity", 88, UpgradeEffect.ProductPrice, 1.25, "#A855F7", "master_of_shops");
        }

        private static void W(List<WorldDefinition> l, int number, string id, int level, UpgradeEffect bonus, double factor, string color, string finale)
        {
            l.Add(new WorldDefinition
            {
                id = id, number = number, requiredShopLevel = level, bonus = bonus, bonusFactor = factor, color = color, finale = finale
            });
        }

        private static void FillEvents(List<EventDefinition> l)
        {
            V(l, 1, "zombie_invasion", 45, 2, 1f, 1, "#73FF57");
            V(l, 2, "golden_minute", 60, 2, 1f, 0, "#FFD447");
            V(l, 3, "giant_customer", 40, 4, 0.7f, 0, "#A855F7");
            V(l, 4, "gravity_glitch", 40, 6, 0.8f, 5, "#38BDF8");
            V(l, 5, "portal", 50, 7, 0.9f, 7, "#8B5CF6");
            V(l, 6, "night_sale", 60, 5, 1f, 2, "#6366F1");
            V(l, 7, "robot_riot", 60, 9, 0.8f, 4, "#EF4444");
            V(l, 8, "space_delivery", 45, 5, 0.9f, 8, "#25D9DE");
            V(l, 9, "golden_customer", 60, 3, 0.8f, 0, "#FBBF24");
            V(l, 10, "crystal_rain", 25, 3, 0.7f, 9, "#22D3EE");
            V(l, 11, "dragon_day", 60, 28, 0.8f, 6, "#DC2626");
            V(l, 12, "reverse_reality", 45, 12, 0.8f, 7, "#EC4899");
            V(l, 13, "black_hole", 50, 15, 0.7f, 10, "#4C1D95");
            V(l, 14, "giants_shop", 50, 10, 0.8f, 0, "#F97316");
            V(l, 15, "monster_festival", 75, 8, 0.8f, 3, "#F472B6");
        }

        private static void V(List<EventDefinition> l, int number, string id, float seconds, int level, float weight, int world, string color)
        {
            l.Add(new EventDefinition
            {
                id = id, number = number, duration = seconds, requiredShopLevel = level, weight = weight, world = world, color = color
            });
        }

        // ---------- задания и достижения ----------

        private static void FillQuests(List<QuestDefinition> l)
        {
            Q(l, QuestPeriod.Daily, "d_sell", Metric.Sold, 80, 0.12, 1, 3);
            Q(l, QuestPeriod.Daily, "d_serve", Metric.Served, 25, 0.06, 1, 3);
            Q(l, QuestPeriod.Daily, "d_earn", Metric.Earned, 300, 0, 1, 3, true);
            Q(l, QuestPeriod.Daily, "d_shelves", Metric.ShelfUpgrades, 5, 0.02, 1, 3);
            Q(l, QuestPeriod.Daily, "d_upgrades", Metric.Upgrades, 5, 0.03, 1, 3);
            Q(l, QuestPeriod.Daily, "d_taps", Metric.Taps, 150, 0, 1, 3);
            Q(l, QuestPeriod.Daily, "d_combo", Metric.ComboSteps, 6, 0, 1, 3);
            Q(l, QuestPeriod.Daily, "d_turbo", Metric.Turbo, 1, 0, 2, 4);
            Q(l, QuestPeriod.Daily, "d_stars", Metric.FiveStars, 10, 0.05, 1, 4);
            Q(l, QuestPeriod.Daily, "d_litter", Metric.Litter, 8, 0, 3, 3);
            Q(l, QuestPeriod.Daily, "d_event", Metric.Events, 1, 0, 3, 5);
            Q(l, QuestPeriod.Daily, "d_orders", Metric.Deliveries, 8, 0.03, 2, 3);
            Q(l, QuestPeriod.Daily, "d_rare", Metric.RareGuests, 1, 0, 11, 6);
            Q(l, QuestPeriod.Daily, "d_restock", Metric.Restocks, 10, 0.03, 1, 3);

            Q(l, QuestPeriod.Weekly, "w_sell", Metric.Sold, 700, 0.15, 1, 12);
            Q(l, QuestPeriod.Weekly, "w_serve", Metric.Served, 250, 0.08, 1, 12);
            Q(l, QuestPeriod.Weekly, "w_earn", Metric.Earned, 3000, 0, 1, 12, true);
            Q(l, QuestPeriod.Weekly, "w_events", Metric.Events, 8, 0, 3, 15);
            Q(l, QuestPeriod.Weekly, "w_shop", Metric.ShopUpgrades, 2, 0, 1, 15);
            Q(l, QuestPeriod.Weekly, "w_upgrades", Metric.Upgrades, 40, 0.03, 1, 12);
            Q(l, QuestPeriod.Weekly, "w_turbo", Metric.Turbo, 6, 0, 2, 12);
            Q(l, QuestPeriod.Weekly, "w_stars", Metric.FiveStars, 120, 0.05, 1, 15);
            Q(l, QuestPeriod.Weekly, "w_rare", Metric.RareGuests, 8, 0, 11, 18);

            // В каждом мире — три общих задания и одно особое; затем приходит великан.
            string[] special =
            {
                Metric.Litter, Metric.ComboSteps, Metric.FiveStars, Metric.ShelfUpgrades, Metric.Restocks,
                Metric.Turbo, Metric.FloorCoins, Metric.Deliveries, Metric.RareGuests, Metric.LegendaryGuests
            };
            double[] amount = { 10, 40, 60, 25, 80, 5, 30, 60, 12, 3 };
            for (int w = 1; w <= 10; w++)
            {
                W(l, w, "sell", Metric.SpecialSold, 60 + 40 * w);
                W(l, w, "serve", Metric.Served, 40 + 20 * w);
                W(l, w, "event", Metric.Events, 2);
                W(l, w, "special", special[w - 1], amount[w - 1]);
            }
        }

        private static void Q(List<QuestDefinition> l, QuestPeriod period, string id, string metric, double target, double growth,
            int level, int crystals, bool profit = false)
        {
            bool weekly = period == QuestPeriod.Weekly;
            l.Add(new QuestDefinition
            {
                id = id, period = period, metric = metric, target = target, growth = growth, requiredShopLevel = level,
                crystals = crystals, inSecondsOfProfit = profit, xp = weekly ? 250 : 60, coinSeconds = weekly ? 150 : 30
            });
        }

        private static void W(List<QuestDefinition> l, int world, string id, string metric, double target)
        {
            l.Add(new QuestDefinition
            {
                id = "world" + world + "_" + id, period = QuestPeriod.World, metric = metric, target = target, world = world,
                crystals = 5, xp = 150, coinSeconds = 60
            });
        }

        private static void FillAchievements(List<AchievementDefinition> l)
        {
            A(l, Metric.Sold, 1, 100, 1000, 10000, 100000, 1000000);
            A(l, Metric.Served, 1, 100, 1000, 10000, 100000);
            A(l, Metric.Earned, 1e3, 1e6, 1e9, 1e12, 1e15, 1e18, 1e21, 1e24, 1e27, 1e30, 1e33);
            A(l, Metric.Taps, 100, 1000, 10000, 100000);
            A(l, Metric.BestCombo, 5, 10, 20, 30, 50, 100);
            A(l, Metric.Turbo, 1, 10, 50, 250, 1000);
            A(l, Metric.ShopLevel, 3, 5, 10, 15, 20, 25, 35, 50, 60, 75, 90, 100);
            A(l, Metric.ProfileLevel, 5, 10, 20, 30, 50, 75, 100, 150, 200, 300, 400, 500);
            A(l, Metric.ProductsOpen, 5, 10, 20, 30, 40, 50);
            A(l, Metric.GuestsMet, 5, 10, 20, 30, 40, 50);
            A(l, Metric.LegendaryGuests, 1, 10, 50);
            A(l, Metric.MythicGuests, 1, 10);
            A(l, Metric.SecretGuests, 1, 5, 20);
            A(l, Metric.Hired, 1, 5, 10, 15, 20, 24);
            A(l, Metric.WorldsOpen, 2, 3, 5, 7, 10);
            A(l, Metric.WorldsDone, 1, 5, 10);
            A(l, Metric.Events, 1, 10, 50, 200, 1000);
            A(l, Metric.EventKinds, 5, 10, 15);
            A(l, Metric.Giants, 1, 10, 50);
            A(l, Metric.Litter, 10, 100, 1000);
            A(l, Metric.Repairs, 1, 25, 100);
            A(l, Metric.Restocks, 10, 100, 1000, 10000);
            A(l, Metric.Deliveries, 10, 100, 1000, 10000);
            A(l, Metric.FiveStars, 10, 100, 1000, 10000);
            A(l, Metric.Upgrades, 10, 100, 1000, 5000);
            A(l, Metric.MaxShelf, 10, 25, 50, 100);
            A(l, Metric.Quests, 1, 10, 50, 200, 1000);
            A(l, Metric.Eggs, 1, 5, 10, 20);
            A(l, Metric.Looks, 5, 15, 30, 50);
            A(l, Metric.DecorPlaced, 1, 5, 15);
            A(l, Metric.Prestiges, 1, 3, 10);
            A(l, Metric.DailyGifts, 1, 7, 30, 100);
            A(l, Metric.PlayHours, 1, 10, 50, 100);
            A(l, Metric.Photos, 1, 10, 50);
        }

        private static void A(List<AchievementDefinition> l, string metric, params double[] targets)
        {
            for (int i = 0; i < targets.Length; i++)
                l.Add(new AchievementDefinition { metric = metric, tier = i + 1, target = targets[i], crystals = i == 0 ? 1 : 3 * i });
        }

        // ---------- облики и украшения ----------

        private static void FillCosmetics(List<CosmeticDefinition> l)
        {
            // Облики Байта: цвет корпуса, цвет экрана и аксессуар.
            Look(l, "byte_classic", Rarity.Common, 0, "#8B5CF6", "#73FF57", "");
            Look(l, "byte_shades", Rarity.Uncommon, 0, "#8B5CF6", "#73FF57", "shades");
            Look(l, "byte_mint", Rarity.Common, 40, "#2DD4BF", "#F0FDFA", "bow");
            Look(l, "byte_pink", Rarity.Common, 40, "#F472B6", "#FFE4F1", "bow");
            Look(l, "byte_sky", Rarity.Common, 40, "#38BDF8", "#E0F2FE", "cap");
            Look(l, "byte_chef", Rarity.Uncommon, 80, "#F8FAFC", "#FF9F43", "chef");
            Look(l, "byte_detective", Rarity.Uncommon, 80, "#A16207", "#FDE68A", "detective");
            Look(l, "byte_party", Rarity.Uncommon, 80, "#F43F5E", "#FDE047", "party");
            Look(l, "byte_space", Rarity.Rare, 0, "#E2E8F0", "#38BDF8", "helmet");
            Look(l, "byte_pirate", Rarity.Rare, 150, "#475569", "#FBBF24", "pirate");
            Look(l, "byte_wizard", Rarity.Rare, 150, "#4F46E5", "#C4B5FD", "wizard");
            Look(l, "byte_ninja", Rarity.Rare, 150, "#1E293B", "#FF4267", "ninja");
            Look(l, "byte_ice", Rarity.Rare, 150, "#7DD3FC", "#FFFFFF", "earmuffs");
            Look(l, "byte_lava", Rarity.Rare, 150, "#DC2626", "#FFB020", "horns");
            Look(l, "byte_knight", Rarity.Epic, 250, "#94A3B8", "#25D9DE", "crest");
            Look(l, "byte_king", Rarity.Epic, 300, "#B91C1C", "#FFD447", "crown");
            Look(l, "byte_golden", Rarity.Epic, 0, "#FBBF24", "#FFFBEB", "");
            Look(l, "byte_winter", Rarity.Rare, 120, "#22C55E", "#FFFFFF", "santa");
            Look(l, "byte_pumpkin", Rarity.Rare, 120, "#F97316", "#FDE047", "pumpkin");
            Look(l, "byte_dragon", Rarity.Epic, 0, "#991B1B", "#FF9F43", "horns");
            Look(l, "byte_cyber", Rarity.Epic, 0, "#0F172A", "#22D3EE", "visor");
            Look(l, "byte_galaxy", Rarity.Epic, 0, "#312E81", "#F0ABFC", "halo");
            Look(l, "byte_retro", Rarity.Uncommon, 80, "#D6B98C", "#7CFFB2", "aerial");
            Look(l, "byte_neon", Rarity.Rare, 120, "#0F0F1F", "#FF4FD8", "neon");
            Look(l, "byte_mech", Rarity.Rare, 150, "#B7793E", "#FFD27A", "gear");
            Look(l, "byte_ghost", Rarity.Rare, 150, "#E9E4FF", "#8B5CF6", "ghost");
            Look(l, "byte_crystal", Rarity.Epic, 220, "#67E8F9", "#FFFFFF", "crystals");
            Look(l, "byte_holo", Rarity.Epic, 250, "#38BDF8", "#F0ABFC", "holo");
            Look(l, "byte_rainbow", Rarity.Epic, 300, "#FF4267", "#FFFFFF", "rainbow");
            Look(l, "byte_vip", Rarity.Legendary, 0, "#111827", "#FFD447", "tophat");
            Look(l, "byte_ultimate", Rarity.Legendary, 0, "#7C3AED", "#FFD447", "crown");
            Look(l, "byte_void", Rarity.Mythic, 0, "#1E1B4B", "#C026D3", "horns");
            Look(l, "byte_legend", Rarity.Legendary, 0, "#0EA5E9", "#FFD447", "halo");
            Look(l, "byte_secret", Rarity.Secret, 0, "#000000", "#FFFFFF", "party");
            Look(l, "byte_nova_god", Rarity.Mythic, 0, "#FFFFFF", "#A855F7", "crown");

            S(l, CosmeticKind.Floor, "floor_standard", Rarity.Common, 0, 0, "", "", "standard");
            S(l, CosmeticKind.Floor, "floor_wood", Rarity.Common, 0, 60, "#B7793E", "#8A5527", "planks");
            S(l, CosmeticKind.Floor, "floor_checker", Rarity.Common, 0, 80, "#F8FAFC", "#1F2937", "checker");
            S(l, CosmeticKind.Floor, "floor_candy", Rarity.Uncommon, 60, 0, "#FBCFE8", "#F472B6", "checker");
            S(l, CosmeticKind.Floor, "floor_marble", Rarity.Rare, 120, 0, "#F1F5F9", "#CBD5E1", "tiles");
            S(l, CosmeticKind.Floor, "floor_neon", Rarity.Rare, 150, 0, "#1E1B4B", "#A855F7", "grid");
            S(l, CosmeticKind.Floor, "floor_ice", Rarity.Rare, 0, 0, "#CDEBFF", "#8CCBF5", "tiles");
            S(l, CosmeticKind.Floor, "floor_stars", Rarity.Epic, 0, 0, "#0B1026", "#C4B5FD", "stars");
            S(l, CosmeticKind.Floor, "floor_gold", Rarity.Legendary, 0, 0, "#F6C343", "#B77F12", "tiles");
            S(l, CosmeticKind.Floor, "floor_void", Rarity.Mythic, 0, 0, "#0B0618", "#7C3AED", "grid");

            S(l, CosmeticKind.Wall, "wall_standard", Rarity.Common, 0, 0, "", "", "standard");
            S(l, CosmeticKind.Wall, "wall_brick", Rarity.Common, 0, 60, "#B4533C", "#8A3A28", "brick");
            S(l, CosmeticKind.Wall, "wall_mint", Rarity.Common, 0, 80, "#A7F3D0", "#34D399", "panels");
            S(l, CosmeticKind.Wall, "wall_night", Rarity.Uncommon, 60, 0, "#1E1B4B", "#6366F1", "stars");
            S(l, CosmeticKind.Wall, "wall_candy", Rarity.Uncommon, 60, 0, "#FDE2EF", "#F472B6", "stripes");
            S(l, CosmeticKind.Wall, "wall_frost", Rarity.Rare, 0, 0, "#E0F2FE", "#7DD3FC", "panels");
            S(l, CosmeticKind.Wall, "wall_cyber", Rarity.Epic, 0, 0, "#0F172A", "#22D3EE", "circuit");
            S(l, CosmeticKind.Wall, "wall_gold", Rarity.Legendary, 0, 0, "#F6C343", "#FFF1C2", "panels");
            S(l, CosmeticKind.Wall, "wall_dragon", Rarity.Epic, 0, 0, "#7F1D1D", "#F97316", "scales");
            S(l, CosmeticKind.Wall, "wall_void", Rarity.Mythic, 0, 0, "#120A2A", "#A855F7", "circuit");

            S(l, CosmeticKind.Lighting, "light_standard", Rarity.Common, 0, 0, "", "", "");
            S(l, CosmeticKind.Lighting, "light_warm", Rarity.Common, 0, 50, "#FFD9A0", "#FFB45A", "");
            S(l, CosmeticKind.Lighting, "light_moon", Rarity.Uncommon, 50, 0, "#A9C7FF", "#5B7CFF", "");
            S(l, CosmeticKind.Lighting, "light_neon", Rarity.Rare, 90, 0, "#E9A6FF", "#7C3AED", "");
            S(l, CosmeticKind.Lighting, "light_disco", Rarity.Epic, 200, 0, "#FF7AB6", "#25D9DE", "disco");
            S(l, CosmeticKind.Lighting, "light_fire", Rarity.Epic, 0, 0, "#FF9A4A", "#E11D48", "");
            S(l, CosmeticKind.Lighting, "light_void", Rarity.Mythic, 0, 0, "#B794FF", "#4C1D95", "");

            S(l, CosmeticKind.Sign, "sign_standard", Rarity.Common, 0, 0, "", "", "");
            S(l, CosmeticKind.Sign, "sign_neon", Rarity.Rare, 0, 0, "#A855F7", "#25D9DE", "");
            S(l, CosmeticKind.Sign, "sign_special", Rarity.Epic, 0, 0, "#FF7AB6", "#FFD447", "");
            S(l, CosmeticKind.Sign, "sign_vip", Rarity.Legendary, 0, 0, "#FFD447", "#FFFFFF", "");
            S(l, CosmeticKind.Sign, "sign_holo", Rarity.Epic, 0, 0, "#22D3EE", "#F0ABFC", "");
            S(l, CosmeticKind.Sign, "sign_dragon", Rarity.Epic, 0, 0, "#EF4444", "#FFB020", "");
            S(l, CosmeticKind.Sign, "sign_legend", Rarity.Legendary, 0, 0, "#0EA5E9", "#FFD447", "");

            S(l, CosmeticKind.Checkout, "checkout_standard", Rarity.Common, 0, 0, "", "", "");
            S(l, CosmeticKind.Checkout, "checkout_special", Rarity.Rare, 0, 0, "#25D9DE", "#F8FAFC", "");
            S(l, CosmeticKind.Checkout, "checkout_violet", Rarity.Rare, 0, 0, "#8B5CF6", "#F0ABFC", "");
            S(l, CosmeticKind.Checkout, "checkout_party", Rarity.Epic, 0, 0, "#F43F5E", "#FDE047", "");
            S(l, CosmeticKind.Checkout, "checkout_golden", Rarity.Legendary, 0, 0, "#FBBF24", "#FFF7D6", "");
            S(l, CosmeticKind.Checkout, "checkout_legend", Rarity.Legendary, 0, 0, "#0EA5E9", "#FFD447", "");

            S(l, CosmeticKind.Furniture, "shelves_standard", Rarity.Common, 0, 0, "", "", "");
            S(l, CosmeticKind.Furniture, "shelves_special", Rarity.Uncommon, 0, 0, "#34D399", "#FFFFFF", "");
            S(l, CosmeticKind.Furniture, "shelves_neon", Rarity.Rare, 0, 0, "#A855F7", "#25D9DE", "glow");
            S(l, CosmeticKind.Furniture, "shelves_space", Rarity.Epic, 0, 0, "#3730A3", "#C4B5FD", "glow");
            S(l, CosmeticKind.Furniture, "shelves_golden", Rarity.Legendary, 0, 0, "#FBBF24", "#FFF7D6", "");
            S(l, CosmeticKind.Furniture, "shelves_robot", Rarity.Epic, 0, 0, "#64748B", "#22D3EE", "glow");
            S(l, CosmeticKind.Furniture, "shelves_dragon", Rarity.Epic, 0, 0, "#991B1B", "#FF9F43", "");
            S(l, CosmeticKind.Furniture, "shelves_void", Rarity.Mythic, 0, 0, "#2E1065", "#C026D3", "glow");

            S(l, CosmeticKind.SaleEffect, "sale_standard", Rarity.Common, 0, 0, "#FFD447", "", "coins");
            S(l, CosmeticKind.SaleEffect, "sale_hearts", Rarity.Uncommon, 60, 0, "#FF4267", "", "hearts");
            S(l, CosmeticKind.SaleEffect, "sale_stars", Rarity.Rare, 0, 0, "#C4B5FD", "", "stars");
            S(l, CosmeticKind.SaleEffect, "sale_snow", Rarity.Rare, 0, 0, "#BAE6FD", "", "snow");
            S(l, CosmeticKind.SaleEffect, "sale_confetti", Rarity.Epic, 0, 0, "#F43F5E", "", "confetti");
            S(l, CosmeticKind.SaleEffect, "sale_gold", Rarity.Legendary, 0, 0, "#FFD447", "", "gold");
            S(l, CosmeticKind.SaleEffect, "sale_galaxy", Rarity.Epic, 0, 0, "#A855F7", "", "galaxy");
            S(l, CosmeticKind.SaleEffect, "sale_fire", Rarity.Epic, 0, 0, "#F97316", "", "fire");
            S(l, CosmeticKind.SaleEffect, "sale_void", Rarity.Mythic, 0, 0, "#7C3AED", "", "void");

            S(l, CosmeticKind.Frame, "frame_standard", Rarity.Common, 0, 0, "#8B5CF6", "", "");
            S(l, CosmeticKind.Frame, "frame_neon", Rarity.Rare, 90, 0, "#25D9DE", "", "");
            S(l, CosmeticKind.Frame, "frame_vip", Rarity.Legendary, 0, 0, "#FFD447", "", "");
            S(l, CosmeticKind.Frame, "frame_galaxy", Rarity.Epic, 0, 0, "#A855F7", "", "");
            S(l, CosmeticKind.Frame, "frame_nova_god", Rarity.Mythic, 0, 0, "#FFFFFF", "", "");

            S(l, CosmeticKind.Title, "title_none", Rarity.Common, 0, 0, "#CBD5E1", "", "");
            S(l, CosmeticKind.Title, "title_legend", Rarity.Legendary, 0, 0, "#FFD447", "", "");
            S(l, CosmeticKind.Title, "title_vip", Rarity.Legendary, 0, 0, "#FFD447", "", "");
            S(l, CosmeticKind.Title, "title_monster_friend", Rarity.Epic, 0, 0, "#73FF57", "", "");
            S(l, CosmeticKind.Title, "title_battery", Rarity.Rare, 0, 0, "#73FF57", "", "");
            S(l, CosmeticKind.Title, "title_dragon_tamer", Rarity.Epic, 0, 0, "#FF9F43", "", "");
            S(l, CosmeticKind.Title, "title_nova_god", Rarity.Mythic, 0, 0, "#F0ABFC", "", "");

            S(l, CosmeticKind.Cart, "cart_standard", Rarity.Common, 0, 0, "#94A3B8", "", "");
            S(l, CosmeticKind.Cart, "cart_golden", Rarity.Legendary, 0, 0, "#FBBF24", "", "");

            S(l, CosmeticKind.Sticker, "sticker_none", Rarity.Common, 0, 0, "#94A3B8", "", "");
            S(l, CosmeticKind.Sticker, "sticker_nova", Rarity.Epic, 0, 0, "#A855F7", "#FFD447", "star");
        }

        private static void Look(List<CosmeticDefinition> l, string id, Rarity rarity, int crystals, string body, string screen, string accessory)
        {
            l.Add(new CosmeticDefinition
            {
                id = id, kind = CosmeticKind.ByteLook, rarity = rarity, crystals = crystals, color = body, color2 = screen, style = accessory,
                duplicate = 25 + 25 * (int)rarity
            });
        }

        private static void S(List<CosmeticDefinition> l, CosmeticKind kind, string id, Rarity rarity, int crystals, double units,
            string color, string color2, string style)
        {
            l.Add(new CosmeticDefinition
            {
                id = id, kind = kind, rarity = rarity, crystals = crystals, units = units, color = color, color2 = color2, style = style,
                duplicate = 20 + 20 * (int)rarity
            });
        }

        private static void FillDecor(List<DecorDefinition> l)
        {
            D(l, "plant", Rarity.Common, 0, 12, 2, 0.7f, 0.7f, 0.008f, 6);
            D(l, "bench_soft", Rarity.Common, 0, 25, 3, 1.4f, 0.6f, 0.012f, 4);
            D(l, "gumball", Rarity.Common, 0, 40, 5, 0.7f, 0.7f, 0.012f, 3);
            D(l, "balloons", Rarity.Uncommon, 0, 50, 7, 0.7f, 0.7f, 0.014f, 4);
            D(l, "arcade", Rarity.Uncommon, 0, 70, 9, 0.9f, 0.9f, 0.018f, 3);
            D(l, "aquarium", Rarity.Uncommon, 0, 90, 12, 1.4f, 0.7f, 0.02f, 2);
            D(l, "jukebox", Rarity.Rare, 60, 0, 1, 0.9f, 0.7f, 0.022f, 2);
            D(l, "neon_flamingo", Rarity.Rare, 60, 0, 1, 0.8f, 0.7f, 0.02f, 4);
            D(l, "fountain", Rarity.Rare, 0, 150, 18, 1.4f, 1.4f, 0.03f, 1);
            D(l, "byte_statue", Rarity.Epic, 120, 0, 1, 0.9f, 0.9f, 0.03f, 2);
            D(l, "robot_dog", Rarity.Rare, 80, 0, 1, 0.8f, 0.8f, 0.02f, 2);
            D(l, "rocket", Rarity.Epic, 0, 220, 24, 0.9f, 0.9f, 0.03f, 2);
            D(l, "crystals", Rarity.Epic, 0, 0, 1, 0.9f, 0.9f, 0.03f, 3);
            D(l, "dragon_egg", Rarity.Epic, 0, 0, 1, 0.8f, 0.8f, 0.03f, 1);
            D(l, "golden_cart", Rarity.Legendary, 0, 0, 1, 1f, 0.8f, 0.035f, 2);
            D(l, "nova_star", Rarity.Legendary, 0, 0, 1, 0.9f, 0.9f, 0.04f, 1);
        }

        private static void D(List<DecorDefinition> l, string id, Rarity rarity, int crystals, double units, int level, float w, float d,
            float comfort, int max)
        {
            l.Add(new DecorDefinition
            {
                id = id, rarity = rarity, crystals = crystals, units = units, requiredShopLevel = level, width = w, depth = d,
                comfort = comfort, maxCount = max, duplicate = 15 + 15 * (int)rarity
            });
        }

        // ---------- дорожка уровней, календарь, сезоны ----------

        private static void FillLevelRoad(List<RewardStep> l)
        {
            var special = new Dictionary<int, RewardItem[]>
            {
                { 5, new[] { RewardItem.Crystals(25) } },
                { 10, new[] { RewardItem.Look("shelves_special"), RewardItem.Crystals(10) } },
                { 15, new[] { RewardItem.Decor("gumball") } },
                { 20, new[] { RewardItem.Crystals(100) } },
                { 25, new[] { RewardItem.Look("sale_stars") } },
                { 30, new[] { RewardItem.Look("byte_knight") } },
                { 40, new[] { RewardItem.Decor("crystals"), RewardItem.Crystals(20) } },
                { 50, new[] { RewardItem.Look("checkout_golden") } },
                { 60, new[] { RewardItem.Decor("byte_statue") } },
                { 75, new[] { RewardItem.Crystals(250) } },
                { 90, new[] { RewardItem.Look("light_disco") } },
                { 100, new[] { RewardItem.Look("wall_gold"), RewardItem.Look("floor_gold"), RewardItem.Crystals(100) } },
                { 125, new[] { RewardItem.Look("sale_galaxy") } },
                { 150, new[] { RewardItem.Crystals(500) } },
                { 175, new[] { RewardItem.Decor("golden_cart") } },
                { 200, new[] { RewardItem.Look("shelves_space"), RewardItem.Decor("rocket") } },
                { 250, new[] { RewardItem.Look("frame_galaxy"), RewardItem.Crystals(200) } },
                { 300, new[] { RewardItem.Look("byte_secret") } },
                { 350, new[] { RewardItem.Decor("nova_star"), RewardItem.Crystals(200) } },
                { 400, new[] { RewardItem.Crystals(1000) } },
                { 450, new[] { RewardItem.Look("sale_void"), RewardItem.Crystals(300) } },
                {
                    500, new[]
                    {
                        RewardItem.Look("byte_nova_god"), RewardItem.Look("frame_nova_god"), RewardItem.Look("title_nova_god"),
                        RewardItem.Crystals(2000)
                    }
                }
            };
            string[] guests = { "vampire", "alien", "dragon", "witch", "diamond_golem", "golden_monster", "space_whale", "time_lord" };
            for (int level = 2; level <= 500; level++)
            {
                var step = new RewardStep { number = level };
                RewardItem[] fixedRewards;
                if (special.TryGetValue(level, out fixedRewards)) step.rewards.AddRange(fixedRewards);
                else if (level % 25 == 0) step.rewards.Add(RewardItem.Guest(guests[level / 25 % guests.Length]));
                else if (level % 10 == 0) step.rewards.Add(RewardItem.Crystals(10 + level / 10));
                else if (level % 5 == 0) step.rewards.Add(RewardItem.Boost(level % 15 == 0 ? RewardKind.StaffBoost : RewardKind.MoneyBoost, 300));
                else if (level % 3 == 0) step.rewards.Add(RewardItem.Reputation(5 + level / 5));
                else step.rewards.Add(RewardItem.Coins(50 * level, 30));
                l.Add(step);
            }
        }

        private static void FillCalendar(List<RewardStep> l)
        {
            Day(l, RewardItem.Coins(1000, 60));
            Day(l, RewardItem.Crystals(25));
            Day(l, RewardItem.Coins(5000, 120));
            Day(l, RewardItem.Crystals(50));
            Day(l, RewardItem.Look("byte_party"));
            Day(l, RewardItem.Crystals(100));
            Day(l, RewardItem.Look("byte_golden"), RewardItem.Crystals(150));
            Day(l, RewardItem.Coins(10000, 180));
            Day(l, RewardItem.Crystals(25));
            Day(l, RewardItem.Look("checkout_special"));
            Day(l, RewardItem.Coins(15000, 240));
            Day(l, RewardItem.Crystals(75));
            Day(l, RewardItem.Look("shelves_neon"));
            Day(l, RewardItem.Guest("golden_monster"));
            Day(l, RewardItem.Coins(25000, 300));
            Day(l, RewardItem.Crystals(100));
            Day(l, RewardItem.Look("sign_special"));
            Day(l, RewardItem.Coins(50000, 360));
            Day(l, RewardItem.Crystals(150));
            Day(l, RewardItem.Look("byte_space"));
            Day(l, RewardItem.Decor("crystals"));
            Day(l, RewardItem.Coins(75000, 420));
            Day(l, RewardItem.Crystals(100));
            Day(l, RewardItem.Look("shelves_golden"));
            Day(l, RewardItem.Coins(100000, 480));
            Day(l, RewardItem.Crystals(200));
            Day(l, RewardItem.Look("sale_hearts"));
            Day(l, RewardItem.Guest("space_cat"));
            Day(l, RewardItem.Crystals(250));
            Day(l, RewardItem.Crystals(500), RewardItem.Look("checkout_legend"), RewardItem.Look("byte_legend"),
                RewardItem.Look("sign_legend"), RewardItem.Look("title_legend"));
        }

        private static void Day(List<RewardStep> l, params RewardItem[] rewards)
        {
            var step = new RewardStep { number = l.Count + 1 };
            step.rewards.AddRange(rewards);
            l.Add(step);
        }

        private static void FillSeasons(List<SeasonDefinition> l)
        {
            Season(l, "winter", "#7DD3FC", "#FFFFFF", "byte_winter", "light_moon", "snowman", "ice_monster");
            Season(l, "dragon", "#EF4444", "#FFB020", "byte_dragon", "sign_dragon", "dragon", "fire_monster");
            Season(l, "cyber", "#22D3EE", "#A855F7", "byte_ninja", "sign_holo", "robot", "huge_robot");
            Season(l, "ocean", "#14B8A6", "#38BDF8", "byte_pirate", "floor_marble", "slime", "space_pirate");
            Season(l, "galaxy", "#8B5CF6", "#F0ABFC", "byte_galaxy", "floor_stars", "little_alien", "space_tourist");
            Season(l, "monster_festival", "#F97316", "#A3E635", "byte_pumpkin", "light_disco", "zombie", "witch");
            Season(l, "glitch", "#F0ABFC", "#22D3EE", "byte_wizard", "light_neon", "electric_slime", "reality_glitch");
        }

        private static void Season(List<SeasonDefinition> l, string id, string color, string color2, string byteLook, string look, params string[] guests)
        {
            var s = new SeasonDefinition { id = id, color = color, color2 = color2, guests = guests };
            Step(s, RewardItem.Crystals(10));
            Step(s, RewardItem.Coins(2000, 180));
            Step(s, RewardItem.Boost(RewardKind.MoneyBoost, 600));
            Step(s, RewardItem.Crystals(20));
            Step(s, RewardItem.Look(look));
            Step(s, RewardItem.Guest(guests[guests.Length - 1]));
            Step(s, RewardItem.Crystals(40));
            Step(s, RewardItem.Boost(RewardKind.StaffBoost, 900));
            Step(s, RewardItem.Crystals(60));
            Step(s, RewardItem.Look(byteLook), RewardItem.Crystals(50));
            l.Add(s);
        }

        private static void Step(SeasonDefinition s, params RewardItem[] rewards)
        {
            var step = new RewardStep { number = s.road.Count + 1 };
            step.rewards.AddRange(rewards);
            s.road.Add(step);
        }

        // ---------- пасхалки ----------

        private static void FillEggs(List<EggDefinition> l)
        {
            Egg(l, "byte_shades", RewardItem.Look("byte_shades"));
            Egg(l, "byte_dance", RewardItem.Crystals(10));
            Egg(l, "byte_enough", RewardItem.Crystals(15), RewardItem.Reputation(10));
            Egg(l, "battery_robot", RewardItem.Look("title_battery"), RewardItem.Guest("huge_robot"));
            Egg(l, "one_product", RewardItem.Crystals(20), RewardItem.Guest("upside_down"));
            Egg(l, "secret_department", RewardItem.Decor("neon_flamingo"), RewardItem.Crystals(10));
            Egg(l, "sold_404", RewardItem.Crystals(4), RewardItem.Guest("unknown_404"));
            Egg(l, "ice_king", RewardItem.Look("byte_ice"), RewardItem.Guest("ice_monster"));
            Egg(l, "all_customers", RewardItem.Look("title_monster_friend"), RewardItem.Crystals(200));
            Egg(l, "golden_store", RewardItem.Look("sale_gold"), RewardItem.Guest("golden_monster"));
            Egg(l, "violet_store", RewardItem.Look("light_neon"));
            Egg(l, "hidden_button", RewardItem.Look("floor_candy"));
            Egg(l, "ten_signs", RewardItem.Look("sign_neon"));
            Egg(l, "storage_room", RewardItem.Decor("jukebox"));
            Egg(l, "space_cat", RewardItem.Crystals(25), RewardItem.Guest("space_cat"));
            Egg(l, "three_dragons", RewardItem.Look("title_dragon_tamer"));
            Egg(l, "battery_store", RewardItem.Look("byte_space"));
            Egg(l, "decor_combo", RewardItem.Look("wall_night"));
            Egg(l, "byte_mode", RewardItem.Look("byte_ninja"));
            Egg(l, "nova_dimension", RewardItem.Look("byte_secret"), RewardItem.Crystals(100));
        }

        private static void Egg(List<EggDefinition> l, string id, params RewardItem[] rewards)
        {
            var egg = new EggDefinition { id = id, number = l.Count + 1 };
            egg.rewards.AddRange(rewards);
            l.Add(egg);
        }

        // ---------- премиальный магазин и наборы за кристаллы ----------

        private static void FillStore(List<StoreItemDefinition> l)
        {
            Buy(l, "vip_permanent", StoreSection.Permanent, 149, "vip", RewardItem.Look("byte_vip"), RewardItem.Look("sign_vip"),
                RewardItem.Look("frame_vip"), RewardItem.Look("title_vip"), RewardItem.Look("sale_gold"));
            Buy(l, "double_money_permanent", StoreSection.Permanent, 99, "double_money");
            Buy(l, "double_xp_permanent", StoreSection.Permanent, 79, "double_xp");
            Buy(l, "nova_ultimate_bundle", StoreSection.Bundles, 249, "vip double_money double_xp", RewardItem.Look("byte_ultimate"),
                RewardItem.Look("byte_vip"), RewardItem.Look("sign_vip"), RewardItem.Look("frame_vip"), RewardItem.Look("title_vip"),
                RewardItem.Look("sale_gold"));
            Buy(l, "golden_checkout", StoreSection.Looks, 19, "", RewardItem.Look("checkout_golden"));
            Buy(l, "neon_furniture", StoreSection.Looks, 39, "", RewardItem.Look("shelves_neon"), RewardItem.Look("floor_neon"));
            Buy(l, "cyber_byte", StoreSection.Looks, 49, "", RewardItem.Look("byte_cyber"));
            Buy(l, "galaxy_decoration", StoreSection.Looks, 69, "", RewardItem.Look("floor_stars"), RewardItem.Look("wall_night"),
                RewardItem.Look("shelves_space"));
            Buy(l, "vip_design", StoreSection.Looks, 99, "", RewardItem.Look("floor_marble"), RewardItem.Look("wall_gold"),
                RewardItem.Look("light_warm"), RewardItem.Decor("golden_cart"));
            Buy(l, "full_design", StoreSection.Bundles, 199, "", RewardItem.Look("checkout_golden"), RewardItem.Look("shelves_neon"),
                RewardItem.Look("floor_neon"), RewardItem.Look("byte_cyber"), RewardItem.Look("floor_stars"), RewardItem.Look("wall_night"),
                RewardItem.Look("shelves_space"), RewardItem.Look("floor_marble"), RewardItem.Look("wall_gold"),
                RewardItem.Look("light_warm"), RewardItem.Decor("golden_cart"));
            Crystals(l, 100, 19);
            Crystals(l, 300, 49);
            Crystals(l, 700, 99);
            Crystals(l, 1500, 199);
        }

        private static void Buy(List<StoreItemDefinition> l, string id, StoreSection section, int price, string rights, params RewardItem[] rewards)
        {
            var item = new StoreItemDefinition
            {
                id = id, section = section, priceCzk = price, rights = rights.Length == 0 ? new string[0] : rights.Split(' ')
            };
            item.rewards.AddRange(rewards);
            l.Add(item);
        }

        private static void Crystals(List<StoreItemDefinition> l, int amount, int price)
        {
            var item = new StoreItemDefinition { id = "crystals_" + amount, section = StoreSection.Crystals, priceCzk = price, permanent = false };
            item.rewards.Add(RewardItem.Crystals(amount));
            l.Add(item);
        }

        private static void FillPacks(List<PackDefinition> l)
        {
            Pack(l, "neon", 100, "#A855F7", "#25D9DE", "", RewardItem.Look("shelves_neon"), RewardItem.Look("checkout_violet"), RewardItem.Look("sign_neon"));
            Pack(l, "galaxy", 250, "#4F46E5", "#F0ABFC", "", RewardItem.Look("shelves_space"), RewardItem.Look("floor_stars"), RewardItem.Look("sale_galaxy"));
            Pack(l, "golden_empire", 400, "#FBBF24", "#FFF7D6", "", RewardItem.Look("checkout_golden"), RewardItem.Look("wall_gold"), RewardItem.Look("cart_golden"),
                RewardItem.Decor("golden_cart"));
            Pack(l, "cyber_store", 500, "#22D3EE", "#0F172A", "", RewardItem.Look("wall_cyber"), RewardItem.Look("sign_holo"), RewardItem.Look("shelves_robot"));
            Pack(l, "dragon", 750, "#EF4444", "#FFB020", "", RewardItem.Look("shelves_dragon"), RewardItem.Look("wall_dragon"), RewardItem.Look("sale_fire"),
                RewardItem.Look("sign_dragon"), RewardItem.Look("light_fire"), RewardItem.Decor("dragon_egg"));
            Pack(l, "void", 1000, "#7C3AED", "#C026D3", "", RewardItem.Look("shelves_void"), RewardItem.Look("floor_void"), RewardItem.Look("wall_void"),
                RewardItem.Look("light_void"), RewardItem.Look("sale_void"), RewardItem.Look("byte_void"), RewardItem.Decor("crystals"));
            Pack(l, "season_winter", 200, "#7DD3FC", "#FFFFFF", "winter", RewardItem.Look("byte_winter"), RewardItem.Look("light_moon"), RewardItem.Look("wall_night"));
            Pack(l, "season_ice", 200, "#BAE6FD", "#38BDF8", "winter", RewardItem.Look("sale_snow"), RewardItem.Look("byte_ice"), RewardItem.Look("floor_ice"), RewardItem.Look("wall_frost"));
            Pack(l, "season_festival", 200, "#F97316", "#A3E635", "monster_festival", RewardItem.Look("byte_pumpkin"), RewardItem.Look("light_disco"), RewardItem.Decor("balloons"));
            Pack(l, "season_ocean", 200, "#14B8A6", "#38BDF8", "ocean", RewardItem.Look("byte_pirate"), RewardItem.Look("floor_marble"), RewardItem.Decor("aquarium"));
            Pack(l, "season_dragon", 200, "#DC2626", "#FF9F43", "dragon", RewardItem.Look("byte_lava"), RewardItem.Look("light_fire"));
            Pack(l, "season_cyber", 200, "#22D3EE", "#A855F7", "cyber", RewardItem.Look("byte_ninja"), RewardItem.Look("floor_neon"));
            Pack(l, "season_galaxy", 200, "#8B5CF6", "#F0ABFC", "galaxy", RewardItem.Look("byte_galaxy"), RewardItem.Decor("rocket"));
            Pack(l, "season_glitch", 200, "#F0ABFC", "#22D3EE", "glitch", RewardItem.Look("byte_wizard"), RewardItem.Look("light_neon"), RewardItem.Look("sign_holo"));
            Pack(l, "jubilee", 200, "#F43F5E", "#FDE047", "", RewardItem.Look("sale_confetti"), RewardItem.Look("byte_party"), RewardItem.Look("checkout_party"));
            l[l.Count - 1].shopDays = 7;
        }

        private static void Pack(List<PackDefinition> l, string id, int crystals, string color, string color2, string season, params RewardItem[] rewards)
        {
            var pack = new PackDefinition { id = id, crystals = crystals, color = color, color2 = color2, season = season };
            pack.rewards.AddRange(rewards);
            l.Add(pack);
        }
    }
}
