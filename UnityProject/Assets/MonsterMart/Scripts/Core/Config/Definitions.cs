using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary, Mythic, Secret, Admin }

    /// <summary>Особая способность покупателя. Сила способности задаётся в CustomerDefinition.abilityPower.</summary>
    public enum CustomerAbility
    {
        None,
        /// <summary>Берёт больше любимого товара (abilityPower — во сколько раз).</summary>
        DoubleFavorite,
        /// <summary>Быстро обслужили — оставляет чаевые (abilityPower — доля от чека).</summary>
        SpeedTipper,
        /// <summary>Уходя, оставляет на полу липкую монетку (abilityPower — доля от чека).</summary>
        StickyCoin,
        /// <summary>Может подарить кристалл (abilityPower — вероятность).</summary>
        CrystalSpark,
        /// <summary>Сам помогает сканировать товар (abilityPower — ускорение кассы).</summary>
        SelfScan,
        /// <summary>Набирает больше товара (abilityPower — во сколько раз).</summary>
        BigBasket,
        /// <summary>Приводит с собой друзей (abilityPower — сколько).</summary>
        Friends,
        /// <summary>Заряжает TURBO (abilityPower — сколько действий).</summary>
        TurboCharge,
        /// <summary>Рядом с ним очередь ждёт спокойнее (abilityPower — доля расхода терпения).</summary>
        CalmQueue,
        /// <summary>Собирает монетки с пола и возвращает их с прибавкой (abilityPower — прибавка).</summary>
        CoinMagnet,
        /// <summary>Приносит на полку свой товар (abilityPower — сколько штук).</summary>
        Refill,
        /// <summary>Приводит славу: дополнительные звёзды репутации (abilityPower — сколько).</summary>
        ReputationGift,
        /// <summary>Дарит опыт (abilityPower — сколько).</summary>
        ExperienceGift,
        /// <summary>Дарит кристаллы (abilityPower — сколько).</summary>
        CrystalGift,
        /// <summary>Уносит с собой весь мусор.</summary>
        Sweeper,
        /// <summary>Все вокруг ходят быстрее (abilityPower — ускорение).</summary>
        Haste,
        /// <summary>Поглощает остаток на полке и платит за него (abilityPower — во сколько раз дороже).</summary>
        Absorb,
        /// <summary>Уходя, запускает случайное событие.</summary>
        EventCaller
    }

    public enum EmployeeRole
    {
        Cashier, Loader, Cleaner, Manager, Courier, Engineer, RobotHelper, Teleporter, Scientist, StoreAdmin, Mechanic, Drone
    }

    public enum UpgradeEffect
    {
        /// <summary>Скорость сканирования на кассе (множитель).</summary>
        CheckoutSpeed,
        /// <summary>Сколько работы делает одно нажатие (множитель).</summary>
        TapPower,
        /// <summary>Прибавка к бонусу комбо (множитель).</summary>
        ComboBonus,
        /// <summary>Продолжительность TURBO, секунды.</summary>
        TurboDuration,
        /// <summary>Вместимость склада, штук.</summary>
        StorageCapacity,
        /// <summary>Скорость доставки (множитель).</summary>
        DeliverySpeed,
        /// <summary>Терпение покупателей (множитель). Чем светлее магазин, тем приятнее ждать.</summary>
        Patience,
        /// <summary>Поток покупателей (множитель).</summary>
        CustomerFlow,
        /// <summary>Вероятность, что покупатель возьмёт ещё один товар.</summary>
        ExtraItemChance,
        /// <summary>Цена всех товаров (множитель).</summary>
        ProductPrice,
        /// <summary>Скорость всех сотрудников (множитель).</summary>
        StaffSpeed,
        /// <summary>Скорость закупок и выкладки без участия игрока (множитель).</summary>
        Automation,
        /// <summary>Сколько ещё покупателей помещается в магазине.</summary>
        ExtraCustomers,
        /// <summary>Скорость ходьбы покупателей (множитель).</summary>
        WalkSpeed,
        /// <summary>Довольство от обстановки, прибавка к оценке.</summary>
        Comfort,
        /// <summary>Как часто заходят редкие покупатели (множитель).</summary>
        RareGuests,
        /// <summary>Работа кассы без кассира, товаров в секунду.</summary>
        SelfCheckout,
        /// <summary>Вероятность, что нажатие сканирует сразу два товара.</summary>
        BulkScan
    }

    [Serializable]
    public sealed class ProductDefinition
    {
        public string id = "";
        public int number;
        public Rarity rarity;
        public int requiredShopLevel = 1;
        public double purchasePrice;
        public double sellPrice;
        public int shelfCapacity = 12;
        /// <summary>Вес при выборе товара покупателем.</summary>
        public float popularity = 1f;
        public float deliverySeconds = 4f;
        /// <summary>Идентификаторы покупателей, которые особенно любят этот товар.</summary>
        public string[] lovedBy = Array.Empty<string>();
        /// <summary>Акцентный цвет карточки, HTML-запись.</summary>
        public string color = "#8B5CF6";
        /// <summary>Мир, для которого это особый товар (1–10).</summary>
        public int world = 1;

        public string NameKey { get { return "product." + id + ".name"; } }
        public string DescriptionKey { get { return "product." + id + ".desc"; } }
    }

    [Serializable]
    public sealed class CustomerDefinition
    {
        public string id = "";
        public int number;
        public Rarity rarity;
        public int requiredShopLevel = 1;
        /// <summary>Скорость ходьбы, метров в секунду.</summary>
        public float speed = 1.5f;
        /// <summary>Готовность платить: 1 — обычная, больше — терпимее к высоким ценам.</summary>
        public float budget = 1f;
        /// <summary>Сколько секунд готов ждать в очереди.</summary>
        public float patience = 45f;
        public int basketMin = 1;
        public int basketMax = 2;
        public float spawnWeight = 1f;
        public CustomerAbility ability;
        public float abilityPower;
        public string color = "#73FF57";
        /// <summary>Родной мир: там этот покупатель встречается чаще (1–10).</summary>
        public int world = 1;
        /// <summary>Во сколько раз щедрее обычного покупателя.</summary>
        public float payFactor = 1f;

        public string NameKey { get { return "customer." + id + ".name"; } }
        public string DescriptionKey { get { return "customer." + id + ".desc"; } }
        /// <summary>Описание способности: одно на всех, у кого она такая же, с числом <see cref="AbilityValue"/>.</summary>
        public string AbilityKey { get { return "ability." + ability; } }

        /// <summary>Число для описания: проценты там, где это доля, иначе само значение.</summary>
        public double AbilityValue
        {
            get
            {
                switch (ability)
                {
                    case CustomerAbility.SpeedTipper:
                    case CustomerAbility.StickyCoin:
                    case CustomerAbility.CrystalSpark:
                    case CustomerAbility.CoinMagnet:
                        return Math.Round(abilityPower * 100d);
                    case CustomerAbility.CalmQueue:
                        return Math.Round((1d - abilityPower) * 100d);
                    case CustomerAbility.Haste:
                        return Math.Round((abilityPower - 1d) * 100d);
                    default:
                        return Math.Round(abilityPower * 10d) / 10d;
                }
            }
        }
    }

    [Serializable]
    public sealed class EmployeeDefinition
    {
        public string id = "";
        public EmployeeRole role;
        public int requiredShopLevel = 1;
        public double hireCost = 150;
        public double upgradeBaseCost = 90;
        /// <summary>Работа в секунду: для кассира — сколько товаров сканирует за секунду.</summary>
        public float workPerSecond = 0.55f;
        /// <summary>Прибавка скорости за уровень (доля от начальной).</summary>
        public float workPerLevel = 0.12f;
        public int maxLevel = 50;
        /// <summary>Скорость ходьбы, метров в секунду (0 — работает на месте).</summary>
        public float speed = 1.8f;
        /// <summary>Сколько штук товара несёт за раз.</summary>
        public int carry;
        public int carryPerLevel;
        /// <summary>Сила постоянного бонуса (учёный, администратор, инженер) на первом уровне и прибавка за уровень.</summary>
        public float bonus;
        public float bonusPerLevel;
        /// <summary>Модель персонажа и сдвиг её цвета в градусах: у сотрудников одной профессии разные цвета.</summary>
        public string model = "";
        public float hue;
        public string color = "#8B5CF6";

        public string NameKey { get { return "employee." + id + ".name"; } }
        public string DescriptionKey { get { return "employee." + id + ".desc"; } }
    }

    [Serializable]
    public sealed class UpgradeDefinition
    {
        public string id = "";
        /// <summary>
        /// Категория из дерева улучшений: checkout, speed, turbo, storage, delivery, lighting, decor, basket,
        /// staff, automation, parking, teleport, technology, reputation.
        /// </summary>
        public string category = "";
        public UpgradeEffect effect;
        public int requiredShopLevel = 1;
        public double baseCost = 50;
        public int maxLevel = 50;
        /// <summary>Значение эффекта на уровне 0.</summary>
        public double effectBase = 1;
        /// <summary>Прибавка эффекта за каждый уровень.</summary>
        public double effectPerLevel = 0.1;
        /// <summary>Уровни, на которых меняется внешний вид магазина.</summary>
        public int[] visualTiers = Array.Empty<int>();

        public string NameKey { get { return "upgrade." + id + ".name"; } }
        public string DescriptionKey { get { return "upgrade." + id + ".desc"; } }

        public double EffectAt(int level)
        {
            return effectBase + effectPerLevel * level;
        }

        /// <summary>Номер визуальной ступени (0 — начальный вид).</summary>
        public int TierAt(int level)
        {
            int tier = 0;
            for (int i = 0; i < visualTiers.Length; i++)
                if (level >= visualTiers[i]) tier = i + 1;
            return tier;
        }
    }

    [Serializable]
    public sealed class ShopLevelDefinition
    {
        public int level = 1;
        /// <summary>Стоимость перехода НА этот уровень.</summary>
        public double cost;
        /// <summary>Ключ названия этапа, например «shop.stage.garage».</summary>
        public string titleKey = "";
    }

    [Serializable]
    public sealed class ShelfSlotDefinition
    {
        public double cost;
        public int requiredShopLevel = 1;
    }

    [Serializable]
    public sealed class ComboStep
    {
        public int actions;
        public double multiplier = 1;

        public ComboStep() { }

        public ComboStep(int actions, double multiplier)
        {
            this.actions = actions;
            this.multiplier = multiplier;
        }
    }

    [Serializable]
    public sealed class QualityMilestone
    {
        public int level;
        public double multiplier = 1;

        public QualityMilestone() { }

        public QualityMilestone(int level, double multiplier)
        {
            this.level = level;
            this.multiplier = multiplier;
        }
    }

    [Serializable]
    public sealed class RankDefinition
    {
        public int level = 1;
        public string id = "";
        public string color = "#F8FAFC";

        public string NameKey { get { return "rank." + id; } }
    }

    /// <summary>Мир, в который переезжает магазин. Пока он там, действует небольшая прибавка.</summary>
    [Serializable]
    public sealed class WorldDefinition
    {
        public string id = "";
        public int number = 1;
        public int requiredShopLevel = 1;
        public UpgradeEffect bonus;
        public double bonusFactor = 1d;
        public string color = "#8B5CF6";
        /// <summary>Покупатель-великан, который приходит после выполнения заданий мира.</summary>
        public string finale = "";

        public string NameKey { get { return "world." + id + ".name"; } }
        public string DescriptionKey { get { return "world." + id + ".desc"; } }
    }

    [Serializable]
    public sealed class EventDefinition
    {
        public string id = "";
        public int number;
        public float duration = 45f;
        public int requiredShopLevel = 2;
        public float weight = 1f;
        /// <summary>Мир, где событие родное (0 — встречается везде одинаково).</summary>
        public int world;
        public string color = "#8B5CF6";

        public string NameKey { get { return "event." + id + ".name"; } }
        public string DescriptionKey { get { return "event." + id + ".desc"; } }
    }

    public enum QuestPeriod { Daily, Weekly, World }

    [Serializable]
    public sealed class QuestDefinition
    {
        public string id = "";
        public QuestPeriod period;
        /// <summary>Что считать: имя счётчика из класса Metric.</summary>
        public string metric = "";
        public double target = 1;
        /// <summary>Прибавка к цели за каждый уровень магазина (доля).</summary>
        public double growth;
        /// <summary>Цель задана в секундах текущей прибыли (для заданий «заработай»).</summary>
        public bool inSecondsOfProfit;
        public int requiredShopLevel = 1;
        public int world;
        public int crystals = 5;
        public int xp = 60;
        /// <summary>Монеты в награду: столько секунд текущей прибыли.</summary>
        public double coinSeconds = 120;
    }

    [Serializable]
    public sealed class AchievementDefinition
    {
        public string metric = "";
        /// <summary>Номер ступени, начиная с 1.</summary>
        public int tier = 1;
        public double target = 1;
        public int crystals = 5;

        public string Id { get { return metric + "_" + tier; } }
        public string NameKey { get { return "achievement." + metric + ".name"; } }
        public string DescriptionKey { get { return "achievement." + metric + ".desc"; } }
    }

    /// <summary>Что можно надеть, поставить или показать. Всё это только внешний вид.</summary>
    public enum CosmeticKind { ByteLook, Floor, Wall, Lighting, Sign, Checkout, Furniture, SaleEffect, Title, Frame, Cart, Sticker }

    [Serializable]
    public sealed class CosmeticDefinition
    {
        public string id = "";
        public CosmeticKind kind;
        public Rarity rarity;
        /// <summary>Цена в кристаллах; 0 — не продаётся за кристаллы.</summary>
        public int crystals;
        /// <summary>Цена в монетах: столько цен самого нового товара; 0 — не продаётся за монеты.</summary>
        public double units;
        public int requiredShopLevel = 1;
        /// <summary>Кристаллы, которые игрок получит вместо повторной награды.</summary>
        public int duplicate = 25;
        /// <summary>Основные цвета оформления.</summary>
        public string color = "#8B5CF6";
        public string color2 = "#25D9DE";
        /// <summary>Чем отличается вид: рисунок пола, украшение Байта и так далее.</summary>
        public string style = "";

        public string NameKey { get { return "look." + id; } }
    }

    /// <summary>Предмет обстановки, который игрок ставит в зале сам.</summary>
    [Serializable]
    public sealed class DecorDefinition
    {
        public string id = "";
        public Rarity rarity;
        public int crystals;
        /// <summary>Цена в монетах: столько цен самого нового товара.</summary>
        public double units;
        public int requiredShopLevel = 1;
        public float width = 0.8f;
        public float depth = 0.8f;
        /// <summary>Насколько предмет поднимает уют.</summary>
        public float comfort = 0.01f;
        public int duplicate = 15;
        /// <summary>Сколько таких предметов можно купить.</summary>
        public int maxCount = 3;

        public string NameKey { get { return "decor." + id; } }
    }

    public enum RewardKind
    {
        Coins, Crystals, Reputation, Experience, Cores, Cosmetic, Decor, Guest,
        MoneyBoost, ExperienceBoost, StaffBoost, FreeDelivery
    }

    /// <summary>Одна награда. Монеты заданы числом, но не меньше указанного количества секунд прибыли.</summary>
    [Serializable]
    public sealed class RewardItem
    {
        public RewardKind kind;
        public double amount;
        public double seconds;
        public string id = "";

        public static RewardItem Coins(double amount, double seconds) { return new RewardItem { kind = RewardKind.Coins, amount = amount, seconds = seconds }; }
        public static RewardItem Crystals(int amount) { return new RewardItem { kind = RewardKind.Crystals, amount = amount }; }
        public static RewardItem Reputation(int amount) { return new RewardItem { kind = RewardKind.Reputation, amount = amount }; }
        public static RewardItem Xp(int amount) { return new RewardItem { kind = RewardKind.Experience, amount = amount }; }
        public static RewardItem Look(string id) { return new RewardItem { kind = RewardKind.Cosmetic, id = id, amount = 1 }; }
        public static RewardItem Decor(string id) { return new RewardItem { kind = RewardKind.Decor, id = id, amount = 1 }; }
        public static RewardItem Guest(string id) { return new RewardItem { kind = RewardKind.Guest, id = id, amount = 1 }; }
        public static RewardItem Boost(RewardKind kind, double seconds) { return new RewardItem { kind = kind, seconds = seconds, amount = 1 }; }
    }

    /// <summary>Набор наград с порядковым номером: ступень дорожки уровней, день календаря, шаг сезона.</summary>
    [Serializable]
    public sealed class RewardStep
    {
        public int number;
        public List<RewardItem> rewards = new List<RewardItem>();
    }

    [Serializable]
    public sealed class CheckoutSlotDefinition
    {
        public double cost;
        public int requiredShopLevel = 1;
    }

    [Serializable]
    public sealed class SeasonDefinition
    {
        public string id = "";
        public string color = "#25D9DE";
        public string color2 = "#8B5CF6";
        /// <summary>Гости сезона: приходят заметно чаще.</summary>
        public string[] guests = Array.Empty<string>();
        public List<RewardStep> road = new List<RewardStep>();

        public string NameKey { get { return "season." + id; } }
    }

    /// <summary>Пасхалка: спрятанный сюрприз с разовой наградой.</summary>
    [Serializable]
    public sealed class EggDefinition
    {
        public string id = "";
        public int number;
        public List<RewardItem> rewards = new List<RewardItem>();

        public string NameKey { get { return "egg." + id + ".name"; } }
        public string HintKey { get { return "egg." + id + ".hint"; } }
    }

    public enum StoreSection { Permanent, Bundles, Crystals, Looks }

    /// <summary>Товар премиального магазина. Настоящую цену сообщает Google Play, здесь — предварительная.</summary>
    [Serializable]
    public sealed class StoreItemDefinition
    {
        public string id = "";
        public StoreSection section;
        /// <summary>Предварительная цена в чешских кронах.</summary>
        public int priceCzk;
        /// <summary>true — покупается один раз и остаётся навсегда, false — можно покупать снова (кристаллы).</summary>
        public bool permanent = true;
        /// <summary>Постоянные права, которые даёт покупка: vip, double_money, double_xp.</summary>
        public string[] rights = Array.Empty<string>();
        public List<RewardItem> rewards = new List<RewardItem>();

        public string NameKey { get { return "store." + id + ".name"; } }
        public string DescriptionKey { get { return "store." + id + ".desc"; } }
    }

    /// <summary>Набор оформления за кристаллы.</summary>
    [Serializable]
    public sealed class PackDefinition
    {
        public string id = "";
        public int crystals = 100;
        public string color = "#8B5CF6";
        public string color2 = "#25D9DE";
        /// <summary>Сезон, в котором набор продаётся; пусто — всегда.</summary>
        public string season = "";
        /// <summary>Сколько дней должно исполниться магазину, чтобы набор появился; 0 — сразу.</summary>
        public int shopDays;
        public List<RewardItem> rewards = new List<RewardItem>();

        public string NameKey { get { return "pack." + id; } }
    }

    /// <summary>Постоянное улучшение за ядра престижа.</summary>
    [Serializable]
    public sealed class PrestigeUpgradeDefinition
    {
        public string id = "";
        /// <summary>Прибавка за уровень (доля).</summary>
        public double perLevel = 0.1;
        public int maxLevel = 50;

        public string NameKey { get { return "prestige." + id; } }
    }
}
