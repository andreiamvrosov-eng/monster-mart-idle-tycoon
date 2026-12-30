using System;

namespace MonsterMart.Core
{
    /// <summary>
    /// Вся игра без графики. Unity-слой только показывает это состояние и передаёт действия игрока,
    /// поэтому логику можно прогонять в тестах и ускоренной симуляции экономики.
    /// </summary>
    public sealed class GameSimulation
    {
        private const float MaxStep = 0.05f;
        private const float MaxFrame = 1f;

        public readonly GameDatabase Database;
        public readonly Rng Random;
        public readonly CurrencyManager Wallet;
        public readonly RewardLedger Rewards;
        public readonly MultiplierManager Multipliers;
        public readonly StatsTracker Stats;
        public readonly UpgradeManager Upgrades;
        public readonly EconomyManager Economy;
        public readonly InventoryManager Inventory;
        public readonly BuildingManager Building;
        public readonly EmployeeManager Employees;
        public readonly ComboSystem Combo;
        public readonly CheckoutStation Checkout;
        public readonly CustomerManager Customers;
        public readonly FloorCoinManager FloorCoins;
        public readonly ExperienceManager Experience;
        public readonly TutorialManager Tutorial;

        public GameSimulation(GameDatabase database, ulong seed)
        {
            if (database == null) throw new ArgumentNullException("database");
            Database = database;
            Random = new Rng(seed);
            Wallet = new CurrencyManager();
            Rewards = new RewardLedger();
            Multipliers = new MultiplierManager();
            Stats = new StatsTracker();
            Upgrades = new UpgradeManager(this);
            Economy = new EconomyManager(this);
            Inventory = new InventoryManager(this);
            Building = new BuildingManager(this);
            Employees = new EmployeeManager(this);
            Combo = new ComboSystem(this);
            Checkout = new CheckoutStation(this);
            Customers = new CustomerManager(this);
            FloorCoins = new FloorCoinManager(this);
            Experience = new ExperienceManager(this);
            Tutorial = new TutorialManager(this);
            Tutorial.Subscribe();
        }

        public GameConfig Config { get { return Database.config; } }

        /// <summary>Новая игра. С обучением — как у нового игрока, без него — сразу свободная игра.</summary>
        public void StartNew(bool withTutorial)
        {
            Building.StartNew();
            Wallet.SetStartingCoins(Config.start.coins);
            Inventory.Put(Inventory.Products[0], Config.start.freeFirstBatch);
            if (withTutorial) Tutorial.Begin();
        }

        public void Tick(float dt)
        {
            if (dt <= 0f || float.IsNaN(dt)) return;
            if (dt > MaxFrame) dt = MaxFrame;
            while (dt > 0f)
            {
                float step = Math.Min(dt, MaxStep);
                dt -= step;
                Step(step);
            }
        }

        private void Step(float dt)
        {
            Stats.PlaySeconds += dt;
            Tutorial.Tick(dt);
            Inventory.Tick(dt);
            Customers.Tick(dt);
            Checkout.Tick(dt);
            Combo.Tick(dt, Checkout.Current != null);
            FloorCoins.Tick(dt);
            Economy.Tick(dt);
        }

        /// <summary>
        /// Снимок прогресса. Неоплаченные корзины и монетки на полу не теряются:
        /// товар учитывается как остаток склада, монетки — как баланс.
        /// </summary>
        public JsonNode Save()
        {
            JsonNode inventory = Inventory.Save();
            foreach (ProductStock p in Inventory.Products)
            {
                JsonNode product = inventory["products"][p.Def.id];
                product.Set("stored", p.Stored + Customers.UnpaidUnits(p));
            }

            JsonNode wallet = Wallet.Save();
            wallet.Set("coins", Wallet.Coins + FloorCoins.PendingTotal);

            return JsonNode.Object()
                .Set("wallet", wallet)
                .Set("rewards", Rewards.Save())
                .Set("stats", Stats.Save())
                .Set("upgrades", Upgrades.Save())
                .Set("economy", Economy.Save())
                .Set("inventory", inventory)
                .Set("building", Building.Save())
                .Set("employees", Employees.Save())
                .Set("experience", Experience.Save())
                .Set("tutorial", Tutorial.Save());
        }

        public void Load(JsonNode data)
        {
            Customers.Clear();
            Checkout.Clear();
            Wallet.Load(data["wallet"]);
            Rewards.Load(data["rewards"]);
            Stats.Load(data["stats"]);
            Upgrades.Load(data["upgrades"]);
            Economy.Load(data["economy"]);
            Inventory.Load(data["inventory"]);
            Building.Load(data["building"]);
            Employees.Load(data["employees"]);
            Experience.Load(data["experience"]);
            Tutorial.Load(data["tutorial"]);
        }
    }
}
