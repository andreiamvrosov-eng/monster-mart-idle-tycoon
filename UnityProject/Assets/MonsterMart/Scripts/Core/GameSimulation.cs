using System;

namespace MonsterMart.Core
{
    /// <summary>
    /// Вся игра без графики. Слой приложения только показывает это состояние и передаёт действия игрока,
    /// поэтому логику можно прогонять в тестах и ускоренной симуляции экономики.
    /// </summary>
    public sealed class GameSimulation
    {
        private const float MaxStep = 0.05f;
        private const float MaxFrame = 1f;

        public readonly GameDatabase Database;
        public readonly Rng Random;
        public readonly GameClock Clock;
        public readonly NetworkManager Network;
        public readonly CurrencyManager Wallet;
        public readonly RewardLedger Rewards;
        public readonly MultiplierManager Multipliers;
        public readonly StatsTracker Stats;
        public readonly UpgradeManager Upgrades;
        public readonly EconomyManager Economy;
        public readonly InventoryManager Inventory;
        public readonly BuildingManager Building;
        public readonly CheckoutManager Checkouts;
        public readonly EmployeeManager Employees;
        public readonly ComboSystem Combo;
        public readonly CustomerManager Customers;
        public readonly FloorCoinManager FloorCoins;
        public readonly LitterManager Litter;
        public readonly StreetManager Street;
        public readonly ExperienceManager Experience;
        public readonly TutorialManager Tutorial;

        public readonly EventManager Events;
        public readonly WorldManager Worlds;
        public readonly QuestManager Quests;
        public readonly AchievementManager Achievements;
        public readonly CollectionManager Collections;
        public readonly EggManager Eggs;

        public readonly RewardManager RewardBox;
        public readonly BoostManager Boosts;
        public readonly CosmeticsManager Cosmetics;
        public readonly DecorManager Decor;
        public readonly LevelRoadManager LevelRoad;
        public readonly DailyRewardManager Daily;
        public readonly OfflineIncomeManager Offline;
        public readonly PrestigeManager Prestige;
        public readonly SeasonManager Seasons;

        public readonly PurchaseManager Purchases;
        public readonly VIPManager Vip;
        public readonly LimitedShopManager LimitedShop;
        public readonly PromoCodeManager PromoCodes;
        public readonly RewardedAdsManager Ads;
        public readonly HouseAdsManager HouseAds;

        private float _slowTimer;

        /// <summary>Мебель переставляют: время в магазине стоит, пока игрок не закончит.</summary>
        public bool Paused;

        public GameSimulation(GameDatabase database, ulong seed)
        {
            if (database == null) throw new ArgumentNullException("database");
            Database = database;
            Random = new Rng(seed);
            Clock = new GameClock();
            Network = new NetworkManager();
            Wallet = new CurrencyManager();
            Rewards = new RewardLedger();
            Multipliers = new MultiplierManager();
            Stats = new StatsTracker();
            Boosts = new BoostManager(this);
            RewardBox = new RewardManager(this);
            Cosmetics = new CosmeticsManager(this);
            Upgrades = new UpgradeManager(this);
            Economy = new EconomyManager(this);
            Inventory = new InventoryManager(this);
            Decor = new DecorManager(this);
            Building = new BuildingManager(this);
            Checkouts = new CheckoutManager(this);
            Litter = new LitterManager(this);
            Employees = new EmployeeManager(this);
            Combo = new ComboSystem(this);
            Customers = new CustomerManager(this);
            FloorCoins = new FloorCoinManager(this);
            Street = new StreetManager(this);
            Experience = new ExperienceManager(this);
            Tutorial = new TutorialManager(this);

            Worlds = new WorldManager(this);
            Events = new EventManager(this);
            Quests = new QuestManager(this);
            Achievements = new AchievementManager(this);
            Collections = new CollectionManager(this);
            Eggs = new EggManager(this);
            LevelRoad = new LevelRoadManager(this);
            Daily = new DailyRewardManager(this);
            Offline = new OfflineIncomeManager(this);
            Prestige = new PrestigeManager(this);
            Seasons = new SeasonManager(this);
            Purchases = new PurchaseManager(this);
            Vip = new VIPManager(Purchases, Multipliers);
            LimitedShop = new LimitedShopManager(this);
            PromoCodes = new PromoCodeManager(this);
            Ads = new RewardedAdsManager(this);
            HouseAds = new HouseAdsManager(this);

            Building.FinishLoad();
            Tutorial.Subscribe();
            Achievements.Subscribe();
            Quests.Subscribe();
            Events.Subscribe();
            Seasons.Subscribe();
            Eggs.Subscribe();
        }

        public GameConfig Config { get { return Database.config; } }

        /// <summary>Главная касса: она есть с самого начала.</summary>
        public CheckoutStation Checkout { get { return Checkouts.All[0]; } }

        /// <summary>Новая игра. С обучением — как у нового игрока, без него — сразу свободная игра.</summary>
        /// <summary>Сколько полных дней прошло с открытия магазина. Перерождение счёт не сбрасывает.</summary>
        public int ShopDays { get { return (int)Math.Max(0d, Math.Floor((Clock.Now - Stats.OpenedAt) / GameClock.SecondsPerDay)); } }

