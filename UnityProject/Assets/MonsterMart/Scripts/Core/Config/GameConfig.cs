using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>
    /// Все числа, от которых зависит баланс игры. В Unity редактируются в ассете
    /// Resources/Config/GameDatabase (окно Inspector), код менять не нужно.
    /// </summary>
    [Serializable]
    public sealed class GameConfig
    {
        public StartConfig start = new StartConfig();
        public ClickerConfig clicker = new ClickerConfig();
        public CustomerFlowConfig customers = new CustomerFlowConfig();
        public PricingConfig pricing = new PricingConfig();
        public ShelfConfig shelves = new ShelfConfig();
        public StorageConfig storage = new StorageConfig();
        public UpgradeCostConfig upgrades = new UpgradeCostConfig();
        public ProgressConfig progress = new ProgressConfig();
        public TutorialConfig tutorial = new TutorialConfig();
        public SaveConfig save = new SaveConfig();
    }

    [Serializable]
    public sealed class StartConfig
    {
        /// <summary>Монеты в начале игры.</summary>
        public double coins = 10;
        /// <summary>Бесплатная первая партия товаров на складе, штук.</summary>
        public int freeFirstBatch = 20;
    }

    [Serializable]
    public sealed class ClickerConfig
    {
        /// <summary>Работа за одно нажатие на кассу. 1 = один товар.</summary>
        public float tapWork = 0.34f;
        /// <summary>Частота автоматических нажатий при удержании, в секунду.</summary>
        public float holdTapsPerSecond = 5f;
        /// <summary>Сколько секунд без нажатий держится ступень комбо. Затем серия спадает на ступень ниже.</summary>
        public float comboWindow = 2.2f;
        /// <summary>Скорость таймера комбо, когда у кассы никого нет (0 — серия не спадает, 1 — как обычно).</summary>
        public float comboIdleDrain = 0.5f;
        public List<ComboStep> comboSteps = new List<ComboStep>
        {
            new ComboStep(5, 1.2), new ComboStep(10, 1.5), new ComboStep(20, 2),
            new ComboStep(30, 3), new ComboStep(50, 5)
        };
        /// <summary>Сколько действий заряжает TURBO.</summary>
        public int turboActions = 100;
        /// <summary>Сколько единиц заряда теряется за секунду, когда игрок перестал нажимать.</summary>
        public float turboDecay = 0.1f;
        /// <summary>Во сколько раз TURBO ускоряет кассы.</summary>
        public float turboSpeed = 3f;
        /// <summary>Во сколько раз TURBO повышает прибыль.</summary>
        public double turboProfit = 2;
        /// <summary>Пауза кассира перед первым товаром нового покупателя, секунды.</summary>
        public float serveCooldown = 0.35f;
    }

    [Serializable]
    public sealed class CustomerFlowConfig
    {
        /// <summary>Средний промежуток между покупателями в начале игры, секунды.</summary>
        public float spawnInterval = 6.5f;
        /// <summary>Случайный разброс промежутка (0.35 = ±35%).</summary>
        public float spawnJitter = 0.35f;
        /// <summary>Прибавка потока за каждый уровень магазина.</summary>
        public float flowPerShopLevel = 0.12f;
        public int maxCustomersBase = 8;
        public int maxCustomersPerShopLevel = 1;
        /// <summary>Пауза, за которую покупатель берёт с полки одну штуку, секунды.</summary>
        public float pickInterval = 0.55f;
        /// <summary>Сколько секунд покупатель ждёт у пустой полки.</summary>
        public float emptyShelfWait = 7f;
        /// <summary>Чаевые довольного покупателя, доля от чека.</summary>
        public float happyTip = 0.05f;
        /// <summary>Оценка, начиная с которой покупатель оставляет чаевые и звезду репутации.</summary>
        public float happyThreshold = 0.8f;
        /// <summary>Кристаллы за первую встречу с новым покупателем.</summary>
        public int firstVisitCrystals = 3;
        /// <summary>Через сколько секунд Байт сам подберёт монетку с пола.</summary>
        public float floorCoinLifetime = 20f;
    }

    [Serializable]
    public sealed class PricingConfig
    {
        public float minPrice = 0.5f;
        public float maxPrice = 2f;
        public float priceStep = 0.05f;
        /// <summary>Наценка, при которой половина покупателей отказывается от товара.</summary>
        public float toleranceMiddle = 1.45f;
        /// <summary>Резкость отказа: чем больше, тем строже реагируют на наценку.</summary>
        public float toleranceSteepness = 8f;
        /// <summary>Насколько сильно низкая цена поднимает спрос.</summary>
        public float demandExponent = 1.2f;
    }

    [Serializable]
    public sealed class ShelfConfig
    {
        /// <summary>Базовая цена улучшения витрины = закупочная цена товара × это число (желейные мозги: 10 × 3 = 30).</summary>
        public double upgradeCostByPurchasePrice = 3;
        public int maxLevel = 100;
        /// <summary>Рост цены продажи за уровень витрины.</summary>
        public double qualityPerLevel = 0.1;
        public int capacityPerLevel = 1;
        public List<QualityMilestone> milestones = new List<QualityMilestone>
        {
            new QualityMilestone(10, 1.5), new QualityMilestone(25, 2),
            new QualityMilestone(50, 2), new QualityMilestone(75, 2), new QualityMilestone(100, 3)
        };
        /// <summary>Уровни полки, на которых меняется её внешний вид.</summary>
        public int[] visualTiers = { 2, 10, 25 };
        public List<ShelfSlotDefinition> slots = new List<ShelfSlotDefinition>
        {
            new ShelfSlotDefinition { cost = 0, requiredShopLevel = 1 },
            new ShelfSlotDefinition { cost = 250, requiredShopLevel = 2 },
            new ShelfSlotDefinition { cost = 4000, requiredShopLevel = 3 }
        };
    }

    [Serializable]
    public sealed class StorageConfig
    {
        /// <summary>Штук в одном заказе.</summary>
        public int orderBatch = 10;
        /// <summary>Если товара и денег не осталось совсем, Байт приносит бесплатную коробку.</summary>
        public int emergencyUnits = 10;
        public float emergencyDelay = 6f;
    }

    [Serializable]
    public sealed class UpgradeCostConfig
    {
        /// <summary>Cost = BaseCost × costGrowth ^ Level.</summary>
        public double costGrowth = 1.18;
    }

    [Serializable]
    public sealed class ProgressConfig
    {
        /// <summary>RequiredXP = round(xpBase × Level ^ xpExponent).</summary>
        public double xpBase = 80;
        public double xpExponent = 1.35;
        public int maxProfileLevel = 500;
        public int xpSale = 2;
        public int xpUpgrade = 15;
        public int xpHire = 50;
        public int xpRareCustomer = 25;
        public int xpLegendaryCustomer = 150;
        public int xpMythicCustomer = 500;
        public int xpSecretCustomer = 1000;
        /// <summary>Монеты за новый уровень: столько секунд текущей прибыли…</summary>
        public double levelRewardSeconds = 45;
        /// <summary>…но не меньше, чем этот минимум × уровень.</summary>
        public double levelRewardMinimum = 25;
        public int levelRewardCrystals = 2;
        /// <summary>Кристаллы на пятом уровне профиля.</summary>
        public int levelFiveCrystals = 25;
    }

    [Serializable]
    public sealed class TutorialConfig
    {
        /// <summary>Комбо, которое нужно набрать в обучении.</summary>
        public int comboGoal = 5;
        /// <summary>Подарок за завершение обучения.</summary>
        public int finishCrystals = 10;
    }

    [Serializable]
    public sealed class SaveConfig
    {
        public float autosaveSeconds = 30f;
    }
}
