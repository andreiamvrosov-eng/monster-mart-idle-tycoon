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
        public List<WorldDefinition> worlds = new List<WorldDefinition>();
        public List<EventDefinition> events = new List<EventDefinition>();
        public List<QuestDefinition> quests = new List<QuestDefinition>();
        public List<AchievementDefinition> achievements = new List<AchievementDefinition>();
        public List<CosmeticDefinition> cosmetics = new List<CosmeticDefinition>();
        public List<DecorDefinition> decor = new List<DecorDefinition>();
        public List<RewardStep> levelRoad = new List<RewardStep>();
        public List<RewardStep> dailyCalendar = new List<RewardStep>();
        public List<SeasonDefinition> seasons = new List<SeasonDefinition>();
        public List<EggDefinition> eggs = new List<EggDefinition>();
        public List<StoreItemDefinition> store = new List<StoreItemDefinition>();
        public List<PackDefinition> packs = new List<PackDefinition>();
        public List<PrestigeUpgradeDefinition> prestige = new List<PrestigeUpgradeDefinition>();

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

        public WorldDefinition World(int number)
        {
            for (int i = 0; i < worlds.Count; i++) if (worlds[i].number == number) return worlds[i];
            return null;
        }

        public EventDefinition Event(string id)
        {
            for (int i = 0; i < events.Count; i++) if (events[i].id == id) return events[i];
            return null;
        }

        public CosmeticDefinition Cosmetic(string id)
        {
            for (int i = 0; i < cosmetics.Count; i++) if (cosmetics[i].id == id) return cosmetics[i];
            return null;
        }

        public StoreItemDefinition StoreItem(string id)
        {
            for (int i = 0; i < store.Count; i++) if (store[i].id == id) return store[i];
            return null;
        }

        public DecorDefinition Decor(string id)
        {
            for (int i = 0; i < decor.Count; i++) if (decor[i].id == id) return decor[i];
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

            foreach (WorldDefinition w in worlds)
            {
                if (string.IsNullOrEmpty(w.id) || !ids.Add("w:" + w.id)) errors.Add("Мир с пустым или повторяющимся id: " + w.id);
                if (Customer(w.finale) == null) errors.Add("У мира " + w.id + " неизвестный великан " + w.finale);
            }
            foreach (EventDefinition v in events)
                if (string.IsNullOrEmpty(v.id) || !ids.Add("v:" + v.id) || v.duration <= 0f) errors.Add("Неверное событие: " + v.id);
            foreach (QuestDefinition q in quests)
                if (string.IsNullOrEmpty(q.id) || !ids.Add("q:" + q.id) || q.target <= 0) errors.Add("Неверное задание: " + q.id);
            foreach (AchievementDefinition a in achievements)
                if (string.IsNullOrEmpty(a.metric) || !ids.Add("a:" + a.Id) || a.target <= 0) errors.Add("Неверное достижение: " + a.Id);
            foreach (CosmeticDefinition c in cosmetics)
                if (string.IsNullOrEmpty(c.id) || !ids.Add("l:" + c.id)) errors.Add("Облик с пустым или повторяющимся id: " + c.id);
            foreach (DecorDefinition d in decor)
                if (string.IsNullOrEmpty(d.id) || !ids.Add("d:" + d.id)) errors.Add("Украшение с пустым или повторяющимся id: " + d.id);
            foreach (RewardStep s in levelRoad) CheckRewards(s, "дорожка уровней", errors);
            foreach (RewardStep s in dailyCalendar) CheckRewards(s, "календарь", errors);
            foreach (SeasonDefinition s in seasons)
            {
                foreach (RewardStep step in s.road) CheckRewards(step, "сезон " + s.id, errors);
                foreach (string guest in s.guests) if (Customer(guest) == null) errors.Add("Сезон " + s.id + ": неизвестный гость " + guest);
            }

            foreach (EggDefinition g in eggs)
            {
                if (string.IsNullOrEmpty(g.id) || !ids.Add("g:" + g.id)) errors.Add("Пасхалка с пустым или повторяющимся id: " + g.id);
                CheckRewards(g.rewards, "пасхалка " + g.id, errors);
            }
            foreach (StoreItemDefinition s in store)
            {
                if (string.IsNullOrEmpty(s.id) || !ids.Add("s:" + s.id)) errors.Add("Покупка с пустым или повторяющимся id: " + s.id);
                CheckRewards(s.rewards, "покупка " + s.id, errors);
            }
            foreach (PackDefinition p in packs)
            {
                if (string.IsNullOrEmpty(p.id) || !ids.Add("k:" + p.id) || p.crystals <= 0) errors.Add("Неверный набор: " + p.id);
                CheckRewards(p.rewards, "набор " + p.id, errors);
            }

            for (int level = 1; level <= MaxShopLevel; level++)
                if (ShopLevel(level) == null) errors.Add("Пропущен уровень магазина " + level);
            if (config.shelves.slots.Count == 0) errors.Add("Нет ни одного места для полки");
            if (config.upgrades.costGrowth <= 1) errors.Add("Рост стоимости должен быть больше 1");
            if (products.Count == 0 || products[0].requiredShopLevel > 1) errors.Add("Первый товар должен быть доступен сразу");
            return errors;
        }

        private void CheckRewards(RewardStep step, string where, List<string> errors)
        {
            CheckRewards(step.rewards, where + ", шаг " + step.number, errors);
        }

        private void CheckRewards(List<RewardItem> rewards, string where, List<string> errors)
        {
            foreach (RewardItem r in rewards)
            {
                bool known = r.kind == RewardKind.Cosmetic ? Cosmetic(r.id) != null
                    : r.kind == RewardKind.Decor ? Decor(r.id) != null
                    : r.kind != RewardKind.Guest || Customer(r.id) != null;
                if (!known) errors.Add("Неизвестная награда " + r.id + " (" + where + ")");
            }
        }

        public static GameDatabase CreateDefault()
        {
            var db = new GameDatabase();
            DefaultContent.Fill(db);
            return db;
        }
    }
}
