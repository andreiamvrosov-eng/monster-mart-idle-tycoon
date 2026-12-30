using System;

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
        SelfScan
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
        ExtraItemChance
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

        public string NameKey { get { return "customer." + id + ".name"; } }
        public string DescriptionKey { get { return "customer." + id + ".desc"; } }
        public string AbilityKey { get { return "customer." + id + ".ability"; } }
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

        public string NameKey { get { return "employee." + id + ".name"; } }
        public string DescriptionKey { get { return "employee." + id + ".desc"; } }
    }

    [Serializable]
    public sealed class UpgradeDefinition
    {
        public string id = "";
        /// <summary>Категория из дерева улучшений: checkout, speed, turbo, storage, delivery, lighting, decor, basket.</summary>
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
}
