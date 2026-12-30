using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>
    /// Все игровые данные: баланс, товары, покупатели, сотрудники, улучшения, уровни магазина, ранги.
    /// CreateDefault() возвращает исходный набор; в Unity его заменяет ассет GameDatabase, если он есть.
    /// </summary>
    [Serializable]
    public sealed class GameDatabase
    {
        public GameConfig config = new GameConfig();
        public List<ProductDefinition> products = new List<ProductDefinition>();
        public List<CustomerDefinition> customers = new List<CustomerDefinition>();
        public List<EmployeeDefinition> employees = new List<EmployeeDefinition>();
        public List<UpgradeDefinition> upgrades = new List<UpgradeDefinition>();
        public List<ShopLevelDefinition> shopLevels = new List<ShopLevelDefinition>();
        public List<RankDefinition> ranks = new List<RankDefinition>();

        public ProductDefinition Product(string id)
        {
            for (int i = 0; i < products.Count; i++) if (products[i].id == id) return products[i];
            return null;
        }

        public CustomerDefinition Customer(string id)
        {
            for (int i = 0; i < customers.Count; i++) if (customers[i].id == id) return customers[i];
            return null;
        }

        public EmployeeDefinition Employee(string id)
        {
            for (int i = 0; i < employees.Count; i++) if (employees[i].id == id) return employees[i];
            return null;
        }

        public UpgradeDefinition Upgrade(string id)
        {
            for (int i = 0; i < upgrades.Count; i++) if (upgrades[i].id == id) return upgrades[i];
            return null;
        }

        public ShopLevelDefinition ShopLevel(int level)
        {
            for (int i = 0; i < shopLevels.Count; i++) if (shopLevels[i].level == level) return shopLevels[i];
            return null;
        }

        /// <summary>Последний уровень магазина, доступный в этой версии игры.</summary>
        public int MaxShopLevel
        {
            get
            {
                int max = 1;
                for (int i = 0; i < shopLevels.Count; i++) max = Math.Max(max, shopLevels[i].level);
                return max;
            }
        }

        /// <summary>Название этапа для уровня: берётся последний именованный этап не выше этого уровня.</summary>
        public string ShopTitleKey(int level)
        {
            string key = "";
            int best = 0;
            for (int i = 0; i < shopLevels.Count; i++)
            {
                ShopLevelDefinition d = shopLevels[i];
                if (d.level <= level && d.level > best && !string.IsNullOrEmpty(d.titleKey))
                {
                    best = d.level;
                    key = d.titleKey;
                }
            }
            return key;
        }

        /// <summary>Проверка данных: пустой список — всё в порядке. Вызывается тестами и меню редактора.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            var ids = new HashSet<string>();

            foreach (ProductDefinition p in products)
            {
                if (string.IsNullOrEmpty(p.id) || !ids.Add("p:" + p.id)) errors.Add("Товар с пустым или повторяющимся id: " + p.id);
                if (p.sellPrice <= p.purchasePrice) errors.Add("Товар продаётся себе в убыток: " + p.id);
                if (p.purchasePrice <= 0) errors.Add("Нулевая закупочная цена: " + p.id);
                if (p.shelfCapacity < 1) errors.Add("Нулевая вместимость полки: " + p.id);
                if (p.popularity <= 0) errors.Add("Нулевая популярность: " + p.id);
                if (p.deliverySeconds < 0) errors.Add("Отрицательное время доставки: " + p.id);
                foreach (string c in p.lovedBy)
                    if (Customer(c) == null) errors.Add("Товар " + p.id + " любим неизвестным покупателем " + c);
            }

            foreach (CustomerDefinition c in customers)
            {
                if (string.IsNullOrEmpty(c.id) || !ids.Add("c:" + c.id)) errors.Add("Покупатель с пустым или повторяющимся id: " + c.id);
                if (c.speed <= 0f) errors.Add("Нулевая скорость: " + c.id);
                if (c.patience <= 0f) errors.Add("Нулевое терпение: " + c.id);
                if (c.basketMin < 1 || c.basketMax < c.basketMin) errors.Add("Неверная вместимость корзины: " + c.id);
            }

            foreach (EmployeeDefinition e in employees)
            {
                if (string.IsNullOrEmpty(e.id) || !ids.Add("e:" + e.id)) errors.Add("Сотрудник с пустым или повторяющимся id: " + e.id);
                if (e.workPerSecond <= 0f) errors.Add("Сотрудник не работает: " + e.id);
            }

            foreach (UpgradeDefinition u in upgrades)
            {
                if (string.IsNullOrEmpty(u.id) || !ids.Add("u:" + u.id)) errors.Add("Улучшение с пустым или повторяющимся id: " + u.id);
                if (u.baseCost <= 0) errors.Add("Бесплатное улучшение: " + u.id);
                if (u.maxLevel < 1) errors.Add("Улучшение без уровней: " + u.id);
            }

            for (int level = 1; level <= MaxShopLevel; level++)
                if (ShopLevel(level) == null) errors.Add("Пропущен уровень магазина " + level);
            if (config.shelves.slots.Count == 0) errors.Add("Нет ни одного места для полки");
            if (config.upgrades.costGrowth <= 1) errors.Add("Рост стоимости должен быть больше 1");
            if (products.Count == 0 || products[0].requiredShopLevel > 1) errors.Add("Первый товар должен быть доступен сразу");
            return errors;
        }

        public static GameDatabase CreateDefault()
        {
            var db = new GameDatabase();
            FillProducts(db.products);
            FillCustomers(db.customers);
            FillEmployees(db.employees);
            FillUpgrades(db.upgrades);
            FillShopLevels(db.shopLevels);
            FillRanks(db.ranks);
            return db;
        }

        private static void FillProducts(List<ProductDefinition> list)
        {
            list.Add(new ProductDefinition
            {
                id = "jelly_brains", number = 1, rarity = Rarity.Common, requiredShopLevel = 1,
                purchasePrice = 10, sellPrice = 25, shelfCapacity = 12, popularity = 1f, deliverySeconds = 4f,
                lovedBy = new[] { "zombie" }, color = "#FF7AB6"
            });
            list.Add(new ProductDefinition
            {
                id = "space_soda", number = 2, rarity = Rarity.Common, requiredShopLevel = 2,
                purchasePrice = 22, sellPrice = 55, shelfCapacity = 12, popularity = 1.15f, deliverySeconds = 5f,
                lovedBy = new[] { "skeleton", "slime" }, color = "#38BDF8"
            });
            list.Add(new ProductDefinition
            {
                id = "ghost_ice_cream", number = 3, rarity = Rarity.Common, requiredShopLevel = 3,
                purchasePrice = 50, sellPrice = 125, shelfCapacity = 10, popularity = 0.95f, deliverySeconds = 6f,
                lovedBy = new[] { "little_ghost" }, color = "#E9D5FF"
            });
            list.Add(new ProductDefinition
            {
                id = "moon_cookies", number = 4, rarity = Rarity.Common, requiredShopLevel = 4,
                purchasePrice = 120, sellPrice = 300, shelfCapacity = 12, popularity = 1f, deliverySeconds = 7f,
                lovedBy = new[] { "little_ghost", "skeleton" }, color = "#FFD447"
            });
            list.Add(new ProductDefinition
            {
                id = "batteries", number = 5, rarity = Rarity.Common, requiredShopLevel = 5,
                purchasePrice = 280, sellPrice = 700, shelfCapacity = 12, popularity = 0.9f, deliverySeconds = 8f,
                lovedBy = new[] { "robot" }, color = "#73FF57"
            });
        }

        private static void FillCustomers(List<CustomerDefinition> list)
        {
            list.Add(new CustomerDefinition
            {
                id = "zombie", number = 1, requiredShopLevel = 1, speed = 1.35f, budget = 1f, patience = 60f,
                basketMin = 1, basketMax = 3, spawnWeight = 1.2f, ability = CustomerAbility.DoubleFavorite, abilityPower = 2f,
                color = "#73FF57"
            });
            list.Add(new CustomerDefinition
            {
                id = "skeleton", number = 2, requiredShopLevel = 1, speed = 2f, budget = 0.92f, patience = 36f,
                basketMin = 1, basketMax = 2, spawnWeight = 1f, ability = CustomerAbility.SpeedTipper, abilityPower = 0.25f,
                color = "#F1E9D2"
            });
            list.Add(new CustomerDefinition
            {
                id = "slime", number = 3, requiredShopLevel = 2, speed = 1.2f, budget = 1.05f, patience = 70f,
                basketMin = 1, basketMax = 3, spawnWeight = 0.9f, ability = CustomerAbility.StickyCoin, abilityPower = 0.3f,
                color = "#25D9DE"
            });
            list.Add(new CustomerDefinition
            {
                id = "little_ghost", number = 4, requiredShopLevel = 3, speed = 1.65f, budget = 1.1f, patience = 48f,
                basketMin = 1, basketMax = 2, spawnWeight = 0.75f, ability = CustomerAbility.CrystalSpark, abilityPower = 0.1f,
                color = "#C9B8FF"
            });
            list.Add(new CustomerDefinition
            {
                id = "robot", number = 5, requiredShopLevel = 4, speed = 1.5f, budget = 1.2f, patience = 80f,
                basketMin = 2, basketMax = 4, spawnWeight = 0.7f, ability = CustomerAbility.SelfScan, abilityPower = 2f,
                color = "#FF9F43"
            });
        }

        private static void FillEmployees(List<EmployeeDefinition> list)
        {
            list.Add(new EmployeeDefinition
            {
                id = "octavia", role = EmployeeRole.Cashier, requiredShopLevel = 1, hireCost = 150,
                upgradeBaseCost = 90, workPerSecond = 0.55f, workPerLevel = 0.12f, maxLevel = 50
            });
        }

        private static void FillUpgrades(List<UpgradeDefinition> list)
        {
            list.Add(new UpgradeDefinition
            {
                id = "checkout", category = "checkout", effect = UpgradeEffect.CheckoutSpeed, baseCost = 60,
                maxLevel = 50, effectBase = 1, effectPerLevel = 0.1, visualTiers = new[] { 1, 10, 25 }
            });
            list.Add(new UpgradeDefinition
            {
                id = "tap_power", category = "speed", effect = UpgradeEffect.TapPower, baseCost = 45,
                maxLevel = 50, effectBase = 1, effectPerLevel = 0.15
            });
            list.Add(new UpgradeDefinition
            {
                id = "signboard", category = "decor", effect = UpgradeEffect.CustomerFlow, baseCost = 100,
                maxLevel = 40, effectBase = 1, effectPerLevel = 0.05, visualTiers = new[] { 1, 10, 25 }
            });
            list.Add(new UpgradeDefinition
            {
                id = "lighting", category = "lighting", effect = UpgradeEffect.Patience, baseCost = 80,
                maxLevel = 40, effectBase = 1, effectPerLevel = 0.05, visualTiers = new[] { 1, 5, 15 }
            });
            list.Add(new UpgradeDefinition
            {
                id = "storage", category = "storage", effect = UpgradeEffect.StorageCapacity, baseCost = 70,
                maxLevel = 50, effectBase = 60, effectPerLevel = 10, visualTiers = new[] { 1, 5, 15 }
            });
            list.Add(new UpgradeDefinition
            {
                id = "delivery", category = "delivery", effect = UpgradeEffect.DeliverySpeed, baseCost = 90,
                maxLevel = 30, effectBase = 1, effectPerLevel = 0.1, requiredShopLevel = 2
            });
            list.Add(new UpgradeDefinition
            {
                id = "baskets", category = "basket", effect = UpgradeEffect.ExtraItemChance, baseCost = 220,
                maxLevel = 25, effectBase = 0, effectPerLevel = 0.04, requiredShopLevel = 2
            });
            list.Add(new UpgradeDefinition
            {
                id = "combo", category = "turbo", effect = UpgradeEffect.ComboBonus, baseCost = 150,
                maxLevel = 40, effectBase = 1, effectPerLevel = 0.05, requiredShopLevel = 2
            });
            list.Add(new UpgradeDefinition
            {
                id = "turbo", category = "turbo", effect = UpgradeEffect.TurboDuration, baseCost = 300,
                maxLevel = 30, effectBase = 15, effectPerLevel = 1, requiredShopLevel = 3
            });
        }

        private static void FillShopLevels(List<ShopLevelDefinition> list)
        {
            // Этап 1 разработки открывает первые пять уровней из ста; остальные добавляются сюда же.
            list.Add(new ShopLevelDefinition { level = 1, cost = 0, titleKey = "shop.stage.garage" });
            list.Add(new ShopLevelDefinition { level = 2, cost = 400 });
            list.Add(new ShopLevelDefinition { level = 3, cost = 6000, titleKey = "shop.stage.small_store" });
            list.Add(new ShopLevelDefinition { level = 4, cost = 50000 });
            list.Add(new ShopLevelDefinition { level = 5, cost = 350000, titleKey = "shop.stage.night_kiosk" });
        }

        private static void FillRanks(List<RankDefinition> list)
        {
            AddRank(list, 1, "novice", "#CBD5E1");
            AddRank(list, 5, "seller", "#73FF57");
            AddRank(list, 10, "entrepreneur", "#25D9DE");
            AddRank(list, 20, "manager", "#38BDF8");
            AddRank(list, 30, "businessman", "#8B5CF6");
            AddRank(list, 50, "millionaire", "#A855F7");
            AddRank(list, 75, "magnate", "#FF7AB6");
            AddRank(list, 100, "billionaire", "#FFD447");
            AddRank(list, 150, "trade_emperor", "#FF9F43");
            AddRank(list, 200, "space_magnate", "#38BDF8");
            AddRank(list, 300, "legend", "#FFD447");
            AddRank(list, 400, "galaxy_lord", "#FF4267");
            AddRank(list, 500, "nova_god", "#A855F7");
        }

        private static void AddRank(List<RankDefinition> list, int level, string id, string color)
        {
            list.Add(new RankDefinition { level = level, id = id, color = color });
        }
    }
}
