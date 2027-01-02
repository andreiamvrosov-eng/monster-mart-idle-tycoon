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
        public StaffConfig staff = new StaffConfig();
        public CareConfig care = new CareConfig();
        public EventConfig events = new EventConfig();
        public StreetConfig street = new StreetConfig();
        public QuestConfig quests = new QuestConfig();
        public PrestigeConfig prestige = new PrestigeConfig();
        public OfflineConfig offline = new OfflineConfig();
        public WorldConfig worlds = new WorldConfig();
        public CollectionConfig collections = new CollectionConfig();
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
        /// <summary>Счастливая продажа: во сколько раз дороже и как часто выпадает, когда товар пробивает сам игрок.</summary>
        public double luckyProfit = 10;
        public float luckyChance = 0.025f;
        /// <summary>Первая счастливая продажа случается не позже этой, а следующие — не реже чем через столько продаж.</summary>
        public int luckyFirst = 12, luckyPity = 60;
        /// <summary>Звонок у пустой кассы: сколько секунд он торопит покупателей и во сколько раз быстрее они приходят и шагают.</summary>
        public float bellSeconds = 1.3f, bellFlow = 2.5f, bellWalk = 1.5f;
    }

    /// <summary>Улица: автобус с покупателями и чаевые водителей.</summary>
    [Serializable]
    public sealed class StreetConfig
    {
        public float firstBus = 55f, busMin = 130f, busMax = 200f;
        public int seats = 4, levelsPerSeat = 8, seatsMax = 10;
        /// <summary>Секунды: подъезд к остановке, выход одного покупателя, отъезд.</summary>
        public float busArrive = 4.2f, stepOut = 0.55f, busLeave = 5f;
        /// <summary>Чаевые водителя: столько секунд прибыли и не чаще, чем раз в столько секунд.</summary>
        public double tipSeconds = 4;
        public float tipPause = 9f;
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
        /// <summary>Больше покупателей одновременно не бывает: иначе телефону тяжело.</summary>
        public int maxCustomersLimit = 24;
        public int maxCustomersWithParking = 36;
        /// <summary>Во сколько раз чаще заходят гости, для которых этот мир родной.</summary>
        public float homeWorldWeight = 3f;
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
        /// <summary>Кассы. Первая есть с самого начала.</summary>
        public List<CheckoutSlotDefinition> checkouts = new List<CheckoutSlotDefinition> { new CheckoutSlotDefinition() };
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
        public double levelRewardSeconds = 20;
        /// <summary>…но не меньше, чем этот минимум × уровень.</summary>
        public double levelRewardMinimum = 25;
        public int levelRewardCrystals = 2;
        /// <summary>Кристаллы на пятом уровне профиля.</summary>
        public int levelFiveCrystals = 25;
        public int xpNewWorld = 2500;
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

    [Serializable]
    public sealed class StaffConfig
    {
        /// <summary>Прибавка скорости ходьбы сотрудника за уровень.</summary>
        public float speedPerLevel = 0.01f;
        /// <summary>Полка, на которой осталось меньше этой доли, требует пополнения.</summary>
        public float restockBelow = 0.7f;
        /// <summary>Менеджер не тратит на закупки последние монеты: такую долю он оставляет игроку.</summary>
        public float managerReserve = 0.1f;
        /// <summary>Сколько вместимостей полки менеджер держит на складе.</summary>
        public float managerTarget = 1f;
        public float loadSeconds = 0.5f;
        public float stockSeconds = 0.6f;
    }

    /// <summary>Чистота и поломки. Ничего не портит навсегда, просто требует внимания.</summary>
    [Serializable]
    public sealed class CareConfig
    {
        public int litterFromLevel = 3;
        /// <summary>Вероятность, что покупатель обронит мусор, пока ходит по залу.</summary>
        public float litterChance = 0.18f;
        public int maxLitter = 10;
        /// <summary>Насколько одна соринка снижает оценку.</summary>
        public float litterPenalty = 0.03f;
        /// <summary>Монеты за убранную соринку, секунд прибыли.</summary>
        public double litterCoinSeconds = 1.5;
        public int breakdownFromLevel = 8;
        /// <summary>Среднее время работы кассы до поломки, секунды.</summary>
        public float breakdownSeconds = 420f;
        /// <summary>Скорость сломанной кассы (доля).</summary>
        public float brokenSpeed = 0.35f;
        public int repairTaps = 6;
        public float repairSeconds = 4f;
    }

    [Serializable]
    public sealed class EventConfig
    {
        /// <summary>Первое событие случается вскоре после расширения до второго уровня; это всегда «Золотая минута».</summary>
        public float firstDelay = 50f;
        /// <summary>Через сколько секунд после обучения великан впервые заглядывает в магазин.</summary>
        public float teaserDelay = 24f;
        public float intervalMin = 170f;
        public float intervalMax = 290f;
        /// <summary>Во сколько раз чаще родное событие мира.</summary>
        public float homeWeight = 3f;
        public double goldenMinuteProfit = 2;
        /// <summary>Покупка великана: столько секунд прибыли сверх цены всего товара.</summary>
        public double giantSeconds = 60;
        public double giantFinaleSeconds = 240;
        public int crystalRainMax = 8;
        public int crystalRainPerDay = 40;
        public double goldenCustomerPay = 20;
        public double portalPay = 3;
        public double dragonPay = 3;
        public double blackHolePay = 3;
        public double reverseProfit = 1.5;
    }

    [Serializable]
    public sealed class QuestConfig
    {
        public int dailyCount = 3;
        public int weeklyCount = 4;
        public int allDailyCrystals = 10;
        public int allWeeklyCrystals = 40;
    }

    [Serializable]
    public sealed class PrestigeConfig
    {
        /// <summary>С какого уровня магазина доступно перерождение.</summary>
        public int requiredShopLevel = 25;
        /// <summary>Ядра = coresScale × (lg(заработано) − coresFrom) ^ coresPower.</summary>
        public double coresScale = 3;
        public double coresFrom = 9;
        public double coresPower = 1.25;
        public int maxLevel = 50;
        public double profitPerLevel = 0.15;
        public double staffPerLevel = 0.04;
        public double storagePerLevel = 0.1;
        public double customersPerLevel = 0.04;
        public double automationPerLevel = 0.05;
    }

    [Serializable]
    public sealed class OfflineConfig
    {
        public double maxSeconds = 21600;
        public double share = 0.25;
        /// <summary>Отсутствие короче этого времени окном не отмечаем.</summary>
        public double minSeconds = 60;
    }

    [Serializable]
    public sealed class WorldConfig
    {
        /// <summary>Во сколько раз дороже продаются особые товары мира, пока магазин стоит в нём.</summary>
        public double specialGoodsPrice = 1.5;
        public int finaleCrystals = 100;
        /// <summary>Постоянная прибавка к прибыли за каждый пройденный мир.</summary>
        public double completedProfit = 0.1;
    }

    [Serializable]
    public sealed class CollectionConfig
    {
        /// <summary>Сколько визитов нужно для каждой звезды карточки покупателя.</summary>
        public int[] visitStars = { 1, 10, 40, 120, 300 };
        public int[] visitCrystals = { 0, 3, 5, 10, 20 };
        /// <summary>Прибавка к прибыли за полный набор одной редкости.</summary>
        public double setProfit = 0.05;
    }
}
