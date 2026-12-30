using System;

namespace MonsterMart.Core
{
    public enum TutorialStep
    {
        /// <summary>Заставка в гараже: загорается лампа, появляется Байт.</summary>
        Intro,
        /// <summary>Выложить товар на пустую полку.</summary>
        StockShelf,
        /// <summary>Обслужить первого покупателя.</summary>
        ServeFirst,
        /// <summary>Улучшить деревянную полку до металлической.</summary>
        UpgradeShelf,
        /// <summary>Набрать комбо на нескольких покупателях.</summary>
        Combo,
        /// <summary>Нанять кассира.</summary>
        HireCashier,
        Finished
    }

    /// <summary>Что подсветить игроку на текущем шаге.</summary>
    public enum TutorialTarget { None, Shelf, Checkout, ShelfUpgrade, Staff }

    /// <summary>Обучение первых минут. Шаги продвигаются действиями игрока, а не таймером; пропустить можно в любой момент.</summary>
    public sealed class TutorialManager
    {
        private readonly GameSimulation _game;
        private int _toSpawn;
        private float _spawnDelay;
        private int _served;
        private TutorialStep _resume = TutorialStep.Finished;

        public event Action<TutorialStep> StepChanged;
        /// <summary>Обучение закончено: количество подаренных кристаллов.</summary>
        public event Action<int> Finished;

        public TutorialManager(GameSimulation game)
        {
            _game = game;
            Step = TutorialStep.Finished;
        }

        public TutorialStep Step { get; private set; }
        public bool IsActive { get { return Step != TutorialStep.Finished; } }
        /// <summary>Сохранение сделано посреди обучения: оно продолжится, когда откроется магазин.</summary>
        public bool IsResuming { get { return _resume != TutorialStep.Finished; } }

        public TutorialTarget Target
        {
            get
            {
                switch (Step)
                {
                    case TutorialStep.StockShelf: return TutorialTarget.Shelf;
                    case TutorialStep.ServeFirst:
                    case TutorialStep.Combo: return ServiceTarget;
                    case TutorialStep.UpgradeShelf: return CanAffordShelfUpgrade ? TutorialTarget.ShelfUpgrade : ServiceTarget;
                    case TutorialStep.HireCashier:
                        return _game.Wallet.CanAfford(_game.Employees.All[0].Def.hireCost) ? TutorialTarget.Staff : ServiceTarget;
                    default: return TutorialTarget.None;
                }
            }
        }

        /// <summary>Куда смотреть, пока идёт торговля: к пустой полке с покупателем или к кассе.</summary>
        private TutorialTarget ServiceTarget
        {
            get
            {
                if (_game.Checkout.Current != null) return TutorialTarget.Checkout;
                ShelfState shelf = _game.Building.Shelves[0];
                return shelf.Stock == 0 && shelf.Product.Stored > 0 ? TutorialTarget.Shelf : TutorialTarget.None;
            }
        }

        private bool CanAffordShelfUpgrade
        {
            get { return _game.Building.QuoteShelf(_game.Building.Shelves[0], BuyMode.One).Affordable; }
        }

        internal void Subscribe()
        {
            _game.Building.ShelfRestocked += (shelf, units) => { if (Step == TutorialStep.StockShelf) Enter(TutorialStep.ServeFirst); };
            _game.Building.ShelfUpgraded += (shelf, before) => { if (Step == TutorialStep.UpgradeShelf) Enter(TutorialStep.Combo); };
            _game.Employees.Hired += e => { if (Step == TutorialStep.HireCashier) Finish(); };
            _game.Checkouts.CustomerServed += OnServed;
        }

        private void OnServed(SaleReceipt receipt)
        {
            if (Step == TutorialStep.ServeFirst) Enter(TutorialStep.UpgradeShelf);
            else if (Step == TutorialStep.Combo)
            {
                _served++;
                bool comboLearned = _served >= 2 && _game.Stats.BestCombo >= _game.Config.tutorial.comboGoal;
                if (_served >= 4 || comboLearned) Enter(TutorialStep.HireCashier);
            }
        }

        internal void Begin()
        {
            Enter(TutorialStep.Intro);
        }