        public void StartNew(bool withTutorial)
        {
            Building.StartNew();
            Checkouts.StartNew();
            Building.FinishLoad();
            Wallet.SetStartingCoins(Config.start.coins);
            Inventory.Put(Inventory.Products[0], Config.start.freeFirstBatch);
            Stats.OpenedAt = Math.Floor(Clock.Now);
            Seasons.Tick();
            if (withTutorial) Tutorial.Begin();
        }

        public void Tick(float dt)
        {
            if (Paused || dt <= 0f || float.IsNaN(dt)) return;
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
            Boosts.Tick(dt);
            Inventory.Tick(dt);
            Events.Tick(dt);
            Street.Tick(dt);
            Employees.Tick(dt);
            Customers.Tick(dt);
            Checkouts.Tick(dt);
            Combo.Tick(dt, Checkouts.HasWork);
            FloorCoins.Tick(dt);
            Economy.Tick(dt);
            Eggs.Tick(dt);

            // Календарь меняется редко: раз в секунду проверяем день, неделю и сезон.
            _slowTimer -= dt;
            if (_slowTimer > 0f) return;
            _slowTimer = 1f;
            Seasons.Tick();
            Quests.Tick();
            Stats.Best(Metric.PlayHours, Stats.PlaySeconds / 3600d);
        }

        /// <summary>
        /// Начать магазин с гаража. Профиль, кристаллы, покупки, коллекции, облики, украшения, достижения и мировые награды остаются.
        /// </summary>
        internal void ResetRun()
        {
            Events.StopAll();
            Events.Reset();
            Street.Reset();
            Customers.Clear();
            Checkouts.Clear();
            FloorCoins.Clear();
            Litter.Clear();
            Decor.StoreAll();
            Upgrades.Reset();
            Employees.Reset();
            Economy.Reset();
            Inventory.Reset();
            Worlds.Reset();
            Stats.ResetRun();
            Building.StartNew();
            Checkouts.StartNew();
            Building.FinishLoad();
            Wallet.SetStartingCoins(Config.start.coins);
            Inventory.Put(Inventory.Products[0], Config.start.freeFirstBatch);
        }

        /// <summary>
        /// Снимок прогресса. Неоплаченные корзины, товар в руках грузчиков и монетки на полу не теряются:
        /// товар учитывается как остаток склада, монетки — как баланс.
        /// </summary>
        public JsonNode Save()
        {
            Offline.MarkExit();
            JsonNode inventory = Inventory.Save();
            foreach (ProductStock p in Inventory.Products)
            {
                JsonNode product = inventory["products"][p.Def.id];
                product.Set("stored", p.Stored + Customers.UnpaidUnits(p) + Employees.CarriedUnits(p));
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
                .Set("checkouts", Checkouts.Save())
                .Set("decor", Decor.Save())
                .Set("employees", Employees.Save())
                .Set("experience", Experience.Save())
                .Set("tutorial", Tutorial.Save())
                .Set("worlds", Worlds.Save())
                .Set("events", Events.Save())
                .Set("street", Street.Save())
                .Set("quests", Quests.Save())
                .Set("eggs", Eggs.Save())
                .Set("boosts", Boosts.Save())
                .Set("cosmetics", Cosmetics.Save())
                .Set("daily", Daily.Save())
                .Set("offline", Offline.Save())
                .Set("prestige", Prestige.Save())
                .Set("season", Seasons.Save())
                .Set("purchases", Purchases.Save())
                .Set("ads", Ads.Save())
                .Set("houseAds", HouseAds.Save());
        }

        public void Load(JsonNode data)
        {
            Customers.Clear();
            Checkouts.Clear();
            FloorCoins.Clear();
            Litter.Clear();
            Wallet.Load(data["wallet"]);
            Rewards.Load(data["rewards"]);
            Stats.Load(data["stats"]);
            if (Stats.OpenedAt <= 0d || Stats.OpenedAt > Clock.Now) Stats.OpenedAt = Math.Floor(Clock.Now - Stats.PlaySeconds);
            Purchases.Load(data["purchases"]);
            Prestige.Load(data["prestige"]);
            Boosts.Load(data["boosts"]);
            Cosmetics.Load(data["cosmetics"]);
            Upgrades.Load(data["upgrades"]);
            Economy.Load(data["economy"]);
            Inventory.Load(data["inventory"]);
            Building.Load(data["building"]);
            Checkouts.Load(data["checkouts"]);
            Decor.Load(data["decor"]);
            Building.FinishLoad();
            Worlds.Load(data["worlds"]);
            Employees.Load(data["employees"]);
            Employees.SpawnAll();
            Experience.Load(data["experience"]);
            Tutorial.Load(data["tutorial"]);
            Events.Load(data["events"]);
            Street.Load(data["street"]);
            Quests.Load(data["quests"]);
            Eggs.Load(data["eggs"]);
            Daily.Load(data["daily"]);
            Seasons.Load(data["season"]);
            Ads.Load(data["ads"]);
            HouseAds.Load(data["houseAds"]);
            Collections.Apply();
            Achievements.Rebuild();
            Offline.Load(data["offline"]);
            Offline.Begin();
        }
    }
}