        /// <summary>Заставка показана — начинаем игру.</summary>
        public void CompleteIntro()
        {
            if (Step == TutorialStep.Intro) Enter(TutorialStep.StockShelf);
        }

        /// <summary>Пропустить обучение: игрок получает тот же подарок и обычный поток покупателей.</summary>
        public void Skip()
        {
            if (IsActive) Finish();
        }

        private void Enter(TutorialStep step)
        {
            Step = step;
            _game.Customers.AutoSpawn = step == TutorialStep.HireCashier || step == TutorialStep.Finished;
            switch (step)
            {
                case TutorialStep.StockShelf:
                    SpawnBuyer("zombie", 1);
                    if (_game.Building.Shelves[0].Stock > 0) { Enter(TutorialStep.ServeFirst); return; }
                    break;
                case TutorialStep.ServeFirst:
                    if (_game.Customers.Active.Count == 0) SpawnBuyer("zombie", 1);
                    break;
                case TutorialStep.UpgradeShelf:
                    if (_game.Building.Shelves[0].Level > 1) { Enter(TutorialStep.Combo); return; }
                    TopUpCoins(_game.Building.ShelfUpgradeBase(_game.Building.Shelves[0].Product));
                    break;
                case TutorialStep.Combo:
                    _served = 0;
                    _toSpawn = 4;
                    _spawnDelay = 0.2f;
                    break;
                case TutorialStep.HireCashier:
                    if (_game.Employees.HiredCount > 0) { Finish(); return; }
                    break;
            }

            if (StepChanged != null) StepChanged(step);
        }

        internal void Tick(float dt)
        {
            if (Step == TutorialStep.UpgradeShelf)
            {
                // Игрок мог потратить монеты на что-то другое: приводим ещё покупателя, чтобы он смог заработать.
                if (!CanAffordShelfUpgrade && _game.Customers.Active.Count == 0) SpawnBuyer("zombie", 2);
                return;
            }

            if (Step != TutorialStep.Combo || _toSpawn == 0) return;
            _spawnDelay -= dt;
            if (_spawnDelay > 0f) return;
            _spawnDelay = 0.9f;
            SpawnBuyer(_toSpawn % 2 == 0 ? "zombie" : "skeleton", _toSpawn % 2 == 0 ? 3 : 2);
            _toSpawn--;
        }

        private void SpawnBuyer(string id, int units)
        {
            CustomerDefinition def = _game.Database.Customer(id) ?? _game.Database.customers[0];
            CustomerAI buyer = _game.Customers.Spawn(def, true);
            buyer.AddWish(_game.Inventory.Products[0], units);
        }

        /// <summary>Чтобы обучение не застряло после перезапуска, недостающие монеты добавляются.</summary>
        private void TopUpCoins(double needed)
        {
            BigNumber missing = BigNumber.FromDouble(needed) - _game.Wallet.Coins;
            if (missing.IsPositive) _game.Wallet.AddCoins(missing);
        }

        private void Finish()
        {
            int gift = _game.Rewards.TryRegister("tutorial_gift") ? _game.Config.tutorial.finishCrystals : 0;
            _game.Wallet.AddCrystals(gift);
            _toSpawn = 0;
            Enter(TutorialStep.Finished);
            if (Finished != null) Finished(gift);
        }

        public JsonNode Save()
        {
            return JsonNode.Object().Set("step", Step.ToString());
        }

        /// <summary>После перезапуска посреди обучения шаг начинается заново с новым покупателем.</summary>
        internal void Load(JsonNode n)
        {
            TutorialStep step;
            if (!Enum.TryParse(n["step"].AsString("Finished"), out step) || !Enum.IsDefined(typeof(TutorialStep), step))
                step = TutorialStep.Finished;
            Step = TutorialStep.Finished;
            _game.Customers.AutoSpawn = true;
            _resume = step;
        }

        /// <summary>Вызывается после загрузки, когда интерфейс уже подписан на события.</summary>
        public void ResumeAfterLoad()
        {
            if (_resume == TutorialStep.Finished) return;
            TutorialStep step = _resume == TutorialStep.Intro ? TutorialStep.StockShelf : _resume;
            _resume = TutorialStep.Finished;
            Enter(step);
        }
    }
}
